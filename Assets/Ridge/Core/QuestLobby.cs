#if UNITY_ANDROID && !UNITY_EDITOR
using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Collections.Concurrent;
using System.Threading;
using UnityEngine;

namespace Ridge
{
    internal sealed class QuestLobby : IDisposable
    {
        static void Service(bool open)
        {
            using(var unity = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using(var activity = unity.GetStatic<AndroidJavaObject>("currentActivity"))
            using(var service = new AndroidJavaClass("com.northfork.ridgelobby.LobbyService"))
            {
                if(activity==null) throw new InvalidOperationException("Missing Unity activity");
                if(open) service.CallStatic("open",activity,token,port);
                else service.CallStatic("close",activity);
            }
        }
        public static void Shutdown()
        {
            if(port==0)return;
            try { Service(false); } catch(Exception ex) { Debug.LogWarning(ex.Message); }
            port=0;
        }
        static readonly string token = Guid.NewGuid().ToString("N");
        static int port;
        readonly BlockingCollection<string> commands = new BlockingCollection<string>(32);
        readonly ConcurrentQueue<Lobby.Event> events;
        volatile TcpClient connection;
        volatile bool closed;
        public string Failure { get; private set; }
        public bool HasExited => closed; // A failed worker is unbound by Lobby.Dispose on the Unity thread.
        public QuestLobby(ConcurrentQueue<Lobby.Event> queue)
        {
            events = queue;
            string stage = "reserve a local multiplayer port";
            try
            {
                if (port == 0)
                {
                    var probe = new TcpListener(IPAddress.Loopback,0);
                    try
                    {
                        probe.Start();
                        port=((IPEndPoint)probe.LocalEndpoint).Port;
                    }
                    finally { probe.Stop(); }
                }
                stage = "bind the Android lobby service";
                Service(true);
                // A retry can select a different port while the previous thread exits.
                int endpoint = port;
                stage = "start the local network thread";
                Start(() => Connect(endpoint));
            }
            catch(Exception ex)
            {
                Shutdown();
                throw new InvalidOperationException("Quest could not "+stage+".",ex);
            }
        }
        static void Start(ThreadStart fn) => new Thread(fn, 4*1024*1024) { IsBackground=true }.Start();
        void Connect(int endpoint)
        {
            bool ready = false, reached = false;
            var timer = System.Diagnostics.Stopwatch.StartNew();
            try
            {
                // A service may restart during launch. Retry only before its ready
                // acknowledgement, so a command is never replayed into a new session.
                while(!closed && timer.ElapsedMilliseconds < 20000)
                {
                    using(var c=new TcpClient(AddressFamily.InterNetwork))
                    try
                    {
                        connection=c;
                        if(closed)return;
                        c.Connect(IPAddress.Loopback,endpoint);
                        reached=true;
                        c.NoDelay=true;
                        c.ReceiveTimeout=5000;
                        var stream=c.GetStream();
                        using(var reader=new StreamReader(stream))
                        using(var writer=new StreamWriter(stream,new System.Text.UTF8Encoding(false)) { AutoFlush=true })
                        {
                            writer.WriteLine(token);
                            string line;
                            while(!closed && (line=reader.ReadLine())!=null)
                            {
                                if(line.Length>=1024)continue;
                                var msg=Codec.Decode<Lobby.Event>(line);
                                if(msg?.type=="startupError")
                                {
                                    events.Enqueue(msg);
                                    return;
                                }
                                if(!ready && msg?.type=="ready")
                                {
                                    c.ReceiveTimeout=0;
                                    ready=true;
                                    Start(() => SendCommands(writer));
                                }
                                if(msg!=null && events.Count<256)events.Enqueue(msg);
                            }
                        }
                        if(ready)return;
                    }
                    catch(Exception ex) when (!ready && (ex is SocketException || ex is IOException))
                    {
                        if(closed)return;
                    }
                    Thread.Sleep(50);
                }
                if(!closed)Failure = reached ? "Quest lobby did not finish startup. Retry." :
                    "No response from the Android lobby service. Retry.";
            }
            catch(Exception ex)
            {
                if(!closed)
                {
                    Failure="Quest lobby "+(ready ? "connection" : "startup")+" failed ("+ex.GetType().Name+").";
                    Debug.LogWarning(Failure+" / "+ex.Message);
                }
            }
            finally { Dispose(); }
        }
        void SendCommands(StreamWriter writer)
        {
            try
            {
                foreach(string cmd in commands.GetConsumingEnumerable())writer.WriteLine(cmd);
            }
            catch(Exception ex) { if(!closed) Debug.LogWarning("Lobby control write / "+ex.Message); }
            finally { Dispose(); }
        }
        public void Write(string line)
        {
            try { if(!closed && !commands.TryAdd(line))Dispose(); }
            catch(InvalidOperationException) {}
        }
        public void Dispose()
        {
            if(closed)return;
            closed=true;
            commands.CompleteAdding();
            connection?.Close();
        }
    }
}
#endif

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
        public bool HasExited => closed; // A failed worker is unbound by Lobby.Dispose on the Unity thread.
        public QuestLobby(ConcurrentQueue<Lobby.Event> queue)
        {
            events = queue;
            if (port == 0)
            {
                var probe = new TcpListener(IPAddress.Loopback,0);
                probe.Start();
                port=((IPEndPoint)probe.LocalEndpoint).Port;
                probe.Stop();
            }
            try { Service(true); }
            catch { port=0; throw; }
            try { Start(Connect); }
            catch { Shutdown(); throw; }
        }
        static void Start(ThreadStart fn) => new Thread(fn, 4*1024*1024) { IsBackground=true }.Start();
        void Connect()
        {
            try { ConnectLoop(); }
            catch(Exception ex) { Debug.LogWarning("Hush Ridge multiplayer startup / "+ex.Message); }
            finally { Dispose(); }
        }
        void ConnectLoop()
        {
            for(int i=0;i<400 && !HasExited;i++)
            {
                var c=new TcpClient(AddressFamily.InterNetwork);
                try { c.Connect(IPAddress.Loopback,port); }
                catch(SocketException) { c.Close();Thread.Sleep(50);continue; }
                connection=c;
                if(closed) { c.Close(); return; }
                try
                {
                    c.NoDelay=true;
                    c.ReceiveTimeout=12000;
                    var stream=c.GetStream();
                    Start(() =>
                    {
                        try
                        {
                            using(var reader=new StreamReader(stream))
                            {
                                string line;
                                while((line=reader.ReadLine())!=null && !closed)
                                    if(line.Length<1024 && events.Count<256)
                                    {
                                        var msg=Codec.Decode<Lobby.Event>(line);
                                        if(msg?.type=="ready") c.ReceiveTimeout=0;
                                        if(msg!=null)events.Enqueue(msg);
                                    }
                            }
                        }
                        catch(Exception ex) { if(!closed) Debug.LogWarning("Lobby control read / "+ex.Message); }
                        finally { Dispose(); }
                    });
                    using(var writer=new StreamWriter(stream,new System.Text.UTF8Encoding(false)) { AutoFlush=true })
                    {
                        writer.WriteLine(token);
                        foreach(string cmd in commands.GetConsumingEnumerable())writer.WriteLine(cmd);
                    }
                }
                catch(Exception ex) { if(!closed) Debug.LogWarning("Lobby control write / "+ex.Message); }
                finally { Dispose(); }
                return;
            }
            Dispose();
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

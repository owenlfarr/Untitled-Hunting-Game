#if UNITY_ANDROID && !UNITY_EDITOR
using System;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Net.Sockets;
using System.Collections.Concurrent;
using System.Runtime.InteropServices;
using System.Threading;
using UnityEngine;

namespace Ridge
{
    internal sealed class QuestLobby : IDisposable
    {
        [DllImport("ridge", CallingConvention = CallingConvention.Cdecl)]
        static extern int ridge_node(string entry, string token, int port);
        static readonly string token = Guid.NewGuid().ToString("N");
        static int port;
        static volatile bool stopped;
        readonly BlockingCollection<string> commands = new BlockingCollection<string>(32);
        readonly ConcurrentQueue<Lobby.Event> events;
        volatile TcpClient connection;
        volatile bool closed;
        public bool HasExited => stopped || closed;
        public QuestLobby(ConcurrentQueue<Lobby.Event> queue)
        {
            events = queue;
            if (port == 0)
            {
                var probe = new TcpListener(IPAddress.Loopback,0);
                probe.Start();
                port=((IPEndPoint)probe.LocalEndpoint).Port;
                probe.Stop();
                var asset=Resources.Load<TextAsset>("RidgeLobby");
                if(asset==null) { port=0; throw new IOException("Missing Android lobby"); }
                var package=asset.bytes;
                Resources.UnloadAsset(asset);
                string root=Path.Combine(Application.temporaryCachePath,"RidgeLobby",Application.buildGUID);
                Start(() =>
                {
                    try
                    {
                        Directory.CreateDirectory(root);
                        using(var archive=new ZipArchive(new MemoryStream(package),ZipArchiveMode.Read))
                            foreach(var entry in archive.Entries)
                            {
                                var dest=Path.GetFullPath(Path.Combine(root,entry.FullName));
                                if(!dest.StartsWith(root+"/",StringComparison.Ordinal) || entry.Name.Length==0) continue;
                                Directory.CreateDirectory(Path.GetDirectoryName(dest));
                                using(var input=entry.Open())
                                using(var output=File.Create(dest)) input.CopyTo(output);
                            }
                        int result=ridge_node(Path.Combine(root,"quest.cjs"),token,port);
                        Debug.LogWarning("Lobby stopped with result "+result);
                    }
                    catch(Exception ex) { Debug.LogException(ex); }
                    finally { stopped=true; }
                });
            }
            Start(Connect);
        }
        static void Start(ThreadStart fn) => new Thread(fn, 4*1024*1024) { IsBackground=true }.Start();
        void Connect()
        {
            for(int i=0;i<240 && !HasExited;i++)
            {
                var c=new TcpClient();
                try { c.Connect(IPAddress.Loopback,port); }
                catch(SocketException) { c.Close();Thread.Sleep(50);continue; }
                connection=c;
                if(closed) { c.Close(); return; }
                try
                {
                    c.NoDelay=true;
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
                                        if(msg!=null)events.Enqueue(msg);
                                    }
                            }
                        }
                        catch(Exception) {}
                        finally { Dispose(); }
                    });
                    using(var writer=new StreamWriter(stream,new System.Text.UTF8Encoding(false)) { AutoFlush=true })
                    {
                        writer.WriteLine(token);
                        foreach(string cmd in commands.GetConsumingEnumerable())writer.WriteLine(cmd);
                    }
                }
                catch(Exception) {}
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
            closed=true;
            commands.CompleteAdding();
            connection?.Close();
        }
    }
}
#endif

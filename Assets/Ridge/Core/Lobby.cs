using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Newtonsoft.Json;

namespace Ridge
{
    // Discovery and NAT traversal run outside the simulation. Only messages
    // drained by Poll() may change menu or gameplay state.
    public sealed class Lobby : IDisposable
    {
        public const string Public = "PUBLIC";
        const string Alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
        public sealed class Event
        {
            public string type, id, name;
            public int day, online, used, ms, port;
            public bool lan, relay;
            public long seen;
        }
#if UNITY_ANDROID && !UNITY_EDITOR
        readonly QuestLobby worker;
#else
        readonly Process worker;
#endif
        readonly ConcurrentQueue<Event> events = new ConcurrentQueue<Event>();
        public readonly List<Event> rooms = new List<Event>();
        public string status = "Finding lobbies...";
        public bool failed, listed;
        public string failure { get; private set; } = "";
        public bool ready { get; private set; }
        bool local, localFailed, online, offline, relayed;
        int lastDay, lastCount = -1, lastOnline = -1;
        readonly Stopwatch timer = Stopwatch.StartNew();
        long lastRefresh = -1000;

        public Lobby()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            status = "Starting multiplayer";
            worker = new QuestLobby(events);
#else
            string folder = Path.Combine(AppContext.BaseDirectory, "Lobby");
#if UNITY_EDITOR
            folder = Path.Combine(Directory.GetCurrentDirectory(), "Lobby");
#elif UNITY_STANDALONE_WIN
            folder = Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, "../Lobby"));
#elif !UNITY_5_3_OR_NEWER
            // dotnet run builds into Desktop/bin/<configuration>/net8.0.
            if (!File.Exists(Path.Combine(folder, "lobby.cjs")) &&
                File.Exists(Path.Combine(AppContext.BaseDirectory, "../../../HushRidge.csproj")))
                folder = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../Lobby"));
#endif
            string node = Path.Combine(folder, Path.DirectorySeparatorChar == '/' ? "node" : "node.exe");
#if !UNITY_5_3_OR_NEWER
            if (OperatingSystem.IsMacOS())
            {
                var resources = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../Resources/Lobby"));
                if (File.Exists(Path.Combine(resources, "lobby.cjs")))
                {
                    folder = resources;
                    node = Path.Combine(AppContext.BaseDirectory, "node");
                    if (!File.Exists(node)) throw new FileNotFoundException("Missing bundled Mac lobby runtime");
                }
            }
#endif
            if (!File.Exists(node) && Path.DirectorySeparatorChar == (char)92)
                node = Path.Combine(folder, "node_modules", "node-win-x64", "bin", "node.exe");
            if (!File.Exists(Path.Combine(folder, "lobby.cjs")) || !Directory.Exists(Path.Combine(folder, "node_modules")))
                throw new FileNotFoundException("Missing Lobby folder");
            var start = new ProcessStartInfo
            {
                FileName = File.Exists(node) ? node : "node",
                Arguments = "lobby.cjs",
                WorkingDirectory = folder, UseShellExecute = false, CreateNoWindow = true,
                RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true
            };
            worker = new Process { StartInfo = start };
            worker.OutputDataReceived += (s, line) =>
            {
                if (line.Data == null || line.Data.Length > 1024 || events.Count > 256) return;
                try
                {
                    var msg = Codec.Decode<Event>(line.Data);
                    if (msg != null) events.Enqueue(msg);
                }
                catch (JsonException) { }
            };
            worker.ErrorDataReceived += (s, line) => { if (line.Data != null) Debug.WriteLine(line.Data); };
            worker.Start();
            ready = true;
            worker.BeginOutputReadLine();
            worker.BeginErrorReadLine();
#endif
        }
        static byte[] RandomBytes(int n)
        {
            byte[] bytes = new byte[n];
            using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(bytes);
            return bytes;
        }
        public static string Invite() => new string(RandomBytes(12).Select(b => Alphabet[b & 31]).ToArray());
        public static string Normalize(string code) => new string((code ?? "").ToUpperInvariant().Where(c => Alphabet.Contains(c)).Take(12).ToArray());
        public static string Format(string code) => code?.Length == 12 ? code.Insert(8, "-").Insert(4, "-") : code;

        void Send(object cmd)
        {
            if (failed) return;
#if UNITY_ANDROID && !UNITY_EDITOR
            worker.Write(JsonConvert.SerializeObject(cmd));
#else
            try { worker.StandardInput.WriteLine(JsonConvert.SerializeObject(cmd)); }
            catch (IOException) { failed = true; }
            catch (InvalidOperationException) { failed = true; }
#endif
        }
        public void Browse() => Send(new { type = "browse" });
        public void Refresh()
        {
            if (timer.ElapsedMilliseconds - lastRefresh < 1000) return;
            lastRefresh = timer.ElapsedMilliseconds;
            Send(new { type = "refresh" });
        }
        public void Join(string code, string id = null) => Send(new { type = "join", code, id });
        object Info(Session s)
        {
            lastDay = s.State.day;
            lastOnline = s.State.players.Count(h => h.online);
            lastCount = s.State.players.Count;
            return new { name = s.Me?.name ?? "Ridge-Server", day = lastDay, online = lastOnline, used = lastCount };
        }
        public void Host(Session s)
        {
            // Discovery can finish before the host has announced its own room.
            online = offline = relayed = listed = false;
            status = "Opening lobby";
            // Persist only on the host so a returning hunter can reclaim
            // their seat even after a new invite is issued.
            if (s.save.lobbySeed == null)
            {
                s.save.lobbySeed = BitConverter.ToString(RandomBytes(32)).Replace("-", "");
                s.Checkpoint();
            }
            Send(new { type = "host", port = s.BoundPort, code = s.code, seed = s.save.lobbySeed, info = Info(s) });
        }
        public void Publish(Session s)
        {
            if (s.State.day != lastDay || s.State.players.Count != lastCount || s.State.players.Count(h => h.online) != lastOnline)
                Send(new { type = "state", info = Info(s) });
        }
        public Event Poll()
        {
            long time = timer.ElapsedMilliseconds;
            if (worker.HasExited)
            {
                failed = true;
#if UNITY_ANDROID && !UNITY_EDITOR
                if (failure=="") failure = worker.Failure ?? "Quest lobby service stopped. Retry to restart it.";
#else
                failure = "Check that the full Lobby folder is beside the game.";
#endif
            }
            rooms.RemoveAll(room => time - room.seen > 22000);
            while (events.TryDequeue(out var e))
            {
                switch (e.type)
                {
                    case "startupError":
                        failed = true;
                        failure = e.name switch
                        {
                            "unpack" => "Quest could not unpack lobby files. Check free space.",
                            "engine" => "Quest could not load the multiplayer engine.",
                            "modules" => "Quest could not load the multiplayer modules.",
                            "transport" => "Quest could not start the network transport.",
                            "runtime" => "Quest multiplayer runtime stopped during startup.",
                            _ => "Quest lobby service could not start."
                        };
                        break;
                    case "ready": ready = true; break;
                    case "online": online = listed = true; offline = false; break;
                    case "offline": offline = true; online = false; listed = relayed; break;
                    case "capacity": failed = true; failure = "Photon is at player capacity. Retry shortly."; break;
                    case "relay": relayed = listed = true; break;
                    case "relayLost": relayed = false; listed = online; break;
                    case "lan": local = true; break;
                    case "lanError": localFailed = true; break;
                    case "connect": case "failed": return e;
                    case "room":
                        e.seen = time;
                        int i = rooms.FindIndex(x => x.id == e.id);
                        if (i >= 0) rooms[i] = e;
                        else if (rooms.Count < 128) rooms.Add(e);
                        break;
                }
            }
            status = failed ? "Lobby service stopped" : !ready ? "Starting multiplayer" : online ? "Online" : relayed ? "Photon online" :
                offline || time > 15000 ? (localFailed && !local ? "Network unavailable" : "Local network only") :
                local ? "LAN ready / connecting" : "Finding lobbies...";
            return null;
        }
        public void Dispose()
        {
            // EOF also closes the helper after a crash. Let a host withdraw
            // its announcement without delaying the render thread.
#if UNITY_ANDROID && !UNITY_EDITOR
            if (failed || worker.HasExited) QuestLobby.Shutdown();
#else
            try { worker.StandardInput.Close(); } catch (IOException) { }
#endif
            worker.Dispose();
        }
    }
}

using System;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Threading;
using System.Collections.Generic;
using System.Collections.Concurrent;
using System.Reflection;
using System.Numerics;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
namespace Ridge
{
    public static class Codec
    {
        sealed class Fields : DefaultContractResolver
        {
            protected override IList<JsonProperty> CreateProperties(Type type, MemberSerialization how)
            {
                return type.GetFields(BindingFlags.Instance | BindingFlags.Public).Where(f => !f.IsStatic && !f.IsInitOnly).Select(f => base.CreateProperty(f, how)).ToList();
            }
        }
        static readonly JsonSerializerSettings settings = new JsonSerializerSettings { ContractResolver = new Fields(), MaxDepth = 20, TypeNameHandling = TypeNameHandling.None, ObjectCreationHandling = ObjectCreationHandling.Replace };
        public static string Encode<T>(T obj) => JsonConvert.SerializeObject(obj, settings);
        public static T Decode<T>(string s) => JsonConvert.DeserializeObject<T>(s, settings);
        public static void Save<T>(string path, T data)
        {
            string tmp = path + ".new";
            File.WriteAllText(tmp, Encode(data));
            if (File.Exists(path))
                File.Replace(tmp, path, null);
            else
                File.Move(tmp, path);
        }
        public static byte[] Packet<T>(T obj)
        {
            using (var stream = new MemoryStream())
            {
                byte[] raw = Encoding.UTF8.GetBytes(obj is string str ? str : Encode(obj));
                using (var zip = new DeflateStream(stream, CompressionLevel.Fastest, true))
                    zip.Write(raw, 0, raw.Length);
                var z = stream.ToArray();
                var packet = new byte[z.Length + 4];
                BitConverter.GetBytes(z.Length).CopyTo(packet, 0);
                z.CopyTo(packet, 4);
                return packet;
            }
        }
        // Each link reads on its own thread. Reuse the inflated buffer so
        // large world frames don't allocate a growing array on every receive.
        [ThreadStatic] static MemoryStream receiveBuffer;
        [ThreadStatic] static byte[] receiveChunk;
        public static T Receive<T>(BinaryReader br, int limit)
        {
            int n = br.ReadInt32();
            if (n < 1 || n > limit)
                throw new InvalidDataException("Frame size");
            using (var zip = new DeflateStream(new MemoryStream(br.ReadBytes(n)), CompressionMode.Decompress))
            {
                var raw = receiveBuffer ?? (receiveBuffer = new MemoryStream());
                raw.SetLength(0);
                var buf = receiveChunk ?? (receiveChunk = new byte[4096]);
                int k;
                while ((k = zip.Read(buf, 0, buf.Length)) > 0)
                {
                    if (raw.Length + k > limit * 12)
                        throw new InvalidDataException("Frame overflow");
                    raw.Write(buf, 0, k);
                }
                var json = Encoding.UTF8.GetString(raw.GetBuffer(), 0, (int)raw.Length);
                if (raw.Capacity > 524288) receiveBuffer = null;
                return typeof(T) == typeof(string) ? (T)(object)json : Decode<T>(json);
            }
        }
    }
    public class Link : IDisposable
    {
        readonly TcpClient sock;
        readonly BlockingCollection<object> queue = new BlockingCollection<object>(32);
        public volatile bool closed;
        byte[] newest;
        static readonly byte[] marker = Array.Empty<byte>();
        public void Snapshot(byte[] data)
        {
            if (Interlocked.Exchange(ref newest, data) == null)
                Write(marker);
        }
        public Link(TcpClient c, int limit, Action<string> onError, Action<Link, string> read)
        {
            sock = c;
            c.NoDelay = true;
            c.SendTimeout = 4500;
            c.ReceiveTimeout = 16000;
            var str = c.GetStream();
            Start(() =>
            {
                using (var reader = new BinaryReader(str))
                    while (!closed)
                    {
                        var s = Codec.Receive<string>(reader, limit);
                        if (s == null)
                            break;
                        read(this, s);
                    }
            }, onError);
            Start(() =>
            {
                foreach (var queued in queue.GetConsumingEnumerable())
                {
                    var b = queued == marker ? Interlocked.Exchange(ref newest, null) :
                        queued is Request req ? Codec.Packet(req) : (byte[])queued;
                    if (b != null)
                        str.Write(b, 0, b.Length);
                }
            }, onError);
        }
        void Start(Action job, Action<string> error)
        {
            new Thread(() => { try { job(); } catch (Exception e) { if (!closed) error(e.Message); } finally { Dispose(); } }) { IsBackground = true }.Start();
        }
        public void Write(byte[] msg) => Enqueue(msg);
        // A slow Photon peer must not lose game inputs or disconnect because
        // the write queue filled with speech that's already out of date.
        public void Voice(byte[] msg)
        {
            if (closed || queue.Count >= 6) return;
            try { queue.TryAdd(msg); }
            catch (InvalidOperationException) { }
        }
        public void Input(Controls input) => Enqueue(new Request { input = input.Copy() });
        void Enqueue(object msg)
        {
            if (closed)
                return;
            try
            {
                if (!queue.TryAdd(msg))
                    Dispose();
            }
            catch (InvalidOperationException) { }
        }
        public void Dispose()
        {
            if (closed)
                return;
            closed = true;
            queue.CompleteAdding();
            sock.Close();
        }
    }
    public class Record
    {
        public string[] players; public int days, seed; public long date;
    }
    public class Archive
    {
        public I[] hotbar;
        public Run state; public Dictionary<string, int> keys = new Dictionary<string, int>(); public string code, lobbySeed;
    }
    public class Speech
    {
        public int sender; public byte[] clip; public bool imitate, echo; public Vector3 pos;
        public bool muLaw;
        // Each 40 ms frame is independent. G.711 mu-law halves the mono PCM
        // traffic before Photon transport and tolerates dropped late frames.
        internal static byte[] Compress(byte[] pcm)
        {
            var result = new byte[pcm.Length / 2];
            for (int i = 0; i < result.Length; i++)
            {
                int sample = (short)(pcm[2*i] | pcm[2*i+1] << 8);
                int magnitude = Math.Min(32635, Math.Abs(sample)) + 132;
                int exponent = 0;
                while (magnitude >= (256 << exponent)) exponent++;
                int value = (sample < 0 ? 128 : 0) | (exponent << 4) | ((magnitude >> (exponent+3)) & 15);
                result[i] = (byte)(255 - value);
            }
            return result;
        }
        internal Speech Playback()
        {
            if (!muLaw) return this;
            var pcm = new byte[clip.Length * 2];
            for (int i = 0; i < clip.Length; i++)
            {
                int value = 255 - clip[i];
                int magnitude = ((132 + ((value & 15) << 3)) << ((value >> 4) & 7)) - 132;
                int sample = (value & 128) == 0 ? magnitude : -magnitude;
                pcm[2*i] = (byte)sample;
                pcm[2*i+1] = (byte)(sample >> 8);
            }
            return new Speech { sender = sender, pos = pos, echo = echo, clip = pcm };
        }
        internal bool ValidClip => clip != null && (muLaw ? clip.Length == VoicePcm.Samples :
            clip.Length >= 64 && clip.Length <= (echo ? 48000 : 24000) && clip.Length % 2 == 0);
        internal bool Audible(Hunter listener) => listener != null && listener.online &&
            (echo || listener.id != sender) &&
            Vector3.DistanceSquared(listener.Eye, pos) < VoicePcm.Range * VoicePcm.Range;
    }
    public class Request
    {
        public int protocol; public string code, who, key; public Controls input; public Speech voice;
    }
    public class Frame
    {
        // Non-null on a join advertises ordered audio. Old hosts send cues
        // only in snapshots, whose intermediate states can be superseded.
        public List<Cue> cues;
        public Run run; public int id; public string fail; public Speech voice; public List<Record> board;
        // Public hosts are untrusted. Reject malformed worlds before the
        // simulation, HUD, audio and renderer consume indices or allocations.
        static bool Position(Vector3 p) => p.LengthSquared() < 100000000;
        static bool ValidCue(Cue c) => c != null && c.id > 0 && (uint)c.listener <= 4 &&
            (uint)c.actor <= 4 && c.tool >= I.None && c.tool < I.Count &&
            c.sound >= Sfx.step && c.sound <= Sfx.call && Position(c.p);
        static bool Inventory(Bag bag) => bag?.qty?.Length == (int)I.Count;
        public bool Valid()
        {
            if (cues != null && (cues.Count > 64 || !cues.All(ValidCue))) return false;
            if (id < 0 || id > 4 || fail?.Length > 96) return false;
            if (voice != null && (!voice.ValidClip || !Position(voice.pos) ||
                (voice.echo ? voice.sender != 0 : voice.sender < 1 || voice.sender > 4))) return false;
            if (board != null && (board.Count > 40 || board.Any(r => r?.players == null ||
                r.players.Length > 4 || r.players.Any(n => n == null || n.Length > 15) ||
                r.date < 0 || r.date > DateTime.MaxValue.Ticks))) return false;
            if (run == null) return true;
            if(run.workOrders==null || run.workOrders.Count>Wilderness.StopCount)return false;
            if (run.survey!=null && !Wilderness.ValidSurvey(run.survey)) return false;
            if (run.players == null || run.players.Count < 1 || run.players.Count > 4 ||
                run.day < 1 || !Position(run.stormMark) || !(run.strikeAt>=0 && run.strikeAt<float.MaxValue) || run.weather < 0 || run.weather > (int)Sky.Quake ||
                !(run.clock >= 0 && run.clock <= 841) || run.spent == null || run.cables==null || run.cables.Count>16384 || run.cables.Any(c=>!(c.rise>=0 && c.rise<=120)) || run.ambushes==null || run.ambushes.Count>64 ||
                run.ambushes.Any(a=>!Position(a.landing) || !run.spent.ContainsKey(a.id)) || run.originalCamps?.Length > 16384) return false;
            for (int i = 0; i < run.players.Count; i++)
            {
                var h = run.players[i];
                if (h == null || h.id != i + 1 || h.held < I.None || h.held >= I.Count ||
                    h.discoveries==null || h.restoredSites==null || h.suppliedSites==null || h.gatheredFlowers==null ||
                    h.name == null || h.name.Length > 15 || h.message == null || h.message.Length > 512 ||
                    h.cause == null || h.cause.Length > 128 || !Inventory(h.bag) || !Position(h.p) ||
                    !Position(h.zipStart) || !(h.zipTime>=0 && h.zipTime<45) || !Position(h.hand) || !Position(h.eye) || !Position(h.off) ||
                    !(Math.Abs(h.yaw) < 100000 && Math.Abs(h.pitch) < 2)) return false;
            }
            if (run.traveller != null && (!run.traveller.Valid || !Position(run.traveller.p))) return false;
            return run.animals != null && run.animals.Count <= 1024 &&
                run.animals.All(a => a != null && a.kind >= K.Buck && a.kind <= K.Hidebehind && Math.Abs(a.bank)<=1 && Math.Abs(a.air)<1000 && Position(a.p)) &&
                run.structures != null && run.structures.Count <= 16384 &&
                run.structures.All(b => b != null && (uint)b.kind < Catalog.Plans.Length && (uint)b.level <= 4 && Position(b.p) &&
                    (b.kind != B.Chest || Inventory(b.box)) && (uint)b.oreQueued<=99 && (uint)b.woodQueued<=99 && (uint)b.ironReady<=99) &&
                run.drops != null && run.drops.All(d => d != null && d.item >= I.None && d.item < I.Count &&
                    d.species >= K.Buck && d.species <= K.Hidebehind && Position(d.p)) &&
                run.sounds != null && run.sounds.Count <= 4096 && run.sounds.All(ValidCue) &&
                run.tracks != null && run.tracks.All(t => t != null && Position(t.p)) &&
                run.arrows != null && run.arrows.All(a => a != null && Position(a.tip)) &&
                run.shards != null && run.shards.All(s => s != null && Position(s.p)) &&
                run.timber != null && run.timber.All(t => t != null && t.tree.Tree && Position(t.tree.pos));
        }
    }
    public class Session : IDisposable
    {
        public const int Port = 39481;
        public Simulation sim;
        public Run State
        {
            get; private set;
        }
        public Wilderness Land
        {
            get; private set;
        }
        public Hunter Me => State?.Find(id);
        public int id;
        public string code = "", error = "";
        public int BoundPort => ((IPEndPoint)server.LocalEndpoint).Port;
        public bool Remote, Serving, ranked;
        public bool IsGame => State != null;
        public bool CanResume => File.Exists(path);
        public List<Record> scores = new List<Record>();
        public Action<Speech> audio;
        public readonly string root;
        string selectedWorld;
        public string path => ranked ? Path.Combine(root,"ranked-v3.json") :
            selectedWorld ?? Path.Combine(root,"expedition-v3.json");
        public string[] Worlds() => Directory.GetFiles(root,"expedition-v3*.json")
            .OrderByDescending(File.GetLastWriteTimeUtc).ToArray();
        public void SelectWorld(string file)
        {
            if(!ranked && sim==null && Worlds().Contains(file)) selectedWorld=file;
        }
        public string boardPath => Path.Combine(root, ranked ? "standings-v3.json" : "records-v3.json");
        public string Identity
        {
            get; private set;
        }
        public Archive save;
        readonly ConcurrentQueue<(Link peer, Request msg)> pending = new ConcurrentQueue<(Link, Request)>();
        readonly ConcurrentQueue<Frame> incoming = new ConcurrentQueue<Frame>();
        readonly ConcurrentQueue<Speech> receivedSpeech = new ConcurrentQueue<Speech>();
        readonly ConcurrentQueue<TcpClient> connections = new ConcurrentQueue<TcpClient>();
        readonly Dictionary<Link, int> members = new Dictionary<Link, int>();
        readonly Dictionary<int, Queue<byte[]>> echoes = new Dictionary<int, Queue<byte[]>>();
        TcpListener server;
        volatile Link client;
        volatile bool quit;
        readonly SnapshotSender sender = new SnapshotSender();
        float snapshot, sendIn, autosave = 12, step;
        System.Numerics.Vector3 previousFeet;
        bool sampledFeet;
        // Hosts simulate at 40 Hz. Remote clients already predict every rendered frame.
        public System.Numerics.Vector3 RenderFeet
        {
            get
            {
                var p = Me.p;
                if (Remote || !sampledFeet || (previousFeet-p).LengthSquared() > 1) return p;
                return System.Numerics.Vector3.Lerp(previousFeet,p,M.Sat(step/.025f));
            }
        }
        bool recorded;
        // Start remote gestures on receipt of the same reliable packet as their sound.
        // A busy connection can coalesce every snapshot of a short muzzle flash.
        readonly Cue[] gestures = new Cue[5];
        readonly float[] gestureAge = new float[5];
        internal Hunter PresentedPlayer(Hunter h)
        {
            if (h.id < 1 || h.id >= gestures.Length || !h.Alive || h.id == id) return h;
            var cue = gestures[h.id];
            if (cue == null) return h;
            // Equipment snapshots can trail the action on the ordered stream.
            if (cue.tool != h.held && State.elapsed >= cue.at) return h;
            float age = gestureAge[h.id];
            var pose = h.PresentationCopy();
            pose.held = cue.tool;
            if (cue.sound == Sfx.load)
            {
                if (!h.vr) pose.reload = Math.Max(0, 1.5f-age);
                return pose;
            }
            bool chop = cue.sound == Sfx.axe || cue.sound == Sfx.fracture;
            pose.strike = chop ? cue.p : Vector3.Zero;
            pose.actionTime = Math.Max(0, (chop ? .43f : .4f) - age);
            pose.flash = cue.sound == Sfx.gun ? Math.Max(0, .12f-age) : 0;
            return pose;
        }
        int lastCue;
        bool orderedAudio;
        readonly Queue<Cue> playback = new Queue<Cue>();
        public bool TakeSound(out Cue cue)
        {
            cue = playback.Count > 0 ? playback.Dequeue() : null;
            return cue != null;
        }
        bool AcceptSound(Cue cue)
        {
            if (cue.id <= lastCue) return false;
            lastCue = cue.id;
            if (id > 0 && (cue.listener == 0 || cue.listener == id))
            {
                if (playback.Count >= 128) playback.Dequeue();
                playback.Enqueue(cue);
                if (cue.actor > 0 && cue.actor != id && cue.actor < gestures.Length &&
                    (cue.sound == Sfx.axe || cue.sound == Sfx.fracture || cue.sound == Sfx.thud ||
                     cue.sound == Sfx.gun || cue.sound == Sfx.bow || cue.sound == Sfx.load || cue.sound == Sfx.rustle))
                {
                    gestures[cue.actor] = cue;
                    gestureAge[cue.actor] = 0;
                }
            }
            return true;
        }
        void BroadcastSounds(List<Cue> batch)
        {
            var data = Pack(new Frame { cues = batch });
            foreach (var member in members)
                if (member.Value > 0) member.Key.Write(data);
            batch.Clear();
        }
        public Session(string directory, bool dedicated = false)
        {
            root = directory;
            ranked = dedicated;
            Directory.CreateDirectory(root);
            if(!ranked) selectedWorld=Worlds().FirstOrDefault();
            string file = Path.Combine(root, "ranger.id");
            if (!File.Exists(file))
                File.WriteAllText(file, Guid.NewGuid().ToString("N"));
            Identity = File.ReadAllText(file).Trim();
            if (File.Exists(boardPath))
                try
                {
                    scores = Codec.Decode<List<Record>>(File.ReadAllText(boardPath)) ?? new List<Record>();
                }
                catch { error = "Cannot read records"; }
        }
        public void Start(string name, bool host, bool resume, int seed = 0, string room = null, bool browser = false, bool creative = false)
        {
            if (resume)
            {
                save = Codec.Decode<Archive>(File.ReadAllText(path));
                sim = new Simulation(save.state);
                foreach (var h in sim.s.players)
                    h.online = false;
            }
            else
            {
                sim = new Simulation(seed != 0 ? seed : new Random().Next(1, 9999999));
                sim.s.creative = creative;
                if (creative)
                {
                    sim.s.day = 100;
                    sim.s.clock = 360; // Start of the Blood Moon, before the first checkpoint.
                }
                if(!ranked)
                {
                    string mode=creative ? "Creative" : "Survival";
                    selectedWorld=Path.Combine(root,$"expedition-v3-{mode}-{sim.s.seed}-{Guid.NewGuid():N}.json");
                }
                save = new Archive { state = sim.s, code = room ?? new Random().Next(100000, 999999).ToString() };
            }
            if (browser) save.code = room ?? Lobby.Invite();
            code = save.code;
            State = sim.s;
            Land = sim.land;
            // Saved cues are visual history, not sounds from this session.
            lastCue = State.serial - 1;
            playback.Clear();
            Array.Clear(gestures,0,gestures.Length);
            if (!ranked)
            {
                save.keys.TryGetValue(Identity, out id);
                var h = sim.Join(Clean(name), id);
                if (h == null)
                    throw new InvalidDataException("Run unavailable");
                save.keys[Identity] = id = h.id;
            }
            if (host)
            {
                server = new TcpListener(IPAddress.Loopback, browser ? 0 : Port);
                server.Start(6);
                Serving = true;
                new Thread(Accept) { IsBackground = true }.Start();
            }
            Checkpoint();
        }
        public static string Clean(string name)
        {
            string s = new string((name ?? "").Where(c => char.IsLetterOrDigit(c) && c < 128 || c == '-' || c == '_').Take(15).ToArray());
            return s.Length > 0 ? s : "Hiker";
        }
        void Accept()
        {
            try
            {
                while (!quit)
                {
                    var c = server.AcceptTcpClient();
                    if (quit || connections.Count >= 8) c.Dispose();
                    else connections.Enqueue(c);
                }
            }
            catch (Exception) { if (!quit) error = "Lobby stopped"; }
        }
        public void Connect(string address, string pin, string name, int port = Port, string hostKey = null)
        {
            Remote = true;
            code = pin;
            new Thread(() =>
            {
                try
                {
                    var socket = new TcpClient();
                    var wait = socket.ConnectAsync(address, port);
                    if (!wait.Wait(6000) || quit)
                    {
                        socket.Close();
                        if (!quit)
                            error = "Could not reach host";
                        return;
                    }
                    client = new Link(socket, 1024 * 1024, _ => { if (!quit) error = "Host disconnected"; }, (l, text) =>
                    {
                        if (incoming.Count > 48)
                        {
                            l.Dispose();
                            error = "Connection stalled";
                            return;
                        }
                        var msg = Codec.Decode<Frame>(text);
                        if (msg == null || !msg.Valid()) throw new InvalidDataException("Invalid session frame");
                        if (msg.voice != null)
                        {
                            // Don't let three simultaneous talkers overflow the
                            // reliable world queue during a slow render frame.
                            receivedSpeech.Enqueue(msg.voice);
                            while (receivedSpeech.Count > 12 && receivedSpeech.TryDequeue(out _)) { }
                            if (msg.run == null && msg.cues == null && msg.board == null &&
                                msg.id == 0 && msg.fail == null) return;
                            msg.voice = null;
                        }
                        incoming.Enqueue(msg);
                    });
                    string token = Identity;
                    if (hostKey != null)
                        using (var mac = new System.Security.Cryptography.HMACSHA256(Encoding.UTF8.GetBytes(Identity)))
                            token = BitConverter.ToString(mac.ComputeHash(Encoding.ASCII.GetBytes(hostKey)), 0, 16).Replace("-", "");
                    client.Write(Pack(new Request { protocol = 12, who = Clean(name), key = token, code = pin }));
                }
                catch (Exception) { error = "Cannot reach that host"; }
            })
            {
                IsBackground = true
            }.Start();
        }
        static byte[] Pack(object msg) => Codec.Packet(Codec.Encode(msg));
        void Relay(Speech sp, int pid)
        {
            var h = State.Find(pid);
            if (h == null || !h.online || !h.Alive || State.ended || sp.echo || !sp.ValidClip)
                return;
            // Only the authenticated seat and its simulated head can originate
            // speech. Never trust a client's claimed sender or world position.
            sp.pos = h.Eye;
            sp.sender = pid;
            if (sp.imitate)
            {
                if (!echoes.TryGetValue(pid, out var q))
                {
                    q = new Queue<byte[]>();
                    echoes[pid] = q;
                }
                if (q.Count >= 15)
                    q.Dequeue();
                q.Enqueue(sp.Playback().clip);
            }
            else
                echoes.Remove(pid);
            Broadcast(sp);
        }
        void Broadcast(Speech sp)
        {
            if (sp.Audible(Me)) audio?.Invoke(sp.Playback());
            byte[] data = null;
            foreach (var pair in members)
                if (pair.Value > 0 && sp.Audible(State.Find(pair.Value)))
                    pair.Key.Voice(data ??= Pack(new Frame { voice = sp }));
        }
        public void Talk(byte[] data, bool optin)
        {
            if (Me == null || !Me.Alive || State.ended || data == null || data.Length < 64 ||
                data.Length > 24000 || data.Length % 2 != 0) return;
            bool compact = data.Length == VoicePcm.Samples * 2;
            var sp = new Speech { clip = compact ? Speech.Compress(data) : data, muLaw = compact, imitate = optin };
            if (Remote)
                client?.Voice(Pack(new Request { voice = sp }));
            else if (Serving)
                Relay(sp, id);
        }
        public void ForgetVoice()
        {
            if (Remote)
                client?.Write(Pack(new Request { voice = new Speech() }));
            else
                echoes.Remove(id);
        }
        void Pump()
        {
            // Only start reading a socket in the pump that registers its seat.
            // An early join must never be drained before the link is in members.
            while (connections.TryDequeue(out var socket))
            {
                if (members.Count >= 8) { socket.Dispose(); continue; }
                try
                {
                    var link = new Link(socket, 32768, _ => { }, (peer, str) =>
                    {
                        if (pending.Count > 240) { peer.Dispose(); return; }
                        var req = Codec.Decode<Request>(str);
                        if (req != null) pending.Enqueue((peer, req));
                    });
                    members[link] = 0;
                }
                catch (IOException) { socket.Dispose(); }
                catch (SocketException) { socket.Dispose(); }
                catch (InvalidOperationException) { socket.Dispose(); }
            }
            foreach (var k in members.Keys.Where(x => x.closed).ToArray())
            {
                int seat = members[k];
                members.Remove(k);
                if (seat > 0)
                {
                    State.Find(seat).online = false;
                    actions[seat].Clear();
                    poses[seat] = null;
                    echoes.Remove(seat);
                }
            }
            for (int j = 0; j < 80 && pending.TryDequeue(out var msg); j++)
            {
                var req = msg.msg;
                var link = msg.peer;
                if (!members.TryGetValue(link, out int slot))
                    continue;
                if (slot == 0)
                {
                    if (req.protocol != 12)
                    {
                        link.Write(Pack(new Frame { fail = "Update all players to Untitled Hunting Game DLC protocol 12" }));
                        members[link] = -1;
                        continue;
                    }
                    if (req.code != code || req.key == null || req.key.Length != 32 || State.ended)
                    {
                        link.Write(Pack(new Frame { fail = "Check invite code or session" }));
                        members[link] = -1;
                        continue;
                    }
                    save.keys.TryGetValue(req.key, out int old);
                    var player = sim.Join(Clean(req.who), old);
                    if (player == null)
                    {
                        link.Write(Pack(new Frame { fail = "Party full or already joined" }));
                        members[link] = -1;
                        continue;
                    }
                    members[link] = save.keys[req.key] = player.id;
                    link.Write(Pack(new Frame { id = player.id, run = State, cues = new List<Cue>(), board = scores.Take(40).ToList() }));
                }
                else if (slot > 0)
                {
                    if (req.input != null && req.input.Valid())
                        SetInput(slot, req.input);
                    if (req.voice != null)
                    {
                        if (req.voice.clip == null)
                            echoes.Remove(slot);
                        else
                            Relay(req.voice, slot);
                    }
                }
            }
        }
        readonly Queue<Controls>[] actions = { null, new Queue<Controls>(), new Queue<Controls>(), new Queue<Controls>(), new Queue<Controls>() };
        readonly Controls[] poses = new Controls[5];
        void SetInput(int pid, Controls c)
        {
            // A delayed pose must never restart a movement that has already stopped.
            // Reliable action edges still carry their original aim and are queued below.
            if (c.seq<=0 || poses[pid]==null || c.seq>=poses[pid].seq) poses[pid] = c;
            if (c.action == Act.None)
                return;
            var queue = actions[pid];
            // Motion can be superseded. Keep button edges with their original aim,
            // draw and placement rotation until the next available simulation step.
            if (queue.Count < 12 && !(c.action == Act.Attack && queue.Count > 0))
                queue.Enqueue(c);
        }
        void Dispatch()
        {
            foreach (var player in State.players)
            {
                int seat = player.id;
                if (!player.online)
                    continue;
                if (actions[seat].Count > 0)
                    sim.inputs[seat] = actions[seat].Dequeue();
                else if (poses[seat] != null)
                    sim.inputs[seat] = poses[seat];
            }
        }
        int sequence, jumpSequence;
        Controls lastSent;
        bool MotionEdge(Controls c)
        {
            if (lastSent==null || c.action!=Act.None || c.sprint!=lastSent.sprint ||
                c.crouch!=lastSent.crouch || c.menu!=lastSent.menu || c.vr!=lastSent.vr) return true;
            // Immediately transmit starts, stops and reversals. Analog stick jitter
            // and continuous movement stay on the regular pose cadence.
            int Direction(float x) => x>.08f ? 1 : x<-.08f ? -1 : 0;
            return Direction(c.forward)!=Direction(lastSent.forward) ||
                Direction(c.side)!=Direction(lastSent.side) || Direction(c.climb)!=Direction(lastSent.climb);
        }
        readonly (int seq, Vector3 p, bool climbing, int ride)[] history = new (int, Vector3, bool, int)[64];
        Simulation prediction;
        internal bool CanSee(Vector3 eye, Vector3 point) =>
            (Remote ? prediction : sim)?.Visible(eye,point) == true;
        Vector3 correction;
        float cameraOffset;
        public float CameraOffset => cameraOffset;
        float animationClock;
        internal float AnimationTime => Remote ? animationClock : State.elapsed + step;
        int swingSequence;
        float swingLeft;
        Vector3 swingTarget;
        I swingTool;

        // Keep visual time moving between 20 Hz snapshots. State.elapsed must
        // stay authoritative for packet ordering and simulation.
        void AdvanceVisuals(float dt, bool first, bool received, Controls input)
        {
            if (first || State.ended || State.elapsed-animationClock > .5f)
                animationClock = State.elapsed;
            else
            {
                float next = animationClock + dt;
                if (received)
                {
                    float limit = Math.Min(.012f, dt * .4f);
                    next += M.Clip(State.elapsed-next, -limit, limit);
                }
                animationClock = Math.Min(State.elapsed+.45f, next);
            }
            var h = Me;
            if (h == null || !h.Alive || h.climbing || State.ended)
            {
                swingSequence = 0;
                return;
            }
            swingLeft -= dt;
            if (h.held != swingTool || swingLeft < -.6f ||
                (h.ack >= swingSequence && h.actionTime <= 0))
                swingSequence = 0;
            if (input == null || input.vr || input.action != Act.Attack ||
                !Catalog.Axe(h.held) || h.cool > 0 || h.reload > 0 || swingSequence != 0) return;

            // Predict only the wind-up. The host decides hits, loot and felling.
            swingSequence = input.seq;
            swingTool = h.held;
            swingLeft = .4f;
            var tree = State.Look(h,Land).s;
            swingTarget = tree.id != 0 && tree.Tree && M.D(h.p,tree.pos) <= 2.25f
                ? Simulation.ChopPoint(h,tree) : Vector3.Zero;
        }
        internal float DisplayAction(Hunter h, out Vector3 target)
        {
            target = h.strike;
            if (Remote && h.id == id && swingSequence != 0 && h.held == swingTool)
            {
                if (h.ack < swingSequence) target = swingTarget;
                return Math.Max(0,swingLeft);
            }
            if (h.actionTime <= 0) return 0;
            return Math.Max(0,h.actionTime - (AnimationTime-State.elapsed));
        }
        void SmoothStep(float oldY, Hunter h)
        {
            float rise = h.p.Y - oldY;
            if (!h.freeFlight && !h.climbing && !h.Riding && h.fall == 0 && Math.Abs(rise) > .16f && Math.Abs(rise) <= .62f)
                cameraOffset = M.Clip(cameraOffset-rise,-.62f,.62f);
        }
        readonly Dictionary<int, (Vector3 p, float yaw, float gait, float rise, float air, float bank)> goals = new Dictionary<int, (Vector3, float, float, float, float, float)>();
        readonly Dictionary<int,(Vector3 eye, Vector3 hand, Vector3 off, float aimYaw, float aimPitch, float pitch)> tracking =
            new Dictionary<int,(Vector3,Vector3,Vector3,float,float,float)>();
        readonly Dictionary<int, Beast> previousAnimals = new Dictionary<int, Beast>();
        void ReceiveWorld(Run update)
        {
            Run previous = State;
            var before = Me;
            State = update;
            if (previous == null || Land == null || Land.seed != State.seed)
                Land = new Wilderness(State.seed,State.originalCamps,State.survey);
            prediction = new Simulation(State, Land);
            goals.Clear();
            tracking.Clear();
            float renderedY = (before?.p.Y ?? 0) + cameraOffset;
            cameraOffset = 0;
            if (previous == null || State.ended)
                return;
            var current = Me;
            // Compare the acknowledged input's original position rather than pulling
            // the player back toward an old coordinate every time a packet arrives.
            if (current!=null && before!=null && current.Alive && before.Alive &&
                (current.climbing || before.climbing || current.Riding || before.Riding))
            {
                correction=Vector3.Zero;
                var old=history[current.ack & 63];
                // Preserve a predicted climb/ride only when the authority agrees
                // with its mode and position at the acknowledged simulation step.
                bool cable=current.Riding && before.Riding && before.zipFrom==current.zipFrom && before.zipTo==current.zipTo;
                bool ladder=!current.Riding && !before.Riding;
                if(cable && Math.Abs(current.zipTime-before.zipTime)<.45f &&
                    Vector3.DistanceSquared(current.zipStart,before.zipStart)<.01f)
                {
                    // A snapshot is already behind the local trolley. Follow the same
                    // cable clock and ease in drift instead of snapping back per packet.
                    float drift=current.zipTime-before.zipTime;
                    current.zipTime=before.zipTime+M.Clip(drift,-.12f,.12f)*.06f;
                    current.p=before.p;
                }
                else if(current.ack>0 && old.seq==current.ack && old.climbing==current.climbing &&
                    old.ride==current.zipFrom && (cable || ladder) &&
                    Vector3.DistanceSquared(current.p,old.p)<(cable ? 1.6f : .16f) &&
                    Vector3.DistanceSquared(current.p,before.p)<(cable ? 100 : 6.25f))
                {
                    current.p=before.p;
                    current.fall=before.fall;
                    current.climbing=before.climbing;
                    current.ladder=before.ladder;
                    current.landing=before.landing;
                    current.climbBase=before.climbBase;
                    current.freeLadder=before.freeLadder;
                    current.climbNormal=before.climbNormal;
                    current.remount=before.remount;
                    if(cable) current.zipTime=before.zipTime;
                }
            }
            else if (current != null && before != null && current.Alive && before.Alive)
            {
                var old = history[current.ack & 63];
                bool matched = current.ack > 0 && old.seq == current.ack;
                bool waiting = sequence>0 && sequence<64 && current.ack==0;
                // Before the host receives our first pose, a spawn snapshot has
                // no corresponding movement to correct. Allow a bounded lead.
                Vector3 delta = matched ? current.p-old.p : waiting ? Vector3.Zero : current.p-before.p;
                if (jumpSequence>0 && current.ack>=jumpSequence) jumpSequence=0;
                bool pendingJump=jumpSequence>0 && sequence-jumpSequence<32;
                // Compare airborne snapshots at the acknowledged input. A
                // normal round trip at glider speed can exceed walking limits.
                bool gliding=before.flying && current.flying && matched;
                if(gliding && delta.LengthSquared()<16 && Vector3.DistanceSquared(current.p,before.p)<144 &&
                    Math.Abs(delta.Y)<.85f)
                {
                    correction=new Vector3(delta.X,0,delta.Z);
                    if(correction.LengthSquared()<.01f) correction=Vector3.Zero;
                    current.p=before.p;
                    current.p.Y+=delta.Y*.08f;
                    current.fall=before.fall;
                    current.glideYaw=before.glideYaw;
                    current.bank=before.bank;
                    current.glideSpeed=before.glideSpeed;
                    cameraOffset=renderedY-current.p.Y;
                }
                else if (delta.LengthSquared() < 2.25f && Vector3.DistanceSquared(current.p, before.p) < (matched || waiting ? 36f : 6.25f))
                {
                    // Quantization or tick-boundary noise should not move the camera.
                    correction = delta;
                    // Keep vertical velocity and elevation during a predicted jump. Resolve
                    // steps against the floor at the predicted XZ, not the host's older XZ.
                    correction.Y = 0;
                    if (correction.LengthSquared()<.000225f) correction=Vector3.Zero;
                    bool inAir = before.fall!=0 && (pendingJump || matched && Math.Abs(delta.Y)<.4f);
                    bool sameSlope=matched && Math.Abs(delta.Y)<.3f && before.fall==0 && current.fall==0;
                    if (inAir || sameSlope || Math.Abs(before.p.Y-current.p.Y)<.75f)
                    {
                        if (inAir || before.fall!=0 && Math.Abs(delta.Y)<.65f)
                        {
                            current.p.Y=before.p.Y;
                            current.fall=before.fall;
                        }
                        else if (current.fall==0)
                        {
                            float localFloor=prediction.Ground(before.p);
                            if (sameSlope && Math.Abs(localFloor-before.p.Y)<.3f || Math.Abs(localFloor-current.p.Y)<.62f) current.p.Y=localFloor;
                        }
                        if (Math.Abs(renderedY-current.p.Y)<.6f) cameraOffset=renderedY-current.p.Y;
                    }
                    current.p = new Vector3(before.p.X, current.p.Y, before.p.Z);
                    current.walk = before.walk;
                    current.lift = before.lift;
                    if (before.flying && current.flying)
                    {
                        current.bank=before.bank;
                        current.glideYaw=before.glideYaw;
                        current.glideSpeed=before.glideSpeed;
                    }
                }
                else
                    correction = Vector3.Zero;
            }
            else
                correction = Vector3.Zero;
            foreach (var h in State.players)
            {
                if (h.id == id)
                    continue;
                var last = previous.Find(h.id);
                if (last == null || Vector3.DistanceSquared(h.p, last.p) > 9)
                    continue;
                goals[-h.id] = (h.p, h.yaw, h.walk, 0, 0, 0);
                h.p = last.p;
                h.yaw = last.yaw;
                h.walk = last.walk;
                if (h.vr && last.vr && last.left==h.left)
                {
                    tracking[h.id]=(h.eye,h.hand,h.off,h.aimYaw,h.aimPitch,h.pitch);
                    h.eye=last.eye; h.hand=last.hand; h.off=last.off;
                    h.aimYaw=last.aimYaw; h.aimPitch=last.aimPitch; h.pitch=last.pitch;
                }
            }
            if (State.traveller != null && previous.traveller != null && State.traveller.id == previous.traveller.id &&
                Vector3.DistanceSquared(State.traveller.p,previous.traveller.p)<4)
            {
                var t = State.traveller;
                goals[int.MinValue] = (t.p,t.yaw,t.stride,0,0,0);
                t.p=previous.traveller.p; t.yaw=previous.traveller.yaw; t.stride=previous.traveller.stride;
            }
            foreach (var animal in previous.animals)
                previousAnimals[animal.id] = animal;
            foreach (var a in State.animals)
            {
                if (!previousAnimals.TryGetValue(a.id, out var last) || Vector3.DistanceSquared(a.p, last.p) > 16)
                    continue;
                goals[a.id] = (a.p, a.yaw, a.gait, a.raise, a.air, a.bank);
                a.air = last.air;
                a.bank = last.bank;
                a.p = last.p;
                a.yaw = last.yaw;
                a.gait = last.gait;
                a.raise = last.raise;
            }
            previousAnimals.Clear();
        }
        void Predict(Controls c, float dt)
        {
            if (State.ended)
                return;
            // Follow about 80% of a new pose within one 50 ms host interval.
            float blend = 1 - MathF.Exp(-dt * 32);
            foreach (var a in State.animals)
                if (goals.TryGetValue(a.id, out var goal))
                {
                    a.p = Vector3.Lerp(a.p, goal.p, blend);
                    a.yaw += M.Delta(a.yaw, goal.yaw) * blend;
                    a.gait = M.Mix(a.gait, goal.gait, blend);
                    a.raise = M.Mix(a.raise, goal.rise, blend);
                    a.air = M.Mix(a.air, goal.air, blend);
                    a.bank = M.Mix(a.bank, goal.bank, blend);
                }
            foreach (var h in State.players)
                if (goals.TryGetValue(-h.id, out var target))
                {
                    h.p = Vector3.Lerp(h.p, target.p, blend);
                    h.yaw += M.Delta(h.yaw, target.yaw) * blend;
                    h.walk = M.Mix(h.walk, target.gait, blend);
                    if (tracking.TryGetValue(h.id,out var pose))
                    {
                        h.eye=Vector3.Lerp(h.eye,pose.eye,blend);
                        h.hand=Vector3.Lerp(h.hand,pose.hand,blend);
                        h.off=Vector3.Lerp(h.off,pose.off,blend);
                        h.aimYaw+=M.Delta(h.aimYaw,pose.aimYaw)*blend;
                        h.aimPitch=M.Mix(h.aimPitch,pose.aimPitch,blend);
                        h.pitch=M.Mix(h.pitch,pose.pitch,blend);
                    }
                }
            if(State.traveller != null && goals.TryGetValue(int.MinValue,out var visitor))
            {
                var t=State.traveller;
                t.p=Vector3.Lerp(t.p,visitor.p,blend);
                t.yaw+=M.Delta(t.yaw,visitor.yaw)*blend;
                t.stride=M.Mix(t.stride,visitor.gait,blend);
            }
            var me = Me;
            if (!me.Alive || !c.Valid())
                return;
            var start = me.p;
            bool grounded = me.fall == 0 && !me.climbing && !me.Riding;
            if(me.climbing || me.Riding) correction=Vector3.Zero;
            if (correction != Vector3.Zero)
            {
                var shift = correction * (1 - MathF.Exp(-dt * (me.flying ? 3 : 9)));
                if(me.flying && shift.LengthSquared()>dt*dt*9)
                    shift=Vector3.Normalize(shift)*(dt*3);
                correction -= shift;
                prediction.Slide(me,shift);
                // Record only movement that actually cleared walls and door frames.
                var applied = me.p - start;
                applied.Y = 0;
                for (int n = 0; n < history.Length; n++)
                    if (history[n].seq >= me.ack)
                        history[n].p += applied;
            }
            if(me.climbing && (c.action==Act.Jump || c.action==Act.Use))
            {
                me.climbing=false;
                me.remount=c.action==Act.Jump ? .65f : .35f;
            }
            else if (!me.Riding && c.action == Act.Jump && me.fall == 0)
            {
                me.fall = 5.3f;
                jumpSequence = c.seq;
            }
            while (dt > .00001f)
            {
                float sub = Math.Min(.025f, dt);
                dt -= sub;
                me.walk += prediction.Locomotion(me, c, sub, false, out _);
            }
            if (grounded) SmoothStep(start.Y,me);
        }
        public void Update(float dt, Controls c, bool pause = false)
        {
            for (int i=1; i<gestures.Length; i++)
                if (gestures[i] != null && (gestureAge[i] += dt) > (gestures[i].sound == Sfx.load ? 1.55f : .52f))
                    gestures[i] = null;
            if (!pause) cameraOffset *= MathF.Exp(-dt * 14);
            if (Remote)
            {
                bool first = State == null;
                Run latest = null;
                while (incoming.TryDequeue(out var f))
                {
                    if (f.fail != null)
                    {
                        error = f.fail;
                        continue;
                    }
                    if (f.id != 0)
                        id = f.id;
                    if (first && latest == null && f.run != null)
                    {
                        orderedAudio = f.cues != null;
                        lastCue = f.run.serial - 1;
                    }
                    if (f.cues != null)
                        foreach (var cue in f.cues) AcceptSound(cue);
                    if (f.run != null)
                    {
                        // Several frames may have queued during connection.
                        if(f.run.survey==null)f.run.survey=latest?.survey ?? State?.survey;
                        if (!orderedAudio)
                            foreach (var cue in f.run.sounds) AcceptSound(cue);
                        // Discard late snapshots without discarding a reliable join,
                        // scoreboard or voice packet that arrived with them.
                        if (f.run.elapsed >= ((latest ?? State)?.elapsed ?? 0))
                            latest = f.run;
                    }
                    if (f.board != null)
                        scores = f.board;
                }
                if (latest != null)
                {
                    if (latest.Find(id) == null) { error = "Invalid party roster"; return; }
                    ReceiveWorld(latest);
                }
                while (receivedSpeech.TryDequeue(out var speech))
                    if (speech.Audible(Me)) audio?.Invoke(speech.Playback());
                if (Me != null && c != null)
                {
                    sendIn -= dt;
                    bool send = sendIn<=0 || MotionEdge(c);
                    if (send)
                    {
                        // Carry fractional time across frames instead of rounding
                        // the send interval up by a whole render frame every time.
                        sendIn = Math.Max(0, Math.Min(0, sendIn) + .030f);
                        c.seq = ++sequence;
                        lastSent = c.Copy();
                        client?.Input(c);
                    }
                    Predict(c, Math.Min(.1f, dt));
                    // The host acknowledges a pose after applying its tick. Saving
                    // the pre-move position here adds a forward shove on each ack.
                    if (send) history[sequence & 63] = (sequence, Me.p, Me.climbing, Me.zipFrom);
                    Me.yaw = c.yaw;
                    Me.pitch = c.pitch;
                    Me.hand = c.hand;
                    Me.off = c.off;
                    Me.eye = c.eye;
                    Me.vr = c.vr;
                    Me.left = c.left;
                    Me.fingers = c.fingers;
                    Me.support = c.support;
                    Me.aimYaw = c.aimY;
                    Me.aimPitch = c.aimP;
                    Me.aiming = c.aiming;
                    Me.moving = Math.Abs(c.forward)+Math.Abs(c.side)>.1f;
                }
                if (State != null) AdvanceVisuals(dt, first, latest != null, c);
                return;
            }
            if (State == null)
                return;
            if (Serving)
                Pump();
            if (pause && !Serving)
                return;
            if (c != null && id > 0 && c.Valid())
                SetInput(id, c);
            step += Math.Min(dt, .25f);
            while (step >= .025f)
            {
                var local = Me;
                sampledFeet = local != null;
                if (sampledFeet) previousFeet = local.p;
                bool grounded = local != null && !local.freeFlight && !local.climbing && !local.Riding && local.fall == 0;
                Dispatch();
                sim.Tick(.025f);
                if (grounded) SmoothStep(previousFeet.Y,local);
                step -= .025f;
            }
            // Mouse look should follow the display even between 40 Hz simulation steps.
            if (c != null && !c.vr && Me is Hunter viewer && c.Valid())
            {
                viewer.yaw = c.yaw;
                viewer.pitch = c.pitch;
            }
            if (State.ended && !recorded)
            {
                recorded = true;
                scores.Add(new Record { seed = State.seed, days = State.day - 1, date = DateTime.UtcNow.Ticks, players = State.players.Select(p => p.name).ToArray() });
                scores = scores.OrderByDescending(r => r.days).ThenByDescending(r => r.date).Take(500).ToList();
                Codec.Save(boardPath, scores);
                if (File.Exists(path))
                    File.Delete(path);
                snapshot = 0;
            }
            // Share each action once through the ordered link. Keep snapshot
            // history for visual effects and clients predating ordered audio.
            List<Cue> batch = null;
            foreach (var cue in State.sounds)
                if (AcceptSound(cue))
                {
                    if (Serving && members.Count != 0)
                    {
                        (batch ??= new List<Cue>()).Add(cue);
                        if (batch.Count == 64) BroadcastSounds(batch);
                    }
                    if (cue.sound == Sfx.mimic && echoes.Count > 0)
                    {
                        var clips = echoes.Values.First();
                        var bytes = clips.SelectMany(x => x).Take(48000).ToArray();
                        Broadcast(new Speech { echo = true, clip = bytes, pos = cue.p });
                    }
                }
            if (batch != null && batch.Count > 0) BroadcastSounds(batch);
            if (Serving && (snapshot -= dt) <= 0 && members.Count != 0)
            {
                snapshot = Math.Max(0, snapshot + .05f);
                sender.Offer(new Frame { run = State, board = State.ended ? scores.Take(40).ToList() : null },
                    members.Where(e => e.Value>0).Select(e => e.Key).ToArray());
            }
            if ((autosave -= dt) <= 0)
            {
                Checkpoint();
                autosave = 30;
            }
        }
        public void Checkpoint()
        {
            if (sim != null && !State.ended)
                Codec.Save(path, save);
        }
        public void Dispose()
        {
            quit = true;
            client?.Dispose();
            server?.Stop();
            while (connections.TryDequeue(out var socket)) socket.Dispose();
            foreach (var l in members.Keys)
                l.Dispose();
            echoes.Clear();
            if (sim != null)
                Checkpoint();
        }
    }
}

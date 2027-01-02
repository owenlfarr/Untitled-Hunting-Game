using System;
using System.Collections.Generic;
using System.Numerics;
using System.Linq;
using System.IO;
using static System.MathF;
using static Ridge.M;
namespace Ridge
{
    public enum Page
    {
        Title, Play, Join, Options, Records, Guide, Pack, Craft, Build, Cache, Pause, End, Wait, Confirm, Map, Zip, Spawn, Furnace
    }
    public class Prefs
    {
        public string name = "Ranger", friends = "";
        public float sound = .75f, sensitivity = 1, height = 0, handPitch;
        public bool blur = true;
        public int hotbarSeed, seenMonsters;
        public I[] hotbar = new I[6];
        public int pinSeed, pinIndex;
        public Vector3[] pins = new Vector3[3];
        public bool[] pinned = new bool[3];
        public bool left, comfort = true, smooth, seated, voice, allowEcho, mute, low;
    }
    // One wire format for the Windows and Quest microphones. Hardware is usually
    // 48 kHz and may expose several interleaved channels even for a headset.
    public static class VoicePcm
    {
        public const int Rate = 12000, Samples = 480;
        public const float Range = 28f;
        public static float Gain(float metres)
        {
            float t = Sat((metres - 3) / (Range - 3));
            return (1 - t) * (1 - t);
        }
        public static byte[] Packet(float[] input, int channels)
        {
            int frames = input.Length / channels;
            var packet = new byte[Samples * 2];
            for (int i = 0; i < Samples; i++)
            {
                int first = i * frames / Samples;
                int end = Math.Max(first + 1, (i + 1) * frames / Samples);
                float v = 0;
                for (int j = first * channels; j < end * channels; j++) v += input[j];
                short n = (short)(Clip(v / ((end - first) * channels), -1, 1) * 32767);
                packet[2 * i] = (byte)n;
                packet[2 * i + 1] = (byte)(n >> 8);
            }
            return packet;
        }
    }
    // One short queue per talker absorbs network bursts. Both audio backends
    // consume the same samples continuously, even when rendering stalls.
    public sealed class VoicePlayback
    {
        sealed class Channel
        {
            public int sender, head, count;
            public float fraction, left, right, speed;
            public float[] data = new float[VoicePcm.Samples * 7];
        }
        readonly List<Channel> streams = new List<Channel>();
        public void Clear()
        {
            lock (streams) streams.Clear();
        }
        public void Push(Speech sp, Vector3 eye, Vector3 direction)
        {
            if (sp?.clip == null || sp.clip.Length < 2) return;
            var delta = sp.pos - eye;
            float gain = VoicePcm.Gain(delta.Length());
            if (gain <= 0) return;
            float side = Vector3.Dot(Safe(Vector3.Cross(Vector3.UnitY, direction)), Safe(delta));
            int sender = sp.echo ? -1 : sp.sender;
            lock (streams)
            {
                Channel talker = null, free = null;
                foreach (var stream in streams)
                {
                    if (stream.sender == sender) { talker = stream; break; }
                    if (stream.count == 0) free = stream;
                }
                if (talker == null)
                {
                    if (free != null) talker = free;
                    else if (streams.Count < 9) streams.Add(talker = new Channel());
                    else return;
                    talker.sender = sender;
                    // Mimic playback can arrive as one longer clip.
                    int length = VoicePcm.Samples * (sp.echo ? 16 : 7);
                    if (talker.data.Length != length) talker.data = new float[length];
                }
                talker.left = gain * (1 - .85f * Max(0, side));
                talker.right = gain * (1 + .85f * Min(0, side));
                talker.speed = sp.echo ? .8f : 1;
                var data = talker.data;
                if (talker.count == 0)
                {
                    talker.head = 0;
                    talker.fraction = 0;
                    talker.count = VoicePcm.Samples;
                    Array.Clear(data, 0, talker.count);
                }
                int tail = (talker.head + talker.count) % data.Length;
                for (int i = 0; i + 1 < sp.clip.Length; i += 2)
                {
                    data[tail] = (short)(sp.clip[i] | sp.clip[i + 1] << 8) / 32768f;
                    tail = (tail + 1) % data.Length;
                    if (talker.count < data.Length) talker.count++;
                    else talker.head = tail;
                }
            }
        }
        public void Read(float[] output, int channels, int rate)
        {
            Array.Clear(output, 0, output.Length);
            lock (streams)
            {
                foreach (var stream in streams)
                {
                    var data = stream.data;
                    float step = VoicePcm.Rate * stream.speed / rate;
                    for (int i = 0; i < output.Length && stream.count > 0; i += channels)
                    {
                        float sample = data[stream.head];
                        if (stream.count > 1)
                            sample += (data[(stream.head + 1) % data.Length] - sample) * stream.fraction;
                        output[i] = Clip(output[i] + sample * stream.left, -1, 1);
                        if (channels > 1)
                            output[i + 1] = Clip(output[i + 1] + sample * stream.right, -1, 1);
                        stream.fraction += step;
                        int used = Math.Min(stream.count, (int)stream.fraction);
                        stream.fraction -= used;
                        stream.head = (stream.head + used) % data.Length;
                        stream.count -= used;
                    }
                }
            }
        }
    }
    public class Keys
    {
        public float x, y, mx, my, dx, dy, wheel;
        public bool click, right, held, shift, duck, tab, craft, build, interact, light, reload, back, accept, cancel, attackUp,
            repair, upgrade, salvage, jump, prev, next, ptt, del, useWater, useFood, heal, vr, drop, menu, grip, openPack, map, watch, spawn, devNight;
        public int number, fingers, supportCurl; public float climb;
        public string typed = "";
        public float yaw, tilt, aimYaw, aimTilt, draw, squeeze, auxSqueeze;
        public bool ammo, jumpHeld;
        public Vector3 belt;
        public Vector3 hand, other, eye, bladeFrom, bladeTo;
        public Matrix4x4? pose, support;
    }
    public partial class Game : IDisposable
    {
        public Session session;
        internal bool devTimber = Environment.GetEnvironmentVariable("HUSHRIDGE_DEV_TIMBER") != "0";
        public Page page = Page.Title;
        public Page backPage = Page.Title;
        public Prefs settings = new Prefs();
        public Simulation backdrop;
        public readonly View view = new View();
        public readonly List<Print> ui = new List<Print>();
        public Vector3? renderBase;
        public bool exit, zoom, vr, voiceDown, replaceAsHost;
        // Push-to-talk never opens the device outside a live multiplayer session.
        public bool micActive;
        public string micError;
        public bool VoiceParty => Live && (session.Remote || session.Serving);
        public string MicLabel => !settings.voice ? "MIC OFF / OPTIONS" :
            !string.IsNullOrEmpty(micError) ? micError :
            voiceDown ? micActive ? "MIC ON" : "MIC STARTING" :
            vr ? "HOLD OFF-HAND TRIGGER" : "HOLD V TO TALK";
        public int plan = -1, rot, select, field;
        K trophySpecies;
        public K spawnKind = K.Buck;
        public bool spawnMonsters;
        public float yaw, pitch, now, pull, toastTime;
        public string toast = "", status = "";
        public Keys k = new Keys(); Controls cmd;
        public int focusPlayer;
        public string root;
        public Action<Speech> speech;
        public Run S => session.State;
        public Hunter Self => session.Me;
        public Hunter POV => Self != null && Self.dead && S.players.Any(m => m.Alive && m.online) ? S.players.First(m => m.Alive && m.online) : Self;
        public bool Captured => page == Page.Play;
        public bool Live => S != null && Self != null;
        public float blink; float recoil, heldRepeat, jumpWindow;
        public string config => Path.Combine(root, "options.json");
        public Game(string path)
        {
            root = path;
            Fresh();
            if (File.Exists(config))
                try
                {
                    settings = Codec.Decode<Prefs>(File.ReadAllText(config)) ?? new Prefs();
                }
                catch { }
            if (settings.hotbar == null || settings.hotbar.Length != 6) settings.hotbar = new I[6];
            for (int slot = 0; slot < 6; slot++)
            {
                var it = settings.hotbar[slot];
                if (it < I.None || it >= I.Count || Array.IndexOf(settings.hotbar,it) != slot)
                    settings.hotbar[slot] = I.None;
            }
            if (settings.pinIndex < 0 || settings.pinIndex >= 3 || settings.pins?.Length != 3 || settings.pinned?.Length != 3)
            {
                settings.pinIndex = 0;
                settings.pins = new Vector3[3];
                settings.pinned = new bool[3];
            }
            backdrop = new Simulation(7524);
            backdrop.Join("Ranger");
            backdrop.s.animals.Clear();
            backdrop.AddAnimal(K.Hollow,Vector3.Zero);
            backdrop.AddAnimal(K.Elk,Vector3.Zero);
            var a = backdrop.s.animals[0];
            a.p = backdrop.land.Point(.64f, 4.73f);
            a.yaw = -1.78f;
            a.kind = K.Hollow;
            backdrop.s.clock = 166;
            backdrop.s.animals[1].p=backdrop.land.Point(-9,11);
            for(int j=0;j<2;j++)
            {
                var p=backdrop.land.Point(j==0?1.05f:6.7f,j==0?9.2f:10.7f);
                titleTrees[j]=new Spot(51+j,j==0?Node.Oak:Node.Pine,p,1.28f);
                backdrop.AddAnimal(j==0?K.Hidebehind:K.Watcher,p);
            }
        }
        void Fresh()
        {
            vrRideFrom=vrRideTo=0;
            CloseLobby();
            session?.Dispose();
            session = new Session(root);
            voiceDown = micActive = false;
            micError = null;
            session.audio = x => { if (!settings.mute) speech?.Invoke(x); };
            CancelHotbarEdit();
            matched = 0;
            heldRepeat = 0;
            visit = -1;
            plan = -1;
            rot = 0;
            pull = 0;
            zoom = false;
        }
        public void Dispose()
        {
            CloseLobby();
            Codec.Save(config, settings);
            session.Dispose();
        }
        void EnterWorld(bool resume)
        {
            jumpWindow = 0;
            // Shortcuts are local to the current expedition. A replay with the same
            // seed is also a fresh world. Keep depleted shortcuts during normal play.
            CancelHotbarEdit();
            var row=settings.hotbar;
            if(!session.Remote && session.save!=null)
            {
                var saved=session.save.hotbar;
                if(resume && saved!=null && saved.Length==row.Length)
                {
                    Array.Copy(saved,row,row.Length);
                    settings.hotbarSeed=S.seed;
                }
                session.save.hotbar=row;
            }
            for(int j=0;j<row.Length;j++)
                if(row[j]<I.None || row[j]>=I.Count || !resume || settings.hotbarSeed!=S.seed || row[j]!=I.None && Self.bag[row[j]]<=0)
                    row[j]=I.None;
            settings.hotbarSeed=S.seed;
            Codec.Save(config,settings);
        }
        public void Start(bool host, bool resume = false, int seed = 0, bool creative = false)
        {
            try
            {
                if (session.IsGame || session.Remote)
                    Fresh();
                if (host && (!OpenLobby() || !lobby.ready)) { page = Page.Join; return; }
                session.Start(settings.name, host, resume, seed, host && publicHost ? Lobby.Public : null, host, creative);
                if (host) lobby.Host(session);
                EnterWorld(resume);
                yaw = Self.yaw;
                pitch = Self.pitch;
                page = Page.Play;
                status = "";
            }
            catch (Exception e) { Fresh(); status = "Could not start  /  " + e.Message; page = Page.Title; }
        }
        void Leave()
        {
            vrRideFrom=vrRideTo=0;
            Fresh();
            page = Page.Title;
            status = "";
        }
        readonly Spot[] titleTrees=new Spot[2];
        float titleAge;
        public float NightReveal {get; private set;}
        public bool TitleScore => !Live && page==Page.Title;
        void TitleScene()
        {
            // A single brief cut, with softened edges and long uneven pauses.
            float phase=titleAge%61;
            float since=phase>=46.4f?phase-46.4f:phase>=22.7f?phase-22.7f:phase-5.6f;
            NightReveal=TitleScore?Ease(Sat(Min(since/.075f,(.57f-since)/.13f))):0;
            backdrop.s.clock=Mix(166,484,NightReveal);
            var deer=backdrop.s.animals[0];
            deer.raise=NightReveal;
            deer.grazing=false;
            if(!vr)
            {
                deer.p=backdrop.land.Point(.64f,4.73f);
                deer.yaw=-1.78f;
            }
            for(int j=0;j<2;j++)
            {
                var creature=backdrop.s.animals[j+2];
                var tree=titleTrees[j];
                var away=Safe(tree.pos-V(-1.44f,tree.pos.Y,.41f));
                var side=Vector3.Cross(Up,away)*(j==0?1:-1);
                float t=since-(j==0?1.25f:5.3f);
                float peek=TitleScore?Ease(Sat(Min(t/.95f,(3.25f-t)/.42f))):0;
                float visible=Max(peek,NightReveal);
                creature.p=tree.pos+away*.79f+side*(visible*.59f);
                creature.p.Y=tree.pos.Y;
                creature.yaw=Angle(-away);
                creature.reveal=visible;
            }
        }
        public void Prepare()
        {
            bool menu = !Live;
            var a = backdrop.s.animals[0];
            if (vr && menu)
            {
                float phase = now % 22;
                a.kind = K.Hollow;
                a.p = backdrop.land.Point(7.5f - .51f*phase, 6.1f);
                a.yaw = -PI/2; a.gait = now * 3;
                var deer = backdrop.s.animals[1];
                deer.kind = K.Elk;
                deer.p = backdrop.land.Point(-10 + phase*.73f, 10.5f);
                deer.yaw = PI/2; deer.gait = now*4;
            }
            if(menu)TitleScene();
            view.titleTrees=menu?titleTrees:null;
            view.titleNight=menu?NightReveal:0;
            view.party = menu ? null : session;
            view.xr = vr;
            renderBase = null;
            view.Begin(menu ? backdrop.s : S, menu ? backdrop.land : session.Land, menu ? backdrop.s.players[0] : POV, now, menu, settings.low, zoom);
            if (!menu) view.animationTime = session.AnimationTime;
            if (!vr && !menu && POV==Self)
            {
                var delta = session.RenderFeet - Self.p;
                if (Abs(session.CameraOffset) > .001f) delta.Y = 0;
                view.eye += delta + Up * session.CameraOffset;
            }
        }
        public void Paint()
        {
            view.blur = settings.blur && !vr;
            view.leftHand = settings.left;
            view.squeeze = k.squeeze;
            view.auxSqueeze = k.auxSqueeze;
            view.carryingAmmo = k.ammo;
            view.belt = k.belt;
            view.supportPose = k.support;
            var model = !Live ? backdrop.s.players[0] : POV;
            bool tracked = vr && Live && model == Self;
            if (Live)
            {
                float action = session.DisplayAction(model, out var strike);
                if (tracked || action > 0 || model.actionTime > 0)
                {
                    model = model.PresentationCopy();
                    model.actionTime = action;
                    model.strike = strike;
                }
            }
            if (tracked)
            {
                // Use this frame's tracked hands even between ticks and server snapshots.
                model.p = renderBase ?? session.RenderFeet;
                model.vr = true;
                model.left = settings.left;
                model.eye = k.eye;
                model.hand = k.hand;
                model.off = k.other;
                model.fingers = k.fingers;
                model.support = k.supportCurl;
                model.yaw = k.yaw;
                model.pitch = k.tilt;
                model.aimYaw = k.aimYaw;
                model.aimPitch = k.aimTilt;
            }
            view.Render(model, plan, rot, pull, zoom, page == Page.Pack, null, k.pose,trophySpecies);
        }
        void Send(Act a, int arg = 0)
        {
            cmd.action = a;
            cmd.arg = arg;
            cmd.rot = rot;
        }
        public void Step(Keys input, float dt)
        {
            if(page==Page.Play || !Live)selectedContainer=null;
            jumpWindow = page == Page.Play ? Max(0, jumpWindow - dt) : 0;
            dt = Min(.23f, dt);
            k = input;
            vr = k.vr;
            now += dt;
            titleAge=TitleScore?titleAge+dt:0;
            if(!TitleScore)NightReveal=0;
            UpdateLobby();
            // Temporary DLC playtest shortcuts. Keep timber in one stack.
            if (Live && !session.Remote && !session.ranked)
            {
                if (Captured && k.devNight && !S.Night) S.clock = 360;
                if (devTimber)
                    foreach (var hunter in S.players)
                        if (hunter.online && hunter.Alive && hunter.bag[I.Wood] < 99)
                            hunter.bag.Give(I.Wood, 99 - hunter.bag[I.Wood]);
            }
            toastTime -= dt;
            ui.Clear();
            cmd = new Controls();
            if (page != Page.Play || k.back || k.tab || k.cancel) matched = 0;
            zoom = false;
            if (page == Page.Play && Live)
            {
                if (k.back || k.cancel)
                {
                    if (plan >= 0)
                        plan = -1;
                    else
                        page = Page.Pause;
                }
                else if (k.map)
                    page = Page.Map;
                else if (k.spawn && S.creative && !session.Remote)
                    page = Page.Spawn;
                else if (k.tab || k.openPack)
                {
                    page = Page.Pack;
                    select = 0;
                }
                else if (k.craft)
                {
                    page = Page.Craft;
                    select = 0;
                }
                else if (k.build)
                {
                    page = Page.Build;
                    select = 0;
                    plan = -1;
                }
                else if (Self.Alive)
                    Play(dt);
            }
            else if (k.back || k.cancel || k.interact && (page==Page.Cache || page==Page.Craft || page==Page.Pack || page==Page.Build || page==Page.Zip || page==Page.Spawn || page==Page.Furnace))
            {
                if (page == Page.Wait) ReturnToBrowser("");
                else if (page == Page.Join || page == Page.Confirm)
                {
                    page = page==Page.Confirm && replaceAsHost ? Page.Join : Page.Title;
                    status = "";
                }
                else if (page == Page.End)
                    Leave();
                else if (page == Page.Guide || page == Page.Records || page == Page.Options)
                {
                    if (page == Page.Guide) leaf=-1;
                    Codec.Save(config, settings);
                    page = backPage;
                }
                else if (Live)
                    page = Page.Play;
            }
            else if (page == Page.Map && k.map)
                page = Page.Play;
            else if (Live && (k.tab || k.craft || k.build || k.openPack))
            {
                var p = k.craft ? Page.Craft : k.build ? Page.Build : Page.Pack;
                page = page == p ? Page.Play : p;
            }
            if (vr)
            {
                yaw = k.yaw;
                pitch = k.tilt;
                cmd.hand = k.hand;
                cmd.bladeFrom = k.bladeFrom;
                cmd.bladeTo = k.bladeTo;
                cmd.off = k.other;
                cmd.eye = k.eye;
                cmd.aimP = k.aimTilt;
                cmd.aimY = k.aimYaw;
                cmd.vr = true;
                cmd.left = settings.left;
                cmd.fingers = k.fingers | ((int)Round(k.squeeze*4)<<4);
                cmd.support = k.supportCurl | ((int)Round(k.auxSqueeze*4)<<4);
                cmd.climb = k.climb;
            }
            cmd.menu = page != Page.Play;
            cmd.aiming = zoom || k.right || pull > .38f;
            cmd.yaw = yaw;
            cmd.pitch = pitch;
            voiceDown = settings.voice && VoiceParty && k.ptt && Captured && Self.Alive;
            var prior = page;
            if (page != Page.Pack) CancelHotbarEdit();
            if (page != Page.Furnace) furnaceDrag=-1;
            if(page!=Page.Craft && page!=Page.Build && page!=Page.Cache)vrRecipeDrag=-1;
            Layout();
            if (prior == Page.Pack && page != Page.Pack) CancelHotbarEdit();
            if (page == Page.Title || page == Page.Confirm && !replaceAsHost || (Live && S.ended)) CloseLobby();
            if (session.Remote || Live)
            {
                if (prior != Page.Play)
                {
                    cmd.side = cmd.forward = 0;
                }
                session.Update(dt, cmd, !session.Serving && (page == Page.Pause || page == Page.Options || page == Page.Guide));
                if (page == Page.Wait && Live)
                {
                    EnterWorld(false);
                    yaw = Self.yaw;
                    pitch = Self.pitch;
                    page = Page.Play;
                }
                if (Live && page == Page.Play && Self.Alive) ObserveMonsters();
                if (Live && S.ended)
                    page = Page.End;
                if (session.error.Length > 0 && session.Remote && page != Page.End)
                {
                    string e = session.error;
                    ReturnToBrowser(e);
                }
            }
        }
        public static I[] Quick = { I.Axe, I.Knife, I.Bow, I.Rifle, I.Shotgun, I.Glass, I.Lamp, I.Torch, I.Spear, I.Rod, I.IronAxe, I.SteelAxe, I.Pickaxe, I.Sickle, I.IronPick, I.Crossbow, I.Pike, I.Club, I.TrailRifle, I.Lever, I.Single };
        int visit = -1, matched;
        internal bool MarkVisitor(Traveller trader, string typed)
        {
            const string sequence = "321go";
            if (trader == null || trader.leaving || trader.change > 0 || visit != trader.id)
            {
                matched = 0;
                visit = trader?.id ?? -1;
            }
            if (trader == null || trader.leaving || trader.change > 0 || string.IsNullOrEmpty(typed)) return false;
            foreach (char key in typed)
            {
                char ch = char.ToLowerInvariant(key);
                matched = ch == sequence[matched] ? matched + 1 : ch == sequence[0] ? 1 : 0;
                if (matched == sequence.Length) { matched = 0; return true; }
            }
            return false;
        }
        Vector3? selectedContainer;
        Piece MenuPiece(B kind)
        {
            if(selectedContainer is Vector3 anchor)
                return S.structures.Find(b=>b.kind==kind && b.hp>0 && b.p==anchor && Vector3.Distance(Self.p,b.p)<3.95f);
            return S.ContainerFocus(Self,session.Land,kind);
        }
        void Play(float dt)
        {
            var h = Self;
            heldRepeat = k.held ? Max(0,heldRepeat-dt) : 0;
            if(vr && vrRideFrom!=0 && !h.Riding)
            {
                var from=S.Post(vrRideFrom);
                if(from==null || !S.Linked(vrRideFrom,vrRideTo) || Vector3.Distance(from.p,h.p)>3.6f)
                    vrRideFrom=vrRideTo=0;
                else if(k.squeeze>.3f && k.auxSqueeze>.3f &&
                        Zipline.GrabBar(from,h.p+k.hand,h.p+k.other))
                {
                    Send(Act.ZipRide);
                    cmd.post=vrRideFrom;cmd.destination=vrRideTo;
                    vrRideFrom=vrRideTo=0;
                    return;
                }
                else if(k.interact) k.interact=false;
            }
            yaw += k.dx * .00255f * settings.sensitivity;
            pitch = Clip(pitch - k.dy * .00255f * settings.sensitivity, -1.49f, 1.49f);
            if(h.Riding)
            {
                jumpWindow = 0;
                if(k.interact) Send(Act.Use);
                return;
            }
            if (!vr && k.click && Catalog.Gun(h.held) && h.reload <= 0 && h.cool <= 0 && Belt.Loaded(h) > 0)
                recoil = Catalog.Scatter(h.held) ? .097f : h.held==I.TrailRifle ? .032f : .064f;
            if (!vr && recoil > 0)
            {
                float rise = recoil * (1 - Exp(-dt * 19));
                recoil -= rise;
                pitch = Min(pitch + rise, 1.49f);
            }
            cmd.side = k.x;
            cmd.forward = k.y;
            cmd.sprint = k.shift;
            cmd.crouch = k.duck;
            if (S.creative && !vr)
            {
                cmd.flyUp = k.jumpHeld;
                cmd.flyDown = k.duck;
                if (k.jump)
                {
                    cmd.toggleFlight = jumpWindow > 0;
                    jumpWindow = cmd.toggleFlight ? 0 : .32f;
                    if (cmd.toggleFlight)
                    {
                        Send(Act.Jump);
                        return;
                    }
                }
            }
            if (MarkVisitor(S.traveller, k.typed))
            {
                cmd.visitor = S.traveller.id;
                Send(Act.MarkTrader);
                return;
            }
            if (k.jump && !h.freeFlight)
                Send(Act.Jump);
            var slots = settings.hotbar;
            if (k.number > 0 && k.number <= slots.Length)
            {
                var chosen = slots[k.number - 1];
                if (chosen != I.None && h.bag[chosen] > 0)
                {
                    plan = -1;
                    Send(Act.Equip, (int)chosen);
                    return;
                }
                h.Say(chosen == I.None ? "Open your pack to assign slot " + k.number : "Out of " + Catalog.Name(chosen));
            }
            if (k.useWater)
                Send(Act.Equip, (int)I.Water);
            if (k.heal)
                Send(Act.Equip, (int)I.Wrap);
            if (k.useFood && matched != 4)
                Send(Act.Equip, (int)(h.bag[I.Stew]>0 ? I.Stew : h.bag[I.Haunch]>0 ? I.Haunch : h.bag[I.Fillet]>0 ? I.Fillet : h.bag[I.RoastBird]>0 ? I.RoastBird : h.bag[I.Steak] > 0 ? I.Steak : h.bag[I.Jerky] > 0 ? I.Jerky : h.bag[I.Corn]>0 ? I.Corn : h.bag[I.Bean]>0 ? I.Bean : h.bag[I.Squash]>0 ? I.Squash : I.Berry));
            if (k.light)
                Send(Act.Light);
            if (k.repair)
                Send(Act.Repair);
            if (k.upgrade)
                Send(Act.Upgrade);
            if (k.salvage)
                Send(Act.Salvage);
            if(k.interact) plan=-1;
            if (plan >= 0)
            {
                if (k.right || k.reload || k.wheel != 0)
                    rot = (rot + 1) % 4;
                if (k.click)
                    Send(plan==(int)B.Trophy?Act.Mount:Act.Place,plan==(int)B.Trophy?(int)trophySpecies:plan);
                return;
            }
            if (k.wheel != 0 || k.next || k.prev)
            {
                // Keep controller cycling available before any tools are pinned.
                if (vr && !slots.Any(it => Catalog.Tool(it) && h.bag[it]>0)) slots = Quick;
                int i = Array.IndexOf(slots, h.held);
                int direction = k.wheel > 0 || k.prev ? -1 : 1;
                if (i < 0 && direction < 0) i = 0;
                for (int j = 0; j < slots.Length; j++)
                {
                    i = (i + direction + slots.Length) % slots.Length;
                    if (slots[i] != I.None && h.bag[slots[i]] > 0 && Catalog.Tool(slots[i]))
                    {
                        Send(Act.Equip, (int)slots[i]);
                        break;
                    }
                }
            }
            if (k.interact)
            {
                var pointer=h.PresentationCopy();
                pointer.yaw=vr?k.yaw:yaw;pointer.pitch=vr?k.tilt:pitch;
                if(vr){pointer.hand=k.hand;pointer.eye=k.eye;pointer.aimYaw=k.aimYaw;pointer.aimPitch=k.aimTilt;}
                var t = S.Look(pointer, session.Land);
                if (S.FieldPrompt(pointer,session.Land,out _,out _)!=null || S.FacingTrader(pointer)) Send(Act.Use);
                else if (t.piece?.kind==B.ZipPost)
                {
                    page=Page.Zip;
                    zipMenu=t.piece.postId;
                    zipTarget=0;
                    zipChart.Clear();
                }
                else if (t.piece?.kind == B.Chest)
                {
                    Send(Act.Use);
                    selectedContainer=t.piece.p;
                    page = Page.Cache;
                    select = 0;
                }
                else if(t.piece?.kind == B.Furnace)
                {
                    selectedContainer=t.piece.p;
                    Send(Act.Use);page=Page.Furnace;
                }
                else if (t.piece?.kind == B.Bench)
                {
                    page = Page.Craft;
                    select = 0;
                }
                else
                    Send(Act.Use);
                return;
            }
            if (k.reload)
            {
                Send(Act.Reload, vr ? (int)h.held : 0);
                return;
            }
            zoom = !vr && k.right && (h.held==I.Camera || h.held == I.Glass || Catalog.Ranged(h.held));
            if (h.held == I.Bow)
            {
                if (k.held)
                    pull = vr ? k.draw : Min(1, pull + dt * 1.32f);
                cmd.draw = pull;
                if (k.attackUp)
                {
                    if (pull > .09f)
                        Send(Act.Attack);
                    pull = 0;
                }
            }
            else
            {
                pull = 0;
                // A held button is not a new attack edge on every render frame.
                if (k.click || k.held && !vr && heldRepeat <= 0 && h.cool <= 0 &&
                    Catalog.Melee(h.held) && !(Catalog.Axe(h.held) && S.Target(h) != null))
                {
                    Send(Act.Attack);
                    heldRepeat = .10f;
                }
            }
        }
    }
}

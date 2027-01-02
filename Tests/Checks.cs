using System;
using System.Linq;
using System.IO;
using System.Threading;
using System.Numerics;
using static Ridge.M;
namespace Ridge
{
    public static partial class Checks
    {
        static int passed;
        static void Expect(bool yes, string label)
        {
            if (!yes)
                throw new Exception("FAILED: " + label);
            passed++;
            Console.WriteLine("PASS  " + label);
        }
        static void WatersAndHotbar(string root)
        {
            var w=new Wilderness(7524);
            var guest=new Wilderness(7524);
            var other=new Wilderness(458);
            bool different=false, identical=true, spread=true;
            int total=0;
            Vector3 wet=Vector3.Zero;
            // Check distant corners and the middle of every 1536 m sector.
            for(int x=-4608;x<4608;x+=1536)
                for(int z=-4608;z<4608;z+=1536)
                {
                    int samples=0;
                    for(int a=x+8;a<x+1536;a+=16)
                        for(int b=z+8;b<z+1536;b+=16)
                        {
                            float edge=w.Shore(a,b);
                            if(edge>=0) continue;
                            samples++; total++;
                            if(edge<-20 && a>1500 && b>1500) wet=w.Point(a,b);
                            if(w.Y(a,b)>=0 || w.Shore(a,b)!=guest.Shore(a,b)) identical=false;
                            if(other.Shore(a,b)>10) different=true;
                        }
                    spread &= samples>50 && samples<3600;
                }
            Expect(spread && total>4000,"water reaches every sector without overwhelming the land");
            Expect(identical && different,"deterministic water and fishing boundaries vary with seed");
            Expect(wet.Y<0 && w.Shore(wet.X,wet.Z)<-20,"broad deep water far from the original creek");
            Expect(w.Sites.All(p=>Math.Abs(w.Y(p.pos.X,p.pos.Z)-p.pos.Y)<.01f),"water preserves original site elevations");
            var world=new Run{seed=7524};
            world.structures.Add(new Piece{kind=B.Floor,hp=180,p=wet});
            var old=new Simulation(world);
            var migrated=Codec.Decode<Run>(Codec.Encode(world));
            var clientLand=new Wilderness(migrated.seed,migrated.originalCamps);
            Expect(old.land.Shore(wet.X,wet.Z)>0 && old.land.Y(wet.X,wet.Z)>0 &&
                old.land.Y(wet.X,wet.Z)==clientLand.Y(wet.X,wet.Z),"legacy camp stays dry on host and client");

            var dir=Path.Combine(root,"hotbar");
            using var g=new Game(dir);
            g.Start(false,false,7524);
            void Frame(Keys k) => g.Step(k,.03f);
            var row=g.settings.hotbar;
            var bag=g.Self.bag;
            int X(I item) => 230+78*(Enumerable.Range(0,bag.Slots).First(i=>bag.At(i)==item)%6);
            int Y(I item) => 264+78*(Enumerable.Range(0,bag.Slots).First(i=>bag.At(i)==item)/6);
            int Slot(int key) => 230+68*(key-1);
            void Bind(I item,int key) => Frame(new Keys{mx=X(item),my=Y(item),number=key});
            Frame(new Keys{tab=true});
            Expect(row.Length==6 && row.All(i=>i==I.None),"six empty hotbar positions on first run");
            Bind(I.Knife,6); Bind(I.Axe,1);
            Frame(new Keys{mx=X(I.Lamp),my=Y(I.Lamp),click=true,held=true});
            Frame(new Keys{mx=Slot(3),my=595,attackUp=true});
            Frame(new Keys{mx=X(I.Wrap),my=Y(I.Wrap),click=true});
            Frame(new Keys{mx=Slot(4),my=595,click=true});
            Expect(row.SequenceEqual(new[]{I.Axe,I.None,I.Lamp,I.Wrap,I.None,I.Knife}),"numbers, drag and two clicks assign exact slots");
            Frame(new Keys{mx=Slot(6),my=595,click=true,held=true});
            Frame(new Keys{mx=Slot(1),my=595,attackUp=true});
            Expect(row[0]==I.Knife && row[5]==I.Axe,"slot drag swaps without dropping items");
            Bind(I.Knife,3);
            Frame(new Keys{mx=Slot(1),my=595,right=true});
            Bind(I.Water,5);
            Expect(row.SequenceEqual(new[]{I.None,I.None,I.Knife,I.Wrap,I.Water,I.Axe}) &&
                Codec.Decode<Prefs>(File.ReadAllText(g.config)).hotbar.SequenceEqual(row),"moving and clearing save immediately without duplicates");
            Frame(new Keys{tab=true});
            Frame(new Keys{number=3});
            Expect(g.Self.held==I.Knife,"third number uses third slot across gaps");
            Frame(new Keys{number=4});
            Frame(new Keys{wheel=-1});
            Expect(bag[I.Wrap]==0 && row[3]==I.Wrap && row[4]==I.Water && g.Self.held==I.Axe,
                "consumption leaves shortcuts in place and wheel cycles assigned tools");
            Frame(new Keys());
            var badges=g.ui.Where(q=>q.y==561 && q.h==20 && q.color==0x101916).OrderBy(q=>q.x).ToArray();
            Expect(badges.Length==6 && badges.Select(q=>q.sx).SequenceEqual(new float[]{32,64,96,128,160,192}),
                "HUD renders key glyphs 1 2 3 4 5 6 in fixed order");
            g.Start(false,false,7524);
            Expect(g.settings.hotbar.All(i=>i==I.None),"new run clears shortcuts even with the same seed");
            g.settings.hotbar[4]=I.Rifle;
            g.Start(false,false,941);
            Expect(g.settings.hotbar.All(i=>i==I.None),"a different world never inherits an unavailable rifle");
        }

        public static void RunAll()
        {
            string root = Path.Combine(Path.GetTempPath(), "ridge-" + Guid.NewGuid().ToString("N"));
            try
            {
                WatersAndHotbar(root);
                FieldDlcChecks(root);
                WorkshopChecks(root);
                RidgelineChecks(root);
                ReleaseScenarios();
                FieldChecks();
                ExpeditionChecks(root);
                QuestChecks(root);
                PresentationChecks();
                RidgeUpdateChecks(root);
                CrossplayPatchChecks(root);
                CrimsonChecks();
                LatencyChecks(root);
                CreatureSoundChecks();
                Expect(!new Frame { run = new Run { players = null } }.Valid(), "reject invalid public lobby roster");
                Expect(!new Frame { voice = new Speech { clip = new byte[48001] } }.Valid(), "reject oversized inbound voice");
                Expect(Lobby.Normalize(" abcd-efgh-2345 ") == "ABCDEFGH2345", "normalize invite input");
                var a = new Simulation(241);
                var b = new Simulation(241);
                Expect(a.land.Sites.Count > 200 && a.land.TileAt(-5, 4).SequenceEqual(b.land.TileAt(-5, 4)), "seeded site and terrain identity");
                var h = a.Join("Ranger");
                var h2 = a.Join("River");
                var c = new Controls { action = Act.Use };
                h.yaw = Angle(V(1.45f, 0, 2.3f));
                h2.p = h.p;
                h2.yaw = h.yaw; h.pitch=h2.pitch=-.506f;
                a.Do(h, c);
                a.Do(h2, c);
                Expect(h.bag[I.Stick] + h2.bag[I.Stick] == 3, "gathered items cannot be taken twice");
                h.bag.Give(I.Fiber, 3);
                a.Do(h, new Controls { action = Act.Craft, arg = 0 });
                Expect(h.bag[I.Bow] == 0 && h.bag[I.Stick] == 3, "workbench enforced by host");
                var bench = new Piece { kind = B.Bench, p = a.land.Point(-2, 0), hp = 145 };
                a.s.structures.Add(bench);
                a.Do(h, new Controls { action = Act.Craft, arg = 0 });
                Expect(h.bag[I.Bow] == 1 && h.bag[I.Stick] == 0, "craft consumes materials exactly once");
                a.Do(h, new Controls { action = Act.Craft, arg = 0 });
                Expect(h.bag[I.Bow] == 1, "insufficient materials rejected");
                a.s.structures.Remove(bench);
                h.bag.Give(I.Rock, 2);
                h.bag.Give(I.Wood, 5);
                h.yaw = h.pitch = 0;
                a.Do(h, new Controls { action = Act.Place, arg = 0 });
                Expect(a.s.structures.Count(x => x.site == 0) == 1, "campfire placement");
                int before = h.bag[I.Wood];
                a.Do(h, new Controls { action = Act.Place, arg = 0 });
                Expect(a.s.structures.Count(x => x.site == 0) == 1 && before == h.bag[I.Wood], "overlapping placement rejected without cost");
                h.p = a.land.Point(0, 1.5f); h.pitch=-.84f;
                h.bag.Give(I.Meat, 1);
                a.Do(h, c);
                Expect(h.bag[I.Steak] == 1 && h.bag[I.Meat] == 0, "campfire roasting");
                h.bag.Give(I.Dirty, 1);
                a.Do(h, c);
                Expect(h.bag[I.Water] == 3 && h.bag[I.Dirty] == 0, "water purification");
                h2.p=h.p+Vector3.UnitX;h2.Hurt(200);
                a.Tick(.025f);
                Expect(!a.s.ended && h2.down > 0, "one player down");h.yaw=1.57f; h.pitch=-.86f;
                a.Do(h, c);
                Expect(h2.Alive, "cooperative revival");h2.p=h.p;h.yaw=h.pitch=0;
                a.s.clock = 359.99f;
                a.Tick(.025f);
                Expect(a.s.Night, "six minutes to nightfall");
                a.s.nextEvent = 0;
                a.Tick(.025f);
                Expect(!a.s.animals.Any(x => x.Monster), "quiet dusk");
                a.s.clock = 390; a.s.nextEvent = 0; a.Tick(.025f);
                Expect(a.s.animals.Count(x => x.Monster) == 1 && a.s.animals.Any(x => x.kind == K.Watcher && D(x.p,h.p) >= 18 && D(x.p,h2.p) >= 18 && D(x.p,h.p)<29), "first watcher reaches co-op within half a minute");
                a.s.nextEvent = 0; a.Tick(.025f);
                Expect(a.s.animals.Count(x => x.Monster) == 1, "no immediate double spawn");
                a.s.animals.First(x=>x.Monster).age=30;
                a.s.nextEvent=0;a.Tick(.025f);
                Expect(a.s.animals.Count(x=>x.Monster)==1,"single first-night threat even in co-op");
                a.s.day=3; a.s.nextEvent=0; a.Tick(.025f);
                Expect(a.s.animals.Count(x=>x.Monster)==2,"night three allows a second threat");
                a.s.day=1;
                var camp = a.land.Sites.First(z => z.kind == Node.Camp);
                a.s.spent[camp.id] = 0;
                var tree = a.land.Near(h.p, 14).First(spt => spt.Tree);
                a.s.spent[tree.id] = 0;
                a.s.structures.Add(new Piece { kind = B.Floor, p = tree.pos, hp = 120 });
                a.s.clock = a.s.NightEnd - .01f;
                a.Tick(.025f);
                Expect(!a.s.Night && a.s.day == 2 && a.s.animals.All(x => !x.Monster), "seeded night and dawn");
                Expect(a.s.Gone(camp.id), "looted site stays empty at dawn");
                Expect(a.s.Gone(tree.id), "tree under a shelter stays cleared");
                var copy = Codec.Decode<Run>(Codec.Encode(a.s));
                Expect(copy.players[0].p == h.p && copy.structures.Count(x => x.site == 0) == 2 && copy.players[0].bag[I.Water] == 3, "save round trip");
                h.Hurt(200);
                h2.p=h.p+Vector3.UnitX;h2.Hurt(200);
                a.Tick(.025f);
                Expect(a.s.ended, "party wipe");
                foreach (var k in Enum.GetValues<K>())
                {
                    var r = Art.Animal(k);
                    var all = new[] { r.core, r.head, r.left, r.right, r.hindL, r.hindR, r.extra };
                    Expect(r.core.Count > 0 && all.All(v => v.Count % 3 == 0 && v.pos.Count == v.Count && v.pos.All(p => float.IsFinite(p.LengthSquared()))), "mesh " + k);
                }
                var sim = new Simulation(6091);
                var player = sim.Join("Red");
                sim.s.structures.Add(new Piece { p = sim.land.Point(0, 2.6f), kind = B.Fire, hp = 64, fuel = 1200 });
                int cycle = sim.s.NightEnd;
                for (int j = 0; j < cycle * 40 + 20 && !sim.s.ended; j++)
                {
                    if (j % 400 == 0)
                    {
                        player.hp = 100;
                        player.water = 90;
                        player.food = 90;
                    }
                    sim.Tick(.025f);
                }
                Expect(sim.s.day == 2 && sim.s.clock < 2, "entire variable-length simulated cycle at 40 Hz");
                var dir = Path.Combine(root, "save");
                using (var save = new Session(dir))
                {
                    save.Start("Oak", false, false, 5426);
                    save.Me.bag.Give(I.Wood, 10);
                    save.State.clock = 405;
                }
                using (var reload = new Session(dir))
                {
                    reload.Start("Oak", false, true);
                    Expect(reload.Me.bag[I.Wood] == 12 && reload.State.Night, "resume after process close");
                    reload.State.day = 6;
                    reload.Me.Hurt(200);
                    reload.Update(.05f, new Controls());
                    Expect(!reload.CanResume && reload.scores.Single().days == 5, "only completed dawns recorded");
                }
                using (var again = new Session(dir))
                {
                    again.Start("Oak", false, false);
                    Expect(again.Me.bag[I.Wood] == 2 && again.State.day == 1 && again.scores.Count == 1, "wipe reset with no equipment carried");
                }
                var sandbox = Path.Combine(root, "creative-start");
                using (var play = new Game(sandbox))
                {
                    play.Start(false, seed: 5426, creative: true);
                    Expect(play.Live && play.S.creative && play.Self.invulnerable && play.S.day == 100 &&
                        play.S.clock == 360 && play.S.BloodMoon, "new Creative world starts on night 100");
                    play.Step(new Keys(), .05f);
                    Expect(play.S.day == 100 && play.S.clock > 360 && play.S.Night, "Creative night advances normally");
                    play.S.day = 101;
                    play.S.clock = 72;
                    play.session.Checkpoint();
                }
                using (var saved = new Session(sandbox))
                {
                    saved.Start("Oak", false, true);
                    Expect(saved.State.creative && saved.State.day == 101 && saved.State.clock == 72,
                        "loading a Creative world preserves its saved time");
                }
                Network(root);
                using (var g = new Game(Path.Combine(root, "ui")))
                {
                    g.Step(new Keys { mx = 121, my = 372, click = true }, .033f);
                    Expect(g.Live && g.page == Page.Play, "title pointer starts a run");
                    g.Step(new Keys { tab = true }, .033f);
                    Expect(g.page == Page.Pack, "backpack menu");
                    g.Step(new Keys { back = true }, .033f);
                    g.Step(new Keys { y = 1 }, .1f);
                    Expect(g.Self.p.Z > .15f, "input moves character");
                    g.Step(new Keys { map = true }, .033f);
                    Expect(g.page == Page.Map && g.ui.Count > 100, "map and terrain contours");
                    g.Step(new Keys { back = true }, .033f);
                    g.Self.bag.Give(I.Bow);
                    g.Self.bag.Give(I.Arrow, 3);
                    g.Self.held = I.Bow;
                    var a1 = g.session.sim.AddAnimal(K.Buck, g.session.Land.Point(0, 4));
                    a1.p = g.session.Land.Point(0, 4);
                    g.Self.pitch = -.19f;
                    g.session.sim.Do(g.Self, new Controls { action = Act.Attack, draw = 1 });
                    Expect(a1.hp > 0 && g.S.arrows.Count == 1,"arrow travels before impact");
                    for (int tick=0; tick<4; tick++) g.session.sim.Tick(.025f);
                    Expect(a1.hp <= 0 && g.S.drops.Any(x => x.carcass), "full draw hits deer and creates harvestable game");
                }
                Console.WriteLine(passed + " checks passed");
            }
            finally { try { Directory.Delete(root, true); } catch { } }
        }
        public static void ConnectionChecks()
        {
            string root = Path.Combine(Path.GetTempPath(), "ridge-qa-" + Guid.NewGuid().ToString("N"));
            try
            {
                Network(root);
            }
            finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
        }
        static void Network(string root)
        {
            ThreeHunters(Path.Combine(root,"decks"));
            using var host = new Session(Path.Combine(root, "host"));
            host.Start("Host", true, false, 412);
            Session[] clients = Enumerable.Range(0, 4).Select(i => new Session(Path.Combine(root, "guest" + i))).ToArray();
            try
            {
                var control = new Controls();
                bool trackVR = false;
                int audio = 0;
                host.audio = x => audio++;
                void Pump(Func<bool> ok, int count = 600)
                {
                    for (int j = 0; j < count && !ok(); j++)
                    {
                        host.Update(.025f, control);
                        foreach (var c in clients)
                            if (c != null && c.Remote)
                                c.Update(.025f, trackVR && c == clients[0] ? new Controls { vr = true, eye = Up * 1.65f, hand = V(.3f, 1.32f, .4f), fingers = 13 } : new Controls());
                        Thread.Sleep(5);
                    }
                }
                for (int j = 0; j < 3; j++)
                    clients[j].Connect("127.0.0.1", host.code, "Guest" + j);
                Pump(() => clients.Take(3).All(c => c.Me != null && c.State.players.Count == 4));
                Expect(host.State.players.Count == 4 && clients.Take(3).All(c => c.Me != null && c.State.players.Count == 4), "four actual loopback TCP participants" + (host.State.players.Count == 4 ? "" : " / " + string.Join(", ", clients.Take(3).Select(c => c.error))));
                clients[3].Connect("127.0.0.1", host.code, "Extra");
                Pump(() => clients[3].error != "");
                Expect(clients[3].error != "" && clients[3].Me == null, "fifth participant rejected");
                clients[3].Dispose();
                clients[3] = null;
                var guest = clients[0];
                var id = guest.id;
                var start = guest.Me.p;
                // Simulate eight display frames while withholding new server snapshots.
                int smooth = 0;
                for (int j = 0; j < 8; j++)
                {
                    float old = guest.Me.p.Z;
                    guest.Update(.011f, new Controls { forward = 1, vr = true, eye = Up * 1.65f, hand = V(.3f, 1.32f, .4f), fingers = 13 });
                    if (guest.Me.p.Z > old + .013f)
                        smooth++;
                }
                Expect(smooth >= 7 && guest.Me.p.Z > start.Z + .2f, "guest moves on render frames between packets");
                host.State.Find(id).bag[I.Coat] = 1;
                host.State.Find(id).bag[I.Vest] = 1;
                trackVR = true;
                Pump(() => host.State.Find(id).vr && clients[1].State.Find(id).fingers == 13);
                Expect(host.State.Find(id).vr && host.State.Find(id).fingers == 13 && clients[1].State.Find(id).fingers == 13, "VR pose transmitted to desktop host");
                var remote = clients[1].State.Find(id);
                Expect(remote.bag[I.Coat] == 1 && remote.bag[I.Vest] == 1 && remote.hand == V(.3f,1.32f,.4f), "teammate sees VR coat, vest and tracked hand");
                host.State.Find(id).bag[I.Coat] = host.State.Find(id).bag[I.Vest] = 0;
                trackVR = false;
                Pump(() => !host.State.Find(id).vr);
                host.State.Find(id).p = host.Land.Point(100, 100);
                guest.Talk(new byte[1200], false);
                Pump(() => false, 12);
                Expect(audio == 0, "distant push-to-talk excluded");
                host.State.Find(id).p = host.Me.p;
                Pump(() => D(guest.Me.p, host.Me.p) < 1);

                guest.Talk(new byte[1200], true);
                Pump(() => audio > 0);
                Expect(audio == 1, "party voice packet within range");
                guest.Update(.01f, new Controls { action = Act.Equip, arg = (int)I.Knife });
                guest.Update(.01f, new Controls { action = Act.Light });
                Pump(() => clients[1].State.Find(id).light);
                Expect(clients[1].State.Find(id).light, "guest action replicated to teammate");
                Expect(clients[1].State.Find(id).held == I.Knife, "back-to-back equip and light commands preserved");
                host.State.Find(id).p=host.Me.p+Vector3.UnitZ; host.State.Find(id).Hurt(200);
                Pump(() => guest.Me.hp == 0);
                host.Update(.05f, new Controls { action = Act.Use,pitch=-.82f });
                Pump(() => guest.Me.Alive);
                Expect(guest.Me.Alive, "revival replicated");
                guest.Dispose();
                clients[0] = null;
                Pump(() => !host.State.Find(id).online);
                clients[0] = new Session(Path.Combine(root, "guest0"));
                clients[0].Connect("127.0.0.1", host.code, "Guest0");
                Pump(() => clients[0].Me != null);
                Expect(clients[0].id == id && host.State.players.Count == 4, "reconnect to reserved seat");
                foreach (var p in host.State.players)
                    p.Hurt(999);
                Pump(() => clients[1].State.ended);
                Expect(clients[1].State.ended && host.scores.Count == 1, "single score and remote team wipe");
            }
            finally { foreach (var c in clients) c?.Dispose(); }
        }
    }
}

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
        public static void RunAll()
        {
            string root = Path.Combine(Path.GetTempPath(), "ridge-" + Guid.NewGuid().ToString("N"));
            try
            {
                ReleaseScenarios();
                FieldChecks();
                ExpeditionChecks(root);
                QuestChecks(root);
                RidgeUpdateChecks(root);
                CrossplayPatchChecks(root);
                CrimsonChecks();
                LatencyChecks(root);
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
                h2.yaw = h.yaw;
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
                h.yaw = 0;
                a.Do(h, new Controls { action = Act.Place, arg = 0 });
                Expect(a.s.structures.Count(x => x.site == 0) == 1, "campfire placement");
                int before = h.bag[I.Wood];
                a.Do(h, new Controls { action = Act.Place, arg = 0 });
                Expect(a.s.structures.Count(x => x.site == 0) == 1 && before == h.bag[I.Wood], "overlapping placement rejected without cost");
                h.p = a.land.Point(0, 1.5f);
                h.bag.Give(I.Meat, 1);
                a.Do(h, c);
                Expect(h.bag[I.Steak] == 1 && h.bag[I.Meat] == 0, "campfire roasting");
                h.bag.Give(I.Dirty, 1);
                a.Do(h, c);
                Expect(h.bag[I.Water] == 3 && h.bag[I.Dirty] == 0, "water purification");
                h2.Hurt(200);
                a.Tick(.025f);
                Expect(!a.s.ended && h2.down > 0, "one player down");
                a.Do(h, c);
                Expect(h2.Alive, "cooperative revival");
                a.s.clock = 359.99f;
                a.Tick(.025f);
                Expect(a.s.Night, "six minutes to nightfall");
                a.s.nextEvent = 0;
                a.Tick(.025f);
                Expect(!a.s.animals.Any(x => x.Monster), "quiet dusk");
                a.s.clock = 540; a.s.nextEvent = 0; a.Tick(.025f);
                Expect(a.s.animals.Count(x => x.Monster) == 1 && a.s.animals.Any(x => x.kind == K.Watcher && D(x.p,h.p) > 33 && D(x.p,h2.p) > 33), "one distant watcher for both players");
                a.s.nextEvent = 0; a.Tick(.025f);
                Expect(a.s.animals.Count(x => x.Monster) == 1, "party cap");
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
                h2.Hurt(200);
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
                host.State.Find(id).Hurt(200);
                Pump(() => guest.Me.hp == 0);
                host.Update(.05f, new Controls { action = Act.Use });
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

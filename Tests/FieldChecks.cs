using System;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Threading;
using System.Diagnostics;
using static Ridge.M;
using static System.MathF;
namespace Ridge
{
    public static partial class Checks
    {
        static void ThreeHunters(string root)
        {
            using var host = new Session(Path.Combine(root, "host"));
            using var guest = new Session(Path.Combine(root, "guest"));
            using var second = new Session(Path.Combine(root, "second"));
            host.Start("Oak", true, false, 7524);
            var s = host.State;
            var deck = new Piece { kind = B.Floor, hp = 180, p = host.Land.Point(0, 2) + Up * 2.6f };
            s.structures.Add(deck);
            s.animals.Clear();
            s.spawn = 1000;
            s.clock = 359;
            guest.Connect("127.0.0.1", host.code, "Ash");
            bool move = false;
            var tracked = new Controls { vr=true,eye=Up*1.65f,hand=V(.3f,1.2f,.45f),off=V(-.24f,1,.3f) };
            for (int n=0;n<128;n++)
                s.structures.Add(new Piece {kind=B.Wall,hp=180,p=V(100+n%16*3,15,100+n/16*3)});
            void Wait(Func<bool> ready, [System.Runtime.CompilerServices.CallerLineNumber] int line=0)
            {
                for (int i = 0; i < 500 && !ready(); i++)
                {
                    host.Update(.025f, tracked);
                    guest.Update(.025f, new Controls { forward = move ? 1 : 0 });
                    if (second.Remote) second.Update(.025f, new Controls());
                    if (guest.Me != null && guest.Me.p.Y > deck.p.Y - 1.2f)
                        throw new Exception("Client teleported onto raised deck");
                    Thread.Sleep(5);
                }
                if (!ready()) throw new Exception("Three hunter timeout at "+line+" " + guest.error + second.error);
            }
            Wait(() => guest.Me != null && guest.State.Night);
            second.Connect("127.0.0.1", host.code, "Elm");
            Wait(() => second.Me != null && guest.State.players.Count == 3);
            Expect(second.State.Night && second.id != guest.id && guest.id != host.id, "night arrival has an independent seat");
            Wait(()=>guest.State.Find(host.id).vr && guest.State.structures.Count(b=>b.kind==B.Wall)==128);
            float oldHand=guest.State.Find(host.id).hand.X;
            tracked.hand.X=.62f;
            Wait(()=>guest.State.Find(host.id).hand.X>oldHand+.02f);
            Expect(guest.State.Find(host.id).hand.X<.62f && !guest.Me.vr,"PC guest interpolates tracked VR host with a large base");
            var owned = s.Find(guest.id);
            var other = s.Find(second.id);
            var start = other.p;
            move = true;
            Wait(() => owned.p.Z > 3.6f && guest.Me.p.Z > 3.5f);
            move = false;
            Expect(Abs(owned.p.Y - host.Land.Y(owned.p.X, owned.p.Z)) < .05f && other.p == start && host.Me.p.Z == 0, "guest crosses between posts below floor without moving peers");
            var t=s.traveller=host.sim.NewTraveller(host.Land.Point(0,1.7f));
            t.ask=I.Wood; t.count=2; t.impostor=false;
            Wait(()=>guest.State.traveller?.id==t.id);
            guest.Update(.016f,new Controls{action=Act.MarkTrader,visitor=t.id});
            Wait(()=>t.impostor && second.State.traveller?.impostor==true);
            Expect(t.change==0 && !t.leaving,"PC guest marks active visit on VR host without transforming");
            tracked.action=Act.Use;
            Wait(()=>guest.State.traveller?.change>0 && second.State.traveller?.change>0);
            Expect(host.Me.bag[I.Wood]==0 && t.change>0,"host payment starts transformation for all clients");
            s.clock = s.NightEnd - .06f;
            Wait(() => guest.State.day == 2 && second.State.day == 2);
            Expect(!second.State.Night && !guest.State.Night && s.players.Count == 3, "three-player dawn replication");
        }

        static void MineChecks()
        {
            var sim=new Simulation(7524);
            var h=sim.Join("Miner");
            var w=sim.land;
            var s=sim.s;
            var cave=w.Sites.First(x=>x.kind==Node.Cave);
            var mine=w.MineAt(cave);
            var seen=new bool[13,13];
            int count=0;
            void Visit(int x,int z)
            {
                if(!mine.Cell(x,z) || seen[x,z]) return;
                seen[x,z]=true;
                count++;
                Visit(x-1,z); Visit(x+1,z); Visit(x,z-1); Visit(x,z+1);
            }
            Visit(6,0);
            Expect(count>=97 && count==mine.open.Cast<bool>().Count(x=>x),"all 49 rooms connected to entrance");
            var twin=new Wilderness(7524).MineAt(cave);
            Expect(twin.veins.SequenceEqual(mine.veins) && mine.lures.Count>0,"identical multiplayer veins and lures");
            Expect(w.Peaks.Count>0 && w.Peaks.All(p=>p.pos.Y>100 && w.CaveAt(p.pos).id==p.id),"snowy portals indexed");
            var summit=w.Peaks.First();
            Expect(w.Peaks.Any(p=>D(p.pos,Vector3.Zero)<View.SummitRange &&
                w.Y(p.pos.X,p.pos.Z+64)>180),"a jagged summit is within skyline range from spawn");
            var ice=w.MineAt(summit);
            Expect(ice.veins.Any(v=>v.item==I.Froststone) && !mine.veins.Any(v=>v.item==I.Froststone) &&
                ice.veins.Where(v=>v.item==I.Diamond).Sum(v=>v.amount)==7 && mine.veins.Count==20,
                "summit exclusives and scarce ore across multiple caves");
            var vein=ice.veins.First(v=>v.item==I.Diamond);
            var foot=vein.p+vein.normal*1.7f;
            h.p=w.Chamber(summit,foot.X-summit.pos.X,foot.Z-summit.pos.Z);
            h.yaw=Angle(vein.p-h.Eye);
            h.pitch=Atan2(vein.p.Y-h.Eye.Y,D(h.Eye,vein.p));
            h.held=I.Pickaxe;
            h.bag[I.Pickaxe]=1;
            Expect(w.Below(h.p) && !w.CaveWall(h.p) && w.RockAt(vein.p-vein.normal*.5f) &&
                s.Hint(h,w).Contains("Diamond"),"vein on solid wall in reachable room");
            sim.Do(h,new Controls{action=Act.Attack});
            Expect(!s.spent.ContainsKey(vein.id) && h.bag[I.Diamond]==0,"stone pick cannot chip a diamond");
            h.held=I.IronPick; h.bag[I.IronPick]=1;
            for(int j=0;j<vein.Hits;j++)
            {
                h.cool=0;
                sim.Do(h,new Controls{action=Act.Attack});
            }
            Expect(s.Gone(vein.id) && h.bag[I.Diamond]==vein.amount && !w.VeinTarget(s,h,out _),"pickaxe depletes shared vein once");
            var price=s.BuildCost(B.Beacon,h.p);
            h.bag[I.Diamond]=19;
            Expect(!h.bag.Pay(price),"beacon rejects 19 diamonds");
            h.bag[I.Diamond]=20;
            Expect(h.bag.Pay(price) && h.bag[I.Diamond]==0,"beacon consumes exactly 20 diamonds");
            h.bag[I.Scrap]=3; h.bag[I.Fiber]=8;
            h.pitch=1.5f;
            var ceiling=s.Preview(h,w,B.Lantern,0,out string reason);
            Expect(reason=="" && ceiling.hanging && ceiling.p.Y>h.p.Y+2,"cave ceiling mount "+reason);
            s.structures.Add(ceiling);
            sim.Do(h,new Controls{action=Act.Use});
            Expect(ceiling.open,"extinguish lantern overhead");
            h.p=w.Point(0,0);
            s.structures.Clear();
            s.structures.Add(new Piece{p=h.p+Up*2.5f,kind=B.Floor,hp=100});
            var lamp=s.Preview(h,w,B.Lantern,0,out reason);
            Expect(reason=="" && lamp.hanging && lamp.p.Y<h.p.Y+2,"overhead floor mount "+reason);
            h.pitch=h.yaw=0;
            var wall=new Piece{kind=B.Wall,p=h.p+Vector3.UnitZ*1.5f,hp=160};
            s.structures.Add(wall); h.bag[I.Rock]=12;
            sim.Do(h,new Controls{action=Act.Upgrade});
            Expect(wall.level==3 && wall.hp==1120 && h.bag[I.Rock]==0,"reinforce with stone directly");
            h.held=I.Rod; h.bobber=h.p; h.bite=s.elapsed=1; h.cool=0;
            sim.Do(h,new Controls{action=Act.Attack});
            Expect(h.bag[I.Scales]==3,"fishing yields scales");
            h.bag[I.Scales]=12; h.bag[I.Cloth]=2;
            s.structures.Add(new Piece{kind=B.Bench,p=h.p-Vector3.UnitZ*2,hp=100});
            sim.Do(h,new Controls{action=Act.Craft,arg=Array.FindIndex(Catalog.Recipes,x=>x.item==I.ScaleArmor)});
            h.hp=100; h.Hurt(50);
            Expect(h.hp==72 && h.bag[I.Scales]==0,"scale mail reduces damage");
            h.p=mine.lures[0].p;
            s.animals.Clear(); s.spawn=9000;
            sim.Tick(.025f);
            Expect(h.Alive && s.spent[mine.lures[0].id]<0,"ore mimic telegraphs before dropping");
            var target=s.ambushes.Single().landing;
            Expect(Vector3.Dot(target-h.p,Dir(h.yaw))>1.04f && w.Below(target),"mimic locks a point in front, inside the mine");
            var victim=sim.Join("Scout"); victim.p=target;
            for(int j=0;j<26;j++) sim.Tick(.025f);
            Expect(h.Alive && !victim.Alive && victim.cause=="The False Seam","stop short to dodge a lethal landing");
            var roofVein=mine.veins.First(v=>v.normal==-Up && v.item==I.Diamond);
            h.p=roofVein.p-Up*3.32f-Dir(0)*.55f;
            h.p.Y=w.Surface(h.p); h.yaw=0; h.pitch=System.MathF.Atan2(roofVein.p.Y-h.Eye.Y,.55f);
            Expect(w.VeinTarget(s,h,out var ore) && ore.id==roofVein.id,"ceiling crystal is reachable with a pickaxe");
        }

        static void FieldChecks()
        {
            MineChecks();
            var sim = new Simulation(7524);
            var h = sim.Join("Wren");
            var w = sim.land;
            var s = sim.s;
            var input = sim.inputs[h.id];
            s.animals.Clear();
            s.spawn = 9000;
            void Step(int ticks = 1) { for (int i = 0; i < ticks; i++) sim.Tick(.025f); }
            void Use() => sim.Do(h, new Controls { action = Act.Use });
            void Swing() => sim.Do(h, new Controls { action = Act.Attack, draw = 1 });
            var deck = new Piece { kind = B.Floor, hp = 180, p = w.Point(0, 2) + Up * 2.6f };
            var wall = new Piece { kind = B.Wall, hp = 160, p = w.Point(0, 3.16f) };
            s.structures.Add(deck);
            s.structures.Add(wall);
            h.bag[I.Wood] = 30; h.bag[I.Stick] = 15;
            var box = s.Preview(h, w, B.Chest, 0, out string error);
            Expect(error == "" && Abs(box.p.Z - 2.62f) < .01f && box.p.Y < deck.p.Y - 2, "unsnapped cache beside wall below deck " + error);
            wall.p.Z = 3;
            var flush = s.Preview(h, w, B.Chest, 0, out error);
            Expect(error == "" && Abs(flush.p.Z - 2.48f) < .02f, "wall alignment uses chest depth");
            wall.p.Z = 3.16f;
            s.structures.Add(box);
            h.held = I.Axe;
            h.pitch = -.45f;
            box.box.Give(I.Wood);
            Swing();
            Expect(s.structures.Contains(box), "axe protects stored gear");
            box.box[I.Wood] = 0;
            Swing();
            Expect(!s.structures.Contains(box) && s.structures.Contains(wall), "axe selects near cache");
            h.cool = 0; h.pitch = 0; Swing();
            Expect(!s.structures.Contains(wall), "axe removes wall");
            var wolf = sim.AddAnimal(K.Wolf, deck.p + Up * .19f);
            wolf.think = 100;
            Step();
            Expect(Abs(wolf.p.Y - deck.p.Y - .19f) < .01f, "wolf stays on upper deck");
            wolf.p = w.Point(0, 2);
            Step();
            Expect(wolf.p.Y < deck.p.Y - 2, "wolf stays below deck");
            s.animals.Clear();
            h.pitch = .48f; h.cool = 0; Swing();
            Expect(!s.structures.Contains(deck), "axe reaches overhead deck");
            h.energy = 0;
            sim.Do(h, new Controls { action = Act.Jump });
            Expect(h.fall > 0 && h.energy == 0, "jump at zero energy");
            h.fall = 0;
            var tree = w.TileAt(0, 0).First(z => z.id == -4);
            h.p = w.Point(3.7f, 1.33f);
            input.pitch=h.pitch = h.yaw = 0;
            foreach (var tool in new[] { I.Axe, I.IronAxe, I.SteelAxe })
            {
                s.spent.Remove(tree.id);
                h.held = tool;
                int n = 0;
                while (!s.Gone(tree.id) && n < 8) { h.cool = 0; Swing(); n++; }
                Expect(n == (tool == I.Axe ? 6 : tool == I.IronAxe ? 3 : 2) && h.energy == 0 && s.timber.Count > 0, "axe progression " + tool);
                s.timber.Clear();
            }
            h.held = I.Rod; h.p = w.Point(w.Creek(0) + 4, 0); h.yaw = -PI / 2; h.cool = 0;
            Swing();
            Expect(h.bite > s.elapsed, "cast into creek");
            s.elapsed = h.bite + .2f; h.cool = 0; Swing();
            Expect(h.bag[I.Fish] == 2 && h.bite == 0, "reel in trout once");
            h.p = w.Point(0, 0); h.yaw = 0; h.held = I.Axe;
            var garden = new Piece { kind = B.Garden, p = w.Point(0, 1.4f), hp = 80 };
            s.structures.Add(garden); h.bag[I.Berry] = 1; h.pitch=input.pitch=-.79f;
            Use();
            Expect(garden.fuel == 0, "cannot farm with an axe");
            h.held=I.Sickle; h.bag[I.Sickle]=1; Use();
            Expect(garden.fuel > 0 && h.bag[I.Berry] == 1, "sow corn without berries");
            garden.fuel = 179.99f; Step(); Use();
            Expect(h.bag[I.Corn] == 4 && garden.fuel == 0, "harvest and reset");
            s.structures.Clear();
            var gate = new Piece { kind = B.Gate, p = w.Point(0, 1.4f), hp = 100 };
            h.pitch=input.pitch=-.55f; s.structures.Add(gate); Use(); Step(19);
            Expect(gate.open && !gate.Blocks(gate.p) && gate.Blocks(gate.p + Vector3.UnitX * 1.4f), "gate opens between solid posts");
            s.structures.Clear();
            var cave = w.Sites.First(z => z.kind == Node.Cave);
            h.p = w.Ground(cave.pos - V(0, 0, 3.65f)); input.forward = 1;
            Step(43); input.forward = 0;
            Expect(h.p.Z > cave.pos.Z && D(h.p, cave.pos) < 1, "walk into cave");
            void Walk(float yaw, int n) { input.yaw = yaw; input.forward = 1; Step(n); input.forward = 0; }
            Walk(0, 112);
            Expect(h.p.Y < w.Y(h.p.X, h.p.Z) - 6 && w.Below(h.p), "ramp descends beneath intact terrain");
            Walk(PI / 2, 85);
            Walk(0, 150);
            Walk(-PI / 2, 85);
            Walk(0, 31);
            Expect(D(h.p, w.Chamber(cave, 0, 28)) < 1.1f && h.p.Y < w.Y(h.p.X, h.p.Z) - 9, "reach lower cave through eastern branch " + (h.p - cave.pos));
            Use();
            Expect(s.Gone(cave.id), "lower cairn has loot");
            Walk(PI, 31); Walk(-PI / 2, 85); Walk(PI, 150); Walk(PI / 2, 85); Walk(PI, 165);
            Expect(!w.Below(h.p) && h.p.Z < cave.pos.Z - 3, "western return passage climbs back to forest");
            s.animals.Clear(); input.yaw = h.yaw = 0;
            foreach (var k in Enum.GetValues<Node>().Where(k => k >= Node.Mill && k<=Node.SurveyPost))
            {
                var site = w.Sites.First(z => z.kind == k);
                h.p = w.Ground(site.pos - V(0, 0, 1.85f));
                Use();
                Expect(s.Gone(site.id) && Art.Site(k).Count > 0, "interact with " + k);
            }
            foreach (var k in Enum.GetValues<B>()) Expect(Art.Building(k).Count > 0, "model " + k);
            h.p = w.Point(0, 0);
            foreach (var entry in Almanac.Book)
            {
                bool found = false;
                for(int n=0;n<3;n++) found |= Almanac.Choose(entry.region,entry.night,n,.65f) == entry.kind;
                Expect(found, "regional encounter " + entry.kind);
            }
            s.animals.Clear();
            foreach (var k in new[] { K.BlackBear, K.BrownBear, K.Moose, K.MountainLion })
            {
                var a = sim.AddAnimal(k, w.Point(0, 4), PI); Step();
                Expect(a.charging == (k != K.BlackBear) && (k != K.MountainLion || a.leap > 0), "response at four metres " + k);
                s.animals.Clear();
            }
            h.hp = .01f; h.water = 0; Step();
            Expect(h.cause == "Dehydration" && h.hit <= 0, "thirst death without attack indicator");
            s.ended = false; h.hp = .01f; h.water = 40; h.food = 0; Step();
            Expect(h.cause == "Starvation" && h.hit <= 0, "hunger death without attack indicator");
            AttackChecks();
            ProfileNight();
        }
        static void AttackChecks()
        {
            var sim = new Simulation(7524);
            var h = sim.Join("Birch");
            var s = sim.s;
            s.clock = 500; s.day = 12; s.nextEvent = 900; s.spawn = 900;
            void Step(int n) { for (int j = 0; j < n; j++) sim.Tick(.025f); }
            foreach (var kind in new[] { K.Whistler, K.Wechuge })
            {
                s.animals.Clear(); s.shards.Clear(); h.hp = 100;
                var a = sim.AddAnimal(kind, sim.land.Point(0, 6), PI);
                Step(10);
                Expect(a.windup > 0 && s.shards.Count == 0, kind + " signals before throwing");
                Step(kind == K.Whistler ? 23 : 34);
                Expect(s.shards.Count == 1 && h.hp == 100, kind + " visible projectile before damage");
                Step(20);
                Expect(h.hp < 100 && s.shards.Count == 0, kind + " projectile hits");
                // Start a fresh throwing pass. A late-game Wechuge can now
                // close the distance and finish the hunter after the first hit.
                s.ended = false;
                h.hp = 100; h.down = 0; h.dead = false;
                a.p=sim.land.Point(0,6); a.recovery=0; a.cool=2;
                Step(10);
                Expect(a.windup>0,kind+" prepares a second throw");
                s.structures.Add(new Piece { kind = B.Wall, p = sim.land.Point(0, 2), hp = 160 });
                float hp = h.hp; Step(64);
                Expect(!s.ended && h.hp == hp && s.shards.Count == 0, kind + " throw stopped by wall");
                s.structures.Clear();
            }
            s.animals.Clear(); h.hp = 100;
            h.held = I.Bow; h.bag[I.Arrow] = 3; h.p += Up * 25;
            sim.Do(h, new Controls { action = Act.Attack, draw = 1 });
            h.p -= Up * 25;
            Step(36);
            Expect(s.arrows.Single().tip.Z > 76 && s.arrows[0].stuck == 0, "full draw flies beyond old 57 metre range");
            s.arrows.Clear();
            s.structures.Add(new Piece { kind = B.Wall, p = sim.land.Point(0, 2), hp = 160 });
            sim.Do(h, new Controls { action = Act.Attack, draw = 1 });
            Step(3);
            Expect(s.arrows.Single().stuck > 0 && s.arrows[0].tip.Z < 2.1f, "arrow hits wall without tunnelling");
            s.structures.Clear();
            var moth = sim.AddAnimal(K.Mothman, sim.land.Point(0, 12), PI);
            Step(10);
            Expect(moth.Lift > 3 && !moth.charging, "Mothman flies above fence height");
            moth.age = 4.01f;
            Step(34);
            Expect(moth.Lift < 1.4f && moth.charging, "Mothman dives");
            moth.age = 7.05f; Step(36);
            Expect(moth.Lift > 3 && !moth.charging, "Mothman breaks off attack");
        }
        static void ProfileNight()
        {
            var sim = new Simulation(7524);
            var h = sim.Join("Profile");
            sim.s.clock = 580; sim.s.day = 10;
            sim.AddAnimal(K.Mothman, sim.land.Point(2, 15));
            sim.AddAnimal(K.Wendigo, sim.land.Point(-2, 18));
            sim.AddAnimal(K.Wechuge, sim.land.Point(0, 21));
            var view = new View { mergeTrees = true };
            int calls = 0;
            view.draw = (g, m, fx) => { calls++; if (!float.IsFinite(m.M41 + m.M42 + m.M43)) throw new Exception("Invalid render transform"); };
            void Render() { view.Begin(sim.s, sim.land, h, sim.s.elapsed, false, false, false); view.Render(h, -1, 0, 0, false, false); }
            Render();
            var timer = Stopwatch.StartNew();
            for (int j = 0; j < 400; j++) { h.hp = 100; sim.Tick(.025f); }
            double ai = timer.Elapsed.TotalMilliseconds / 400;
            calls = 0; timer.Restart();
            for (int j = 0; j < 40; j++) Render();
            Console.WriteLine($"Night 10 / {sim.s.animals.Count} creatures / simulation {ai:F3} ms per tick / CPU scene submission {timer.Elapsed.TotalMilliseconds / 40:F3} ms per frame / {calls / 40} calls (no GPU)");
        }
    }
}

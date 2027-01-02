using System;
using System.IO;
using System.Linq;
using System.Numerics;
using static System.MathF;
using static Ridge.M;

namespace Ridge
{
    public static partial class Checks
    {
        static void ExpeditionChecks(string root)
        {
            var sim = new Simulation(7524);
            var s = sim.s;
            var h = sim.Join("Rowan");
            var w = sim.land;
            s.animals.Clear();
            s.spawn = s.nextEvent = s.nextWeather = 9000;
            void Step(int n = 1) { for (int i = 0; i < n; i++) sim.Tick(.025f); }
            void Use() => sim.Do(h, new Controls { action = Act.Use });
            Piece Place(B kind, float z, float y = 0)
            {
                var b = new Piece { kind = kind, p = w.Point(0,z) + Up*y, hp = Catalog.Plans[(int)kind].life };
                s.structures.Add(b);
                return b;
            }
            var furnace = Place(B.Furnace,1.45f);
            h.pitch=sim.inputs[h.id].pitch=-.56f;
            h.bag[I.Ore] = 6;h.bag[I.Wood]=6;
            sim.Do(h,new Controls{action=Act.FurnaceOre});
            sim.Do(h,new Controls{action=Act.FurnaceFuel});
            Expect(furnace.oreQueued==6 && furnace.woodQueued==6 && h.bag[I.Ore]==0 && h.bag[I.Wood]==0,"furnace loads multiple batches");
            Step();
            Expect(furnace.fuel==23 && furnace.oreQueued==4,"first batch starts automatically");
            sim.Do(h,new Controls{action=Act.FurnaceTake});
            Expect(h.bag[I.Iron]==0,"cannot collect unfinished bars");
            Step(2800);
            Expect(furnace.ironReady==3 && furnace.fuel==0,"three bars process without manual restarts");
            sim.Do(h,new Controls{action=Act.FurnaceTake});
            Expect(h.bag[I.Iron]==3 && furnace.ironReady==0,"collect all completed bars");
            s.structures.Clear();
            var fire = Place(B.Fire,1.45f);
            fire.fuel = 80;h.pitch=-.69f;
            foreach (var pair in new[] { (I.Venison,I.Haunch), (I.Poultry,I.RoastBird), (I.Fish,I.Fillet) })
            {
                h.bag[pair.Item1] = 1;
                Use();
                Expect(h.bag[pair.Item1] == 0 && h.bag[pair.Item2] == 1 && Catalog.Food(pair.Item2), "cook " + pair.Item1);
            }
            s.structures.Clear();
            var shelter = Place(B.Floor,0,2.6f);
            s.weather = (int)Sky.Hail; s.aftershock = 0; h.hp = 100; Step();
            Expect(h.hp == 100, "deck shelters hunter from hail");
            s.structures.Clear();
            s.aftershock = 0; Step();
            Expect(Abs(h.hp - 96) < .1f, "hail damages exposed hunter");
            var bench = Place(B.Bench,1.5f);
            h.bag[I.Hide] = h.bag[I.Cloth] = 2;
            sim.Do(h,new Controls{action=Act.Craft,arg=Array.FindIndex(Catalog.Recipes,r=>r.item==I.Coat)});
            s.aftershock = 0; Step();
            Expect(h.bag[I.Coat] == 1 && Abs(h.hp - 95) < .1f, "crafted coat reduces hail damage");
            s.structures.Clear();
            s.weather = (int)Sky.Hurricane; s.wind = 0;
            var start = h.p; Step(10);
            Expect(h.p.Z > start.Z + .25f, "hurricane displaces unprotected hunter");
            h.p = start;
            s.structures.Add(shelter); Step(10);
            Expect(D(h.p,start) < .01f, "cover blocks hurricane wind");
            s.weather = (int)Sky.Quake; s.aftershock = 0; Step();
            Expect(shelter.hp < shelter.MaxHP, "quake damages floor");
            s.structures.Clear(); s.weather = (int)Sky.Clear;
            s.clock = 505;
            float first = sim.AddAnimal(K.Hollow,w.Point(0,5)).hp;
            s.day = 12;
            Expect(first > 150 && sim.AddAnimal(K.Hollow,w.Point(0,5)).hp > first, "hollow survives two bow hits and scales across nights");
            Beast Threat(K kind,float dist)
            {
                h.hp = h.energy = 100;
                s.animals.Clear();
                return sim.AddAnimal(kind,w.Point(0,dist),PI);
            }
            var a = Threat(K.Raker,6);
            Step(23);
            Expect(a.leap > 0, "Raker commits to leap");
            a = Threat(K.Bellwether,6); Step(54);
            Expect(h.energy < 60 && h.hp < 90 && h.noise > 6, "Bellwether alarms and exhausts exposed hunter");
            a = Threat(K.Widow,6); Step(41);
            Expect(h.web > 2, "Widow traps stationary hunter");
            h.held = I.Knife; h.cool = 0;
            sim.Do(h,new Controls{action=Act.Attack});
            Expect(h.web == 0, "knife cuts web");
            var barrier = Place(B.Wall,2);
            a = Threat(K.Warden,3.5f); Step(50);
            Expect(barrier.hp < barrier.MaxHP - 90, "Warden breaks barricades");
            s.structures.Clear();
            a = Threat(K.Tempest,8); Step(12);
            Expect(a.air > 2 && a.windup > 0 && h.hp == 100, "Tempest marks position before lightning");
            Step(56);
            Expect(h.hp < 60, "Tempest strikes exposed position");

            string profile = Path.Combine(root,"four");
            Vector3 saved;
            using (var g = new Game(profile))
            {
                g.Start(false,false,7524);
                g.Step(new Keys { map=true },.033f);
                g.Step(new Keys { vr=true, click=true, mx=950, my=469, eye=Up*1.65f },.033f);
                g.Step(new Keys { vr=true, click=true, mx=677, my=319, eye=Up*1.65f },.033f);
                Expect(g.settings.pinIndex == 1 && g.settings.pinned[1] && D(g.settings.pins[1],w.Point(100,50)) < .05f, "VR pointer drops pin in chosen slot");
                g.Self.p = saved = w.Point(4,7);
                g.Self.bag[I.Iron] = 7;
                g.Self.bag[I.Coat] = 1;
                g.S.structures.Add(furnace);
                furnace.fuel = 10;
                g.session.Checkpoint();
            }
            using (var g = new Game(profile))
            {
                g.Start(false,true);
                Expect(g.Live && D(g.Self.p,saved) < .01f && g.Self.bag[I.Iron] == 7 && g.Self.bag[I.Coat] == 1 &&
                    g.S.structures.Any(b=>b.kind==B.Furnace && b.fuel==10), "resume position, worn clothing, metal and furnace");
                Expect(g.settings.pinSeed == g.S.seed && g.settings.pinned[1] && D(g.settings.pins[1],w.Point(100,50)) < .05f,"waypoint survives resume");
                g.Step(new Keys { map=true },.033f);
                g.Step(new Keys { click=true, mx=900, my=518 },.033f);
                Expect(!g.settings.pinned[1], "clear individual pin");
                g.Step(new Keys { back=true },.033f);
                g.Step(new Keys { craft=true },.033f);
                g.Step(new Keys { click=true, mx=800, my=585 },.033f);
                Expect(g.page==Page.Build && g.select==(int)B.Bench-1,"workbench shortcut selects correct plan");
            }
            using (var old = new Session(Path.Combine(root,"legacy")))
            {
                old.Start("Fern",false,false,7524);
                old.Me.bag.qty = new int[40];
                old.Me.bag[I.SteelAxe] = 1;
                old.State.structures.Add(new Piece{kind=B.Chest,hp=110,p=w.Point(0,1),box=new Bag{qty=new int[40]}});
                old.Checkpoint();
            }
            using (var next = new Session(Path.Combine(root,"legacy")))
            {
                next.Start("Fern",false,true);
                Expect(next.Me.bag[I.SteelAxe]==1 && next.Me.bag[I.Iron]==0 && next.State.structures.Last().box[I.Stew]==0,
                    "3.1 save expands inventory and cache without losing old tools");
            }
        }
    }
}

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
        static void LightningChecks()
        {
            var sim=new Simulation(new Run{seed=7524,day=12,spawn=999,nextWeather=999,nextEvent=999});
            var s=sim.s;
            var h=sim.Join("Rowan");
            var guest=sim.Join("Robin");
            var mark=h.p;
            guest.p=mark+Vector3.UnitX;
            s.stormMark=mark;s.strikeAt=.5f;
            for(int i=0;i<10;i++)sim.Tick(.025f);
            var forecast=Codec.Decode<Run>(Codec.Encode(s.SnapshotCopy()));
            Expect(forecast.stormMark==mark && forecast.strikeAt==.5f && h.hp==100,
                "delayed lightning mark survives a network snapshot");
            guest.p=sim.land.Ground(mark+Vector3.UnitZ*4);
            for(int i=0;i<20;i++)sim.Tick(.025f);
            var hit=s.sounds.Single(q=>q.bolt);
            Expect(h.hp==70 && h.cause=="Lightning" && guest.hp==100 && s.strikeAt==0 && D(hit.p,mark)<.01f,
                "weather bolt lands once at the locked mark and can be dodged");
            var snapshot=Codec.Decode<Run>(Codec.Encode(s.SnapshotCopy()));
            Expect(new Frame{run=snapshot}.Valid() && snapshot.sounds.Any(q=>q.bolt && q.p==hit.p),
                "shared impact carries the same thunder and strike coordinates");
            foreach(bool mobile in new[]{false,true})
            {
                var view=new View();
                var bolt=View.BoltMesh(32+(hit.id&3));
                bool seen=false;
                view.draw=(mesh,pose,mode)=>{
                    if(mesh.Count==bolt.Count && mode==5 && pose.Translation==hit.p)seen=true;
                };
                view.Begin(snapshot,sim.land,h,0,false,mobile,false);
                view.animationTime=hit.at+.1f;
                view.StormEffects();
                Expect(seen && bolt.pos.Max(p=>p.Y)>75,"cloud-to-ground channel on "+(mobile?"Quest":"desktop"));
                seen=false;view.animationTime=hit.at+1;
                view.StormEffects();
                Expect(!seen,"bolt fades without replaying a hit");
            }
            h.hp=100;
            var roof=new Piece{p=mark+Up*2.6f,hp=180,kind=B.Floor};
            s.structures.Add(roof);
            sim.Lightning(mark,true);
            Expect(h.hp==100 && roof.hp==138 && Abs(s.sounds.Last().p.Y-roof.Top(mark))<.01f,
                "Tempest bolt lands on the highest covering surface");
            s.structures.Clear();guest.p=mark+Vector3.UnitX;
            guest.invulnerable=true;
            sim.Lightning(mark,true);
            Expect(h.hp==54 && guest.hp==100,"Creative immunity and Survival damage share the same bolt");
        }

        static void FlightArtChecks()
        {
            foreach(var kind in new[]{K.Mothman,K.Tempest})
            {
                var rig=Art.Animal(kind);
                var a=new Beast{kind=kind,air=4,id=3};
                var view=new View();
                Matrix4x4 upper=default,tip=default;
                view.draw=(mesh,pose,mode)=>{
                    if(mesh==rig.starboardWing)upper=pose;
                    if(mesh==rig.starboardTip)tip=pose;
                };
                Matrix4x4 first=default;
                bool joined=true,moving=false;
                for(int i=0;i<90;i++)
                {
                    a.age=view.animationTime=i*.1f;
                    a.bank=.4f*Sin(a.age);
                    a.windup=kind==K.Tempest?Max(0,1.58f-a.age):0;
                    view.FlyPose(a,rig,Matrix4x4.Identity,0,0);
                    joined&=Vector3.Distance(Vector3.Transform(rig.wingJoint,upper),tip.Translation)<.001f;
                    Matrix4x4.Invert(upper,out var inverse);
                    var local=tip*inverse;
                    if(i==0)first=local;
                    else moving|=Abs(local.M11-first.M11)>.02f || Abs(local.M12-first.M12)>.02f;
                }
                Expect(joined && moving,"articulated wing stays attached throughout flight / "+kind);
            }
        }

        static void ExpeditionChecks(string root)
        {
            LightningChecks();
            FlightArtChecks();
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
            Expect(h.hp < 60 && s.sounds.Any(q=>q.bolt && D(q.p,a.aim)<.01f), "Tempest strikes exposed position");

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

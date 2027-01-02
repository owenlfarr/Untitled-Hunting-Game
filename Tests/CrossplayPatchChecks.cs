using System;
using System.IO;
using System.Linq;
using System.Numerics;
using static Ridge.M;
using static System.MathF;

namespace Ridge
{
    public static partial class Checks
    {
        static void CrossplayPatchChecks(string root)
        {
            var sim=new Simulation(7524);
            var h=sim.Join("Hemlock");
            var s=sim.s;
            var w=sim.land;
            var c=sim.inputs[h.id];
            s.animals.Clear();
            s.nextTraveller=s.spawn=s.nextEvent=9000;
            var origin=w.Point(0,0);
            void Ticks(int n=1) { for(int j=0;j<n;j++) sim.Tick(.025f); }
            for(int i=1;i<(int)I.Count;i++) h.bag[(I)i]=10;
            var bench=new Piece { kind=B.Bench,p=origin+Vector3.UnitZ*1.5f,hp=90 };
            s.structures.Add(bench);
            c.forward=1; Ticks(18); c.forward=0;
            Expect(h.p.Z>.4f && h.p.Z<1 && !bench.Blocks(h.p),"solid workbench stops forward motion");
            bench.rot=1;
            Expect(bench.Blocks(bench.p+Vector3.UnitZ*.8f) && !bench.Blocks(bench.p+Vector3.UnitX*.8f),
                "rotated bench footprint follows model");
            sim.Do(h,new Controls{action=Act.Craft,arg=Array.FindIndex(Catalog.Recipes,x=>x.item==I.Arrow)});
            Expect(h.bag[I.Arrow]==13 && h.bag[I.Stick]==7 && h.bag[I.Rock]==8 && h.bag[I.Fiber]==9,
                "bench produces three arrows and charges all three materials");
            s.structures.Clear();
            h.p=origin;
            var wall=new Piece{kind=B.Wall,p=origin+Vector3.UnitZ*1.5f,hp=100};
            s.structures.Add(wall);
            var lamp=s.Preview(h,w,B.Lantern,0,out string reason);
            Expect(reason=="" && lamp.mounted && lamp.p.Y>h.p.Y+1 && !lamp.Overlaps(wall) && lamp.p.Z<wall.p.Z,
                "lantern mounts on near face above floor " + reason);
            h.pitch=-1.15f;
            var floorLamp=s.Preview(h,w,B.Lantern,0,out reason);
            Expect(reason=="" && !floorLamp.mounted,"floor lantern still available " + reason);
            h.pitch=0;
            s.structures.Clear();
            var barrel=new Piece { kind=B.Catcher,p=origin+Vector3.UnitZ*1.44f,hp=100,fuel=4 };
            s.structures.Add(barrel);
            h.pitch=-.52f;
            Expect(s.Look(h,w).label.Contains("FULL  4/4"),"full rain barrel shows four available drinks");
            barrel.fuel=2.1f;
            Expect(s.Look(h,w).label.Contains("2/4"),"barrel shows only whole servings");
            h.pitch=0;
            s.structures.Clear();
            var roof=new Piece{kind=B.HalfFloor,p=origin+Up*2.4f,hp=190};
            s.structures.Add(roof);
            var v=new View();
            float time=0;
            void Frame(bool zoom=false) => v.Begin(s,w,h,time+=.04f,false,false,zoom);
            s.clock=150;
            s.weather=(int)Sky.Rain;
            Frame();
            Expect(v.Sheltered(h.Eye) && !v.Sheltered(h.Eye+Vector3.UnitZ) && !v.Sheltered(h.Eye+Up),
                "half floor clips only precipitation below its footprint");
            Expect(v.RainVolume>0 && v.RainVolume<.005f,"rain starts softly");
            for(int i=0;i<180;i++) Frame();
            Expect(v.RainVolume<.03f,"roof muffles rain");
            barrel.p=origin; barrel.fuel=0;
            s.structures.Add(barrel);
            Ticks(3);
            Expect(barrel.fuel==0,"rain cannot fill a barrel through a roof");
            s.structures.Remove(roof);
            Ticks(3);
            Expect(barrel.fuel>0,"outside rain fills a barrel");
            s.structures.Clear();
            for(int i=0;i<30;i++) Frame();
            Expect(v.RainVolume>.14f && v.RainVolume<=.16f,"outdoor rain capped");
            s.weather=(int)Sky.Clear;
            Frame();
            Expect(v.RainVolume>.13f,"brief fade when weather clears");
            h.p=w.Sites.First(x=>x.Hut).pos; Frame();
            Expect(v.Sheltered(h.Eye),"cabin blocks rain");
            var cave=w.Sites.First(x=>x.kind==Node.Cave);
            h.p=w.Chamber(cave,0,12);
            Frame();
            Expect(v.light==s.Light && v.light>.95f && v.caveVolume.W>0 && v.Sheltered(h.Eye),
                "cave retains daylight outside, with local shade and cover");
            h.p=origin;
            h.held=I.Rifle;
            Frame(true);
            Expect(v.fov>18 && v.fov<67,"rifle zoom eases in");
            for(int j=0;j<5;j++) Frame(true);
            Expect(Abs(v.fov-18)<.001f,"rifle reaches full magnification");
            Frame(); Expect(v.fov>18 && v.fov<67,"rifle zoom eases out");
            var stand=new Piece{kind=B.Stand,p=w.Point(0,3),hp=120};
            s.structures.Add(stand);
            c.forward=1;
            Ticks(10);
            Expect(h.climbing && h.p.Y>origin.Y,"walk to the stand ladder without pressing E");
            for(int i=0;i<44 && h.climbing;i++)Ticks();
            Expect(!h.climbing && Abs(h.p.Y-stand.p.Y-2.59f)<.02f,"walk off at the upper platform");
            c.forward=-1; Ticks(10);
            Expect(h.climbing,"back onto ladder from the top");
            c.forward=0; sim.Do(h,new Controls{action=Act.Jump});
            s.structures.Clear();
            var tower=w.Sites.First(x=>x.kind==Node.Tower);
            h.p=w.Walk(tower.pos-Vector3.UnitZ*2.37f);
            h.remount=0; h.fall=0;
            c.forward=1; c.vr=true; c.eye=Up*1.65f; Ticks(2);
            Expect(h.climbing,"Quest stick also catches a tower ladder");
            c.forward=0; c.climb=.7f;
            float rung=h.p.Y;
            Ticks(4);
            Expect(h.p.Y>rung+.2f,"manual VR rung pulls still work");
            h.climbing=c.vr=false; c.climb=0; h.p=origin;
            var mate=sim.Join("Aspen");
            var look=sim.inputs[mate.id];
            mate.p=w.Point(1,0);
            s.clock=540; c.yaw=PI;
            var watcher=sim.AddAnimal(K.Watcher,w.Point(0,4));
            watcher.age=103; watcher.alert=8;
            var spot=watcher.p;
            look.yaw=Angle(spot-mate.p);
            Ticks(15);
            Expect(D(watcher.p,spot)<.001f && !watcher.charging,"second hunter pins an enraged Watcher");
            look.yaw=PI; Ticks(6);
            Expect(D(watcher.p,spot)>.08f,"Watcher can advance after both turn away");
            s.animals.Clear();
            var copy=s.SnapshotCopy();
            h.bag[I.Axe]++; s.spent[353]=0;
            Expect(copy.players[0].bag[I.Axe]!=h.bag[I.Axe] && !copy.spent.ContainsKey(353),
                "queued network frame owns inventory and world data");
            sim.AddAnimal(K.Longman,spot);
            var restored=new Simulation(Codec.Decode<Run>(Codec.Encode(s)));
            Expect(!restored.s.animals.Any(a=>a.kind==K.Longman),"retired Longman removed on save load");
            var probes=Enumerable.Range(1,32).Select(i=>V(i*168,0,i*71)).ToList();
            Expect(probes.Select(p=>Almanac.Region(p,7524)).Distinct().Count()>=4 &&
                probes.Count(p=>Almanac.Region(p,7524)!=Almanac.Region(p,908))>10,
                "distant habitat patches vary along one bearing and across world seeds");
            using var g=new Game(Path.Combine(root,"visitor"));
            g.Start(false,false,7524);
            g.Step(new Keys{devNight=true},.03f);
            Expect(g.S.Night && g.Self.bag[I.Wood]==99,"L advances to night and playtest timber refills");
            g.Self.bag[I.Wood]=1;
            g.Step(new Keys(),.03f);
            Expect(g.Self.bag[I.Wood]==99,"playtest wood replenishes after use");
            g.devTimber=false;
            g.Self.bag[I.Wood]=2;
            var visitor=g.S.traveller=g.session.sim.NewTraveller(g.session.Land.Point(0,1.75f));
            visitor.impostor=false;
            visitor.ask=I.Wood; visitor.count=2;
            var next=g.session.sim.NewTraveller(visitor.p);
            Expect(!g.MarkVisitor(visitor,"321") && !g.MarkVisitor(next,"go") && !g.MarkVisitor(visitor,"32x1go"),
                "visit change and wrong letter reset the sequence");
            foreach(char ch in "321gO") g.Step(new Keys{typed=ch.ToString(),useFood=ch=='g'},.03f);
            Expect(visitor.impostor && visitor.change==0 && g.Self.bag[I.Wood]==2,
                "typing the code marks only this visit without taking payment");
            g.Self.bag[I.Wood]=1;
            g.session.sim.Do(g.Self,new Controls{action=Act.Use});
            Expect(visitor.change==0,"insufficient payment delays change");
            var friend=g.session.sim.Join("Spruce");
            friend.p=origin; friend.yaw=0;
            g.session.sim.Do(friend,new Controls{action=Act.Use});
            Expect(visitor.change>0 && friend.bag[I.Wood]==0,"partner trade triggers marked transformation");
            g.S.traveller=next;
            next.impostor=false;
            g.session.sim.Do(friend,new Controls{action=Act.MarkTrader,visitor=visitor.id});
            Expect(!next.impostor,"late packet cannot affect a later visit");
        }
    }
}

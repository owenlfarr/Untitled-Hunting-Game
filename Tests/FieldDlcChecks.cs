using System.IO;
using System.Linq;
using System.Numerics;
using static Ridge.M;

namespace Ridge
{
    public static partial class Checks
    {
        static void FieldDlcChecks(string root)
        {
            var bag=new Bag();
            Expect(bag.Give(I.Wood,99) && bag.Give(I.Wood,99) && bag.Slots==2 &&
                bag.At(1)==I.Wood && bag.StackCount(1)==99,"two complete stacks of timber");
            Expect(bag.Give(I.Wood,99*22-1) && bag.Give(I.Wood) && !bag.Give(I.Wood) &&
                bag.Slots==24 && !bag.Fits(I.Stick,1),"stack overflow respects pack limit");
            bag[I.Wood]=99*23+1;
            Expect(bag.CanCraft(Catalog.Recipes.First(r=>r.item==I.Stick)),"craft can consume the last slot");
            using var g=new Game(Path.Combine(root,"field-dlc"));
            g.Start(false,false,7524);
            var sim=g.session.sim;
            var w=sim.land;
            var s=g.S;
            var h=g.Self;
            s.animals.Clear();s.spawn=s.nextEvent=8000;
            sim.Tick(.02f);
            void Use()=>sim.Do(h,new Controls{action=Act.Use});
            Expect(w.Stops.Length==11 && Enumerable.Range(0,11).All(i=>Almanac.Region(w.Stops[i],s.seed)==System.Math.Min(i/2,4)),"field sites span all five habitats");
            g.page=Page.Map;
            g.Step(new Keys{click=true,mx=611,my=100},.02f);
            g.Step(new Keys{click=true,mx=248,my=199},.02f);
            Expect(g.page==Page.Play && g.settings.pinned[g.settings.pinIndex] && g.settings.pins[g.settings.pinIndex]==w.Stops[0],"field log pins the ranger station");
            h.p=w.Stops[0];Use();Use();
            Expect(h.bag[I.Camera]==1 && h.bag[I.Film]==6,"one camera supply per day");
            h.p=w.Moon(0);
            Expect(s.FieldPrompt(h,w,out _,out _)==null,"no daylight moonflowers");
            s.clock=361;Use();Use();
            Expect(h.bag[I.Moonflower]==2,"night flowers harvest once");
            int seen=0;
            for(int day=1;day<=5;day++)
            {
                s.nightDay=s.day=day;s.clock=470;
                for(int i=0;i<7;i++) if(s.Happening(i)) seen|=1<<i;
            }
            Expect(seen==127,"all seven events can occur");
            s.nightDay=s.day=1;
            h.p=w.EventPoint(2);Use();
            Expect(h.onTrain,"midnight train boarding");
            s.clock=510;
            sim.Locomotion(h,new Controls(),.02f,true,out _);
            Expect(D(h.p,w.EventPoint(2))>10,"train carries rider");
            Use();
            Expect(!h.onTrain && h.bag[I.Silver]==4 && !s.Happening(2),"mail car loot and safe exit");
            h.p=w.EventPoint(4);Use();
            Expect(h.inCrypt && h.p.Y<w.EventPoint(4).Y-10,"bell opens underground crypt");
            h.p+=Vector3.UnitZ*5;Use();Use();
            Expect(!h.inCrypt && h.bag[I.Relic]==2,"crypt reward and return");
            h.p=w.Point(0,0);
            var subject=sim.AddAnimal(K.Watcher,w.Point(0,6));
            h.held=I.Camera;h.yaw=0;h.pitch=0;h.cool=0;
            sim.Do(h,new Controls{action=Act.Attack});
            int bit=1<<(int)K.Watcher;
            Expect((h.photographed&bit)!=0 && h.bag[I.Film]==5,"photograph consumes one frame");
            s.tracks.Add(new Trail{species=K.Watcher,p=h.p});
            subject.alert=5;
            sim.Tick(.02f);
            Expect((h.tracked&bit)!=0 && (h.confronted&bit)!=0,"record tracks and live encounter");
            s.animals.Clear();s.day++;s.clock=1;sim.Tick(.02f);
            Expect((h.survived&bit)!=0,"surviving until dawn records encounter");
            h.bag[I.WatcherTrophy]=h.bag[I.Hardwood]=h.bag[I.Soul]=2;
            s.hunted|=bit;
            s.structures.Add(new Piece{kind=B.Bench,hp=100,p=h.p});
            for(int i=0;i<2;i++)sim.Do(h,new Controls{action=Act.Mount,arg=(int)K.Watcher});
            var restored=Codec.Decode<Run>(Codec.Encode(s));
            Expect(restored.mounted==bit && restored.players[0].bag[I.Soul]==1 && restored.players[0].photographed==bit,
                "one mount per species and persistent research");
        }
    }
}

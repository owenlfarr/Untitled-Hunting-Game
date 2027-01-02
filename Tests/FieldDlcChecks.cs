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
            CheckMonuments(w);
            Expect(h.discoveries.All(id=>id<0),"a fresh log does not know any monuments");
            g.page=Page.Map;
            g.Step(new Keys{click=true,mx=611,my=100},.02f);
            g.Step(new Keys{click=true,mx=578,my=222},.02f);
            Expect(g.page==Page.Map && !g.settings.pinned.Any(p=>p),"unvisited sites cannot be pinned from a blank journal");
            h.p=w.Entrance(0);h.yaw=0;
            for(int tick=0;tick<20;tick++)sim.Tick(.02f);
            Expect(h.discoveries.Contains(0) && !h.discoveries.Contains(Field.Places.Length),"seeing one station does not reveal another");
            g.Step(new Keys{click=true,mx=578,my=222},.02f);
            Expect(g.page==Page.Play && g.settings.pinned[g.settings.pinIndex] && g.settings.pins[g.settings.pinIndex]==w.Entrance(0),"field log pins the discovered entrance");
            void Face(Vector3 p)
            {
                h.p=w.Ground(p-Vector3.UnitZ*1.5f);
                h.yaw=0;h.pitch=System.MathF.Atan2(p.Y-h.Eye.Y,1.5f);
            }
            Face(w.ConsolePoint(0,false));Use();
            Expect(h.bag[I.Camera]==0 && !h.suppliedSites.Contains(0),"a locked supply station cannot be looted first");
            Face(w.ConsolePoint(0,true));Use();
            Expect(h.restoredSites.Contains(0) && !h.suppliedSites.Contains(0),"reading the dispatch unlocks the infirmary");
            Face(w.ConsolePoint(0,false));Use();
            var copy=s.SnapshotCopy();
            var playerCopy=Codec.Decode<Run>(Codec.Encode(copy)).players[0];
            Expect(playerCopy.discoveries.Contains(0) && playerCopy.restoredSites.Contains(0) && playerCopy.suppliedSites.Contains(0) &&
                !ReferenceEquals(copy.players[0].discoveries,h.discoveries),"journal survives save and multiplayer snapshot");
            Face(w.SupplyPoint(0)+Up*.56f);
            Use();
            var crate=s.CacheFocus(h,w);
            Expect(crate!=null && crate.open,"ranger station has an interactive crate");
            sim.Do(h,new Controls{action=Act.TakeStack,arg=(int)I.Camera});
            sim.Do(h,new Controls{action=Act.TakeStack,arg=(int)I.Film});
            Use();
            Expect(h.bag[I.Camera]==1 && h.bag[I.Film]==6 && crate.box[I.Camera]==0,"one shared camera supply");
            Face(w.Moon(0)+Up*.42f);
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
            Face(w.EventPoint(2)+Up);Use();
            Expect(h.onTrain,"midnight train boarding");
            s.clock=510;
            sim.Locomotion(h,new Controls(),.02f,true,out _);
            Expect(D(h.p,w.EventPoint(2))>10,"train carries rider");
            Use();
            Expect(!h.onTrain && h.bag[I.Silver]==2 && h.bag[I.Shell]==0 && !s.Happening(2),"mail car loot and safe exit");
            Face(w.EventPoint(4)+Up);Use();
            Expect(h.inCrypt && h.p.Y<w.EventPoint(4).Y-10,"bell opens underground crypt");
            h.p+=Vector3.UnitZ*5;Use();Use();
            Expect(!h.inCrypt && h.bag[I.Relic]==1 && h.bag[I.Diamond]==0,"crypt reward and return");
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
            h.held=I.Knife;h.cool=0;h.yaw=0;
            subject.hp=1;subject.p=h.p+Vector3.UnitZ;
            sim.Do(h,new Controls{action=Act.Attack});
            Expect((s.hunted&bit)!=0 && (h.woundedSpecies&bit)!=0 && s.drops.Any(d=>d.item==I.Soul) &&
                s.drops.Any(d=>d.item==I.WatcherTrophy),"monster injury, kill and trophy drops");
            s.animals.Clear();s.day++;s.clock=1;sim.Tick(.02f);
            Expect((h.survived&bit)!=0,"surviving until dawn records encounter");
            Expect(h.discoveries.Contains(0) && h.restoredSites.Contains(0) && !h.suppliedSites.Contains(0) &&
                !h.gatheredFlowers.Contains(0),"dawn restocks without erasing discoveries");
            h.bag[I.WatcherTrophy]=h.bag[I.Hardwood]=h.bag[I.Soul]=2;
            s.structures.Clear();
            bool placed=false;
            for(int radius=1;radius<=8 && !placed;radius++)
                for(int i=0;i<16 && !placed;i++)
                {
                    h.p=w.Ground(Dir(i*Turn/16)*radius*4);h.yaw=i*Turn/16;h.pitch=0;h.vr=false;
                    var preview=s.TrophyPreview(h,w,K.Watcher,0,out string problem);
                    if(problem!="")continue;
                    sim.Do(h,new Controls{action=Act.Mount,arg=(int)K.Watcher});
                    placed=s.structures.Any(t=>t.kind==B.Trophy && t.postId==(int)K.Watcher);
                }
            Expect(placed,"build trophy in the world without a workbench");
            var restored=Codec.Decode<Run>(Codec.Encode(s));
            Expect(restored.mounted==bit && restored.players[0].bag[I.Soul]==1 && restored.players[0].photographed==bit &&
                restored.structures.Any(t=>t.kind==B.Trophy && t.postId==(int)K.Watcher),
                "trophy material cost, physical display and persistent research");
            g.devTimber=false; // Exercise the normal crafting cost without the playtest refill.
            s.structures.Clear();
            s.structures.Add(new Piece{kind=B.Bench,hp=100,p=h.p});
            h.bag=new Bag();h.bag[I.Wood]=1;g.page=Page.Craft;g.select=0;
            g.Step(new Keys{click=true,mx=781,my=168},.04f);
            g.Step(new Keys{click=true,mx=834,my=582},.04f);
            Expect(h.bag[I.Wood]==0 && h.bag[I.Stick]==4,"ready filter sends the original recipe ID");
            h.bag[I.Nightfish]=1;
            sim.Do(h,new Controls{action=Act.Equip,arg=(int)I.Nightfish});
            Expect(h.staminaUntil>s.elapsed && h.bag[I.Nightfish]==0,"nightfish effect expires on world time");
            var cave=w.Sites.First(x=>x.kind==Node.Cave);
            h.p=w.Cap(cave)-Vector3.UnitZ;h.p.Y=w.Surface(h.p);h.yaw=0;h.pitch=System.MathF.Atan2(w.Cap(cave).Y+.29f-h.Eye.Y,1);s.clock=400;s.nightDay=s.day;Use();
            Expect(h.bag[I.Ghostcap]==2,"night mushrooms inside a cave");
            s.day=s.nightDay=5;s.claimed=0;Face(w.EventPoint(6)+Up);Use();
            Expect(h.bag[I.Rifle]==0 && !s.Gone(cave.id),"black market rejects other currency");
            h.bag[I.HollowTrophy]=1;Use();
            Expect(h.bag[I.Lockwork]==1 && h.bag[I.Rifle]==0 && h.bag[I.HollowTrophy]==0,"black market takes exactly one trophy");
        }
    }
}

using System;
using System.Linq;
using System.Numerics;
using static Ridge.M;
using static System.MathF;
namespace Ridge
{
    public static partial class Checks
    {
        static void RidgeUpdateChecks(string root)
        {
            var sim = new Simulation(7524);
            var h = sim.Join("Elk");
            var s = sim.s;
            var w = sim.land;
            var c = sim.inputs[h.id];
            void Tick(int count) { for(int i=0;i<count;i++) sim.Tick(.025f); }
            void Use() => sim.Do(h, new Controls { action=Act.Use });
            Expect(s.animals.Count<=4 && s.animals.All(a=>D(a.p,h.p)>30),"no herd placed beside spawn");
            s.animals.Clear();
            s.spawn=s.nextTraveller=s.nextEvent=9000;
            foreach(var node in w.Near(h.p,9)) s.spent[node.id]=0;
            var origin=w.Point(0,0);
            var deck=new Piece{kind=B.Floor,p=origin+Up*2.4f,hp=110};
            s.structures.Add(deck);
            h.p=deck.p+.19f*Up;
            h.bag[I.Wood]=90;
            h.bag[I.Stick]=8;
            Piece Preview(B kind, int rotation=0)
            {
                var p=s.Preview(h,w,kind,rotation,out string error);
                Expect(error=="" && Abs(p.p.Y-deck.p.Y)<.001f,"snap "+kind+" "+error);
                return p;
            }
            var balcony=Preview(B.HalfFloor);
            Expect(balcony.p.Z==2.25f && balcony.Covers(balcony.p+Vector3.UnitX*1.4f) &&
                !balcony.Covers(balcony.p+Vector3.UnitZ*.8f), "half footprint");
            s.structures.Add(balcony);
            h.p.X=.75f; h.p.Z=1.5f;
            var corner=Preview(B.QuarterFloor);
            s.structures.Add(corner);
            Expect(corner.p.X==.75f && corner.p.Z==3.75f && !corner.Covers(corner.p-Vector3.UnitX), "quarter footprint");
            var gate=Preview(B.Wicket);
            Expect(gate.p.Z==3 && gate.p.X==.75f && gate.Blocks(gate.p) && !gate.Blocks(gate.p+Vector3.UnitX*1.2f),"short gate edge");
            s.structures.Add(gate);h.pitch=-.58f;
            Use(); Tick(22);
            Expect(gate.open && !gate.Blocks(gate.p),"short gate swings clear");
            h.p.Z=2.85f;
            var rail=Preview(B.Rail);
            Expect(rail.p.Z==4.5f && rail.p.X==.75f,"outer edge rail");
            h.p=deck.p+Up*.19f;
            h.p.Z=-1; h.p.X=.75f; h.pitch=-1.01f;
            var middle=Preview(B.Rail);
            Expect(middle.p.Z==0,"rail through floor midpoint");
            h.pitch=0;
            h.yaw=PI/2; h.p.X=0; h.p.Z=0;
            var east=Preview(B.HalfFloor,1);
            Expect(east.p.X==2.25f && east.ZExtent==1.5f,"turn balcony east");
            s.structures.Clear();
            h.p=origin;
            h.yaw=0;
            foreach (var kind in new[]{B.BeanBed,B.SquashBed})
            {
                var bed=new Piece{kind=kind,p=w.Point(0,1.4f),hp=80};
                s.structures.Add(bed);
                h.held=I.Sickle; h.bag[I.Sickle]=1; h.pitch=c.pitch=-.8f;
                Use(); Expect(bed.fuel>0,"plant "+kind);
                bed.fuel=179.99f;
                Tick(2); Use();
                I crop=Catalog.Crop(kind);
                h.food=15;
                sim.Do(h,new Controls{action=Act.Equip,arg=(int)crop});
                Expect(bed.fuel==0 && h.bag[crop]>0 && h.food>15,"eat "+crop);
                s.structures.Clear();
            }
            var old=new Bag{qty=new int[(int)I.Corn]};
            old[I.Hammer]=old[I.Maul]=old[I.Saber]=1;
            var upgraded=Codec.Decode<Bag>(Codec.Encode(old));
            Expect(upgraded.qty.Length==(int)I.Count && upgraded.Slots==1 && upgraded[I.Scrap]==9,"retired tools in 4.0 save");
            Expect(Catalog.Recipes.All(r=>r.item!=I.Maul && r.item!=I.Saber && r.item!=I.Hammer),"retired recipes");
            Expect(Almanac.Book.Select(e=>e.kind).Distinct().Count()==15 && !Almanac.Book.Any(e=>e.kind==K.Longman),"complete bestiary");
            foreach(var e in Almanac.Book)
                Expect(Game.Portrait(e.kind).Cast<int>().Count(p=>p!=0)>80,"illustrated "+e.kind);
            for(int r=0;r<5;r++)
            {
                var p=Almanac.Anchor(r,7524);
                Expect(Almanac.Region(p,7524)==r,"map anchor "+r);
                int night=1+r*3;
                var species=Enumerable.Range(0,64).Select(n=>Almanac.Choose(night,1,n/64f)).ToHashSet();
                Expect(species.SetEquals(Almanac.Book.Where(e=>e.night<=night).Select(e=>e.kind)),
                    "worldwide pool respects night unlocks "+night);
            }
            {
                var regional=new Simulation(7524);
                var scout=regional.Join("Scout");
                var state=regional.s;
                state.day=14;
                state.nextTraveller=state.spawn=9000;
                for (int region=0;region<5;region++)
                {
                    state.clock=490;
                    state.animals.Clear();
                    var point=Almanac.Anchor(region,state.seed);
                    scout.p=regional.land.Ground(point);
                    for(int i=0;i<4 && state.animals.Count==0;i++)
                    {
                        state.nextEvent=0;
                        regional.Tick(.025f);
                    }
                    Expect(state.animals.Count==1 && state.animals.All(a => a.territory==region+1 &&
                        Almanac.Book.Any(e=>e.kind==a.kind)),
                        "director spawns in every region " + region);
                }
            }
            var deer=sim.AddAnimal(K.Hollow,w.Point(0,3));
            deer.alert=15;
            c.yaw=PI;
            Tick(80);
            Expect(deer.reveal==0 && deer.raise==0,"nearby alerted decoy waits behind hunter");
            c.yaw=0; c.pitch=-.17f; c.aiming=true;
            c.menu=true;
            Tick(36);
            Expect(deer.reveal==0,"an open menu cannot trigger a deer");
            c.menu=false;
            Tick(58);
            float phase=deer.reveal;
            c.yaw=PI;
            Tick(50);
            Expect(phase>0 && deer.reveal==phase,"unseen transformation pauses");
            c.yaw=0; c.pitch=0; c.aiming=false;
            s.animals.Clear();
            Tick(1);
            var t=s.traveller=sim.NewTraveller(w.Point(0,6));
            t.impostor=false;
            t.ask=I.Wood; t.count=8; t.reward=I.Iron; t.quantity=4;
            Tick(110);
            Expect(s.FacingTrader(h) && t.hailed,"traveller approaches and offers");
            h.bag[I.Wood]=4; Use();
            Expect(!t.leaving && h.bag[I.Wood]==4,"insufficient payment");
            h.bag[I.Wood]=12; Use(); Use();
            Expect(t.leaving && h.bag[I.Wood]==4 && h.bag[I.Iron]==4,"single payout");
            t=s.traveller=sim.NewTraveller(w.Point(0,2));
            t.impostor=true; t.ask=I.Wood; t.count=3;
            Use();
            Tick(24);
            var frame=Codec.Decode<Frame>(Codec.Encode(new Frame{run=s}));
            Expect(frame.Valid() && frame.run.traveller.change>.48f && s.sounds.Any(q=>q.sound==Sfx.scream),"replicated disguise reveal");
            Expect(Enumerable.Range(0,3000).Count(i=>Simulation.FalseTraveller((i+.5f)/3000))==100,"one in thirty threshold");
            Tick(70);
            Expect(s.traveller==null && s.animals.Count(x=>x.kind==K.Wechuge)==1 &&
                   h.bag[I.Wood]==1 && s.sounds.Any(q=>q.sound==Sfx.roar),"one skull beast after payment");
            using(var g=new Game(System.IO.Path.Combine(root,"lantern")))
            {
                g.Start(false,false,7524);
                g.page=Page.Pause;
                g.Step(new Keys{mx=720,my=503,click=true},.02f);
                g.Step(new Keys(),.02f);
                Expect(g.page==Page.Guide,"open undiscovered guide page");
                int blank=g.ui.Count;
                var local=Almanac.Book[Almanac.First(Almanac.Region(g.Self.p,g.S.seed))].kind;
                g.settings.seenMonsters|=1<<(int)local;
                g.Step(new Keys(),.02f);
                Expect(g.page==Page.Guide && g.ui.Count>blank && g.ui.Count>300,"open illustrated guide");
                g.page=Page.Map;
                g.Step(new Keys{mx=800,my=105,click=true},.02f);
                g.Step(new Keys{mx=522,my=382,click=true},.02f);
                Expect(g.page==Page.Guide && g.backPage==Page.Map,"regional map opens local book pages");
                g.page=Page.Play; g.Self.held=I.Glass;
                g.Step(new Keys{right=true},.02f);
                Expect(g.zoom && g.ui.Any(q=>q.color==0x060905),"binocular twin rims");
            }
        }
    }
}

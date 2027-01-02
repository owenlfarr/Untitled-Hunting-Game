using System;
using System.Numerics;
using System.Linq;
using static Ridge.M;

namespace Ridge
{
    public static partial class Checks
    {
        static void CrimsonChecks()
        {
            var sim=new Simulation(7524);
            var s=sim.s;
            var h=sim.Join("Sky");
            var w=sim.land;
            s.animals.Clear();
            s.nextTraveller=s.nextWeather=s.spawn=s.nextEvent=9000;
            var tree=w.Near(Vector3.Zero,7).First(z=>z.id==-4);
            var rock=w.Near(Vector3.Zero,24).First(z=>z.kind==Node.Rock);
            foreach(var z in new[]{tree,rock})
            {
                h.held=z.Tree ? I.Axe : I.Pickaxe;
                h.vr=true;
                h.p=z.pos-Dir(0)*.95f;
                h.cool=0;
                var y=z.Tree ? .96f : .4f;
                var swing=new Controls{action=Act.Attack,vr=true,eye=Up*1.6f,hand=V(0,y+.1f,.48f),
                    bladeFrom=V(-.27f,y,.85f),bladeTo=V(.28f,y,.85f)};
                var rest=swing.Copy();
                rest.bladeTo=rest.bladeFrom;
                sim.Do(h,rest);
                Expect(!s.spent.ContainsKey(z.id),"resting tool cannot gather "+z.kind);
                sim.Do(h,swing);
                sim.Do(h,swing);
                Expect(s.spent.TryGetValue(z.id,out int hits) && hits==(z.Tree ? 5 : 2),"swept VR strike counts once on "+z.kind);
            }
            h.vr=false;
            h.p=w.Point(0,0);
            h.yaw=h.pitch=0;
            var wall=new Piece{kind=B.Wall,p=h.p+Dir(0)*1.4f,hp=80};
            s.structures.Add(wall);
            // Test the conventional upgrades before gathering stone. MineChecks
            // covers reinforcing a basic wall directly when stone is on hand.
            h.bag[I.Iron]=5; h.bag[I.Rock]=0; h.bag[I.Scrap]=4;
            for(int step=1;step<=4;step++)
            {
                if(step==3) h.bag[I.Rock]=12;
                sim.Do(h,new Controls{action=Act.Upgrade});
                Expect(wall.level==step && wall.hp==wall.MaxHP,"in-place upgrade to "+wall.Grade);
            }
            Expect(h.bag[I.Iron]+h.bag[I.Rock]+h.bag[I.Scrap]==0,"upgrade material totals");
            h.bag[I.Berry]=1; h.food=10;
            sim.Do(h,new Controls{action=Act.Equip,arg=(int)I.Berry});
            Expect(h.food==12 && h.bag[I.Berry]==0,"berry restores two hunger");
            s.structures.Clear();
            var peak=w.Sites.Single(z=>z.Summit);
            h.p=w.Walk(peak.pos-Dir(0)*1.94f);
            var c=sim.inputs[h.id];
            c.forward=1;
            sim.Tick(.025f);
            Expect(h.climbing,"mount the summit ladder");
            for(int i=0;i<800 && h.climbing;i++)sim.Tick(.025f);
            c.forward=0;
            Expect(!h.climbing && Math.Abs(h.p.Y-peak.pos.Y-36)<.05f,"summit platform supports hunter");
            sim.Do(h,new Controls{action=Act.Use});
            Expect(h.bag[I.Glider]==0 && !h.climbing,"old summit no longer contains glider or button mounting");
            var cell=w.Sites.Single(z=>z.kind==Node.CellTower);
            for(int i=0;i<2;i++)
            {
                h.p=cell.GliderPoint(i)-Vector3.UnitZ*.7f;h.pitch=-1.08f;h.yaw=0;c.yaw=0;
                sim.Do(h,new Controls{action=Act.Use});
                Expect(h.bag[I.Glider]==i+1 && s.Gone(Spot.TowerGliderId(i)),"one of two cell tower gliders collected "+i+" / "+h.message);
            }
            Expect(!Catalog.Recipes.Any(r=>r.item==I.Glider),"gliders are not craftable");
            h.p=cell.pos+V(0,cell.Platform,2.6f);h.fall=0;h.remount=0;h.climbing=false;
            c.forward=1;
            for(int i=0;i<70 && !h.flying;i++)sim.Tick(.025f);
            Expect(h.flying,"step off tallest tower into flight");
            float altitude=h.p.Y;
            c.forward=0; c.side=.75f;
            for(int i=0;i<35;i++)sim.Tick(.025f);
            Expect(h.bank>.4f && h.glideYaw>.2f && h.p.Y<altitude,"bank and lose altitude");
            c.side=0;
            // Relaunch over a known open area independently of the procedural tower location.
            h.p=w.Point(0,0);h.fall=0;h.flying=false;h.landingFromFlight=false;
            h.p+=Up*12; h.fall=-1;
            var bars=new Controls{vr=true,fingers=64,support=64,hand=V(.34f,1,.25f),off=V(-.34f,1,.25f),eye=Up*1.6f};
            sim.Locomotion(h,bars,.025f,true,out _);
            Expect(h.flying,"VR hand span and grips deploy glider");
            h.p=w.Point(0,0); h.fall=0; h.flying=false;
            s.structures.Clear();
            int[] lengths=Enumerable.Range(1,40).Select(day=>new Run{day=day,seed=s.seed}.NightEnd-360).ToArray();
            Expect(lengths.All(t=>t>=360 && t<=480) && lengths.Distinct().Count()>12,"seeded six to eight minute nights");
            for(int n=10;n<=40;n+=10)
            {
                s.day=n; s.clock=359.98f;
                Expect(!s.BloodMoon && !s.Night,"six minute daylight on day "+n);
                sim.Tick(.025f);
                Expect(s.BloodMoon && s.NightEnd==840,"full eight minute Blood Moon "+n);
            }
            s.animals.Clear();
            s.clock=514.99f; sim.Tick(.025f);
            Expect(s.animals.Count(a=>a.kind==K.HollowKing)==1 && s.kingNight==40,"one authoritative King");
            var saved=Codec.Decode<Run>(Codec.Encode(s));
            var loaded=new Simulation(saved);
            Expect(new Frame{run=saved}.Valid() && saved.NightEnd==s.NightEnd && saved.clock==s.clock,"Blood Moon snapshot preserves time and remains valid");
            saved.animals.Clear(); saved.clock=600.99f;
            loaded.Tick(.025f);
            Expect(!saved.animals.Any(a=>a.kind==K.HollowKing),"no King respawn after defeat on reload");
            s.clock=839.99f; sim.Tick(.025f);
            Expect(s.day==41 && !s.BloodMoon && !s.animals.Any(a=>a.Monster),"sunrise clears Blood Moon");
        }
    }
}

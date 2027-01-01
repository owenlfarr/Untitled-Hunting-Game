using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using static Ridge.M;

namespace Ridge
{
    public static partial class Checks
    {
        static void CheckMonuments(Wilderness w)
        {
            var other=new Wilderness(w.seed);
            Expect(w.Stops.SequenceEqual(other.Stops),"monument placement agrees between host and guest");
            Expect(Field.Places.Length==14 && Expedition.All.Length==Field.Places.Length &&
                Field.Finds.Length==Field.Places.Length && w.Stops.Length>64,"fourteen complete destination records with independent repeat visits");
            bool spread=true,flat=true,unique=true;
            for(int i=0;i<w.Stops.Length;i++)
            {
                int type=Wilderness.KindAt(i);
                var p=w.Stops[i];
                if(type<11)spread&=Almanac.Region(p,w.seed)==Math.Min(type/2,4);
                for(int j=0;j<i;j++)unique&=D(p,w.Stops[j])>=(type==Wilderness.KindAt(j)?810:150);
                int edge=(int)Wilderness.Extent(type)+3;
                for(int x=-edge;x<=edge;x+=3)for(int z=-edge;z<=edge;z+=3)
                    flat&=w.Y(p.X+x,p.Z+z)==p.Y && w.Shore(p.X+x,p.Z+z)>0;
                flat&=w.Yard(p.X,p.Z) && !w.FieldWall(w.Entrance(i)) && !w.FieldWall(w.Moon(i));
            }
            Expect(flat && unique && spread,"dry level pads, open entrances, separated sites and habitat matches");
            for(int k=0;k<Field.Places.Length;k++)
            {
                var plan=MonumentPlan.For(k);
                var copies=w.Stops.Where((p,i)=>Wilderness.KindAt(i)==k).ToArray();
                Expect(copies.Length>=5 && copies.Any(p=>D(p,Vector3.Zero)>3000) &&
                    plan.g.Count>3000 && plan.g.Count<65000 && plan.g.pos.All(p=>p.LengthSquared()<6400) &&
                    Reachable(plan,k),Field.Places[k]+" / distant copies and walkable routes to both terminals");
            }
            var sim=new Simulation(new Run{seed=w.seed},w);
            var host=sim.Join("Surveyor");
            var guest=sim.Join("Reader");
            guest.vr=true;guest.eye=V(0,1.6f,0);
            foreach(int i in Enumerable.Range(0,Field.Places.Length).Concat(new[]{32,64,w.Stops.Length-1}))
            {
                guest.bag=new Bag();
                foreach(bool clue in new[]{true,false})
                {
                    var point=w.ConsolePoint(i,clue);
                    guest.p=w.Ground(point-Vector3.UnitZ);
                    if(!sim.s.FieldGripPoint(guest,w,out var grip) || grip!=point)throw new Exception("No grip at "+i);
                    sim.Do(guest,new Controls{action=Act.Use,vr=true});
                }
                if(!guest.suppliedSites.Contains(i) || guest.bag[Field.Finds[Wilderness.KindAt(i)]]==0)
                    throw new Exception("No reward at "+i);
            }
            Expect(guest.suppliedSites.Count==Field.Places.Length+3 && host.discoveries.Count==0 &&
                   host.restoredSites.Count==0,"every objective works in VR and each player and location has independent progress");
        }

        // Flood-fill from the public entrance with a slightly oversized hunter.
        static bool Reachable(MonumentPlan plan,int kind)
        {
            int limit=(int)(Wilderness.Extent(kind)+3)*2;
            var visited=new bool[2*limit+1,2*limit+1];
            var open=new Queue<(int x,int z)>();
            void Enqueue(int x,int z)
            {
                if(Math.Abs(x)>limit || Math.Abs(z)>limit || visited[x+limit,z+limit] ||
                    plan.Occupied(V(x*.5f,0,z*.5f),1.8f,.34f))return;
                visited[x+limit,z+limit]=true;
                open.Enqueue((x,z));
            }
            bool Readable(Vector3 p,Vector3 target)=>D(p,target)<1.55f &&
                plan.OpenLine(p+Up*1.65f,target);
            Enqueue(0,-limit);
            bool a=false,b=false;
            while(open.Count>0)
            {
                var (x,z)=open.Dequeue();
                var point=V(x*.5f,0,z*.5f);
                a|=Readable(point,plan.clue);
                b|=Readable(point,plan.station);
                if(a && b)return true;
                Enqueue(x+1,z);Enqueue(x-1,z);Enqueue(x,z+1);Enqueue(x,z-1);
            }
            return false;
        }
    }
}

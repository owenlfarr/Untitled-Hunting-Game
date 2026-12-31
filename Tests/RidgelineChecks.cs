using System;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Threading;
using static Ridge.M;

namespace Ridge
{
    public static partial class Checks
    {
        static void RidgelineChecks(string root)
        {
            using var game=new Game(Path.Combine(root,"routes"));
            game.Start(false,false,7524);
            var s=game.S;
            var sim=game.session.sim;
            var w=sim.land;
            var h=game.Self;
            s.animals.Clear(); s.spawn=s.nextEvent=9000;
            void Frame(Keys k) => game.Step(k,.025f);
            void E() => Frame(new Keys { interact=true });
            void Click(float x,float y) => Frame(new Keys { mx=x,my=y,click=true });
            foreach(var page in new[]{Page.Cache,Page.Craft,Page.Pack,Page.Build})
            {
                game.page=page;
                E();
                Expect(game.page==Page.Play,"interact releases "+page+" without triggering another action");
            }
            h.bag[I.Wood]=h.bag[I.Scrap]=h.bag[I.Iron]=h.bag[I.Fiber]=99;
            h.p=w.Point(0,0);
            h.yaw=game.yaw=0;
            h.pitch=game.pitch=-.38f;
            sim.Do(h,new Controls{ action=Act.Place,arg=(int)B.ZipPost });
            var a=s.structures.FirstOrDefault(b=>b.kind==B.ZipPost);
            Expect(a!=null && a.postId>0 && s.cables.Count==0 && h.bag[I.Wood]==81 &&
                h.bag[I.Iron]==96 && h.bag[I.Scrap]==94 && h.bag[I.Fiber]==99,"first post costs only the blueprint");
            var b=new Piece{ kind=B.ZipPost,p=w.Point(0,43),postId=s.serial++,hp=260 };
            s.structures.Add(b);
            var fence=new Piece { kind=B.Wall, p=a.p+V(0,0,1.5f), hp=100 };
            s.structures.Add(fence);
            Expect(sim.CheckLine(a,b,out _)=="","nearby wall outside lift does not block a zipline");
            s.structures.Remove(fence);
            bool cleared=false;
            for(int x=-300;x<=300 && !cleared;x+=30)
            {
                var low=new Piece {kind=B.ZipPost,p=w.Point(x,-175)};
                var far=new Piece {kind=B.ZipPost,p=w.Point(x,175)};
                if(sim.CheckLine(low,far,out float rise)!="" || rise<1) continue;
                cleared=true;
                for(int j=0;j<=350;j++)
                {
                    var q=Zipline.Cable(low.p,far.p,j/350f,rise);
                    if(q.Y-Zipline.Harness<w.Y(q.X,q.Z)+.59f) throw new Exception("ridge clearance");
                }
            }
            Expect(cleared,"raised zipline route clears a real ridge");
            var ask=new Controls{ action=Act.ZipBuy,post=a.postId,destination=b.postId };
            var price=Zipline.Price(Vector3.Distance(a.p,b.p));
            Expect(s.BuildCost(B.ZipPost,a.p).SequenceEqual(s.BuildCost(B.ZipPost,b.p)) &&
                Zipline.Price(780)[1]>price[1] && Zipline.Price(840)[1]<=99,"fixed post price and cable price scales with distance");
            game.plan=(int)B.ZipPost;
            E();
            Expect(game.page==Page.Zip && s.cables.Count==0,"E opens route map even after placing a post");
            E();
            Expect(game.page==Page.Play && s.cables.Count==0,"E leaves map without buying");
            E();
            Click(492,372-1.35f*(b.p.Z-a.p.Z));
            Expect(game.page==Page.Zip && s.cables.Count==0 && h.bag[I.Fiber]==99,"selecting a map destination only quotes the cable");
            Click(911,574);
            Expect(s.Linked(a.postId,b.postId) && h.bag[I.Fiber]==99-price[1] &&
                h.bag[I.Iron]==96-price[5] && h.bag[I.Scrap]==94-price[3],"Connect charges the exact quote once");
            sim.Do(h,ask);
            Expect(s.cables.Count==1 && h.bag[I.Fiber]==99-price[1],"duplicate purchase is harmless");
            var c=new Piece{kind=B.ZipPost,p=w.Point(32,4),postId=s.serial++,hp=260};
            s.structures.Add(c);
            ask.destination=c.postId;
            h.bag[I.Fiber]=0;
            sim.Do(h,ask);
            Expect(s.cables.Count==1 && h.bag[I.Iron]==96-price[5],"short payment rejected atomically");
            h.bag[I.Fiber]=99;
            var wall=new Piece{kind=B.Wall,hp=100,p=Zipline.Cable(a.p,c.p,.5f)-Up*2};
            s.structures.Add(wall);
            sim.Do(h,ask);
            Expect(s.cables.Count==1 && h.bag[I.Fiber]==99,"obstruction prevents purchase");
            s.structures.Remove(wall);
            sim.Do(h,ask);
            Expect(s.cables.Count==2,"multiple destinations from one station");
            var copy=Codec.Decode<Run>(Codec.Encode(s.SnapshotCopy()));
            s.Unlink(c.postId);
            Expect(new Frame{run=copy}.Valid() && copy.cables.Count==2 && copy.Linked(b.postId,a.postId),
                "station IDs and both links survive a snapshot and save round trip");
            E(); Click(492-1.35f*c.p.X,372-1.35f*(b.p.Z-a.p.Z)); Click(900,567);
            Expect(h.Riding,"map selects and boards paid line");
            for(int j=0;j<300 && h.Riding;j++) sim.Tick(.025f);
            Expect(!h.Riding && Vector3.Distance(h.p,b.p)<.01f && h.hp==100,"trolley delivers rider safely");
            h.yaw=0; h.pitch=-1.2f;
            sim.Do(h,new Controls{action=Act.ZipRide,post=b.postId,destination=a.postId});
            Expect(h.Riding,"free return trip");
            for(int i=0;i<88;i++) sim.Tick(.025f);
            var point=h.p;
            sim.Do(h,new Controls{action=Act.Use});
            sim.Tick(.025f);
            Expect(h.zipTo==b.postId && Vector3.Distance(point,h.p)<.61f,"reverse without teleporting");
            a.hp=0;
            for(int i=0;i<180 && h.Riding;i++) sim.Tick(.025f);
            Expect(!h.Riding && s.cables.Count==0 && h.hp==100,"broken line lowers rider and removes link");

            var lower=new Piece{kind=B.Ramp,p=w.Point(0,3),hp=100};
            var upper=new Piece{kind=B.Ramp,p=lower.p+V(0,Piece.Story,3),hp=100};
            s.structures.Clear(); s.structures.Add(lower);
            h.p=lower.p+Up*(.19f+.5f*Piece.Story);
            h.yaw=h.pitch=0;
            var next=s.Preview(h,w,B.Ramp,0,out var why);
            Expect(why=="" && D(next.p,upper.p)<.01f && Math.Abs(next.p.Y-upper.p.Y)<.001f,
                "consecutive stair plans snap to the previous landing "+why);
            s.structures.Add(upper);
            float expected=lower.p.Y+.19f;
            bool smooth=true;
            for(int n=0;n<=120;n++)
            {
                var at=V(0,expected,1.5f+.05f*n);
                float top=s.Support(at,0);
                expected=lower.p.Y+.19f+.04f*n;
                smooth &= Math.Abs(top-expected)<.001f;
            }
            Expect(smooth,"two ramps have one continuous walkable slope");
            s.structures.Clear();
            h.p=w.Point(0,0)+Up*35; h.fall=-12; h.held=I.Glider; h.bag[I.Glider]=1;
            var start=h.p;
            var controls=new Controls();
            for(int i=0;i<80;i++) sim.Locomotion(h,controls,.025f,true,out _);
            Expect(h.flying && D(h.p,start)>21 && start.Y-h.p.Y<3.4f,"glider catches a fall and sustains forward flight");
            // Keep the same simulation and use a real, cross-region height field.
            h.flying=false; h.fall=0; h.pitch=-.38f; h.yaw=0;
            h.p=w.Point(0,0);
            h.bag[I.Scrap]=h.bag[I.Iron]=h.bag[I.Fiber]=99;
            a.hp=260;
            s.structures.Add(a); s.structures.Add(b);
            ask.destination=b.postId;
            for(int k=0;k<64 && s.cables.Count==0;k++)
            {
                b.p=w.Ground(a.p+Dir(k*Turn/64)*480);
                if(b.p.Y>.5f && Almanac.Region(a.p,s.seed)!=Almanac.Region(b.p,s.seed)) sim.Do(h,ask);
            }
            Expect(s.Linked(a.postId,b.postId),"half-kilometre line between different biomes");
            ask.action=Act.ZipRide;
            sim.Do(h,ask);
            bool clear=h.Riding;
            for(int i=0;i<1200 && h.Riding;i++)
            {
                sim.Locomotion(h,controls,.025f,true,out _);
                clear &= h.p.Y>=w.Y(h.p.X,h.p.Z)-.01f;
            }
            Expect(clear && !h.Riding && Vector3.Distance(h.p,b.p)<.01f,"long ride clears terrain and delivers to post");
            SharedRide(root);
        }

        static void SharedRide(string root)
        {
            using var host=new Session(Path.Combine(root,"line-host"));
            using var guest=new Session(Path.Combine(root,"line-guest"));
            host.Start("Rowan",true,false,7524);
            var w=host.Land;
            var s=host.State;
            s.animals.Clear();
            s.spawn=s.nextEvent=9000;
            guest.Connect("127.0.0.1",host.code,"Maple");
            void Until(Func<bool> ready,string label)
            {
                for(int j=0;j<800 && !ready();j++)
                {
                    host.Update(.025f,new Controls());
                    guest.Update(.025f,new Controls{pitch=-.38f});
                    Thread.Sleep(3);
                }
                Expect(ready(),label);
            }
            Until(()=>guest.Me!=null,"zipline guest connected");
            var rider=s.Find(guest.id);
            rider.p=w.Point(0,0);
            rider.bag[I.Fiber]=rider.bag[I.Iron]=rider.bag[I.Scrap]=99;
            var a=new Piece{kind=B.ZipPost,p=w.Point(0,2.62f),postId=s.serial++,hp=260};
            var b=new Piece{kind=B.ZipPost,p=w.Point(0,43),postId=s.serial++,hp=260};
            s.structures.Add(a);
            s.structures.Add(b);
            Until(()=>guest.State.Post(a.postId)!=null && guest.State.Post(b.postId)!=null,"remote posts appear independently");
            var c=new Controls{action=Act.ZipBuy,pitch=-.38f,post=a.postId,destination=b.postId};
            guest.Update(.025f,c);
            Until(()=>guest.State.Linked(a.postId,b.postId) && guest.Me.bag[I.Fiber]<99,"guest buys one shared cable");
            c.action=Act.ZipRide;
            guest.Update(.025f,c);
            Until(()=>rider.Riding && guest.Me.Riding,"guest boards and predicts a ride");
            Until(()=>!rider.Riding && !guest.Me.Riding && D(guest.Me.p,b.p)<.2f && D(rider.p,b.p)<.2f,
                "guest and host agree on the arrival post");
            Expect(s.cables.Count==1 && rider.bag[I.Fiber]==99-Zipline.Price(Vector3.Distance(a.p,b.p))[1],
                "shared line charged exactly once");
        }
    }
}

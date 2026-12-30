using System.Numerics;
using System.Collections.Generic;
using static Ridge.M;
using static System.MathF;

namespace Ridge
{
    // The cable mesh and trolley share one curve. A short powered lift on
    // each end lets the same line serve level ground and uphill journeys.
    public static class Zipline
    {
        public const float Height=11.5f, Harness=2.1f, Lift=1.65f, Speed=23;
        public static string Limits(Vector3 a,Vector3 b) =>
            D(a,b)<12 ? "Posts need 12 m of separation" :
            Vector3.Distance(a,b)>840 ? "Maximum cable length is 840 m" : "";
        public static int[] Price(float length) => new[] {
            (int)I.Fiber,8+(int)Ceiling(length/12),
            (int)I.Scrap,3+(int)Ceiling(length/40),
            (int)I.Iron,2+(int)Ceiling(length/80)
        };
        public static Vector3 Cable(Vector3 a,Vector3 b,float t)
        {
            float sag=Min(1.8f,Vector3.Distance(a,b)*.007f);
            return Vector3.Lerp(a,b,t)+Up*(Height-4*t*(1-t)*sag);
        }
        public static float Duration(Vector3 a,Vector3 b) => 2*Lift+Vector3.Distance(a,b)/Speed;
        public static Vector3 Position(Vector3 start,Vector3 a,Vector3 b,float time)
        {
            float span=Duration(a,b)-2*Lift;
            if(time<Lift) return Vector3.Lerp(start,a+Up*(Height-Harness),Ease(Sat(time/Lift)));
            if(time>span+Lift) return b+Up*((Height-Harness)*Ease(Sat((2*Lift+span-time)/Lift)));
            return Cable(a,b,Sat((time-Lift)/span))-Up*Harness;
        }
    }

    public struct ZipCable
    {
        public int a,b;
        public bool Joins(int x,int y) => a==x && b==y || b==x && a==y;
    }

    public partial class Run
    {
        public Piece Post(int id)
        {
            if(id>0) foreach(var b in structures)
                if(b.kind==B.ZipPost && b.postId==id && b.hp>0) return b;
            return null;
        }
        public List<ZipCable> cables=new List<ZipCable>();
        public bool Linked(int a,int b)
        {
            foreach(var line in cables) if(line.Joins(a,b)) return true;
            return false;
        }
        public void Unlink(int post) => cables.RemoveAll(c=>c.a==post || c.b==post);
    }

    public partial class Simulation
    {
        // Validate on purchase and again at boarding in case someone built a
        // house across the line. Do not raycast the route on every frame.
        string CheckLine(Piece a,Piece b)
        {
            string error=Zipline.Limits(a.p,b.p);
            if(error!="") return error;
            float length=Vector3.Distance(a.p,b.p);
            int steps=(int)Ceiling(length*2);
            for(int i=0;i<=steps;i++)
            {
                var p=Zipline.Cable(a.p,b.p,i/(float)steps);
                if(land.Y(p.X,p.Z)+.6f>p.Y-Zipline.Harness)
                    return "Ridge in the way  /  use higher ground";
            }
            var axis=b.p-a.p;
            axis.Y=0;
            float inverse=1/axis.LengthSquared();
            bool Blocked(Vector3 p,float radius,float height)
            {
                float t=Sat(Vector3.Dot(p-a.p,axis)*inverse);
                var q=Zipline.Cable(a.p,b.p,t);
                if(D(q,p)>radius) return false;
                if(D(p,a.p)<radius && p.Y+height>a.p.Y+.22f && p.Y<q.Y+.25f ||
                   D(p,b.p)<radius && p.Y+height>b.p.Y+.22f && p.Y<q.Y+.25f) return true;
                float margin=Abs(a.p.Y-b.p.Y)*radius*Sqrt(inverse);
                return p.Y+height>q.Y-Zipline.Harness-margin && p.Y<q.Y+.25f+margin;
            }
            foreach(var piece in s.structures)
            {
                if(piece==a || piece==b || piece.hp<=0) continue;
                if(Blocked(piece.p,piece.Slab || piece.Solid || piece.kind==B.Ramp ? 2.25f : .94f,
                    piece.kind==B.ZipPost ? Zipline.Height+.75f : piece.Slab ? .19f : 3))
                    return "Building in the way";
            }
            foreach(var site in land.Sites)
                if((site.Hut || site.kind==Node.Tower || site.kind==Node.Relay) &&
                   Blocked(site.pos,site.Hut ? 4.2f : 2.4f,site.Hut ? 5 : site.Summit ? 40 : 17))
                    return "Structure in the way";
            return "";
        }

        void OperatePost(Hunter h,Controls c)
        {
            var here=s.Post(c.post);
            if(here==null || h.climbing || h.flying || h.fall!=0 || Vector3.Distance(h.p,here.p)>3.6f ||
               s.Look(h,land).piece!=here) { h.Say("Stand beside the post"); return; }
            var other=s.Post(c.destination);
            if(other==null || other==here) { h.Say("Select another post"); return; }
            bool linked=s.Linked(here.postId,other.postId);
            if(c.action==Act.ZipBuy)
            {
                if(linked) { h.Say("Already connected"); return; }
                if(s.cables.Count>=16384) { h.Say("Cable limit reached"); return; }
                string problem=CheckLine(here,other);
                if(problem!="") { h.Say(problem); return; }
                if(!h.bag.Pay(Zipline.Price(Vector3.Distance(here.p,other.p)))) { h.Say("Missing cable supplies"); return; }
                s.cables.Add(new ZipCable{a=here.postId,b=other.postId});
                h.Say("Cable ready  /  Select the other end to ride");
                s.Sound(Sfx.build,here.p);
                return;
            }
            if(!linked) { h.Say("Cable missing"); return; }
            string blocked=CheckLine(here,other);
            if(blocked!="") { h.Say(blocked); return; }
            h.freeFlight=h.landingFromFlight=false;
            h.zipFrom=here.postId;
            h.zipTo=other.postId;
            h.zipTime=0;
            h.zipStart=h.p;
            s.Sound(Sfx.chime,h.p);
        }
        void ReverseRide(Hunter h)
        {
            var a=s.Post(h.zipFrom);
            var b=s.Post(h.zipTo);
            if(a==null || b==null || h.zipTime<Zipline.Lift) return;
            h.zipTime=Zipline.Duration(a.p,b.p)-h.zipTime;
            h.zipFrom=b.postId;
            h.zipTo=a.postId;
            h.zipStart=b.p;
        }
        void RideStep(Hunter h,float dt,bool authority)
        {
            var a=s.Post(h.zipFrom);
            var b=s.Post(h.zipTo);
            h.fall=0;
            h.moving=h.flying=false;
            if(a==null || b==null || !s.Linked(h.zipFrom,h.zipTo))
            {
                // A destroyed post releases the safety brake. Lower the rider
                // at a safe speed until they reach terrain or a platform.
                float floor=Ground(h.p);
                h.p.Y=Max(floor,h.p.Y-6*dt);
                if(h.p.Y>floor) return;
            }
            else
            {
                h.zipTime+=dt;
                h.p=Zipline.Position(h.zipStart,a.p,b.p,h.zipTime);
                if(h.zipTime<Zipline.Duration(a.p,b.p)) return;
            }
            h.zipFrom=h.zipTo=0;
            h.zipTime=0;
            h.remount=.3f;
            if(authority) s.Sound(Sfx.thud,h.p);
        }
    }

    public sealed partial class View
    {
        readonly Dictionary<int,Piece> cablePosts=new Dictionary<int,Piece>();
        void DrawLine(Piece a,Piece b)
        {
            var axis=b.p-a.p;
            float t=Sat(Vector3.Dot(eye-a.p,axis)/Max(.01f,axis.LengthSquared()));
            if(D(eye,a.p+axis*t)>165) return;
            int n=(int)Clip(Ceiling(axis.Length()/16),4,56);
            var p=Zipline.Cable(a.p,b.p,0);
            for(int i=1;i<=n;i++)
            {
                var q=Zipline.Cable(a.p,b.p,i/(float)n);
                if(D(eye,p)<180) Rod(p,q,.046f,0x393636);
                p=q;
            }
        }
        void Trolley(Hunter rider)
        {
            var a=state.Post(rider.zipFrom);
            var b=state.Post(rider.zipTo);
            if(a==null || b==null) return;
            var p=rider.p+Up*Zipline.Harness;
            float course=Angle(b.p-a.p);
            var side=Dir(course+PI/2);
            var grip=rider.p+Up*1.82f+Dir(course)*.35f;
            Blob(p,Art.Brass,.19f,.12f,.16f);
            Rod(grip-side*.39f,grip+side*.39f,.028f,Art.Iron);
            for(int i=-1;i<=1;i+=2)
            {
                Rod(p,grip+side*(i*.19f),.022f,Art.Bark);
                var hand=grip+side*(i*.305f);
                if(!rider.vr)
                {
                    Draw(Glove(i<0,1),TR(hand,course,0,-i*1.31f));
                    if(D(eye,rider.p)<.15f)
                        Rod(hand,rider.Eye+side*(i*.27f)-Up*.33f,.065f,Sleeve(rider));
                }
            }
        }
    }
}

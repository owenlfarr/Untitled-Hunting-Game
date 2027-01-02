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
        public static bool GrabBar(Piece p,Vector3 a,Vector3 b)
        {
            var center=p.p+Up*1.42f;
            var side=Dir(p.rot*PI/2+PI/2)*.35f;
            bool Near(Vector3 x,Vector3 y)=>Vector3.Distance(x,y)<.37f;
            return Near(a,center-side)&&Near(b,center+side) || Near(b,center-side)&&Near(a,center+side);
        }
        public const float Height=11.5f, Harness=2.1f, Lift=1.65f, Speed=23;
        public static string Limits(Vector3 a,Vector3 b) =>
            D(a,b)<12 ? "Posts need 12 m of separation" :
            Vector3.Distance(a,b)>840 ? "Maximum cable length is 840 m" : "";
        public static int[] Price(float length) => new[] {
            (int)I.Fiber,8+(int)Ceiling(length/12),
            (int)I.Scrap,3+(int)Ceiling(length/40),
            (int)I.Iron,2+(int)Ceiling(length/80)
        };
        public static Vector3 Cable(Vector3 a,Vector3 b,float t,float rise=0)
        {
            float sag=Min(1.8f,Vector3.Distance(a,b)*.007f);
            return Vector3.Lerp(a,b,t)+Up*(Height+rise-4*t*(1-t)*sag);
        }
        public static float Duration(Vector3 a,Vector3 b,float rise=0) => 2*(Lift+rise/7)+CruiseSpan(a,b);
        // Budget the acceleration and braking time instead of compressing
        // both ramps into the constant-speed travel time.
        static float CruiseSpan(Vector3 a,Vector3 b)
        {
            float cruise=Vector3.Distance(a,b)/Speed;
            return cruise+Min(.32f,cruise*.25f);
        }
        public static Vector3 Position(Vector3 start,Vector3 a,Vector3 b,float time,float rise=0)
        {
            float lift=Lift+rise/7;
            float span=Duration(a,b,rise)-2*lift;
            if(time<lift) return Vector3.Lerp(start,a+Up*(Height+rise-Harness),Ease(Sat(time/lift)));
            if(time>span+lift) return b+Up*((Height+rise-Harness)*Ease(Sat((2*lift+span-time)/lift)));
            // Ease both transitions symmetrically so reversing preserves position.
            float u=Sat((time-lift)/span);
            float ramp=Min(.2f,.32f/span);
            float travel=u<ramp ? .5f*u*u/ramp : u>1-ramp ?
                1-ramp-.5f*(1-u)*(1-u)/ramp : u-.5f*ramp;
            return Cable(a,b,travel/(1-ramp),rise)-Up*Harness;
        }
    }

    public struct ZipCable
    {
        public int a,b;
        public float rise;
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
        public float CableRise(int a,int b)
        {
            foreach(var line in cables) if(line.Joins(a,b)) return line.rise;
            return 0;
        }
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
        internal string CheckLine(Piece a,Piece b,out float rise)
        {
            rise=s.CableRise(a.postId,b.postId);
            string error=Zipline.Limits(a.p,b.p);
            if(error!="") return error;
            float length=Vector3.Distance(a.p,b.p);
            int steps=(int)Ceiling(length*2);
            for(int i=0;i<=steps;i++)
            {
                var p=Zipline.Cable(a.p,b.p,i/(float)steps);
                float surface=land.Y(p.X,p.Z);
                int location=land.CompoundAt(p.X,p.Z,1);
                if(location>=0)surface+=Wilderness.Plan(location).highest;
                rise=Max(rise,surface+.85f+Zipline.Harness-p.Y);
            }
            var axis=b.p-a.p;
            axis.Y=0;
            float inverse=1/axis.LengthSquared();
            // Extend both powered masts equally, preserving the sag and slope.
            foreach(var site in land.Sites)
            {
                if(!site.Hut && site.kind!=Node.Tower && site.kind!=Node.Relay) continue;
                float t=Sat(Vector3.Dot(site.pos-a.p,axis)*inverse);
                float radius=site.Hut ? 4.2f : 2.4f;
                var q=Zipline.Cable(a.p,b.p,t);
                if(D(q,site.pos)>radius) continue;
                float top=site.pos.Y+(site.Hut ? 5 : site.Summit ? 40 : 17);
                if(D(a.p,site.pos)<radius || D(b.p,site.pos)<radius) return "Move post away from structure";
                rise=Max(rise,top+Zipline.Harness+.5f+Abs(a.p.Y-b.p.Y)*radius*Sqrt(inverse)-q.Y);
            }
            if(rise>120) return "Use an intermediate post on the ridge";
            float extra=rise;
            bool Blocked(Vector3 p,float radius,float height)
            {
                float t=Sat(Vector3.Dot(p-a.p,axis)*inverse);
                var q=Zipline.Cable(a.p,b.p,t,extra);
                if(D(q,p)>radius) return false;
                if(D(p,a.p)<radius && p.Y+height>a.p.Y+.22f && p.Y<q.Y+.25f ||
                   D(p,b.p)<radius && p.Y+height>b.p.Y+.22f && p.Y<q.Y+.25f) return true;
                float margin=Abs(a.p.Y-b.p.Y)*radius*Sqrt(inverse);
                return p.Y+height>q.Y-Zipline.Harness-margin && p.Y<q.Y+.25f+margin;
            }
            foreach(var piece in s.structures)
            {
                if(piece==a || piece==b || piece.hp<=0) continue;
                var size=piece.Half;
                var center=piece.Slab ? piece.p+Up*(piece.Datum-piece.p.Y) : piece.p;
                float height=piece.Slab ? .19f : piece.kind==B.Ramp ? Piece.Story+.19f : 2*size.Y;
                if(!Blocked(center,Sqrt(size.X*size.X+size.Z*size.Z)+.6f,height)) continue;
                // Test the rider's actual corridor, not the bounding circle of a nearby wall.
                for(int j=0;j<=steps;j++)
                {
                    var q=Zipline.Cable(a.p,b.p,j/(float)steps,extra);
                    if(Abs(q.X-center.X)>size.X+.48f || Abs(q.Z-center.Z)>size.Z+.48f) continue;
                    float bottom=j==0 ? a.p.Y+.22f : j==steps ? b.p.Y+.22f : q.Y-Zipline.Harness;
                    if(center.Y+height>bottom && center.Y<q.Y+.25f)
                        return piece.kind+" blocks line at "+(int)D(q,a.p)+" m";
                }
            }
            return "";
        }

        void OperatePost(Hunter h,Controls c)
        {
            var here=s.Post(c.post);
            if(here==null || h.climbing || h.flying || h.fall!=0 || Vector3.Distance(h.p,here.p)>3.6f ||
               (!h.vr && s.Look(h,land).piece!=here || h.vr && c.action==Act.ZipRide &&
                !Zipline.GrabBar(here,h.p+c.hand,h.p+c.off))) { h.Say("Stand beside the post"); return; }
            var other=s.Post(c.destination);
            if(other==null || other==here) { h.Say("Select another post"); return; }
            bool linked=s.Linked(here.postId,other.postId);
            if(c.action==Act.ZipBuy)
            {
                if(linked) { h.Say("Already connected"); return; }
                if(s.cables.Count>=16384) { h.Say("Cable limit reached"); return; }
                string problem=CheckLine(here,other,out var rise);
                if(problem!="") { h.Say(problem); return; }
                if(!h.bag.Pay(Zipline.Price(Vector3.Distance(here.p,other.p)))) { h.Say("Missing cable supplies"); return; }
                s.cables.Add(new ZipCable{a=here.postId,b=other.postId,rise=rise});
                h.Say("Cable ready  /  Select the other end to ride");
                s.Sound(Sfx.build,here.p);
                return;
            }
            if(!linked) { h.Say("Cable missing"); return; }
            string blocked=CheckLine(here,other,out var required);
            if(blocked!="") { h.Say(blocked); return; }
            for(int j=0;j<s.cables.Count;j++)
            {
                var line=s.cables[j];
                if(!line.Joins(here.postId,other.postId)) continue;
                line.rise=required;
                s.cables[j]=line;
                break;
            }
            h.freeFlight=h.landingFromFlight=false;
            h.zipFrom=here.postId;
            h.zipTo=other.postId;
            h.zipTime=0;
            h.zipStart=h.p;
            s.Sound(Sfx.latch,h.p);
        }
        void ReverseRide(Hunter h)
        {
            var a=s.Post(h.zipFrom);
            var b=s.Post(h.zipTo);
            if(a==null || b==null) return;
            float rise=s.CableRise(h.zipFrom,h.zipTo);
            if(h.zipTime<Zipline.Lift+rise/7) return;
            h.zipTime=Zipline.Duration(a.p,b.p,rise)-h.zipTime;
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
                float rise=s.CableRise(h.zipFrom,h.zipTo);
                h.p=Zipline.Position(h.zipStart,a.p,b.p,h.zipTime,rise);
                if(h.zipTime<Zipline.Duration(a.p,b.p,rise)) return;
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
        void DrawLine(Piece a,Piece b,float rise)
        {
            var axis=b.p-a.p;
            float t=Sat(Vector3.Dot(eye-a.p,axis)/Max(.01f,axis.LengthSquared()));
            if(D(eye,a.p+axis*t)>165) return;
            int n=(int)Clip(Ceiling(axis.Length()/16),4,56);
            var p=Zipline.Cable(a.p,b.p,0,rise);
            if(rise>.01f)
            {
                Rod(p-Up*rise,p,.14f,Art.Iron);
                var end=Zipline.Cable(a.p,b.p,1,rise);
                Rod(end-Up*rise,end,.14f,Art.Iron);
            }
            for(int i=1;i<=n;i++)
            {
                var q=Zipline.Cable(a.p,b.p,i/(float)n,rise);
                if(D(eye,p)<180) Rod(p,q,.046f,0x393636);
                p=q;
            }
        }
        void Trolley(Hunter rider, bool local)
        {
            var a=state.Post(rider.zipFrom);
            var b=state.Post(rider.zipTo);
            if(a==null || b==null) return;
            var feet=local && !rider.vr ? eye-Up*(1.66f-rider.lift) : rider.p;
            var p=feet+Up*Zipline.Harness;
            float course=Angle(b.p-a.p);
            var side=Dir(course+PI/2);
            var grip=feet+Up*1.82f+Dir(course)*.35f;
            Blob(p,Art.Brass,.19f,.12f,.16f);
            Rod(grip-side*.39f,grip+side*.39f,.028f,Art.Iron);
            for(int i=-1;i<=1;i+=2)
            {
                Rod(p,grip+side*(i*.19f),.022f,Art.Bark);
                var hand=grip+side*(i*.305f);
                if(!rider.vr)
                {
                    Draw(Glove(i<0,1),TR(hand,course,0,-i*1.31f));
                    if(local)
                        Rod(hand,eye+side*(i*.27f)-Up*.33f,.065f,Sleeve(rider));
                    else if(D(eye,rider.p)<.15f)
                        Rod(hand,rider.Eye+side*(i*.27f)-Up*.33f,.065f,Sleeve(rider));
                }
            }
        }
    }
}

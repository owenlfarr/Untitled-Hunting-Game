using System.Numerics;
using static System.MathF;
using static Ridge.M;

namespace Ridge
{
    public partial class Simulation
    {
        bool Glide(Hunter h, Controls c, float dt, ref Vector3 move, bool authority)
        {
            if (h.held!=I.Glider || h.bag[I.Glider]==0 || h.climbing || !h.Alive)
                return h.flying=false;
            if (!h.flying)
            {
                // A missing grip or controller pose must never turn a launch into a free fall.
                if (h.fall>=0 || h.p.Y-Ground(h.p)<.85f) return false;
                h.glideYaw=c.yaw;
                h.glideSpeed=10.5f;
                h.fall=Max(h.fall,-2.6f);
                h.bank=0;
                h.flying=true;
                if (authority) s.Sound(Sfx.wings,h.p);
            }
            float turn=c.side, dive=c.forward;
            if (c.vr && ((c.support>>4)&7)>=2 && ((c.fingers>>4)&7)>=2 &&
                Vector3.Distance(c.hand,c.off)>.22f)
            {
                turn+= (c.left ? 1 : -1)*(c.hand.Y-c.off.Y)*2.4f;
                dive+=Clip((c.eye.Y-(c.hand.Y+c.off.Y)*.5f-.33f)*2,-.85f,.85f);
            }
            h.bank=Mix(h.bank,Clip(turn,-1,1),1-Exp(-dt*6.5f));
            h.glideYaw+=h.bank*dt*1.34f;
            dive=Clip(dive,-1,1);
            float drag=h.glideSpeed*h.glideSpeed*.029f;
            h.glideSpeed=Clip(h.glideSpeed+dt*(5.5f+4.5f*dive-drag),5.5f,18);
            // The sink floor rules out altitude gain from repeatedly flaring.
            float sink=Max(.94f,1.32f+Max(0,dive)*2.45f+Min(0,dive)*.44f+Abs(h.bank)*.52f+Max(0,8-h.glideSpeed)*.64f);
            h.fall=Mix(h.fall,-sink,1-Exp(-dt*7));
            move=(Dir(h.glideYaw)*h.glideSpeed+Dir(s.wind)*(s.Wet ? 1.65f : .62f))*dt;
            return true;
        }
    }
    public static partial class Art
    {
        public static Geo Summit()
        {
            var g=new Geo();
            for(int side=-1; side<=1; side+=2)
            {
                Vector3 P(float y,float z)=>V(side*.39f,y,z);
                g.Tube(P(-1,-1.78f),P(36,-1.78f),.058f,.055f,Iron);
                g.Tube(P(0,.22f),P(36,.22f),.113f,.079f,Rust);
                for(int n=0;n<12;n++)
                {
                    g.Tube(P(n*3,-1.78f),P(n*3+3,.22f),.061f,.054f,n%2==0 ? Bone : Rust);
                    g.Tube(P(n*3,.22f),P(n*3+3,-1.78f),.061f,.054f,Iron);
                }
            }
            for(int n=0;n<115;n++)
                g.Tube(V(-.41f,n*.315f,-1.78f),V(.41f,n*.315f,-1.78f),.034f,.034f,Iron);
            g.Box(Up*35.91f,3.25f,.18f,3.25f,Iron);
            g.Tube(V(0,35,1.44f),V(0,40,1.44f),.09f,.047f,Rust);
            return g;
        }
        public static Geo WingFrame()
        {
            var g=new Geo();
            var nose=V(0,.22f,1.47f);
            for(int side=-1;side<=1;side+=2)
            {
                var tip=V(side*3.35f,-.17f,-1.2f);
                var rear=V(0,0,-1.1f);
                for(int n=0;n<5;n++)
                {
                    var a=Vector3.Lerp(rear,tip,n*.2f);
                    var b=Vector3.Lerp(rear,tip,(n+1)*.2f);
                    int color=n==1 || n==4 ? 0xe19e44 : 0x893f28;
                    g.Tri(nose,a,b,color);
                    g.Tri(nose,b,a,color);
                }
                g.Tube(tip,nose,.043f,.062f,Iron);
                g.Tube(tip,Vector3.Zero,.023f,.035f,Bone);
            }
            return g;
        }
    }
}

using System;
using System.Numerics;
using System.Linq;
using static System.MathF;
using static Ridge.M;

namespace Ridge
{
    public sealed class Traveller
    {
        internal Traveller Copy() => (Traveller)MemberwiseClone();
        public Vector3 p;
        public float yaw, stride, age, change;
        public int style, id;
        public I ask, reward;
        public int count, quantity;
        public bool impostor, leaving, hailed;
        public string Offer => "Give " + count + " " + Catalog.Name(ask) + " for " + quantity + " " + Catalog.Name(reward);
        public bool Valid => (uint)style<3 && count>0 && count<=12 && quantity>0 && quantity<=20 &&
            ask>I.None && ask<I.Count && reward>I.None && reward<I.Count && change>=0 && change<3;
    }
    public partial class Run
    {
        public Traveller traveller;
        public float nextTraveller = 84;
        public bool FacingTrader(Hunter h)
        {
            var t=traveller;
            if (t==null || t.change>0 || t.leaving || h.climbing || !h.Alive) return false;
            var delta=t.p+Up*1.37f-h.Eye;
            if(delta.Length()>3.05f || Abs(t.p.Y-h.p.Y)>1.2f ||
                (h.vr ? Vector3.Dot(Dir(h.yaw,h.pitch),Safe(delta))<.92f : AimBox(h,t.p+Up*.98f,V(.38f,.94f,.38f),3.05f)>=999)) return false;
            for(float f=.08f;f<1;f+=.06f)
            {
                var pt=h.Eye+delta*f;
                foreach(var part in structures)
                    if (part.InsideSlab(pt) || part.Blocks(pt,.05f)) return false;
            }
            return true;
        }
    }

    public partial class Simulation
    {
        static readonly I[] requests={I.Wood,I.Rock,I.Scrap,I.Hide,I.Cloth};
        static readonly int[] prices={8,6,3,2,3};
        static readonly I[] gifts={I.Ore,I.Film,I.Arrow,I.Splint,I.Stew,I.Trap};
        static readonly int[] amounts={2,3,4,1,1,1};
        public static bool FalseTraveller(float roll) => roll < 1f/30;
        public Traveller NewTraveller(Vector3 position)
        {
            int i=Math.Min(requests.Length-1,(int)(R()*requests.Length));
            int j=Math.Min(gifts.Length-1,(int)(R()*gifts.Length));
            return new Traveller {id=s.serial++,p=position,ask=requests[i],count=prices[i],reward=gifts[j],
                quantity=amounts[j],style=Hash(s.serial,4,s.seed)%3,impostor=FalseTraveller(R())};
        }

        void Trade(Hunter h)
        {
            var t=s.traveller;
            if(!s.FacingTrader(h)) return;
            if(!Visible(h.Eye,t.p+Up*1.37f)) { h.Say("Move closer to the traveller"); return; }
            if(h.bag[t.ask]<t.count) { h.Say("I need "+t.count+" "+Catalog.Name(t.ask)); return; }
            // Resolve exactly once, before processing the next player's interaction.
            h.bag[t.ask]-=t.count;
            if(!t.impostor)
            {
                t.leaving=true;
                t.age=0;
                Grant(h,t.reward,t.quantity);
                s.Sound(Sfx.chime,t.p);
                return;
            }
            t.change=.001f;
            s.silence=5;
            s.Sound(Sfx.fracture,t.p+Up);
            s.Sound(Sfx.hiss,t.p);
        }

        void Visitors(float dt)
        {
            var t=s.traveller;
            if(t==null)
            {
                if((s.nextTraveller-=dt)>0) return;
                s.nextTraveller=12;
                var hunters=s.players.Where(m=>m.online && m.Alive && !land.Below(m.p)).ToArray();
                if(hunters.Length==0) return;
                var listener=hunters[Hash(s.seed,s.serial,5)%hunters.Length];
                for(int n=0;n<18;n++)
                {
                    var p=land.Ground(listener.p+Dir(listener.yaw+(R()-.5f)*3.8f)*(17+R()*12));
                    if(p.Y<.28f || !Clear(p) || land.Slope(p.X,p.Z)>.56f ||
                        hunters.Any(m=>D(m.p,p)<14)) continue;
                    t=s.traveller=NewTraveller(p);
                    t.yaw=Angle(listener.p-p);
                    s.Sound(Sfx.chime,p);
                    s.nextTraveller=115+R()*100;
                    break;
                }
                return;
            }
            t.age+=dt;
            if(t.change>0)
            {
                float old=t.change;
                t.change+=dt;
                if(old<.48f && t.change>=.48f) s.Sound(Sfx.scream,t.p+Up*1.55f);
                if(old<1.15f && t.change>=1.15f) s.Sound(Sfx.fracture,t.p+Up*2);
                if(t.change>=2.25f)
                {
                    if(s.day<3 && s.animals.Exists(a=>a.Monster && a.hp>0)){s.traveller=null;return;}
                    s.Sound(Sfx.roar,t.p+Up*2,voiceKind:K.Wechuge);
                    var beast=AddAnimal(K.Wechuge,t.p,t.yaw);
                    beast.alert=12;
                    beast.cool=1.15f;
                    s.traveller=null;
                }
                return;
            }
            Hunter target=null;
            float distance=105;
            foreach(var m in s.players)
                if(m.online && m.Alive && !land.Below(m.p) && D(m.p,t.p)<distance)
                { target=m; distance=D(m.p,t.p); }
            if(target==null || t.age>(t.leaving?12:112)) { s.traveller=null; return; }
            float heading=Angle(target.p-t.p)+(t.leaving?PI:0);
            t.yaw+=Delta(t.yaw,heading)*Min(1,dt*5);
            if(!t.leaving && distance<2.15f && Visible(t.p+Up*1.37f,target.Eye))
            {
                if(!t.hailed)
                {
                    t.hailed=true;
                    target.Say("Traveller  /  "+t.Offer,5);
                    s.Sound(Sfx.latch,t.p);
                }
                t.stride=0;
                return;
            }
            float length=dt*(t.leaving?2.1f:1.6f);
            for(int i=0;i<7;i++)
            {
                float offset=(i%2==0?1:-1)*((i+1)/2)*.57f;
                var q=t.p+Dir(heading+offset)*length;
                q.Y=Ground(q);
                if(q.Y<.08f || Abs(t.p.Y-q.Y)>.48f || !Clear(q) || land.Below(q)) continue;
                t.p=q;
                t.stride+=length*4;
                break;
            }
        }
    }

    public static partial class Art
    {
        public static Geo TravellerCoat(int style)
        {
            var g=new Geo();
            int cloth=style==0?0x774433:style==1?0x586248:0x465363;
            g.Tube(Up*.55f,Up*1.18f,.32f,.20f,cloth,9);
            g.Tube(Up*1.15f,Up*1.43f,.21f,.295f,cloth,9);
            g.Tube(Up*1.43f,Up*1.53f,.29f,.107f,cloth,9);
            g.Tube(Up*1.04f,Up*1.12f,.244f,.24f,Bark,9);
            g.Box(V(0,1.08f,.232f),.104f,.063f,.022f,Brass);
            g.Box(V(.07f,1.25f,-.26f),.38f,.43f,.21f,0x472f25);
            g.Tube(V(.24f,1.44f,.155f),V(-.19f,.94f,.19f),.041f,.042f,Cloth);
            for(int i=0;i<4;i++) g.Ball(V(0,1.2f+.061f*i,.228f),.014f,.017f,.022f,Brass);
            return g;
        }
        public static Geo TravellerHood()
        {
            var g=new Geo();
            g.Ball(Vector3.Zero,.193f,.241f,.197f,0x342d23,8,6);
            g.Ball(V(0,-.017f,.139f),.139f,.154f,.078f,0x171615);
            g.Tube(V(0,.101f,0),V(0,.157f,0),.261f,.184f,0x543e2a,9);
            g.Tube(V(0,.123f,0),V(0,.263f,0),.159f,.134f,0x463322,9);
            for(int i=-1;i<=1;i+=2) g.Box(V(i*.054f,.012f,.216f),.035f,.012f,.009f,0xc9935c);
            return g;
        }
        public static void StagSkull(Geo g)
        {
            g.Ball(V(0,.092f,.116f),.189f,.177f,.153f,Bone,8,6,.05f);
            g.Tube(V(0,.06f,.194f),V(0,-.203f,.408f),.126f,.072f,0xbfb798,7);
            for(int i=-1;i<=1;i+=2)
            {
                g.Ball(V(i*.102f,.095f,.232f),.063f,.066f,.052f,0x0d0b0b,7);
                g.Ball(V(i*.101f,.093f,.282f),.014f,.013f,.007f,0xe69956);
                g.Tube(V(i*.04f,-.17f,.425f),V(i*.016f,-.22f,.44f),.021f,.01f,Ink);
                var basePt=V(i*.109f,.192f,.027f);
                for(int j=1;j<=4;j++)
                {
                    var tine=V(i*(.175f+.105f*j),.22f+j*.099f,-.073f*j);
                    g.Tube(basePt,tine,.053f-.009f*j,.042f-.009f*j,Bone,5);
                    g.Tube(tine,tine+V(i*.077f,.192f+.047f*(j%2),.076f),.024f,0,Bone,5);
                    basePt=tine;
                }
            }
        }
    }

    public sealed partial class View
    {
        void TravellerModel(Traveller t)
        {
            var root=TR(t.p,t.yaw);
            Vector3 P(float x,float y,float z) => Vector3.Transform(V(x,y,z),root);
            float stretch=Ease(Sat((t.change-.32f)/1.72f));
            float shudder=t.change>0?Sin(t.change*47)*.054f:0;
            float step=Sin(t.stride);
            float height=1.43f+stretch*1.02f+shudder;
            Shadow(t.p,.38f,.32f);
            Draw(Get("wool"+t.style,()=>Art.TravellerCoat(t.style)),
                Matrix4x4.CreateScale(1,1+.64f*stretch,1)*root);
            var neck=P(shudder,height+.21f+.11f*stretch,0);
            if(t.change<.94f)
                Draw(Get("roadHood",Art.TravellerHood),TR(neck,t.yaw,shudder*7,-stretch*2));
            if(t.change>.48f)
                Draw(Get("roadSkull",()=>{var g=new Geo();Art.StagSkull(g);return g;}),
                    TR(neck,t.yaw,shudder*5,-shudder*7,.32f+1.19f*Ease(Sat((t.change-.48f)/.78f))));
            for(int j=-1;j<=1;j+=2)
            {
                var boot=P(.125f*j,.09f+Max(0,j*Cos(t.stride))*(t.stride==0?0:.08f),j*step*.235f);
                Rod(P(.125f*j,height*.6f,0),boot,.088f,0x272120);
                Blob(boot,0x31251c,.16f,.15f,.24f);
                var elbow=P(j*(.315f+.29f*stretch),height-.32f,0);
                var hand=P(j*(.39f+.38f*stretch),height-(j>0?.33f:.61f)-.59f*stretch,j>0?.43f:-step*.19f);
                Rod(P(.22f*j,height,0),elbow,.092f,0x554638);
                Rod(elbow,hand,.071f,0x473c30);
                Blob(hand,Art.Bark,.13f,.14f,.13f);
                if(j>0)
                {
                    float drop=Sat(t.change*1.55f);
                    var lamp=Vector3.Lerp(hand-Up*.62f,P(.52f,.04f,.52f),drop*drop);
                    Draw(part(B.Lantern,false),TR(lamp,t.yaw,step*.16f));
                    if(drop<1) Blob(lamp+Up*.3f,0xffb654,.19f,.26f,.19f,5);
                }
            }
        }
    }
}

using System;
using System.Numerics;
using static System.MathF;
using static Ridge.M;
using static Ridge.Geo;
namespace Ridge
{
    public sealed partial class View
    {
        static Geo Landmark(int n)
        {
            var g=new Geo();
            const int bark=0x4f3428, pine=0x875836, brick=0x655854, roof=0x393237, brass=0xd59444, glass=0xffce7b;
            void Box(float x,float y,float z,float a,float b,float c,int ink)=>g.Box(V(x,y,z),a,b,c,ink);
            void Beam(Vector3 a,Vector3 b,int ink=bark)=>g.Tube(a,b,.12f,.12f,ink,5);
            void Cross(float x,float z,float y)
            {
                Box(x,y+1,z,.16f,2,.18f,bark);Box(x,y+1.45f,z,1.15f,.18f,.18f,bark);
            }
            void House(float x,float z,float w,float high,int ink)
            {
                Box(x,high*.5f-.38f,z+2,w,high+.76f,.25f,ink);
                for(int j=-1;j<=1;j+=2)
                {
                    float edge=x+j*w*.49f;
                    Box(edge,high*.5f-.38f,z,.22f,high+.76f,4,ink);
                    for(int k=0;k<8;k++)
                        Box(x+j*w*(.51f-.067f*k),high+.17f*k,z,w*.089f,.22f,4.6f,roof);
                    Box(x+j*w*.31f,high*.55f,z+1.84f,.73f,.83f,.08f,glass);
                    Box(x+j*w*.31f,high*.55f,z+1.76f,.08f,.88f,.07f,bark);
                    Beam(V(edge,high,z-2),V(x,high+1.28f,z-2));
                }
                Box(x,high,z-2,w,.19f,.23f,bark);
            }
            if(n<2)
            {
                House(0,0,6,3,pine);
                Box(2,3.1f,1,.62f,4,.7f,brick);
                if(n==0){ Beam(V(-3,0,-2),V(-3,7,-2)); Box(-2.36f,6.25f,-2,1.34f,.82f,.08f,0xc45330); }
                else {var skull=new Geo(); Art.StagSkull(skull);g.Join(skull,TR(V(0,3.3f,-2.25f),PI,0,0,1.5f));}
            }
            if(n==2)
            {
                for(int j=-1;j<=1;j+=2)
                {
                    var a=V(0,2.4f,-2);var b=V(j*2,-.36f,-2);
                    g.Quad(a,b,b+Vector3.UnitZ*4,a+Vector3.UnitZ*4,0xb45529);
                    Beam(a,b);
                    for(int k=0;k<6;k++) g.Ball(V(j*2,0,k*.73f-2),.64f,.45f,.67f,0xd0e4ec);
                }
                // A rolled sleeping mat, distinct from the usable supply chest.
                g.Tube(V(-.83f,.19f,1.74f),V(.83f,.19f,1.74f),.21f,.21f,0x556f68,10);
                for(int j=-1;j<=1;j+=2)
                    g.Tube(V(j*.49f,.19f,1.74f),V(j*.57f,.19f,1.74f),.226f,.226f,bark,10);
            }
            if(n==3)
            {
                g.Tube(V(0,-.8f,2),V(0,3,2),2.3f,2.3f,brick,12);
                g.Ball(V(0,3,2),2.45f,2,2.45f,0x487372,12);
                g.Tube(V(0,3.5f,1),V(0,5.3f,-2),.29f,.51f,brass,9);
                g.Tube(V(0,5.3f,-2),V(0,5.35f,-2.09f),.49f,.49f,roof,9);
            }
            if(n==4 || n==5)
            {
                for(int j=0;j<4;j++)
                {
                    for(int side=-1;side<=1;side+=2) Box(1.75f*side,1.1f,j*1.25f,.32f,3.9f,.3f,bark);
                    Box(0,3,j*1.25f,4,.35f,.4f,pine);
                }
                Box(0,1.3f,4,4,4,.26f,0x2a2224);
                if(n==4)for(int j=0;j<12;j++)g.Ball(V(Sin(j*2)*2.4f,0,3+.25f*j),1.2f,1+.23f*j,1,brick);
                else for(int j=-1;j<=1;j+=2)Box(j*.84f,.13f,0,.1f,.12f,9,0x6a7474);
            }
            if(n==6 || n==7 || n==8)
            {
                if(n==6){ House(-2,2,3,1.66f,pine);House(2,1,3,1.29f,bark); }
                else
                {
                    House(0,0,6,n==8?5:3,brick);
                    for(int j=-1;j<=1;j+=2)
                    {
                        if(j==1 && n==7)continue;
                        Box(j*2.8f,3,-1,1.4f,7,1.5f,brick);
                        g.Tube(V(j*2.8f,6.5f,-1),V(j*2.8f,9,-1),1.29f,0,roof,4);
                        Cross(j*2.8f,-1,8.4f);
                    }
                }
                if(n!=8) {Box(0,.085f,0,8,.1f,7,0x35565b);for(int j=0;j<8;j++)Box(0,.17f,1-j*.55f,1.5f,.12f,.48f,pine);}
            }
            if(n==9 || n==10)
                for(int i=0;i<12;i++)
                {
                    float x=(i%2==0?1:-1)*(1.2f+i%3),z=i*.55f-2;
                    if(n==9){Box(x,.32f,z,.67f,1.18f,.19f,brick);if(i%3==0)Cross(x,z,0);}
                    else Box(x,.5f,z,.92f,1.2f+i%4,.75f,brick);
                }
            if(n==Field.Forge || n==Field.Fletcher)
            {
                bool smith=n==Field.Forge;
                int timber=smith?0x673e30:0x997046;
                House(0,0,6,3,smith?brick:timber);
                for(int j=-1;j<=1;j+=2)
                {
                    // Open entrance with a covered porch and braced posts.
                    Box(j*2,1.28f,-2,1.94f,3.41f,.2f,timber);
                    Box(j*1.08f,1.38f,-2.13f,.19f,3.27f,.25f,bark);
                    Box(j*2.34f,1.14f,-3.48f,.21f,3.96f,.21f,bark);
                    Beam(V(j*2.34f,1.98f,-3.48f),V(j*1.5f,2.61f,-3.48f));
                    Box(j*1.91f,1.74f,-2.13f,.86f,.84f,.06f,glass);
                    Box(j*1.91f,1.74f,-2.19f,.076f,.9f,.07f,bark);
                    Box(j*1.91f,1.74f,-2.19f,.94f,.08f,.07f,bark);
                    for(int row=0;row<3;row++) Box(j*2.62f,.47f+row*.61f,.58f,.61f,.08f,2.45f,bark);
                    for(int k=0;k<5;k++)
                        Box(j*2.55f,.61f,.98f-k*.29f,.35f,.21f,.21f,smith?roof:pine);
                    for(int k=0;k<2;k++) Box(j*.88f,.24f,.59f+k*.7f,.17f,1.42f,.17f,bark);
                }
                for(int r=0;r<6;r++)Box(0,2.66f+.072f*r,-3.57f+.32f*r,5.57f,.13f,.38f,roof);
                Box(0,.9f,.95f,2.14f,.15f,.95f,timber);
                Box(0,1.01f,.48f,.72f,.1f,.12f,brass);
                if(smith)
                {
                    Box(0,2.61f,1.44f,1.15f,5.8f,.96f,brick);
                    Box(0,5.53f,1.44f,1.33f,.24f,1.13f,roof);
                    Box(0,1.39f,.94f,1,.77f,.17f,0x281c21);
                    for(int j=0;j<5;j++)Box(0,1.1f+.12f*j,.81f,.97f,.04f,.08f,roof);
                    Box(-.68f,1.06f,.78f,.34f,.19f,.34f,roof);
                    Box(-.68f,1.21f,.78f,.65f,.13f,.33f,0x474957);
                    g.Tube(V(-.41f,1.21f,.78f),V(-.14f,1.21f,.78f),.082f,0,roof,6);
                    for(int i=0;i<3;i++)Box(0,3.27f+i*.21f,-2.25f,1.09f-i*.24f,.14f,.12f,brass);
                }
                else
                {
                    for(int k=0;k<9;k++)
                    {
                        float x=-.78f+.19f*k;
                        var a=V(x,1,.98f); var b=a+V(.12f,.68f+.09f*(k%3),.15f);
                        g.Tube(a,b,.018f,.018f,pine,5);
                        g.Box(b,.061f,.174f,.044f,k%2==0?0xb9462c:0xe4d4af);
                    }
                    for(int j=-1;j<=1;j+=2)
                    {
                        var tip=V(j*1.08f,3.32f,-2.19f);
                        Beam(tip,V(0,3.92f,-2.19f),brass);
                        g.Tube(tip,V(0,3.31f,-2.19f),.021f,.021f,0xf6e6c7);
                        for(int k=0;k<3;k++)g.Tube(V(j*2.53f,1.79f,k*.34f),V(j*2.53f,1.8f,k*.34f+.28f),.104f,.104f,pine,7);
                    }
                }
            }
            return g;
        }
        static Geo EncounterProp(int e)
        {
            var g=new Geo();
            const int iron=0x292528, oak=0x77472c, gold=0xd09946;
            if(e==0 || e==2)
            {
                g.Box(Up*.78f,4,.38f,2,oak);
                for(int j=-1;j<=1;j+=2)
                {
                    for(int k=-1;k<=1;k+=2)
                    {
                        var p=V(j*1.37f,.51f,k);
                        g.Tube(p,p+V(0,0,k*.19f),.52f,.52f,iron,10);
                        g.Tube(p,p+V(0,0,k*.21f),.21f,.21f,gold,8);
                    }
                    g.Box(V(j*1.8f,1.56f,0),.17f,1.3f,2,oak);
                }
                if(e==0)g.Ball(Up*1.65f,2,1.13f,1.12f,0xbaab88,8);
                else
                {
                    g.Tube(V(1.7f,1.64f,0),V(5.3f,1.64f,0),.84f,.84f,iron,10);
                    g.Tube(V(4,2,0),V(4,3.42f,0),.23f,.4f,iron);
                    g.Box(V(5.32f,1.8f,0),.19f,.49f,.49f,0xffdb82);
                    g.Box(V(2.2f,2.91f,0),2,.25f,2.4f,oak);
                    for(int j=-1;j<=1;j+=2)g.Box(V(2,2,j),.16f,1.8f,.16f,oak);
                }
            }
            if(e==1 || e==3 || e==6)
            {
                bool dead=e==1;
                var feet=V(0,.18f,0);var head=dead?V(0,.22f,1.6f):Up*1.72f;
                g.Tube(feet,head,.4f,.23f,e==6?iron:0x735033);
                g.Ball(head,.24f,.29f,.23f,0xbb885e);
                g.Tube(head+Up*.17f,head+Up*.27f,.42f,.32f,iron);
                g.Box(V(.6f,.55f,0),.23f,.38f,.23f,0xffb042);
                if(e==6)g.Box(V(0,.65f,-.65f),2,1.4f,.54f,oak);
            }
            if(e==4)
            {
                for(int i=-1;i<=1;i+=2)g.Box(V(i,1.2f,0),.23f,3,.23f,oak);
                g.Box(Up*2.72f,2.6f,.25f,.31f,oak);
                g.Tube(Up*1.42f,Up*2.62f,.73f,.28f,gold,9);
                g.Ball(Up*1.27f,.14f,.25f,.14f,iron);
            }
            if(e==5)
            {
                g.Ball(Up*.29f,1.15f,.97f,1.14f,iron,7,5,.22f);
                for(int j=0;j<7;j++)g.Tube(Up*.21f,Dir(j*2.4f)*1.3f+Up*.53f,.17f,.03f,0xff6129);
            }
            return g;
        }
        static Geo Crypt()
        {
            var g=new Geo();
            for(int j=-1;j<=1;j+=2)
            {
                g.Box(V(0,1.65f+j*1.78f,0),6.6f,.26f,8.6f,0x473b32);
                g.Box(V(j*3.15f,1.6f,0),.3f,4,8.5f,0x554646);
                g.Box(V(0,1.6f,j*4.15f),6.4f,4,.3f,0x594a44);
                for(int i=-2;i<=2;i++)
                    g.Tube(V(j*2.8f,0,i*1.8f),V(j*2.8f,3.4f,i*1.8f),.24f,.2f,0x756351);
            }
            g.Box(V(0,.46f,3.52f),1.8f,.93f,.66f,0xad783c);
            return g;
        }
        Geo Rails(Vector3 end)
        {
            var g=new Geo();
            Vector3 Ground(int dx)=>land.Ground(end+Vector3.UnitX*dx)-end;
            var p=Ground(-5);
            for(int i=-4;i<=59;i++)
            {
                var q=Ground(i);
                g.Box(q+Up*.05f,.29f,.15f,2.6f,0x624734);
                for(int j=-1;j<=1;j+=2)
                {
                    var off=V(0,.15f,j*.98f);
                    g.Tube(p+off,q+off,.089f,.089f,0x716969,5);
                }
                p=q;
            }
            return g;
        }
        bool FieldScene()
        {
            if(title)return false;
            var crypt=land.EventPoint(4)-Up*16;
            if(D(eye,crypt)<5 && Abs(eye.Y-crypt.Y)<5)
            {
                Put(Get("crypt",Crypt),crypt);
                for(int j=-1;j<=1;j+=2)Blob(crypt+V(j*2,1.7f,2),0xffad41,.15f,.32f,.15f,5);
                return true;
            }
            for(int i=0;i<land.Stops.Length;i++)
            {
                var p=land.Stops[i];
                if(D(p,eye)>165)continue;
                int k=i;
                Put(Get("outpost"+i,()=>Landmark(k)),p);
                if(i>=Field.Fletcher && D(p,eye)<36)
                {
                    float done=state.FinishTime(i);
                    var port=land.StationPoint(i);
                    Blob(port,done==0?Art.Brass:done>state.elapsed?0xf56827:0x75efbc,.103f,.069f,.078f,6);
                    if(done>state.elapsed)
                    {
                        float pulse=.5f+.5f*Sin(time*7);
                        if(i==Field.Forge)
                            Blob(port+V(0,.21f,.44f),0xff7124,.38f,.112f+.14f*pulse,.18f,7);
                        else Rod(port+V(-.47f,.04f,.22f),port+V(.46f,.16f+.15f*pulse,.22f),.036f,Art.Bone);
                    }
                    else if(done>0)
                        Put(tool(i==Field.Forge?I.Lockwork:I.Bolt),port+V(.45f,.12f,.16f));
                }
                if(i==5)
                {
                    var end=land.EventPoint(2);
                    Put(Get("rail"+land.seed,()=>Rails(end)),end);
                }
                if(state.Night && D(p,eye)<40 && !state.players.Exists(h=>D(h.p,eye)<.45f && (h.picked&(1<<k))!=0))
                {
                    var flower=land.Moon(i);
                    Rod(flower,flower+Up*.56f,.034f,0x729a49);
                    for(int j=0;j<5;j++)Blob(flower+Up*.56f+Dir(j*Turn/5)*.13f,0xcbe6fc,.11f,.074f,.12f,5);
                }
            }
            if(!state.Night)return false;
            if(state.Happening(5) && state.clock<366)
            {
                float t=366-state.clock;
                var tip=land.EventPoint(5)+V(t*13,t*t*4,-t*9);
                Rod(tip,tip+V(9,6*t,-7),.34f,0xff9437);
                Blob(tip,0xffefad,.9f,.9f,.9f,7);
            }
            if(state.resinTree!=0 && D(eye,state.resin)<40)
                for(int j=0;j<5;j++)Blob(state.resin+Up*(1+j*.13f),0xad5925,.48f,.075f,.47f,5);
            var cave=land.CaveAt(eye);
            if(cave.id!=0 && land.Below(eye) && !state.Gone(cave.id-5000000))
            {
                var p=land.Cap(cave);
                for(int j=0;j<4;j++)
                {
                    var basePt=p+Dir(j*2.4f)*.35f;
                    Rod(basePt,basePt+Up*.32f,.04f,Art.Bone);
                    Blob(basePt+Up*.35f,0x69edc7,.22f,.11f,.19f,5);
                }
            }
            for(int i=0;i<Field.Events.Length;i++)
            {
                if(!state.Happening(i) || i==5 && state.clock<366)continue;
                var p=i==2?land.Train(state.clock):land.EventPoint(i);
                if(D(p,eye)>160)continue;
                int k=i;
                Put(Get("nightProp"+i,()=>EncounterProp(k)),p);
                Blob(p+Up*2.9f,0xffbf55,.1f,.1f,.1f,5);
            }
            return false;
        }
    }
}

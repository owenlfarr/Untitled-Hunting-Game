using System.Numerics;
using static Ridge.M;
using static System.MathF;

namespace Ridge
{
    internal sealed partial class MonumentPlan
    {
        // Workstations themselves are spawned separately. Both shop floors
        // have a straight accessible approach through a wide south doorway.
        void Workshops(int kind)
        {
            if(kind==Field.Fletcher) FletchersHall();
            else if(kind==Field.Forge) CinderForge();
        }

        void RangeTarget(float x,float y,float z,float radius)
        {
            for(int i=0;i<5;i++)
            {
                var p=V(x,y,z-i*.042f);
                float r=radius*(1-.19f*i);
                g.Tube(p,p-V(0,0,.065f),r,r,i==0?Timber:i%2==1?LinenTrim:Signal,16);
            }
        }

        void FletchersHall()
        {
            const int larch=0xa07247, slate=0x345355;
            GableHall(0,5.5f,20,15,4.9f,3.6f,larch,slate,6.8f,Timber);
            Floor(0,-4.5f,18,5,0x7e5b3d);
            Girder(V(0,3.48f,-7.15f),V(0,4.27f,-1.89f),18.6f,.23f,slate);
            Canopy(0,-4.5f,18.6f,5.17f,3.43f);
            Box(0,3.28f,-6.65f,18.16f,.36f,.4f,Timber);
            for(int s=-1;s<=1;s+=2)
            {
                Sash(6.63f*s,-2.23f,1.93f,3.62f,1.63f,Beacon,Timber);
                for(int j=0;j<2;j++)
                {
                    float px=(3.6f+j*5)*s;
                    Solid(px,-6.65f,.39f,.4f,3.4f,Timber);
                    Girder(V(px,2.13f,-6.65f),V(px+(j==0?1:-1)*s*1.25f,3.28f,-6.65f),.24f,.24f,CutWood);
                    Box(px,.35f,-6.65f,.54f,.69f,.57f,Soot);
                    FrontierLamp(px,2.45f,-6.99f);
                }
                // Crossed arrows identify the trade from the treeline.
                var tip=V(s*3.53f,7.19f,-2.46f);
                var tail=V(-s*3.53f,4.9f,-2.46f);
                var axis=Safe(tip-tail);
                Strut(tail,tip,.082f,Brasswork);
                g.Tube(tip,tip+axis*.74f,.32f,0,Chalk,4);
                for(int j=0;j<3;j++)
                {
                    var p=tail+axis*(.2f*j);
                    Girder(p+V(.3f*s,.4f,0),p,.11f,.16f,Signal);
                    Girder(p+V(.41f*s,-.16f,0),p,.11f,.16f,Signal);
                }
                // Tiller racks with recurved bows beside the central bench.
                Solid(s*5.44f,6.9f,4.4f,.6f,2.82f,Timber);
                Box(s*5.44f,1.55f,6.58f,4.14f,2.26f,.12f,slate);
                for(int j=-2;j<=2;j++)
                {
                    float x=s*5.44f+j*.76f;
                    Vector3 Limb(float a)=>V(x+.36f*Cos(a),1.53f+1.02f*Sin(a),6.44f);
                    for(int k=-3;k<3;k++)
                        Strut(Limb(k*PI/6),Limb((k+1)*PI/6),.04f,j%2==0?CutWood:Brasswork);
                    Strut(Limb(-PI/2),Limb(PI/2),.012f,LinenTrim);
                }
                // Bundles of shaft stock and feather bins under the windows.
                Solid(s*9.06f,2.6f,1.32f,5,.89f,Timber);
                for(int j=0;j<4;j++)
                {
                    float z=.88f+j*1.14f;
                    Box(s*9.06f,1.04f,z,1.13f,.34f,.92f,CutWood);
                    for(int k=-2;k<=2;k++)
                    {
                        var p=V(s*9.06f+k*.17f,1.17f,z);
                        var q=p+V(k*.11f,.71f+Rand(k,j,35)*.53f,.12f);
                        Strut(p,q,.037f,Brasswork);
                        g.Box(q,.1f,.35f,.08f,j%2==1?Signal:LinenTrim);
                    }
                }
                CaseStack(s*7.17f,11.89f,2);
                CaseStack(s*5.58f,11.89f,1);
            }
            // West practice range. Each shot in the timber backstop has its
            // own length and angle, including a few conspicuous misses.
            Floor(-14,-2.5f,6.3f,25,0x695742);
            Solid(-14,9.5f,6.39f,.51f,3.87f,Timber);
            Box(-14,3.92f,9.5f,6.75f,.29f,1.78f,slate);
            for(int i=-1;i<=1;i++)
            {
                float x=-14+2*i;
                RangeTarget(x,1.86f,9.19f,.94f);
                for(int j=0;j<4;j++)
                {
                    var p=V(x+Rand(i,j,17)-.5f,1.18f+Rand(j,i,72)*1.42f,9.18f);
                    var q=p+V(.24f*i,.09f*j,-1.18f);
                    Strut(p,q,.027f,CutWood);
                    g.Box(q,.071f,.14f,.23f,Signal);
                }
                Stripe(x,-2,.081f,21.3f,LinenTrim);
            }
            Stripe(-14,-12.65f,6.1f,.26f,Signal);
            // Covered stockyard opposite the shooting lanes.
            HistoricRoof(14,5,5.31f,11,3.21f,1.16f,Timber,slate);
            for(int s=-1;s<=1;s+=2)
            for(int t=-1;t<=1;t+=2)
                Solid(14+s*2.44f,5+t*5.27f,.26f,.29f,3.21f,Timber);
            Block(14,6,4.2f,7,2.15f);
            for(int j=0;j<4;j++)
            for(int k=0;k<7-j;k++)
            {
                float x=14+(k-3+j*.5f)*.58f,y=.31f+j*.51f;
                g.Tube(V(x,y,2.5f),V(x,y,9.5f),.29f,.29f,Timber,8);
                g.Tube(V(x,y,2.49f),V(x,y,2.45f),.239f,.239f,CutWood,8);
            }
        }

        void CinderForge()
        {
            const int firebrick=0x884731, flue=0x54362e, soot=0x2b292a, ember=0xf56729;
            Floor(0,1,19,16,0x554e49);
            HistoricRoof(0,1,19.6f,16.6f,5.88f,2.49f,firebrick,SteelBlue);
            Solid(0,9,19.3f,.44f,6,firebrick);
            Solid(0,-7,6.8f,.44f,2.56f,firebrick,3.42f);
            Solid(0,-7.8f,10,2.55f,.26f,soot,3.27f);
            // Anvil and hammer crest on the brickwork.
            Box(0,4.07f,-7.42f,2.62f,.39f,.39f,Brasswork);
            Box(0,4.51f,-7.42f,1.65f,.65f,.37f,Brasswork);
            Box(0,4.96f,-7.42f,3.28f,.43f,.4f,Brasswork);
            g.Tube(V(1.62f,4.96f,-7.42f),V(2.71f,5.18f,-7.42f),.26f,0,Brasswork,6);
            Girder(V(-2.21f,5.43f,-7.41f),V(.65f,6.72f,-7.41f),.22f,.23f,LinenTrim);
            Girder(V(.08f,5.66f,-7.45f),V(-.49f,6.91f,-7.45f),.51f,.81f,Brasswork);
            for(int s=-1;s<=1;s+=2)
            {
                Solid(9.5f*s,1,.44f,16,5.98f,firebrick);
                Solid(6.45f*s,-7,6.1f,.44f,5.98f,firebrick);
                Solid(3.54f*s,-7.2f,.43f,.78f,3.47f,SteelBlue);
                FactoryPane(6.68f*s,2.3f,-7.29f,3.68f,ember);
                for(int j=0;j<5;j++)
                {
                    float z=-7+j*4;
                    Solid(9.61f*s,z,.68f,.57f,5.87f,flue);
                    if(j<4)
                    {
                        Box(9.52f*s,3.54f,z+2,.64f,2.31f,2.95f,soot);
                        Box(9.52f*s,3.54f,z+2,.69f,1.97f,2.58f,0x987453);
                        Box(9.52f*s,3.54f,z+2,.74f,2.24f,.12f,soot);
                        Box(9.52f*s,3.54f,z+2,.75f,.13f,2.93f,soot);
                    }
                }
                // Twin kiln towers pass right through the roof. Red brick
                // jackets and iron retaining bands alternate up their sides.
                float x=5*s;
                Solid(x,6.91f,5.39f,3.59f,5.9f,flue);
                g.Tube(V(x,5,6.9f),V(x,16,6.9f),1.91f,1.14f,firebrick,14);
                for(int j=0;j<5;j++)
                {
                    float y=8.35f+j*1.82f,r=1.81f-j*.13f;
                    g.Tube(V(x,y,6.9f),V(x,y+.31f,6.9f),r,r,soot,14);
                }
                g.Tube(V(x,16,6.9f),V(x,16.43f,6.9f),1.42f,1.42f,soot,14);
                g.Tube(V(x,16.4f,6.9f),V(x,16.47f,6.9f),.93f,.93f,0x151315,14);
                Box(x,1.79f,5.09f,3.94f,2.25f,.19f,soot);
                Solid(x,4.88f,4.6f,.91f,.82f,Cement);
                for(int j=-4;j<=4;j++)
                {
                    float h=1.07f+Rand(j,s,19)*.82f;
                    Box(x+j*.38f,.82f+h*.5f,4.94f,.38f,h,.22f,ember);
                    Box(x+j*.38f,.83f+h*.27f,4.79f,.38f,h*.54f,.09f,Beacon);
                    Box(x+j*.38f,1.58f,4.68f,.082f,1.57f,.095f,soot);
                }
                Box(x,2.32f,4.68f,3.73f,.16f,.19f,SteelBlue);
                Box(x,3.22f,5,4.72f,.35f,.63f,Cement);
                // Ingot moulds and quench troughs along each return wall.
                Solid(s*8.15f,-1.83f,1.67f,5.92f,.78f,soot);
                Box(s*8.15f,.81f,-1.83f,1.45f,.1f,5.66f,s<0?0x45727c:Gunmetal);
                for(int j=0;j<6;j++)
                {
                    float z=-4.23f+.93f*j;
                    if(s>0)
                    {
                        Box(8.15f,.9f,z,1.22f,.23f,.51f,Tar);
                        Box(8.15f,1.01f,z,1.03f,.22f,.36f,j<3?Oxide:Safety);
                    }
                    else Box(-8.15f,.39f,z,1.75f,.14f,.13f,Gunmetal);
                }
                Stripe(3.1f*s,-3,.24f,7.63f,Safety);
            }
            // Roof trusses, hoist trolley and pulley over the pouring aisle.
            for(int j=-1;j<=1;j++)
            {
                Box(0,5.42f,4*j,19,.44f,.36f,SteelBlue);
                for(int s=-1;s<=1;s+=2)
                    Girder(V(9.34f*s,3.45f,4*j),V(7.13f*s,5.42f,4*j),.28f,.34f,SteelBlue);
            }
            Box(4.82f,5.17f,0,.62f,.49f,12,Gunmetal);
            Box(4.82f,4.74f,1.74f,1.52f,.62f,1.32f,Safety);
            Strut(V(4.82f,4.61f,1.74f),V(4.82f,3,1.74f),.073f,soot);
            g.Tube(V(4.82f,3,1.74f),V(4.82f,2.66f,1.74f),.24f,.14f,Oxide);
            // Two open charcoal bins feed the east furnace wall.
            for(int j=0;j<2;j++)
            {
                float z=2+7*j;
                Solid(14,z,5.27f,5.5f,1.39f,Timber);
                Block(14,z,5.27f,5.5f,2.18f);
                for(int s=-1;s<=1;s+=2)
                {
                    Box(14+s*2.55f,1.04f,z,.22f,2.08f,5.54f,CutWood);
                    Box(14,.92f,z+2.69f*s,5.41f,1.84f,.18f,Timber);
                }
                for(int k=0;k<20;k++)
                    g.Ball(V(12.3f+1.1f*(k%4),1.54f+Rand(k,j,8)*.46f,z-2+k/4),
                        .8f,.56f,.74f,Geo.Tint(soot,1+Rand(k,j,6)*.48f),6,3,.17f);
            }
            // The west loading bay shelters bundled rods and the fuel trolley.
            HistoricRoof(-14,2,5.44f,17,3.79f,1.38f,firebrick,SteelBlue);
            for(int s=-1;s<=1;s+=2)
            for(int t=-1;t<=1;t+=2)
                Solid(-14+s*2.5f,2+t*8.17f,.32f,.32f,3.8f,SteelBlue);
            Block(-14,5,4.3f,8.2f,2.05f);
            for(int j=0;j<4;j++)
            for(int k=0;k<7-j;k++)
                g.Tube(V(-14+(k-3+.5f*j)*.59f,.31f+j*.51f,.92f),
                    V(-14+(k-3+.5f*j)*.59f,.31f+j*.51f,9.08f),.29f,.29f,Gunmetal,8);
            Solid(-14,-3.91f,2.73f,3.42f,1.56f,Oxide);
            for(int s=-1;s<=1;s+=2)
                g.Tube(V(-15.61f,.54f,-3.91f+s*1.1f),V(-12.39f,.54f,-3.91f+s*1.1f),.55f,.55f,Tar,10);
            Box(-14,1.65f,-3.91f,2.91f,.29f,3.67f,Gunmetal);
            Box(-14,1.82f,-3.91f,2.6f,.14f,3.39f,soot);
        }
    }
}

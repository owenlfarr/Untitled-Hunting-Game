using System.Numerics;
using static Ridge.M;
using static System.MathF;

namespace Ridge
{
    internal sealed partial class MonumentPlan
    {
        const int SteelBlue=0x30444c, Tar=0x212a2e, Gunmetal=0x536165, Cement=0x888176,
            Enamel=0xd4cbb8, Safety=0xe7942d, Oxide=0xa4472f, Instrument=0x72cdc8, Pilot=0xffcc76;

        void Industrial(int kind)
        {
            switch(kind)
            {
                case 3: PlateObservatory(); break;
                case 11: SoundingRange(); break;
                case 12: TransferYard(); break;
                case 13: ListeningSilo(); break;
            }
        }

        // The two ends of the survey line mark the archive and the receiver.
        void Stripe(float x,float z,float w,float d,int color) =>
            Box(x,.061f,z,w,.023f,d,color);

        void Strut(Vector3 from,Vector3 to,float radius,int color) =>
            g.Tube(from,to,radius,radius,color,5,false);

        void BeaconMast(float x,float z,float y,float height)
        {
            var point=V(x,y,z);
            g.Tube(point,point+Up*height,.19f,.064f,Gunmetal,7);
            for(int j=0;j<4;j++)
                Box(x,y+height-1-j*.63f,z,1+j*.55f,.08f,.12f,Enamel);
            g.Ball(point+Up*height,.19f,.28f,.19f,0xf04527);
        }

        // Entry frames and blind windows are inset into solid walls. Never put a
        // transparent pane or hanging prop across a walkable entrance.
        void ServiceDoor(float x,float z,float width,float height,int color)
        {
            Solid(x,z,width+.16f,.56f,height-3.25f,Gunmetal,3.25f);
            for(int side=-1;side<=1;side+=2)
            {
                float u=x+side*width*.5f;
                Solid(u,z,.27f,.73f,3.42f,Tar);
                for(int i=0;i<5;i++) Box(u,.4f+.54f*i,z,.29f,.25f,.75f,color);
            }
            Box(x,3.32f,z,width-.14f,.18f,.77f,color);
            Box(x,3.55f,z,1.5f,.13f,.8f,Pilot);
        }

        void FactoryPane(float x,float y,float z,float width,int glass)
        {
            Box(x,y,z,width+.24f,1.86f,.16f,Tar);
            Box(x,y,z,width,1.6f,.21f,glass);
            for(int i=-1;i<=1;i++) Box(x+i*width*.25f,y,z,.086f,1.63f,.27f,Gunmetal);
            Box(x,y+.27f,z,width,.08f,.29f,Gunmetal);
            Box(x,y-.9f,z,width+.38f,.15f,.41f,Cement);
        }

        // A bank of analog instruments, including a trace of the anomalous signal.
        void RecorderBank(float x,float z,int light)
        {
            Solid(x,z,4.5f,1,2.5f,SteelBlue);
            for(int j=-1;j<=1;j++)
            {
                float u=x+1.46f*j;
                Box(u,1.69f,z-.51f,1.26f,1.15f,.1f,Tar);
                Box(u,1.69f,z-.57f,1,.8f,.05f,0x1c383e);
                for(int k=-3;k<=3;k++)
                    Box(u+k*.126f,1.7f,z-.61f,.067f,.13f+.51f*Abs(Sin(k*1.36f+j)),.03f,light);
                Box(u,.85f,z-.55f,1.2f,.21f,.19f,Gunmetal);
                for(int k=-2;k<=2;k++)
                    Box(u+k*.22f,.87f,z-.68f,.12f,.12f,.12f,k==j?Oxide:Enamel);
            }
        }

        // A seamed copper shell with its own shutter, base track and optical tube.
        // Each ring shares an exact radius at the seam with the previous ring.
        void SkyDome(float x,float z,float y,float scale)
        {
            var foot=V(x,y,z);
            Vector3 Local(float a,float b,float c)=>foot+V(a,b,c)*scale;
            const int copper=0x447c75, brass=0xd2a368;
            g.Tube(foot,Local(0,3,0),8*scale,8*scale,0x877161,24);
            for(int i=0;i<3;i++)
                g.Tube(Local(0,i*1.33f,0),Local(0,i*1.33f+.31f,0),8.21f*scale,8.21f*scale,i==1?brass:SteelBlue,24);
            for(int k=0;k<24;k++)
            {
                var v=Dir(k*Turn/24);
                Strut(Local(0,.2f,0)+v*8*scale,Local(0,2.65f,0)+v*8*scale,.17f*scale,Gunmetal);
            }
            const int bands=7;
            for(int i=0;i<bands;i++)
            {
                float a=i*PI/(2*bands),b=(i+1)*PI/(2*bands);
                var from=Local(0,3+7.7f*Sin(a),0);
                var to=Local(0,3+7.7f*Sin(b),0);
                float r1=8*Cos(a)*scale,r2=i==bands-1?0:8*Cos(b)*scale;
                g.Tube(from,to,r1,r2,i%2==0?copper:0x4d877c,24,false);
                for(int k=0;k<12;k++)
                {
                    var v=Dir(k*Turn/12);
                    Strut(from+v*r1,to+v*r2,.094f*scale,SteelBlue);
                }
            }
            var axis=V(0,.6f,-.8f);
            var pivot=Local(0,3,0);
            Vector3 Lens(float t)=>pivot+axis*t*scale;
            g.Tube(Lens(6),Lens(9),2.18f*scale,2.18f*scale,Tar,12);
            g.Tube(Lens(8),Lens(14),1.47f*scale,1.15f*scale,brass,12);
            for(int i=0;i<3;i++)
                g.Tube(Lens(9+2*i),Lens(9.52f+2*i),(1.62f-i*.12f)*scale,(1.62f-i*.12f)*scale,SteelBlue,12);
            g.Tube(Lens(14),Lens(14.11f),scale,scale,Instrument,12);
        }

        void PlateObservatory()
        {
            const int stone=0x938675, wainscot=0x4c3d3a, teal=0x33615f, gold=0xddad56;
            Floor(0,1,44.8f,38.8f,0x514d4c);
            Floor(0,-21,12,5.2f,stone);
            Solid(0,20,44.5f,.52f,5.25f,stone);
            for(int s=-1;s<=1;s+=2)
            {
                Solid(22*s,1,.52f,38,5.25f,stone);
                Solid(12.25f*s,-18,19.5f,.53f,5.25f,stone);
                Box(12.25f*s,.44f,-18.28f,19.5f,.8f,.19f,wainscot);
                for(int j=0;j<4;j++)
                {
                    float p=s*(4.9f+j*4.8f);
                    FactoryPane(p,2.45f,-18.29f,3.15f,j==2?Pilot:SteelBlue);
                    Solid(s*(7.25f+j*4.8f),-18.31f,.48f,.52f,5.4f,wainscot);
                    FactoryPane(p,2.45f,20.29f,3.15f,SteelBlue);
                }
                for(int j=0;j<7;j++)
                {
                    Box(s*22.28f,2.66f,-15+j*5.2f,.4f,5.35f,.49f,wainscot);
                    Box(s*22.27f,1.72f,-12.4f+j*5.2f,.12f,1.74f,3.2f,SteelBlue);
                }
                // Four limestone portico columns and layered capitals.
                for(int j=0;j<2;j++)
                {
                    float px=s*(2.85f+j*2.1f);
                    Block(px,-22,1,1,5);
                    g.Tube(V(px,.12f,-22),V(px,4.96f,-22),.45f,.34f,Enamel,10);
                    Box(px,.34f,-22,1,.67f,1,stone);
                    Box(px,4.86f,-22,1,.36f,1,gold);
                }
            }
            ServiceDoor(0,-18,5,5.25f,gold);
            Solid(0,1,45.8f,39.8f,.37f,SteelBlue,5.14f);
            Box(0,5.55f,1,45.9f,.16f,39.9f,gold);
            Box(0,5.79f,1,46.2f,.36f,40.2f,teal);
            Solid(0,-21,12,5.8f,.77f,wainscot,5);
            Box(0,5.68f,-21,12.3f,.16f,6.12f,gold);
            for(int i=0;i<8;i++) Strut(V(0,5.62f,-24.15f),V(.94f*Sin(i*PI/4),5.62f+.94f*Cos(i*PI/4),-24.15f),.065f,gold);
            g.Ball(V(0,5.62f,-24.17f),.34f,.34f,.15f,Pilot);
            // The raised dome is visible from the forecourt. Its shutter
            // points toward the survey mark on the front portico.
            g.Tube(V(0,5.9f,-2),V(0,9.2f,-2),9.2f,8.2f,stone,24);
            g.Tube(V(0,8.73f,-2),V(0,9.08f,-2),8.68f,8.68f,wainscot,24);
            SkyDome(0,-2,9.18f,1);
            SkyDome(16,13,5.9f,.66f);
            // West archive ventilation tower, projecting copper cornices and
            // smaller paired roof lanterns above the two instrument galleries.
            Box(-17,8.31f,14,8,4.75f,8,stone);
            Box(-17,10.7f,14,8.6f,.43f,8.6f,gold);
            Box(-17,11.1f,14,8.85f,.54f,8.85f,teal);
            for(int k=0;k<5;k++)
            {
                Box(-17,7.4f+k*.53f,14,6,.3f,8.22f,SteelBlue);
                Box(-17,7.4f+k*.53f,14,8.21f,.3f,6,SteelBlue);
            }
            BeaconMast(-17,14,11.2f,8);
            for(int s=-1;s<=1;s+=2)
            {
                float x=15*s;
                Box(x,6.78f,-11,7,1.7f,9,wainscot);
                Box(x,7.76f,-11,7.85f,.34f,9.85f,teal);
                Box(x,8.08f,-11,6.85f,.32f,8.85f,SteelBlue);
                for(int i=-2;i<=2;i++) Box(x+1.21f*i,6.83f,-11,1,1.19f,9.12f,i==0?Pilot:SteelBlue);
                for(int i=-3;i<=3;i++) Box(x,6.83f,-11+1.21f*i,7.16f,1.18f,1,SteelBlue);
                Box(s*22.5f,6.22f,1,.32f,.6f,39.9f,SteelBlue);
                Box(s*14.2f,6.21f,-18.73f,16.35f,.59f,.33f,SteelBlue);
            }
            // Offset doorways make two folded loops. The middle rotunda is a
            // shortcut between the west photographic archive and the east lab.
            void Gallery(float x,float z,float w,float d,int c)
            {
                Solid(x,z,w,d,5.19f,c);
                Box(x,.53f,z,w+.08f,.98f,d+.08f,wainscot);
                Box(x,1.05f,z,w+.1f,.064f,d+.1f,gold);
                Box(x,3.8f,z,w+.11f,.2f,d+.11f,teal);
            }
            Gallery(0,-12,3.6f,.42f,stone);
            Gallery(0,-8,16,.42f,teal);
            Gallery(0,12,10,.42f,teal);
            for(int s=-1;s<=1;s+=2)
            {
                int way=s==-1?Safety:Instrument;
                Gallery(s*8,-15,.42f,6,stone);
                Gallery(s*10.5f,-12,11,.42f,stone);
                Gallery(s*20.5f,-12,3,.42f,stone);
                Gallery(s*17,-8,10,.42f,teal);
                Gallery(s*8,-4.5f,.42f,7,stone);
                Gallery(s*8,5.25f,.42f,5.5f,stone);
                Gallery(s*12,-2,.42f,12,teal);
                Gallery(s*10.5f,8,15,.42f,stone);
                Gallery(s*8,12,.42f,8,teal);
                Gallery(s*12.5f,17,.42f,6,stone);
                // An uninterrupted stripe leads to a terminal even in reverse.
                Stripe(s*.92f,-19.5f,.16f,6,way);
                Stripe(s*2.16f,-16.5f,2.48f,.16f,way);
                Stripe(s*3.4f,-13.25f,.16f,6.5f,way);
                Stripe(s*6.7f,-10,6.6f,.16f,way);
                Stripe(s*10,-2,.16f,16,way);
                Stripe(s*15,6,10,.16f,way);
                Stripe(s*20,8.25f,.16f,4.5f,way);
                Stripe(s<0?-18.5f:18,10.5f,s<0?3:4,.16f,way);
                Stripe(s<0?-17:16,s<0?12:11.5f,.16f,s<0?3:2,way);
                for(int j=0;j<4;j++)
                {
                    Box(s*10,5.02f,-7+j*4,1.25f,.22f,.43f,Tar);
                    Box(s*10,4.89f,-7+j*4,1.03f,.1f,.29f,way);
                }
                // Flat files, interrupted by the wide walk to the rear passage.
                for(int j=0;j<3;j++)
                {
                    float x=s*(15+j*2.5f);
                    Solid(x,-3.8f,1.85f,3,2.4f,wainscot);
                    for(int k=0;k<6;k++)
                    {
                        Box(x,.25f+.37f*k,-5.32f,1.65f,.31f,.09f,0x906f51);
                        Box(x,.26f+.37f*k,-5.4f,.41f,.07f,.08f,gold);
                    }
                }
                RecorderBank(s*13,-12.8f,way);
                RecorderBank(s*17,18.7f,way);
                for(int j=0;j<3;j++)
                {
                    Solid(s*5.2f,-4+j*4,.84f,.84f,5.15f,wainscot);
                    Box(s*5.2f,4.6f,-4+j*4,1.17f,.36f,1.17f,gold);
                }
            }
            // Glass negative drawers in the archive. In the other wing a
            // refractor sits behind the alignment controls.
            for(int j=0;j<3;j++)
            {
                float x=15.2f+j*1.85f;
                Solid(-x,16.8f,1.63f,.7f,2.73f,wainscot);
                for(int k=0;k<5;k++)
                {
                    Box(-x,.37f+k*.51f,16.42f,1.46f,.43f,.12f,0x93644c);
                    Box(-x,.37f+k*.51f,16.33f,.44f,.15f,.09f,Enamel);
                }
            }
            Solid(16,15.5f,2.8f,2.1f,.3f,wainscot);
            Block(16,15.5f,2.2f,1.8f,2.48f);
            for(int k=0;k<3;k++)
                Strut(V(16,2.18f,15.5f),V(16,.27f,15.5f)+Dir(k*Turn/3)*1.04f,.11f,gold);
            var lens=V(17.59f,3.4f,15.5f);
            g.Tube(V(14.91f,1.55f,15.5f),lens,.21f,.47f,teal,10);
            g.Tube(lens,lens+V(.27f,.19f,0),.52f,.52f,gold,10);
            g.Tube(lens+V(.27f,.19f,0),lens+V(.33f,.23f,0),.43f,.43f,Instrument,10);
            // Two halves of a star chart on opposite sides of the foyer wall.
            for(int s=-1;s<=1;s+=2)
            for(int i=0;i<11;i++)
            {
                float t=i*PI/10;
                Box(1.33f*Cos(t),1.94f+s*.92f*Sin(t),-12+.29f*s,.12f,.12f,.08f,gold);
            }
            // Brass orrery under a star field, visible through either gallery.
            Solid(0,0,4.7f,4.7f,.43f,wainscot);
            g.Tube(V(0,.4f,0),V(0,2.37f,0),.4f,.13f,gold);
            g.Ball(V(0,2.4f,0),.7f,.7f,.7f,Pilot,12,6);
            for(int j=0;j<3;j++)
            {
                Vector3 Orbit(float a)=>V(Sin(a)*(1.25f+j*.53f),2.45f+Cos(a)*(.68f*j-.6f),Cos(a)*(1.24f+j*.52f));
                for(int k=0;k<20;k++) Strut(Orbit(k*Turn/20),Orbit((k+1)*Turn/20),.04f,gold);
                g.Ball(Orbit(1+j*2),.28f,.28f,.28f,j==0?Oxide:Instrument);
            }
            for(int j=0;j<56;j++) Box(12*Rand(j,1,8)-6,5.12f,12*Rand(j,2,8)-6,.095f,.06f,.095f,Enamel);
            Clue(-17,14,Safety);
            Station(16,13,Instrument);
        }

        // Small support buildings. Door width follows the service column grid.
        void RangeBay(float x,float z,float w,float d,float height,int paint,int trim)
        {
            float front=z-d/2,back=z+d/2;
            Floor(x,z,w,d,0x5f5f5a);
            Solid(x,back,w+.42f,.42f,height,paint);
            for(int s=-1;s<=1;s+=2)
            {
                Solid(x+w*.5f*s,z,.42f,d,height,paint);
                float panel=x+s*(w*.25f+1);
                Solid(panel,front,w*.5f-2,.42f,height,paint);
                FactoryPane(panel,2.31f,front-.23f,w*.5f-3.1f,0x415861);
                for(int j=0;j<5;j++)
                    Box(x+w*.5f*s,.5f*height,front+j*d*.25f,.62f,height,.39f,SteelBlue);
                Box(x+s*w*.5f,3.6f,z,.56f,.39f,d,trim);
            }
            ServiceDoor(x,front,4,height,trim);
            Solid(x,z,w+1,d+1,.42f,SteelBlue,height-.1f);
            Box(x,height+.25f,front-.52f,w+1.12f,.39f,.16f,trim);
        }

        void SoundingRange()
        {
            const int signal=0xce502c, ceramic=0xe6ddc8;
            RangeBay(-18,9,13,18,4.7f,0x908f7c,Safety);
            RangeBay(18,9,13,18,6.8f,0x737e7a,signal);
            for(int s=-1;s<=1;s+=2)
            {
                // Access the pump room and mission control on opposite sides.
                int band=s<0?Safety:signal;
                Solid(s*16,4,9,.48f,4.72f,SteelBlue);
                Box(s*16,2.15f,4,9,.33f,.51f,band);
                Box(s*18,4.46f,2,2,.17f,.38f,Pilot);
                Stripe(s*20,1.9f,4,.19f,band);
                Stripe(s*22,4.45f,.19f,5.1f,band);
                Stripe(s*20,7,4,.19f,band);
                RecorderBank(s*18,16.9f,s>0?Instrument:Safety);
                for(int j=0;j<3;j++)
                {
                    float x=s*(12+j*5.6f);
                    Solid(x,-11,4.75f,.91f,1.78f,Cement);
                    for(int k=-2;k<=2;k++)
                        Box(x+.85f*k,1.39f,-11,.58f,.64f,.94f,band);
                }
                // Overhead supply trunk spans the drive between bay and gantry.
                for(int j=0;j<2;j++)
                {
                    var a=V(s*16,4+j*.48f,9);
                    Strut(a,a+Up*4,.22f,band);
                    Strut(a+Up*4,V(0,8+j*.48f,9),.22f,band);
                }
            }
            // Cryostat yard: insulated drums, red return bends and gauges.
            for(int j=0;j<3;j++)
            {
                float x=-21.6f+4.9f*j;
                float h=j==1?11:8;
                Block(x,-5.1f,4,4,h+1);
                g.Tube(V(x,0,-5.1f),V(x,h,-5.1f),2.11f,2.11f,ceramic,12);
                g.Tube(V(x,h,-5.1f),V(x,h+1,-5.1f),2.11f,.32f,Gunmetal,12);
                for(int i=0;i<3;i++)
                    g.Tube(V(x,h-.5f-i*2.7f,-5.1f),V(x,h-.12f-i*2.7f,-5.1f),2.15f,2.15f,i==1?signal:SteelBlue,12);
                Strut(V(x,h+.98f,-5.1f),V(x,h+.98f,1),.19f,Tar);
                Strut(V(x,h+.98f,1),V(x,4.8f,1),.19f,Tar);
            }
            // The tank farm stops short of the pump house door to leave a
            // clear east-west service aisle.
            for(int j=0;j<3;j++)
            {
                float x=-23+j*4.1f;
                Solid(x,14.8f,1.6f,1.8f,2.2f,Gunmetal);
                g.Tube(V(x,1.65f,13.9f),V(x,1.65f,13.76f),.47f,.47f,Enamel,10);
                Strut(V(x,1.65f,13.7f),V(x+.27f,1.88f,13.7f),.037f,signal);
                Box(x,.61f,13.8f,1,.6f,.28f,Tar);
            }
            // Radar reflector with feed tripod, mounted over the flight room.
            BeaconMast(21,14,7,9);
            var pivot=V(17,10,6);
            g.Tube(V(17,7,6),pivot,1.23f,.41f,Gunmetal);
            var normal=V(0,.6f,-.8f);
            g.Tube(pivot,pivot+normal*1.63f,.37f,4.5f,ceramic,18,false);
            for(int i=0;i<3;i++)
            {
                float a=i*Turn/3;
                var edge=pivot+normal*1.63f+4.5f*V(Cos(a),.8f*Sin(a),.6f*Sin(a));
                Strut(edge,pivot+normal*4.65f,.077f,Tar);
            }
            g.Ball(pivot+normal*4.65f,.34f,.34f,.34f,signal);
            // Lattice service tower with cantilevered arms and alternating decks.
            Floor(0,7,20,22,Cement);
            Floor(0,-13,16,18,0x4a5251);
            for(int s=-1;s<=1;s+=2)
            {
                Stripe(s*5.8f,-13,.24f,17.9f,Enamel);
                Stripe(s*8.8f,6,.23f,19.5f,Safety);
                for(int j=0;j<7;j++)
                    Stripe(s*6.79f,-5.5f-j*2.38f,1.42f,.69f,Safety);
                Solid(s*8,-19,.5f,.5f,5.4f,SteelBlue);
                Box(s*8,5.5f,-19,1.52f,.72f,.5f,Tar);
                Box(s*8,5.5f,-19,1.32f,.51f,.62f,Pilot);
            }
            // Centre line along the rocket service road.
            for(int j=0;j<6;j++) Stripe(0,-6-j*2.7f,.25f,1.43f,Enamel);
            for(int sx=-1;sx<=1;sx+=2)
            for(int sz=-1;sz<=1;sz+=2)
            {
                float x=-6+sx*2,z=7+sz*2;
                Solid(x,z,.58f,.58f,26,signal);
                for(int j=0;j<6;j++)
                {
                    var a=V(x,4*j+.5f,z);
                    var b=sx==sz?V(x,4*j+4.5f,14-z):V(-12-x,4*j+4.5f,z);
                    Strut(a,b,.19f,Enamel);
                    Strut(a+Up*4,b-Up*4,.19f,Oxide);
                }
            }
            for(int j=1;j<=6;j++)
            {
                Solid(-6,7,5,5,.32f,SteelBlue,4*j);
                if(j%2==1) Box(-1.6f,4*j+.37f,7,5.7f,.71f,1.25f,signal);
            }
            BeaconMast(-6,7,24,5);
            // Grounded meteorological rocket with plugged umbilicals.
            Solid(2,7,8,8,1.35f,Gunmetal);
            Block(2,7,5,5,29);
            void Stage(float low,float high,float a,float b,int color)=>
                g.Tube(V(2,low,7),V(2,high,7),a,b,color,16);
            Stage(1.35f,3.6f,2,1.25f,Tar);
            Stage(3.6f,5,2.55f,2.55f,signal);
            Stage(5,16,2.5f,2.5f,ceramic);
            Stage(16,17,2.56f,2.56f,Tar);
            Stage(17,21,2.5f,2.5f,signal);
            Stage(21,22,2.5f,1.72f,ceramic);
            Stage(22,26,1.72f,1.72f,ceramic);
            Stage(26,31,1.72f,0,signal);
            for(int side=-1;side<=1;side+=2)
            {
                float x=2+side*3.08f;
                g.Tube(V(x,1.35f,7),V(x,11.5f,7),.75f,.75f,signal,8);
                g.Tube(V(x,11.5f,7),V(x,13,7),.75f,0,ceramic,8);
                Box(2+side*1.24f,11,4.82f,.36f,8,.25f,SteelBlue);
            }
            Clue(-18,10,Safety);
            Station(18,13,Instrument);
        }

        void TransferYard()
        {
            // Three sidings, with the centre line cut off by the abandoned
            // consist. Staggered wagons leave routes across the tracks.
            RangeBay(-17,13,14,20,6.1f,0x934d38,Safety);
            RangeBay(18,-4,12,16,4.35f,0x687665,Instrument);
            RecorderBank(18,2.8f,Instrument);
            BeaconMast(21,0,4.54f,6);
            Solid(16,-7,7,.55f,4.4f,0x4f4037);
            Box(16,2,-7,7,.26f,.58f,Safety);
            Stripe(19.5f,-9.4f,4,.2f,Safety);
            Stripe(21.5f,-7,.2f,4.8f,Safety);
            for(int j=0;j<7;j++)
            {
                float z=5+j*2.7f;
                Box(-17,5.1f,z,13.98f,.38f,.29f,Tar);
                Box(-17,4.8f,z,1.32f,.22f,.36f,Pilot);
            }
            // Parcel cages and racking surround a back-office records desk.
            for(int j=0;j<3;j++)
            {
                float z=6.2f+j*3.8f;
                int s=j==1?-1:1;
                float x=-17+s*2.15f;
                Solid(x,z,9.4f,1.6f,2.8f,0x634734);
                for(int k=-3;k<=3;k++)
                {
                    float u=x+k*1.31f;
                    Box(u,1.38f,z,1.1f,2.39f,1.7f,k%3==0?0x896d4e:0xab8051);
                    Box(u,1.6f,z-.88f,.57f,.33f,.06f,Enamel);
                    Box(u,2,z,.08f,1.61f,1.8f,Gunmetal);
                }
            }
            RecorderBank(-17,22,0xffb46d);
            // Tracking tags on ribbed freight crates and a row of clerestories
            // over the marshalling warehouse distinguish it from the cabin.
            void Intermodal(float x,float z,float y,int paint)
            {
                Solid(x,z,3.4f,10,3.1f,paint,y);
                for(int n=-5;n<=5;n++)
                    Box(x,y+1.56f,z+.87f*n,3.55f,2.86f,.15f,Geo.Tint(paint,.77f));
                for(int s=-1;s<=1;s+=2)
                {
                    Box(x+s*.8f,y+1.56f,z,1.42f,2.86f,10.08f,Geo.Tint(paint,.85f));
                    Box(x+s*.54f,y+1.56f,z,.086f,2.92f,10.28f,Gunmetal);
                }
                Box(x-1.13f,y+2.29f,z-5.07f,.52f,.36f,.1f,Enamel);
            }
            Intermodal(-21,-9,0,0x305460);
            Intermodal(-21,-9,3.1f,Oxide);
            Intermodal(-17,-11,0,0x85713a);
            Intermodal(18,15,0,0x305460);
            Intermodal(22,17.8f,0,Oxide);
            for(int i=0;i<3;i++)
            {
                float z=6+i*6;
                Box(-17,7.24f,z,11,1.81f,3,Tar);
                Box(-17,8.18f,z,11.65f,.24f,3.57f,Oxide);
                for(int j=-3;j<=3;j++) Box(-17+j*1.48f,7.22f,z,1.28f,1.44f,3.11f,0x62807c);
            }
            for(int i=-1;i<=1;i++)
            {
                float x=i*7;
                Floor(x,0,4.25f,49,0x50483f);
                for(int n=-22;n<=22;n++)
                    Box(x,.07f,n*1.08f,3.2f,.12f,.27f,0x745338);
                for(int s=-1;s<=1;s+=2)
                {
                    Box(x+s,.15f,0,.16f,.15f,49,Gunmetal);
                    Box(x+s,.24f,0,.18f,.05f,49,0xa89c89);
                }
                float z=i==0?-2:i<0?-7:12;
                Solid(x,z,3.48f,11,.52f,Tar,.77f);
                Block(x,z,3.48f,11,.77f);
                for(int j=-1;j<=1;j+=2)
                for(int k=-1;k<=1;k+=2)
                {
                    float a=z+j*3.86f+k*.6f;
                    g.Tube(V(x-1.48f,.63f,a),V(x+1.48f,.63f,a),.54f,.54f,Gunmetal,9);
                }
                if(i==0)
                {
                    Block(x,z,3.4f,10,3.5f,1.29f);
                    g.Tube(V(x,3,z-5),V(x,3,z+5),1.7f,1.7f,0x737667,16);
                    for(int n=-2;n<=2;n++)
                        g.Tube(V(x,3,z+2.22f*n),V(x,3,z+2.22f*n+.21f),1.74f,1.74f,Oxide,16);
                    Box(x,4.66f,z,1.31f,.35f,1.82f,Tar);
                    for(int k=0;k<11;k++) Box(x+1.83f,1.16f+k*.33f,z,.09f,.09f,.87f,Safety);
                    for(int s=-1;s<=1;s+=2) Box(x+1.83f,2.82f,z+.44f*s,.11f,3.8f,.12f,Safety);
                }
                else
                {
                    int paint=i==-1?Oxide:0x36615c;
                    Solid(x,z,3.43f,10.7f,3.6f,paint,1.26f);
                    Box(x,4.88f,z,3.64f,.24f,10.93f,Gunmetal);
                    for(int k=-6;k<=6;k++)
                        Box(x,3.09f,z+k*.83f,3.58f,3.55f,.11f,Geo.Tint(paint,.72f));
                    for(int s=-1;s<=1;s+=2)
                    {
                        Box(x+s*1.84f,3,z,.18f,3.38f,2.96f,Tar);
                        Box(x+s*1.93f,3,z,.09f,3.07f,2.7f,paint);
                        Box(x+s,2.68f,z,.15f,2.58f,10.86f,Enamel);
                    }
                }
            }
            // Orange travelling crane with an empty hook above headroom.
            for(int s=-1;s<=1;s+=2)
            {
                float x=12*s;
                for(int j=-1;j<=1;j+=2)
                    Solid(x,-18+2*j,.76f,.76f,11.5f,Oxide);
                for(int j=0;j<3;j++)
                {
                    Strut(V(x,.5f+3.5f*j,-20),V(x,4+3.5f*j,-16),.23f,Safety);
                    Strut(V(x,.5f+3.5f*j,-16),V(x,4+3.5f*j,-20),.23f,Safety);
                }
                Box(0,10.6f,-18+s*2,26,1.43f,.62f,Safety);
                Box(0,11.39f,-18+s*2,26,.18f,.88f,Tar);
                Strut(V(-3+s,10,-18),V(-3,5,-18),.08f,Tar);
            }
            Box(-3,10,-18,3.6f,1.47f,5.11f,Oxide);
            g.Tube(V(-3,5.25f,-18),V(-3,4.75f,-18),.63f,.33f,Safety,7);
            for(int k=0;k<6;k++)
            {
                Vector3 Hook(float a)=>V(-3+.5f*Cos(a),4.23f+.5f*Sin(a),-18);
                Strut(Hook(PI*.5f+k*.76f),Hook(PI*.5f+(k+1)*.76f),.108f,Tar);
            }
            // Paired signals identify the switch hut end of the yard.
            for(int i=-1;i<=1;i+=2)
            {
                float x=4*i;
                Solid(x,-21,.27f,.27f,5,SteelBlue);
                Box(x,4.65f,-21,1,2,.38f,Tar);
                for(int j=-1;j<=1;j+=2)
                    g.Tube(V(x,4.65f+j*.42f,-21),V(x,4.65f+j*.42f,-21.34f),.31f,.31f,
                        i!=j?SteelBlue:i==1?0xe34728:Instrument,8);
            }
            Clue(18,-3,Safety);
            Station(-17,17,Instrument);
        }

        void ListeningSilo()
        {
            const int field=0x4b5b4d, ochre=0xb78a42, warning=0xde4e2c;
            Floor(0,1,46,38,Gunmetal);
            Solid(0,19,46,.76f,5.7f,field);
            // Armoured entrance with a dogleg blast passage. The roof is split
            // into four slabs that meet the raised launch collar.
            Solid(0,-12.5f,47,10.5f,.68f,field,5.4f);
            Solid(0,15.5f,47,8.5f,.68f,field,5.4f);
            Solid(0,-12,20,.62f,5.46f,Cement);
            RecorderBank(0,-12.91f,warning);
            for(int s=-1;s<=1;s+=2)
            {
                Solid(s*23,1,.76f,36,5.7f,field);
                Solid(s*13,-17,20,.78f,5.7f,Cement);
                Solid(s*16.4f,2,14.2f,18.5f,.68f,field,5.4f);
                Solid(s*18,-7,10,.62f,5.48f,Cement);
                Solid(s*14,.65f,9.5f,.6f,5.48f,field);
                Solid(s*17.9f,9.5f,10,.6f,5.48f,Cement);
                Box(s*17.9f,1.62f,9.5f,10,.52f,.68f,ochre);
                Box(s*14,1.62f,.65f,9.5f,.52f,.68f,warning);
                Stripe(s*7.5f,-14.55f,12,.18f,warning);
                Stripe(s*11.1f,-7.6f,.18f,13.9f,warning);
                for(int i=0;i<5;i++)
                {
                    // Repeated wall fins and roof vents break up the earthwork.
                    float x=s*(5+4*i);
                    Solid(x,-18.05f,1.1f,1.47f,5.39f,field);
                    Box(x,4.6f,-18.79f,1.14f,.27f,.09f,ochre);
                    Solid(s*23.6f,i*7-13,1.48f,1.6f,5.34f,Cement);
                    Box(x,6.3f,16.9f,3,.78f,2.13f,SteelBlue);
                    for(int k=-1;k<=1;k++) Box(x,6.72f,16.9f+k*.5f,2.82f,.14f,.16f,Tar);
                }
                // Ceiling conduits turn out of the blast passage and follow
                // the ring corridor; amber chases distinguish the dead circuit.
                for(int i=0;i<3;i++)
                {
                    float x=s*(10.5f+i*.56f),z=-14.9f+i*.56f;
                    var elbow=V(x,4.7f,z);
                    Strut(V(0,4.7f,z),elbow,.19f,i==0?ochre:SteelBlue);
                    Strut(elbow,V(x,4.7f,18.8f),.19f,i==0?ochre:SteelBlue);
                }
                for(int i=0;i<6;i++)
                {
                    Box(s*22.47f,3.3f,i*5-12,.51f,.61f,1.86f,Tar);
                    Box(s*22.17f,3.3f,i*5-12,.16f,.27f,1.42f,Pilot);
                }
                RecorderBank(s*17,18,Instrument);
                RecorderBank(s*17,-7.9f,warning);
                // Retracted outer blast shutters and their guide rails.
                Solid(s*4.4f,-20,2.6f,1.11f,4.86f,SteelBlue);
                for(int k=0;k<6;k++) Box(s*4.4f,.6f+k*.73f,-20.59f,2.36f,.45f,.14f,Gunmetal);
            }
            ServiceDoor(0,-17,6,5.6f,warning);
            Solid(0,-19,12,4.1f,.67f,Cement,4.57f);
            Box(0,4.91f,-21.11f,11.66f,.37f,.23f,warning);
            Floor(0,-21.5f,11,5,Cement);
            for(int s=-1;s<=1;s+=2)
            {
                // Blast apron markings and warning lamps either side of the
                // airlock. The aisle itself stays clear for a retreat at night.
                for(int k=0;k<6;k++) Stripe(s*2.22f,-20-k*.63f,1.13f,.34f,ochre);
                Solid(7*s,-22,.48f,.48f,3.2f,SteelBlue);
                g.Tube(V(s*7,3.2f,-22),V(s*7,3.83f,-22),.3f,.3f,warning,9);
                Box(7*s,2.21f,-22,2.78f,1.5f,.19f,Tar);
                for(int j=0;j<3;j++)
                {
                    float a=Turn*j/3;
                    var center=V(7*s,2.21f,-22.11f);
                    var left=center+V(.63f*Sin(a-.5f),.63f*Cos(a-.5f),0);
                    var right=center+V(.63f*Sin(a+.5f),.63f*Cos(a+.5f),0);
                    g.Tri(center,left,right,Safety);
                }
                // Armoured lockers between the doors of the guard rooms.
                for(int j=0;j<4;j++)
                {
                    float x=s*(15.6f+j*1.38f);
                    Solid(x,8.5f,1.29f,1.18f,2.45f,SteelBlue);
                    Box(x,1.24f,7.86f,1.13f,2.19f,.14f,field);
                    Box(x-.35f,1.18f,7.73f,.09f,.37f,.12f,ochre);
                    for(int l=0;l<3;l++) Box(x,1.91f+l*.12f,7.77f,.73f,.06f,.07f,Tar);
                }
            }
            // The launch vault overlaps the four edges of the roof. Its dark
            // steel liner closes the shaft beneath the visible missile.
            Solid(0,2,18.63f,18.63f,6.37f,SteelBlue);
            for(int i=-2;i<=2;i++)
            {
                Box(i*3.6f,2,2,2.88f,3.47f,18.72f,Gunmetal);
                Box(0,2,2+i*3.6f,18.73f,3.47f,2.88f,Gunmetal);
                Box(i*3.6f,2.25f,2,2.51f,.53f,18.85f,i==0?warning:ochre);
                Box(0,2.25f,2+i*3.6f,18.85f,.53f,2.51f,ochre);
            }
            void Collar(float y,float h,float radius,int color)=>
                g.Tube(V(0,y,2),V(0,y+h,2),radius,radius,color,24);
            Collar(6.35f,1.1f,9.13f,Cement);
            Collar(7.45f,.52f,8.8f,ochre);
            Collar(7.97f,.28f,8.1f,Gunmetal);
            Collar(8.25f,.07f,6.83f,Tar);
            Collar(8.32f,4.45f,3.51f,field);
            Collar(12.77f,.84f,3.57f,Enamel);
            g.Tube(V(0,13.61f,2),V(0,20.2f,2),3.52f,0,warning,16);
            for(int i=0;i<24;i++)
            {
                var p=V(0,8,2)+Dir(i*Turn/24)*7.55f;
                g.Tube(p,p+Up*.49f,.13f,.13f,i%3==0?warning:Enamel,6);
            }
            for(int s=-1;s<=1;s+=2)
            {
                float x=11.5f*s;
                Box(x,7.11f,2,7,1.75f,14,field);
                for(int k=-3;k<=3;k++) Box(x,8,2+k*2,7.27f,.4f,.44f,SteelBlue);
                for(int k=-1;k<=1;k+=2)
                {
                    Box(x,6.33f,2+k*6.7f,11,.45f,.45f,SteelBlue);
                    Strut(V(x,7.4f,2+k*4),V(19*s,7.4f,2+k*4),.31f,ochre);
                    Box(19*s,6.91f,2+k*4,1.56f,1.92f,2,Gunmetal);
                }
            }
            BeaconMast(19,12,6,13);
            BeaconMast(-18,-12,6,8);
            Clue(18,6,Safety);
            Station(-17,13,Instrument);
        }
    }
}

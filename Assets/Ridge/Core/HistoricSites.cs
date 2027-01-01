using System.Numerics;
using static System.MathF;
using static Ridge.M;

namespace Ridge
{
    internal sealed partial class MonumentPlan
    {
        const int HOak = 0x563a2b, HCedar = 0x996142, HChar = 0x352c30, HPewter = 0x435158;
        const int HLime = 0xc6bda3, HSlate = 0x364050, HGilt = 0xd29749, HLamp = 0xffcc74;
        const int HAshlar = 0x767076, HPool = 0x315560, HReed = 0x878344, HRed = 0x98362e;

        void Historic(int kind)
        {
            switch (kind)
            {
                case 6: MillPond(); break;
                case 7: Sanctuary(false); break;
                case 8: Sanctuary(true); break;
                case 9: Churchyard(); break;
                case 10: Fireground(); break;
            }
        }

        void HistoricBeam(Vector3 a, Vector3 b, int color, float radius = .12f) =>
            g.Tube(a, b, radius, radius, color, 4);

        // A single watertight triangular prism over the lintels. The soffit
        // closes the attic from below and the overhanging sheets have fascias.
        void HistoricRoof(float x, float z, float w, float d, float y, float rise, int wall, int roof)
        {
            Canopy(x,z,w,d,y);
            float front = z - d/2, back = z + d/2, eave = x - w/2;
            var peak = V(x,y+rise,front);
            var run = V(0,0,d);
            var left = V(eave,y,front);
            var right = V(x+w/2,y,front);
            g.Tri(left,peak,right,wall);
            g.Tri(right+run,peak+run,left+run,wall);
            g.Quad(left,right,right+run,left+run,Geo.Tint(wall,.68f));
            for (int side = -1; side <= 1; side += 2)
            {
                var a = peak - V(0,0,.41f);
                var b = a + V(side*w/2, -rise, 0) * (1+.8f/w);
                var c = b + run + V(0,0,.82f);
                var e = a + run + V(0,0,.82f);
                var skin = Up*.19f;
                g.Quad(a,b,c,e,roof);
                g.Quad(e+skin,c+skin,b+skin,a+skin,roof);
                g.Quad(b,b+skin,c+skin,c,Geo.Tint(roof,.75f));
                g.Quad(a,a+skin,b+skin,b,wall);
                g.Quad(c,c+skin,e+skin,e,wall);
                for (float dz = 0; dz <= d+.81f; dz += 2)
                {
                    var rib = V(0,.2f,dz);
                    HistoricBeam(a+rib,b+rib,Geo.Tint(roof,1.27f),.055f);
                }
            }
            Box(x,y+rise+.18f,z,.28f,.24f,d+.9f,Geo.Tint(roof,1.25f));
            Box(x,y-.06f,z,w+.01f,.18f,d+.01f,Geo.Tint(wall,.65f));
        }

        void HistoricEntry(float x, float z, float w, float h, int wall, int trim)
        {
            const float entry = 3.2f;
            for (int side = -1; side <= 1; side += 2)
            {
                Solid(x+side*(w+entry)/4,z,(w-entry)/2,.38f,h,wall);
                Box(x+side*1.64f,1.61f,z,.22f,3.24f,.53f,trim);
            }
            Solid(x,z,entry,.38f,h-3.05f,wall,3.05f);
            Box(x,3.1f,z,3.68f,.22f,.6f,trim);
            Box(x,3.48f,z-.27f,.28f,.44f,.24f,HLamp);
            Box(x,3.72f,z-.27f,.41f,.09f,.35f,HChar);
        }

        void BelfryCross(float x, float y, float z, float size)
        {
            Box(x,y+size*.5f,z,size*.12f,size,size*.12f,HGilt);
            Box(x,y+size*.68f,z,size*.67f,size*.12f,size*.13f,HGilt);
        }

        void ArchiveShelf(float x, float z, int ink)
        {
            Solid(x,z,2,.65f,2.25f,HOak);
            for (int row = 0; row < 3; row++)
            {
                Box(x,.54f+row*.66f,z-.34f,1.75f,.53f,.06f,HChar);
                for (int i = 0; i < 6; i++)
                {
                    float h = .32f+(i+row)%3*.071f;
                    Box(x-.7f+.23f*i,.28f+h/2+row*.66f,z-.395f,.19f,h,.17f,
                        (i+row)%3==0 ? ink : i%2==0 ? HCedar : HGilt);
                }
            }
        }

        // Shallow standing water with broken reflections and timber paths.
        void MillWater()
        {
            Floor(0,0,30,30,HPool);
            // Rushes along the margins, shingle bars across the other banks.
            for (int side=-1; side<=1; side+=2)
                for (int i=-8; i<=8; i++)
                {
                    if (Abs(i)<2) continue;
                    var p = V(i*1.73f,-.11f,side*(15+.34f*Sin(i*2)));
                    g.Ball(p,1.47f,.39f,1.02f,i%3==0?0x4e614d:0x605c52,6,3,.43f);
                }
            for (int i = 0; i < 38; i++)
            {
                float x = 13.5f*Sin(i*2.1f), z = 14*Cos(i*5.7f);
                Box(x,.055f,z,.54f+(i%4)*.28f,.019f,.054f,i%2==0?0x528785:0x477579);
            }
            for (int bank = -1; bank <= 1; bank += 2)
                for (int i = 0; i < 9; i++)
                {
                    var p = V(bank*(14.82f+.45f*Sin(i*4)),0,-13.6f+3.4f*i);
                    g.Ball(p,.93f,.25f,.97f,0x4f5647,5,3,.27f);
                    for (int stem = -1; stem <= 1; stem++)
                    {
                        var q = p+V(.18f*stem,.78f+.13f*stem,.21f*stem);
                        g.Tube(p,q,.054f,.024f,HReed,3);
                        if (stem==0) g.Tube(q,q+Up*.24f,.064f,.055f,HOak,4);
                    }
                }
        }

        void Planks(float x, float z, float w, float length, bool across = false)
        {
            int count = (int)Ceiling(length/.56f);
            for (int i = 0; i < count; i++)
            {
                float off = length*((i+.5f)/count-.5f), board = length/count-.018f;
                Box(x+(across?off:0),.078f,z+(across?0:off),across?board:w,.07f,across?w:board,
                    i%4==0?0x85624c:0x987660);
            }
        }

        void MillPond()
        {
            MillWater();
            Planks(0,0,3.2f,34);
            for (int j = -1; j <= 1; j += 2)
            {
                Planks(j*5.9f,-14,2.5f,8.6f,true);
                Planks(j*5.9f,3.6f,2.5f,8.6f,true);
                Planks(j*9,-11.5f,2.4f,2.5f);
                Planks(j*9,5.65f,2.4f,1.6f);
                for (int i = 0; i < 6; i++)
                {
                    float z = -11+i*4.5f;
                    Solid(j*1.6f,z,.21f,.21f,1.04f,HOak);
                    Box(j*1.6f,.88f,z,.24f,.16f,.24f,0xbb9d7a);
                }
            }
            void Cottage(float x, float z, float h, int siding, int tin)
            {
                HistoricEntry(x,z-3.55f,8,h,siding,HOak);
                Solid(x,z+3.55f,8,.38f,h,siding);
                HistoricRoof(x,z,8,7.48f,h,2.35f,siding,tin);
                Box(x,h+.95f,z-3.79f,1.52f,1,.11f,HOak);
                for (int i = 0; i < 5; i++) Box(x,h+.63f+.16f*i,z-3.86f,1.38f,.065f,.1f,HCedar);
                for (int side = -1; side <= 1; side += 2)
                {
                    float edge = x+3.84f*side, pane = x+2.76f*side;
                    Solid(edge,z,.32f,7.1f,h,siding);
                    Box(edge,h/2,z-3.55f,.43f,h,.47f,HOak);
                    Box(edge,h/2,z+3.55f,.43f,h,.47f,HOak);
                    Box(edge,.44f,z,.4f,.83f,7.12f,0x485558);
                    Box(pane,1.95f,z-3.55f,1.48f,1.6f,.45f,HChar);
                    Box(pane,1.95f,z-3.55f,1.21f,1.35f,.48f,x*z<0?0x578687:HLamp);
                    Box(pane,1.95f,z-3.55f,.11f,1.36f,.5f,HOak);
                    Box(pane,1.95f,z-3.55f,1.24f,.1f,.5f,HOak);
                    Box(edge,.85f,z,.48f,.1f,7.42f,0xbaad86);
                    Box(edge,h-.2f,z,.44f,.22f,7.39f,HOak);
                    Box(edge,2.6f,z,.41f,1.47f,2.52f,HOak);
                    Box(edge,2.6f,z,.45f,1.19f,2.22f,x>0?0x46757c:HLamp);
                    Box(edge,2.6f,z,.49f,1.19f,.1f,HOak);
                    Box(edge,2.6f,z,.49f,.1f,2.22f,HOak);
                }
                Solid(x+2.9f,z+2.43f,1.11f,1.21f,h+2.2f,0x653f35);
                Box(x+2.9f,h+2.2f,z+2.43f,1.29f,.26f,1.4f,HChar);
                Box(x,h-.2f,z-3.74f,7.8f,.21f,.2f,HOak);
                Box(x,h-.2f,z+3.74f,7.8f,.21f,.2f,HOak);
                Solid(x-3.04f,z,1.21f,2.7f,.66f,HOak);
                Box(x-3.04f,.7f,z,1.23f,.19f,2.74f,0xb39066);
                Box(x-3.04f,.87f,z+.88f,.94f,.19f,.55f,HLime);
            }
            Cottage(-9,-6.7f,4.3f,0x7b5942,0x874235);
            Cottage(9,-6.7f,4,0x537672,HSlate);
            Cottage(-9,10,4.1f,0x926244,0x53635e);
            Cottage(9,10,5.6f,0x90684b,0x79392a);
            // Riveted pressure vessel and intake main identify the pump house.
            var tank = V(-9,6.88f,-6.7f);
            Box(-9,6.87f,-6.7f,4.39f,.39f,4.41f,HPewter);
            for (int s=-1;s<=1;s+=2)
                for (int t=-1;t<=1;t+=2) Box(-9+s*1.81f,5.94f,-6.7f+t*1.8f,.29f,2.06f,.29f,HPewter);
            g.Tube(tank,tank+Up*3.57f,1.96f,1.96f,0x467675,12);
            g.Tube(tank+Up*3.51f,tank+Up*4.48f,2.19f,.21f,HPewter,12);
            for (int i=0; i<4; i++)
                g.Tube(tank+Up*(.34f+i),tank+Up*(.51f+i),1.99f,1.99f,HChar,12);
            Block(-4.53f,-6.7f,.56f,.56f,8.33f);
            g.Tube(V(-4.53f,0,-6.7f),V(-4.53f,8.34f,-6.7f),.26f,.26f,HPewter,8);
            g.Tube(V(-4.53f,8.11f,-6.7f),V(-7.23f,8.11f,-6.7f),.26f,.26f,HPewter,8);
            // Hand wheel on a short drive leading into the mill's tailrace.
            var axis = V(9,1.36f,12.58f);
            Solid(9,12.99f,.29f,1.15f,1.56f,HPewter);
            for (int i=0; i<8; i++)
            {
                Vector3 Rim(int j) => axis+V(Cos(j*Turn/8),Sin(j*Turn/8),0)*.59f;
                HistoricBeam(Rim(i),Rim(i+1),HRed,.089f);
                if(i%2==0) HistoricBeam(axis,Rim(i),HGilt,.061f);
            }
            // Intake wheel and crank on the mill's west wall.
            var hub = V(3.96f,2.3f,10);
            Block(4,10,1.6f,4.6f,4.6f);
            g.Tube(hub-Vector3.UnitX*.85f,hub+Vector3.UnitX*1.11f,.27f,.27f,HPewter,9);
            for (int i = 0; i < 12; i++)
            {
                Vector3 Spoke(int s) => V(0,Cos(Turn*s/12),Sin(Turn*s/12))*2.1f;
                var edge = hub+Spoke(i);
                HistoricBeam(hub,edge,HOak);
                HistoricBeam(edge,hub+Spoke(i+1),HOak,.18f);
                HistoricBeam(edge-Vector3.UnitX*.74f,edge+Vector3.UnitX*.74f,HCedar,.21f);
            }
            for (int i = 0; i < 3; i++)
            {
                var start = V(-6.35f,0,-5.7f+i*.76f);
                Block(start.X,start.Z,.55f,.55f,2.55f);
                g.Tube(start,start+Up*2.48f,.26f,.26f,HPewter,8);
                g.Tube(start+Up*1.9f,start+Up*2.11f,.31f,.31f,HGilt,8);
            }
            ArchiveShelf(-10,12.9f,0x377376);
            ArchiveShelf(8,-3.8f,HRed);
            Clue(-9,-6,0x50b3a2);
            Station(9,12,HGilt);
        }

        void Steeple(float x, float z, float y, bool bell)
        {
            const float span = 1.64f;
            int stone = bell ? HLime : HAshlar;
            Box(x,y,z,4.25f,.4f,4.25f,HSlate);
            for (int j = -1; j <= 1; j += 2)
                for (int k = -1; k <= 1; k += 2)
                {
                    float a = x+j*span, b = z+k*span;
                    Box(a,y+1.8f,b,.46f,3.59f,.46f,stone);
                    Box(a,y+3.25f,b,.66f,.35f,.66f,HLime);
                    if (!bell) g.Tube(V(a,y+3.73f,b),V(a,y+6.1f,b),.51f,.048f,HSlate,4);
                }
            if (bell)
            {
                Box(x,y+2.58f,z,3.5f,.26f,.23f,HOak);
                g.Tube(V(x,y+.91f,z),V(x,y+2.57f,z),.89f,.39f,0x916139,12);
                g.Tube(V(x,y+.76f,z),V(x,y+1.16f,z),1.07f,.79f,HGilt,12);
                g.Ball(V(x,y+.62f,z),.2f,.27f,.2f,HPewter);
            }
            else
            {
                for (int k = -2; k <= 2; k++)
                {
                    float a = x+k*.51f;
                    g.Tube(V(a,y+.13f,z),V(a,y+2.98f-Abs(k)*.58f,z),.19f,.19f,0x9d8880,7);
                }
            }
            Box(x,y+3.61f,z,4.27f,.42f,4.27f,HSlate);
            var tip = V(x,y+(bell?10:14),z);
            g.Tube(V(x,y+3.77f,z),tip,2.3f,.09f,0x365558,8);
            for (int i = 0; i < 4; i++)
                HistoricBeam(V(x,y+3.79f,z)+Dir(i*PI/2)*2.28f,tip,0x669181,.089f);
            BelfryCross(x,tip.Y-.12f,z,2.38f);
        }

        // Raised frame and radial glass on both sides of the entrance wall.
        void Rose(float y, float z, float radius)
        {
            var o = V(0,y,z);
            var half = Vector3.UnitZ*.27f;
            g.Tube(o-half,o+half,radius,radius,HSlate,16);
            for (int face = -1; face <= 1; face += 2)
            {
                var center = o+half*face*1.05f;
                for (int i = 0; i < 16; i++)
                {
                    Vector3 Rim(int j) => center+V(Sin(j*Turn/16),Cos(j*Turn/16),0)*radius;
                    var u = Rim(i);
                    var v = Rim(i+1);
                    var jewel = (u+v)*.5f;
                    g.Tri(center,u,v,i%2==0?0x9e3247:0x198397);
                    var lift = half*face*.049f;
                    g.Tri(Vector3.Lerp(center,u,.68f)+lift,Vector3.Lerp(center,v,.68f)+lift,jewel+lift,i%2==0?HLamp:0x79d4cc);
                    HistoricBeam(u,v,HLime,radius*.046f);
                    HistoricBeam(center,u,HGilt,radius*.019f);
                }
                g.Tube(center,center+half*face*.24f,radius*.29f,radius*.21f,HLamp,8);
            }
        }

        void Sanctuary(bool cathedral)
        {
            float edge = cathedral ? 8.5f : 6, eaves = cathedral ? 10 : 6;
            float front = cathedral ? -11 : -8, back = cathedral ? 14.5f : 12.5f;
            int stone = cathedral ? HAshlar : 0xc2bba6, trim = cathedral ? HLime : 0x51665e;
            float depth = back-front+.38f;
            if (cathedral)
            {
                Floor(0,1,31,32,0x544c4f);
                Box(0,.062f,1,3.35f,.024f,26,0x7e2833);
                for (int side=-1; side<=1; side+=2) Box(side*1.48f,.081f,1,.065f,.022f,26,HGilt);
            }
            else
            {
                MillWater();
                Planks(0,-2.8f,2.7f,27.7f);
                Planks(6,3.55f,2.4f,9.27f,true);
            }
            HistoricRoof(0,(front+back)/2,edge*2+.38f,depth,eaves,cathedral?6.9f:4,stone,HSlate);
            HistoricEntry(0,front,edge*2+.38f,eaves,stone,trim);
            Solid(0,back,edge*2+.38f,.38f,eaves,stone);
            Rose(cathedral?7.51f:5.53f,front,cathedral?2.77f:1.63f);
            // Tracery follows the pitch on both ends of the nave. A second
            // pair of arches and iron-strapped doors frame the processional way.
            float ridge = cathedral ? 16.86f : 9.96f;
            for (int k=-1;k<=1;k+=2)
            {
                float wall = k<0?front-.34f:back+.34f;
                for(int j=-1;j<=1;j+=2)
                {
                    HistoricBeam(V(j*edge,eaves,wall),V(0,ridge,wall),trim,.18f);
                    Box(j*4.18f,eaves*.5f,wall,.33f,eaves,.36f,trim);
                    Solid(j*4.18f,wall,.68f,.67f,2.29f,trim);
                    Box(j*4.18f,2.36f,wall,.86f,.18f,.82f,HGilt);
                    Box(j*4.18f,2.84f,wall,.37f,.89f,.43f,HLamp);
                    Box(j*4.18f,3.34f,wall,.57f,.12f,.58f,HSlate);
                }
                for(int j=-3;j<=3;j++)
                {
                    float h=(ridge-eaves)*(1-Abs(j)*.191f)-.39f;
                    if (cathedral || Abs(j)>1) Box(j*edge*.191f,eaves+.21f+h/2,wall,.19f,h,.31f,trim);
                }
            }
            for(int side=-1;side<=1;side+=2)
            {
                float hinge=side*2.48f;
                Box(hinge,1.49f,front-.31f,1.48f,2.95f,.16f,HOak);
                for(int i=0;i<4;i++) Box(hinge+(i-1.5f)*.36f,1.49f,front-.42f,.33f,2.89f,.13f,HCedar);
                for(int i=0;i<3;i++) Box(hinge,.44f+i*1.05f,front-.51f,1.49f,.16f,.11f,HChar);
                HistoricBeam(V(side*1.69f,3.13f,front-.36f),V(0,cathedral?4.46f:3.83f,front-.36f),trim,.17f);
            }
            if (cathedral)
            {
                // Pedalboard console at the playable organ.
                Box(0,1.11f,12.27f,1.54f,.42f,.28f,HOak);
                for(int i=0;i<15;i++)
                {
                    Box((i-7)*.094f,1.03f,12,.084f,.069f,.31f,HLime);
                    if(i%7!=2 && i%7!=6) Box((i-6.5f)*.094f,1.09f,12.057f,.046f,.068f,.16f,HChar);
                }
            }
            else
            {
                var foot=V(0,0,10.86f);
                Block(0,10.86f,1.53f,1.12f,1.44f);
                g.Tube(foot,foot+Up*.88f,.54f,.29f,HLime,8);
                g.Tube(foot+Up*.86f,foot+Up*1.33f,.29f,.83f,HLime,8);
                g.Tube(foot+Up*1.31f,foot+Up*1.42f,.87f,.87f,HGilt,8);
                g.Tube(foot+Up*1.42f,foot+Up*1.44f,.73f,.73f,0x34888a,8);
            }
            if (!cathedral) Steeple(0,front+2.1f,eaves+4,true);
            for (int side=-1; side<=1; side+=2)
            {
                float x = side*edge;
                bool annex = cathedral || side>0;
                if (annex)
                {
                    float entry = cathedral ? 6.7f : 3.65f;
                    float start = entry-3.8f, end = back-.51f, z = (start+end)/2, length = end-start;
                    float center = x+side*3.48f;
                    Solid(x,(front+entry-1.6f)/2,.38f,entry-1.6f-front,eaves,stone);
                    Solid(x,(back+entry+1.6f)/2,.38f,back-entry-1.6f,eaves,stone);
                    Solid(x,entry,.38f,3.2f,eaves-3.3f,stone,3.3f);
                    Box(x,3.37f,entry,.55f,.25f,3.7f,trim);
                    Box(x-side*.28f,3.65f,entry,.26f,.43f,.29f,HLamp);
                    Solid(center,start,7,.38f,4.42f,stone);
                    Solid(center,end,7,.38f,4.42f,stone);
                    Solid(x+side*7,z,.38f,length,4.42f,stone);
                    HistoricRoof(center,z,7.38f,length+.38f,4.4f,2.19f,stone,HSlate);
                    for (int pier=-2;pier<=2;pier++)
                    {
                        float along=z+pier*(length-.61f)*.25f;
                        Box(x+side*7,2.2f,along,.67f,4.46f,.37f,trim);
                        Box(x+side*7,.44f,along,.85f,.92f,.55f,HSlate);
                    }
                    Box(x+side*7,3.97f,z,.48f,.36f,length,trim);
                    for (int i=-1;i<=1;i++)
                    {
                        Box(center+i*1.7f,2.42f,start,1.22f,2.55f,.42f,trim);
                        Box(center+i*1.7f,2.42f,start,1,2.25f,.46f,i==0?0xb94842:0x3d7b86);
                        Box(center+i*1.7f,2.42f,start,.09f,2.25f,.49f,HGilt);
                    }
                    ArchiveShelf(center+side*1.55f,end-.61f,0x59687a);
                    ArchiveShelf(center-side*1.55f,end-.61f,HRed);
                    if (cathedral && side>0) ArchiveShelf(center,entry+2.7f,0x658479);
                }
                else Solid(x,(front+back)/2,.38f,depth,eaves,stone);

                if (cathedral)
                {
                    float tower = side*7.35f;
                    Solid(tower,front-1.97f,3.72f,3.71f,14.87f,stone);
                    for (int i=0;i<4;i++) Box(tower,1.27f+i*4.4f,front-1.97f,3.94f,.28f,3.98f,trim);
                    for (int k=-1;k<=1;k+=2)
                    {
                        Box(tower+k*1.54f,7.4f,front-3.89f,.47f,14.9f,.51f,trim);
                        Box(tower+k*.47f,7.5f,front-3.87f,.44f,3.16f,.13f,HSlate);
                        Box(tower+k*.47f,11.58f,front-3.87f,.44f,2.74f,.13f,HSlate);
                    }
                    Steeple(tower,front-1.97f,14.85f,false);
                    // An arcade separates the outer aisles from the nave.
                    for (int i=0;i<5;i++)
                    {
                        float z = -8+i*4.57f;
                        float col = side*5.22f;
                        Block(col,z,1.28f,1.28f,9);
                        g.Tube(V(col,0,z),V(col,8.67f,z),.52f,.4f,0x928997,8);
                        Box(col,.32f,z,1.25f,.65f,1.25f,trim);
                        Box(col,8.68f,z,1.18f,.7f,1.18f,trim);
                        HistoricBeam(V(col,8.7f,z),V(col*.54f,9.58f,z),trim,.31f);
                        HistoricBeam(V(col*.54f,9.58f,z),V(0,9.84f,z),trim,.29f);
                        if (i>=4) continue;
                        HistoricBeam(V(col,8.67f,z),V(col,9.78f,z+2.285f),trim,.28f);
                        HistoricBeam(V(col,9.78f,z+2.285f),V(col,8.67f,z+4.57f),trim,.28f);
                    }
                }
                else
                {
                    for(int row=0; row<8; row++)
                    {
                        float h=.57f+.68f*row;
                        Box(x,h,front+3.6f,.41f,.067f,7.22f,trim);
                        if (side<0) Box(x,h,front+13.8f,.41f,.067f,13.16f,trim);
                    }
                }

                for (int b=0; b<(cathedral?3:2); b++)
                {
                    float z = front+2.24f+b*4.3f, top=cathedral?7.53f:4.1f;
                    int color = b%2==0 ? 0x428a98 : 0xb44946;
                    Box(x,(top+1.2f)*.5f,z,.47f,top-1.2f,2.19f,HSlate);
                    Box(x,(top+1.4f)*.5f,z,.5f,top-1.4f,1.87f,color);
                    Box(x,(top+1.4f)*.5f,z,.54f,top-1.4f,.12f,HGilt);
                    Box(x,top-.82f,z,.55f,.18f,2.03f,HGilt);
                    for (int f=-1;f<=1;f+=2)
                    {
                        float face = x+f*.26f;
                        var apex = V(face,top+1.31f,z);
                        var left = V(face,top,z-.94f);
                        var right = V(face,top,z+.94f);
                        g.Tri(apex,left,right,color);
                        HistoricBeam(apex,left,HSlate,.1f);
                        HistoricBeam(apex,right,HSlate,.1f);
                        HistoricBeam(apex,V(face,top,z),HGilt,.066f);
                    }
                    if (cathedral)
                    {
                        Solid(x+side*.74f,z-1.94f,1.5f,.73f,6.44f,stone);
                        Solid(x+side*1.91f,z-1.94f,.89f,.93f,3.76f,trim);
                        HistoricBeam(V(x,9.2f,z-1.94f),V(x+side*2,3.67f,z-1.94f),trim,.49f);
                    }
                }

                for (int i = 0; i < (cathedral?6:4); i++)
                {
                    float a = side*(cathedral?3.17f:3.14f), z = front+3.12f+i*2.41f;
                    if (!cathedral && i==3 && side>0) continue;
                    Solid(a,z,2.32f,.76f,.53f,HOak);
                    Solid(a,z-.31f,2.29f,.15f,.59f,HCedar,.53f);
                    Box(a,1.12f,z-.31f,2.36f,.074f,.21f,0xc3935e);
                }
                if (cathedral)
                {
                    for (int i=0;i<8;i++)
                    {
                        float pipe = side*(1.36f+.56f*i), h=8.79f-Sin(i*.5f)*2.27f;
                        var p=V(pipe,0,13.75f);
                        Block(pipe,13.75f,.55f,.55f,h);
                        g.Tube(p,p+Up*h,.26f,.26f,0x9f9182,8);
                        g.Tube(p+Up*(h-.22f),p+Up*h,.29f,.29f,HGilt,8);
                        Box(pipe,2.24f,13.48f,.29f,.25f,.065f,HChar);
                    }
                }
                else
                {
                    for(int i=0;i<4;i++)
                    {
                        float a = side*(8.5f+1.75f*i), z = -7.8f-.88f*i;
                        Solid(a,z,.27f,.27f,1.37f,HOak);
                        Box(a,1.06f,z,.89f,.17f,.21f,HOak);
                    }
                }
            }
            BelfryCross(0,cathedral?4:2.7f,back-.37f,cathedral?4.42f:3.1f);
            var wheel = V(0,eaves-2.2f,0);
            HistoricBeam(wheel,wheel+Up*2.21f,HPewter,.063f);
            for (int i=0; i<10; i++)
            {
                var p=wheel+Dir(i*Turn/10)*1.34f;
                HistoricBeam(p,wheel+Dir((i+1)*Turn/10)*1.34f,HGilt,.12f);
                Box(p.X,p.Y+.24f,p.Z,.17f,.48f,.17f,HLamp);
                if (i%2==0) HistoricBeam(p,wheel+Up,HPewter,.047f);
            }
            if (cathedral) { Clue(-11.5f,10,0x62b2b3); Station(0,12,HGilt); }
            else { Clue(10,6,0x62b2b3); Station(0,10,HGilt); }
        }

        void Churchyard()
        {
            Floor(0,-4,4.43f,27,0x746961);
            for (int i = 0; i < 14; i++)
                Box(.12f*Sin(i*2),.057f,-16.5f+1.88f*i,4.05f,.061f,1.73f,0x867d73);
            // Funeral gate and continuous masonry plinth. The vertical rails
            // share collision with the wall, leaving a full-width procession lane.
            for (int s = -1; s <= 1; s+=2)
            {
                float x = s*2.54f;
                Solid(x,-16,1.28f,1.28f,4.7f,HAshlar);
                Box(x,4.65f,-16,1.57f,.33f,1.57f,HLime);
                g.Tube(V(x,4.79f,-16),V(x,6.91f,-16),.88f,.13f,HSlate,4);
                Box(x,2.37f,-16.71f,.61f,.96f,.16f,HSlate);
                Box(x,2.37f,-16.84f,.34f,.61f,.16f,HLamp);
                HistoricBeam(V(x,3.22f,-16),V(0,5.05f,-16),HPewter,.2f);
                for(int i=1; i<7; i++)
                {
                    float a = i*.34f, h = a*.64f+.5f;
                    Box(s*a,5.44f-h*.5f,-16,.08f,h,.08f,HPewter);
                }
                Solid(9.5f*s,-16,13.8f,.44f,.76f,HAshlar);
                Block(9.5f*s,-16,13.8f,.36f,1.86f);
                Box(9.5f*s,1.52f,-16,13.8f,.13f,.17f,HPewter);
                for(int i=0; i<25; i++)
                {
                    var foot=V(s*(3.22f+i*.54f),.7f,-16);
                    var spear=foot+Up*(i%3==0?1.37f:1.13f);
                    HistoricBeam(foot,spear,HPewter,.068f);
                    g.Tube(spear,spear+Up*.23f,.131f,0,HPewter,4);
                }
                Solid(s*16.45f,0,.54f,32.63f,1.6f,HAshlar);
                Box(s*16.45f,1.61f,0,.73f,.15f,32.72f,HLime);
                for (int i = -3; i <= 3; i++)
                {
                    Solid(s*16.45f,i*5.33f,.86f,.88f,2.26f,HAshlar);
                    Box(s*16.45f,2.3f,i*5.33f,1.03f,.2f,1.1f,HLime);
                }
            }
            Box(0,5.4f,-16,5.24f,.13f,.17f,HPewter);
            BelfryCross(0,5.42f,-16,1.6f);
            Solid(0,16.11f,32.84f,.52f,1.65f,HAshlar);
            Box(0,1.67f,16.11f,32.9f,.13f,.71f,HLime);
            // A small roofed sexton's lodge by the gate, open to the path.
            Floor(-11,-10.6f,7.35f,6,0x54483d);
            HistoricRoof(-11,-10.6f,7.35f,6,3.65f,1.98f,HOak,0x376254);
            Solid(-11,-7.75f,7.35f,.32f,3.65f,HCedar);
            Solid(-14.5f,-10.6f,.36f,6,3.65f,HCedar);
            Solid(-7.5f,-13.43f,.36f,.36f,3.65f,HOak);
            ArchiveShelf(-13.2f,-8.33f,0x784627);
            Clue(-11,-9,0x7bc1ad);
            for (int side=-1;side<=1;side+=2)
            {
                for (int i=0;i<4;i++)
                    for(int row=-2;row<=5;row++)
                    {
                        if ((row<0 && side<0 && i>=1) || (row>=4 && i<2)) continue;
                        float x = side*(4.3f+i*3.18f), z = row*3.54f-4.67f;
                        int index = i+row+3+(side>0?1:0);
                        int rock = index%2==0?0x827e77:0x676467;
                        if(index%5==0)
                        {
                            Solid(x,z,.22f,.2f,1.63f,HOak);
                            Box(x,1.19f,z,1.08f,.21f,.19f,HOak);
                            Box(x,.87f,z-.11f,.49f,.29f,.071f,HLime);
                        }
                        else
                        {
                            Solid(x,z,1.2f,.55f,.28f,rock);
                            Solid(x,z,.86f,.29f,1.14f,rock,.28f);
                            Box(x,.98f,z-.17f,.21f,.17f,.045f,0x504d4a);
                            Box(x,.7f,z-.17f,.61f,.067f,.045f,0x504d4a);
                            if (index%3==0) g.Tube(V(x,1.24f,z-.15f),V(x,1.24f,z+.15f),.44f,.44f,rock,8);
                            else Box(x,1.44f,z,.99f,.15f,.44f,HLime);
                        }
                        Box(x,.054f,z-1.32f,1.24f,.13f,2.06f,index%3==0?0x5a603e:0x59463c);
                        if(index%4==0)
                        {
                            Box(x+.24f,.21f,z-.52f,.17f,.37f,.17f,HChar);
                            g.Ball(V(x+.24f,.47f,z-.52f),.24f,.22f,.24f,HRed,5,3,.4f);
                        }
                    }
            }

            // Family vault with fluted portico, sealed niches and stone urns.
            Floor(0,10.5f,9.94f,9.96f,0x645c65);
            HistoricEntry(0,7.92f,9.82f,4.46f,HAshlar,HLime);
            HistoricRoof(0,10.5f,9.91f,10,4.46f,2.76f,HLime,HSlate);
            Solid(0,15.26f,9.82f,.46f,4.46f,HAshlar);
            Box(0,4.35f,5.54f,10.25f,.33f,.43f,HLime);
            Box(0,5.42f,5.41f,2.08f,.79f,.23f,HSlate);
            for (int i=0;i<7;i++)
                Box((i-3)*.237f,5.42f,5.28f,.098f,i%2==0?.38f:.26f,.044f,HGilt);
            // The brass tags from the empty niches were left on the slab.
            Solid(0,14.32f,3.17f,1.16f,.76f,HAshlar);
            Box(0,.78f,14.32f,3.36f,.2f,1.25f,HLime);
            for(int i=0;i<9;i++)
            {
                Box((i-4)*.24f,.907f,14.18f+.27f*Sin(i*3.7f),.17f,.07f,.27f,HGilt);
                float h=.31f+.114f*(i%3);
                Box((i-4)*.33f,.88f+h*.5f,14.66f,.15f,h,.15f,0xc2a271);
                g.Tube(V((i-4)*.33f,.87f+h,14.66f),V((i-4)*.33f,1.09f+h,14.66f),.084f,0,HLamp,5);
            }
            for (int s=-1;s<=1;s+=2)
            {
                Solid(4.66f*s,11.54f,.52f,7.17f,4.46f,HAshlar);
                for (int i=0;i<2;i++)
                {
                    float x = s*(2.49f+1.79f*i);
                    Block(x,5.99f,1,1,4.42f);
                    g.Tube(V(x,0,5.99f),V(x,4.36f,5.99f),.44f,.34f,HLime,8);
                    Box(x,.28f,5.99f,1.06f,.59f,1.06f,0x89817a);
                    Box(x,4,5.99f,1.02f,.31f,1.02f,0x89817a);
                }
                for (int row=0;row<3;row++)
                    for (int i=0; i<4;i++)
                    {
                        float y = 1.11f+row*.96f, z=9.24f+1.53f*i;
                        Box(4.37f*s,y,z,.15f,.82f,1.37f,HSlate);
                        Box(4.28f*s,y,z,.09f,.29f,.5f,HGilt);
                    }
                var p = V(2.69f*s,0,13.8f);
                Block(p.X,p.Z,1.12f,1.12f,2.08f);
                Box(p.X,.57f,p.Z,1.03f,1.19f,1.03f,HLime);
                g.Tube(p+Up*1.14f,p+Up*1.76f,.28f,.6f,0x53817a,8);
                g.Tube(p+Up*1.76f,p+Up*2.07f,.6f,.12f,0x457371,8);
            }
            BelfryCross(0,7.28f,5.63f,2.06f);
            Station(0,12,HGilt);
        }

        void Fireground()
        {
            Floor(0,-.5f,6.33f,34,0x71655a);
            for (int side=-1;side<=1;side+=2)
                Box(side*1.13f,.044f,-.5f,.33f,.039f,33.81f,0x574f4b);
            // The dead phone line leads out of the valley past the transmitter.
            for (int i=0;i<3;i++)
            {
                float z = -14.91f+i*13.85f;
                Solid(-3.48f,z,.31f,.31f,7.39f,HChar);
                Box(-3.48f,6.89f,z,2.31f,.19f,.22f,HOak);
                for(int wire=-1;wire<=1;wire+=2)
                {
                    float x=-3.48f+wire*.91f;
                    Box(x,7.13f,z,.18f,.39f,.18f,0x61897f);
                    if (i==2) continue;
                    Vector3 Knot(int j) => V(x,7.21f-1.42f*Sin(PI*j/6),z+13.85f*j/6);
                    for(int k=0;k<6;k++) HistoricBeam(Knot(k),Knot(k+1),HChar,.042f);
                }
            }

            // Salvaged radio room in the last house that still has a roof.
            Floor(-9,9.86f,10.39f,10.9f,0x6b5241);
            HistoricEntry(-9,4.75f,10,4.57f,0x854939,HChar);
            HistoricRoof(-9,9.84f,10.09f,10.56f,4.54f,2.69f,0x864637,0x484143);
            Solid(-9,14.93f,10,.38f,4.57f,0x94533c);
            for (int side=-1;side<=1;side+=2)
            {
                float x = -9+side*4.81f;
                Solid(x,9.8f,.39f,10.17f,4.57f,0x844536);
                Box(-9+side*3.31f,2.17f,4.52f,2.19f,1.76f,.13f,HChar);
                for(int i=0;i<6;i++) Box(-9+side*3.31f,1.54f+i*.26f,4.41f,2.13f,.14f,.22f,HPewter);
                Box(-9+side*3.31f,1.16f,4.41f,2.36f,.21f,.38f,0x97857a);
                Box(x,.55f,9.8f,.46f,1.12f,10.2f,HChar);
                Box(x,4.22f,9.8f,.46f,.23f,10.2f,HCedar);
                for (int row=0;row<3;row++)
                {
                    float z=6.95f+row*2.86f;
                    Box(x,2.65f,z,.46f,2.23f,1.78f,HOak);
                    Box(x,2.65f,z,.5f,2,1.52f,row==0?HLamp:0x544f55);
                    HistoricBeam(V(x-.31f,1.84f,z-.8f),V(x-.31f,3.25f,z+.8f),HCedar,.17f);
                    HistoricBeam(V(x+.31f,2.11f,z+.8f),V(x+.31f,3.28f,z-.8f),HCedar,.14f);
                }
                ArchiveShelf(-9+side*3.23f,14.3f,0x76524a);
                // Vacuum tubes and two dials on the receiver rack.
                float rack = -9+side*1.25f;
                Solid(rack,11.38f,.91f,.66f,1.65f,HPewter);
                Box(rack,1.22f,11.04f,.74f,.35f,.11f,HChar);
                Box(rack,1.22f,10.97f,.51f,.16f,.08f,HLamp);
                for (int i=-1;i<=1;i++)
                {
                    var basePt=V(rack+i*.21f,1.65f,11.38f);
                    g.Tube(basePt,basePt+Up*.34f,.078f,.063f,0xff9a43,6);
                    Box(rack,.66f+i*.16f,11.03f,.73f,.07f,.094f,HChar);
                }
            }
            Station(-9,11,HGilt);
            // The bent aerial is visible above the fire line.
            var aerial = V(-10.5f,6.2f,9.86f);
            var bent = aerial + V(0,7,0);
            var tip = bent + V(2.7f,3.52f,0);
            HistoricBeam(aerial,bent,HPewter,.15f);
            HistoricBeam(bent,tip,HPewter,.13f);
            for (int side=-1;side<=1;side+=2)
                HistoricBeam(bent,V(-9+side*4.35f,5,9.86f),HPewter,.047f);
            for(int i=0;i<6;i++)
            {
                var arm=Vector3.UnitZ*(1.82f-i*.18f);
                var p=Vector3.Lerp(bent,tip,.11f+i*.17f);
                HistoricBeam(p-arm,p+arm,HPewter,.078f);
            }
            g.Ball(tip,.17f,.28f,.17f,HRed);

            // Broken-down walls step in whole courses; all roofless rooms
            // have deliberate open entries and different surviving furniture.
            void BurntHome(float x,float z,int brick,int variant)
            {
                Floor(x,z,9.2f,8.59f,0x433c3c);
                for (int j=0; j<7; j++)
                {
                    float h = .68f+.49f*((j*5+variant)%8);
                    float bx = x+(j-3)*1.26f;
                    Solid(bx,z+4.03f,1.26f,.48f,h,brick);
                    Box(bx,h,z+4.03f,1.29f,.22f,.51f,HChar);
                    Box(bx,h*.54f,z+3.78f,.84f,.16f,.067f,0xb97857);
                    Box(bx+.22f,h*.61f,z+4.29f,.63f,.16f,.063f,0xae7b60);
                }
                for (int side=-1;side<=1;side+=2)
                {
                    float edge=x+side*4.32f;
                    for (int i=0;i<6;i++)
                    {
                        float h=.55f+.38f*((i*3+variant+side)%8);
                        float a=z-3.42f+i*1.34f;
                        Solid(edge,a,.5f,1.34f,h,brick);
                        Box(edge,h,a,.58f,.12f,1.35f,HChar);
                        Box(edge+.26f,h*.54f,a,.041f,.17f,.66f,0xab6246);
                    }
                    Solid(x+side*3.12f,z-3.97f,2.21f,.36f,.8f,brick);
                    Solid(edge,z-3.96f,.38f,.44f,3.99f,HChar);
                    Solid(edge,z+3.85f,.38f,.44f,4.23f,HChar);
                    Box(edge,4.05f,z,.29f,.32f,8.6f,0x42312e);
                    HistoricBeam(V(edge,4.04f,z+3.85f),V(x,6.44f,z+3.85f),HChar,.2f);
                    HistoricBeam(V(edge,4.04f,z-3.74f),V(edge-side*1.81f,5.22f,z-3.74f),HChar,.18f);
                    for (int j=0;j<5;j++)
                    {
                        var stone=V(x+side*(2.7f+.34f*Sin(j)),.13f,z-4.62f-j*.33f);
                        g.Ball(stone,.56f,.21f,.44f,j%2==0?brick:HChar,5,3,.36f);
                    }
                }
                Solid(x-2.8f,z+2.91f,1.63f,1.78f,6.53f,brick);
                Box(x-2.8f,6.42f,z+2.91f,1.86f,.43f,1.96f,HChar);
                Box(x-2.8f,.8f,z+2,.99f,1.63f,.12f,0x211f23);
                Box(x-2.8f,1.74f,z+1.9f,1.68f,.23f,.44f,HChar);
            }
            BurntHome(10,-7,0x815043,1);
            BurntHome(-10,-7,0x64585a,2);
            BurntHome(10,9,0x785448,3);
            Clue(10,-7,0x74adb4);
            // A half-disassembled relay, colour-coded leads and tool board.
            Solid(10.32f,-3.92f,3.81f,1.21f,.91f,HOak);
            Box(10.32f,.93f,-3.92f,3.91f,.14f,1.26f,HCedar);
            Solid(10.32f,-3.43f,3.78f,.19f,1.41f,HPewter,.99f);
            for(int i=0;i<6;i++)
            {
                float x=9.08f+i*.5f;
                var left=V(x,1.22f,-3.57f);
                var right=V(x+.13f,2.16f,-3.57f);
                HistoricBeam(left,right,i%2==0?HGilt:HRed,.075f);
                HistoricBeam(right-Vector3.UnitX*.17f,right+Vector3.UnitX*.17f,HChar,.13f);
                Box(x,1.15f,-4.13f,.34f,.3f,.43f,HChar);
                Box(x,1.17f,-4.36f,.22f,.16f,.065f,i%2==0?HGilt:0x74adb4);
            }
            for(int i=0;i<3;i++)
            {
                var p=V(12.39f,0,-7.08f+i*.88f);
                Block(p.X,p.Z,.75f,.75f,1.16f);
                g.Tube(p,p+Up*1.16f,.39f,.39f,HRed,8);
                g.Tube(p+Up*.37f,p+Up*.61f,.41f,.41f,HLime,8);
            }
            ArchiveShelf(-8,-3.71f,0x31475f);
            for (int side=-1; side<=1; side+=2)
            {
                float x=10+side*1.96f;
                Solid(x,8.97f,1.71f,2.74f,.66f,HChar);
                Box(x,.72f,8.97f,1.74f,.32f,2.78f,0x837458);
                Box(x,.98f,9.8f,1.4f,.24f,.67f,0x998f72);
            }
            // Rusted evacuation truck parked across the side street.
            Solid(-8,.16f,6.9f,2.43f,1.37f,0x635044);
            Box(-6.29f,1.95f,.16f,1.97f,1.34f,2.31f,0x7a3e2a);
            Block(-6.29f,.16f,1.97f,2.31f,1.37f,1.37f);
            Box(-6.29f,2.04f,.16f,2.03f,.84f,2.37f,0x343e45);
            Box(-6.29f,2.63f,.16f,2.21f,.21f,2.54f,0x954f34);
            for(int side=-1;side<=1;side+=2)
            {
                float z=.16f+side*1.17f;
                Box(-9.57f,1.66f,z,3.72f,.63f,.13f,0x713c32);
                Box(-4.53f,1.11f,.16f+side*.79f,.13f,.23f,.36f,HLime);
                for(int q=-1;q<=1;q+=2)
                {
                    var p=V(-8+q*2.26f,.65f,z);
                    g.Tube(p-Vector3.UnitZ*.24f,p+Vector3.UnitZ*.24f,.65f,.65f,HChar,9);
                    g.Tube(p-Vector3.UnitZ*.27f,p+Vector3.UnitZ*.27f,.3f,.3f,0x80634b,9);
                    Box(-6.29f+.86f*q,2,z,.18f,1.2f,.17f,0x7d3f2a);
                }
            }
        }
    }
}

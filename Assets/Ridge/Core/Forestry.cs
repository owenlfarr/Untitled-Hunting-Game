using System;
using System.Numerics;
using static System.MathF;
using static Ridge.M;
using static Ridge.Geo;
namespace Ridge
{
    public static partial class Art
    {
        // The middle distance needs a readable crown and trunk, not the
        // individual root caps, branch joints and leaf clusters of a close tree.
        public static Geo Canopy(Node kind,int seed,int season)
        {
            var g=new Geo();
            bool pine=kind==Node.Pine,birch=kind==Node.Birch;
            float h=(pine?13:birch?9:10)*(.83f+.31f*Rand(0,seed,45473));
            int c=pine ? 0x294c3d : season==2 ? 0x777969 :
                season==1 ? (birch?0xc48a34:0xa94f23) : birch ? 0x829740 : 0x496740;
            c=Tint(c,.78f+.41f*Rand(1,seed,45473));
            g.Tube(-Up*1.4f,Up*(h*.74f),birch?.18f:.3f,.052f,birch?0xb4ad8e:0x4a3628,4,false);
            if(pine)
                for(int j=0;j<3;j++)
                    g.Tube(Up*(h*(.22f+.225f*j)),Up*(h*(.67f+.21f*j)),h*(.198f-.046f*j),.02f,Tint(c,.72f+.19f*j),5,false);
            else
            {
                float radius=birch ? 2.3f : 3.55f;
                g.Ball(Up*(h*.68f),radius,h*.31f,radius*.9f,c,5,3,.29f);
                g.Ball(Up*h*.87f+Dir(seed)*.76f,radius*.78f,h*.21f,radius*.66f,Tint(c,1.12f),4,2,.22f);
            }
            return g;
        }
        public static Geo Outline(Node kind)
        {
            var g=new Geo();
            if(kind==Node.Relay)
            {
                for(int i=0;i<3;i++)
                {
                    var axis=Dir(i*Turn/3);
                    for(int n=0;n<6;n++)
                    {
                        Vector3 Point(int j) => V(0,j*4.55f,1)+axis*(1.85f-.26f*j);
                        g.Tube(Point(n)-(n==0 ? Up*3 : Vector3.Zero),Point(n+1),.18f,.14f,n%2==0?Rust:Bone,3,false);
                    }
                }
                g.Tube(V(0,27,1),V(0,31,1),.22f,.11f,Iron,4,false);
                g.Tube(V(0,18,1),V(-1.3f,18.5f,1),.24f,1.12f,Cloth,6);
            }
            else if(kind==Node.Dispatch)
            {
                g.Box(V(0,.42f,1),3.3f,2.6f,1.56f,Pine);
                g.Tube(V(1,0,1),V(1,6,1),.2f,.14f,Iron,4,false);
                g.Tube(V(1,4,1),V(1,5.5f,0),.13f,1.4f,Cloth,6);
            }
            else
            {
                bool water=kind==Node.Waterworks;
                var basePoint=water ? Vector3.UnitZ : Vector3.Zero;
                for(int j=0;j<4;j++)
                {
                    var d=Dir(j*PI/2+PI/4);
                    g.Tube(basePoint+d*(water?1.6f:2.4f)-Up*2,basePoint+d*(water?1.2f:1.9f)+Up*6.4f,.25f,.13f,Bark,4,false);
                }
                if(water)
                {
                    g.Tube(basePoint+Up*5,basePoint+Up*8,1.62f,1.62f,0x647d76,7);
                    g.Tube(basePoint+Up*8,basePoint+Up*9,1.78f,.02f,Rust,7);
                }
                else
                {
                    g.Box(Up*4.2f,3.4f,.38f,3.4f,Honey);
                    g.Box(Up*6.39f,3.73f,.36f,3.73f,Rust);
                }
            }
            return g;
        }
        public static Geo Plant(Node k, int seed, bool lod, int season)
        {
            var g = new Geo();
            int n = 0;
            float R() => Rand(n++, seed, 45473);
            if (k <= Node.Birch)
            {
                bool pine = k == Node.Pine, birch = k == Node.Birch;
                int bark = birch ? 0xb4ad8e : pine ? 0x493428 : 0x534034;
                float high = (pine ? 13 : birch ? 9 : 10) * (.83f + R() * .31f);
                int leaf = pine ? 0x294c3d : season == 2 ? 0x757365 : season == 1 ? (birch ? 0xcb892d : seed % 2 == 0 ? 0xa34225 : 0xba6b2d) : birch ? 0x7a913e : 0x486440;
                leaf = Tint(leaf, .78f + R() * .41f);
                if(!lod) g.Tube(V(0,-1.12f,0),V(0,.21f,0),birch?.38f:.57f,birch?.169f:.29f,bark,8);
                g.Tube(V(0, -.55f, 0), V(.08f, high, 0), birch ? .155f : .275f, .034f, bark, lod ? 4 : 7, false);
                if (!lod)
                    for (int j = 0; j < 8; j++)
                    {
                        var dir = Dir(Turn * R());
                        g.Tube(V(0, .84f * R(), 0), dir * (.52f + R() * .5f) - Up * .32f, .16f, .051f, bark, 4, false);
                        if (birch)
                            g.Tube(Up * (j * .67f + .35f), Up * (j * .67f + .409f), .17f - j * .009f, .16f - j * .009f, Iron, 5, false);
                    }
                if (pine)
                {
                    int layers = lod ? 4 : 8;
                    for (int j = 0; j < layers; j++)
                    {
                        float u = j / (float)layers, y = high * (.21f + u * .73f), width = high * (.189f - .145f * u);
                        int c = Tint(leaf, .64f + .56f * u);
                        int a = lod ? 6 : 11;
                        var top = Up * (y + high * (lod ? .32f : .202f));
                        if (j == layers - 1)
                            top = Up * (high * 1.083f);
                        // One connected skirt per bough, with the seam closed at the first vertex.
                        float phase=j*.43f;
                        var first=Dir(phase)*width + Up*y;
                        var prev=first;
                        var shoulder=Vector3.Lerp(first,top,.48f);
                        for(int q=1;q<=a;q++)
                        {
                            var v=q==a ? first : Dir(phase+q*Turn/a)*width*(.85f+.18f*R())+Up*(y-.19f*R());
                            int face=Tint(c,.88f+R()*.18f);
                            if(lod) g.Tri(prev,v,top,face);
                            else
                            {
                                var next=Vector3.Lerp(v,top,.48f);
                                g.Quad(prev,v,next,shoulder,face);
                                g.Tri(shoulder,next,top,Tint(face,1.07f));
                                shoulder=next;
                            }
                            g.Tri(v,prev,Up*(y+.19f),Tint(c,.65f));
                            prev=v;
                        }
                    }
                    if (!lod)
                        for (int i = 0; i < 8; i++)
                        {
                            var start = Up * (1.6f + R() * 2.9f);
                            var end = start + Dir(R() * Turn) * (.46f + R()) - Up * .31f;
                            g.Tube(start, end, .041f, .009f, bark, 4, false);
                        }
                }
                else
                {
                    int count = lod ? 3 : 7;
                    for (int j = 0; j < count; j++)
                    {
                        float u = j / (float)count;
                        var dir = Dir(2.4f * j + seed);
                        var root = Up * (high * (.26f + .46f * u));
                        var joint = root + dir * 1.25f + Up * 1.2f;
                        var tip = Up * (high * (.55f + .41f * u)) + dir * (j == count - 1 ? 0 : (1 - u * .53f) * (birch ? 1.85f : 2.78f));
                        g.Tube(root, joint, .115f, .083f, bark, lod ? 3 : 5, false);
                        g.Tube(joint, tip, .084f, .032f, bark, 4, false);
                        var c = Tint(leaf, .85f + .31f * u);
                        if (season != 2 || birch)
                        {
                            g.Ball(tip, birch ? 1.66f : 2.58f, 1.78f, birch ? 1.61f : 2.22f, c, lod ? 5 : 8, lod ? 3 : 4, .61f);
                            if (!lod)
                                for (int i = 0; i < 4; i++)
                                {
                                    var q = tip + Dir(i * 2.39f) * 1.65f - Up * .61f;
                                    g.Ball(q, 1.19f, 1.04f, 1.18f, Tint(c, .84f + R() * .26f), 5, 2, .43f);
                                }
                        }
                        else
                            g.Tube(tip, tip + dir * .72f + Up * 1.36f, .05f, 0, bark, 4);
                    }
                }
            }
            else if (k == Node.Rock)
            {
                g.Ball(V(0, .17f, 0), .58f, .45f, .52f, 0x737366, 7, 4, .42f);
                g.Ball(V(.36f, .07f, .3f), .28f, .25f, .24f, 0x858271, 6, 3, .5f);
            }
            else if (k == Node.Berry || k == Node.Fiber)
            {
                for (int i = 0; i < 12; i++)
                {
                    var a = Dir(2.39f * i);
                    var tip = a * (.19f + .46f * R()) + Up * (.32f + .31f * R());
                    var side = Vector3.Cross(Up, a) * .096f;
                    var mid = tip * .62f + Up * .127f;
                    int green = i % 2 == 0 ? 0x658039 : 0x889646;
                    g.Quad(Vector3.Zero, mid - side, tip, mid + side, green);
                    if (k == Node.Berry && i % 2 == 1)
                    {
                        g.Ball(mid, .217f, .19f, .225f, 0x476135, 5, 3, .38f);
                        g.Ball(mid + Up * .193f, .064f, .065f, .062f, 0xbc3650, 5, 3);
                    }
                }
            }
            else if (k == Node.Sticks || k == Node.Log)
            {
                int max = k == Node.Log ? 1 : 5;
                float r = k == Node.Log ? .23f : .037f;
                for (int j = 0; j < max; j++)
                {
                    var v = Dir(R() * .71f) * (max == 1 ? 1.37f : .51f);
                    var p = V(j * .071f - .167f, r, .3f * R());
                    g.Tube(p - v, p + v, r, r * .89f, Bark);
                    g.Tube(p + v, p + v * 1.01f, r * .9f, r * .9f, Honey);
                }
            }
            return g;
        }
        public static Geo Building(B b, bool open = false)
        {
            var g = new Geo();
            void Box(float x, float y, float z, float w, float h, float d, int c) => g.Box(V(x, y, z), w, h, d, c);
            if(b==B.FishPot)
            {
                for(int n=0;n<12;n++)
                {
                    var a=Dir(n*Turn/12);var d=Dir((n+1)*Turn/12);
                    g.Tube(a*.36f,a*.25f+Up*.56f,.021f,.016f,Honey,5);
                    for(int j=0;j<4;j++)
                    {
                        float radius=.36f-.035f*j;
                        g.Tube(a*radius+Up*(j*.18f),d*radius+Up*(j*.18f),.025f,.025f,Bark,5);
                    }
                }
                g.Tube(Up*.54f,Up*.35f,.24f,.07f,Moss,12,false);
                Box(.32f,.44f,0,.075f,.63f,.075f,Bark);
                Box(.32f,.72f,0,.13f,.08f,.12f,Rust);
            }
            else if(b==B.Loop)
            {
                Box(-.32f,.4f,0,.079f,.86f,.08f,Bark);Box(-.085f,.78f,0,.55f,.069f,.08f,Honey);
                Vector3 Noose(float a)=>V(.09f+.234f*Cos(a),.37f+.294f*Sin(a),0);
                for(int i=0;i<12;i++)g.Tube(Noose(i*Turn/12),Noose((i+1)*Turn/12),.014f,.014f,Bone,5);
                Box(.09f,.715f,0,.03f,.14f,.03f,Bone);
                Box(.09f,.042f,0,.44f,.06f,.37f,Honey);
            }
            else if(b==B.SpikeMat)
            {
                for(int k=-1;k<=1;k++)
                {
                    Box(0,.061f,k*.34f,1.46f,.122f,.29f,Bark);
                    for(int j=-2;j<=2;j++)
                    {
                        var foot=V(j*.284f,.1f,k*.34f);
                        g.Tube(foot,foot+V(.055f,.31f,.07f),.085f,0,Honey,5);
                    }
                }
            }
            else if(b==B.Tripwire)
            {
                for(int side=-1;side<=1;side+=2)
                {
                    Box(side,.36f,0,.09f,.72f,.09f,Bark);
                    Box(side,.61f,0,.1f,.074f,.1f,Rust);
                }
                for(int j=0;j<3;j++)Box(.74f+j*.068f,.23f,0,.052f,.175f,.052f,Iron);
            }
            else if (b == B.HalfFloor || b == B.QuarterFloor)
            {
                float width = b == B.QuarterFloor ? 1.5f : 3;
                for (int j = 0; j < 8; j++)
                    Box(0,.11f,(j-3.5f)*.1875f,width,.15f,.181f,Tint(Honey,.69f+Rand(46,3,j)*.34f));
            }
            else if (b == B.Rail || b == B.Wicket)
            {
                for (int side = -1; side <= 1; side += 2) Box(.69f*side,.66f,0,.12f,1.31f,.14f,Bark);
                if (b == B.Rail)
                    for (int j=0;j<2;j++) Box(0,.53f+j*.58f,0,1.4f,.13f,.12f,Honey);
                else if (!open) g.Join(GateLeaf(),Matrix4x4.CreateScale(.46f,1,1)*TR(V(-.62f,0,0)));
            }
            else if(b==B.Trophy)
            {
                Box(0,.09f,0,1.08f,.18f,.83f,Bark);
                Box(0,.54f,.02f,.33f,.77f,.35f,Honey);
                Box(0,1.12f,.10f,.82f,.16f,.46f,Bark);
                Box(0,.36f,-.24f,.45f,.14f,.035f,Brass);
            }
            else if(b==B.Ladder)
            {
                for(int j=-1;j<=1;j+=2)Box(j*.52f,1.2f,0,.11f,2.4f,.13f,Bark);
                for(int j=0;j<8;j++)Box(0,.15f+j*.3f,0,1.08f,.085f,.14f,Honey);
            }
            else if (b == B.Furnace)
            {
                for(int row=0;row<6;row++)
                {
                    float radius=.59f-row*.047f;
                    g.Tube(Up*(row*.222f),Up*(row*.222f+.215f),radius,radius-.035f,row%2==0?0x574840:0x726050,10);
                }
                g.Tube(Up*1.3f,Up*1.71f,.24f,.17f,Iron,9);
                Box(0,.443f,.505f,.53f,.43f,.14f,Ink);
                Box(0,.45f,.584f,.4f,.27f,.04f,open?0xe77936:0x4d2920);
                for(int i=-2;i<=2;i++)Box(i*.08f,.42f,.619f,.024f,.33f,.035f,Iron);
            }
            else if (b==B.ZipPost)
            {
                const float top=Zipline.Height;
                for(int i=-1;i<=1;i+=2)
                {
                    var foot=V(i*.63f,-.25f,0);
                    g.Tube(foot,V(i*.32f,top+.26f,0),.16f,.115f,Bark,7);
                    g.Tube(foot,foot+Up*.66f,.255f,.19f,Iron,6);
                    g.Tube(foot+Up*.54f,V(i*.44f,top*.56f,0),.064f,.044f,Honey,5);
                    for(int j=0;j<=3;j++)
                        g.Tube(V(i*.58f,1+j*.13f,0),V(i*.58f,1.08f+j*.13f,0),.163f,.163f,j%2==0 ? 0xf8a138 : Iron,6);
                    Box(0,top-.12f,.24f*i,1.42f,.19f,.12f,Honey);
                    g.Tube(V(i*.16f,top,0),V(i*.25f,top,0),.31f,.31f,Brass,8);
                }
                g.Tube(V(-.52f,1.42f,0),V(.52f,1.42f,0),.055f,.055f,Brass,8);
                for(int n=0;n<4;n++)
                    g.Tube(V(n%2==0?-.46f:.46f,2.7f+n*1.66f,.1f),V(n%2==0?.46f:-.46f,4.36f+n*1.66f,.1f),.07f,.07f,Honey,5);
                g.Tube(V(-.72f,top,0),V(.72f,top,0),.12f,.12f,Iron,8);
                Box(-.62f,1.12f,.23f,.39f,.52f,.26f,Iron);
                Box(-.62f,1.17f,.37f,.23f,.16f,.04f,0xe78938);
                Box(0,top+.44f,0,.15f,.78f,.15f,Iron);
                g.Tri(V(0,top+.85f,0),V(0,top+.4f,0),V(1.15f,top+.54f,0),0xd4552c);
            }
            else if (b == B.Beacon)
            {
                g.Tube(Vector3.Zero,Up*.31f,.72f,.54f,0x535360,8);
                g.Tube(Up*.31f,Up*2.34f,.23f,.15f,0x313142,8);
                for(int j=0;j<4;j++)
                {
                    var d=Dir(j*PI/2);
                    g.Tube(d*.53f+Up*.23f,d*.18f+Up*1.5f,.091f,.062f,Brass,5);
                    g.Tube(Up*2.05f,d*.45f+Up*2.65f,.069f,.033f,Brass,5);
                    g.Tube(d*.45f+Up*2.65f,Up*3.39f,.034f,.021f,Brass,5);
                }
                g.Tube(Up*2.23f,Up*2.78f,.04f,.33f,0x3cbace,6);
                g.Tube(Up*2.78f,Up*3.22f,.33f,.012f,0xbdfaff,6);
            }
            else if (b == B.Lantern)
            {
                for (int j=-1;j<=1;j+=2)
                {
                    Box(j*.119f,.32f,0,.021f,.46f,.033f,Iron);
                    g.Tube(V(.12f*j,.47f,0),Up*.64f,.012f,.012f,Brass);
                }
                g.Tube(Vector3.Zero,Up*.11f,.145f,.118f,Iron,10);
                g.Tube(Up*.48f,Up*.56f,.16f,.066f,Brass,10);
                g.Ball(Up*.3f,.088f,.14f,.088f,Glass);
            }
            else if (Catalog.Bed(b))
            {
                Box(0,.1f,0,1.58f,.21f,1.05f,0x44332c);
                for(int j=-1;j<=1;j+=2)
                {
                    Box(0,.14f,.54f*j,1.68f,.3f,.07f,Honey);
                    Box(.81f*j,.14f,0,.068f,.3f,1.11f,Bark);
                }
            }
            else if (b == B.Gate)
            {
                for (int j=-1;j<=1;j+=2) Box(1.44f*j,.66f,0,.17f,1.5f,.19f,Bark);
                if (!open) g.Join(GateLeaf(),TR(V(-1.35f,0,0)));
            }
            else if (b == B.Fire)
            {
                for (int j = 0; j < 11; j++)
                    g.Ball(Dir(Turn * j / 11) * .52f + Up * .095f, .18f, .146f, .187f, Tint(0x6b675e, .72f + Rand(j, 1, 43) * .49f), 6, 3, .36f);
                for (int j = 0; j < 5; j++)
                    g.Tube(Dir(j * 2.4f) * .4f + Up * .11f, Dir(j * 2.4f + PI) * .29f + Up * .24f, .086f, .064f, Bark);
            }
            else if (Catalog.Edge(b))
            {
                for (int j = -1; j <= 1; j += 2)
                    Box(j * 1.44f, 1.16f, 0, .152f, b == B.Fence || b == B.Spikes ? 2.24f : 2.86f, .17f, Bark);
                if (b == B.Spikes || b == B.Fence)
                {
                    for (int j = 0; j < 2; j++)
                        Box(0, j * .47f + .42f, 0, 3, .15f, .14f, Honey);
                    if (b == B.Spikes)
                        for (int j = 0; j < 9; j++)
                            g.Tube(V(-1.3f + j * .32f, 0, 0), V(-1.3f + j * .32f, 1.37f, .62f), .126f, 0, Honey);
                }
                else
                {
                    for (int j = 0; j < 11; j++)
                    {
                        float y = j * .248f - .031f;
                        int c = Tint(0x815636, .86f + .21f * Rand(j, 5, 9));
                        if ((b == B.Window && j >= 5 && j <= 8) || ((b == B.Door || b == B.Frame) && j < 10))
                            for (int n = -1; n <= 1; n += 2)
                                Box(n * 1.132f, y, 0, .77f, .24f, .135f, c);
                        else
                            Box(0, y, 0, 2.96f, .24f, .135f, c);
                    }
                    if (b == B.Door && !open)
                    {
                        for (int i = -3; i <= 3; i++)
                            Box(i * .207f, 1.1f, 0, .2f, 2.4f, .095f, Cloth);
                        Box(-.49f, 1.16f, 0, .11f, .08f, .23f, Iron);
                        for (int j = 0; j < 2; j++)
                            Box(0, .28f + j * 1.59f, 0, 1.43f, .072f, .13f, Bark);
                    }
                }
            }
            else if (b == B.Bench || b == B.Chest)
            {
                for (int i = -1; i <= 1; i += 2)
                    for (int j = -1; j <= 1; j += 2)
                        Box(i * .63f, .43f, j * .31f, .13f, .88f, .12f, Bark);
                if (b == B.Chest)
                {
                    Box(0, .41f, 0, 1.41f, .75f, .74f, Cloth);
                    Box(0, .691f, -.396f, .17f, .18f, .12f, Brass);
                }
                if (b == B.Bench || !open)
                    Box(0, .84f, 0, 1.52f, .144f, .84f, Honey);
                if (b == B.Bench)
                {
                    Box(-.49f, 1, 0, .26f, .2f, .27f, Iron);
                    Box(.23f, .95f, .09f, .47f, .076f, .092f, Ink);
                }
            }
            else if (b == B.Catcher)
            {
                g.Tube(Vector3.Zero, Up, .39f, .48f, Bark, 12, false);
                g.Tube(Vector3.Zero, Up*.035f,.39f,.39f, Ink, 12);
                g.Tube(Up*.957f,Up*1.014f,.486f,.49f,Iron,12,false);
                for (int j = 0; j < 2; j++)
                    g.Tube(Up * (.15f + j * .65f), Up * (.214f + j * .65f), .422f + j * .069f, .423f + j * .069f, Iron, 12);
            }
            else if (b == B.Snare)
            {
                for (int i = -1; i <= 1; i += 2)
                {
                    Box(.24f * i, .044f, 0, .153f, .094f, .68f, Iron);
                    for (int j = 0; j < 6; j++)
                        g.Tube(V(.24f * i, .093f, -.274f + j * .11f), V(.19f * i, .25f, -.274f + j * .11f), .058f, 0, Iron);
                }
            }
            else
            {
                if (b == B.Stand)
                {
                    for (int i = 0; i < 8; i++)
                        Box(0, .17f + i * .32f, -1.54f, .86f, .073f, .13f, Honey);
                    for (int j = -1; j <= 1; j += 2)
                        Box(.43f * j, 1.36f, -1.54f, .084f, 2.92f, .115f, Cloth);
                }
                if (b == B.Stand)
                    for (int i = -1; i <= 1; i += 2)
                        for (int j = -1; j <= 1; j += 2)
                            Box(1.26f * i, 1.25f, 1.26f * j, .18f, 2.9f, .18f, Bark);
                if (b == B.Footing)
                    Box(0, -.14f, 0, 3, .46f, 3, 0x64615a);
                for (int j = 0; j < 15; j++)
                    Box(0, b == B.Ramp ? .17f + j * .16f : Catalog.Deck(b) ? .11f : 2.51f, -1.4f + j * .2f, 3, b == B.Ramp ? .2f : .15f, .192f, Tint(Honey, .67f + Rand(56, 12, j) * .37f));
            }
            return g;
        }
        public static Geo GateLeaf()
        {
            var g = new Geo();
            for (int i=0;i<8;i++) g.Box(V(.13f+i*.345f,.66f,0),.19f,1.1f,.087f,Honey);
            for (int i=0;i<2;i++) g.Box(V(1.35f,.31f+i*.64f,0),2.7f,.14f,.14f,Bark);
            g.Tube(V(.08f,.32f,-.09f),V(2.61f,.96f,-.09f),.079f,.079f,Cloth,4);
            g.Box(V(2.57f,.95f,-.12f),.31f,.077f,.103f,Iron);
            return g;
        }
        // The moth's wrist flexes about Y, the bird's about Z. The shared
        // seam lies directly on the hinge axis so the panels stay joined.
        static Geo MothWing(int side,bool outer)
        {
            var g=new Geo();
            Vector3 P(float x,float y,float z)=>V(side*x,y,z);
            var hub=outer?P(-.035f,.08f,0):P(-.045f,0,0);
            var edge=outer?new[]{
                P(0,.77f,0),P(.43f,1.02f,-.04f),P(.97f,1.1f,-.12f),
                P(1.26f,.88f,-.22f),P(1.12f,.58f,-.17f),P(1.06f,.28f,-.09f),
                P(.84f,.09f,-.015f),P(.64f,-.01f,.02f),P(.89f,-.27f,-.05f),
                P(.72f,-.55f,-.115f),P(.55f,-.68f,-.1f),P(.38f,-1.17f,-.21f),
                P(.23f,-.77f,-.096f),P(0,-.69f,0)
            }:new[]{
                P(.16f,.314f,-.054f),P(.56f,.621f,-.106f),P(.93f,.77f,-.19f),
                P(.93f,.28f,-.19f),P(.93f,-.13f,-.19f),P(.93f,-.69f,-.19f),
                P(.71f,-.79f,-.156f),P(.5f,-.68f,-.134f),P(.22f,-.52f,-.068f)
            };
            for(int i=1;i<edge.Length;i++)
            {
                var a=edge[i-1];var b=edge[i];
                var innerA=Vector3.Lerp(hub,a,.82f);var innerB=Vector3.Lerp(hub,b,.82f);
                g.Tri(hub,innerA,innerB,i%2==0?0x322737:0x251e2c);
                g.Quad(innerA,innerB,b,a,i%3==0?0x915942:0x533745);
                g.Tube(hub,b,.021f,.007f,0x594152,4,false);
                g.Tube(a,b,.016f,.012f,0x181219,4,false);
            }
            if(outer)
            {
                // Paired eyespots are visible from either side of the membrane.
                var eye=P(.61f,.553f,-.076f);
                g.Ball(eye,.246f,.226f,.083f,0xb4764d,10,4);
                g.Ball(eye,.184f,.179f,.099f,0x170f1c,9,4);
                g.Ball(eye+Up*.023f,.078f,.104f,.117f,0xb53624,7,4);
                g.Ball(P(.38f,-.36f,-.04f),.101f,.125f,.072f,0xa5644b);
            }
            else g.Tube(hub,P(.93f,0,-.19f),.071f,.044f,0x392836,6);
            return g;
        }
        static Geo StormWing(int side,bool outer)
        {
            var g=new Geo();
            Vector3 P(float x,float y,float z)=>V(x*side,y,z);
            var joint=P(1,0,0);
            g.Tube(Vector3.Zero,P(outer?.84f:1,.02f,outer?.115f:0),.124f,.064f,0x293449,6);
            for(int layer=0;layer<2;layer++)
            {
                for(int i=0;i<9;i++)
                {
                    float t=i/8f;
                    float length=layer==0?1:.57f;
                    var start=outer?P(.71f*t,.067f*layer,.106f*t):joint*t+Up*(.065f*layer);
                    var end=start+(outer?P(.26f+.61f*t,.13f*t-.14f,-.99f+.98f*t*t):
                        P(.085f+.17f*t,-.19f+.051f*Sin(t*PI),-.71f-.26f*t))*length;
                    var width=outer?P(.136f*(1-t),.012f,-.151f*t):P(.132f,.01f,0);
                    var a=Vector3.Lerp(start,end,.58f)+Up*.031f;
                    var b=Vector3.Lerp(start,end,.81f);
                    int ink=layer==0 ? (i%2==1?0x192337:0x263855) : (i%2==1?0x3b5269:0x49667e);
                    g.Quad(start-width*.73f,start+width*.73f,a+width,a-width,ink);
                    g.Quad(a-width,a+width,b+width*.74f,b-width*.74f,layer==0?0x56768f:0x233049);
                    g.Tri(b-width*.74f,b+width*.74f,end,layer==0 && i%3!=0?0xb4e6ed:ink);
                    g.Tube(start+Up*.018f,b,.017f,.004f,0x829daa,4,false);
                }
            }
            return g;
        }
        static Rig FlyingHorror(Rig r,bool moth)
        {
            r.neck=V(0,1.726f,.167f);r.shoulder=V(.206f,1.454f,.028f);r.hip=V(.102f,.943f,-.082f);
            r.wingBase=V(.192f,1.57f,-.082f);
            r.wingJoint=moth?V(.93f,0,-.19f):Vector3.UnitX;
            r.portWing=moth?MothWing(-1,false):StormWing(-1,false);
            r.starboardWing=moth?MothWing(1,false):StormWing(1,false);
            r.portTip=moth?MothWing(-1,true):StormWing(-1,true);
            r.starboardTip=moth?MothWing(1,true):StormWing(1,true);
            r.gaze=moth?V(.105f,.116f,.228f):V(.097f,.125f,.181f);
            int fur=moth?0x251e29:0x283950,ruff=moth?0x48333e:0x608298;
            var g=r.core;var h=r.head;
            g.Tube(V(0,.794f,-.18f),V(0,1.52f,0),.113f,.268f,fur,8);
            g.Ball(V(0,1.47f,0),.298f,.369f,.251f,fur,8,5,.18f);
            g.Tube(Up*1.47f,r.neck,.174f,.144f,ruff,7);
            h.Ball(V(0,.09f,.019f),.211f,.224f,.181f,fur,9,5,.12f);
            if(!moth)
            {
                h.Tube(V(0,.11f,.124f),V(0,.051f,.349f),.101f,.047f,0x788391,6);
                h.Tube(V(0,.05f,.349f),V(0,-.06f,.33f),.048f,.004f,Ink,5);
            }
            for(int s=-1;s<=1;s+=2)
            {
                if(moth)
                {
                    h.Ball(V(s*.105f,.116f,.149f),.104f,.112f,.078f,0x780e17,8,4);
                    var antenna=V(s*.27f,.487f,-.035f);
                    h.Tube(V(s*.044f,.194f,0),antenna,.026f,.006f,0x231923,5);
                    for(int j=0;j<6;j++)
                    {
                        var p=Vector3.Lerp(antenna,V(s*.044f,.194f,0),j*.105f);
                        h.Tube(p,p+V(s*.087f,-.018f,-.028f),.012f,0,ruff,4);
                    }
                }
                else
                {
                    h.Tube(V(.044f*s,.17f,.18f),V(.286f*s,.267f,-.125f),.048f,.068f,0xb5d8df,5);
                    for(int j=0;j<4;j++)
                        h.Tube(V(s*.094f,.187f,.004f),V(s*(.174f+j*.063f),.574f-j*.105f,-.26f),.079f,0,j==0?0xc3f7ff:ruff,5);
                }
                for(int j=0;j<6;j++)
                {
                    var a=V(s*(.065f+.038f*j),1.757f-.037f*j,.158f);
                    g.Tube(a,a+V(-s*.05f,-.327f-.06f*Sin(j),.11f),.085f,0,j%2==0?ruff:fur,5);
                }
                var arm=s<0?r.left:r.right;
                var leg=s<0?r.hindL:r.hindR;
                var elbow=V(s*.109f,-.411f,-.094f);
                var claw=V(s*.095f,-.805f,.18f);
                arm.Tube(Vector3.Zero,elbow,.074f,.043f,fur);
                arm.Tube(elbow,claw,.058f,.035f,ruff);
                var knee=V(s*.08f,-.39f,.123f);
                var ankle=V(s*.042f,-.714f,-.089f);
                leg.Tube(Vector3.Zero,knee,.102f,.052f,fur);
                leg.Tube(knee,ankle,.047f,.033f,ruff);
                for(int j=-1;j<=1;j++)
                {
                    arm.Tube(claw,claw+V(j*.064f,-.189f,.112f),.021f,0,moth?0x896357:Bone,5);
                    leg.Tube(ankle,ankle+V(j*.047f,-.181f,.127f),.028f,0,Bone,5);
                }
                for(int n=0;n<4;n++)
                {
                    var end=V(s*(.066f+n*.081f),-.79f+.11f*n,-.85f+.078f*n);
                    r.extra.Tube(V(s*n*.035f,0,0),end,.094f,.014f,n%2==0?fur:ruff,5);
                }
            }
            return r;
        }
        public static Geo FoldedWings(Rig r)
        {
            var g=new Geo();
            for(int s=-1;s<=1;s+=2)
            {
                var side=V(s,1,1);
                var pose=TR(r.wingBase*side,.42f*s);
                g.Join(s<0?r.portWing:r.starboardWing,pose);
                g.Join(s<0?r.portTip:r.starboardTip,TR(r.wingJoint*side,.34f*s)*pose);
            }
            return g;
        }
        public static Geo Leaf(bool door)
        {
            var g = new Geo();
            if (door)
            {
                for (int i = 0; i < 7; i++)
                    g.Box(V(.106f + i * .207f, 1.12f, 0), .201f, 2.36f, .1f, Geo.Tint(Cloth, .83f + i * .035f));
                for (int i = 0; i < 2; i++)
                    g.Box(V(.72f, .34f + 1.52f * i, 0), 1.43f, .104f, .142f, Bark);
                g.Tube(V(.11f, .37f, .05f), V(1.34f, 1.85f, .05f), .065f, .065f, Bark, 4);
                g.Box(V(1.29f, 1.19f, 0), .12f, .092f, .225f, Brass);
            }
            else
            {
                g.Box(V(0, 0, -.42f), 1.52f, .144f, .84f, Honey);
                for (int j = -1; j <= 1; j += 2)
                    g.Box(V(.47f * j, .04f, -.42f), .094f, .093f, .855f, Iron);
            }
            return g;
        }
        public static Geo Site(Node k)
        {
            var g = new Geo();
            if (k >= Node.Mill && k!=Node.Firewatch && k!=Node.CellTower) return Landmark(k);
            if (k == Node.Camp)
            {
                for (int j = -1; j <= 1; j += 2)
                {
                    var a = V(0, 1.52f, -1.36f);
                    g.Quad(a, a + V(0, 0, 2.72f), V(1.21f * j, 0, 1.36f), V(1.21f * j, 0, -1.36f), 0x9c5e2b);
                    g.Tube(V(1.84f * j, 0, -1.87f), a, .016f, .015f, Bone, 4);
                }
                g.Tri(V(0, 1.52f, 1.36f), V(1.21f, 0, 1.36f), V(-1.21f, 0, 1.36f), 0x392e26);
            }
            else if (k == Node.Stash)
            {
                g.Join(Pack(), TR(V(-.83f, .26f, .13f), .54f, .13f, -.3f));
                g.Tube(V(-.95f, 0, .35f), V(-.98f, 1.43f, .27f), .038f, .023f, Bark);
                g.Tri(V(-.98f, 1.43f, .27f), V(-1.44f, 1.17f, .28f), V(-.98f, 1.11f, .27f), 0xe07732);
                return g;
            }
            else if (k == Node.Graveyard)
            {
                for (int i = 0; i < 12; i++)
                {
                    var root = V((i % 4 - 1.5f) * 1.84f, 0, (i / 4 - 1) * 2.12f);
                    if (root.Length() < 1.6f)
                        continue;
                    var side = V(.34f, 0, 0);
                    var top = root + V(.25f * Sin(i * 3.5f), 1.55f - .21f * Cos(i), .18f);
                    g.Tube(root - Up * .42f, top, .118f, .081f, 0x766f62, 4);
                    var c = Vector3.Lerp(root, top, .74f);
                    g.Tube(c - side, c + side, .096f, .074f, 0x999589, 4);
                    g.Ball(root, .55f, .33f, .87f, 0x535139, 6, 3, .21f);
                }
            }
            else if(k==Node.Firewatch || k==Node.CellTower)
            {
                bool cell=k==Node.CellTower;
                float top=cell?84:12;
                int floors=cell?3:1;
                for(int i=0;i<4;i++)
                {
                    Vector3 corner=V(i%2==0?-2.1f:2.1f,0,i<2?-2.1f:2.1f);
                    Vector3 next=V(i%2==0?2.1f:-2.1f,0,corner.Z);
                    for(int j=0;j<top/4;j++)
                    {
                        float y=j*4;int color=cell?(j%6<3?Rust:Bone):Bark;
                        g.Tube(corner+Up*(y-.35f),corner+Up*(y+4),.14f,.12f,color,5);
                        g.Tube(corner+Up*y,next+Up*(y+4),.055f,.055f,Iron,4);
                        if(i<2)g.Tube(corner+Up*y,V(corner.X,y+4,-corner.Z),.055f,.055f,Iron,4);
                    }
                }
                for(int j=0;j<top/.35f;j++)g.Box(V(0,j*.35f+.14f,-2.54f),1.12f,.07f,.13f,cell?Iron:Honey);
                for(int j=-1;j<=1;j+=2)g.Box(V(j*.56f,top*.5f,-2.54f),.09f,top,.11f,Iron);
                for(int i=1;i<=floors;i++)
                {
                    float y=top*i/floors;
                    g.Box(V(0,y-.12f,.31f),5.3f,.24f,5.18f,cell?Iron:Honey);
                    for(int side=-1;side<=1;side+=2)
                    {
                        g.Box(V(side*1.69f,y-.12f,-2.57f),1.92f,.24f,.66f,cell?Iron:Honey);
                        for(int j=-1;j<=1;j+=2)
                        {
                            g.Box(V(side*2.56f,y+.51f,j*1.65f),.14f,1.02f,.13f,Iron);
                            g.Box(V(side*2.56f,y+.98f,0),.13f,.1f,5.2f,Iron);
                        }
                        g.Box(V(side*1.72f,y+.98f,-2.79f),1.87f,.1f,.13f,Iron);
                    }
                    g.Box(V(0,y+.98f,2.79f),5.2f,.1f,.13f,Iron);
                }
                if(cell)
                {
                    g.Tube(Up*top,Up*96,.31f,.09f,Iron,6);
                    for(int j=0;j<3;j++)
                    {
                        var p=Dir(j*Turn/3)*.8f+Up*90;
                        g.Box(p,.39f,3.7f,.22f,Bone);
                        g.Tube(p-Up*1.1f,Up*88.9f,.065f,.065f,Iron);
                    }
                }
                else
                {
                    for(int j=-1;j<=1;j+=2)
                    {
                        g.Box(V(j*2.5f,top+.46f,.2f),.15f,.92f,5.1f,Bark);
                        g.Box(V(j*2.5f,top+1.5f,2.47f),.14f,3,.14f,Honey);
                    }
                    g.Box(V(0,top+.46f,2.56f),5.1f,.92f,.15f,Bark);
                    g.Box(Up*(top+3),5.9f,.28f,6.1f,Rust);
                }
            }
            else if (k == Node.Relay)
            {
                for (int n = 0; n < 3; n++)
                {
                    Vector3 l = Dir(n * Turn / 3), r = Dir((n + 1) * Turn / 3);
                    Vector3 Pt(Vector3 axis, int i) => axis * (1.88f - i * .125f) + Up * (i * 2.1f) - Vector3.UnitZ * -.97f;
                    for (int i = 0; i < 13; i++)
                    {
                        int col = i % 4 < 2 ? Rust : Bone;
                        g.Tube(Pt(l, i), Pt(l, i + 1), .081f, .076f, col);
                        g.Tube(Pt(l, i), Pt(r, i + 1), .052f, .044f, col);
                        g.Tube(Pt(l, i), Pt(r, i), .048f, .048f, Iron);
                    }
                }
                // The summit extension is drawn only at the southwest relay.
                g.Tube(V(0, 26, 1), V(0, 31, 1), .07f, .035f, Iron);
                g.Ball(V(0, 31, 1), .19f, .25f, .19f, 0xff4212);
                for (int n = 0; n < 2; n++)
                    g.Tube(V(-.5f, 17 + n * 4, 1), V(-1.21f, 17.33f + n * 4, 1), .25f, 1.05f, Cloth, 12);
            }
            else if (k == Node.Cave)
            {
                for (int j=0;j<7;j++)
                {
                    float z=j*1.11f-2.46f;
                    for (int side=-1;side<=1;side+=2)
                    {
                        float f=Rand(j,side,42);
                        g.Ball(V(side*(3.12f+.34f*f),.65f,z),1.62f,2.3f+f,1.45f,0x56544d,8,5,.44f);
                        g.Ball(V(side*(2+f),2.47f-.29f*j,z),1.34f,1.68f,1.69f,0x494743,8,4,.39f);
                    }
                    g.Ball(V(.56f*Sin(j),4.24f-.52f*j,z+.17f),2.85f,1.54f,1.63f,0x474743,9,5,.41f);
                }
                for(int i=0;i<10;i++)
                {
                    var start=V(-1.7f+i*.36f,3.41f,-2.86f+Rand(i,1,43));
                    g.Tube(start,start-Up*(.56f+.61f*Rand(i,4,73)),.23f,.017f,0x353330,5);
                }
                return g;
            }
            else if (k == Node.Marker)
            {
                for (int j = 0; j < 6; j++)
                {
                    var q = Dir(j * Turn / 6) * 1.57f;
                    g.Tube(q - Up * .6f, q + Up * (2.12f + Sin(j)), .36f, .21f, 0x6e6e64, 5);
                }
            }
            else if (k == Node.Tower)
            {
                for (int a = 0; a < 4; a++)
                {
                    for (int j = -1; j <= 1; j += 2)
                    {
                        Vector3 Rot(float x, float y, float z) => Vector3.Transform(V(x, y, z), Matrix4x4.CreateRotationY(a * PI / 2));
                        g.Tube(Rot(1.81f, -1, 1.81f), Rot(1.35f, 6.36f, 1.35f), .126f, .082f, Bark);
                        g.Tube(Rot(j * 1.71f, 0, 1.71f), Rot(-j * 1.42f, 4.26f, 1.42f), .067f, .067f, Honey);
                        g.Tube(Rot(-1.44f, 4.99f, 1.44f), Rot(1.44f, 4.99f, 1.44f), .061f, .061f, Cloth);
                    }
                }
                g.Box(Up * 4.2f, 3.4f, .23f, 3.4f, Honey);
                g.Box(Up * 6.39f, 3.73f, .26f, 3.73f, Rust);
                for (int j = 0; j < 13; j++)
                    g.Box(V(0, j * .33f, -1.65f), .86f, .07f, .14f, Honey);
                for (int j = -1; j <= 1; j += 2)
                    g.Box(V(.43f * j, 2, -1.65f), .08f, 4.34f, .12f, Bark);
            }
            else
            {
                for (int j = -1; j <= 1; j += 2)
                {
                    g.Join(Building(B.Window), TR(V(j * 2.6f, 0, 0), PI * .5f) * Matrix4x4.CreateScale(1, 1, 1.5f));
                    var side = Building(j == 1 ? B.Wall : B.Frame);
                    g.Join(side, Matrix4x4.CreateScale(1.75f, 1, 1) * TR(V(0, 0, j * 2.25f)));
                    g.Tri(V(-2.6f, 2.52f, j * 2.25f), V(2.6f, 2.52f, j * 2.25f), V(0, 3.87f, j * 2.25f), Bark);
                    for (int f = 0; f < 12; f++)
                    {
                        float z = f * .432f - 2.59f;
                        g.Quad(V(0, 3.96f, z), V(3 * j, 2.41f, z), V(3 * j, 2.41f, z + .44f), V(0, 3.96f, z + .44f), Tint(k == Node.Shed ? Iron : 0x563c32, .88f + Rand(f, j, 77) * .26f));
                    }
                }
                g.Box(V(0, -.3f, 0), 5.32f, .74f, 4.64f, 0x514334);
                if (k == Node.Chapel)
                {
                    g.Box(V(0, 4, -1.26f), 1.74f, 2.54f, 1.74f, 0xb39a74);
                    for (int d = -1; d <= 1; d += 2)
                    {
                        g.Box(V(.71f * d, 5.87f, -1.26f), .18f, 1.34f, 1.52f, Bark);
                        for (int n = 0; n < 3; n++)
                            g.Box(V(d * 1.7f, .46f, n * .88f - 1.47f), 1.16f, .13f, .32f, Honey);
                    }
                    g.Tube(V(0, 6.46f, -1.26f), V(0, 9.9f, -1.26f), 1.56f, .083f, Iron, 4);
                    g.Tube(V(0, 6.24f, -1.26f), V(0, 5.49f, -1.26f), .14f, .44f, Brass, 10);
                    g.Box(V(0, 10.36f, -1.26f), .107f, 1.69f, .1f, Bark);
                    g.Box(V(0, 10.54f, -1.26f), .9f, .12f, .1f, Bark);
                    g.Box(V(0, 1.47f, 2.09f), .1f, 1.71f, .1f, Bone);
                    g.Box(V(0, 1.8f, 2.09f), .91f, .12f, .1f, Bone);
                }
                else
                    g.Box(V(1.73f, 3.46f, 1.16f), .58f, 2.21f, .68f, Iron);

                g.Box(V(-1.36f, 1.58f, -2.39f), .38f, .46f, .031f, Bone);
            }
            g.Box(V(.15f, .041f, -1), .33f, .06f, .27f, Bone);
            return g;
        }
    }
}

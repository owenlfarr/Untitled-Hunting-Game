using System;
using System.Numerics;
using System.Collections.Generic;
using static System.MathF;
using static Ridge.M;
namespace Ridge
{
    // A small flat-shaded mesh workshop. Metres, Y up, nose along +Z.
    public class Geo
    {
        public readonly List<Vector3> pos = new List<Vector3>();
        public readonly List<int> col = new List<int>();
        public int Count => col.Count;
        public static int Tint(int c, float f) => (int)Min(255, (c >> 16 & 255) * f) * 65536 + (int)Min(255, (c >> 8 & 255) * f) * 256 + (int)Min(255, (c & 255) * f);
        public static int Blend(int a, int b, float t) => (int)Mix(a >> 16, b >> 16, t) * 65536 + (int)Mix(a >> 8 & 255, b >> 8 & 255, t) * 256 + (int)Mix(a & 255, b & 255, t);
        public static Vector3 RGB(int c) => V(c >> 16 & 255, c >> 8 & 255, c & 255) / 255;
        public void Tri(Vector3 a, Vector3 b, Vector3 c, int q)
        {
            pos.Add(a);
            pos.Add(b);
            pos.Add(c);
            col.Add(q);
            col.Add(q);
            col.Add(q);
        }
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, int q)
        {
            Tri(a, b, c, q);
            Tri(a, c, d, q);
        }
        public void Box(Vector3 p, float x, float y, float z, int c)
        {
            var a = V(x, 0, 0);
            var b = Up * y;
            var d = V(0, 0, z);
            p -= (a + b + d) * .5f;
            Quad(p, p + b, p + a + b, p + a, c);
            Quad(p + d, p + a + d, p + a + b + d, p + b + d, c);
            Quad(p, p + a, p + a + d, p + d, c);
            Quad(p + b, p + b + d, p + a + b + d, p + a + b, c);
            Quad(p, p + d, p + d + b, p + b, c);
            Quad(p + a, p + a + b, p + a + d + b, p + a + d, c);
        }
        public void Tube(Vector3 a, Vector3 b, float r, float end, int c, int n = 6, bool cap = true)
        {
            var v = Safe(b - a);
            var s = Safe(Vector3.Cross(v, Abs(v.Y) > .93f ? Vector3.UnitZ : Up));
            var t = Vector3.Cross(v, s);
            Vector3 last = s;
            for (int i = 1; i <= n; i++)
            {
                float f = Turn * i / n;
                var q = s * Cos(f) + t * Sin(f);
                Tri(a + r * last, a + r * q, b + end * q, c);
                if (end > 0)
                    Tri(a + r * last, b + end * q, b + end * last, c);
                if (cap)
                {
                    Tri(a, a + r * q, a + r * last, c);
                    if (end > 0)
                        Tri(b, b + end * last, b + end * q, c);
                }
                last = q;
            }
        }
        public void Ball(Vector3 p, float x, float y, float z, int c, int n = 7, int l = 4, float rough = 0)
        {
            Vector3 F(int i, int j)
            {
                float a = (i % n) * Turn / n, b = j * PI / l;
                return p + V(x * Cos(a) * Sin(b), y * Cos(b), z * Sin(a) * Sin(b)) * (1 + rough * (Rand(i % n, j, c) - .5f));
            }
            for (int j = 0; j < l; j++)
                for (int i = 0; i < n; i++)
                {
                    var a = F(i, j);
                    var b = F(i + 1, j);
                    var d = F(i, j + 1);
                    var e = F(i + 1, j + 1);
                    int k = rough > 0 ? Tint(c, .83f + .27f * Rand(i, j, c)) : c;
                    if (j != 0)
                        Tri(a, b, d, k);
                    if (j != l - 1)
                        Tri(b, e, d, k);
                }
        }
        public void Loft(int c, int underside, params (float z, float y, float rx, float ry)[] rings)
        {
            const int n = 10;
            Vector3 F(int i, int j)
            {
                var r = rings[j];
                float a = (i + .5f) * Turn / n;
                return V(Sin(a) * r.rx, r.y + Cos(a) * r.ry, r.z);
            }
            for (int j = 1; j < rings.Length; j++)
                for (int i = 0; i < n; i++)
                {
                    var a = F(i, j - 1);
                    var b = F(i + 1, j - 1);
                    var d = F(i, j);
                    var e = F(i + 1, j);
                    int color = i >= 3 && i <= 5 ? underside : i == 9 ? Tint(c, .81f) : c;
                    Quad(a, d, e, b, color);
                }
        }
        public void Join(Geo g, Matrix4x4 tr)
        {
            for (int i = 0; i < g.Count; i++)
            {
                pos.Add(Vector3.Transform(g.pos[i], tr));
                col.Add(g.col[i]);
            }
        }
    }
    public sealed class Rig
    {
        public Geo core = new Geo(), head = new Geo(), left = new Geo(), right = new Geo(), hindL = new Geo(), hindR = new Geo(), extra = new Geo();
        public Vector3 neck, hip, shoulder;
        public Vector3 gaze=V(.065f,.112f,.185f);
        public Geo portWing, starboardWing, portTip, starboardTip;
        public Vector3 wingBase, wingJoint;
        public float size = 1;
    }
    public static partial class Art
    {
        public const int Ink = 0x211f1d, Bone = 0xe4d4af, Bark = 0x604435, Iron = 0x43474a, Honey = 0xb07b48, Brass = 0xca944e, Coal = 0x272729, Pine = 0x334334, Moss = 0x6d7650, Cloth = 0x997650, Rust = 0x98432c, Glass = 0x50828c;
        public static Rig Animal(K k)
        {
            Rig r = new Rig { size = Catalog.Size(k) };
            bool buck = k == K.Hollow || k == K.Elk || k == K.Buck || k == K.Moose, bear = k == K.BlackBear || k == K.BrownBear || k == K.Boar, wolf = k == K.MountainLion || k == K.Badger || k == K.Coyote || k == K.Wolf || k == K.Fox, small = k == K.Squirrel || k == K.Rabbit;
            if (k == K.Turkey)
                return Turkey(r);
            if (!buck && !bear && !wolf && !small)
                return Horror(k, r);
            var g = r.core;
            var h = r.head;
            int c = k == K.Moose ? 0x503728 : k == K.BlackBear ? 0x231f21 : k == K.BrownBear ? 0x795239 : k == K.MountainLion ? 0xb7895b : k == K.Badger ? 0x565453 : k == K.Wolf ? 0x626160 : k == K.Fox ? 0xbb5928 : k == K.Boar ? 0x4f3c31 : bear ? 0x392f29 : wolf ? 0x90765c : k == K.Elk ? 0x97704c : small ? 0x906647 : 0x996044;
            int light = bear ? 0x4a3e35 : 0xd1b895, dark = bear ? 0x2b2624 : 0x55392c;
            r.neck = V(0, 1.06f, .39f);
            r.hip = V(.129f, .95f, -.46f);
            r.shoulder = V(.134f, .96f, .39f);
            g.Loft(c, light, (-.74f, .96f, 0, 0), (-.62f, .95f, .18f, .24f), (-.4f, .95f, .23f, .31f), (-.1f, .94f, .213f, .25f), (.17f, .92f, .24f, .31f), (.4f, .94f, .225f, .34f), (.54f, 1, .158f, .22f), (.62f, 1.02f, 0, 0));
            if(buck)
            {
                // Distinct saddle, flank, pale rump and forward brisket.
                int saddle=k==K.Moose ? 0x37261e : k==K.Elk ? 0x69472f : 0x6c3927;
                g.Loft(saddle,c,(-.65f,1.105f,.03f,.043f),(-.405f,1.19f,.132f,.073f),
                    (-.145f,1.16f,.121f,.052f),(.203f,1.18f,.178f,.081f),(.42f,1.207f,.119f,.082f));
                g.Ball(V(0,.87f,.414f),.176f,.224f,.189f,k==K.Elk ? 0x593625 : 0xbc8660,7,4);
                for(int sign=-1;sign<=1;sign+=2)
                {
                    g.Ball(V(sign*.117f,.919f,-.475f),.142f,.29f,.214f,Geo.Tint(c,1.07f),7,4);
                    g.Tri(V(sign*.212f,.796f,-.343f),V(sign*.225f,.817f,.15f),
                        V(sign*.147f,.696f,.208f),0xd8af7d);
                    g.Tri(V(sign*.157f,.951f,-.694f),V(sign*.194f,.842f,-.593f),
                        V(sign*.121f,1.096f,-.65f),Bone);
                }
            }
            if (bear || small)
            {
                g.Ball(V(0, .83f, 0), .36f, .395f, .79f, c, 10, 6);
                if (bear)
                    g.Ball(V(0, 1, .31f), .29f, .32f, .34f, c);
            }
            if (buck)
            {
                g.Ball(V(0, .96f, -.671f), .125f, .165f, .091f, Bone);
                g.Tube(V(0, 1.15f, -.63f), V(0, .94f, -.81f), .068f, .036f, c);
            }
            else if (wolf && k!=K.Fox && k!=K.Badger || k == K.Squirrel)
            {
                g.Tube(V(0, 1, -.57f), V(0, .71f, -.96f), .08f, .144f, c);
                g.Tube(V(0, .71f, -.96f), V(0, k == K.Squirrel ? 1.7f : .53f, -1.38f), .144f, .032f, dark);
            }
            else if(k!=K.Fox)
                g.Ball(V(0, .97f, -.69f), .11f, .11f, .11f, light);
            if (k == K.Moose)
            {
                h.Ball(V(0,.39f,.52f),.13f,.165f,.18f,c);
                h.Tube(V(0,.29f,.3f), V(0,-.06f,.29f),.106f,.023f,dark);
                for (int j = -1; j <= 1; j += 2)
                {
                    h.Ball(V(.54f*j,.79f,.21f),.39f,.125f,.22f,0xae9167);
                    for (int i = 0; i < 6; i++)
                        h.Tube(V(j*(.26f+i*.116f),.8f,.25f),V(j*(.31f+i*.13f),.97f+i*.034f,.29f),.061f,.012f,Bone);
                }
            }
            if(bear && k!=K.Boar)
            {
                int chest=k==K.BrownBear ? 0x955e3b : 0x584239;
                g.Ball(V(0,1.014f,.43f),.325f,.376f,.302f,Geo.Tint(c,1.19f),8,5,.11f);
                h.Ball(V(0,.09f,.435f),.147f,.112f,.154f,chest,7,4);
                h.Ball(V(0,.086f,.578f),.104f,.072f,.065f,Ink,6,3);
                for(int side=-1;side<=1;side+=2)
                    g.Tri(V(side*.188f,1.13f,.687f),V(0,.85f,.709f),V(0,.97f,.74f),chest);
            }
            if(wolf)
            {
                int mantle=k==K.Fox ? 0x8f361c : k==K.MountainLion ? 0xa9754e : k==K.Coyote ? 0x675848 : 0x403f41;
                g.Loft(mantle,c,(-.662f,1.008f,.068f,.076f),(-.4f,1.14f,.197f,.135f),
                    (0,1.131f,.18f,.086f),(.357f,1.167f,.248f,.17f),(.51f,1.147f,.183f,.088f));
                for(int j=-1;j<=1;j+=2)
                {
                    h.Ball(V(j*.104f,.075f,.304f),.069f,.098f,.128f,light,6,3);
                    h.Tri(V(j*.158f,.165f,.261f),V(j*.225f,.041f,.125f),V(j*.123f,.044f,.344f),Geo.Tint(c,1.28f));
                    h.Tri(V(j*.129f,.158f,.385f),V(j*.068f,.217f,.358f),V(j*.092f,.187f,.429f),mantle);
                    g.Tri(V(j*.234f,.997f,.48f),V(j*.165f,.576f,.441f),V(0,1.166f,.67f),light);
                }
            }
            if (k == K.BrownBear) g.Ball(V(0,1.14f,.33f),.33f,.32f,.39f,c);
            if (k == K.MountainLion)
            {
                h.Ball(V(0,.14f,.24f),.179f,.16f,.19f,c);
                g.Tube(V(0,.53f,-1.38f),V(.26f,.78f,-1.66f),.046f,.043f,Ink);
            }
            if (k == K.Badger)
            {
                h.Tube(V(0,.22f,.11f),V(0,.16f,.48f),.07f,.04f,Bone);
                g.Ball(V(0,.77f,0),.41f,.39f,.78f,c);
            }
            if (k == K.Fox)
            {
                g.Tube(V(0, .84f, -.68f), V(0, .86f, -1.24f), .108f, .215f, c);
                g.Tube(V(0, .86f, -1.24f), V(0, 1.12f, -1.67f), .215f, .047f, Bone);
            }
            if (k == K.Wolf || k == K.Boar)
            {
                for (int i = 0; i < 11; i++)
                {
                    var v = V(0, 1.17f + .092f * Sin(i * .21f), -.44f + i * .09f);
                    g.Tube(v, v + V(0, .22f + .07f * Sin(i), -.17f), .137f, 0, 0x353234, 5);
                }
                if (k == K.Boar)
                {
                    h.Tube(V(0, .07f, .27f), V(0, -.09f, .68f), .21f, .119f, 0x67463b, 9);
                    for (int side = -1; side <= 1; side += 2)
                        h.Tube(V(.085f * side, -.11f, .55f), V(.188f * side, .11f, .68f), .056f, 0, Bone);
                }
                else
                    g.Ball(V(0, 1.1f, .39f), .295f, .37f, .35f, 0x696660, 8, 5, .21f);
            }
            float y = buck ? .51f : .136f;
            int throat = k == K.Elk ? 0x533b2c : c;
            h.Tube(V(0, -.09f, -.035f), V(0, y, .24f), .195f, .103f, throat, 9);
            h.Tube(V(0, -.03f, .126f), V(0, y, .302f), .097f, .09f, k == K.Elk ? dark : light);
            if(buck)
            {
                int bib=k==K.Moose || k==K.Elk ? dark : 0xf6dfb7;
                h.Tube(V(0,.151f,.224f),V(0,.414f,.356f),.047f,.076f,bib,7);
                h.Tube(V(0,.366f,.441f),V(0,.401f,.541f),.073f,.061f,bib,6);
                for(int sign=-1;sign<=1;sign+=2)
                {
                    h.Tri(V(sign*.115f,.432f,.341f),V(sign*.088f,.344f,.33f),V(sign*.077f,.425f,.443f),bib);
                    h.Tube(V(sign*.117f,.562f,.334f),V(sign*.078f,.556f,.418f),.012f,.007f,light,4);
                }
            }
            if (k == K.Elk)
                h.Tube(V(0, .24f, .211f), V(0, -.19f, .222f), .12f, .029f, dark);
            h.Loft(throat, light, (.076f, y, .01f, .01f), (.16f, y, .136f, .142f), (.287f, y, .13f, .145f), (.414f, y - .044f, .086f, .094f), (.56f, y - .106f, .069f, .062f), (.59f, y - .11f, 0, 0));
            h.Ball(V(0, y - .086f, .568f), .072f, .048f, .049f, Ink);
            h.Tube(V(0, y - .149f, .396f), V(0, y - .155f, .54f), .044f, .037f, Bone, 6);
            if (bear || small)
                h.Ball(V(0, y, .25f), .205f, .21f, .216f, c, 9);
            for (int j = -1; j <= 1; j += 2)
            {
                float d = j;
                var eye = V(d * (bear || small ? .162f : .107f), y + .006f, .357f);
                h.Ball(eye, .033f, .042f, .052f, light);
                h.Ball(eye + V(.018f * d, .008f, .008f), .027f, .024f, .035f, Ink);
                h.Ball(eye + V(.039f * d, .014f, .02f), .008f, .007f, .008f, Bone, 5, 3);
                var ear = V(.081f * d, y + .061f, .17f);
                var tip = ear + V((buck ? .195f : .088f) * d, k==K.Rabbit ? .51f : k==K.Squirrel ? .15f : wolf ? .217f : .178f, -.089f);
                if (bear)
                    h.Ball(ear + V(.05f*d,.113f,-.017f), .078f, .079f, .068f, c);
                else
                {
                    h.Tube(ear, Vector3.Lerp(ear, tip, .58f), .036f, .07f, c);
                    h.Tube(Vector3.Lerp(ear, tip, .58f), tip, .07f, 0, c);
                    h.Tri(ear + V(-.025f, 0, .05f), tip, ear + V(.043f, .05f, .083f), dark);
                }
                if (buck && k!=K.Moose)
                {
                    var end = V(d * .115f, y + .108f, .246f);
                    Vector3[] beam = { V(d * .18f, y + .25f, .179f), V(d * .32f, y + .399f, .099f), V(d * .424f, y + .526f, .188f), V(d * .381f, y + .61f, .34f), V(d * .22f, y + .64f, .51f) };
                    for (int a = 0; a < beam.Length; a++)
                    {
                        var v = beam[a];
                        if (k == K.Elk)
                            v = V(v.X * 1.36f, y + (v.Y - y) * 1.53f, v.Z - .16f);
                        h.Tube(end,v,.041f-a*.006f,a==4 ? 0 : .035f-a*.006f,a<2 ? 0x95704d : 0xdab989,6,false);
                        if (a < 4)
                        {
                            var t = v + V(-d * .054f, (a == 1 ? .31f : .19f) * (k == K.Elk ? 1.33f : 1), a == 0 ? .16f : .041f);
                            var knuckle=Vector3.Lerp(v,t,.42f)+V(.038f*d,0,-.027f);
                            h.Tube(v,knuckle,.024f,.018f,0xcca676,4,false);
                            h.Tube(knuckle,t,.018f,0,Bone,4,false);
                        }
                        end = v;
                    }
                }
                if (k == K.Hollow)
                {
                    // Hollow eye sockets, asymmetric antler spurs and a hanging split jaw.
                    r.extra.Ball(V(d * .089f, y + .005f, .386f), .064f, .068f, .077f, 0x110e13, 7, 5);
                    r.extra.Ball(V(d * .086f, y + .003f, .454f), .013f, .017f, .018f, 0xfff8c0, 6, 4);
                    r.extra.Tube(V(d * .065f, y - .13f, .548f), V(d * .057f, y - .518f, .48f), .039f, .019f, 0x491c1d);
                    r.extra.Tube(V(d * .05f, y - .529f, .478f), V(0, y - .615f, .394f), .036f, .031f, 0xb59271);
                    if (j > 0)
                    {
                        r.extra.Ball(V(0, y - .278f, .471f), .077f, .27f, .069f, 0x0f090b, 9, 6);
                        r.extra.Ball(V(0, y - .11f, .547f), .084f, .071f, .063f, 0x191113);
                    }
                    for (int tooth = 0; tooth < 6; tooth++)
                    {
                        var from = V(d * .068f, y - .167f - tooth * .06f, .56f - tooth * .012f);
                        r.extra.Tube(from, from + V(-d * (.036f + Rand(j, tooth, 5) * .035f), -.076f, .021f), .012f, 0, 0xc6b99e, 4);
                    }
                    for (int spur = 0; spur < 4; spur++)
                    {
                        var start = V(d * .31f, y + .39f, .106f);
                        var outgrowth = V(d * (.39f + spur * .088f), y + .19f + Rand(j, spur, 4) * .61f, .24f);
                        r.extra.Tube(start, outgrowth, .018f, 0, 0x514134);
                        r.extra.Tube(outgrowth, outgrowth + V(.016f, -.17f * spur, -.038f), .009f, 0, 0x2a1b1b, 4);
                    }
                    r.extra.Tube(V(d * .061f, y - .08f, .35f), V(d * .05f, y - .392f, .46f), .044f, .019f, 0x3a1616);
                    for (int f = 0; f < 4; f++)
                        r.extra.Tube(V(.044f * d, y - .145f, .39f + f * .042f), V(.032f * d, y - .212f - f * .014f, .41f + f * .04f), .014f, 0, Bone, 4);
                }
                for (int n = 0; n < 2; n++)
                {
                    bool fore = n == 0;
                    var leg = fore ? (j < 0 ? r.left : r.right) : (j < 0 ? r.hindL : r.hindR);
                    float fat = bear ? 1.65f : small ? 1.35f : 1;
                    var a = V(0, -.31f, fore ? -.059f : .135f);
                    var b = V(0, -.56f, fore ? .014f : -.068f);
                    var e = V(0, -.83f, fore ? -.012f : -.015f);
                    leg.Ball(V(0, -.067f, .001f), .113f * fat, .245f, .152f * fat, c);
                    leg.Tube(Vector3.Zero, a, .117f * fat, .076f * fat, c);
                    leg.Tube(a, b, .076f * fat, .043f * fat, c);
                    leg.Tube(b,e,(bear?.074f:.043f)*fat,(bear?.063f:.032f)*fat,dark);
                    if(buck)
                    {
                        leg.Ball(b,.056f,.067f,.052f,Geo.Tint(c,.86f),5,3);
                        leg.Tube(Vector3.Lerp(b,e,.46f),e,.042f,.037f,fore ? 0x714734 : 0x61402e,5,false);
                    }
                    leg.Tube(e, V(0, -.92f, .043f), .038f * fat, .05f * fat, light);
                    if(wolf || bear || small)
                    {
                        float paw=bear ? .136f : .082f;
                        leg.Ball(V(0,-.889f,.061f),paw,.072f,paw*1.44f,dark,6,3);
                        for(int toe=-1;toe<=1;toe++)
                            leg.Ball(V(toe*paw*.61f,-.916f,.061f+paw),paw*.36f,.044f,.065f,Ink,5,2);
                    }
                    else leg.Ball(V(0,-.91f,.071f),.058f*fat,.052f,.086f*fat,Ink);
                }
            }
            // Keep the animated pivots intact while changing the silhouettes.
            if(small || k==K.Badger || k==K.Boar || k==K.MountainLion)
            {
                float height=k==K.Badger ? .59f : small ? .71f : k==K.Boar ? .81f : .94f;
                void Scale(Geo mesh,float sx,float sy,float sz)
                {
                    for(int i=0;i<mesh.Count;i++)
                    {
                        var p=mesh.pos[i];
                        mesh.pos[i]=V(p.X*sx,p.Y*sy,p.Z*sz);
                    }
                }
                Scale(g,1,height,1);
                Scale(h,1,k==K.Badger ? .81f : 1,small ? .68f : k==K.MountainLion ? .71f : 1);
                r.neck.Y*=height; r.shoulder.Y*=height; r.hip.Y*=height;
                foreach(var leg in new[]{r.left,r.right,r.hindL,r.hindR}) Scale(leg,1,height,1);
            }
            return r;
        }
        static Rig Turkey(Rig r)
        {
            r.neck = V(0, .84f, .25f);
            r.hip = V(.12f, .58f, 0);
            r.shoulder = r.hip;
            r.core.Ball(V(0, .74f, 0), .35f, .31f, .54f, 0x493831);
            for (int j = -6; j <= 6; j++)
            {
                var a = V(Sin(j * .209f), Cos(j * .209f), -.32f);
                r.core.Tube(V(0, .75f, -.34f), V(0, .75f, -.34f) + a * .72f, .035f, .081f, 0x745039, 5);
            }
            r.head.Tube(Vector3.Zero, V(0, .38f, .2f), .092f, .066f, Rust);
            r.head.Ball(V(0, .39f, .21f), .11f, .12f, .11f, Glass);
            r.head.Tube(V(0, .38f, .29f), V(0, .34f, .49f), .054f, 0, Brass);
            foreach (var g in new[] { r.hindL, r.hindR })
                g.Tube(Vector3.Zero, V(0, -.58f, 0), .03f, .018f, Honey);
            return r;
        }
    }
}

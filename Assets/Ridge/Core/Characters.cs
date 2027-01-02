using System;
using System.Numerics;
using static System.MathF;
using static Ridge.M;
namespace Ridge
{
    public static partial class Art
    {
        // The Warden wears the broken palisades it has torn down. The two arms
        // carry different weights, with a broad iron striking face on the right.
        static Rig Warden(Rig r)
        {
            const int oak=0x60402c, split=0xa97848, steel=0x42474b, edge=0x85817a, pit=0x19191d;
            var g=r.core;var h=r.head;
            r.neck=V(0,1.78f,.145f);r.shoulder=V(.415f,1.55f,.005f);r.hip=V(.177f,.9f,0);
            r.gaze=V(.079f,.105f,.246f);
            g.Tube(Up*.79f,Up*1.24f,.231f,.287f,oak,8);
            g.Tube(Up*1.14f,Up*1.67f,.27f,.45f,pit,8);
            g.Tube(Up*1.65f,r.neck+Up*.026f,.42f,.19f,steel,8);
            // Split timber breastplate with staggered lips and nail heads.
            for(int j=-3;j<=3;j++)
            {
                float x=j*.1f;
                var low=V(x*.71f,.94f+.04f*Abs(j),.26f-.012f*j*j);
                var high=V(x,1.63f-.028f*Abs(j),.45f-.017f*j*j);
                g.Tube(low,high,.057f,.082f,j%2==0?oak:0x795236,4);
                g.Tube(high,high+V(x*.16f,.045f+.12f*Rand(j,2,17),-.038f),.077f,.005f,split,4);
                g.Tube(high-Up*.108f,high-Up*.108f+Vector3.UnitZ*.079f,.019f,.025f,edge,5);
            }
            for(int j=0;j<2;j++)g.Tube(Up*(.93f+j*.16f),Up*(1+j*.16f),.31f+j*.03f,.31f+j*.03f,steel,9);
            g.Box(V(0,1.05f,.35f),.165f,.16f,.066f,Rust);
            g.Box(V(0,1.05f,.386f),.094f,.086f,.02f,pit);
            h.Tube(V(0,-.135f,.045f),V(0,.286f,.012f),.168f,.214f,pit,8);
            h.Tube(Up*.179f,Up*.327f,.249f,.146f,steel,8);
            h.Box(V(0,.18f,.197f),.443f,.069f,.158f,edge);
            h.Box(V(0,.096f,.217f),.359f,.089f,.049f,0x100f11);
            h.Box(V(0,-.03f,.18f),.33f,.147f,.1f,steel);
            for(int j=-2;j<=2;j++)
                h.Tube(V(j*.065f,.062f,.242f),V(j*.049f,-.122f,.224f),.023f,.012f,j%2==0?edge:Rust,4);
            h.Box(V(0,.117f,.258f),.048f,.135f,.038f,steel);
            for(int s=-1;s<=1;s+=2)
            {
                h.Box(V(s*.199f,.03f,.112f),.061f,.268f,.21f,steel);
                h.Box(V(s*.079f,.105f,.244f),.106f,.032f,.015f,0xca4b18);
                var arm=s<0?r.left:r.right;
                var leg=s<0?r.hindL:r.hindR;
                // Shattered beams protruding from the back silhouette.
                for(int n=0;n<3;n++)
                {
                    var a=V(s*(.15f+.095f*n),1.35f,-.231f);
                    var b=a+V(s*(.068f+n*.037f),.79f-.103f*n+(s<0?.095f:0),-.128f);
                    g.Tube(a,b,.08f,.068f,oak,4);
                    g.Tube(b,b+V(.036f*s,.135f,-.025f),.069f,.002f,split,4);
                }
                arm.Ball(Vector3.Zero,.253f,.231f,.304f,oak,7,4,.16f);
                for(int n=0;n<3;n++)
                {
                    var at=V(s*(.025f+.057f*n),.162f-.077f*n,-.014f);
                    arm.Box(at,.427f-n*.04f,.106f,.56f-.047f*n,n==1?Rust:steel);
                    arm.Tube(at+V(.054f*s,.016f,.014f),at+V(.302f*s,.267f-.038f*n,-.094f*n),.068f,.006f,edge,5);
                }
                var elbow=V(s*.087f,-.493f,-.054f);
                var fist=V(s*.108f,-.952f,.215f);
                arm.Tube(Vector3.Zero,elbow,.158f,.111f,oak);
                arm.Tube(elbow,fist,.169f,.135f,steel,7);
                for(int n=0;n<3;n++)
                {
                    var at=Vector3.Lerp(elbow,fist,.19f+n*.28f);
                    arm.Tube(at,at+V(0,-.047f,.024f),.18f,.18f,n==1?Rust:edge,7);
                }
                if(s>0)
                {
                    arm.Box(fist,.417f,.35f,.46f,steel);
                    arm.Box(fist+V(0,-.149f,.01f),.445f,.115f,.481f,edge);
                    for(int j=-1;j<=1;j++)
                        arm.Tube(fist+V(.126f*j,-.14f,.105f),fist+V(.126f*j,-.325f,.132f),.054f,.008f,pit,4);
                }
                else
                {
                    arm.Ball(fist,.15f,.17f,.18f,oak);
                    for(int j=-1;j<=1;j++)arm.Tube(fist+V(.082f*j,-.06f,.062f),fist+V(.073f*j,-.26f,.16f),.049f,.018f,edge,5);
                }
                var knee=V(s*.04f,-.411f,.091f);
                leg.Tube(Vector3.Zero,knee,.165f,.127f,oak);
                leg.Tube(knee,V(s*.048f,-.803f,-.041f),.145f,.106f,steel,7);
                leg.Box(knee+V(0,0,.086f),.221f,.228f,.157f,edge);
                leg.Box(V(s*.04f,-.801f,.044f),.28f,.183f,.445f,pit);
                leg.Box(V(s*.04f,-.785f,.206f),.295f,.143f,.143f,steel);
            }
            return r;
        }

        static Rig Wechuge(Rig r)
        {
            const int hide=0x503326, mane=0x281d1a, muzzle=0x906047, gum=0x562021, tip=0xf0dfb9;
            var g=r.core;var h=r.head;
            r.neck=V(0,1.69f,.322f);r.shoulder=WechugeThrow.Shoulder;r.hip=V(.135f,.929f,-.11f);
            r.gaze=V(.109f,.126f,.214f);
            g.Tube(r.hip*V(0,1,1)-Up*.15f,V(0,1.47f,.027f),.18f,.319f,hide,8);
            g.Ball(V(0,1.57f,-.122f),.46f,.49f,.42f,mane,9,6,.19f);
            g.Tube(V(0,1.65f,-.2f),r.neck,.33f,.214f,hide,8);
            // Three staggered ridges of hackles from the nape down the spine.
            for(int j=-1;j<=1;j++)
                for(int n=0;n<6;n++)
                {
                    float u=n/5f;
                    var at=V(j*(.15f-.051f*u),1.834f-.56f*u,-.05f-.247f*Sin(PI*.8f*u));
                    g.Tube(at,at+V(.078f*j,.38f-.55f*u-.082f*Abs(j),-.353f),.139f,0,n%2==0?0x36251f:0x5b3926,5);
                }
            h.Ball(V(0,.047f,.024f),.244f,.24f,.212f,hide,8,5,.17f);
            h.Loft(muzzle,0x55332a,(.083f,.046f,.167f,.099f),(.251f,.034f,.145f,.1f),(.396f,.012f,.113f,.065f));
            h.Ball(V(0,.054f,.373f),.113f,.063f,.068f,0x191417,7,4);
            h.Ball(V(0,-.071f,.241f),.138f,.114f,.128f,0x1c1013);
            h.Tube(V(0,-.089f,.132f),V(0,-.167f,.338f),.129f,.083f,hide,7);
            h.Ball(V(0,-.114f,.305f),.078f,.02f,.078f,gum);
            for(int j=-2;j<=2;j++)h.Tube(V(j*.036f,-.032f,.344f),V(j*.035f,-.084f-.019f*Abs(j),.344f),.018f,.002f,tip,5);
            for(int s=-1;s<=1;s+=2)
            {
                h.Tube(V(s*.166f,.171f,0),V(s*.34f,.268f,-.18f),.091f,.003f,mane,5);
                h.Ball(V(.099f*s,.129f,.167f),.089f,.051f,.058f,0x181213);
                h.Tube(V(.03f*s,.144f,.205f),V(.217f*s,.229f,.099f),.04f,.07f,mane);
                // Aged ivory curves forward past the nose and hooks back.
                var root=V(s*.096f,-.129f,.272f);
                var curve=V(s*.173f,-.087f,.399f);
                var hook=V(s*.203f,.039f,.447f);
                h.Tube(root,curve,.059f,.051f,0xab8051,7);
                h.Tube(curve,hook,.051f,.033f,Bone,7);
                h.Tube(hook,V(s*.188f,.19f,.392f),.033f,.002f,tip,7);
                for(int j=0;j<6;j++)
                {
                    var start=V(s*(.124f+.053f*j),1.883f-j*.047f,.086f);
                    var end=start+V(s*(.089f+.043f*Sin(j*2)),j%2==0?-.48f:-.59f,.182f);
                    g.Tube(start,end,.13f,0,j%3==0?0x68442d:mane,5);
                    h.Tube(V(s*.157f,.176f-.039f*j,.06f),V(s*(.36f-.024f*j),.055f-.069f*j,-.044f),.072f,0,j%2==0?hide:mane,5);
                }
                var arm=s<0?r.left:r.right;
                var leg=s<0?r.hindL:r.hindR;
                var elbow=V(.091f*s,-.57f,-.139f);
                var paw=WechugeThrow.Paw*V(s,1,1);
                arm.Ball(Vector3.Zero,.18f,.221f,.229f,mane,7,4,.22f);
                arm.Tube(Vector3.Zero,elbow,.145f,.082f,hide,7);
                arm.Tube(elbow,paw,.124f,.062f,hide);
                for(int j=0;j<4;j++)
                {
                    var at=Vector3.Lerp(Vector3.Zero,elbow,j*.22f);
                    arm.Tube(at,at+V(.145f*s,-.31f,-.109f),.103f,0,j%2==0?mane:hide,5);
                }
                arm.Ball(paw,.114f,.13f,.109f,0x39251f);
                for(int j=-1;j<=2;j++)
                {
                    var knuckle=paw+V((j-.5f)*.051f,-.073f,.036f);
                    var bend=knuckle+V((j-.5f)*.018f,-.112f,.072f);
                    arm.Tube(knuckle,bend,.039f,.025f,hide,5);
                    arm.Tube(bend,bend+V(0,-.098f,.116f),.027f,0,tip,5);
                }
                var knee=V(.042f*s,-.376f,.085f);
                var hock=V(.071f*s,-.677f,-.103f);
                leg.Tube(Vector3.Zero,knee,.125f,.088f,hide);
                leg.Tube(knee,hock,.085f,.055f,mane);
                leg.Tube(hock,V(.085f*s,-.864f,.103f),.061f,.078f,hide);
                for(int j=-1;j<=1;j++)leg.Tube(V(.072f*s+.05f*j,-.839f,.086f),V(.072f*s+.061f*j,-.91f,.257f),.042f,.012f,Bone,5);
            }
            return r;
        }

        static Rig Horror(K k, Rig r)
        {
            if(k==K.Warden)return Warden(r);
            if(k==K.Wechuge)return Wechuge(r);
            if(k==K.Mothman || k==K.Tempest)return FlyingHorror(r,k==K.Mothman);
            bool longman = k == K.Longman, mimic = k == K.Mimic, watch = k == K.Watcher, burrow = k == K.Burrower;
            int c = k == K.Wendigo ? 0x524941 : k == K.Silbon ? 0x553930 : longman ? 0x272324 : watch ? 0x393e32 : mimic ? 0x784432 : burrow ? 0x533832 : 0xb5a78d;
            int pale = watch ? 0x76745c : 0xcabc99;
            r.neck = V(0, 1.83f, .09f);
            r.shoulder = V(.249f, 1.63f, .03f);
            r.hip = V(.116f, .99f, 0);
            var g = r.core;
            var h = r.head;
            if (k>=K.Raker && k!=K.Hidebehind)
            {
                c=k==K.Raker?0x682e21:k==K.Widow?0x281c30:0x46382e;
                pale=k==K.Widow?0xd1c2ad:0xba966c;
                for(int side=-1;side<=1;side+=2)
                {
                    if(k==K.Widow)
                    {
                        for(int j=0;j<4;j++)
                        {
                            var knee=V(side*(.78f+j*.049f),1.71f-.25f*j,-.53f+.32f*j);
                            g.Tube(V(0,1.27f,-.17f),knee,.084f,.045f,0x442a38);
                            g.Tube(knee,knee+V(side*.32f,-.99f,.46f),.048f,.009f,pale);
                            h.Ball(V(.046f*side,.016f+j*.054f,.178f),.032f,.032f,.032f,0xc72121);
                        }
                    }
                    if(k==K.Raker)
                    {
                        var hand=side<0?r.left:r.right;
                        for(int j=0;j<4;j++)hand.Tube(V(side*.054f*j,-.72f,.12f),V(side*.077f*j,-1.18f,.56f),.033f,.004f,Bone,5);
                        h.Tube(V(side*.125f,.12f,0),V(side*.34f,.28f,-.34f),.08f,0,Ink);
                    }
                    if(k==K.Bellwether)
                    {
                        for(int j=0;j<9;j++)
                        {
                            Vector3 Horn(float f)=>V(side*(.21f+.165f*Cos(f)),.17f+.196f*Sin(f),-.04f+f*.043f);
                            h.Tube(Horn(j*.61f),Horn((j+1)*.61f),.084f-j*.008f,.076f-j*.008f,pale);
                        }
                        g.Tube(V(0,1.55f,.24f),V(0,1.33f,.26f),.073f,.18f,Brass);
                        g.Ball(V(0,1.31f,.27f),.046f,.072f,.046f,Ink);
                    }
                }
            }
            if (k==K.HollowKing)
            {
                c=0x251519;
                pale=0xb9a38d;
                r.neck=V(-.088f,1.76f,.19f);
                for(int i=0;i<9;i++)
                {
                    var at=V(.076f*Sin(i*.62f),1.02f+.087f*i,-.118f-.08f*Sin(i*.4f));
                    g.Tube(at,at+V(-.023f,.114f,-.093f),.078f,.023f,Bone,5);
                }
                h.Ball(V(0,-.134f,.117f),.115f,.179f,.084f,Ink);
                h.Box(V(0,-.296f,.138f),.214f,.049f,.133f,pale);
                for(int i=-3;i<=3;i++)
                {
                    float x=i*.034f;
                    h.Tube(V(x,-.276f,.2f),V(x,-.208f+.034f*Sin(i*11),.21f),.016f,.002f,Bone,5);
                    h.Tube(V(x,.214f,.011f),V(x*2,.344f+.113f*Sin(i*7),-.087f),.038f,.003f,0x875d39,5);
                }
                g.Ball(V(-.27f,1.69f,-.034f),.186f,.154f,.183f,c);
            }
            if (k == K.Silbon)
            {
                h.Tube(Up*.23f, Up*.26f, .46f,.44f,0x70532e,14);
                h.Tube(Up*.26f, Up*.45f, .24f,.14f,0x876946,10);
                g.Ball(V(.21f,1.36f,-.21f),.24f,.43f,.21f,Bark);
                for (int j=0;j<4;j++)
                    g.Tube(V(.2f,1.4f,-.19f), V(.11f*j,1.91f-.08f*j,-.37f),.035f,.044f,Bone);
            }
            if (k == K.Wendigo)
            {
                StagSkull(h);
                pale=0x998269;
                for(int j=-1;j<=1;j+=2)
                {
                    var fork=V(.33f*j,.46f,-.1f);
                    h.Tube(V(.09f*j,.17f,0),fork,.06f,.036f,0x624638);
                    h.Tube(fork,fork+V(.21f*j,.29f,-.11f),.04f,0,Bone);
                    h.Tube(fork,fork+V(-.03f*j,.25f,.06f),.033f,0,Bone);
                }
            }
            if (k==K.Hidebehind)
            {
                c=0x211a17;
                pale=0x30241d;
                r.shoulder=V(.132f,1.65f,.02f);
                for(int i=0;i<13;i++)
                {
                    float x=(i-6)*.025f;
                    h.Tube(V(x,.22f,.052f),V(x*1.24f,-.31f-.15f*Sin(i*4),.147f),
                        .036f,0,i%2==0?c:Ink,4);
                }
            }
            if (burrow)
            {
                r.neck = V(0, .57f, .44f);
                r.shoulder = V(.29f, .52f, .34f);
                r.hip = V(.26f, .51f, -.35f);
                for (int j = 0; j < 6; j++)
                    g.Ball(V(0, .43f, j * .17f - .49f), .41f - Abs(3 - j) * .043f, .35f, .19f, TintC(c, j));
                h.Ball(V(0, 0, .09f), .36f, .27f, .22f, Ink);
                for (int i = 0; i < 16; i++)
                {
                    var v = V(Cos(i * Turn / 16) * .277f, Sin(i * Turn / 16) * .235f, .135f);
                    h.Tube(v, v * .56f + V(0, 0, .275f), .049f, 0, Bone, 5);
                }
                foreach (var leg in new[] { r.left, r.right, r.hindL, r.hindR })
                {
                    float x = leg == r.left || leg == r.hindL ? -1 : 1;
                    leg.Tube(Vector3.Zero, V(.39f * x, .16f, .15f), .135f, .053f, c);
                    leg.Tube(V(.39f * x, .16f, .15f), V(.54f * x, -.52f, .28f), .065f, 0, pale);
                }
                return r;
            }
            if (longman)
                r.size = 1.62f;
            if (mimic)
                r.size = .94f;
            g.Tube(V(0, .97f, 0), V(0, 1.3f, -.072f), .15f, .103f, Ink);
            g.Tube(V(0, 1.25f, -.066f), V(0, 1.66f, .017f), .098f, .26f, c, 8);
            g.Tube(V(0, 1.66f, .017f), r.neck, .24f, .074f, c, 8);
            for (int i = 0; i < 7; i++)
                for (int j = -1; j <= 1; j += 2)
                {
                    float y = 1.27f + i * .051f;
                    g.Tube(V(j * (.13f + i * .018f), y + .052f, .043f), V(j * .028f, y, .09f + i * .017f), .021f, .012f, k==K.Hidebehind ? Ink : watch || longman ? 0x484138 : 0x88644d, 5);
                }
            h.Ball(V(0, .076f, .028f), .14f, .198f, .152f, mimic ? Ink : pale, 8, 5, .15f);
            h.Ball(V(0, -.011f, .154f), .052f, k == K.Whistler ? .097f : .044f, .032f, Ink);
            if (watch)
            {
                for (int branch = 0; branch < 10; branch++)
                {
                    float f = branch * 2.39f;
                    Vector3 a = V(0, .04f, .03f), b = V(Cos(f) * .46f, Sin(f) * .52f + .1f, -.11f);
                    h.Tube(a, b, .038f, .011f, 0x343027, 5);
                    h.Tube(b, b + V(.15f * Cos(f - .44f), .14f * Sin(f - .44f), .055f), .019f, 0, 0x6c654c, 4);
                }
            }
            if (k == K.Whistler)
            {
                for (int j = -1; j <= 1; j += 2)
                {
                    h.Tube(V(j * .089f, .045f, .141f), V(.048f * j, -.26f, .127f), .038f, .015f, 0xb7a489);
                    h.Tube(V(.048f * j, -.26f, .127f), V(0, -.314f, .093f), .022f, .024f, 0xb7a489);
                }
                h.Ball(V(0, -.095f, .126f), .064f, .182f, .046f, 0x110c0e);
            }
            if (longman)
            {
                for (int n = 0; n < 11; n++)
                {
                    var col = 0x252023;
                    var start = V(Cos(n * 2.4f) * .141f, .12f, Sin(n * 2.4f) * .112f);
                    h.Tube(start, start + V(.03f, -.36f - .46f * Rand(n, 0, 11), .014f), .019f, .002f, col, 4);
                }
            }
            if (mimic)
            {
                h.Tube(V(0, .19f, .01f), V(0, .255f, .01f), .17f, .126f, Rust);
                h.Box(V(0, .18f, .147f), .26f, .023f, .22f, Rust);
            }
            for (int j = -1; j <= 1; j += 2)
            {
                float d = j;
                h.Ball(V(d * .065f, .117f, .151f), .052f, .044f, .034f, Ink);
                h.Ball(V(d * .065f, .112f, .18f), .012f, .009f, .008f, k==K.Hidebehind ? 0xffbf52 : watch ? 0xfff8cf : 0xfb8042);
                if (watch || longman)
                    for (int i = 0; i < 4; i++)
                    {
                        var v = V(d * (.147f + i * .076f), .44f + .18f * Sin(i * 2.7f), i * .067f - .14f);
                        h.Tube(V(d * .09f, .13f, .008f), v, .023f, 0, darkwood, 5);
                    }
                var arm = d < 0 ? r.left : r.right;
                var leg = d < 0 ? r.hindL : r.hindR;
                var elbow = V(.089f * d, -.53f, -.122f);
                var wrist = V(.15f * d, -1.08f, .24f);
                if(k==K.Hidebehind) { elbow=V(.03f*d,-.65f,0); wrist=V(0,-1.28f,.08f); }
                if (k==K.HollowKing) { elbow*=1.42f; wrist=V(.23f*d,-1.35f+.08f*d,.29f); }
                arm.Tube(Vector3.Zero, elbow, .086f, .041f, c);
                arm.Tube(elbow, wrist, .055f, .027f, c);
                arm.Ball(wrist, .066f, .086f, .052f, Ink);
                for (int i = -2; i <= 2; i++)
                    arm.Tube(wrist + V(i * .021f, 0, 0), wrist + V(i * .044f, -.27f + Abs(i) * .034f, .092f), .019f, 0, pale, 5);
                var knee = V(.04f * d, -.49f, .11f);
                leg.Tube(Vector3.Zero, knee, .101f, .046f, Ink);
                leg.Tube(knee, V(0, -.95f, -.07f), .064f, .031f, c);
                leg.Ball(V(0, -.94f, .038f), .061f, .067f, .162f, Ink);
            }
            return r;
        }
        const int darkwood = 0x352725;
        static int TintC(int c, int j) => Geo.Tint(c, 1 + j * .055f);
        public static Geo Hand(bool left, float grip, float trigger = -1, bool thumb = false)
        {
            var g = new Geo();
            int c = 0x815335;
            g.Ball(V(0, 0, -.014f), .059f, .042f, .086f, c, 8);
            g.Box(V(0, .026f, -.031f), .091f, .018f, .075f, 0x4b3729);
            g.Tube(V(0, 0, -.132f), V(0, 0, -.085f), .064f, .063f, 0x36372e, 9);
            for (int i = 0; i < 4; i++)
            {
                float x = (i - 1.5f) * .026f;
                float curl = i == (left ? 3 : 0) && trigger >= 0 ? trigger : grip;
                var a = V(x, .009f, .028f);
                float length = i==0 || i==3 ? .89f : 1;
                Vector3 Joint(float f, float size) => V(x*.028f*(1-curl),-Sin(f*curl)*size,Cos(f*curl)*size)*length;
                var b = a + Joint(1.18f,.042f);
                var tip = b + Joint(2.47f,.032f);
                g.Tube(a,b,.015f,.014f,c);
                g.Tube(b,tip,.014f,.012f,c);
                g.Tube(tip,tip+Joint(3.66f,.024f),.012f,.01f,0x453127);
            }
            float side = left ? 1 : -1;
            g.Tube(V(.034f * side, 0, -.061f), thumb || grip>.55f ? V(.023f * side, -.052f, .026f) : V(.075f * side, -.018f, .024f), .022f, .016f, c);
            return g;
        }
        public static Geo RangerHead(int variant)
        {
            var g=new Geo();
            int skin=variant==2 ? 0x905636 : variant==3 ? 0xc58b5e : 0xcd9065;
            int hair=variant==1 ? 0x69391e : variant==3 ? 0x695648 : 0x3c281e;
            int cap=variant==0 ? 0x5f6e43 : variant==1 ? 0xa74623 : variant==2 ? 0x345651 : 0x79603d;
            // Flat cheek planes, a tapered jaw and a short bill under the patch.
            g.Tube(V(0,-.184f,.021f),V(0,-.061f,0),.098f,.144f,skin,9);
            g.Tube(V(0,-.061f,0),V(0,.069f,0),.145f,.14f,skin,9);
            g.Ball(V(0,-.033f,-.055f),.151f,.141f,.124f,hair,8,4);
            g.Tube(V(0,.016f,0),V(0,.134f,-.015f),.172f,.136f,cap,10);
            g.Tube(V(0,.133f,-.015f),V(0,.159f,-.023f),.137f,.053f,cap,10);
            g.Tube(V(0,.012f,0),V(0,.043f,0),.177f,.17f,Geo.Tint(cap,.71f),10,false);
            g.Ball(V(0,.013f,.157f),.157f,.017f,.131f,cap,10,2);
            g.Box(V(0,.075f,.154f),.096f,.064f,.015f,0xd3a55a);
            g.Tri(V(-.033f,.055f,.164f),V(.033f,.055f,.164f),V(0,.099f,.164f),Pine);
            for(int i=-1;i<=1;i+=2)
            {
                g.Ball(V(i*.141f,-.062f,-.008f),.028f,.045f,.031f,skin,5,3);
                g.Box(V(i*.128f,-.03f,.042f),.031f,.108f,.068f,hair);
                g.Tube(V(i*.085f,-.006f,.116f),V(i*.024f,-.016f,.145f),.009f,.014f,hair,4);
                g.Ball(V(i*.056f,-.043f,.13f),.028f,.013f,.012f,0xf4d8a7,5,3);
                g.Box(V(i*.051f,-.045f,.141f),.019f,.022f,.011f,Ink);
                g.Tri(V(i*.108f,-.051f,.105f),V(i*.061f,-.072f,.14f),V(i*.104f,-.101f,.09f),Geo.Tint(skin,.84f));
                g.Tube(V(i*.126f,-.075f,.037f),V(i*.072f,-.14f,.103f),.021f,.039f,hair,5);
            }
            g.Tube(V(0,-.031f,.137f),V(0,-.092f,.162f),.013f,.026f,Geo.Tint(skin,1.12f),5);
            g.Tube(V(0,-.124f,.052f),V(0,-.213f,.065f),.109f,.073f,hair,8);
            g.Box(V(0,-.13f,.156f),.085f,.012f,.015f,Ink);
            return g;
        }
        public static Geo RangerJacket(int coat)
        {
            var g=new Geo();
            int trim=Geo.Tint(coat,1.43f);
            g.Tube(V(0,-.82f,-.054f),V(0,-.38f,-.044f),.196f,.245f,coat,9);
            g.Ball(V(0,-.32f,-.036f),.307f,.14f,.202f,trim,8,4);
            g.Tube(V(0,-.305f,0),V(0,-.155f,0),.161f,.092f,0x956344,7);
            g.Tube(V(0,-.326f,0),V(0,-.21f,-.019f),.199f,.167f,0xb0582e,8);
            g.Tri(V(-.125f,-.29f,.166f),V(.142f,-.29f,.157f),V(.034f,-.511f,.216f),0xcb6231);
            for(int i=-1;i<=1;i+=2)
            {
                g.Tube(V(.174f*i,-.237f,-.14f),V(.153f*i,-.28f,.127f),.038f,.046f,Bark,5);
                g.Tube(V(.153f*i,-.28f,.127f),V(.135f*i,-.688f,.107f),.046f,.029f,Bark,5);
                g.Box(V(.148f*i,-.408f,.171f),.076f,.052f,.017f,Brass);
                g.Box(V(.093f*i,-.579f,.152f),.115f,.123f,.056f,trim);
                g.Box(V(.093f*i,-.538f,.182f),.121f,.046f,.021f,coat);
                g.Box(V(.093f*i,-.548f,.195f),.018f,.016f,.01f,Brass);
                g.Box(V(.188f*i,-.748f,.054f),.115f,.149f,.139f,0x66432c);
                g.Box(V(.188f*i,-.713f,.118f),.116f,.052f,.034f,0xa06a3f);
            }
            g.Tube(V(0,-.8f,-.049f),V(0,-.714f,-.049f),.217f,.215f,0x422f24,10);
            g.Box(V(0,-.752f,.167f),.102f,.064f,.032f,Brass);
            g.Box(V(0,-.752f,.19f),.064f,.033f,.02f,Ink);
            return g;
        }
        public static Geo HikingBoot()
        {
            var g=new Geo();
            g.Box(V(0,-.04f,.047f),.166f,.053f,.319f,Ink);
            g.Box(V(0,.023f,.04f),.158f,.101f,.282f,Bark);
            g.Box(V(0,.006f,.161f),.161f,.074f,.073f,Coal);
            g.Tube(Vector3.Zero,Up*.18f,.098f,.085f,0x51321e,7);
            for(int n=0;n<3;n++) g.Box(V(0,.064f+.039f*n,.093f),.117f,.012f,.016f,Honey);
            return g;
        }
        public static Geo Pack()
        {
            var g = new Geo();
            g.Box(V(0, 0, 0), .4f, .47f, .21f, 0x4f553b);
            g.Ball(V(0, .21f, 0), .232f, .071f, .133f, 0x828065);
            g.Box(V(0, -.05f, -.125f), .32f, .226f, .11f, 0x6d704f);
            for (int i = -1; i <= 1; i += 2)
            {
                g.Box(V(.118f * i, 0, -.161f), .04f, .432f, .048f, Bark);
                g.Box(V(.118f * i, .022f, -.197f), .062f, .054f, .016f, Brass);
            }
            g.Tube(V(-.257f, .314f, 0), V(.257f, .314f, 0), .086f, .086f, Cloth, 10);
            return g;
        }
        public static Geo Tool(I item)
        {
            var g = new Geo();
            if(item==I.Camera)
            {
                g.Box(Vector3.Zero,.31f,.18f,.115f,0x352821);
                g.Box(Up*.07f,.32f,.045f,.12f,0xb3a58a);
                g.Box(V(-.06f,.105f,0),.085f,.044f,.072f,Ink);
                g.Tube(V(0,0,.05f),V(0,0,.15f),.072f,.083f,Ink,12);
                g.Tube(V(0,0,.15f),V(0,0,.16f),.059f,.054f,0x477a85,12);
                return g;
            }
            if (Catalog.Pick(item) || item == I.Sickle)
            {
                g.Tube(V(0,-.21f,0),Up*.46f,.033f,.041f,Honey,9);
                if(Catalog.Pick(item))
                {
                    g.Box(Up*.43f,.115f,.109f,.14f,Iron);
                    if(item==I.IronPick)
                    {
                        g.Tube(Up*.27f,Up*.4f,.044f,.055f,Brass,8);
                        g.Box(V(0,.356f,-.34f),.17f,.046f,.16f,Iron);
                    }
                    for(int j=-1;j<=1;j+=2)g.Tube(Up*.46f,V(0,.33f,j*.41f),.068f,.009f,0x7b8189,5);
                }
                else for(int j=0;j<11;j++)
                {
                    Vector3 Edge(float a)=>V(0,.42f+.21f*Sin(a),.19f-.19f*Cos(a));
                    g.Tube(Edge(j*.34f),Edge((j+1)*.34f),.042f-.003f*j,.039f-.003f*j,0xb7c1c9,5);
                }
            }
            else if (item == I.Club)
            {
                g.Tube(-Up*.21f,Up*.53f,.034f,.048f,Honey,7);
                g.Ball(Up*.48f,.104f,.149f,.128f,0x675e58,7,4);
                for(int j=0;j<4;j++)g.Tube(Up*(.42f+j*.033f),Up*(.443f+j*.033f),.127f,.127f,Bark,8);
            }
            else if (Catalog.Spear(item))
            {
                g.Tube(V(0, 0, -.62f), V(0, 0, 1.06f), .022f, .017f, Honey, 9);
                for (int n = 0; n < 9; n++)
                    g.Tube(V(0, 0, .89f + n * .019f), V(0, 0, .906f + n * .019f), .024f, .024f, n % 2 == 0 ? Cloth : Bark);
                if(item==I.Pike)
                {
                    g.Tube(V(-.21f,0,1.06f),V(.21f,0,1.06f),.032f,.032f,Brass,7);
                    g.Tube(V(0,0,.78f),V(0,0,.9f),.029f,.027f,Rust,8);
                }
                g.Tube(V(0, 0, 1.03f), V(0, 0, 1.16f), .02f, .062f, Iron, 4);
                g.Tube(V(0, 0, 1.16f), V(0, 0, 1.48f), .062f, 0, 0xd3d6cd, 4);
            }
            else if (item == I.Rod)
            {
                g.Tube(V(0,-.14f,-.16f),V(0,.14f,.18f),.03f,.025f,Honey);
                g.Tube(V(0,.14f,.18f),V(0,.63f,1.74f),.024f,.007f,Bark);
                g.Tube(V(-.056f,-.03f,.09f),V(.056f,-.03f,.09f),.067f,.067f,Brass,10);
                for (int i=0;i<5;i++) g.Ball(V(0,.14f+.115f*i,.19f+.366f*i),.02f,.02f,.02f,Iron);
            }
            else if (Catalog.Axe(item) || item == I.Torch)
            {
                g.Tube(V(0, -.22f, 0), V(0, .49f, .072f), .027f, .021f, Honey, 9);
                for (int i = 0; i < 14; i++)
                    g.Tube(V(0, -.105f + i * .013f, .011f + i * .0013f), V(0, -.096f + i * .013f, .012f + i * .0013f), .028f, .028f, Bark);
                if (item == I.Torch)
                {
                    g.Tube(V(0, .314f, .052f), V(0, .51f, .07f), .045f, .08f, 0x362827);
                    g.Tube(V(0, .51f, .07f), V(0, .763f, .09f), .081f, 0, 0xffad37);
                }
                else
                {
                    if (item != I.Axe)
                    {
                        g.Tube(V(0,.22f,.044f),V(0,.4f,.063f),.034f,.032f,item == I.SteelAxe ? Brass : Iron);
                        g.Box(V(0,.422f,-.069f),.087f,.113f,.14f,Iron);
                        if (item == I.SteelAxe) g.Box(V(0,.41f,-.147f),.053f,.18f,.04f,0xbdcace);
                    }
                    g.Box(V(0, .428f, .032f), .079f, .095f, .139f, Iron);
                    for (int i = -1; i <= 1; i += 2)
                    {
                        var x = i * .038f;
                        var a = V(x, .385f, .067f);
                        var b = V(x, .475f, .067f);
                        var c = V(x * .43f, .49f, .234f);
                        var d = V(x * .43f, .305f, .216f);
                        g.Quad(a, b, c, d, 0x4c5556);
                        g.Quad(c, d, V(0, .295f, .252f), V(0, .487f, .267f), 0xb8b7a4);
                        g.Quad(b, c, V(0, .49f, .234f), V(0, .475f, .067f), 0x727675);
                        g.Ball(V(x, .431f, .051f), .004f, .01f, .01f, Brass);
                    }
                }
            }
            else if (item == I.Knife)
            {
                g.Box(Vector3.Zero, .041f, .145f, .053f, Bark);
                g.Box(V(0, .086f, 0), .06f, .018f, .093f, Brass);
                g.Tube(V(0, .1f, 0), V(0, .362f, .029f), .041f, 0, 0xaaaead, 4);
            }
            else if (item == I.Bow)
            {
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    var a = Vector3.Zero;
                    for (int j = 1; j <= 12; j++)
                    {
                        float u = j / 12f;
                        var b = V(0, sign * .816f * u, -.278f * u * u + .047f * Sin(PI * u));
                        g.Tube(a, b, .024f - .015f * u, .023f - .015f * u, j < 3 ? Bark : Honey);
                        a = b;
                    }
                }
            }
            else if(item==I.Crossbow)
            {
                g.Box(V(0,-.037f,-.14f),.075f,.135f,.32f,Bark);
                g.Box(V(0,.022f,.27f),.095f,.086f,.71f,Honey);
                for(int sign=-1;sign<=1;sign+=2)
                {
                    g.Box(V(.029f*sign,.068f,.28f),.023f,.025f,.67f,Iron);
                    g.Tube(V(0,.036f,.57f),V(sign*.31f,.05f,.545f),.039f,.028f,Bark,6);
                    g.Tube(V(sign*.31f,.05f,.545f),V(sign*.53f,.076f,.407f),.029f,.013f,Honey,6);
                    g.Tube(V(sign*.51f,.072f,.422f),V(sign*.54f,.078f,.397f),.019f,.016f,Brass,6);
                }
                g.Box(V(0,.094f,.61f),.013f,.04f,.018f,Ink);
            }
            else if (Catalog.Gun(item))
            {
                int walnut=item==I.TrailRifle ? 0xa77742 : item==I.Lever ? 0x602f20 : item==I.Single ? 0x926748 : 0x74452b;
                g.Box(V(0, -.055f, -.195f), .068f, .125f, .32f, walnut);
                g.Box(V(0,-.055f,-.355f),.069f,.132f,.023f,Coal);
                g.Box(V(0, .016f, .236f), .075f, .075f, .58f, 0x75442d);
                g.Box(V(0, .066f, .115f), .069f, .097f, .254f, Coal);
                g.Tube(V(0, .081f, .218f), V(0, .081f, .935f), .023f, .016f, Iron, 10);
                g.Box(V(0, .106f, .896f), .009f, .052f, .019f, Ink);
                if(item==I.Lever)
                {
                    g.Box(V(0,.063f,.126f),.079f,.105f,.212f,Brass);
                    g.Tube(V(0,.04f,.38f),V(0,.04f,.85f),.016f,.016f,Coal);
                    for(int j=0;j<10;j++)
                    {
                        Vector3 Ring(float u)=>V(0,-.04f+.047f*Cos(u),.025f+.113f*Sin(u));
                        g.Tube(Ring(j*Turn/10),Ring((j+1)*Turn/10),.009f,.009f,Iron,5);
                    }
                }
                else if(item==I.Single)
                {
                    g.Tube(V(0,.081f,.19f),V(0,.081f,.94f),.032f,.023f,Coal,10);
                    g.Tube(V(-.049f,.054f,.19f),V(.049f,.054f,.19f),.035f,.035f,Brass,8);
                    g.Box(V(0,.116f,.069f),.018f,.018f,.097f,Iron);
                }
                else if(item==I.TrailRifle)
                {
                    g.Box(V(0,.02f,.406f),.082f,.081f,.32f,walnut);
                    g.Box(V(0,.044f,.497f),.087f,.118f,.028f,Coal);
                    g.Tube(V(.031f,.076f,.08f),V(.09f,.046f,.08f),.012f,.012f,Iron);
                    g.Ball(V(.09f,.046f,.08f),.021f,.021f,.021f,Coal);
                }
                else if (item == I.Shotgun)
                {
                    g.Tube(V(0, .041f, .283f), V(0, .041f, .884f), .02f, .017f, Coal);
                    for (int k = 0; k < 10; k++)
                        g.Box(V(0, .024f, .29f + k * .023f), .078f, .081f, .014f, Bark);
                }
                else
                {
                    g.Box(V(0, .13f, .1f), .038f, .05f, .156f, Iron);
                    // Opaque coated lenses sit behind the live stereo overlay.
                    g.Tube(V(0,.174f,-.082f),V(0,.174f,-.076f),.048f,.048f,0x142934,16);
                    g.Tube(V(0,.174f,.268f),V(0,.174f,.274f),.053f,.053f,0x233e45,16);
                    g.Box(V(-.012f,.194f,-.083f),.028f,.004f,.001f,0x658996);
                    g.Tube(V(0, .174f, -.073f), V(0, .174f, .277f), .045f, .055f, Coal, 16, false);
                    for (int i = 0; i < 3; i++)
                    {
                        float z = i == 0 ? -.085f : i == 1 ? .076f : .235f;
                        g.Tube(V(0, .174f, z), V(0, .174f, z + .045f), .058f, .058f, Iron, 16, false);
                    }
                    g.Box(V(0, .174f, .243f), .0012f, .106f, .001f, Ink);
                    g.Box(V(0, .174f, .243f), .104f, .0012f, .001f, Ink);
                    g.Ball(V(0, .174f, .236f), .0021f, .0021f, .0021f, 0xff4e13, 6, 3);
                    g.Tube(V(0, .216f, .098f), V(0, .245f, .098f), .022f, .022f, Iron, 9);
                    g.Tube(V(.024f, .103f, .034f), V(.097f, .059f, .034f), .011f, .011f, Iron);
                    g.Ball(V(.097f, .059f, .034f), .02f, .02f, .02f, Coal);
                }
            }
            else if(item==I.Lockwork)
            {
                g.Box(Vector3.Zero,.29f,.112f,.13f,Iron);
                g.Tube(V(-.11f,.046f,0),V(-.11f,.14f,.047f),.034f,.026f,Brass,6);
                g.Box(V(.08f,-.042f,-.071f),.05f,.067f,.027f,Brass);
            }
            else if(item==I.Bolt)
            {
                for(int j=-1;j<=1;j++)
                {
                    var p=Up*(.026f*j);
                    g.Tube(p-V(.32f,0,0),p+V(.28f,0,0),.012f,.012f,Honey);
                    g.Tube(p+V(.28f,0,0),p+V(.34f,0,0),.021f,0,Iron);
                }
            }
            else if (item == I.Camera)
            {
                g.Box(Vector3.Zero,.285f,.182f,.11f,Ink);
                g.Box(Up*.076f,.29f,.041f,.114f,Iron);
                g.Box(Up*.107f,.094f,.052f,.089f,Ink);
                g.Box(V(0,.105f,-.046f),.062f,.033f,.005f,Glass);
                for(int j=0;j<5;j++)
                    g.Tube(V(0,0,.055f+j*.019f),V(0,0,.075f+j*.019f),.069f,.067f,j%2==0?Iron:Ink,12);
                g.Tube(V(0,0,.15f),V(0,0,.155f),.055f,.055f,Glass,12);
                g.Tube(V(.094f,.094f,0),V(.094f,.11f,0),.023f,.023f,Honey,9);
            }
            else if (item == I.Lamp || item == I.Glass)
            {
                for (int i = item == I.Glass ? -1 : 0; i <= 1; i += 2)
                {
                    float x = i * .072f;
                    float eyepiece=x*.5f;
                    g.Tube(V(eyepiece, 0, -.074f), V(x, 0, .163f), .036f, .064f, Iron, 12);
                    g.Tube(V(x, 0, .165f), V(x, 0, .184f), .06f, .06f, item == I.Lamp ? Bone : Glass, 12);
                    g.Tube(V(eyepiece, 0, -.086f), V(eyepiece, 0, -.074f), .029f, .029f, Glass, 12);
                }
                if (item == I.Glass)
                    g.Box(Vector3.Zero, .11f, .046f, .096f, Ink);
            }
            return g;
        }
    }
}

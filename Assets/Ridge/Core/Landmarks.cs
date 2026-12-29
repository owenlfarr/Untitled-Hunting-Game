using System.Numerics;
using static System.MathF;
using static Ridge.M;
namespace Ridge
{
    public static partial class Art
    {
        static Geo Landmark(Node k)
        {
            var g = new Geo();
            Vector3 P(float x, float y, float z = 1) => V(x, y, z);
            void Post(float x, float z, float height) => g.Tube(P(x, -.65f, z), P(x, height, z), .13f, .11f, Bark);
            switch (k)
            {
                case Node.Waterworks:
                    for(int side=-1;side<=1;side+=2)
                    {
                        Post(side*1.04f,.26f,6);
                        Post(side*1.04f,1.74f,6);
                        g.Tube(P(-1,0,1+side*.74f),P(1,5,1+side*.74f),.079f,.079f,Iron);
                    }
                    g.Tube(P(0,5),P(0,8),1.62f,1.62f,0x647d76,14);
                    g.Tube(P(0,8),P(0,8.92f),1.78f,.06f,Rust,14);
                    for(int i=0;i<4;i++)g.Tube(P(0,5+i*.86f),P(0,5.12f+i*.86f),1.68f,1.68f,Iron,14);
                    g.Tube(P(0,5),P(0,.59f),.16f,.16f,Iron);
                    g.Tube(P(0,.59f),P(0,.59f,-.31f),.16f,.16f,Iron);
                    break;
                case Node.Wreck:
                    g.Box(P(0,.65f),3.74f,.76f,1.79f,Rust);
                    g.Box(P(-.35f,1.34f),1.79f,.75f,1.67f,0x283e43);
                    g.Box(P(-.35f,1.74f),1.97f,.16f,1.83f,0xa65329);
                    for(int j=-1;j<=1;j+=2)
                    {
                        g.Box(P(j*.77f-.35f,1.36f),.11f,.77f,1.77f,Rust);
                        g.Tube(P(j*1.24f,.38f,-.02f),P(j*1.24f,.38f,2.02f),.41f,.41f,Ink,10);
                        g.Ball(P(1.91f,.76f,1+j*.57f),.125f,.155f,.18f,Bone);
                    }
                    break;
                case Node.Circle:
                    for(int j=0;j<11;j++)
                    {
                        var basePt=Dir((j+1)*Turn/12+PI)*2.99f;
                        var tip=basePt*.85f+Up*(1.52f+Sin(j*1.47f)*.78f);
                        g.Tube(basePt-Up*.49f,tip,.58f,.25f,0x575957,5);
                        g.Ball(tip,.23f,.086f,.21f,0x8c3427);
                    }
                    g.Tube(P(0,-.42f),P(0,.75f),.84f,.7f,0x37333c,6);
                    g.Ball(P(0,.86f),.24f,.19f,.22f,Bone);
                    break;
                case Node.Dispatch:
                    g.Box(P(0,.78f),3.22f,1.82f,1.51f,0x394839);
                    for(int i=-3;i<=3;i++)g.Box(P(i*.42f,1.23f,.22f),.32f,.28f,.16f,i==-1 ? Rust : Ink);
                    Post(1.28f,1.72f,5.85f);
                    g.Tube(P(1.28f,4.8f),P(1.28f,5.49f,.08f),.18f,1.37f,Cloth,12);
                    g.Tube(P(1.28f,5.1f),P(1.28f,6,-.59f),.056f,.084f,Iron);
                    break;
                case Node.SearchCamp:
                    Post(-1.28f,1,2.41f); Post(1.28f,1,2.41f);
                    g.Box(P(0,1.56f),2.84f,1.59f,.26f,Bark);
                    for(int i=0;i<8;i++)
                    {
                        var pin=P(-.95f+.64f*(i%4),1.23f+i/4*.72f,.85f);
                        g.Box(pin,.53f,.61f,.066f,Cloth);
                        g.Box(pin+V(0,.08f,-.04f),.31f,.27f,.032f,Ink);
                        g.Box(pin+V(0,-.18f,-.04f),.42f,.058f,.035f,Rust);
                    }
                    break;
                case Node.Logging:
                    for (int i=0;i<4;i++) for(int j=0;j<4-i;j++)
                    {
                        var log=P(0,.24f+i*.43f,.27f+j*.5f+i*.25f);
                        g.Tube(log-Vector3.UnitX*2.76f,log+Vector3.UnitX*2.76f,.253f,.252f,Bark,9);
                        g.Tube(log+Vector3.UnitX*2.76f,log+Vector3.UnitX*2.78f,.208f,.21f,Honey,9);
                    }
                    break;
                case Node.Orchard:
                    for(int side=-1;side<=1;side+=2)
                    {
                        Post(side*1.15f,1,2.65f);
                        g.Ball(P(side*1.15f,2.48f),1.38f,1.13f,1.44f,0x5e7129,8);
                        for(int j=0;j<11;j++) g.Ball(P(side*1.15f,2.36f+.21f*Sin(j*3.9f))+Dir(j*2.4f)*1.28f,.13f,.14f,.13f,0xd24624);
                    }
                    g.Box(P(0,.36f),1,.71f,.93f,Honey);
                    break;
                case Node.SurveyPost:
                    for(int j=0;j<3;j++)g.Tube(P(0,1.47f),P(0,-.3f)+Dir(j*Turn/3)*1.28f,.062f,.049f,Honey);
                    g.Box(P(0,1.71f),.42f,.46f,.5f,0xd19829);
                    g.Tube(P(0,1.73f,.3f),P(0,1.73f,1.43f),.14f,.094f,Iron);
                    Post(-1.47f,1.72f,3.26f);
                    g.Box(P(-1,2.89f,1.72f),1,.44f,.04f,0xef7119);
                    break;
                case Node.Mill:
                    for (int j = -1; j <= 1; j += 2)
                    {
                        Post(j * 1.43f, .49f, 3);
                        Post(j * 1.43f, 1.56f, 3);
                        for (int n = 0; n < 4; n++) g.Tube(P(j * .98f, .17f + n * .34f, .2f), P(j * .98f, .17f + n * .34f, 2), .177f, .177f, Honey, 9);
                    }
                    g.Box(P(0, 3), 3.65f, .15f, 2.37f, Rust);
                    g.Tube(P(0, 1, .55f), P(0, 1, .48f), .68f, .68f, Iron, 18);
                    for (int i = 0; i < 18; i++)
                    {
                        var d = V(Sin(i * Turn / 18), Cos(i * Turn / 18), 0);
                        g.Tube(P(0, 1, .5f) + d * .64f, P(0, 1, .5f) + d * .79f, .102f, 0, 0xa9afa5, 4);
                    }
                    break;
                case Node.Spring:
                    for (int j = 0; j < 16; j++) g.Ball(P(0, .13f) + Dir(j * Turn / 16) * .94f, .29f, .38f, .25f, 0x777566, 6, 4, .19f);
                    g.Tube(P(0, .24f), P(0, .3f), .91f, .91f, Glass, 18);
                    Post(-1, 1, 2.4f); Post(1, 1, 2.4f);
                    g.Box(P(0, 2.34f), 2.4f, .17f, .19f, Honey);
                    g.Tube(P(0, 2.34f), P(0, .78f), .03f, .03f, Cloth);
                    g.Tube(P(0, .56f), P(0, .96f), .16f, .22f, Iron, 9);
                    break;
                case Node.Apiary:
                    for (int j = -1; j <= 1; j++)
                    {
                        Post(j, 1, .47f);
                        for (int n = 0; n < 4; n++) g.Box(P(j, .53f + .265f * n), .78f, .24f, .76f, (n + j) % 2 == 0 ? Honey : 0xbfa449);
                        g.Box(P(j, 1.51f), .91f, .12f, .86f, Iron);
                        g.Box(P(j, .59f, .608f), .32f, .06f, .04f, Ink);
                    }
                    break;
                case Node.Kiln:
                    for (int n = 0; n < 8; n++)
                        g.Tube(P(0, n * .36f), P(0, n * .36f + .355f), 1.13f - n * .1f, 1.04f - n * .1f, n % 2 == 0 ? Rust : 0x6a4033, 9);
                    g.Tube(P(0, 2.79f), P(0, 4.48f), .36f, .27f, Iron, 9);
                    g.Box(P(0, .47f, -.02f), .82f, .87f, .3f, Ink);
                    for (int j = -2; j <= 2; j++) g.Box(P(j * .16f, .47f, -.19f), .045f, .9f, .043f, Iron);
                    break;
                case Node.Infirmary:
                    for (int j = -1; j <= 1; j += 2)
                    {
                        Post(1.44f * j, 1, 2.61f);
                        g.Quad(P(0, 3, -.25f), P(0, 3, 2.41f), P(j * 1.73f, 1.98f, 2.41f), P(j * 1.73f, 1.98f, -.25f), Cloth);
                    }
                    g.Box(P(0, .4f), 2.43f, .77f, 1.12f, Pine);
                    g.Box(P(0, 1.95f), 2.72f, 1.04f, .12f, Bone);
                    g.Box(P(0, 1.95f, .91f), .22f, .79f, .1f, 0x962f27);
                    g.Box(P(0, 1.95f, .91f), .79f, .22f, .1f, 0x962f27);
                    break;
                case Node.Fishery:
                    Post(-1.42f, 1, 2.4f); Post(1.42f, 1, 2.4f);
                    g.Box(P(0, 2.24f), 3.2f, .18f, .18f, Honey);
                    for (int j = -3; j <= 3; j++)
                    {
                        var x = j * .37f;
                        g.Tube(P(x, 2.2f), P(x, 1.1f), .019f, .019f, Cloth);
                        g.Ball(P(x, 1.21f), .14f, .42f, .115f, j % 2 == 0 ? Glass : 0x957560);
                        g.Tri(P(x, 1.55f), P(x - .15f, 1.83f), P(x + .15f, 1.83f), Iron);
                    }
                    g.Box(P(0, .26f), 2.8f, .51f, 1.35f, Bark);
                    break;
                case Node.Shrine:
                    for (int j = -3; j <= 3; j++)
                    {
                        float y = 3.91f - Abs(j) * .68f;
                        Post(j * .44f, 1, y);
                        var skull = P(j * .44f, y);
                        g.Ball(skull, .204f, .29f, .21f, Bone);
                        for (int side = -1; side <= 1; side += 2)
                        {
                            g.Ball(skull + V(.076f * side, .05f, -.18f), .057f, .07f, .046f, Ink);
                            g.Tube(skull, skull + V(.24f * side, .63f, .14f), .061f, 0, Bone);
                        }
                    }
                    break;
            }
            return g;
        }
    }
}

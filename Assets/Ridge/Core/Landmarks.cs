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

using System;
using System.Numerics;
using System.Collections.Generic;
using static System.MathF;
using static Ridge.M;

namespace Ridge
{
    // The same 1 m grid drives the terrain cut, tunnels, collision and projectiles.
    // Coordinates are relative to the entrance. The roof stays below the surface
    // beyond the ramp, so the forest continues across the top of the passages.
    public sealed partial class Wilderness
    {
        readonly Dictionary<int, Spot> entrances = new Dictionary<int, Spot>();
        void IndexCave(Spot cave)
        {
            for (int x = Tile(cave.pos.X - 14); x <= Tile(cave.pos.X + 14); x++)
                for (int z = Tile(cave.pos.Z - 6); z <= Tile(cave.pos.Z + 34); z++)
                    entrances[Key(x, z)] = cave;
        }
        public Spot CaveAt(Vector3 p)
        {
            entrances.TryGetValue(Key(Tile(p.X), Tile(p.Z)), out var cave);
            return cave;
        }
        public static bool Mouth(Vector3 d) => Abs(d.X) < 2 && d.Z >= -3 && d.Z < 5;
        public static bool Tunnel(Vector3 d)
        {
            float x = Abs(d.X), z = d.Z;
            if (z < -3 || z >= 31) return false;
            if (x < 2 && z < 20) return true;
            if (x < 10 && (z >= 9 && z < 13 || z >= 23 && z < 27)) return true;
            if (x >= 6 && x < 10 && z >= 13 && z < 23) return true;
            return x < 4 && (z >= 15 && z < 20 || z >= 23);
        }
        public static float Descent(float z) => Clip((z + 3) * .6f, 0, 7) + Clip((z - 15) * .36f, 0, 3);
        public bool Portal(Vector3 at)
        {
            var cave = CaveAt(at);
            return cave.id != 0 && Mouth(at - cave.pos);
        }
        public bool Below(Vector3 p)
        {
            var cave = CaveAt(p);
            if (cave.id == 0) return false;
            var d = p - cave.pos;
            return Mouth(d) || Tunnel(d) && p.Y < Y(p.X, p.Z) - .8f;
        }
        public float Surface(Vector3 p)
        {
            float terrain = Y(p.X, p.Z);
            var cave = CaveAt(p);
            if (cave.id != 0)
            {
                var d = p - cave.pos;
                if (Mouth(d) || Tunnel(d) && p.Y < terrain - .8f)
                    return terrain - Descent(d.Z);
            }
            return Max(-.67f, terrain);
        }
        public bool RockAt(Vector3 p)
        {
            float y = Y(p.X, p.Z);
            var cave = CaveAt(p);
            if (cave.id == 0) return p.Y < y;
            var d = p - cave.pos;
            if (!Tunnel(d)) return p.Y < y;
            float floor = y - Descent(d.Z);
            return p.Y < floor || (Mouth(d) || p.Y < y) && p.Y > floor + 3.55f;
        }
        public bool CaveWall(Vector3 p)
        {
            var cave = CaveAt(p);
            if (cave.id == 0) return false;
            var d = p - cave.pos;
            if (!Tunnel(d) || d.Z < -2.7f) return false;
            if (!Mouth(d) && p.Y >= Y(p.X, p.Z) - .8f) return false;
            var x = Vector3.UnitX * .24f;
            var z = Vector3.UnitZ * .24f;
            return !Tunnel(d + x) || !Tunnel(d - x) || !Tunnel(d + z) || !Tunnel(d - z);
        }
        public Vector3 Chamber(Spot cave, float x, float z)
        {
            var v = cave.pos + V(x, 0, z);
            return Point(v.X, v.Z) - Up * Descent(z);
        }
        public Geo Passage(Spot cave)
        {
            var g = new Geo();
            for (int x = -10; x < 10; x++)
                for (int z = -3; z < 31; z++)
                {
                    var center = V(x + .5f, 0, z + .5f);
                    if (!Tunnel(center)) continue;
                    var a = Chamber(cave, x, z);
                    var b = Chamber(cave, x + 1, z);
                    var c = Chamber(cave, x + 1, z + 1);
                    var d = Chamber(cave, x, z + 1);
                    float noise = Rand(x, z, cave.id);
                    int stone = Geo.Tint(0x514b4a, .69f + noise * .48f);
                    var roof = Up * 3.6f;
                    g.Quad(a, b, c, d, Geo.Tint(0x514637, .75f + noise * .4f));
                    g.Quad(a + roof, b + roof, c + roof, d + roof, Geo.Tint(stone, .67f));
                    if (noise > .73f)
                        g.Tube(a + roof, a + Up * (2.34f + Rand(z, x, 17)), .19f + noise * .24f, .01f, stone, 5);
                    if (noise < .18f) g.Ball((a + c) / 2, .26f, .13f, .28f, stone, 5, 3, .48f);
                    void Wall(Vector3 u, Vector3 v, Vector3 side)
                    {
                        if (Tunnel(center + side) || z == -3 && side.Z < 0) return;
                        g.Quad(u, v, v + roof, u + roof, stone);
                        for (int j = 0; j < 3; j++)
                        {
                            var mid = (u + v) / 2 + Up * (j * 1.25f + .51f) + side * .43f;
                            g.Ball(mid, .61f + noise * .14f, .98f, .71f, Geo.Tint(stone, .72f + Rand(x, j, z) * .49f), 6, 4, .46f);
                        }
                    }
                    Wall(a, b, -Vector3.UnitZ); Wall(b, c, Vector3.UnitX);
                    Wall(c, d, Vector3.UnitZ); Wall(d, a, -Vector3.UnitX);
                }
            // Mark the way home with nailed boards. The far chamber holds a bone cairn.
            foreach (int z in new[] { 5, 9, 13, 22, 27 })
            {
                var post = Chamber(cave, 1.71f, z);
                g.Tube(post, post + Up * 3.8f, .11f, .16f, Art.Bark, 6);
                g.Box(post + Up * 1.43f, .25f, .12f, .28f, 0xce6535);
            }
            for (int j = 0; j < 15; j++)
            {
                var p = Chamber(cave, Sin(j * 2.4f) * 1.48f, 28 + .73f * Cos(j * 2.4f));
                g.Ball(p, .58f, .44f, .57f, 0x565557, 6, 4, .41f);
                g.Tube(p, p + Up * (.54f + .097f * j), .065f, .033f, Art.Bone);
            }
            return g;
        }
    }
}

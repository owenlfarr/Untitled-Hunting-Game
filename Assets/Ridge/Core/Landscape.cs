using System;
using System.Numerics;
using System.Collections.Generic;
using static System.MathF;
using static Ridge.M;
using static Ridge.Geo;
namespace Ridge
{
    public sealed partial class View
    {
        public Action<Geo, Matrix4x4, int> draw;
        public Action<Geo> release;
        public Vector3 eye, dir, fire, sky, haze, star, beam, beamOrigin;
        public float light, clock, time, fog, fov, firePower, flash;
        public bool title, mobile, mergeTrees;
        public float impact;
        // Static far trees share a draw call per chunk on the non-instanced renderer.
        readonly Dictionary<int, (Geo geo, ulong mask)> groves = new Dictionary<int, (Geo, ulong)>();
        void Trees(int key, List<Spot> list)
        {
            ulong mask = 0;
            for (int n = 0; n < list.Count; n++)
                if (list[n].Tree && !state.Gone(list[n].id))
                    mask |= 1UL << n;
            if (!groves.TryGetValue(key, out var entry) || entry.mask != mask)
            {
                if (entry.geo != null)
                    release?.Invoke(entry.geo);
                var mesh = new Geo();
                for (int n = 0; n < list.Count; n++)
                {
                    if ((mask & (1UL << n)) == 0)
                        continue;
                    var s = list[n];
                    mesh.Join(plant(s, true), TR(s.pos, s.yaw, 0, 0, s.scale));
                }
                groves[key] = entry = (mesh, mask);
            }
            Draw(entry.geo, Matrix4x4.Identity);
        }
        public readonly Dictionary<string, Geo> art = new Dictionary<string, Geo>();
        readonly Dictionary<K, Rig> animals = new Dictionary<K, Rig>();
        readonly Dictionary<int, Geo> tiles = new Dictionary<int, Geo>();
        readonly HashSet<int> used = new HashSet<int>(); readonly List<int> discard = new List<int>();
        Wilderness land; Run state;
        public Geo Get(string key, Func<Geo> create)
        {
            if (!art.TryGetValue(key, out var g))
            {
                g = create();
                art.Add(key, g);
            }
            return g;
        }
        void Draw(Geo g, Matrix4x4 m, int mode = 0)
        {
            if (g.Count > 0)
                draw(g, m, mode);
        }
        void Put(Geo g, Vector3 p, float yaw = 0, float scale = 1, int m = 0) => Draw(g, TR(p, yaw, 0, 0, scale), m);
        readonly Geo[] plants = new Geo[8 * 4 * 2 * 4];
        Geo plant(Spot s, bool far)
        {
            int variant = (s.id & 3), season = state.Season;
            int key = (((int)s.kind * 4 + variant) * 2 + (far ? 1 : 0)) * 4 + season;
            return plants[key] ??= Art.Plant(s.kind, variant, far, season);
        }
        Geo home(Node k) => Get("home" + k, () => Art.Site(k));
        Geo part(B k, bool open) => Get("part" + k + open, () => Art.Building(k, open));
        Geo tool(I i) => Get("gear" + i, () => Art.Tool(i));
        Geo Block => Get("block", () => { var g = new Geo(); g.Box(Vector3.Zero, 1, 1, 1, Art.Bark); return g; });
        Geo Ball(int c) => Get("blob" + c, () => { var g = new Geo(); g.Ball(Vector3.Zero, 1, 1, 1, c, 7, 4, .1f); return g; });
        void Blob(Vector3 p, int c, float x, float y, float z, int mode = 0) => Draw(Ball(c), Matrix4x4.CreateScale(x, y, z) * TR(p), mode);
        public Geo Terrain(int a, int b, bool far)
        {
            var g = new Geo();
            int step = far ? 3 : 1;
            int season = state.Season;
            int meadow = season == 2 ? 0xb2b3a3 : season == 1 ? 0x94803f : 0x839149;
            for (int i = 0; i < 24; i += step)
                for (int j = 0; j < 24; j += step)
                {
                    int x = a * 24 + i, z = b * 24 + j;
                    var p = land.Point(x, z);
                    var q = land.Point(x + step, z);
                    var t = land.Point(x, z + step);
                    var e = land.Point(x + step, z + step);
                    int c = Blend(season == 2 ? 0x7b8180 : 0x47552e, meadow, land.Noise(x * .238f, z * .238f, 241));
                    float road = Abs(land.Road(z + .5f) - x - .5f) + Rand(x, z, 73) * .63f;
                    if (road < 1.9f)
                        c = 0x967859;
                    if (p.Y < .5f)
                        c = 0x81765e;
                    bool cliff = (Abs(p.Y - e.Y) + Abs(t.Y - q.Y)) / step > .97f;
                    if (cliff)
                        c = Blend(0x504942, 0xaca59a, land.Noise(x * .4f, z * .4f, 67));
                    int color = Tint(c, .95f + .1f * Rand(x, z, 9));
                    if (far && (i == 0 || j == 0 || i == 21 || j == 21))
                    {
                        // Each coarse boundary cell shares every vertex with a fine neighbour.
                        var mid = land.Point(x + 1.5f, z + 1.5f);
                        void Edge(Vector3 u, Vector3 v, bool split)
                        {
                            if (!split)
                            {
                                g.Tri(mid, u, v, color);
                                return;
                            }
                            var p1 = land.Ground(u + (v - u) / 3);
                            var p2 = land.Ground(v + (u - v) / 3);
                            g.Tri(mid, u, p1, color);
                            g.Tri(mid, p1, p2, color);
                            g.Tri(mid, p2, v, color);
                        }
                        Edge(p, t, i == 0);
                        Edge(t, e, j == 21);
                        Edge(e, q, i == 21);
                        Edge(q, p, j == 0);
                    }
                    else
                    {
                        g.Tri(p, t, e, color);
                        g.Tri(e, q, p, Tint(c, .95f + .1f * Rand(x, z, 13)));
                    }
                    if (!far && !cliff && p.Y > .45f && road > 1.8f && Rand(x, z, 164) > .29f)
                    {
                        for (int k = 0; k < 5; k++)
                        {
                            float u = Rand(x, z, k * 62), v = Rand(x, z, 13 + k);
                            var root = Vector3.Lerp(Vector3.Lerp(p, q, u), Vector3.Lerp(t, e, u), v) - Up * .033f;
                            var tip = root + V((u - .5f) * .24f, .119f + v * .287f, (v - .5f) * .23f);
                            var side = Dir(k * 2.32f) * .059f;
                            g.Tri(root - side, root + side, tip, Tint(c, 1.12f + u * .2f));
                            if (k == 2 && u < .06f)
                                g.Tri(tip - side, tip + side, tip + Up * .062f, 0xe6b86c);
                        }
                    }
                }
            return g;
        }
        Geo RidgeLine()
        {
            var g = new Geo();
            for (int j = 0; j < 4; j++)
            {
                Vector3 peak(int k)
                {
                    float a = k * Turn / 190;
                    float h = 13 + j * 7 + 7 * Sin(4 * a + j) + 6 * Sin(9 * a + j * 34) + 3 * Sin(15 * a + j) + 4 * Rand(k % 190, j, 19);
                    return Dir(a) * (181 + j * 27) + Up * h;
                }
                int col = new[] { 0x364435, 0x4a554d, 0x5e6b67, 0x747b76 }[j];
                for (int k = 0; k < 190; k++)
                {
                    var l = peak(k);
                    var r = peak(k + 1);
                    g.Quad(l, r, r - Up * 98, l - Up * 98, col);
                    for (int i = 0; i < 5; i++)
                    {
                        var p = Vector3.Lerp(l, r, i * .2f);
                        var w = Dir(k * Turn / 190 + PI / 2) * .88f;
                        g.Tri(p - w - Up, p + w - Up, p + Up * (1 + Rand(i + k, j, 639) * 4), col);
                    }
                }
            }
            return g;
        }
        void World()
        {
            used.Clear();
            int ax = Wilderness.Tile(eye.X), az = Wilderness.Tile(eye.Z), n = mobile ? 5 : 8;
            for (int i = -n; i <= n; i++)
                for (int j = -n; j <= n; j++)
                {
                    int a = ax + i, b = az + j;
                    float x = a * 24 + 12, z = b * 24 + 12;
                    var center = V(x, eye.Y, z);
                    float d = D(eye, center);
                    if (d > (mobile ? 111 : 182))
                        continue;
                    bool far = d > (mobile ? 30 : 46);
                    int key = Wilderness.Key(a, b) * 2 + (far ? 1 : 0);
                    used.Add(key);
                    if (!tiles.TryGetValue(key, out var terrain))
                    {
                        terrain = Terrain(a, b, far);
                        tiles[key] = terrain;
                    }
                    Draw(terrain, Matrix4x4.Identity);
                    if (d > (mobile ? 86 : 129))
                        continue;
                    var contents = land.TileAt(a, b);
                    bool merged = mergeTrees && far && d > 49;
                    if (merged && Vector3.Dot(dir, Safe(center - eye)) > -.4f)
                        Trees(key, contents);
                    foreach (var s in contents)
                    {
                        if (merged && s.Tree)
                            continue;
                        float dist = D(eye, s.pos);
                        if (!s.Site && state.Gone(s.id))
                            continue;
                        if (title && s.id == -3)
                            continue;
                        if (!s.Site && !s.Tree && dist > 32)
                            continue;
                        if (!mobile && dist > 8 && Vector3.Dot(dir, Safe(s.pos + Up * 2 - eye)) < -.11f)
                            continue;
                        if (s.Site)
                        {
                            Put(home(s.kind), s.pos);
                            if (s.Cache && !state.Gone(s.id))
                                Put(part(B.Chest, false), s.Chest);
                            if (s.kind == Node.Relay && Sin(time * 3) > 0)
                                Blob(s.pos + V(0, 31, 1), 0xff5126, .26f, .29f, .26f, 5);
                        }
                        else
                        {
                            Put(plant(s, dist > (mobile ? 17 : 30)), s.pos, s.yaw, s.scale);
                            if (dist < 32)
                                Shadow(s.pos, s.Tree ? s.scale * 1.68f : .55f, s.Tree ? s.scale * 1.39f : .4f);
                        }
                    }
                }
            if (tiles.Count > (mobile ? 112 : 280))
            {
                discard.Clear();
                foreach (int key in tiles.Keys)
                    if (!used.Contains(key))
                        discard.Add(key);
                foreach (int key in discard)
                {
                    if (groves.TryGetValue(key, out var trees))
                    {
                        release?.Invoke(trees.geo);
                        groves.Remove(key);
                    }
                    release?.Invoke(tiles[key]);
                    tiles.Remove(key);
                }
            }
            Put(Get("water", () => { var g = new Geo(); g.Quad(V(-180, 0, -180), V(-180, 0, 180), V(180, 0, 180), V(180, 0, -180), 0x477b7a); return g; }), V(eye.X, 0, eye.Z), 0, 1, 2);
            Put(Get("sky", () => { var g = new Geo(); g.Box(Vector3.Zero, 580, 580, 580, 0xffffff); return g; }), eye, 0, 1, 1);
            Put(Get("ridge", RidgeLine), eye, 0, 1, 3);
            foreach (var b in state.structures)
            {
                if (D(eye, b.p) > 105)
                    continue;
                bool door = b.kind == B.Door, chest = b.kind == B.Chest;
                float yaw = b.rot * PI / 2;
                Put(part(b.kind, door || chest), b.p, yaw);
                if (door || chest)
                {
                    var swing = Ease(b.hinge);
                    var pivot = door ? TR(V(-.72f, 0, 0), -1.72f * swing) : TR(V(0, .84f, .42f), 0, 1.72f * swing);
                    Draw(Get(door ? "door" : "lid", () => Art.Leaf(door)), pivot * TR(b.p, yaw));
                }
                if (Catalog.Deck(b.kind))
                    for (int leg = 0; leg < 4; leg++)
                    {
                        var post = b.p + V(leg % 2 == 0 ? -1.33f : 1.33f, .05f, leg < 2 ? -1.33f : 1.33f);
                        var soil = land.Ground(post);
                        if (post.Y - soil.Y > .11f)
                            Rod(soil - Up * .2f, post, .142f, Art.Bark);
                    }
                if (b.kind == B.Fire && b.fuel > 0)
                    Flames(b.p);
                if (b.level > 0)
                    Blob(b.p + Up * .4f, Art.Iron, .06f, .4f, .06f);
            }
            foreach (var d in state.drops)
            {
                if (d.carcass)
                {
                    var p = d.p + Up * .18f;
                    Blob(p, 0x764a38, .32f, .21f, .51f);
                    Blob(p + V(.17f, .08f, .43f), 0x5e402d, .163f, .177f, .242f);
                }
                else
                {
                    Put(Get("parcel", () => { var g = new Geo(); g.Box(Vector3.Zero, .38f, .22f, .236f, Art.Honey); g.Box(Vector3.Zero, .076f, .24f, .26f, Art.Bone); return g; }), d.p + Up * .16f);
                }
            }
            foreach (var t in state.tracks)
                if (D(t.p, eye) < 20)
                {
                    var p = t.p + Up * .048f;
                    Blob(p, t.blood ? 0x7a1e12 : 0x443c28, .057f, .022f, .09f);
                    Blob(p + Dir(t.yaw + 1) * .144f, t.blood ? 0x8f1716 : 0x443c28, .044f, .021f, .091f);
                }
            foreach (var a in state.animals)
                if (D(a.p, eye) < 95)
                    Creature(a);
            if (state.Night && !title)
                Apparitions();
        }
        void Apparitions()
        {
            foreach (var cue in state.sounds)
            {
                if (cue.sound != Sfx.rasp && cue.sound != Sfx.chime && cue.sound != Sfx.fracture)
                    continue;
                float age = state.elapsed - cue.at;
                if (age < .06f || age > .85f || D(cue.p, eye) > 32)
                    continue;
                // A silhouette caught in the trees for a fraction of a second.
                var ground = land.Ground(cue.p + Dir(cue.id) * 5);
                float yaw = Angle(eye - ground);
                var mask = ground + Up * (2.63f + .08f * Sin(16 * age));
                for (int i = 0; i < 9; i++)
                {
                    var pt = mask + Dir(i * 2.4f) * .27f;
                    Rod(pt, ground + Dir(i * 2.4f + .3f) * (.24f + Rand(i, 2, cue.id)), .041f, 0x110f14);
                }
                Blob(mask, 0x2a2529, .197f, .31f, .149f);
                for (int i = 0; i < 5; i++)
                {
                    var pt = mask + Dir(yaw) * .156f + Up * ((i - 2) * .073f) + Dir(yaw + PI / 2) * ((i % 2 == 0 ? 1 : -1) * .054f);
                    Blob(pt, 0xc4b098, .012f, .008f, .01f, 5);
                }
            }
        }
        void Shadow(Vector3 p, float a, float b)
        {
            Draw(Get("shadow", () => { var g = new Geo(); g.Ball(Vector3.Zero, 1, 1, 1, 0x302919, 10, 2); return g; }),
                Matrix4x4.CreateScale(a, .024f, b) * TR(p + Up * .021f), 4);
        }
        void Flames(Vector3 p)
        {
            for (int j = 0; j < 6; j++)
            {
                float h = .38f + Sin(time * 10 + j * 3.77f) * .124f;
                Blob(p + Dir(j * 2.39f) * .183f + Up * h, j % 2 == 0 ? 0xff6814 : 0xffc34a, .122f, h * .82f, .137f, 5);
            }
            for (int j = 0; j < 7; j++)
                Blob(p + Dir(j * 1.28f + time) * .31f + Up * (.46f + (time + j * .65f) % 1.31f), 0xffba51, .012f, .034f, .014f, 5);
        }
        void Creature(Beast a)
        {
            if (!animals.TryGetValue(a.kind, out var r))
            {
                r = Art.Animal(a.kind);
                animals.Add(a.kind, r);
            }
            int fx = a.hurt > 0 ? 8 : 0;
            float rear = Ease(a.raise), lean = rear * 1.215f, gait = Sin(a.gait) * .43f, breath = .013f * Sin(time * 2 + a.id);
            Shadow(a.p, r.size * .47f, r.size * .72f);
            var root = TR(a.p, a.yaw, 0, 0, r.size);
            var body = TR(V(0, -.96f, .465f)) * Matrix4x4.CreateRotationX(-lean) * TR(V(0, .96f + breath, -.465f)) * root;
            Draw(r.core, body, fx);
            float headTurn = .074f * Sin(time * .86f + a.id);
            if (a.kind == K.Watcher || a.kind == K.Whistler)
                headTurn = Clip(Delta(a.yaw, Angle(eye - a.p)), -1.54f, 1.54f);
            if (a.kind == K.Hollow && (a.reveal > 0 || a.raise > 0) || title)
                headTurn = Clip(Delta(a.yaw, Angle(eye - a.p)), -1.38f, 1.38f);
            var head = TR(Vector3.Zero, headTurn, (a.grazing ? 1.24f + breath * 4 : 0) + rear * .16f, rear * (.36f + .11f * Sin(time * 11)) + (a.kind == K.Watcher ? .81f : a.kind == K.Whistler ? -.34f : 0)) * TR(r.neck, 0, lean) * body;
            if (rear > .05f)
            {
                var pt = Vector3.Transform(r.neck, body);
                var end = pt + Up * (rear * .39f);
                Rod(pt - Up * .13f, end + Up * .13f, .141f, 0x48271e);
                for (int i = 0; i < 6; i++)
                {
                    float y = .092f * i + .06f;
                    for (int d = -1; d <= 1; d += 2)
                    {
                        var start = Vector3.Transform(V(.171f * d, .77f, .41f - y), body);
                        var tip = Vector3.Transform(V(d * .011f, .625f, .357f - y), body);
                        Rod(start, tip, .019f * rear, 0x612d22);
                    }
                }
                head.Translation += Up * rear * .39f;
            }
            Draw(r.head, head, fx);
            if (a.kind >= K.Whistler && a.kind != K.Burrower)
            {
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    var point = Vector3.Transform(V(.065f * sign, .112f, .185f), head);
                    Blob(point, a.kind == K.Watcher ? 0xb7e8cb : 0xef955f, .012f, .008f, .012f, 5);
                }
            }
            if (rear > .41f)
            {
                Draw(r.extra, head, 5);
                var hollow = Vector3.Transform(V(0, .654f, .186f), body);
                Blob(hollow, 0x140d10, .147f * rear, .29f * rear, .095f, 5);
                for (int side = -1; side <= 1; side += 2)
                    for (int tooth = 0; tooth < 6; tooth++)
                    {
                        float height = (tooth - 2.5f) * .077f;
                        var origin = hollow + Up * height + Dir(a.yaw + PI / 2) * (.14f * side) + Dir(a.yaw) * .078f;
                        Rod(origin, origin - Dir(a.yaw + PI / 2) * (.084f * side) + Up * .043f, .012f, 0xbdb69b);
                    }
            }
            for (int j = -1; j <= 1; j += 2)
            {
                var shoulder = r.shoulder;
                shoulder.X *= j;
                var hip = r.hip;
                hip.X *= j;
                var fore = TR(shoulder, 0, gait * j + lean * .74f + breath * 3, j * rear * .31f) * body;
                Draw(j < 0 ? r.left : r.right, fore, fx);
                if (rear > .33f)
                {
                    var claw = Vector3.Transform(V(0, -.91f, .07f), fore);
                    var knuckle = claw + V(.096f * j, -.36f * rear, .066f);
                    Rod(claw, knuckle, .036f, 0x382219);
                    for (int t = -1; t <= 1; t++)
                        Rod(knuckle, knuckle + V(.069f * t, (-.38f + .075f * Abs(t)) * rear, -.092f), .016f, 0x241d19);
                }
                Draw(j < 0 ? r.hindL : r.hindR, TR(hip, 0, -gait * j) * root, fx);
            }
        }
    }
}

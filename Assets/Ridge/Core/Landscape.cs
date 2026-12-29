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
        public Vector3 eye, dir, lantern, beacon, fire, sky, haze, star, beam, beamOrigin;
        public float light, clock, time, fog, fov, firePower, flash;
        public bool title, mobile, mergeTrees, xr;
        public float impact;
        internal float animationTime;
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
        readonly Geo[] tools = new Geo[(int)I.Count];
        Geo tool(I i) => tools[(int)i] ??= LoadTool(i);
        Geo LoadTool(I i) => Get("gear" + i, () => Art.Tool(i));
        Geo Block => Get("block", () => { var g = new Geo(); g.Box(Vector3.Zero, 1, 1, 1, Art.Bark); return g; });
        readonly Dictionary<int,Geo> balls = new Dictionary<int,Geo>();
        Geo Ball(int c)
        {
            if (balls.TryGetValue(c,out var g)) return g;
            g = new Geo();
            g.Ball(Vector3.Zero, 1, 1, 1, c, 7, 4, .1f);
            art["blob"+c] = g;
            balls.Add(c,g);
            return g;
        }
        void Blob(Vector3 p, int c, float x, float y, float z, int mode = 0) => Draw(Ball(c), Matrix4x4.CreateScale(x, y, z) * TR(p), mode);
        // Reuse shared corners across all the triangles in a terrain tile.
        readonly Vector3[] terrainGrid = new Vector3[25*25];
        public Geo Terrain(int a, int b, bool far)
        {
            var g = new Geo();
            int step = far ? 3 : 1;
            for (int i=0; i<=24; i+=step)
                for (int j=0; j<=24; j+=step)
                    terrainGrid[25*i+j] = land.Point(a*24+i,b*24+j);
            int season = state.Season;
            int meadow = season == 2 ? 0xb2b3a3 : season == 1 ? 0x94803f : 0x839149;
            for (int i = 0; i < 24; i += step)
                for (int j = 0; j < 24; j += step)
                {
                    int x = a * 24 + i, z = b * 24 + j;
                    if (!far && land.Portal(V(x+.5f,0,z+.5f))) continue;
                    int corner = 25*i+j;
                    var p = terrainGrid[corner];
                    var q = terrainGrid[corner+25*step];
                    var t = terrainGrid[corner+step];
                    var e = terrainGrid[corner+26*step];
                    int c = Blend(season == 2 ? 0x7b8180 : 0x47552e, meadow, land.Noise(x * .238f, z * .238f, 241));
                    float road = Abs(land.Road(z + .5f) - x - .5f) + Rand(x, z, 73) * .63f;
                    if (road < 1.9f)
                        c = 0x967859;
                    if (p.Y < .5f)
                        c = 0x81765e;
                    bool cliff = (Abs(p.Y - e.Y) + Abs(t.Y - q.Y)) / step > .97f;
                    if (cliff)
                        c = Blend(0x504942, 0xaca59a, land.Noise(x * .4f, z * .4f, 67));
                    if(p.Y>87+Rand(x,z,14)*9)
                    {
                        float grade=(Abs(p.Y-e.Y)+Abs(t.Y-q.Y))/step;
                        c=grade>3.35f && p.Y<159 ? 0x656b7d : Blend(0xb4c9d9,0xfffefa,Rand(x,z,29));
                    }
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
                    if (!far && !cliff && p.Y > .45f && road > 1.8f && Rand(x, z, 164) > .29f &&
                        !(land.HutPad(x+.5f,z+.5f,out _,out float edge) && edge < .65f))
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
        // Sample the actual playable height field at a coarser spacing for
        // the skyline. Only submit high ground, never a second valley floor.
        Geo Skyline(Spot peak)
        {
            var g=new Geo();
            var row=new Vector3[45];
            for(int z=-132;z<=132;z+=6)
            {
                var prev=Vector3.Zero;
                for(int i=0;i<45;i++)
                {
                    var p=land.Point(peak.pos.X+i*6-132,peak.pos.Z+z)-Up*3;
                    var old=row[i];
                    if(i>0 && z>-132 && Max(Max(prev.Y,p.Y),Max(row[i-1].Y,old.Y))>46)
                    {
                        float height=(p.Y+row[i-1].Y+old.Y+prev.Y)*.25f;
                        int c=height>90 ? 0xd2e6fa : 0x586278;
                        // Mark the far terrain separately from the decorative ridge.
                        var tag=Up*256;
                        g.Quad(prev+tag,old+tag,p+tag,row[i-1]+tag,Geo.Tint(c,.72f+.3f*Rand(i,z,12)));
                    }
                    row[i]=p;
                    prev=old;
                }
            }
            return g;
        }
        public const float SummitRange=1350;
        void DistantPeaks()
        {
            foreach(var peak in land.Peaks)
            {
                float d=D(peak.pos,eye);
                if(d>SummitRange || Vector3.Dot(dir,peak.pos-eye)<-170) continue;
                // Project towards the eye to fit inside the sky box without
                // changing the angular size or bearing of the summits.
                float scale=Min(1,276/(d+132));
                Draw(Get("skyline"+land.seed+"/"+peak.id,()=>Skyline(peak)),
                    Matrix4x4.CreateTranslation(-Up*256)*Matrix4x4.CreateScale(scale,eye),3);
            }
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
                    return Dir(a) * (181 + j * 27) + Up * (.52f*h);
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
                    if (d > (mobile ? 111 : 182) || xr && d > 48 && Vector3.Dot(dir, center-eye) < -.49f*d)
                        continue;
                    bool far = d > (mobile ? 30 : 46);
                    int key = Wilderness.Key(a, b) * 2 + (far ? 1 : 0);
                    used.Add(key);
                    // Keep the tile cached when turning, but skip distant scenery behind the camera.
                    if (!xr && d>40 && Abs(dir.Y)<.78f &&
                        dir.X*(center.X-eye.X)+dir.Z*(center.Z-eye.Z)<-.32f*d) continue;
                    if (!tiles.TryGetValue(key, out var terrain))
                    {
                        terrain = Terrain(a, b, far);
                        tiles[key] = terrain;
                    }
                    Draw(terrain, Matrix4x4.Identity);
                    if (d > (mobile ? 86 : 129))
                        continue;
                    var contents = land.TileAt(a, b);
                    bool merged = (xr || mergeTrees) && far && d > 49 && contents.Count <= 64;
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
                        if ((xr || !mobile) && s.kind != Node.Cave && dist > 8 && Vector3.Dot(dir, Safe(s.pos + Up * 2 - eye)) < (xr ? -.36f : -.11f))
                            continue;
                        if (s.Site)
                        {
                            Put(home(s.kind), s.pos);
                            if (s.Summit)
                            {
                                Put(Get("summit",Art.Summit),s.pos);
                                if (!state.Gone(Spot.FlightCache)) Put(Get("deltaWing",Art.WingFrame),s.pos+Up*36.31f);
                                if (Sin(time*3)>0) Blob(s.pos+V(0,40,1.44f),0xff5126,.22f,.23f,.22f,5);
                            }
                            if (s.kind==Node.Cave && (dist<54 || land.Below(eye) && land.CaveAt(eye).id==s.id))
                            {
                                if(s.Alpine)
                                {
                                    Put(Get("iceMouth",()=>{
                                        var g=new Geo();
                                        for(int side=-1;side<=1;side+=2)
                                            for(int i=0;i<7;i++)
                                            {
                                                var foot=V(side*(2.25f+Rand(i,side,4)*.79f),-.13f,-3+i*.78f);
                                                var tip=foot+V(side*.44f,1.2f+Rand(side,i,18)*3.4f,.27f);
                                                g.Tube(foot,tip,.41f,.01f,i%2==0 ? 0x87cede : 0xbbc7ff,5);
                                            }
                                        return g;
                                    }),s.pos);
                                }
                                Draw(Get("passage"+land.seed+"/"+s.id,()=>land.Passage(s)),Matrix4x4.Identity);
                                if (!state.Gone(s.id))
                                {
                                    var cache=land.Chamber(s,0,28);
                                    for (int rock=-1;rock<=1;rock++) Blob(cache+V(rock*.26f,.56f,.17f),0x82a19a,.11f,.18f,.14f,5);
                                }
                            }
                            if (s.Cache && !state.Gone(s.id))
                                Put(part(B.Chest, false), s.Chest);
                            if (s.kind == Node.Relay && Sin(time * 3) > 0)
                                Blob(s.pos + V(0, 31, 1), 0xff5126, .26f, .29f, .26f, 5);
                        }
                        else
                        {
                            if (s.Tree && dist < 15)
                            {
                                var root = s.pos - Up*.12f;
                                Blob(root, 0x524729, s.scale*.46f,.155f,s.scale*.44f);
                            }
                            Put(plant(s, dist > (mobile ? 17 : 30)), s.pos, s.yaw, s.scale);
                            if (!s.Tree && dist < 32) Shadow(s.pos, .55f, .4f);
                        }
                    }
                }
            foreach (var t in state.timber)
            {
                float age = Max(0,animationTime - t.at);
                float u = Sat(age/1.65f);
                float tilt = 1.49f*u*u - .087f*Sin(PI*Sat((age-1.65f)*3.6f));
                var tree = t.tree;
                var pivot = TR(Vector3.Zero,tree.yaw-t.yaw,0,0,tree.scale) * TR(tree.pos,t.yaw,tilt);
                float dist = D(eye,tree.pos);
                if (dist > (mobile ? 100 : 145)) continue;
                Draw(plant(tree,dist > (mobile ? 17 : 30)),pivot,age < 2.7f ? 0 : 10+(int)(Sat((age-2.7f)/1.3f)*9));
            }
            foreach (var shard in state.shards)
            {
                var trail=Safe(shard.velocity);
                Blob(shard.p,shard.ice ? 0x81baca : Art.Bone,.16f,.19f,.16f,5);
                Rod(shard.p,shard.p-trail*.74f,.059f,shard.ice ? 0x427282 : Art.Cloth);
            }
            foreach (var a in state.arrows)
            {
                var axis = Safe(a.velocity);
                var tail = a.tip-axis*.84f;
                Rod(tail,a.tip,.017f,Art.Honey);
                Rod(a.tip-axis*.105f,a.tip,.024f,Art.Iron);
                Blob(tail,0xffad43,.042f,.042f,.042f,5);
                if (a.stuck <= 0) Rod(tail-axis*.75f,tail,.012f,Art.Bone);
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
            var cave=land.CaveAt(eye);
            if(cave.id!=0 && land.Below(eye) && eye.Z>cave.pos.Z+8)
            {
                Draw(Get("mine"+land.seed+"/"+cave.id,()=>land.Passage(cave,true)),Matrix4x4.Identity);
                Seams(cave);
            }
            else if(cave.id!=0)
                Put(Get("waterAroundCave",()=>{
                    var g=new Geo();
                    void Water(float x,float z,float u,float v) => g.Quad(V(x,0,z),V(x,0,v),V(u,0,v),V(u,0,z),0x477b7a);
                    Water(-240,-240,-10,240);
                    Water(10,-240,240,240);
                    Water(-10,-240,10,-3);
                    Water(-10,31,10,240);
                    return g;
                }),V(cave.pos.X,0,cave.pos.Z),0,1,2);
            else Put(Get("water", () => { var g = new Geo(); g.Quad(V(-180, 0, -180), V(-180, 0, 180), V(180, 0, 180), V(180, 0, -180), 0x477b7a); return g; }), V(eye.X, 0, eye.Z), 0, 1, 2);
            Put(Get("sky", () => { var g = new Geo(); g.Box(Vector3.Zero, 580, 580, 580, 0xffffff); return g; }), eye, 0, 1, 1);
            if (!land.Below(eye))
            {
                DistantPeaks();
                Put(Get("ridge", RidgeLine), eye-Up*(.81f*Max(0,eye.Y-8)), 0, 1, 3);
            }
            if (crimson>.08f && !land.Below(eye))
                for(int ember=0;ember<(mobile ? 22 : 49);ember++)
                {
                    float x=(eye.X+2048-ember*11.2f+Sin(time*.46f+ember))%26-13;
                    float z=(eye.Z+2048-ember*7.62f-time*.26f)%26-13;
                    float height=(time*.42f+ember*2.3f)%8-3;
                    Blob(eye+V(-x,height,-z),0xff532d,.017f*crimson,.028f*crimson,.014f*crimson,5);
                }
            foreach (var b in state.structures)
            {
                if (D(eye, b.p) > 105)
                    continue;
                bool door = b.kind == B.Door, chest = b.kind == B.Chest;
                float yaw = b.rot * PI / 2;
                Put(part(b.kind, b.Door || chest), b.p, yaw);
                if (b.kind == B.Gate || b.kind == B.Wicket)
                {
                    var gate = Get("gateLeaf", () => Art.GateLeaf());
                    float width = b.kind == B.Wicket ? .46f : 1;
                    Draw(gate,Matrix4x4.CreateScale(width,1,1)*TR(V(-1.35f*width,0,0),-1.58f*Ease(b.hinge))*TR(b.p,yaw));
                }
                if (b.kind==B.Beacon)
                {
                    var crown=b.p+Up*2.76f;
                    Blob(crown,0xa0faff,.344f,.39f,.344f,5);
                    for(int i=0;i<6;i++)
                    {
                        var mote=crown+Dir(i*Turn/6+time)*.55f+Up*(.32f*Sin(time*2+i));
                        Blob(mote,0xbdffff,.043f,.066f,.043f,5);
                    }
                }
                if (b.hanging && b.kind==B.Lantern)
                    Rod(b.p+Up*.61f,b.p+Up*.82f,.031f,Art.Iron);
                else if (b.mounted && b.kind==B.Lantern)
                {
                    var hook=b.p+Up*.65f;
                    Rod(hook,hook-Dir(yaw)*.32f,.029f,Art.Iron);
                    Rod(hook,hook-Dir(yaw)*.29f-Up*.17f,.02f,Art.Iron);
                }
                if (b.kind==B.Catcher)
                {
                    if (b.fuel>.01f) Put(Get("barrelWater",()=>{
                        var water=new Geo();
                        water.Tube(Vector3.Zero,Up*.022f,.453f,.453f,0x55b6cf,12);
                        return water;
                    }),b.p+Up*(.054f+.226f*b.fuel),0,.84f+.045f*b.fuel);
                    for(int tick=1;tick<=4;tick++)
                    {
                        var mark=b.p+Up*(.098f+.184f*tick)-Dir(yaw)*(.41f+.017f*tick);
                        var edge=Dir(yaw+PI/2)*.094f;
                        Rod(mark-edge,mark+edge,.029f,b.fuel>=tick ? 0x63dcfc : 0x241c17);
                    }
                }
                if (b.kind == B.Lantern && !b.open)
                    Blob(b.p+Up*.32f,0xffc46a,.104f,.154f,.104f,5);
                if (Catalog.Bed(b.kind) && b.fuel > 0)
                {
                    float size = .14f + .64f*Sat(b.fuel/180);
                    for (int j=-1;j<=1;j++)
                        Put(Get("sprout",()=>Art.Plant(Node.Fiber,1,false,0)), b.p+Dir(yaw+PI/2)*(.5f*j)+Up*.22f,j,size);
                    if (b.fuel >= 180)
                        for(int j=0;j<6;j++)
                        {
                            bool squash=b.kind==B.SquashBed, beans=b.kind==B.BeanBed;
                            var fruit=b.p+Dir(j*2.4f)*.4f+Up*(squash ? .37f:.69f);
                            Blob(fruit,squash?0xe5882c:beans?0x91c255:0xfcd164,squash ? .29f:beans ? .044f:.087f,.22f,squash ? .25f:.074f);
                        }
                }
                if (door || chest)
                {
                    var swing = Ease(b.hinge);
                    var pivot = door ? TR(V(-.72f, 0, 0), -1.72f * swing) : TR(V(0, .84f, .42f), 0, 1.72f * swing);
                    Draw(Get(door ? "door" : "lid", () => Art.Leaf(door)), pivot * TR(b.p, yaw));
                }
                if (Catalog.Deck(b.kind))
                    for (int leg = 0; leg < 4; leg++)
                    {
                        var post = b.p + V((leg % 2 == 0 ? -1 : 1)*(b.XExtent-.17f), .05f, (leg < 2 ? -1 : 1)*(b.ZExtent-.17f));
                        var soil = land.Ground(post);
                        if (post.Y - soil.Y > .11f)
                            Rod(soil - Up * .2f, post, .142f, Art.Bark);
                    }
                if (b.kind == B.Fire && b.fuel > 0)
                    Flames(b.p);
                if(b.kind==B.Wall && b.level>=3)
                    Put(Get("masonry",()=>{
                        var g=new Geo();
                        for(int row=0;row<7;row++)
                        {
                            int count=4+row%2;
                            for(int j=0;j<count;j++)
                                g.Box(V((j+.5f)*3/count-1.5f,.17f+row*.34f,0),3f/count-.017f,.328f,.255f,
                                    Geo.Tint(0x797875,.8f+.45f*Rand(row,j,27)));
                        }
                        return g;
                    }),b.p,yaw);
                if (b.level>0 && (b.Solid || b.Slab))
                {
                    int metal=b.level==4 ? Art.Iron : b.level==3 ? 0x7f7869 : Art.Bark;
                    var along=Dir(yaw+PI/2)*(.89f*b.Width);
                    var middle=b.p+Up*(b.Slab ? b.Datum-b.p.Y-.05f : b.Low ? .45f : 1.13f);
                    for(int side=-1;side<=1;side+=2)
                    {
                        var rail=middle+(b.Slab ? Dir(yaw)*(.84f*b.Depth) : Up*(b.Low ? .31f : .79f))*side;
                        if (!b.Door) Rod(rail-along,rail+along,b.level>=3 ? .15f : .092f,metal);
                        else Blob(middle+along*side,metal,.109f,b.Low ? .45f : 1.11f,.109f);
                    }
                    if (!b.Door && !b.Slab && b.level>=2 && b.kind!=B.Window)
                        Rod(middle-along-Up*.32f,middle+along+Up*.32f,.113f,metal);
                }
                if (b.hp*2<b.MaxHP && b.Solid && !b.Door)
                    for (int j=-1;j<=1;j+=2)
                    {
                        var crack=b.p+Up*.73f+Dir(yaw)*j*.163f;
                        Rod(crack,crack+Up*.33f+Dir(yaw+PI/2)*.21f,.025f,Art.Ink);
                    }
            }
            foreach (var d in state.drops)
            {
                if (d.carcass)
                {
                    if (D(d.p,eye) < 85)
                        Creature(new Beast { p=d.p, kind=d.species, yaw=d.yaw }, Ease(Sat((920-d.time)/.78f)));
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
            if (state.traveller != null && D(state.traveller.p,eye)<95) TravellerModel(state.traveller);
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
                float age = animationTime - cue.at;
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
                Blob(p + Dir(j * 2.39f) * .183f + Up * h, j % 2 == 0 ? 0xce4914 : 0xe99039, .122f, h * .82f, .137f, 5);
            }
            for (int j = 0; j < 7; j++)
                Blob(p + Dir(j * 1.28f + time) * .31f + Up * (.46f + (time + j * .65f) % 1.31f), 0xffba51, .012f, .034f, .014f, 5);
        }
        internal void Creature(Beast a,float collapse = 0)
        {
            if (!animals.TryGetValue(a.kind, out var r))
            {
                r = Art.Animal(a.kind);
                animals.Add(a.kind, r);
            }
            int fx = a.hurt > 0 ? 8 : 0;
            float rear = Ease(a.raise), lean = rear * 1.215f, gait = Sin(a.gait) * .43f, breath = .013f * Sin(time * 2 + a.id);
            Shadow(a.p, r.size * .47f, r.size * .72f);
            float lift = a.Lift;
            if (a.windup>0 && (a.kind==K.Widow || a.kind==K.Tempest))
            {
                bool lightning=a.kind==K.Tempest;
                float radius=lightning ? 2.6f : 1.7f;
                for(int i=0;i<22;i++)
                {
                    var p=a.aim+Dir(i*Turn/22)*radius;
                    p.Y=Max(land.Surface(p),a.aim.Y)+.085f;
                    Rod(p,p+Up*(.09f+.12f*Sin(i+time*12)),.034f,lightning?0x7fd0ff:0xefdda9);
                }
                if (lightning)
                    for(int i=0;i<5;i++)
                    {
                        var p=a.aim+Up*(i+1);
                        Rod(p,p+V(.14f*Sin(time*19+i),.96f,-.12f),.039f,0x8fd8fe);
                    }
                else Rod(a.p+Up*1.35f,a.aim+Up*.14f,.018f,0xd8d3b8);
            }
            else if (a.windup>0)
            {
                bool ice=a.kind==K.Wechuge;
                var raised=a.p+Up*(a.Height*.86f)+Dir(a.yaw+1)*.49f;
                Blob(raised,ice ? 0xacebff : 0xff9b56,.18f,.23f,.18f,5);
                for (int n=0;n<7;n++)
                    Blob(raised+Dir(time*6+n*Turn/7)*(.15f+.35f*a.windup),Art.Bone,.026f,.037f,.026f,5);
            }
            var root = TR(a.p + Up*(lift + collapse*.29f*r.size), a.yaw, 0, collapse*1.51f, r.size);
            if (a.kind == K.Mothman || a.kind == K.Tempest)
                for (int j=-1;j<=1;j+=2)
                {
                    var wing = Get("mothWing",Art.Wing);
                    Draw(wing,TR(V(j*.14f,1.6f,-.07f), (j<0 ? PI : 0) + j*(.47f+.62f*Sin(time*7)),0,j*.14f)*root);
                }
            if (a.kind==K.HollowKing) lean=-.84f*a.speed;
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
                    if (a.kind == K.Mothman) Blob(point+Dir(a.yaw)*.045f,0xff2717,.045f,.063f,.041f,5);
                    else Blob(point, a.kind == K.Watcher ? 0xb7e8cb : 0xef955f, .012f, .008f, .012f, 5);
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
                var fore = TR(shoulder, 0, (a.windup > 0 && j>0 ? -2.52f : gait * j) + lean * .74f + breath * 3, j * rear * .31f) * body;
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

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
        readonly Dictionary<int,(Geo shade,ulong live)> silhouettes=
            new Dictionary<int,(Geo,ulong)>();
        void ForgetLight(int key)
        {
            if(!silhouettes.TryGetValue(key,out var old)) return;
            release?.Invoke(old.shade);
            silhouettes.Remove(key);
        }
        void WoodlandLight(int key,List<Spot> contents)
        {
            ulong live=0;
            for(int n=0;n<contents.Count;n++)
                if(!contents[n].Site && !state.Gone(contents[n].id)) live|=1UL<<n;
            if(!silhouettes.TryGetValue(key,out var batch) || batch.live!=live)
            {
                ForgetLight(key);
                var shade=new Geo();
                for(int j=0;j<contents.Count;j++)
                {
                    if((live&(1UL<<j))==0) continue;
                    var s=contents[j];
                    // Project short, tapered shadows onto the actual local slope.
                    // The sun's azimuth is fixed for the full day/night cycle.
                    var away=V(-.4037f,0,-.9149f);
                    var side=V(.9149f,0,-.4037f);
                    bool pine=s.kind==Node.Pine;
                    float h=(pine?13:s.kind==Node.Birch?9:10)*s.scale*(.83f+.31f*Rand(0,s.id&3,45473));
                    int segments=s.Tree ? 7 : 2;
                    float len=s.Tree ? h*.78f : .86f*s.scale;
                    var left=s.pos+Up*.033f;
                    var right=left;
                    for(int i=0;i<=segments;i++)
                    {
                        float t=i/(float)segments;
                        float w=s.Tree ? (i<2 ? .13f : pine ? (1-t)*2.4f : 1.94f*Max(0,1-Abs(t-.62f)*2.6f)) :
                            i==1 ? .42f : .04f;
                        var center=s.pos+away*(len*t-.25f);
                        var width=side*(w*s.scale);
                        var a=land.Ground(center-width)+Up*.038f;
                        var b=land.Ground(center+width)+Up*.038f;
                        if(i!=0) shade.Quad(left,right,b,a,0x1f2429);
                        left=a; right=b;
                    }
                }
                silhouettes[key]=batch=(shade,live);
            }
            Draw(batch.shade,Matrix4x4.Identity,4);
        }
        void Trees(int key, List<Spot> list,Geo terrain)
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
                int count=terrain.Count;
                for(int i=0;i<list.Count;i++)
                    if((mask & (1UL<<i))!=0) count+=Canopy(list[i]).Count;
                mesh.pos.Capacity=mesh.col.Capacity=count;
                mesh.pos.AddRange(terrain.pos);
                mesh.col.AddRange(terrain.col);
                for (int n = 0; n < list.Count; n++)
                {
                    if ((mask & (1UL << n)) == 0)
                        continue;
                    var s = list[n];
                    mesh.Join(Canopy(s), TR(s.pos, s.yaw, 0, 0, s.scale));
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
        readonly Geo[] canopies=new Geo[48];
        Geo Canopy(Spot s)
        {
            int key=(int)s.kind*16+state.Season*4+(s.id&3);
            return canopies[key] ??= Art.Canopy(s.kind,s.id&3,state.Season);
        }
        Geo PassageMesh(Spot cave) => Get("passage"+land.seed+"/"+cave.id,()=>land.Passage(cave));
        readonly Geo[] outlines=new Geo[(int)Node.SurveyPost+1];
        Geo Outline(Node kind) => outlines[(int)kind] ??= Art.Outline(kind);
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
            g.pos.Capacity=g.col.Capacity=far ? 744 : 10560;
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
                    if(cliff || p.Y>86)
                        c=SlopeColor(p.Y,(Abs(p.Y-e.Y)+Abs(t.Y-q.Y))/step,x,z,c);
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
                    if (!far && !cliff && p.Y > .45f && road > 1.8f && Rand(x, z, 164) > .29f && !land.Yard(x+.5f,z+.5f) &&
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
        // All levels sample the same map, in world coordinates. No cutout
        // at the snowline and no second projected mountain behind the first.
        public const float SummitRange=1500;
        readonly List<Spot> landmarks=new List<Spot>();
        Geo FarTower(Node kind)=>Get("farTower"+kind,()=>{
            var g=new Geo();
            bool cell=kind==Node.CellTower;
            float height=cell?84:12;
            for(int i=0;i<4;i++)
            {
                var p=V(i%2==0?-2.1f:2.1f,0,i<2?-2.1f:2.1f);
                g.Tube(p-Up*.4f,p+Up*height,.18f,.14f,cell?Art.Iron:Art.Bark,4);
                var q=V(-p.X,0,p.Z);
                for(int j=0;j<height/7;j++)
                    g.Tube(p+Up*(j*7),q+Up*((j+1)*7),.095f,.095f,Art.Iron,4);
            }
            for(int i=1;i<=(cell?3:1);i++)
                g.Box(Up*(height*i/(cell?3:1)),5.3f,.25f,5.8f,Art.Iron);
            if(cell)g.Tube(Up*height,Up*96,.28f,.09f,Art.Rust,4);
            else g.Box(Up*15,5.9f,.3f,6.1f,Art.Rust);
            return g;
        });
        static bool TallSite(Node k) => k==Node.Relay || k==Node.Tower ||
            k==Node.Waterworks || k==Node.Dispatch || k==Node.Firewatch || k==Node.CellTower;
        float PatchDistance2(int x,int z,int size)
        {
            float h=size*.5f;
            float dx=Max(0,Abs(eye.X-x-h)-h), dz=Max(0,Abs(eye.Z-z-h)-h);
            return dx*dx+dz*dz;
        }
        bool Split(int x,int z,int size)
        {
            int reach=size==48 ? (mobile ? 88 : 132) : size==96 ? (mobile ? 160 : 232) :
                size==192 ? (mobile ? 296 : 392) : (mobile ? 556 : 728);
            return PatchDistance2(x,z,size)<reach*reach;
        }
        int Spacing(int size) => size==48 ? 6 : size==96 ? 12 : 24;
        Geo Foothills(int x,int z,int size,int mask)
        {
            int step=Spacing(size), n=size/step;
            var g=new Geo();
            g.pos.Capacity=g.col.Capacity=n*n*(step<=12 ? 12 : 6)+
                (mask==0 ? 0 : n*(step==6 ? 42 : 20));
            for(int i=0;i<=n;i++)
                for(int j=0;j<=n;j++)
                    terrainGrid[i*25+j]=land.Point(x+i*step,z+j*step);
            for(int i=0;i<n;i++)
                for(int j=0;j<n;j++)
                {
                    int k=i*25+j;
                    var a=terrainGrid[k]; var b=terrainGrid[k+1];
                    var c=terrainGrid[k+26]; var d=terrainGrid[k+25];
                    float h=(a.Y+b.Y+c.Y+d.Y)*.25f;
                    float grade=(Abs(a.Y-c.Y)+Abs(b.Y-d.Y))/step;
                    int u=x+i*step,v=z+j*step;
                    float grain=Rand(u,v,land.seed);
                    int color=SlopeColor(h,grade,u,v,state.Season==2 ? 0x909786 :
                        state.Season==1 ? 0x807144 : h<1 ? 0x807457 : 0x4e683f);
                    color=Tint(color,.965f+.067f*grain);
                    int edges=mask & ((i==0?1:0)|(j==n-1?2:0)|(i==n-1?4:0)|(j==0?8:0));
                    if(edges==0) g.Quad(a,b,c,d,color);
                    else
                    {
                        // Subdivide only the edge shared with finer geometry.
                        // The 24 m near tiles have one-metre perimeter vertices.
                        var mid=land.Point(u+step*.5f,v+step*.5f);
                        int divisions=size==48 ? step : step/Spacing(size/2);
                        void Edge(Vector3 p,Vector3 q,int bit)
                        {
                            var last=p;
                            if((edges&bit)!=0)
                                for(int l=1;l<divisions;l++)
                                {
                                    var next=land.Ground(p+(q-p)*l/divisions);
                                    g.Tri(mid,last,next,color);
                                    last=next;
                                }
                            g.Tri(mid,last,q,color);
                        }
                        Edge(a,b,1); Edge(b,c,2); Edge(c,d,4); Edge(d,a,8);
                    }
                    if(step<=12 && a.Y>1.1f && a.Y<72 && grade<1.06f && grain>.31f)
                    {
                        var root=a-Up*1.1f;
                        float height=7+grain*8;
                        var side=Dir(grain*21)*Min(step*.45f,3.3f);
                        int leaf=Tint(state.Season==1 && grain<.67f ? 0x825433 : 0x264737,.82f+.38f*grain);
                        g.Tri(root-side,root+side,root+Up*height,leaf);
                        side=Vector3.Cross(Up,side);
                        g.Tri(root-side,root+side,root+Up*height,leaf);
                    }
                }
            return g;
        }
        int SlopeColor(float h,float grade,int x,int z,int grass)
        {
            float seam=land.Noise(x*.041f,z*.053f,912);
            float stripe=land.Noise(x*.028f,h*.053f+z*.023f,510);
            int rock=Blend(0x4d515b,0x90847c,.19f+.51f*stripe+.16f*seam);
            float snow=Sat((h-94+22*seam-7*Min(3,grade))/16);
            if(snow>0)
            {
                int ice=Blend(0x84a8cf,0xfffdf2,.19f+stripe*.71f);
                return Blend(rock,ice,snow*(1-.51f*Sat((grade-2.6f)*.78f)*Sat((174-h)/48)));
            }
            return Blend(grass,rock,Sat((grade-.71f)*1.43f));
        }
        // Conservative horizontal cone for desktop, with extra room on
        // ultrawide screens and for the much wider headset field of view.
        float cone;
        void DrawPatch(int x,int z,int size)
        {
            float d2=PatchDistance2(x,z,size);
            if(d2>SummitRange*SummitRange) return;
            float facing=dir.X*(x+size*.5f-eye.X)+dir.Z*(z+size*.5f-eye.Z);
            if(Abs(dir.Y)<.68f && facing < cone*Sqrt(d2)-size*.74f) return;
            if(Split(x,z,size))
            {
                if(size==48) return; // the four regular terrain tiles own this square
                int sub=size/2;
                DrawPatch(x,z,sub);
                DrawPatch(x+sub,z,sub);
                DrawPatch(x,z+sub,sub);
                DrawPatch(x+sub,z+sub,sub);
                return;
            }
            int level=size==48 ? 0 : size==96 ? 1 : size==192 ? 2 : 3;
            int mask=size>48 && Spacing(size)==Spacing(size/2) ? 0 :
                (Split(x-size,z,size)?1:0)|(Split(x,z+size,size)?2:0)|
                (Split(x+size,z,size)?4:0)|(Split(x,z-size,size)?8:0);
            int key=-1-((Wilderness.Key(x/size,z/size)*4+level)*16+mask);
            used.Add(key);
            if(!tiles.TryGetValue(key,out var mesh)) tiles[key]=mesh=Foothills(x,z,size,mask);
            Draw(mesh,Matrix4x4.Identity,3);
        }
        void Horizon()
        {
            for(int x=(int)Floor((eye.X-SummitRange)/384);x<=(int)Floor((eye.X+SummitRange)/384);x++)
                for(int z=(int)Floor((eye.Z-SummitRange)/384);z<=(int)Floor((eye.Z+SummitRange)/384);z++)
                    DrawPatch(x*384,z*384,384);
            foreach(var site in landmarks)
            {
                float d=D(eye,site.pos);
                var closest=site.pos+Up*Clip(eye.Y-site.pos.Y,0,site.HighTower?site.Platform+12:site.Summit?40:site.kind==Node.Relay?31:7);
                if(d>(site.kind==Node.CellTower ? 1500 : site.kind==Node.Relay ? 960 : 510) || d>145 && Vector3.Dot(dir,closest-eye)<-42-.25f*d) continue;
                if(d>145)
                    {
                        Put(site.HighTower?FarTower(site.kind):Outline(site.kind),site.pos);
                        if(site.Summit) Put(Get("relayTop",()=>{
                            var g=new Geo();
                            g.Tube(V(0,26,1),V(0,40,1),.39f,.16f,Art.Rust,4,false);
                            g.Box(V(0,36,1),3,.32f,3,Art.Iron);
                            return g;
                        }),site.pos);
                    }
                else Put(home(site.kind),site.pos);
                if(site.Summit && d<=145)
                {
                    Put(Get("summit",Art.Summit),site.pos);

                }
                if(site.kind==Node.CellTower && d<=145)
                    for(int i=0;i<2;i++)
                        if(!state.Gone(Spot.TowerGliderId(i)))
                            Put(Get("deltaWing",Art.WingFrame),site.GliderPoint(i)+Up*.18f,PI,.39f);
                if(site.HighTower && Sin(time*3)>0)Blob(site.pos+Up*(site.kind==Node.CellTower?96:15.2f),0xff5126,.28f,.3f,.28f,5);
                if(site.kind==Node.Relay && Sin(time*3)>0)
                    Blob(site.pos+V(0,site.Summit?40:31,1.3f),0xff5126,.21f+d*.00065f,.27f+d*.00065f,.23f,5);
            }
        }
        Geo TrophyMesh(Piece b)
        {
            K kind=(K)b.postId;
            if(kind<K.Hollow || kind>K.Hidebehind || kind==K.Longman)return part(B.Trophy,false);
            return Get("placedTrophy"+kind,()=>{
                var g=new Geo();g.Join(Art.Building(B.Trophy),Matrix4x4.Identity);
                g.Join(Art.Animal(kind).head,TR(Up*1.32f,PI,0,0,.64f));return g;
            });
        }
        Geo LadderMesh(Piece b)
        {
            if(Abs(b.LadderHeight-2.4f)<.04f)return part(B.Ladder,false);
            int ticks=(int)Round(b.LadderHeight*100);
            return Get("hangingLadder"+ticks,()=>{
                var g=new Geo();float height=ticks*.01f;
                for(int i=-1;i<=1;i+=2)g.Box(V(i*.52f,height*.5f,0),.11f,height,.13f,Art.Bark);
                for(float y=.15f;y<height;y+=.3f)g.Box(Up*y,1.08f,.085f,.14f,Art.Honey);
                return g;
            });
        }
        void World()
        {
            used.Clear();
            if(FieldScene()) return;
            bool outside=!land.Below(eye);
            cone=xr ? -.43f : Max(-.17f,.46f-.85f*Abs(dir.Y));
            int ax = Wilderness.Tile(eye.X), az = Wilderness.Tile(eye.Z), n = mobile ? 6 : 8;
            for (int i = -n; i <= n; i++)
                for (int j = -n; j <= n; j++)
                {
                    int a = ax + i, b = az + j;
                    float x = a * 24 + 12, z = b * 24 + 12;
                    var center = V(x, eye.Y, z);
                    float d = D(eye, center);
                    if (!Split((a&~1)*24,(b&~1)*24,48) || xr && d>48 && Abs(dir.Y)<.68f && Vector3.Dot(dir,center-eye)<-.49f*d)
                        continue;
                    bool far = d > (mobile ? 30 : 46);
                    int key = Wilderness.Key(a, b) * 2 + (far ? 1 : 0);
                    used.Add(key);
                    // Keep the tile cached when turning, but skip distant scenery behind the camera.
                    if (!xr && d>40 && Abs(dir.Y)<.78f &&
                        dir.X*(center.X-eye.X)+dir.Z*(center.Z-eye.Z)<cone*d-18) continue;
                    if (!tiles.TryGetValue(key, out var terrain))
                    {
                        terrain = Terrain(a, b, far);
                        tiles[key] = terrain;
                    }
                    if (d > (mobile ? 104 : 154))
                    {
                        Draw(terrain,Matrix4x4.Identity);
                        continue;
                    }
                    var contents = land.TileAt(a, b);
                    bool merged = (xr || mergeTrees) && far && d > 49 && contents.Count <= 64;
                    if (merged) Trees(key,contents,terrain);
                    else Draw(terrain,Matrix4x4.Identity);
                    if(!far && contents.Count<=64 && outside) WoodlandLight(key,contents);
                    foreach (var s in contents)
                    {
                        if (merged && !s.Site)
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
                            if(!outside || !TallSite(s.kind)) Put(home(s.kind),s.pos);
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
                                Draw(PassageMesh(s),Matrix4x4.Identity);
                                if (!state.Gone(s.id))
                                {
                                    var cache=land.Chamber(s,0,28);
                                    for (int rock=-1;rock<=1;rock++) Blob(cache+V(rock*.26f,.56f,.17f),0x82a19a,.11f,.18f,.14f,5);
                                }
                            }
                            if (s.Cache && !state.Gone(s.id))
                                Put(part(B.Chest, false), s.Chest);
                        }
                        else
                        {
                            if (s.Tree && dist < 15)
                            {
                                var root = s.pos - Up*.12f;
                                Blob(root, 0x524729, s.scale*.46f,.155f,s.scale*.44f);
                            }
                            Put(plant(s, dist > (mobile ? 17 : 30)), s.pos, s.yaw, s.scale);

                        }
                    }
                }
            if(outside) Horizon();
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
                Blob(shard.p,shard.ice ? 0x766454 : Art.Bone,.16f,.19f,.16f,5);
                Rod(shard.p,shard.p-trail*.74f,.059f,shard.ice ? 0x514236 : Art.Cloth);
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
            if (tiles.Count > used.Count+(mobile ? 180 : 395))
            {
                // Releasing GPU meshes can stall the render thread. Stagger
                // cleanup over frames and keep hot tiles across camera turns.
                discard.Clear();
                foreach (int key in tiles.Keys)
                {
                    if (used.Contains(key)) continue;
                    discard.Add(key);
                    if(discard.Count==12) break;
                }
                foreach (int key in discard)
                {
                    if (groves.TryGetValue(key, out var trees))
                    {
                        release?.Invoke(trees.geo);
                        groves.Remove(key);
                    }
                    ForgetLight(key);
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
                    Water(-1640,-1640,-10,1640);
                    Water(10,-1640,1640,1640);
                    Water(-10,-1640,10,-3);
                    Water(-10,31,10,1640);
                    return g;
                }),V(cave.pos.X,0,cave.pos.Z),0,1,2);
            else Put(Get("water", () => { var g = new Geo(); g.Quad(V(-1540, 0, -1540), V(-1540, 0, 1540), V(1540, 0, 1540), V(1540, 0, -1540), 0x477b7a); return g; }), V(eye.X, 0, eye.Z), 0, 1, 2);
            Put(Get("sky", () => { var g = new Geo(); g.Box(Vector3.Zero, 3400, 3400, 3400, 0xffffff); return g; }), eye, 0, 1, 1);
            if (crimson>.08f && !land.Below(eye))
                for(int ember=0;ember<(mobile ? 22 : 49);ember++)
                {
                    float x=(eye.X+2048-ember*11.2f+Sin(time*.46f+ember))%26-13;
                    float z=(eye.Z+2048-ember*7.62f-time*.26f)%26-13;
                    float height=(time*.42f+ember*2.3f)%8-3;
                    Blob(eye+V(-x,height,-z),0xff532d,.017f*crimson,.028f*crimson,.014f*crimson,5);
                }
            if(state.cables.Count>0)
            {
                cablePosts.Clear();
                foreach(var post in state.structures)
                    if(post.kind==B.ZipPost && post.hp>0) cablePosts[post.postId]=post;
                foreach(var line in state.cables)
                    if(cablePosts.TryGetValue(line.a,out var a) && cablePosts.TryGetValue(line.b,out var b)) DrawLine(a,b,line.rise);
            }
            foreach (var b in state.structures)
            {
                if (D(eye, b.p) > (b.kind==B.ZipPost ? 310 : 105))
                    continue;
                bool door = b.kind == B.Door, chest = b.kind == B.Chest;
                float yaw = b.rot * PI / 2;
                Put(b.kind==B.Ladder?LadderMesh(b):b.kind==B.Trophy?TrophyMesh(b):part(b.kind, b.Door || chest), b.p, yaw);
                if (b.kind == B.Gate || b.kind == B.Wicket)
                {
                    var gate = Get("gateLeaf", () => Art.GateLeaf());
                    float width = b.kind == B.Wicket ? .46f : 1;
                    Draw(gate,Matrix4x4.CreateScale(width,1,1)*TR(V(-1.35f*width,0,0),-1.58f*Ease(b.hinge))*TR(b.p,yaw));
                }
                if(b.kind==B.Tripwire && !b.open)
                {
                    var axis=Dir(yaw+PI/2);
                    Rod(b.p+Up*.33f-axis,b.p+Up*.33f+axis,.014f,Art.Bone);
                }
                if(b.kind==B.Loop || b.kind==B.FishPot)
                {
                    if(b.open)
                    {
                        bool fish=b.kind==B.FishPot;
                        var body=b.p+Up*(fish?.51f:.16f);
                        Blob(body,fish?0x77aeb3:Art.Bark,.23f,.115f,.116f,6);
                        if(!fish) for(int i=-1;i<=1;i+=2) Blob(body+V(.14f,.116f,i*.05f),Art.Honey,.043f,.124f,.024f,5);
                        Blob(b.p+Up*.88f,0xffc449,.07f,.07f,.07f,5);
                    }
                    else if(b.fuel>0)Blob(b.p+Up*(b.kind==B.FishPot?.55f:.11f),0xce3935,.055f,.056f,.055f,5);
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
                if(b.kind==B.Furnace && b.fuel>0)
                    Blob(b.p+Dir(yaw)*.623f+Up*.45f,0xff933f,.19f,.12f,.025f,5);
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
                if (D(a.p, eye) < 95 && (!title || a.kind==K.Hollow || a.kind==K.Elk || a.reveal>.01f))
                    Creature(a);
            if(outside && !title) StormEffects();
            if (state.Night && !title)
                Apparitions();
        }
        // Bolt variants are built once, with a fixed channel for the whole discharge.
        // Each peer chooses the same mesh and rotation from the impact cue.
        readonly Geo[] channels=new Geo[4];
        internal static Geo BoltMesh(int seed)
        {
            var g=new Geo();
            var p=Vector3.Zero;
            for(int j=0;j<32;j++)
            {
                float step=.58f+.135f*j;
                var q=p+Up*step+Dir(Rand(j,2,seed)*Turn)*step*(.17f+.69f*Rand(j,7,seed));
                float radius=.062f+j*.005f;
                g.Tube(p,q,radius,radius+.006f,0xf3fcff,5);
                // Ionized edge runs down one side, leaving the white core exposed.
                g.Tube(p+Vector3.UnitX*radius,q+Vector3.UnitX*(radius+.006f),radius*.6f,radius*.62f,0x7ebdff,4,false);
                if(j%4==2)
                {
                    var a=q;
                    float heading=Turn*Rand(j,9,seed);
                    int count=4+j/5;
                    for(int k=0;k<count;k++)
                    {
                        var next=a+(Dir(heading+Rand(j,k+20,seed)*1.7f-.85f)-
                            Up*(.28f+.54f*Rand(j,k+40,seed)))*step*.93f;
                        float width=radius*.6f/count;
                        g.Tube(a,next,width*(count-k),width*(count-k-1),k<2?0xd5efff:0x82b8ff,4,false);
                        if(k%3==1)g.Tube(a,a+(Dir(heading+1.45f)-Up*.39f)*step*1.6f,width*(count-k)*.6f,0,0x7299ec,4);
                        a=next;
                    }
                }
                p=q;
            }
            return g;
        }
        static Geo GroundArcs()
        {
            var g=new Geo();
            for(int i=0;i<13;i++)
            {
                var dir=Dir(Turn*i/13);
                var joint=dir*(.25f+Rand(i,1,22)*.48f)+Up*(.21f+Rand(i,2,22)*.5f);
                g.Tube(Up*.045f,joint,.041f,.028f,0xe7fcff,4);
                g.Tube(joint,Dir(Turn*i/13+.23f)*Run.BoltRadius*(.55f+.45f*Rand(i,3,22)),.03f,0,0x79baff,4);
            }
            return g;
        }
        void StrikeWarning(Vector3 center,float progress)
        {
            if(D(center,eye)>65)return;
            float t=Sat(progress);
            int count=mobile?12:18;
            int glow=t>.79f ? 0xf5faff : 0x75d5ff;
            for(int j=0;j<count;j++)
            {
                float angle=j*Turn/count;
                var p=center+Dir(angle)*Run.BoltRadius;
                p.Y=Max(center.Y,land.Surface(p))+.095f;
                var q=p+(Dir(angle+Turn/count)-Dir(angle))*Run.BoltRadius*.77f;
                q.Y=Max(center.Y,land.Surface(q))+.095f;
                Rod(p,q,.024f+t*.022f,glow,5);
                if(j%3==0)
                    Rod(p,p+Up*(.18f+(.55f+.24f*Sin(animationTime*10+j))*t)-Dir(angle)*.18f,.024f,glow,5);
            }
            Blob(center+Up*.12f,glow,.09f+.13f*t,.10f+.34f*t,.09f+.13f*t,5);
        }
        internal void StormEffects()
        {
            if(state.strikeAt>0)StrikeWarning(state.stormMark,1-(state.strikeAt-animationTime)/Run.WeatherWarning);
            foreach(var cue in state.sounds)
            {
                if(!cue.bolt || cue.sound!=Sfx.thunder || D(cue.p,eye)>145)continue;
                float age=Max(0,animationTime-cue.at);
                if(age>.52f)continue;
                int variant=cue.id&3;
                float angle=Rand(cue.id,27,state.seed)*Turn;
                if(age<.32f)
                {
                    var mesh=channels[variant]??=BoltMesh(variant+32);
                    Draw(mesh,TR(cue.p,angle),age<.21f?5:0);
                }
                float decay=1-Ease(age/.52f);
                Draw(Get("bolt-spray",GroundArcs),TR(cue.p+Up*.04f,angle,0,0,decay),5);
                Blob(cue.p+Up*.14f,0xd2ecff,.43f*decay,.62f*decay,.43f*decay,5);
            }
        }
        void Apparitions()
        {
            foreach (var cue in state.sounds)
            {
                if (cue.sound != Sfx.rasp || cue.actor != 0)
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
            Draw(Get("shadow", () => {
                var g=new Geo();
                for(int i=0;i<10;i++) g.Tri(Vector3.Zero,Dir(i*Turn/10),Dir((i+1)*Turn/10),0x17202a);
                return g;
            }),Matrix4x4.CreateScale(a,.012f,b*1.48f)*TR(p+Up*.029f-Dir(.42f)*(b*.45f),.42f),4);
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
        // Wing hinges are in local space. Rotating the tip relative to the wrist
        // keeps the leading edge connected while the feathers trail the downstroke.
        internal void FlyPose(Beast a,Rig r,Matrix4x4 root,int fx,float collapse)
        {
            bool moth=a.kind==K.Mothman;
            float delta=state==null?0:Clip(animationTime-state.elapsed,0,.12f);
            float cycle=(a.age+delta)%9;
            float dive=moth?Ease(Sat((cycle-3.68f)/.8f))*Ease(Sat((7.53f-cycle)/.67f)):0;
            float climb=moth?Sin(PI*Sat((cycle-6.9f)/1.62f)):0;
            float charge=!moth && a.windup>0?Ease(Sat(1-(a.windup-delta)/Run.TempestWarning)):0;
            float cast=moth?0:Ease(Sat((a.recovery-delta-4.87f)/.53f));
            float phase=animationTime*(moth?13.6f:5.45f)+a.id*2.39f;
            float glide=moth?dive:Sat(.54f+.65f*Sin(animationTime*1.62f+a.id));
            float beat=(1-glide*.83f)*(1-charge)*(1-collapse);
            float flap=Sin(phase)+.16f*Sin(2*phase-.37f);
            float lag=Sin(phase-.87f);
            float pitch=(moth?.23f:.34f)+dive*.69f-climb*.52f-charge*.57f+cast*.44f+.062f*flap*beat;
            float roll=a.bank*(1-collapse);
            var pivot=Up*1.34f;
            var body=TR(-pivot)*TR(pivot+Up*(.073f*Cos(phase-.26f)*beat),0,pitch,roll)*root;
            Draw(r.core,body,fx);
            var head=TR(r.neck,.105f*Sin(phase*.23f),-.83f*pitch+.15f+charge*.42f,-roll*.69f)*body;
            Draw(r.head,head,fx);
            Draw(r.extra,TR(V(0,.943f,-.135f),roll*.6f,-.32f+lag*.099f*beat+climb*.37f)*body,fx);
            for(int j=-1;j<=1;j+=2)
            {
                var mirror=V(j,1,1);
                float sweep=moth?.48f+.59f*flap*beat+.54f*dive:.15f+.106f*lag*beat+.34f*cast;
                float raise=moth?.16f+.19f*lag*beat+.22f*climb:.083f+.69f*flap*beat+.83f*charge-.73f*cast;
                var upper=TR(r.wingBase*mirror,j*(sweep+collapse*.83f),0,j*raise-roll*.17f)*body;
                float flex=moth?.26f+.6f*lag*beat+.4f*dive:-.13f+.45f*lag*beat+.43f*charge-.38f*cast;
                var tip=TR(r.wingJoint*mirror,moth?j*flex:0,0,moth?0:j*flex)*upper;
                Draw(j<0?r.portWing:r.starboardWing,upper,fx);
                Draw(j<0?r.portTip:r.starboardTip,tip,fx);
                float reach=1.68f*dive+.76f*cast;
                Draw(j<0?r.left:r.right,TR(r.shoulder*mirror,0,.24f+.092f*lag*beat-reach,j*(.22f+.52f*charge))*body,fx);
                Draw(j<0?r.hindL:r.hindR,TR(r.hip*mirror,0,.66f+.13f*lag*beat-.89f*dive+.12f*j,j*.14f)*body,fx);
                var point=Vector3.Transform(r.gaze*mirror,head);
                float size=moth?.063f:.027f+.024f*charge;
                Blob(point,moth?0xff2516:0x8eeafa,size,size*1.17f,size*.54f,5);
            }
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
            if(a.kind==K.Tempest && a.windup>0)
                StrikeWarning(a.aim,1-(a.windup-Clip(animationTime-state.elapsed,0,.1f))/Run.TempestWarning);
            else if(a.kind==K.Widow && a.windup>0)
            {
                for(int i=0;i<22;i++)
                {
                    var p=a.aim+Dir(i*Turn/22)*1.7f;
                    p.Y=Max(land.Surface(p),a.aim.Y)+.085f;
                    Rod(p,p+Up*(.09f+.12f*Sin(i+time*12)),.034f,0xefdda9);
                }
                Rod(a.p+Up*1.35f,a.aim+Up*.14f,.018f,0xd8d3b8);
            }
            else if (a.windup>0 && a.kind==K.Whistler)
            {
                var raised=a.p+Up*(a.Height*.86f)+Dir(a.yaw+1)*.49f;
                Blob(raised,0xff9b56,.18f,.23f,.18f,5);
                for (int n=0;n<7;n++)
                    Blob(raised+Dir(time*6+n*Turn/7)*(.15f+.35f*a.windup),Art.Bone,.026f,.037f,.026f,5);
            }
            var root = TR(a.p + Up*(lift + collapse*.29f*r.size), a.yaw, 0, collapse*1.51f, r.size);
            if(r.portWing!=null)
            {
                FlyPose(a,r,root,fx,collapse);
                return;
            }
            float heave=0;
            if(a.kind==K.Warden)
            {
                float ready=a.windup>0?1-Sat(a.windup/1.14f):0;
                float pound=Ease(Sat((ready-.78f)/.22f));
                float settle=Ease(Sat((a.recovery-.83f)/.47f));
                heave=Ease(Sat(ready/.67f))*(1-pound);
                lean=.26f*heave-.36f*(pound+settle);
                gait*=.64f;
            }
            if(a.kind==K.Wechuge)
            {
                gait*=.8f;
                if(a.windup>0){gait=breath=0;}
                else lean=-.13f-.17f*Sat((a.recovery-5.83f)/.37f);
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
                    var point=Vector3.Transform(r.gaze*V(sign,1,1),head);
                    if(a.kind==K.Warden)Blob(point,0xff842b,.042f,.012f,.018f,5);
                    else if(a.kind==K.Wechuge)Blob(point,0xffca64,.029f,.016f,.021f,5);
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
                float swing=(a.windup>0 && j>0?-2.52f:gait*j)+lean*.74f+breath*3;
                if(a.kind==K.Warden)
                    swing=Mix(gait*j-.28f+lean*1.45f,j>0?-2.78f:-2.29f,heave);
                if(a.kind==K.Wechuge && j>0)
                {
                    if(a.windup>0)swing=WechugeThrow.Swing(a.windup);
                    else swing=Mix(swing,-1.49f,Ease(Sat((a.recovery-5.82f)/.38f)));
                }
                var fore=TR(shoulder,0,swing,j*rear*.31f)*body;
                Draw(j < 0 ? r.left : r.right, fore, fx);
                if(a.kind==K.Wechuge && a.windup>0 && j>0)
                    Blob(Vector3.Transform(WechugeThrow.Paw,fore),0x88725d,.218f,.238f,.22f);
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

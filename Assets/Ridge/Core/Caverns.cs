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
        // Each cell is four metres across. Even cells are rooms, odd cells
        // are passages. Carve a spanning tree first, then add a few loops.
        public sealed class Mine
        {
            public const int Size=13, End=31+4*Size;
            public readonly bool[,] open=new bool[Size,Size];
            public readonly List<Vein> veins=new List<Vein>();
            public readonly List<Vein> lures=new List<Vein>();
            static readonly int[] dx={0,1,0,-1}, dz={1,0,-1,0};
            public bool Cell(int x,int z) => x>=0 && x<Size && z>=0 && z<Size && open[x,z];
            public bool Inside(Vector3 d) => Cell((int)Floor((d.X+26)/4),(int)Floor((d.Z-31)/4));
            public Mine(Wilderness w,Spot cave)
            {
                int salt=w.seed ^ cave.id;
                void Carve(int x,int z)
                {
                    open[x,z]=true;
                    int turn=Hash(x,z,salt)%4;
                    for(int i=0;i<4;i++)
                    {
                        int k=(i+turn)%4, u=x+dx[k]*2, v=z+dz[k]*2;
                        if(u<0 || v<0 || u>=Size || v>=Size || open[u,v]) continue;
                        open[x+dx[k],z+dz[k]]=true;
                        Carve(u,v);
                    }
                }
                Carve(6,0);
                for(int x=0;x<Size;x++) for(int z=0;z<Size;z++)
                    if(((x+z)&1)==1 && Hash(x,z,salt+2)%9==0) open[x,z]=true;
                var walls=new List<Vein>();
                var roofs=new List<Vein>();
                bool summit=cave.Alpine;
                int key=-20000000+cave.id*512;
                for(int x=0;x<Size;x+=2) for(int z=0;z<Size;z+=2)
                {
                    int slot=x+z*Size;
                    int start=Hash(x,z,salt+37)%4;
                    for(int i=0;i<4;i++)
                    {
                        int k=(i+start)%4;
                        if(Cell(x+dx[k],z+dz[k]) || (z==0 && x==6 && k==2)) continue;
                        var normal=V(-dx[k],0,-dz[k]);
                        var p=w.Chamber(cave,x*4-24-normal.X*1.74f,33+z*4-normal.Z*1.74f);
                        walls.Add(new Vein {id=key-slot,p=p+Up*(1.05f+.6f*Rand(x,z,salt)),normal=normal});
                        break;
                    }
                    if(z==0) continue;
                    var roof=new Vein {id=key-200-slot,p=w.Chamber(cave,x*4-24,33+z*4),normal=-Up};
                    roof.item=Hash(x,z,salt+197)%4==0 ? I.Diamond : Hash(x,z,salt+57)%3==0 ? I.Sulfur : I.Ore;
                    if(x==6 && z==6 || Hash(x,z,salt+239)%13==0)
                        lures.Add(roof);
                    else roofs.Add(roof);
                }
                // Shuffle before assigning tiers. Even an unlucky seed has diamonds.
                for(int i=walls.Count-1;i>0;i--)
                {
                    int j=Hash(i,47,salt)%(i+1);
                    var tmp=walls[i]; walls[i]=walls[j]; walls[j]=tmp;
                }
                for(int i=0;i<walls.Count && i<(summit?18:15);i++)
                {
                    var v=walls[i];
                    v.item=i<(summit?3:1) ? I.Diamond : summit && i<6 ? I.Froststone :
                        i<(summit ? 10 : 5) ? I.Sulfur : I.Ore;
                    v.amount=v.item==I.Diamond ? (summit ? 2 : 1) : v.item==I.Froststone ? 1 : 2;
                    veins.Add(v);
                }
                // The room IDs are disjoint from wall IDs. Vary the genuine deposits
                // with the seed, with at least one of every disguise available.
                for(int i=0;i<roofs.Count && i<5;i++)
                {
                    int j=i+Hash(123,i,salt)%(roofs.Count-i);
                    var v=roofs[j]; roofs[j]=roofs[i];
                    v.p+=Up*3.32f;
                    v.item=i==0 ? I.Diamond : i%3==1 ? I.Sulfur : I.Ore;
                    v.amount=v.item==I.Diamond ? 1 : 2;
                    veins.Add(v);
                }
            }
        }

        public struct Vein
        {
            public Vector3 p,normal;
            public int id,amount;
            public I item;
            public int Hits => item==I.Diamond ? 5 : item==I.Ore ? 2 : 3;
            public string Rarity => item==I.Diamond ? "Legendary" : item==I.Froststone ? "Rare" : item==I.Ore ? "Common" : "Uncommon";
            public int Color => item==I.Diamond ? 0x63edff : item==I.Froststone ? 0xbb95ff : item==I.Ore ? 0xe38048 : 0xffdc48;
        }
        readonly Dictionary<int,Mine> mines=new Dictionary<int,Mine>();
        public Mine MineAt(Spot cave)
        {
            if(!mines.TryGetValue(cave.id,out var map)) mines[cave.id]=map=new Mine(this,cave);
            return map;
        }
        public bool Open(Spot cave,Vector3 d) => d.Z<31 ? Tunnel(d) :
            d.Z<Mine.End && Abs(d.X)<=26 && MineAt(cave).Inside(d);
        public bool VeinTarget(Run run,Hunter h,out Vein result,bool hint=false)
        {
            result=default;
            var cave=CaveAt(h.p);
            if(cave.id==0 || h.p.Z<cave.pos.Z+28 || !Below(h.p)) return false;
            var origin=h.vr ? h.p+h.hand : h.Eye;
            var ray=h.vr ? Dir(h.aimYaw,h.aimPitch) : Dir(h.yaw,h.pitch);
            float best=2.85f;
            var mine=MineAt(cave);
            // The reticle cannot identify a mimic. Only real veins grant ore.
            for(int j=0;j<mine.veins.Count+(hint ? mine.lures.Count : 0);j++)
            {
                bool lure=j>=mine.veins.Count;
                var v=lure ? mine.lures[j-mine.veins.Count] : mine.veins[j];
                if(lure) v.p+=Up*3.32f;
                var delta=v.p-origin;
                float dist=delta.Length();
                if(dist>best || dist<.01f || run.Gone(v.id) || Vector3.Dot(delta,v.normal)>.05f) continue;
                float dot=Vector3.Dot(delta,ray);
                if(dot<0 || delta.LengthSquared()-dot*dot>.52f*.52f) continue;
                bool blocked=false;
                for(float t=.12f;t<dist;t+=.12f)
                    if(RockAt(origin+delta*(t/dist))) { blocked=true; break; }
                if(!blocked) { result=v; best=dist; }
            }
            return result.id!=0;
        }
        readonly Dictionary<int,List<Spot>> entrances = new Dictionary<int,List<Spot>>();
        void IndexCave(Spot cave)
        {
            for (int x = Tile(cave.pos.X - 28); x <= Tile(cave.pos.X + 28); x++)
                for (int z = Tile(cave.pos.Z - 6); z <= Tile(cave.pos.Z + Mine.End + 2); z++)
                {
                    if(!entrances.TryGetValue(Key(x,z),out var list)) entrances[Key(x,z)]=list=new List<Spot>();
                    list.Add(cave);
                }
        }
        public Spot CaveAt(Vector3 p)
        {
            if(entrances.TryGetValue(Key(Tile(p.X),Tile(p.Z)),out var list))
                foreach(var spot in list)
                {
                    var d=p-spot.pos;
                    if(d.Z>=-6 && d.Z<Mine.End+2 && Abs(d.X)<28) return spot;
                }
            return default;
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
            return (Mouth(d) && p.Y < Y(p.X,p.Z)+.8f) || Open(cave,d) && p.Y < Y(p.X, p.Z) - .8f;
        }
        static float PassageFloor(Spot cave,float y,float z) =>
            (cave.Alpine ? cave.pos.Y-.27f*Max(0,z-12) : y)-Descent(z);
        public float Surface(Vector3 p)
        {
            float terrain = Y(p.X, p.Z);
            var cave = CaveAt(p);
            if (cave.id != 0)
            {
                var d = p - cave.pos;
                if (Mouth(d) && p.Y<terrain+.8f || Open(cave,d) && p.Y < terrain - .8f)
                    return PassageFloor(cave,terrain,d.Z);
            }
            return Max(-.67f, terrain);
        }
        public bool RockAt(Vector3 p)
        {
            if(MonumentSolid(p,.19f))return true;
            float y = Y(p.X, p.Z);
            var cave = CaveAt(p);
            if (cave.id == 0) return p.Y < y;
            var d = p - cave.pos;
            if (!Open(cave,d)) return p.Y < y;
            float floor = PassageFloor(cave,y,d.Z);
            return p.Y < floor || (Mouth(d) && p.Y<y+.8f || p.Y < y) && p.Y > floor + 3.55f;
        }
        public bool CaveWall(Vector3 p)
        {
            var cave = CaveAt(p);
            if (cave.id == 0) return false;
            var d = p - cave.pos;
            if (!Open(cave,d) || d.Z < -2.7f) return false;
            if (p.Y>=Y(p.X,p.Z)+.8f || !Mouth(d) && p.Y >= Y(p.X, p.Z) - .8f) return false;
            var x = Vector3.UnitX * .24f;
            var z = Vector3.UnitZ * .24f;
            return !Open(cave,d + x) || !Open(cave,d - x) || !Open(cave,d + z) || !Open(cave,d - z);
        }
        public Vector3 Chamber(Spot cave, float x, float z)
        {
            var v = cave.pos + V(x, 0, z);
            return V(v.X,PassageFloor(cave,Y(v.X,v.Z),z),v.Z);
        }
        public Geo Passage(Spot cave,bool deep=false)
        {
            var g = new Geo();
            int width=deep ? 26 : 10;
            for (int x = -width; x < width; x++)
                for (int z = deep ? 31 : -3; z < (deep ? Mine.End : 31); z++)
                {
                    var center = V(x + .5f, 0, z + .5f);
                    if (!Open(cave,center)) continue;
                    var a = Chamber(cave, x, z);
                    var b = Chamber(cave, x + 1, z);
                    var c = Chamber(cave, x + 1, z + 1);
                    var d = Chamber(cave, x, z + 1);
                    float noise = Rand(x, z, cave.id);
                    int stone = Geo.Tint(cave.Alpine ? 0x60869e : 0x514b4a, .69f + noise * .48f);
                    var roof = Up * 3.6f;
                    g.Quad(a, b, c, d, Geo.Tint(cave.Alpine ? 0x7393a8 : 0x514637, .75f + noise * .4f));
                    g.Quad(a + roof, b + roof, c + roof, d + roof, Geo.Tint(stone, .67f));
                    if (noise > (deep ? .94f : .73f))
                        g.Tube(a + roof, a + Up * (2.34f + Rand(z, x, 17)), .19f + noise * .24f, .01f, stone, 5);
                    if (noise < (deep ? .032f : .18f)) g.Ball((a + c) / 2, .26f, .13f, .28f, stone, 5, 3, .48f);
                    void Wall(Vector3 u, Vector3 v, Vector3 side)
                    {
                        if (Open(cave,center + side) || z == -3 && side.Z < 0) return;
                        g.Quad(u, v, v + roof, u + roof, stone);
                        if(deep)
                        {
                            var ledge=(u+v)*.5f+Up*(noise*2.5f+.38f)-side*.11f;
                            g.Tri(u,v,ledge,Geo.Tint(stone,.81f));
                            g.Tri(u+roof,v+roof,ledge,Geo.Tint(stone,1.12f));
                            return;
                        }
                        for (int j = 0; j < 3; j++)
                        {
                            var mid = (u + v) / 2 + Up * (j * 1.25f + .51f) + side * .43f;
                            g.Ball(mid, .61f + noise * .14f, .98f, .71f, Geo.Tint(stone, .72f + Rand(x, j, z) * .49f), 6, 4, .46f);
                        }
                    }
                    Wall(a, b, -Vector3.UnitZ); Wall(b, c, Vector3.UnitX);
                    Wall(c, d, Vector3.UnitZ); Wall(d, a, -Vector3.UnitX);
                }
            if(deep)
            {
                var arch=Chamber(cave,0,31);
                for(int side=-1;side<=1;side+=2)
                {
                    var foot=arch+Vector3.UnitX*(side*1.79f);
                    g.Tube(foot,foot+Up*3.6f,.16f,.14f,Art.Bark);
                    g.Box(foot+Up*1.48f,.38f,.23f,.38f,0xf98e36);
                }
                g.Box(arch+Up*3.28f,4,.28f,.3f,Art.Bark);
                return g;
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
    public struct Ambush
    {
        public int id;
        public float start;
        public Vector3 landing;
    }
    public partial class Run
    {
        public List<Ambush> ambushes=new List<Ambush>();
    }
    public partial class Simulation
    {
        // Lock the impact point in world space at the hiss. The whole party
        // sees the same arc and a hunter who stops short can dodge it.
        void CeilingHunters()
        {
            for(int i=s.ambushes.Count-1;i>=0;i--)
            {
                var a=s.ambushes[i];
                float age=s.elapsed-a.start;
                if(age<.62f) continue;
                if(s.spent[a.id]<0)
                {
                    s.spent[a.id]=0;
                    s.Sound(Sfx.scream,a.landing+Up,falseSeam:true);
                    s.Sound(Sfx.impact,a.landing);
                    foreach(var victim in s.players)
                        if(victim.online && victim.Alive && D(victim.p,a.landing)<1.04f &&
                            Abs(victim.p.Y-a.landing.Y)<2.1f)
                            victim.Hurt(250,"The False Seam");
                }
                if(age>1.34f) s.ambushes.RemoveAt(i);
            }
            foreach(var h in s.players)
            {
                if(EarlyThreatActive || !h.online || !h.Alive || !land.Below(h.p)) continue;
                var cave=land.CaveAt(h.p);
                if(h.p.Z<cave.pos.Z+31) continue;
                foreach(var lurk in land.MineAt(cave).lures)
                {
                    if(EarlyThreatActive || s.spent.ContainsKey(lurk.id) || D(h.p,lurk.p)>1.55f) continue;
                    for(int n=0;n<5;n++)
                    {
                        float turn=n==0 ? 0 : (n%2==1 ? 1 : -1)*((n+1)/2)*.46f;
                        var q=h.p+Dir(h.yaw+turn)*1.78f;
                        q.Y=land.Surface(q);
                        if(!land.Below(q) || land.CaveWall(q) || Abs(q.Y-h.p.Y)>1.35f ||
                            !land.Open(cave,(lurk.p+q)*.5f-cave.pos)) continue;
                        s.spent[lurk.id]=-1;
                        s.ambushes.Add(new Ambush{id=lurk.id,start=s.elapsed,landing=q});
                        s.Sound(Sfx.hiss,lurk.p+Up*3);
                        h.Say("Something moved overhead!",.65f);
                        break;
                    }
                }
            }
        }
    }
    public sealed partial class View
    {
        readonly Dictionary<int,(Geo baseRock,Geo glow)> crystals=new Dictionary<int,(Geo,Geo)>();
        void Crystal(Vector3 p,int color,Vector3 normal)
        {
            // Wall ore, ceiling ore and dormant lures share the same meshes.
            if(!crystals.TryGetValue(color,out var pair))
            {
                var rock=new Geo();
                var tips=new Geo();
                rock.Ball(-Vector3.UnitZ*.18f,.38f,.36f,.38f,0x383039,6,3,.13f);
                for(int j=-1;j<=1;j++)
                {
                    var tip=V(j*.32f,.12f,j==0?.34f:.18f);
                    rock.Tube(V(j*.22f,0,-.16f),tip,.128f,.092f,color,5);
                    tips.Ball(tip,.087f,.12f,.084f,color,5,3,.1f);
                }
                crystals[color]=pair=(rock,tips);
            }
            var pose=normal.Y<0 ? TR(p,0,PI/2) : TR(p,Angle(normal));
            Draw(pair.baseRock,pose);
            Draw(pair.glow,pose,5);
        }
        void Seams(Spot cave)
        {
            var mine=land.MineAt(cave);
            foreach(var v in mine.veins)
                if(!state.Gone(v.id) && Vector3.DistanceSquared(eye,v.p)<21*21) Crystal(v.p,v.Color,v.normal);
            foreach(var v in mine.lures)
            {
                if(Vector3.DistanceSquared(eye,v.p)>21*21) continue;
                if(!state.spent.ContainsKey(v.id))
                {
                    Crystal(v.p+Up*3.32f,v.Color,-Up);
                    continue;
                }
                int index=state.ambushes.Count-1;
                while(index>=0 && state.ambushes[index].id!=v.id) index--;
                if(index<0) continue;
                var ambush=state.ambushes[index];
                float age=Max(0,state.elapsed-ambush.start);
                float fall=Sat((age-.14f)/.48f);
                var body=Vector3.Lerp(v.p+Up*3.32f,ambush.landing+Up*.92f,fall);
                body.Y+=2.4f*fall*(1-fall)-1.65f*Ease(Sat((age-1.06f)/.28f));
                Crystal(body,v.Color,-Up);
                float flex=Ease(Sat(age*6));
                for(int j=0;j<8;j++)
                {
                    var outwards=Dir(j*Turn/8+age*.85f);
                    var joint=body+outwards*(.9f*flex)+Up*.19f;
                    Rod(body,joint,.092f,0x211823);
                    Rod(joint,body+outwards*(1.18f*flex)-Up*.88f,.065f,0x463037);
                    Blob(body+outwards*.42f-Up*.08f,0xff4522,.086f,.074f,.086f,5);
                    Rod(body+outwards*.31f-Up*.22f,body+outwards*.19f-Up*.78f,.054f,Art.Bone);
                }
            }
        }
    }
}

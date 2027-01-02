using System;
using System.Numerics;
using System.Collections.Generic;
using static System.MathF;
using static Ridge.M;

namespace Ridge
{
    public struct Spot
    {
        public int id; public Node kind; public Vector3 pos; public float scale, yaw;
        public Spot(int i, Node k, Vector3 p, float s = 1, float y = 0)
        {
            id = i;
            kind = k;
            pos = p;
            scale = s;
            yaw = y;
        }
        public const int FlightCache = -9900000; // legacy summit pickup
        public static int TowerGliderId(int i)=>FlightCache-10-i;
        public Vector3 GliderPoint(int i)=>pos+V(i==0?-1.25f:1.25f,Platform,.0f);
        public bool Alpine => kind==Node.Cave && scale>1;
        public bool Summit => kind==Node.Relay && pos.X==-104 && pos.Z==-51;
        public bool HighTower => kind==Node.Firewatch || kind==Node.CellTower;
        public int Floors => kind==Node.CellTower?3:1;
        public float Platform => kind==Node.CellTower?84:kind==Node.Firewatch?12:Summit?36:4.32f;
        public float DeckHeight(int floor)=>Platform*(floor+1)/Floors;
        public bool Tree => kind <= Node.Birch;
        public bool Site => kind >= Node.Cabin && kind <= Node.Stash || kind >= Node.Mill;
        public bool Hut => kind == Node.Cabin || kind == Node.Shed || kind == Node.Ranger || kind == Node.Chapel;
        public float RoofHeight(Vector3 point)
        {
            var d=point-pos;
            if(Hut && Abs(d.X)<=3 && Abs(d.Z)<=2.61f)return pos.Y+3.96f-.515f*Abs(d.X);
            if(kind==Node.Tower && Abs(d.X)<=1.87f && Abs(d.Z)<=1.87f)return pos.Y+6.52f;
            return float.NegativeInfinity;
        }
        public bool RoofOver(Vector3 point) => RoofHeight(point)>point.Y;
        public bool Cache => Hut || kind == Node.Camp || kind == Node.Stash || kind == Node.Relay || kind == Node.Graveyard || kind == Node.Tower;
        public Vector3 Chest => pos + (Hut ? V(-1.28f, .12f, 1.53f) : kind == Node.Camp ? V(1.68f, .01f, -.93f) : kind == Node.Tower ? V(.48f, 4.32f, .75f) : kind == Node.Stash ? Vector3.Zero : V(1.24f, .05f, 0));
        public float Radius => Tree ? .28f * scale : kind == Node.Rock ? .43f * scale : Hut ? 2.6f : kind == Node.Tower ? 1.5f : kind == Node.Cave ? 2.2f : .25f;
    }
    public sealed partial class Wilderness
    {
        public readonly int seed;
        public const int Span = 24, Border = 4608;
        public readonly List<Spot> Sites = new List<Spot>();
        readonly Dictionary<int, List<Spot>> sitesByTile = new Dictionary<int, List<Spot>>();
        readonly Dictionary<int, List<Spot>> tiles = new Dictionary<int, List<Spot>>();
        readonly Queue<int> tileOrder = new Queue<int>(700);
        public float Noise(float x, float z, int add = 0)
        {
            int a = (int)Floor(x), b = (int)Floor(z);
            float u = Ease(x - a), v = Ease(z - b);
            int s = seed + add;
            return Mix(Mix(Rand(a, b, s), Rand(a + 1, b, s), u), Mix(Rand(a, b + 1, s), Rand(a + 1, b + 1, s), u), v);
        }
        public float Creek(float z) => -13 + 9 * Sin(z * .039f) + 16 * Sin(z * .013f);
        public float Road(float z) => 6 + 17 * Sin(z * .036f) + 24 * Sin(z * .01f);
        // First place the original sites, using the original shoreline. Carve
        // the new channels afterwards so old cache IDs and cave seeds survive.
        float OriginalShore(float x, float z)
        {
            float d = Abs(x - Creek(z)) - 2.9f - 1.3f * Sin(z * .1f);
            return Min(d, Min(Sqrt((x + 46) * (x + 46) + (z - 67) * (z - 67)) - 27, Abs(x - 330 * Sin(z * .003f) - 356) - 6));
        }

        // Sample long, continuous channel centre lines at 8 m intervals.
        // Adjacent strips have a dry margin beyond the entire bank falloff.
        sealed class River
        {
            readonly Vector2[] line=new Vector2[2*Border/8+1];
            public River(int strip,int salt,int span)
            {
                float phase=Turn*Rand(strip,0,salt), bend=Turn*Rand(strip,1,salt);
                float size=span>800 ? 1.06f : 1;
                float width=4+Rand(strip,2,salt)*5;
                for(int i=0;i<line.Length;i++)
                {
                    float t=i*8-Border;
                    float path=112*Sin(t*.0038f+phase)+51*Sin(t*.0092f+bend)+13*Sin(t*.027f+phase+bend);
                    float varying=width+1.7f*Sin(t*.017f+phase)+.7f*Sin(t*.034f+bend);
                    line[i]=new Vector2((strip+.5f)*span+size*path,Max(3.4f,varying));
                }
            }
            public float Edge(float across,float along)
            {
                float t=Clip((along+Border)/8,0,line.Length-1);
                int i=System.Math.Min((int)t,line.Length-2);
                var v=Vector2.Lerp(line[i],line[i+1],t-i);
                return Abs(across-v.X)-v.Y;
            }
        }
        struct Lake
        {
            public float x,z,rx,rz,side;
            public float Edge(float px,float pz)
            {
                float u=(px-x)/rx, v=(pz-z)/rz;
                // A second offset lobe makes coves and narrow necks.
                float main=Sqrt(u*u+v*v)-1;
                u=(u-.64f*side)*1.39f; v=(v+.54f)*1.58f;
                float bay=(Sqrt(u*u+v*v)-1)*.69f;
                float d=Min(main,bay)*Min(rx,rz);
                return d+2.4f*Sin(px*.114f+pz*.041f)+1.5f*Sin(pz*.18f-px*.059f);
            }
        }
        struct Reserve
        {
            public float x,z,radius,fade;
        }
        readonly Dictionary<int,List<Reserve>> dryGround=new Dictionary<int,List<Reserve>>();
        readonly River[] rivers=new River[16], tributaries=new River[10];
        readonly Lake[,] lakes=new Lake[18,18];
        bool watersReady;
        void Protect(float x,float z,float radius,float fade)
        {
            float r=radius+fade+8; // include the submerged, gently sloping bank
            for(int i=(int)Floor((x-r)/64);i<=(int)Floor((x+r)/64);i++)
                for(int j=(int)Floor((z-r)/64);j<=(int)Floor((z+r)/64);j++)
                {
                    int key=Key(i,j);
                    if(!dryGround.TryGetValue(key,out var list)) dryGround[key]=list=new List<Reserve>();
                    list.Add(new Reserve{x=x,z=z,radius=radius,fade=fade});
                }
        }
        void Waterways(int[] camps)
        {
            for(int i=0;i<rivers.Length;i++) rivers[i]=new River(i-8,seed+315,640);
            for(int i=0;i<tributaries.Length;i++) tributaries[i]=new River(i-5,seed+786,1024);
            for(int i=0;i<18;i++) for(int j=0;j<18;j++)
            {
                lakes[i,j]=new Lake {
                    x=(i-9+.33f+.34f*Rand(i,j,seed+651))*576,
                    z=(j-9+.33f+.34f*Rand(i,j,seed+652))*576,
                    rx=34+Rand(i,j,seed+653)*45, rz=32+Rand(i,j,seed+654)*43,
                    side=Rand(i,j,seed+655)<.5f ? -1 : 1
                };
            }
            Protect(0,0,175,32);
            foreach(var spot in Sites)
            {
                var p=spot.pos;
                if(spot.Alpine) Protect(p.X,p.Z,134,32);
                else if(spot.kind==Node.Cave)
                {
                    Protect(p.X,p.Z+12,27,20);
                    Protect(p.X,p.Z+57,39,22);
                }
                else Protect(p.X,p.Z,spot.kind==Node.Stash ? 2 : 9,Clip(p.Y*.8f,24,64));
            }
            // Only old worlds need these fixed pads. Building in an updated
            // world never moves the river or changes terrain under a client.
            if(camps!=null) foreach(int key in camps)
                Protect((key/2048-1000)*12+6,(key%2048-1000)*12+6,12,24);
            watersReady=true;
        }
        float NewShore(float x,float z,out float preserve)
        {
            preserve=0;
            if(!watersReady || Abs(x)>=Border+200 || Abs(z)>=Border+200) return 1000;
            float channel=rivers[8+(int)Floor(x/640)].Edge(x,z);
            float branch=tributaries[5+(int)Floor(z/1024)].Edge(z,x);
            int a=(int)Floor(x/576),b=(int)Floor(z/576);
            float basin=lakes[9+a,9+b].Edge(x,z);
            // Fade just the dry apron to zero influence at every basin edge.
            float rim=Max(Abs(x-(a+.5f)*576),Abs(z-(b+.5f)*576));
            if(rim>232) basin=Mix(basin,100,Ease(Sat((rim-232)/56)));
            float d=Min(Min(channel,branch),basin);
            if(d>=96) return d;
            if(dryGround.TryGetValue(Key((int)Floor(x/64),(int)Floor(z/64)),out var pads))
                foreach(var pad in pads)
                {
                    float u=x-pad.x,v=z-pad.z;
                    float inside=pad.radius+pad.fade-Sqrt(u*u+v*v);
                    d=Max(d,inside);
                    if(inside<=0) continue;
                    preserve=Max(preserve,Sat(inside/pad.fade));
                }
            return d;
        }
        public float Shore(float x,float z) => Min(OriginalShore(x,z),NewShore(x,z,out _));
        // Site placement must use the original height field, including on old saves.
        // Once generation finishes, grade the terrain under the actual foundation.
        bool sitesReady;
        internal bool HutPad(float x, float z, out Spot hut, out float edge)
        {
            if (sitesReady && sitesByTile.TryGetValue(Key(Tile(x), Tile(z)), out var nearby))
                foreach (var site in nearby)
                {
                    if (!site.Hut) continue;
                    float d = Max(Abs(x-site.pos.X)-2.66f, Abs(z-site.pos.Z)-2.32f);
                    if (d >= 3) continue;
                    hut = site;
                    edge = d;
                    return true;
                }
            hut = default;
            edge = 0;
            return false;
        }
        // Choose clear mountain sites after the old landmarks have their IDs.
        // The southern snow ramp is climbable, with teeth of rock to either side.
        public readonly List<Spot> Peaks=new List<Spot>();
        // Each massif has its own strike, jagged crest, spurs and exposed
        // rock faces. Build the profile once, shared by physics and all LODs.
        sealed class Massif
        {
            public readonly Vector3 origin, summit;
            readonly Vector3[] pinnacles;
            readonly float ax,az,along,across,skew,shoulder;
            public readonly float spur,flank,bend;
            public Massif(Vector3 center,int seed,int form)
            {
                origin=center;
                int salt=Hash((int)center.X,(int)center.Z,seed);
                float R(int i)=>Rand(i,salt,5129);
                float angle=Turn*R(0);
                ax=Cos(angle); az=Sin(angle);
                along=1.12f+1.12f*R(1);
                across=1.96f+1.47f*R(2);
                skew=R(3)*1.12f-.56f;
                spur=R(49)>.5f ? 1 : -1;
                flank=R(50)*.8f+.4f;
                bend=R(51)*2-1;
                // Alternate broken crowns, sheer escarpments, serrated
                // ridges and twin horns around each ring of the map.
                int count=2+salt%5;
                if(form==1)
                {
                    count=2;
                    shoulder=17+R(52)*16;
                    along=1.9f+R(53)*.72f;
                    across=2.4f+R(54);
                    skew=spur*.94f;
                }
                if(form==2)
                {
                    count=6;
                    along=2.65f;
                    across=2.1f+R(52)*.65f;
                    float strike=(R(53)-.5f)*1.28f;
                    ax=Cos(strike); az=Sin(strike);
                }
                if(form==3)
                {
                    count=2;
                    along=2.5f;
                    across=3.1f;
                }
                pinnacles=new Vector3[count+1];
                // The main crown is offset from the portal. Some ridges
                // trail away on just one side, others split into a saddle.
                pinnacles[0]=V((R(4)-.5f)*36,203+R(5)*44,48+R(6)*21);
                summit=center+pinnacles[0];
                float side=R(7)<.5f ? 1 : -1;
                for(int i=1;i<=count;i++)
                {
                    int n=i*4+8;
                    float x=side*(23+R(n)*45);
                    float z=-28+R(n+1)*98;
                    pinnacles[i]=V(x,126+R(n+2)*84,z);
                    if(form==1)
                        pinnacles[i]=V(-spur*(15+24*i),178-i*14+R(n)*20,41-i*29);
                    if(form==2)
                    {
                        float run=(i<=3 ? i : 3-i)*25;
                        pinnacles[i]=V(run*ax,214-Abs(run)*.68f+R(n)*19,
                            52+run*az-Abs(run)*.32f+R(n+1)*8);
                    }
                    if(form==3)
                        pinnacles[i]=i==1 ? V(62*spur,192+R(n)*29,6+R(n+1)*19)
                            : V(-spur*40,136+R(n)*25,-8);
                    if(R(n+3)>.32f) side=-side;
                }
            }
            public float Crest(float x,float z)
            {
                float height=0;
                foreach(var p in pinnacles)
                {
                    float dx=x-p.X,dz=z-p.Z;
                    float span=ax*dx+az*dz,face=az*dx-ax*dz;
                    float u=Abs(span)*along,v=Abs(face)*across;
                    // A broad crest breaks into a vertical bluff along strike.
                    if(shoulder>0) u-=Min(Abs(span),shoulder)*(along-.46f);
                    // Planar faces meet at knife edges. The leeward face
                    // drops faster, and adjacent summits share a ridge.
                    float drop=Max(u,v)+.36f*Min(u,v)+skew*face;
                    height=Max(height,p.Y-drop);
                }
                return height;
            }
        }
        readonly Dictionary<int,Massif> mountainTiles=new Dictionary<int,Massif>();
        public readonly List<Vector3> Summits=new List<Vector3>();
        void RaisePeaks()
        {
            for(int ring=0;ring<3;ring++)
            for(int sector=0;sector<6;sector++)
            {
                for(int attempt=0;attempt<48;attempt++)
                {
                    float angle=(sector+.5f+(Rand(sector,attempt,seed+ring)-.5f)*.92f)*Turn/6;
                    float radius=260+ring*510+attempt*5;
                    var center=V(Round(Sin(angle)*radius),0,Round(Cos(angle)*radius));
                    if(Shore(center.X,center.Z)<140 || Shore(center.X,center.Z+83)<102 ||
                       Sites.Exists(s=>D(center,s.pos)<(s.kind==Node.Cave ? 215 : 153)) ||
                       Peaks.Exists(s=>D(center,s.pos)<345)) continue;
                    var massif=new Massif(center,seed,(sector+ring*3+(seed&3))&3);
                    Summits.Add(massif.summit);
                    for(int a=Tile(center.X-132);a<=Tile(center.X+132);a++)
                        for(int b=Tile(center.Z-132);b<=Tile(center.Z+132);b++)
                            mountainTiles[Key(a,b)]=massif;
                    Site(Node.Cave,center.X,center.Z,true);
                    Peaks.Add(Sites[Sites.Count-1]);
                    break;
                }
            }
        }
        float SummitHeight(float x,float z,float ground)
        {
            if(!mountainTiles.TryGetValue(Key(Tile(x),Tile(z)),out var p)) return ground;
            float u=x-p.origin.X,v=z-p.origin.Z;
            float r=Sqrt(u*u+v*v);
            if(r>=132) return ground;
            float apronT=Ease(Sat((-v-8)/68));
            float ridgeAxis=u-34*p.bend*apronT;
            float shelf=118-1.11f*Max(0,Max(Abs(u)-12,-v-7))-.68f*Max(v-14,0);
            float gully=Abs(ridgeAxis-13*Sin(.068f*v+p.bend*4));
            float southFace=118+v*(.87f+.56f*p.flank)-Max(0,gully-9)*.91f;
            shelf=Mix(shelf,southFace,Ease(Sat((-v-7)/30)));
            // A stepped lateral spur extends across one flank of the valley.
            float ledge=132+p.flank*34-1.07f*Abs(u-p.spur*49)-
                1.58f*Abs(v+26+u*p.bend*.54f);
            shelf=Max(shelf,ledge*Ease(Sat((Abs(u)-13)/25)));
            float carve=Ease(Sat((r-10)/21))*Ease(Sat((v+8+Abs(u)*.74f)/24));
            float warp=(Noise(x/29,z/30,923)-.5f)*13;
            float teeth=p.Crest(u+warp,v+(Noise(x/19,z/25,134)-.5f)*10);
            teeth=Mix(shelf,teeth,carve);
            float broken=Abs(Noise(x/17,z/16,345)-.5f)*23+Abs(Noise(x/6,z/7,226)-.5f)*8;
            float ramp=Ease(Sat((Abs(ridgeAxis)-5)/21))*Ease(Sat((r-8)/19));
            // Angle the buttresses into the range. Leave the portal shelf and
            // the southern ascent intact so the collision surface follows the art.
            float ribs=Abs(Sin(.094f*u+.051f*v+.88f*Noise(x/27,z/28,715)));
            float shoulder=Ease(Sat((r-19)/30))*Ease(Sat((131-r)/46));
            float relief=Max(shelf,teeth)-ramp*broken+
                ramp*shoulder*(16*ribs*ribs+9*Noise(x/27,z/33,331)-8);
            // Solid bedrock above the ice galleries, even below the jagged ridgeline.
            float cap=118-.27f*Max(0,v-12)-1.55f*Max(0,Max(Abs(u)-26,Max(-v-7,v-83)));
            if(v>=-7) relief=Max(relief,cap);
            else relief=Max(relief,cap-52*Ease(Sat((-v-7)/27)));
            // Keep the portal and first room level beneath the main spire.
            float apron=38+ramp*(26*Noise(x/36,z/24,946)-9);
            float blend=Ease(Sat((132-r)/apron))*Ease(Sat((OriginalShore(x,z)-34)/36));
            return Mix(ground,Max(ground,relief),blend);
        }
        public float Y(float x, float z)
        {
            if (!HutPad(x,z,out var hut,out float edge)) return NaturalHeight(x,z);
            // One extra grid cell keeps the fine terrain triangles below the boards.
            if (edge <= 1) return hut.pos.Y;
            return Mix(hut.pos.Y, NaturalHeight(x,z), Ease((edge-1)*.5f));
        }
        float NaturalHeight(float x, float z)
        {
            float edge = OriginalShore(x, z);
            if (edge <= 0)
                // At a confluence the deeper channel continues through the
                // original bank instead of rising to zero in one terrain cell.
                return Max(-1.6f, Min(edge,NewShore(x,z,out _)) * .23f);
            // A broad alluvial bench separates the creek from the foothills.
            float meadow = 1.6f + Noise(x / 72, z / 72, 52) * 3.4f + Noise(x / 17, z / 17, 38) * .45f;
            float hills = Noise(x / 104, z / 104, 6) * 12 * Ease(Sat((Noise(x / 192, z / 192, 41) - .29f) * 3.2f));
            float high = Ease(Sat((Abs(Noise(x / 227, z / 222, 19) - .49f) - .117f) * 3.65f));
            float mountain = high * (48 + Noise(x / 55, z / 67, 3) * 24 + Noise(x / 13, z / 15, 51) * 3.3f);
            float m = Sqrt(x * x + z * z);
            float baseY = Mix(1.6f, meadow + hills * Ease(Sat((edge - 34) / 85)), Ease(Sat((m - 24) / 72)));
            float raw=Min(.22f * edge, Mix(.64f, baseY, Ease(Sat(edge / 35)))) + mountain * Ease(Sat((edge - 60) / 235)) * Ease(Sat((m - 65) / 185));
            if(!sitesReady) return raw;
            float natural=SummitHeight(x,z,raw);
            if(!watersReady) return natural;
            float bank=NewShore(x,z,out float preserve);
            if(bank>=96 || preserve>=1) return natural;
            if(bank<=0) return Max(-1.6f,bank*.23f);
            // Grade shallow banks first, then blend uphill beyond the flats.
            float rise=Max(0,bank-32);
            float cut=bank*.18f+.020f*rise*rise;
            return Min(natural,Max(cut,natural*preserve));
        }
        public Vector3 Point(float x, float z) => V(x, Y(x, z), z);
        public Vector3 Ground(Vector3 p) => Point(p.X, p.Z);
        public Vector3 Walk(Vector3 p)
        {
            p = Ground(p);
            p.Y = Max(-.67f, p.Y);
            return p;
        }
        public Wilderness(int seed,int[] camps=null)
        {
            this.seed = seed;
            Site(Node.Cabin, 13, 25);
            Site(Node.Tower, -25, 43);
            Site(Node.Camp, 4, 8);
            Site(Node.Cave, 39, -31);
            Site(Node.Marker, -5, -27);
            Site(Node.Chapel, 61, 71);
            Site(Node.Relay, -104, -51);
            Site(Node.Graveyard, 83, -86);
            Site(Node.Stash, 8, 16);
            Site(Node.Mill, -132, 56);
            Site(Node.Spring, 99, 121);
            Site(Node.Apiary, 139, -32);
            Site(Node.Kiln, -95, -151);
            Site(Node.Infirmary, 42, -165);
            Site(Node.Fishery, -77, 68);
            Site(Node.Shrine, 8, 182);
            for (int a = -25; a < 25; a++)
                for (int b = -25; b < 25; b++)
                {
                    float x = (a + Rand(a, b, seed + 45) * .68f + .16f) * 184, z = (b + Rand(a, b, seed + 48) * .7f + .15f) * 184;
                    if (x * x + z * z < 230 * 230 || Shore(x, z) < 10 || Rand(a,b,seed+55) < .24f)
                        continue;
                    if (Slope(x, z) < .23f)
                    {
                        int pick = Hash(a,b,seed+2) % 17;
                        var kind = pick < 10 ? Node.Cabin + pick : Node.Mill + (pick - 10);
                        if (kind == Node.Fishery && Shore(x,z) > 30) kind = Node.Mill;
                        Site(kind,x,z);
                    }
                    {
                        float u = x + Rand(a, b, seed + 75) * 117 - 58, v = z + Rand(a, b, seed + 85) * 117 - 58;
                        if (Shore(u, v) > 4 && Abs(u) < Border && Abs(v) < Border && D(V(x, 0, z), V(u, 0, v)) > 15 && Slope(u, v) < .35f)
                            Site(Node.Stash, u, v);
                    }
                }
            // Append after the legacy sites to preserve saved cache and cave IDs.
            for (int i=0;i<8;i++)
            {
                var type=Node.Waterworks+i;
                int count=0;
                for(int t=0;t<360 && count<4;t++)
                {
                    float angle=(i+Rand(t,i,seed))*Turn/8;
                    float radius=265+count*321+Rand(i,t,seed+72)*244;
                    float x=Sin(angle)*radius, z=Cos(angle)*radius;
                    if (Shore(x,z)<12 || Slope(x,z)>.155f || Sites.Exists(s=>D(s.pos,V(x,0,z))<36)) continue;
                    Site(type,x,z);
                    count++;
                }
            }
            sitesReady = true;
            RaisePeaks();
            // Append tower sites to keep existing site IDs and saves stable.
            for(int i=0;i<5;i++)
            {
                var center=Almanac.Anchor(i,seed);
                for(int j=0;j<460;j++)
                {
                    var q=center+Dir(i*1.8f+j*2.4f)*(92+j*.9f);
                    if(Shore(q.X,q.Z)<12 || Slope(q.X,q.Z)>(j<180?.16f:.24f) ||
                        Sites.Exists(a=>D(a.pos,q)<35))continue;
                    Site(i==2?Node.CellTower:Node.Firewatch,q.X,q.Z);break;
                }
            }
            Waterways(camps);
        }
        public float Slope(float x, float z) => Max(Abs(Y(x + 2, z) - Y(x - 2, z)), Abs(Y(x, z + 2) - Y(x, z - 2))) * .25f;
        void Site(Node k, float x, float z,bool alpine=false)
        {
            if (k==Node.Cave && !alpine)
            {
                x=Round(x); z=Round(z);
                for (int dz=0;dz<=32;dz+=4)
                    if (Shore(x,z+dz)<13 || Slope(x,z+dz)>.36f) return;
            }
            var spot = new Spot(-1000 - Sites.Count, k, Point(x, z),alpine ? 2 : 1);
            Sites.Add(spot);
            if (k==Node.Cave) IndexCave(spot);
            for (int i = Tile(x - 6); i <= Tile(x + 6); i++)
                for (int j = Tile(z - 6); j <= Tile(z + 6); j++)
                {
                    var key = Key(i, j);
                    if (!sitesByTile.TryGetValue(key, out var list))
                        sitesByTile[key] = list = new List<Spot>();
                    list.Add(spot);
                }
        }
        public static int Tile(float x) => (int)Floor(x / Span);
        public static int Key(int a, int b) => (a + 1000) * 2048 + b + 1000;
        public List<Spot> TileAt(int a, int b)
        {
            int key = Key(a, b);
            if (tiles.TryGetValue(key, out var l))
                return l;
            // Streaming a long route should not evict every populated tile at once.
            if (tiles.Count >= 700) tiles.Remove(tileOrder.Dequeue());
            tileOrder.Enqueue(key);
            l = new List<Spot>(58);
            tiles[key] = l;
            float ox = a * Span, oz = b * Span;
            if (sitesByTile.TryGetValue(key, out var nearby))
                foreach (var spot in nearby)
                    if (Tile(spot.pos.X) == a && Tile(spot.pos.Z) == b)
                        l.Add(spot);
            for (int i = 0; i < 49; i++)
            {
                int slot = key * 64 + i;
                float x = ox + (i % 7 + .15f + .7f * Rand(slot, 0, seed)) * Span / 7, z = oz + (i / 7 + .15f + .7f * Rand(slot, 1, seed)) * Span / 7;
                if (Shore(x, z) < .65f || Abs(x - Road(z)) < 1.58f || x * x + z * z < 22)
                    continue;
                if (Abs(x) < 4.5f && z > 0 && z < 18)
                    continue;
                bool blocked = false;
                foreach(var point in Stops)
                    if(Abs(point.X-x)<5 && Abs(point.Z-z-3)<8){blocked=true;break;}
                if(Abs(Stops[5].Z-7-z)<2.4f && x>Stops[5].X-4 && x<Stops[5].X+59)blocked=true;
                if (nearby != null)
                    foreach (var s in nearby)
                        if (Abs(s.pos.X - x) < 4 && Abs(s.pos.Z - z) < 4)
                        {
                            blocked = true;
                            break;
                        }
                if (blocked || Portal(V(x,0,z)) || Portal(V(x,0,z-1)))
                    continue;
                float r = Rand(slot, 2, seed), h = Noise(x * .035f, z * .035f, 72);
                Node k = r < .47f ? (h < .41f ? Node.Pine : r < .35f ? Node.Oak : Node.Birch) : r < .575f ? Node.Rock : r < .64f ? Node.Berry : r < .725f ? Node.Sticks : r < .82f ? Node.Fiber : r < .85f ? Node.Log : Node.Drop;
                if (k == Node.Drop || (k <= Node.Birch && (h > .65f || Shore(x, z) < 7 && r > .136f || Noise(x / 92, z / 92, 110) > .65f && r > .12f)))
                    continue;
                if (Y(x,z)>85 && (k!=Node.Rock || r<.54f)) continue;
                bool cliff = Slope(x, z) > .49f;
                if (k <= Node.Birch && !cliff)
                {
                    int habitat=Almanac.Region(V(x,0,z),seed);
                    if (habitat==1 || habitat==2 && h<.52f) k=Node.Pine;
                    if (habitat==3) k=r<.22f ? Node.Birch : Node.Oak;
                    if (habitat==4 && h>.34f) k=Node.Oak;
                }
                if (cliff && k <= Node.Birch)
                    k = Node.Rock;
                l.Add(new Spot(slot + 1, k, Point(x, z), (cliff ? 1.3f : .72f) + .73f * Rand(slot, 3, seed), Turn * Rand(slot, 4, seed)));
            }
            if (a == 0 && b == 0)
            {
                l.Add(new Spot(-1, Node.Sticks, Point(1.45f, 2.3f)));
                l.Add(new Spot(-2, Node.Rock, Point(2.2f, 3)));
                l.Add(new Spot(-3, Node.Berry, Point(.6f, 4.1f)));
                l.Add(new Spot(-4, Node.Pine, Point(3.7f, 2.6f), .86f));
            }
            if (a == -1 && b == 0)
            {
                l.Add(new Spot(-5, Node.Oak, Point(-3.44f, 3.9f)));
                l.Add(new Spot(-6, Node.Fiber, Point(-1.2f, 2.2f)));
            }
            return l;
        }
        public IEnumerable<Spot> Near(Vector3 p, float dist)
        {
            for (int a = Tile(p.X - dist); a <= Tile(p.X + dist); a++)
                for (int b = Tile(p.Z - dist); b <= Tile(p.Z + dist); b++)
                    foreach (var s in TileAt(a, b))
                        if (Abs(s.pos.X - p.X) < dist && Abs(s.pos.Z - p.Z) < dist)
                            yield return s;
        }
        public static bool Blocks(Spot s, Vector3 p)
        {
            // The horizontal footprint ends at the top of the prop.
            float height=p.Y-s.pos.Y;
            if(s.HighTower)
                return height< s.Platform+3 && Abs(Abs(p.X-s.pos.X)-2.1f)<.36f && Abs(Abs(p.Z-s.pos.Z)-2.1f)<.36f;
            if(height>0)
            {
                if(s.Tree && height>(s.kind==Node.Pine ? 13 : s.kind==Node.Birch ? 9 : 10)*
                    s.scale*(.83f+.31f*Rand(0,s.id&3,45473))) return false;
                if(s.kind==Node.Rock && height>.72f*s.scale) return false;
                if(s.Hut && height>4.5f) return false;
                if(s.kind==Node.Cave && height>5) return false;
                if(s.kind>=Node.Mill && height>(s.Summit ? 40 : 8)) return false;
            }
            float x = Abs(s.pos.X - p.X), z = p.Z - s.pos.Z;
            if (s.Hut)
            {
                // Art.Site scales the frame horizontally by 1.75. Reserve the
                // same .22 m body radius used for constructed doorways.
                const float opening = (1.132f - .77f / 2) * 1.75f - .22f;
                return Abs(x - 2.6f) < .31f && Abs(z) < 2.5f ||
                    x < 2.85f && (Abs(z - 2.25f) < .31f || Abs(z + 2.25f) < .31f && x > opening);
            }
            if (s.kind == Node.Cave)
                return x < 3.4f && x > 1.62f && Abs(z)<3.45f;
            if (s.kind >= Node.Mill) return x < 1.58f && z > .13f && z < 1.86f;
            return (s.Tree || s.kind == Node.Rock) && D(p, s.pos) < s.Radius + .17f;
        }
    }
}

using System;
using System.Numerics;
using System.Collections.Generic;
using static Ridge.M;
using static System.MathF;

namespace Ridge
{
    // Boundaries are world coordinates, shared by the director, map and clients.
    public static class Almanac
    {
        public static readonly string[] Names = { "Laurel Hollow", "Frostcap", "Coal Run", "The Lowlands", "Chapel Ridge" };
        public static readonly int[] Ink = { 0x97bd87, 0x9edaf1, 0xe4ac71, 0xa28fae, 0xd17760 };
        // Seeded patches repeat across the backcountry. Keep one accessible
        // example of each habitat on the map, without fixed compass sectors.
        const float Spacing = 402;
        static Vector3 Center(int x,int z,int seed)
        {
            if (x==0 && z==0) return Vector3.Zero;
            return V(x+(Rand(x,z,seed+841)-.5f)*.45f,0,z+(Rand(x,z,seed+842)-.5f)*.45f)*Spacing;
        }
        static int Habitat(int x,int z,int seed)
        {
            if (x==0 && z==0) return 0;
            if (Abs(x)+Abs(z)==1)
            {
                int compass = x==0 ? (z>0 ? 0 : 2) : (x>0 ? 1 : 3);
                return 1+((compass+Hash(41,72,seed))&3);
            }
            return Hash(x,z,seed+843)%5;
        }
        public static Vector3 Anchor(int region,int seed)
        {
            for(int x=-1;x<=1;x++) for(int z=-1;z<=1;z++)
                if (Abs(x)+Abs(z)<=1 && Habitat(x,z,seed)==region) return Center(x,z,seed);
            return Vector3.Zero;
        }
        public static int Region(Vector3 p,int seed)
        {
            float phase = (seed & 255)*.035f;
            float x=p.X+32*Sin(p.Z*.018f+phase)+11*Sin(p.X*.041f+p.Z*.05f);
            float z=p.Z+31*Cos(p.X*.015f-phase)+12*Cos(p.Z*.055f-p.X*.038f);
            int cx=(int)Round(x/Spacing), cz=(int)Round(z/Spacing);
            int area=0;
            float best=float.MaxValue;
            for(int a=cx-1;a<=cx+1;a++) for(int b=cz-1;b<=cz+1;b++)
            {
                var center=Center(a,b,seed);
                float d=(x-center.X)*(x-center.X)+(z-center.Z)*(z-center.Z);
                if(d<best) { best=d; area=Habitat(a,b,seed); }
            }
            return area;
        }

        public class Entry
        {
            public readonly K kind;
            public readonly int region, night;
            public readonly string sign, danger, counter;
            public Entry(int area, K species, int earliest, string tell, string attack, string tactic)
            {
                region=area; kind=species; night=earliest; sign=tell; danger=attack; counter=tactic;
            }
            public string Name => kind == K.Silbon ? "El Silbon" : kind.ToString();
        }

        public static readonly Entry[] Book = {
            new Entry(0,K.Watcher,1,"The head tilts. The feet go still.","Charges within three metres.","Watch it and keep your distance."),
            new Entry(0,K.Hollow,1,"A buck that never flees.","It unfolds under a steady gaze.","Break eye contact or brace for a sprint."),
            new Entry(0,K.Mimic,2,"A familiar voice among the trunks.","Singles out isolated hunters.","Stay within nine metres of a friend."),
            new Entry(1,K.Wendigo,6,"A pale rack. A voice behind you.","Runs at noise or turns of your back.","Face it. Stay quiet. Back away."),
            new Entry(1,K.Wechuge,10,"Dark mane and hooked tusks.","Hurls heavy stones at your last position.","Sidestep when it raises its hand."),
            new Entry(2,K.Burrower,1,"Low body tucked against stone.","Ambushes close to its nest.","Stay clear of the den. Watch cave bends."),
            new Entry(2,K.Raker,3,"Crouching shape. A short hiss.","Leaps for your last position.","Sidestep just after the hiss."),
            new Entry(2,K.Warden,9,"Heavy shoulders at the palisade.","Crushes buildings and barricades.","Reinforce walls. Place stakes outside."),
            new Entry(3,K.Whistler,1,"A whistle and a raised hand.","Throws a burning projectile.","Break sight behind a solid wall."),
            new Entry(3,K.Mothman,4,"Red eyes above the treeline.","Dives low over fences.","Move across its flight path."),
            new Entry(3,K.Widow,7,"Long limbs and a silk snare.","Webs a marked patch of ground.","Move early. Knife or sickle cuts silk."),
            new Entry(4,K.Silbon,1,"A wavering whistle under a wide hat.","He follows you. Loud means far away.","Run when the whistle goes quiet."),
            new Entry(4,K.Hidebehind,2,"Two amber eyes beside a trunk.","Slips behind bark when you look.","Keep it in sight. Give the tree space."),
            new Entry(4,K.Bellwether,5,"A rising warning call.","Drains stamina and alerts the woods.","Get out of sight before it screams."),
            new Entry(4,K.Tempest,12,"Wings above a bright ground mark.","Calls lightning onto the mark.","Leave the circle. A floor buys time.")
        };

        public static int First(int region) => Array.FindIndex(Book,e=>e.region==region);
        public static int Count(int region) => (region==Names.Length-1 ? Book.Length : First(region+1))-First(region);
        public static K Choose(int region, int day, int encounter, float roll)
        {
            int start = First(region), count = 1;
            while (count < Count(region) && Book[start + count].night <= day) count++;
            if (day == 1 && region == 0 && encounter == 0) return K.Watcher;
            if (encounter == 0 && Book[start+count-1].night == day) return Book[start+count-1].kind;
            int index = encounter < count ? encounter : Math.Min(count - 1,(int)(roll*count));
            return Book[start + index].kind;
        }
    }
}

namespace Ridge
{
    public partial class Game
    {
        static readonly Almanac.Entry[] journal = new List<Almanac.Entry>(Almanac.Book)
        {
            new Almanac.Entry(0,K.HollowKing,10,"A crown of branching antlers.","Hunts during the blood moon.","Break sight and keep moving."),
            new Almanac.Entry(0,K.Longman,1,"A towering, narrow silhouette.","Lingers among the trunks.","Keep your light ready.")
        }.ToArray();
        int leaf = -1;
        float nextObservation;
        bool Known(K kind) => ((settings.seenMonsters | (Live ? S.hunted | Self.photographed | Self.woundedSpecies : 0)) & (1 << (int)kind)) != 0;
        void ObserveMonsters()
        {
            if (now<nextObservation) return;
            nextObservation=now+.15f;
            var eye=Self.Eye;
            var forward=Dir(yaw,pitch);
            foreach (var a in S.animals)
            {
                if (!a.Monster || a.hp<=0 || Known(a.kind) || a.kind==K.Hollow && a.raise<.1f) continue;
                var point=a.p+Up*(a.Lift+a.Height*.7f);
                if (Vector3.DistanceSquared(eye,point)>80*80 ||
                    Vector3.Dot(forward,Safe(point-eye)) < (zoom ? .99f : .84f) ||
                    !session.CanSee(eye,point)) continue;
                settings.seenMonsters |= 1 << (int)a.kind;
                Self.Say("Field guide updated  /  "+(a.kind==K.Silbon ? "El Silbon" : a.kind.ToString()));
                Codec.Save(config,settings);
                break;
            }
        }
        readonly Dictionary<K, int[,]> plates = new Dictionary<K, int[,]>();

        // Render a three-quarter view of the actual mesh once per species, using
        // an orthographic depth buffer and the game's own flat palette.
        public static int[,] Portrait(K species)
        {
            const int width = 88, height = 100;
            var g = new Geo();
            // Use the very same bones, attachments and transformation as the live creature.
            var model=new View { eye=V(0,1.6f,5) };
            model.draw=(mesh,pose,mode)=> { if (mode!=4) g.Join(mesh,pose); };
            model.Creature(new Beast { kind=species, yaw=.53f, raise=species==K.Hollow?1:0, gait=.38f });
            Vector3 lo = new Vector3(100), hi = new Vector3(-100);
            foreach (var p in g.pos) { lo=Vector3.Min(lo,p); hi=Vector3.Max(hi,p); }
            float scale=Min((width-6)/(hi.X-lo.X),(height-6)/(hi.Y-lo.Y));
            Vector3 Project(Vector3 p) => (p-(lo+hi)*.5f)*V(scale,-scale,1) + V(width/2,height/2,10);
            var depth=new float[width,height];
            var pixels=new int[width,height];
            float Cross(Vector3 u,Vector3 v) => u.X*v.Y-u.Y*v.X;
            for(int i=0;i<g.Count;i+=3)
            {
                var a=Project(g.pos[i]); var b=Project(g.pos[i+1]); var c=Project(g.pos[i+2]);
                float area=Cross(b-a,c-a);
                if(Abs(area)<.0001f) continue;
                int ink=Geo.Blend(0x211d1a,g.col[i],.83f);
                for(int y=(int)Min(a.Y,Min(b.Y,c.Y));y<=Max(a.Y,Max(b.Y,c.Y));y++)
                for(int x=(int)Min(a.X,Min(b.X,c.X));x<=Max(a.X,Max(b.X,c.X));x++)
                {
                    var q=V(x+.5f,y+.5f,0)-a;
                    float u=Cross(q,c-a)/area, v=Cross(b-a,q)/area;
                    if(u<0 || v<0 || u+v>1) continue;
                    float z=a.Z+(b.Z-a.Z)*u+(c.Z-a.Z)*v;
                    if(z<=depth[x,y]) continue;
                    depth[x,y]=z; pixels[x,y]=ink;
                }
            }
            return pixels;
        }

        void Bestiary()
        {
            Panel("Research journal");
            if(Live)Text(Field.Count(S.mounted)+" / 16 MOUNTED",495,94,17,Amber);
            int total=Almanac.Book.Length + (Known(K.Longman) ? 2 : Known(K.HollowKing) ? 1 : 0);
            leaf=(leaf+total+(k.wheel<0?1:k.wheel>0?-1:0))%total;
            for(int i=0;i<5;i++)
                if(Button(Almanac.Names[i],212+171*i,157,166,38,i==journal[leaf].region,18)) leaf=Almanac.First(i);
            int area=journal[leaf].region, start=Almanac.First(area);
            for(int i=0;i<Almanac.Count(area);i++)
                if(Button(Known(Almanac.Book[start+i].kind) ? Almanac.Book[start+i].Name : "Unidentified",212+855/Almanac.Count(area)*i,202,855/Almanac.Count(area)-6,37,leaf==start+i,18)) leaf=start+i;
            if (Known(K.HollowKing) && Button("Hollow King",660,81,154,39,false,17)) leaf=Almanac.Book.Length;
            if (Known(K.Longman) && Button("Longman",821,81,115,39,false,17)) leaf=Almanac.Book.Length+1;
            var e=journal[leaf];
            Rect(212,254,851,314,0x342f26);
            Rect(216,258,285,306,0xc5b38a);
            Rect(504,258,555,306,0x222d27);
            if (!Known(e.kind))
            {
                Text("?",358,352,100,Dark,255,true);
                Text("NO SIGHTING",529,330,26,Amber);
                Text("Observe this visitor to fill the page.",529,388,21);
                if(Live && (Self.tracked&(1<<(int)e.kind))!=0)
                    Text("TRACKS   /   "+Almanac.Names[e.region]+"   /   Night "+e.night+"+",529,437,19,Sea);
            }
            else
            {
            int bit=1<<(int)e.kind;
            bool photo=Live && (Self.photographed&bit)!=0;
            bool trail=Live && (Self.tracked&bit)!=0;
            bool escaped=Live && (Self.survived&bit)!=0;
            bool wounded=Live && (Self.woundedSpecies&bit)!=0;
            bool killed=Live && (S.hunted&bit)!=0;
            if (!plates.TryGetValue(e.kind,out var plate)) plates[e.kind]=plate=Portrait(e.kind);
            for(int y=0;y<100;y++)
                for(int x=0;x<88;)
                {
                    int color=plate[x,y], begin=x++;
                    while(x<88 && plate[x,y]==color) x++;
                    if(color!=0)
                    {
                        int ink=photo?color:Geo.Blend(0x362e21,0xc5b38a,((color>>8)&255)*.0026f);
                        Rect(226+begin*3,260+y*3,(x-begin)*3,photo?3:y%3==0?1:3,ink);
                    }
                }
            Text(e.Name.ToUpperInvariant(),525,269,27,Paper);
            Text(photo?"PHOTO":"SKETCH",962,273,17,Amber);
            Text(photo?e.sign:"Photograph it for a detailed plate.",525,304,18,photo?Paper:Ghost);
            Text(trail?Almanac.Names[e.region]+"   /   Night "+e.night+"+":"Follow fresh tracks to learn its range.",525,336,18,trail?Sea:Ghost);
            Text(escaped?e.danger:"Survive an encounter until dawn for tactics.",525,368,18,escaped?Paper:Ghost);
            Text(wounded?e.counter:"Injure it to discover a weakness.",525,400,18,wounded?Sea:Ghost);
            Rect(525,435,505,1,0x6d7258);
            if(killed)
            {
                Text(Field.Note(e.kind),525,449,17,Paper);
                Text((S.mounted&bit)!=0?"ON DISPLAY   /   HUNTING LODGE":"MOUNT   /   SELECT TROPHY AT WORKBENCH",525,492,17,Amber);
                Text("1 trophy + 1 hardwood + 1 soul fragment",525,521,18);
            }
            else Text("Kill it for field notes and a trophy recipe.",525,458,18,Ghost);
            }
            if(Button("< Previous",212,589,176)) leaf=(leaf+total-1)%total;
            if(Button("Controls",406,589,155)) leaf=-1;
            Text((leaf+1)+" / "+total,680,598,21,Ghost,255,true);
            if(Button("Next >",884,589,178)) leaf=(leaf+1)%total;
        }

        void BinocularMask()
        {
            const float center=640, half=192, radius=276;
            for(int y=-360;y<360;y+=3)
            {
                float dx=Sqrt(Max(0,radius*radius-y*y));
                if(dx==0) { Rect(0,y+360,1280,3,0x060905); continue; }
                float inside=Sqrt(Max(0,(radius-9)*(radius-9)-y*y));
                float span=half+dx;
                Rect(0,y+360,center-span,3,0x060905);
                Rect(center+span,y+360,center-span,3,0x060905);
                Rect(center-span,y+360,dx-inside,3,0x485449);
                Rect(center+half+inside,y+360,dx-inside,3,0x485449);
                if(dx<half) Rect(center-half+dx,y+360,2*(half-dx),3,0x060905);
                if(inside<half)
                {
                    float rim=Min(dx,half)-inside;
                    Rect(center-half+inside,y+360,rim,3,0x485449);
                    Rect(center+half-inside-rim,y+360,rim,3,0x485449);
                }
            }
            for(int n=-6;n<=6;n++)
                Rect(639+n*16,409,2,n%3==0?13:6,0xc3d2af,201);
            Text("FIELD GLASS",640,566,16,Sea,255,true);
        }
    }
}

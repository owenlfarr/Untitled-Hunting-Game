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
        public static readonly string[] Bearings = { "CENTER", "NORTH", "EAST", "SOUTH", "WEST" };
        public static readonly int[] Ink = { 0x97bd87, 0x9edaf1, 0xe4ac71, 0xa28fae, 0xd17760 };
        public static int Region(Vector3 p)
        {
            if (p.X*p.X + p.Z*p.Z < 240*240) return 0;
            if (Abs(p.Z) >= Abs(p.X)) return p.Z > 0 ? 1 : 3;
            return p.X > 0 ? 2 : 4;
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
            new Entry(0,K.Watcher,1,"The head tilts. The feet go still.","Closes in when you look away.","Watch in shifts. It can still rush."),
            new Entry(0,K.Hollow,1,"A buck that never flees.","It unfolds under a steady gaze.","Break eye contact or brace for a sprint."),
            new Entry(0,K.Mimic,2,"A familiar voice among the trunks.","Singles out isolated hunters.","Stay within nine metres of a friend."),
            new Entry(1,K.Longman,1,"A head high above the brush.","Walks you down on long legs.","Keep your lamp trained on its face."),
            new Entry(1,K.Wendigo,6,"A pale rack. A voice behind you.","Runs at noise or turns of your back.","Face it. Stay quiet. Back away."),
            new Entry(1,K.Wechuge,10,"Bone muzzle and a crown of ice.","Hurls shards. Can hide under a hood.","Dodge sideways. Beware lantern deals."),
            new Entry(2,K.Burrower,1,"Low body tucked against stone.","Ambushes close to its nest.","Stay clear of the den. Watch cave bends."),
            new Entry(2,K.Raker,3,"Crouching shape. A short hiss.","Leaps for your last position.","Sidestep just after the hiss."),
            new Entry(2,K.Warden,9,"Heavy shoulders at the palisade.","Crushes buildings and barricades.","Reinforce walls. Place stakes outside."),
            new Entry(3,K.Whistler,1,"A whistle and a raised hand.","Throws a burning projectile.","Break sight behind a solid wall."),
            new Entry(3,K.Mothman,4,"Red eyes above the treeline.","Dives low over fences.","Move across its flight path."),
            new Entry(3,K.Widow,7,"Long limbs and a silk snare.","Webs a marked patch of ground.","Move early. Knife or sickle cuts silk."),
            new Entry(4,K.Silbon,1,"Whistling on the wrong side.","Circles and attacks from the flank.","Scan opposite the sound."),
            new Entry(4,K.Bellwether,5,"A rising warning call.","Drains stamina and alerts the woods.","Get out of sight before it screams."),
            new Entry(4,K.Tempest,12,"Wings above a bright ground mark.","Calls lightning onto the mark.","Leave the circle. A floor buys time.")
        };

        public static K Choose(int region, int day, int encounter, float roll)
        {
            int start = region * 3, count = 1;
            while (count < 3 && Book[start + count].night <= day) count++;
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
        int leaf = -1;
        readonly Dictionary<K, int[,]> plates = new Dictionary<K, int[,]>();

        // Render a three-quarter view of the actual mesh once per species, using
        // an orthographic depth buffer and the game's own flat palette.
        public static int[,] Portrait(K species)
        {
            const int width = 88, height = 100;
            var g = new Geo();
            var r = Art.Animal(species);
            var pose = TR(Vector3.Zero,.53f,.06f);
            g.Join(r.core,pose);
            g.Join(r.head,TR(r.neck,0,0,species==K.Watcher?.81f:0)*pose);
            for (int side=-1;side<=1;side+=2)
            {
                var arm=r.shoulder; arm.X*=side;
                var leg=r.hip; leg.X*=side;
                g.Join(side<0?r.left:r.right,TR(arm,0,side*.17f)*pose);
                g.Join(side<0?r.hindL:r.hindR,TR(leg,0,-side*.12f)*pose);
                if(species==K.Tempest || species==K.Mothman)
                    g.Join(Art.Wing(),TR(V(.14f*side,1.6f,-.07f),side<0?PI-.44f:.44f)*pose);
            }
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
            Panel("Field guide   /   Night visitors");
            leaf=(leaf+15+(k.wheel<0?1:k.wheel>0?-1:0))%15;
            for(int i=0;i<5;i++)
                if(Button(Almanac.Names[i],212+171*i,157,166,38,i==leaf/3,18)) leaf=i*3;
            int start=leaf/3*3;
            for(int i=0;i<3;i++)
                if(Button(Almanac.Book[start+i].Name,212+285*i,202,279,37,leaf==start+i,18)) leaf=start+i;
            var e=Almanac.Book[leaf];
            Rect(212,254,851,314,0x342f26);
            Rect(216,258,285,306,0xc5b38a);
            Rect(504,258,555,306,0x222d27);
            if (!plates.TryGetValue(e.kind,out var plate)) plates[e.kind]=plate=Portrait(e.kind);
            for(int y=0;y<100;y++)
                for(int x=0;x<88;)
                {
                    int color=plate[x,y], begin=x++;
                    while(x<88 && plate[x,y]==color) x++;
                    if(color!=0) Rect(226+begin*3,260+y*3,(x-begin)*3,3,color);
                }
            Text(Almanac.Bearings[e.region]+"   /   NIGHT "+e.night+"+",529,278,18,Almanac.Ink[e.region]);
            Text(e.Name.ToUpperInvariant(),529,305,31);
            Text("IDENTIFICATION",529,354,16,Amber);
            Text(e.sign,529,376,21);
            Text("BEHAVIOR",529,418,16,Amber);
            Text(e.danger,529,440,21);
            Text("SURVIVAL",529,482,16,Amber);
            Text(e.counter,529,504,21);
            if(Button("< Previous",212,589,176)) leaf=(leaf+14)%15;
            if(Button("Controls",406,589,155)) leaf=-1;
            Text((leaf+1)+" / 15",680,598,21,Ghost,255,true);
            if(Button("Next >",884,589,178)) leaf=(leaf+1)%15;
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

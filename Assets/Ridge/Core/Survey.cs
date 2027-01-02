using System;
using System.Numerics;
using System.Linq;
using static System.MathF;
using static Ridge.M;
namespace Ridge
{
    public partial class Game
    {
        bool regionalMap,fieldLog;
        void FieldLog()
        {
            var w=session.Land;
            void Pin(Vector3 target)
            {
                if(settings.pinSeed!=S.seed){settings.pinSeed=S.seed;settings.pinned=new bool[3];}
                settings.pins[settings.pinIndex]=target;
                settings.pinned[settings.pinIndex]=true;
                Codec.Save(config,settings);
                fieldLog=false;
                page=Page.Play;
            }
            Text("LOCATION",212,158,17,Amber);Text("REGION",456,158,17,Amber);Text("SUPPLIES",614,158,17,Amber);
            for(int i=0;i<w.Stops.Length;i++)
            {
                int y=184+32*i,r=Field.RegionFor(i);
                var p=w.Stops[i];
                if(Button(Field.Places[i]+"  "+(int)D(Self.p,p)+"m",212,y,231,30,false,16))Pin(p);
                Text(Almanac.Names[r],456,y+7,17,Almanac.Ink[r]);
                bool found=(Self.searched&(1<<i))!=0;
                Text(i==Field.Forge?"Lockwork":i==Field.Fletcher?"Arrows + bolts":found?"Searched":i==0?"Herb + camera":i==6?"Reed + bass":Catalog.Name(Field.Finds[i]),614,y+7,17,found?Ghost:Paper);
            }
            Rect(755,154,1,444,0x48544c);
            Text("AFTER DARK",778,158,17,Amber);
            int row=0;
            for(int i=0;i<Field.Events.Length;i++)
            {
                if(!S.Happening(i))continue;
                int y=187+row++*58;
                if(Button(Field.Events[i],778,y,287,33,true,18))Pin(i==2?w.Train(S.clock):w.EventPoint(i));
                Text(Field.Places[Field.Host[i]],792,y+34,16,Ghost);
            }
            if(row==0)Text(S.Night?"Quiet for now":"Return after dusk",778,199,19,Ghost);
            var cellTower=w.Sites.FirstOrDefault(t=>t.kind==Node.CellTower);
            var firewatch=w.Sites.Where(t=>t.kind==Node.Firewatch).OrderBy(t=>D(t.pos,Self.p)).FirstOrDefault();
            if(cellTower.id!=0 && Button("CELL TOWER  "+(int)D(cellTower.pos,Self.p)+"m",778,374,287,27,false,16))Pin(cellTower.pos);
            if(firewatch.id!=0 && Button("FIREWATCH  "+(int)D(firewatch.pos,Self.p)+"m",778,404,287,27,false,16))Pin(firewatch.pos);
            Text("TROPHIES   /   "+Field.Count(S.mounted)+" OF 16",778,435,20,Amber);
            Text("Hunt each species. Select its\ntrophy in your pack and build\nit with one hardwood and\none soul fragment.",778,465,18);
            if(Button("RESEARCH JOURNAL",778,555,287,36,false,18)){leaf=0;Open(Page.Guide);}
            Text("Select a location or night event to set pin "+(settings.pinIndex+1)+" and return to play.",212,613,18,Sea);
        }
        void MapScreen()
        {
            if (!Live)
            {
                page = Page.Title;
                return;
            }
            Panel(fieldLog?"Field log":Almanac.Names[Almanac.Region(Self.p,S.seed)]);
            if(Button(fieldLog?"MAP":"FIELD LOG",574,80,173,42,fieldLog,20)) fieldLog=!fieldLog;
            if (Button(regionalMap ? "LOCAL MAP" : "REGIONS",761,80,166,42,regionalMap,20))
                {regionalMap = !regionalMap;fieldLog=false;}
            if(fieldLog){FieldLog();return;}
            var origin = regionalMap ? Vector3.Zero : Self.p;
            var w = session.Land;
            const int u = 523, v = 396;
            float scale = regionalMap ? .40f : 1.54f;
            int X(Vector3 p) => (int)(u + (p.X - origin.X) * scale);
            int Y(Vector3 p) => (int)(v - (p.Z - origin.Z) * scale);
            int Level(float x, float z) => (int)(w.Y(x, z) * .22f);
            Rect(209, 165, 623, 468, 0x817962);
            for (int j = -28; j <= 28; j++)
                for (int i = -38; i <= 38; i++)
                {
                    float x = origin.X + i * 8 / scale, z = origin.Z - j * 8 / scale;
                    float elev = w.Y(x, z);
                    int level = (int)(elev * .22f);
                    bool contour = Level(x + 5, z) != level || Level(x, z + 5) != level;
                    int c = elev < .15f ? 0x4c7981 : Abs(w.Road(z) - x) < 2.7f ? 0xbba889 : contour ? 0x85825d : Geo.Blend(0x414d36, 0x94875c, Sat(.1f + elev / 61));
                    int region = Almanac.Region(V(x,0,z),S.seed);
                    bool border = region != Almanac.Region(V(x+8/scale,0,z),S.seed) || region != Almanac.Region(V(x,0,z+8/scale),S.seed);
                    // Preserve thin channels at regional scale, where a single
                    // map cell covers twenty metres and can straddle a river.
                    bool wet = elev<=0 || regionalMap && w.Shore(x,z)<7;
                    c = wet ? (elev<-.8f ? 0x326989 : 0x539eb2) :
                        border ? Paper : Geo.Blend(c,Almanac.Ink[region],regionalMap ? .54f : .24f);
                    Rect(u + i * 8 - 4, v + j * 8 - 4, 8, 8, c);
                }
            for (int j = -3; j <= 3; j++)
                Rect(u - 308, v + j * 72, 616, 1, Paper, 43);
            for (int j = -4; j <= 4; j++)
                Rect(u + j * 72, v - 228, 1, 456, Paper, 43);
            foreach(var site in w.Stops)
            {
                int x=X(site),y=Y(site);
                if(x<224 || x>815 || y<181 || y>610)continue;
                Rect(x-5,y-5,10,10,Dark);Rect(x-3,y-3,6,6,Sea);
            }
            if (regionalMap)
            {
                int local = Almanac.Region(Self.p,S.seed);
                for (int i=0;i<5;i++)
                {
                    var pt = Almanac.Anchor(i,S.seed);
                    if (Button(Almanac.Names[i],X(pt)-83,Y(pt)-29,166,34,i==local,18))
                    {
                        leaf = Almanac.First(i);
                        Open(Page.Guide);
                    }
                }
                int px=(int)Clip(X(Self.p),223,818), py=(int)Clip(Y(Self.p),180,610);
                Rect(px-6,py-6,12,12,Dark);
                Rect(px-4,py-4,8,8,Amber);
                Text("YOUR REGION",855,182,19,Amber);
                Text(Almanac.Names[local],855,211,21,Almanac.Ink[local]);
                Text("NIGHT VISITORS",855,279,18,Amber);
                for(int n=0;n<Almanac.Count(local);n++)
                {
                    var entry=Almanac.Book[Almanac.First(local)+n];
                    Text(Known(entry.kind) ? entry.Name : "Unidentified",855,311+n*43,20);
                    Text(Known(entry.kind) ? "Night "+entry.night+"+" : "No sighting",855,331+n*43,16,Ghost);
                }
                Text("Select a region\nto open the\nmonster book.",855,485,19,Paper);
                Text(px==X(Self.p) && py==Y(Self.p) ? "Orange dot  /  Your position" : "Orange dot  /  Your direction beyond the map",211,635,17,Amber);
                Rect(243,597,100,3,Paper);
                Text("250 m",350,584,19);
                return;
            }
            void Marker(Vector3 p, string ch, int c)
            {
                int x = X(p), y = Y(p);
                if (x < 224 || x > 815 || y < 181 || y > 610)
                    return;
                Rect(x - 10, y - 10, 20, 20, Dark, 226);
                Text(ch, x, y - 10, 19, c, 255, true);
            }
            foreach (var p in w.Near(origin, 210))
                if (p.Site && p.kind != Node.Stash)
                    Marker(p.pos, p.kind==Node.CellTower ? "G" : p.kind == Node.Cave ? "?" : (p.kind == Node.Tower || p.HighTower) ? "T" : p.kind == Node.Camp ? "C" : "+", S.Gone(p.id) ? Ghost : Paper);
            foreach (var b in S.structures)
                if (b.kind == B.Fire)
                    Marker(b.p, "F", Amber);
            foreach (var h in S.players)
                if (h.online && h != Self)
                    Marker(h.p, h.Alive ? "o" : "!", h.Alive ? Sea : Red);
            for (int i = 0; i < 14; i++)
                Rect(u - 1 + Sin(yaw) * i * 1.68f, v - 1 - Cos(yaw) * i * 1.68f, 3, 3, Amber);
            Rect(u - 5, v - 5, 10, 10, Paper);
            if (settings.pinSeed != S.seed)
            {
                settings.pinned = new bool[3];
                settings.pinSeed = S.seed;
            }
            if (k.click && Hover(209,165,623,468))
            {
                int slot = settings.pinIndex;
                settings.pins[slot] = w.Point(origin.X+(k.mx-u)/scale,origin.Z-(k.my-v)/scale);
                settings.pinned[slot] = true;
                Codec.Save(config,settings);
            }
            for (int i=0;i<3;i++)
            {
                if (settings.pinned[i]) Marker(settings.pins[i],(i+1).ToString(),i==settings.pinIndex?Amber:Sea);
                if (Button((i+1).ToString(),858+i*66,450,59,38,settings.pinIndex==i,18))
                {
                    settings.pinIndex=i;
                    Codec.Save(config,settings);
                }
            }
            if (Button("CLEAR PIN",858,496,191,36,false,18))
            {
                settings.pinned[settings.pinIndex]=false;
                Codec.Save(config,settings);
            }
            Text("Select a slot and tap the map", 210, 635, 17, Sea);
            Text("FIELD KEY", 859, 181, 21, Amber);
            Text("+  Landmark\n\nC  Campsite\n\nT  Lookout\n\n?  Cave\n\nF  Your fire\n\no  Teammate\n\n!  Downed", 859, 207, 16);
            Text("E " + (int)origin.X + " / N " + (int)origin.Z, 859, 538, 18, Sea);
            int area = Almanac.Region(origin,S.seed);
            for(int n=0;n<Almanac.Count(area);n++) Text(Known(Almanac.Book[Almanac.First(area)+n].kind) ? Almanac.Book[Almanac.First(area)+n].Name : "Unidentified",859,562+21*n,16,Almanac.Ink[area]);
            Rect(244, 595, 77, 3, Paper);
            Text("50 m", 327, 584, 19);
        }
    }
}

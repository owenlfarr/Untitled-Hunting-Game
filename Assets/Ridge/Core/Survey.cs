using System;
using System.Numerics;
using System.Linq;
using static System.MathF;
using static Ridge.M;
namespace Ridge
{
    public partial class Game
    {
        bool regionalMap,fieldLog,smallSites;
        int logPage,selectedPlace;
        static string PlaceName(Node kind)=>kind switch {
            Node.Firewatch=>"Fire lookout", Node.CellTower=>"Cell tower",
            Node.SearchCamp=>"Search camp", Node.SurveyPost=>"Survey post",
            Node.Ranger=>"Ranger cabin", Node.Cabin=>"Cabin", Node.Spring=>"Freshwater spring",
            Node.Dispatch=>"Dispatch office", Node.Logging=>"Logging camp",
            Node.Circle=>"Stone circle", _=>kind.ToString()
        };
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
            if(Button("MONUMENTS",212,155,168,36,!smallSites,18)){smallSites=false;logPage=0;}
            if(Button("TRAIL SITES",388,155,168,36,smallSites,18)){smallSites=true;logPage=0;}
            // Stable ordering while the journal is open. Key by physical stop,
            // not by type, so two observatories can both be visited again.
            var known=Self.discoveries.Where(i=>smallSites
                ? i<=-1000 && i> -1000-w.Sites.Count
                : i>=0 && i<w.Stops.Length).ToArray();
            Vector3 At(int id)=>id<0?w.Sites[-1000-id].pos:w.Entrance(id);
            Array.Sort(known,(a,b)=>{
                int order=D(At(a),Self.p).CompareTo(D(At(b),Self.p));
                return order==0?a.CompareTo(b):order;
            });
            const int perPage=7;
            int last=Math.Max(0,(known.Length-1)/perPage);
            logPage=Math.Min(logPage,last);
            int start=logPage*perPage, end=Math.Min(known.Length,start+perPage);
            if(start<end && Array.IndexOf(known,selectedPlace,start,end-start)<0)selectedPlace=known[start];
            Text(known.Length+" FOUND",573,164,16,Sea);
            Rect(679,154,1,468,0x48544c);
            if(known.Length==0)
            {
                Text("No entries yet",222,255,27,Paper);
                Text("Follow the trails and watch the skyline.\nPlaces you see are recorded here.",222,300,20,Ghost);
            }
            for(int row=start;row<end;row++)
            {
                int id=known[row],y=204+(row-start)*49;
                var p=At(id);
                string name=id<0?PlaceName(w.Sites[-1000-id].kind):Field.Places[Wilderness.KindAt(id)];
                float distance=D(Self.p,p);
                string range=distance<1000?(int)distance+" m":(distance/1000).ToString("0.0")+" km";
                if(Button(name,212,y,254,43,id==selectedPlace,19))selectedPlace=id;
                Text(range,475,y+11,17,Paper);
                if(Button("PIN "+(settings.pinIndex+1),563,y,95,43,false,18))Pin(p);
            }
            if(last>0)
            {
                if(logPage>0 && Button("< PREV",212,554,110,35,false,17))logPage--;
                Text((logPage+1)+" / "+(last+1),405,561,18);
                if(logPage<last && Button("NEXT >",548,554,110,35,false,17))logPage++;
            }
            Text("Select an entry for notes or PIN to navigate.",212,610,18,Sea);
            if(known.Length>0)
            {
                int id=selectedPlace;
                var p=At(id);
                int region=Almanac.Region(p,S.seed);
                Text(Almanac.Names[region].ToUpperInvariant(),700,157,18,Almanac.Ink[region]);
                Text("E "+(int)p.X+"    N "+(int)p.Z,700,183,17,Ghost);
                if(id>=0 && Wilderness.KindAt(id)>=Field.Fletcher)
                {
                    bool forge=Wilderness.KindAt(id)==Field.Forge;
                    Text(forge?"Cinder Forge":"Fletchers Hall",700,218,20,Amber);
                    Text(forge?"Lockwork   /   42 seconds":"6 arrows and 3 bolts   /   18 seconds",700,250,17);
                    Text(forge?"2 iron, 1 coal, 3 scrap":"4 sticks, 2 fiber",700,275,17,Ghost);
                    float ready=S.FinishTime(id);
                    Text(ready>S.elapsed?"In progress":ready>0?"Ready to collect":"Bench available",700,310,18,Sea);
                }
                else if(id>=0)
                {
                    int type=Wilderness.KindAt(id);
                    var note=Expedition.All[type];
                    bool read=Self.restoredSites.Contains(id),done=Self.suppliedSites.Contains(id);
                    Text(done?"Supplies return at dawn":read?note.action:"Search the "+note.first,700,220,20,Amber);
                    Text(done?"Shared crate unlocked":read?note.second:"Look for the amber light.",700,247,18,Paper);
                    if(read)
                    {
                        Text(note.document,700,286,18,Sea);
                        Text(note.account,700,312,16,Paper);
                    }
                }
                else
                {
                    var site=w.Sites[-1000-id];
                    Text(PlaceName(site.kind),700,224,22,Paper);
                    Text(site.HighTower?"Climb the ladder to the deck.":site.kind==Node.Cave?"Bring a light for the descent.":"Recorded on your travels.",700,260,18,Ghost);
                }
            }
            else
            {
                Text("FIELD NOTES",700,164,17,Amber);
                Text("Discoveries stay with this hunter\nacross saves. Follow the amber\nlight to a record, then find the\ngreen light for supplies.",700,202,19,Paper);
            }
            Rect(700,368,365,1,0x48544c);
            Text("AFTER DARK",700,383,17,Amber);
            int n=0;
            for(int i=0;i<Field.Events.Length;i++)
            {
                if(!S.Happening(i) || !Self.discoveries.Contains(Field.Host[i]) || i==5 && S.clock<366)continue;
                if(Button(Field.Events[i]+"  /  PIN",700,407+n++*35,365,32,true,17))
                    Pin(i==2?w.Train(S.clock):w.EventPoint(i));
            }
            if(n==0)Text(S.Night?"No reports from known sites":"Return after dusk",700,423,18,Ghost);
            Text("TROPHIES   /   "+Field.Count(S.mounted)+" OF 16",700,550,17,Amber);
            if(Button("RESEARCH JOURNAL",700,583,365,39,false,18)){leaf=0;Open(Page.Guide);}
        }
        void MapScreen()
        {
            if (!Live)
            {
                page = Page.Title;
                return;
            }
            Panel(fieldLog?"Field log":Almanac.Names[Almanac.Region(Self.p,S.seed)]);
            if(Button(fieldLog?"MAP":"FIELD LOG",574,80,173,42,fieldLog,20))
            {fieldLog=!fieldLog; logPage=0; smallSites=false;}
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
            foreach(int id in Self.discoveries)
            {
                if(id<0 || id>=w.Stops.Length)continue;
                var site=w.Entrance(id);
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
                Text("All regions share\nthe same monsters.",855,312,17,Paper);
                Text("Night "+S.day+"  /  "+Almanac.Book.Count(e=>e.night<=S.day)+" species",855,380,17,Sea);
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
                if (p.Site && p.kind != Node.Stash && Self.discoveries.Contains(p.id))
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
            Text("+  Trail site\n\nC  Campsite\n\nT  Lookout\n\n?  Cave\n\nF  Your fire\n\no  Teammate\n\n!  Downed", 859, 207, 16);
            Rect(859,430,8,8,Sea);Text("Monument",882,424,16,Sea);
            Text("E " + (int)origin.X + " / N " + (int)origin.Z, 859, 538, 18, Sea);
            Text("Monsters roam all regions.",859,568,15,Ghost);
            Rect(244, 595, 77, 3, Paper);
            Text("50 m", 327, 584, 19);
        }
    }
}

using System;
using System.Collections.Generic;
using System.Numerics;
using static Ridge.M;
using static System.MathF;

namespace Ridge
{
    // Index by physical location, never by type. Negative keys are the stable
    // Spot IDs used for towers, cabins and other smaller landmarks.
    public partial class Hunter
    {
        public HashSet<int> discoveries=new HashSet<int>();
        public HashSet<int> restoredSites=new HashSet<int>();
        public HashSet<int> suppliedSites=new HashSet<int>();
        public HashSet<int> gatheredFlowers=new HashSet<int>();
        public int recordsRead;
        internal void CopyJournal(Hunter original)
        {
            discoveries=new HashSet<int>(original.discoveries);
            restoredSites=new HashSet<int>(original.restoredSites);
            suppliedSites=new HashSet<int>(original.suppliedSites);
            gatheredFlowers=new HashSet<int>(original.gatheredFlowers);
        }
    }

    internal sealed class Expedition
    {
        internal readonly string first,second,action,document,account;
        internal Expedition(string start,string finish,string verb,string title,string text)
        {
            first=start;second=finish;action=verb;document=title;account=text;
        }
        internal static readonly Expedition[] All={
            new Expedition("West radio shelter","First aid room","Restock field kit","Dispatch log",
                "Six hikers signed out. A seventh voice\nanswered our roll call from the valley."),
            new Expedition("East smokehouse","Trophy hall","Pack winter rations","Guide's ledger",
                "Same buck on three trail cameras at once.\nSame brass tag behind the left ear."),
            new Expedition("West weather tent","Ice core lab","Thaw the ice cores","Sample 17",
                "A strand of red wire in a hundred years\nof ice. The insulation is still warm."),
            new Expedition("West plate archive","East dome","Align the telescope","Exposure 02.17",
                "Plate seven shows a second ridge above\nthe first. Its lights blink in reply."),
            new Expedition("East generator shed","Assay vault","Run the ore separator","Shaft inspection",
                "The drill broke into an empty train car.\nNearest tracks are two miles east."),
            new Expedition("West signal box","East mail room","Sort the dead letters","Returned envelope",
                "Postmarked tomorrow. Addressed to the\nlast man to leave Redbank alive."),
            new Expedition("West pump house","Northeast mill","Open the sluice","Pump chart",
                "We drained the millpond. The chimneys\nkept sinking at a foot an hour."),
            new Expedition("East vestry","Chancel","Unseal the font","Baptismal record",
                "The water ran uphill when the bell rang.\nAll the children spoke in one voice."),
            new Expedition("West archive","Pipe organ","Play the lost hymn","Choir register",
                "They bricked up the organ loft in June.\nWe still hear the boy taking a breath."),
            new Expedition("Caretaker shelter","Mausoleum","Match the burial tags","Burial register",
                "Every plot bought by Meridian. Every\nstone engraved with the same time."),
            new Expedition("East workshop","Northwest radio","Send an evacuation call","Recorder spool",
                "The rescue truck came back empty.\nSomeone inside kept asking for a ride."),
            new Expedition("West pump house","East control block","Recover telemetry","Meridian flight log",
                "The tower never let go. Tracking saw\nthe payload climb for nine minutes."),
            new Expedition("East switch cabin","Northwest warehouse","Divert the freight","Redbank waybill",
                "One sealed car for Echo. Each night\nits recorded weight goes up by a man."),
            new Expedition("East guard bunker","West command room","Read the black box","Echo incident report",
                "We emptied this silo in 1968. Tonight\na new warhead rose out of the dark.")
        };
    }

    public partial class Simulation
    {
        float surveyDelay;
        void SurveyTick(float dt)
        {
            if((surveyDelay-=dt)>0)return;
            surveyDelay=.32f;
            foreach(var h in s.players)
            {
                if(!h.Alive || !h.online || h.inCrypt || land.Below(h.p))continue;
                var forward=Dir(h.yaw,h.pitch);
                bool Seen(Vector3 q,float range)
                {
                    var delta=q-h.Eye;
                    if(delta.LengthSquared()>range*range || Vector3.Dot(Safe(delta),forward)<.47f)return false;
                    return Visible(h.Eye,q);
                }
                for(int i=0;i<land.Stops.Length;i++)
                {
                    var delta=h.p-land.Stops[i];
                    if(Abs(delta.X)>85 || Abs(delta.Z)>85 || h.discoveries.Contains(i))continue;
                    int kind=Wilderness.KindAt(i);
                    float side=Wilderness.Extent(kind);
                    float edge=Max(Abs(delta.X),Abs(delta.Z));
                    if(edge>side+52 || Abs(delta.Y)>34)continue;
                    // Aim at the first actual wall, not an imaginary square of
                    // open ground. The regular visibility test also checks trees,
                    // the surrounding hills and any player-built barricades.
                    bool Facade(Vector3 target)
                    {
                        var origin=h.Eye-land.Stops[i];
                        var t=Wilderness.Plan(i).FirstWall(origin,target);
                        if(t>=1)return false;
                        var ray=(target-origin)*t;
                        return ray.LengthSquared()>.0001f && Seen(h.Eye+ray-Safe(ray)*Min(.32f,ray.Length()*.5f),87);
                    }
                    var plan=Wilderness.Plan(i);
                    if(!Facade(V(0,1.8f,0)) && !Facade(plan.clue+V(0,-.39f,.4f)) &&
                       !Facade(plan.station+V(0,-.21f,.4f)) && !Facade(V(0,2.5f,side*.64f)))continue;
                    h.discoveries.Add(i);
                    if(h.notice<=0)h.Say("Discovered   /   "+Field.Places[kind]+"\n"+(kind>=Field.Fletcher?"Crafting bench":Expedition.All[kind].first)+"   /   Field log",5);
                    s.Sound(Sfx.chime,h.Eye,h.id);
                }
                foreach(var place in land.Near(h.p,52))
                {
                    if(!place.Site || place.kind==Node.Stash || h.discoveries.Contains(place.id))continue;
                    float d=D(place.pos,h.p);
                    if(d<5 || d<=(place.HighTower?52:30) &&
                        Seen(place.pos+Safe(h.p-place.pos)*Min(4,d-.1f)+Up*(place.HighTower?10:1.6f),56))
                        h.discoveries.Add(place.id);
                }
            }
        }

        // One real, shared container per location. A new day can restock
        // an empty container but must never replace anything the party stored.
        void StockSite(int i)
        {
            int key=Field.CacheId(i),kind=Wilderness.KindAt(i);
            if(s.spent.TryGetValue(key,out int last) && last==s.day)return;
            var crate=s.structures.Find(b=>b.site==key && b.kind==B.Chest);
            if(crate==null)
            {
                crate=new Piece{kind=B.Chest,hp=110,site=key,p=land.SupplyPoint(i),box=new Bag()};
                s.structures.Add(crate);
            }
            s.spent[key]=s.day;
            var bag=crate.box;
            if(bag.Slots>0)return;
            bag.Give(Field.Finds[kind],kind>=11?1:2);
            bag.Give(kind%2==0?I.Water:I.Wrap);
            switch(kind)
            {
                case 0: bag.Give(I.Camera);bag.Give(I.Film,6);break;
                case 1: bag.Give(I.Jerky,2);break;
                case 2: bag.Give(I.Froststone);break;
                case 3: bag.Give(I.Film,3);break;
                case 4: bag.Give(I.Ore,2);break;
                case 5: bag.Give(I.Cloth,2);break;
                case 6: bag.Give(I.Marshfish);break;
                case 7: bag.Give(I.Salve);break;
                case 8: bag.Give(I.Elixir);break;
                case 9: bag.Give(I.Ghostcap);break;
                case 10: bag.Give(I.Battery);break;
                case 11: bag.Give(I.Crystal);break;
                case 12: bag.Give(I.Scrap,3);break;
                case 13: bag.Give(I.Silver);break;
            }
        }
        void WorkSite(Hunter h,int i,bool clue)
        {
            int kind=Wilderness.KindAt(i);
            var entry=Expedition.All[kind];
            h.discoveries.Add(i);
            if(clue)
            {
                h.restoredSites.Add(i);
                s.Sound(Sfx.latch,land.ConsolePoint(i,true));
                h.Say(entry.document.ToUpperInvariant()+"\n"+entry.account+"\nNext   /   "+entry.second,9);
                return;
            }
            if(!h.restoredSites.Contains(i))
            {
                h.Say("Check the records first   /   "+entry.first);
                return;
            }
            if(!h.suppliedSites.Add(i))return;
            int dropsBefore=s.drops.Count;
            bool first=(h.recordsRead&(1<<kind))==0;
            h.recordsRead|=1<<kind;
            StockSite(i);
            switch(kind)
            {
                case 0: h.hp=Min(100,h.hp+25);break;
                case 1: h.food=Min(100,h.food+40);break;
                case 2: h.warm=100;break;
                case 3: case 10: h.cell=100;break;
                case 6: h.water=100;break;
                case 7: h.hp=Min(100,h.hp+40);break;
                case 8: s.Sound(Sfx.chime,land.Stops[i]);break;
            }
            s.Sound(kind==6?Sfx.splash:kind==4 || kind==12?Sfx.creak:kind==3 || kind>=10?Sfx.chime:Sfx.latch,land.ConsolePoint(i,false));
            h.Say(entry.action+"   /   Complete\nOpen the shared supply crate",5);
            const int linked=(1<<11)|(1<<12)|(1<<13);
            if(first && (linked&(1<<kind))!=0 && (h.recordsRead&linked)==linked)
            {
                Grant(h,I.StarMetal,1);
                h.Say("MERIDIAN   /   ALL THREE RECORDS RECOVERED\nRecovered a fragment of star metal",7);
            }
            if(s.drops.Count>dropsBefore)h.Say(h.message+"\nPack full   /   Check the ground",7);
        }
    }
}

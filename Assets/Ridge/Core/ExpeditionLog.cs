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
                        return ray.LengthSquared()<1 || Seen(h.Eye+ray-Safe(ray)*.32f,87);
                    }
                    var plan=Wilderness.Plan(i);
                    if(!Facade(V(0,1.8f,0)) && !Facade(plan.clue+V(0,-.39f,.4f)) &&
                       !Facade(plan.station+V(0,-.21f,.4f)) && !Facade(V(0,2.5f,side*.64f)))continue;
                    h.discoveries.Add(i);
                    if(h.notice<=0)h.Say("Discovered   /   "+Field.Places[kind]+"\n"+Expedition.All[kind].first+"   /   Field log",5);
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
            Grant(h,Field.Finds[kind],kind==11?1:3);
            if(kind>=2 && kind<=10 && kind!=6)
            {
                Grant(h,I.Scrap,3);
                Grant(h,kind%2==0?I.Water:I.Wrap,2);
            }
            switch(kind)
            {
                case 0: if(h.bag[I.Camera]==0)Grant(h,I.Camera,1);Grant(h,I.Film,6);h.hp=Min(100,h.hp+25);break;
                case 1: Grant(h,I.Jerky,3);h.food=Min(100,h.food+40);break;
                case 2: Grant(h,I.Froststone,1);h.warm=100;break;
                case 3: Grant(h,I.Film,4);if(first)Grant(h,I.Glass,1);h.cell=100;break;
                case 4: Grant(h,I.Ore,6);Grant(h,I.Sulfur,3);break;
                case 5: Grant(h,I.Cloth,4);Grant(h,I.Fiber,6);break;
                case 6: Grant(h,I.Marshfish,2);h.water=100;break;
                case 7: Grant(h,I.Salve,1);h.hp=Min(100,h.hp+40);break;
                case 8: Grant(h,I.Elixir,1);s.Sound(Sfx.chime,land.Stops[i]);break;
                case 9: Grant(h,I.Ghostcap,2);break;
                case 10: Grant(h,I.Battery,2);h.cell=100;break;
                case 11: Grant(h,I.Crystal,2);break;
                case 12: Grant(h,I.Scrap,8);Grant(h,I.Hardwood,3);break;
                case 13: Grant(h,I.Scrap,6);Grant(h,I.Silver,2);break;
            }
            s.Sound(kind==6?Sfx.splash:kind==4 || kind==12?Sfx.creak:kind==3 || kind>=10?Sfx.chime:Sfx.latch,land.ConsolePoint(i,false));
            h.Say(entry.action+"   /   Complete\n"+Catalog.Name(Field.Finds[kind])+" and field supplies",5);
            const int linked=(1<<11)|(1<<12)|(1<<13);
            if(first && (linked&(1<<kind))!=0 && (h.recordsRead&linked)==linked)
            {
                Grant(h,I.Diamond,3);
                h.Say("MERIDIAN   /   ALL THREE RECORDS RECOVERED\nRecovered three industrial diamonds",7);
            }
            if(s.drops.Count>dropsBefore)h.Say(h.message+"\nPack full   /   Check the ground",7);
        }
    }
}

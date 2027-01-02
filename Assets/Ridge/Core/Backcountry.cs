using System;
using System.Numerics;
using static Ridge.M;
using static System.MathF;
namespace Ridge
{
    public static class Field
    {
        public static readonly string[] Places={"Ranger station","Hunting lodge","Frozen expedition","Observatory","Old mine","Railway","Sunken village","Flooded church","Cathedral","Old cemetery","Ruined settlement","Meridian launch site","Redbank freight yard","Echo missile silo","Fletchers Hall","Cinder Forge"};
        public static readonly I[] Finds={I.Herb,I.Hardwood,I.Obsidian,I.Crystal,I.Coal,I.Silver,I.Reed,I.Venom,I.Relic,I.Artifact,I.Relic,I.StarMetal,I.Iron,I.Sulfur};
        public const int Fletcher=14, Forge=15;
        public static int RegionFor(int i)=>i==Fletcher || i==12?0:i==Forge || i==11 || i==13?2:Math.Min(4,i/2);
        public static int CacheId(int i)=>-8000000-i;
        public static readonly int[] ForgeCost={(int)I.Iron,2,(int)I.Coal,1,(int)I.Scrap,3};
        public static readonly int[] FletcherCost={(int)I.Stick,4,(int)I.Fiber,2};
        public static readonly string[] Events={"Lost caravan","Distant gunshot","Midnight train","Missing camper","The bell","Falling star","Black market"};
        public static readonly int[] Host={1,2,5,6,7,3,10};
        public static I Trophy(K k)=>I.HollowTrophy+((int)k-(int)K.Hollow);
        public static string Note(K kind)=>kind switch
        {
            K.Hollow=>"Its deerskin splits neatly along the spine.",
            K.Whistler=>"Even in rain, the palms leave scorch marks.",
            K.Watcher=>"Moss grows on the soles of both feet.",
            K.Mimic=>"Its throat holds a second set of vocal folds.",
            K.Burrower=>"It grows mineral plates exactly like local ore.",
            K.Silbon=>"The sack rattles long after the whistle stops.",
            K.Mothman=>"Red eyeshine remains on the film.",
            K.Wendigo=>"Its antlers have worn grooves in low branches.",
            K.Wechuge=>"Its tusks bear fine scratches from splitting rock.",
            K.Raker=>"Claw marks come in pairs, a leap apart.",
            K.Bellwether=>"Its rib cage resonates like a hollow drum.",
            K.Widow=>"Fine threads still tremble across the trail.",
            K.Warden=>"Its shoulders are embedded with old nails.",
            K.Tempest=>"Lightning leaves glass beads among its feathers.",
            K.HollowKing=>"Its crown has a tine for every blood moon.",
            K.Hidebehind=>"It folds thin enough to vanish behind a sapling.",
            _=>"A rare sighting."
        };
        public static int Count(int flags)
        {
            int n=0;
            for(int i=(int)K.Hollow;i<=(int)K.Hidebehind;i++)
                if(i!=(int)K.Longman && (flags&(1<<i))!=0)n++;
            return n;
        }
    }
    public sealed partial class Wilderness
    {
        public Vector3 SupplyPoint(int i)=>Stops[i]+Plan(i).station+V(0,-.79f,.4f);
        public Vector3 StationPoint(int i)=>Stops[i]+V(0,1.03f,.42f);
        public Vector3 Cap(Spot cave)=>Chamber(cave,0,10);
    }
    public partial class Hunter
    {
        public int woundedSpecies, photographed, tracked, survived, confronted, fieldDay;
        public float staminaUntil;
        public bool onTrain,inCrypt;
        public Vector3 trainExit;
    }
    public partial class Run
    {
        public int hunted, mounted, nightDay, claimed, announced;
        // Pre-survey saves stored one job per craft, without a location ID.
        public float forgeReady, arrowsReady;
        public System.Collections.Generic.Dictionary<int,float> workOrders=new System.Collections.Generic.Dictionary<int,float>();
        public float FinishTime(int i)=>workOrders.TryGetValue(i,out float ready)?ready:0;
        public Vector3 resin;
        public int resinTree;
        public bool Happening(int e)
        {
            if(!Night || nightDay!=day || (e!=4 && (claimed&(1<<e))!=0))return false;
            if(e==2)return clock>=460 && clock<522;
            if(e==4)return clock>=420;
            return e==(((day-1)%5) switch {0=>0,1=>1,2=>3,3=>5,_=>6}) ||
                e==(((day+1)%5) switch {0=>0,1=>1,2=>3,3=>5,_=>6});
        }
        public static I MarketOffer(Hunter h)
        {
            for(I item=I.HollowTrophy;item<=I.HidebehindTrophy;item++) if(h.bag[item]>0)return item;
            return I.None;
        }
        public Piece TrophyPreview(Hunter h,Wilderness w,K kind,int rot,out string error)
        {
            var p=Preview(h,w,B.Trophy,rot,out error);
            p.postId=(int)kind;
            if(kind<K.Hollow || kind>K.Hidebehind || kind==K.Longman){error="Invalid trophy";return p;}
            if(!creative && !h.bag.Pay(PlacementCost(p),false)) error="Need trophy, soul fragment and hardwood";
            return p;
        }
        public bool FieldGripPoint(Hunter h,Wilderness w,out Vector3 point)
        {
            point=Vector3.Zero;
            if(FieldPrompt(h,w,out int code,out int i)==null)return false;
            switch(code)
            {
                case 1: case 8: point=w.ConsolePoint(i,code==8);break;
                case 9: point=w.StationPoint(i);break;
                case 2:
                    point=(i==2?w.Train(clock):w.EventPoint(i))+
                        (i==0 || i==2?V(0,1.3f,-.85f):Up*(i==4?1.27f:i==6?1.2f:.65f));break;
                case 3: point=w.Moon(i)+Up*.56f;break;
                case 4: point=resin+Up*1.25f;break;
                case 5: point=w.Cap(w.CaveAt(h.p))+Up*.3f;break;
                case 6: point=w.Train(clock)+Up*1.65f;break;
                case 7: point=h.p.Z>w.EventPoint(4).Z+2 && (claimed&16)==0?
                    w.EventPoint(4)-Up*16+V(0,.85f,3.2f):w.EventPoint(4)-Up*16+Up*1.2f;break;
                default:return false;
            }
            return true;
        }
        public string FieldPrompt(Hunter h,Wilderness w,out int code,out int index)
        {
            code=0; index=0;
            if(h.Riding || h.climbing)return null;
            if(h.onTrain){code=6;return clock<490?"Dismount / Loot unlocks on departure":"Loot mail car and dismount";}
            if(h.inCrypt)
            {
                code=7;
                if(h.p.Z> w.EventPoint(4).Z+2 && (claimed&16)==0) return "Open the reliquary";
                return (claimed&16)!=0?"Leave crypt":"Leave crypt   /   Walk north to the chest";
            }
            bool close(Vector3 center,float radius,float width=.32f,float height=.32f)
            {
                if(Vector3.DistanceSquared(center,h.p)>16)return false;
                float score=AimBox(h,center,V(width,height,width),radius,.48f);
                if(score>=999)return false;
                foreach(var b in structures)
                    if(b.hp>0 && b.site>Field.CacheId(0) && Vector3.DistanceSquared(b.p,h.p)<36 && PartHit(h,b)<score)return false;
                return true;
            }
            if(Night)
            {
                for(int i=0;i<Field.Events.Length;i++)
                {
                    if(!Happening(i) || i==5 && clock<366 || !close((i==2?w.Train(clock):w.EventPoint(i))+Up*(i==1 || i==5?.55f:1.14f),3.1f,i==2?1.35f:.79f,i==1 || i==5?.61f:1.18f))continue;
                    index=i; code=2;
                    if(i==6)
                    {
                        var offer=MarketOffer(h);
                        return offer==I.None?"Black market / Bring a trophy":"Trade "+Catalog.Name(offer)+" for lockwork";
                    }
                    return i switch {2=>"Board the midnight train",4=>"Descend below the bell",3=>"Answer the camper",_=>"Search / "+Field.Events[i]};
                }
                if(resinTree!=0 && !Gone(resinTree) && close(resin+Up*1.25f,2.6f,.42f,.64f)){code=4;return "Collect black resin";}
                if(w.Below(h.p))
                {
                    var cave=w.CaveAt(h.p);
                    if(cave.id!=0 && !Gone(cave.id-5000000) && close(w.Cap(cave)+Up*.29f,2.6f))
                    {code=5;index=cave.id-5000000;return "Gather ghost mushrooms";}
                }
            }
            int site=w.CompoundAt(h.p.X,h.p.Z,6);
            if(site<0)return null;
            index=site;
            if(Night && !h.gatheredFlowers.Contains(site) && close(w.Moon(site)+Up*.42f,2.4f,.29f,.37f))
            {code=3;return "Pick moonflowers";}
            int kind=Wilderness.KindAt(site);
            if(kind>=Field.Fletcher)
            {
                if(h.p.Z>w.Stops[site].Z+1.74f || Abs(h.p.X-w.Stops[site].X)>2.94f ||
                   !close(w.StationPoint(site),2.8f,.66f,.46f))return null;
                code=9;
                float ready=FinishTime(site);
                if(ready>elapsed)return Field.Places[kind]+" / "+(int)Ceiling(ready-elapsed)+" s";
                if(ready>0)return kind==Field.Forge?"Take lockwork":"Take 6 arrows and 3 bolts";
                return kind==Field.Forge?"Forge lockwork / 2 iron, 1 coal, 3 scrap":"Fletch quiver / 4 sticks, 2 fiber";
            }
            if(h.suppliedSites.Contains(site))return null;
            bool reach(bool clue)
            {
                var p=w.ConsolePoint(site,clue);
                return close(p,2.35f,.54f,.42f) && Wilderness.Plan(site).OpenLine(h.Eye-w.Stops[site],p-w.Stops[site]);
            }
            bool unlocked=h.restoredSites.Contains(site);
            var entry=Expedition.All[Wilderness.KindAt(site)];
            if(!unlocked && reach(true)){code=8;return "Read   /   "+entry.document;}
            if(reach(false)){code=1;return unlocked?entry.action:"Locked   /   Check "+entry.first;}
            return null;
        }
    }
    public partial class Simulation
    {
        float fieldCheck;
        void FieldTick(float dt)
        {
            SurveyTick(dt);
            if(s.nightDay!=s.day)
            {
                s.nightDay=s.day; s.claimed=s.announced=s.resinTree=0;
                foreach(var cave in land.Sites) if(cave.kind==Node.Cave)s.spent.Remove(cave.id-5000000);
            }
            foreach(var h in s.players)
            {
                if(h.staminaUntil>s.elapsed && h.Alive)h.energy=Min(100,h.energy+12*dt);
                if(h.fieldDay!=s.day)
                {
                    if(h.Alive && h.online)h.survived|=h.confronted;
                    h.confronted=0; h.fieldDay=s.day;
                    h.suppliedSites.Clear();h.gatheredFlowers.Clear();
                }
                if(!h.Alive)h.confronted=0;
                if((h.onTrain && !s.Happening(2)) || (h.inCrypt && !s.Night)) ReturnFromTrip(h);
            }
            if(!s.Night || (fieldCheck-=dt)>0)return;
            fieldCheck=.45f;
            for(int i=0;i<Field.Events.Length;i++)
            {
                if(!s.Happening(i) || i==5 && s.clock<366 || (s.announced&(1<<i))!=0)continue;
                s.announced|=1<<i;
                var p=land.EventPoint(i);
                var cue=i switch {1=>Sfx.gun,2=>Sfx.creak,3=>Sfx.mimic,4=>Sfx.chime,5=>Sfx.thunder,_=>Sfx.rustle};
                s.Sound(cue,p);
                foreach(var h in s.players)
                    if(h.online && h.Alive && (i==1 || i==3 || i==4 || i==2))
                    {
                        if(D(h.p,p)>90) s.Sound(cue,h.Eye+Safe(p-h.p)*39,h.id);
                        if(h.discoveries.Contains(Field.Host[i]))
                            h.Say((i==3?"Help! Over here!":Field.Events[i])+" / "+Field.Places[Field.Host[i]]+" / M - Field log",5);
                    }
            }
            foreach(var h in s.players)
            {
                if(!h.online || !h.Alive) continue;
                foreach(var t in s.tracks)
                    if(t.species>=K.Hollow && D(t.p,h.p)<2 && Abs(t.p.Y-h.p.Y)<2 && (h.tracked&(1<<(int)t.species))==0)
                    { h.tracked|=1<<(int)t.species; h.Say("Tracks recorded / Check the journal"); }
                foreach(var a in s.animals)
                    if(a.Monster && a.hp>0 && D(a.p,h.p)<14 && (a.charging || a.alert>0 || a.windup>0))
                        h.confronted|=1<<(int)a.kind;
            }
            if(s.resinTree==0 || s.Gone(s.resinTree))
                foreach(var a in s.animals)
                    if(a.Monster && a.hp>0)
                        foreach(var tree in land.Near(a.p,9))
                            if(tree.Tree && !s.Gone(tree.id) && D(tree.pos,a.p)<9 && !s.Gone(tree.id^0x40000000))
                            {s.resinTree=tree.id;s.resin=tree.pos;return;}
        }
        void ReturnFromTrip(Hunter h)
        {
            h.p=h.inCrypt ? land.EventPoint(4)+Vector3.UnitX*2 : h.trainExit;
            h.p.Y=Ground(h.p); h.onTrain=h.inCrypt=false;h.fall=0;
        }
        void ExcursionMove(Hunter h,Controls c,float dt)
        {
            h.fall=0;
            if(h.onTrain)
            {
                var p=land.Train(s.clock);
                h.p=p+Up*1.12f;
                var exit=land.Ground(p-Vector3.UnitZ*2.1f);
                if(exit.Y>.4f && Abs(exit.Y-p.Y)<1.3f) h.trainExit=exit;
                return;
            }
            var basePt=land.EventPoint(4)-Up*16;
            var q=h.p+(Dir(c.yaw)*c.forward+Dir(c.yaw+PI/2)*c.side)*dt*3.4f-basePt;
            h.p=basePt+V(Clip(q.X,-2.5f,2.5f),0,Clip(q.Z,-3.5f,3.5f));
        }
        bool FieldUse(Hunter h)
        {
            if(s.FieldPrompt(h,land,out int code,out int i)==null)return false;
            if(code==1 || code==8){WorkSite(h,i,code==8);return true;}
            if(code==3){ h.gatheredFlowers.Add(i); Grant(h,I.Moonflower,2);return true; }
            if(code==9)
            {
                bool forge=Wilderness.KindAt(i)==Field.Forge;
                h.discoveries.Add(i);
                float ready=s.FinishTime(i);
                if(ready>s.elapsed){h.Say("Still working");return true;}
                if(ready>0)
                {
                    if(forge){s.workOrders.Remove(i);Grant(h,I.Lockwork,1);}
                    else {s.workOrders.Remove(i);Grant(h,I.Arrow,6);Grant(h,I.Bolt,3);}
                    s.Sound(Sfx.pick,land.StationPoint(i));return true;
                }
                var price=forge?Field.ForgeCost:Field.FletcherCost;
                if(!s.creative && !h.bag.Pay(price)){h.Say("Need "+Catalog.Cost(price));return true;}
                s.workOrders[i]=s.elapsed+(forge?42:18);
                s.Sound(forge?Sfx.hiss:Sfx.creak,land.StationPoint(i));
                h.Say(forge?"Forge lit / 42 seconds":"Fletching / 18 seconds");
                return true;
            }
            if(code==4){s.spent[s.resinTree^0x40000000]=0;s.resinTree=0;Grant(h,I.Resin,2);return true;}
            if(code==5){s.spent[i]=0;Grant(h,I.Ghostcap,2);return true;}
            if(code==6)
            {
                ReturnFromTrip(h);
                if(s.clock>=490 && s.Happening(2)){s.claimed|=4; Grant(h,I.Ore,3);Grant(h,I.Silver,2);Grant(h,I.Scrap,2);}
                return true;
            }
            if(code==7)
            {
                if(h.p.Z>land.EventPoint(4).Z+2 && (s.claimed&16)==0)
                {s.claimed|=16;Grant(h,I.Relic,1);Grant(h,I.Crystal,1);}
                else ReturnFromTrip(h);
                return true;
            }
            switch(i)
            {
                case 0: Grant(h,I.Scrap,4);Grant(h,I.Cloth,2);Grant(h,I.Wrap,1);break;
                case 1: Grant(h,I.Hide,1);Grant(h,I.Arrow,4);Grant(h,I.Wrap,1);break;
                case 2: h.trainExit=h.p; h.onTrain=true; h.flying=h.freeFlight=false; return true;
                case 3:
                    if(EarlyThreatActive || (Hash(s.day,3,s.seed)&1)==0){Grant(h,I.Tonic,3);Grant(h,I.Film,4);}
                    else { AddAnimal(K.Mimic,land.Ground(h.p+Dir(h.yaw)*3));h.Say("That wasn't a camper."); }
                    break;
                case 4: h.inCrypt=true;h.flying=h.freeFlight=false;h.p=land.EventPoint(4)-Up*16-Vector3.UnitZ*2;return true;
                case 5: Grant(h,I.StarMetal,1);break;
                case 6:
                    I offer=Run.MarketOffer(h);
                    if(offer==I.None){h.Say("Bring one monster trophy");return true;}
                    h.bag[offer]--;Grant(h,I.Lockwork,1);break;
            }
            s.claimed|=1<<i;
            return true;
        }
        void MakeTrophy(Hunter h,K kind,int rotation)
        {
            if(kind<K.Hollow || kind>K.Hidebehind || kind==K.Longman)return;
            if(!s.creative && (s.hunted&(1<<(int)kind))==0){h.Say("Hunt this creature first");return;}
            var p=s.TrophyPreview(h,land,kind,rotation,out var error);
            if(error!=""){h.Say(error);return;}
            if(!h.bag.Pay(s.PlacementCost(p)))return;
            s.structures.Add(p);
            s.mounted|=1<<(int)kind;
            s.Sound(Sfx.build,p.p);
            h.Say("Trophy built / "+Field.Count(s.mounted)+" of 16 species",4);
        }
        void Photograph(Hunter h)
        {
            if(h.cool>0 || h.bag[I.Camera]<1)return;
            if(h.bag[I.Film]<1){h.Say("Out of film");return;}
            var lens=h.vr?h.p+h.hand:h.Eye;
            var direction=h.vr?Dir(h.aimYaw,h.aimPitch):Dir(h.yaw,h.pitch);
            h.bag[I.Film]--; h.cool=.65f;s.Sound(Sfx.latch,lens);
            float best=.977f; Beast subject=null;
            foreach(var a in s.animals)
            {
                if(!a.Monster || a.hp<=0 || a.kind==K.Hollow && a.raise<.1f)continue;
                var point=a.p+Up*(a.Lift+a.Height*.7f);
                float dot=Vector3.Dot(direction,Safe(point-lens));
                if(dot>best && Vector3.Distance(point,lens)<70 && Visible(lens,point)){subject=a;best=dot;}
            }
            if(subject==null)h.Say("No clear subject / "+h.bag[I.Film]+" frames left");
            else {h.photographed|=1<<(int)subject.kind;h.Say("Photo recorded / "+h.bag[I.Film]+" frames left");}
        }
    }
}

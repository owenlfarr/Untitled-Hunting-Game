using System;
using System.Numerics;
using static Ridge.M;
using static System.MathF;
namespace Ridge
{
    public static class Field
    {
        public static readonly string[] Places={"Ranger station","Hunting lodge","Frozen expedition","Observatory","Old mine","Railway","Sunken village","Flooded church","Cathedral","Old cemetery","Ruined settlement","Fletchers Hall","Cinder Forge"};
        public const int Fletcher=11, Forge=12;
        public static int RegionFor(int i)=>i==Fletcher?0:i==Forge?2:Math.Min(4,i/2);
        public static int CacheId(int i)=>-8000000-i;
        public static readonly int[] ForgeCost={(int)I.Iron,2,(int)I.Coal,1,(int)I.Scrap,3};
        public static readonly int[] FletcherCost={(int)I.Stick,4,(int)I.Fiber,2};
        public static readonly I[] Finds={I.Herb,I.Hardwood,I.Obsidian,I.Crystal,I.Coal,I.Silver,I.Reed,I.Venom,I.Relic,I.Artifact,I.Relic};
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
        Vector3[] stops;
        public Vector3[] Stops
        {
            get
            {
                if(stops!=null)return stops;
                stops=new Vector3[Field.Places.Length];
                for(int i=0;i<stops.Length;i++)
                {
                    int region=Field.RegionFor(i);
                    var center=Almanac.Anchor(region,seed);
                    float best=float.MaxValue;
                    for(int j=0;j<140;j++)
                    {
                        var q=center+Dir(i*2.6f+j*2.4f)*(44+j*.72f);
                        if(Almanac.Region(q,seed)!=region)continue;
                        float bank=Shore(q.X,q.Z);
                        if(bank<4 || Shore(q.X,q.Z-7)<2 || Shore(q.X+5,q.Z)<1)continue;
                        bool clear=true;
                        for(int k=0;k<i;k++) if(D(stops[k],q)<48) clear=false;
                        if(!clear || Sites.Exists(t=>D(t.pos,q)<14))continue;
                        float score=Slope(q.X,q.Z)*60+(region==3 ? bank*.28f : j*.02f);
                        if(i>=Field.Fletcher)
                            for(int edge=-1;edge<=1;edge+=2)
                                score+=Abs(Y(q.X+edge*3,q.Z-2)-Y(q.X,q.Z))*25+Abs(Y(q.X+edge*3,q.Z+2)-Y(q.X,q.Z))*25;
                        if(i==5 && score<best)
                            for(int dx=0;dx<=56;dx+=7)
                                score+=Slope(q.X+dx,q.Z-7)*8+(Shore(q.X+dx,q.Z-7)<3?40:0);
                        if(score>=best)continue;
                        best=score;
                        stops[i]=Point(q.X,q.Z);
                        if(score<2)break;
                    }
                    if(best==float.MaxValue) stops[i]=Ground(center+Dir(i*2.6f)*52);
                }
                return stops;
            }
        }
        Vector3[] events,flowers;
        public Vector3 EventPoint(int i)
        {
            if(events==null)events=Array.ConvertAll(Field.Host,j=>Ground(Stops[j]-Vector3.UnitZ*7));
            return events[i];
        }
        public Vector3 Train(float clock)
        {
            var p=EventPoint(2);
            float u=Sat((clock-490)/32);
            return Ground(p+Vector3.UnitX*(Ease(u)*52));
        }
        public Vector3 Moon(int i)
        {
            if(flowers==null)flowers=Array.ConvertAll(Stops,p=>Ground(p+Vector3.UnitX*5));
            return flowers[i];
        }
        public Vector3 SupplyPoint(int i)
        {
            // Keep the front of the observatory and the tunnel tracks accessible.
            var p=Stops[i]+(i==3?V(0,0,-1.18f):i==2?V(0,0,.58f):i==6?V(-2,0,2):V(0,0,.94f));
            return Ground(p);
        }
        public Vector3 StationPoint(int i)=>Stops[i]+V(0,1.03f,.42f);
        public bool FieldWall(Vector3 p)
        {
            for(int i=0;i<Stops.Length;i++)
            {
                var d=p-Stops[i];
                float x=Abs(d.X),z=d.Z;
                if(x>4 || z>5 || z< -3 || d.Y< -2 || d.Y>3.4f)continue;
                bool House(float side,float depth,float width)=>
                    Abs(side)<width+.32f && depth>=-2.28f && depth<2.34f &&
                    (depth>1.64f || Abs(side)>width-.38f);
                if(i>=Field.Fletcher) return House(x,z,3) || x<1.25f && z>.35f && z<1.7f ||
                    x>2.1f && x<3.2f && z>-.8f && z<2.1f || x>1.04f && x<3.2f && z> -2.28f && z< -1.75f;
                if(i==0 || i==1 || i==7 || i==8) return House(x,z,3);
                if(i==6) return House(d.X+2,z-2,1.5f) || House(d.X-2,z-1,1.5f);
                if(i==3) return x*x+(z-2)*(z-2)<6.25f;
                if(i==4 || i==5) return x<2.26f && z>-.32f && (z>3.6f || x>1.4f);
                if(i==2) return x<2.4f && z> -2.2f && z<2.28f && (x>1.92f || z>1.64f);
            }
            return false;
        }
        public Vector3 Cap(Spot cave)=>Chamber(cave,0,10);
    }
    public partial class Hunter
    {
        public int woundedSpecies, photographed, tracked, survived, confronted, fieldDay, searched, picked;
        public float staminaUntil;
        public bool onTrain,inCrypt;
        public Vector3 trainExit;
    }
    public partial class Run
    {
        public int hunted, mounted, nightDay, claimed, announced;
        public float forgeReady, arrowsReady;
        public float FinishTime(int i)=>i==Field.Forge?forgeReady:arrowsReady;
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
                case 1: point=w.StationPoint(i);break;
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
                    if(b.hp>0 && Vector3.DistanceSquared(b.p,h.p)<36 && PartHit(h,b)<score)return false;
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
            for(int i=0;i<w.Stops.Length;i++)
            {
                index=i;
                if(Night && (h.picked&(1<<i))==0 && close(w.Moon(i)+Up*.42f,2.4f,.29f,.37f)){code=3;return "Pick moonflowers";}
                if(i>=Field.Fletcher && h.p.Z<w.Stops[i].Z+1.74f && Abs(h.p.X-w.Stops[i].X)<2.94f && close(w.StationPoint(i),2.8f,.66f,.46f))
                {
                    code=1;
                    float ready=FinishTime(i);
                    if(ready>elapsed)return Field.Places[i]+" / "+(int)Ceiling(ready-elapsed)+" s";
                    if(ready>0)return i==Field.Forge?"Take lockwork":"Take 6 arrows and 3 bolts";
                    return i==Field.Forge ? "Forge lockwork / 2 iron, 1 coal, 3 scrap" : "Fletch quiver / 4 sticks, 2 fiber";
                }
            }
            return null;
        }
    }
    public partial class Simulation
    {
        float fieldCheck;
        void FieldTick(float dt)
        {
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
                    h.confronted=h.searched=h.picked=0; h.fieldDay=s.day;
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
            if(code==1)
            {
                bool forge=i==Field.Forge;
                float ready=s.FinishTime(i);
                if(ready>s.elapsed){h.Say("Still working");return true;}
                if(ready>0)
                {
                    if(forge){s.forgeReady=0;Grant(h,I.Lockwork,1);}
                    else {s.arrowsReady=0;Grant(h,I.Arrow,6);Grant(h,I.Bolt,3);}
                    s.Sound(Sfx.pick,land.StationPoint(i));return true;
                }
                var price=forge?Field.ForgeCost:Field.FletcherCost;
                if(!s.creative && !h.bag.Pay(price)){h.Say("Need "+Catalog.Cost(price));return true;}
                if(forge)s.forgeReady=s.elapsed+42;else s.arrowsReady=s.elapsed+18;
                s.Sound(forge?Sfx.hiss:Sfx.creak,land.StationPoint(i));
                h.Say(forge?"Forge lit / 42 seconds":"Fletching / 18 seconds");
                return true;
            }
            if(code==3){ h.picked|=1<<i; Grant(h,I.Moonflower,2);return true; }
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

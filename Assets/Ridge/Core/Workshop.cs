using System;
using System.Numerics;
using static System.MathF;
using static Ridge.M;

namespace Ridge
{
    public partial class Piece
    {
        public int oreQueued,woodQueued,ironReady;
    }
    public partial class Hunter
    {
        public bool freeLadder;
        public Vector3 climbNormal;
    }
    public partial class Run
    {
        public bool RungContact(Hunter h,Wilderness w,Vector3 hand)
        {
            foreach(var p in structures)
            {
                if(p.kind!=B.Ladder || p.hp<=0 || D(p.p,h.p)>2.2f)continue;
                var n=Dir(p.rot*PI/2);
                var v=hand-p.p;
                float y=.15f+.3f*Round((v.Y-.15f)/.3f);
                if(y>=.14f && y<=2.26f && Abs(v.Y-y)<.16f &&
                    Abs(Vector3.Dot(v,n))<.26f && Abs(Vector3.Dot(v,Vector3.Cross(n,Up)))<.65f)return true;
            }
            foreach(var p in w.Near(h.p,5))
            {
                if(!p.HighTower)continue;
                var v=hand-p.pos+Vector3.UnitZ*2.54f;
                float y=.14f+.35f*Round((v.Y-.14f)/.35f);
                if(y>=0 && y<=p.Platform && Abs(v.Y-y)<.17f && Abs(v.Z)<.26f && Abs(v.X)<.67f)return true;
            }
            return false;
        }
        // Moving a hand across a nearby panel must not change its world target.
        public Piece FurnaceFocus(Hunter h,Wilderness w)
        {
            if(!h.vr)return Look(h,w).piece;
            Piece best=null;float distance=3.6f;
            foreach(var f in structures)
            {
                if(f.kind!=B.Furnace || f.hp<=0)continue;
                float d=Vector3.Distance(f.p,h.p);
                if(d<distance){best=f;distance=d;}
            }
            return best;
        }
        Piece LadderPreview(Hunter h,Wilderness w,int rot,out string error)
        {
            var eye=h.vr?h.p+h.hand:h.Eye;var ray=h.vr?Dir(h.aimYaw,h.aimPitch):Dir(h.yaw,h.pitch);
            float best=4.3f;
            var ladder=new Piece{kind=B.Ladder,rot=rot,hp=Catalog.Plans[(int)B.Ladder].life,p=h.p+Dir(h.yaw)*2};
            error="Aim at a solid wall";
            foreach(var wall in structures)
            {
                if(wall.kind!=B.Wall && wall.kind!=B.Window && wall.kind!=B.Frame)continue;
                var normal=Dir(wall.rot*PI/2);
                float dot=Vector3.Dot(normal,ray);
                if(Abs(dot)<.03f)continue;
                float t=Vector3.Dot(normal,wall.p-eye)/dot;
                if(t<.2f || t>=best)continue;
                var hit=eye+ray*t;
                if(Abs(Vector3.Dot(hit-wall.p,Dir((wall.rot+1)*PI/2)))>wall.Width || hit.Y<wall.p.Y-.1f || hit.Y>wall.p.Y+2.55f)continue;
                best=t;
                ladder.rot=(wall.rot+(dot>0?2:0))%4;
                ladder.p=wall.p+Dir(ladder.rot*PI/2)*.19f;
                ladder.mounted=true;
                error="";
            }
            if(error=="")
            {
                foreach(var a in structures)
                    if(a.kind==B.Ladder && D(a.p,ladder.p)<.4f && Abs(a.p.Y-ladder.p.Y)<.2f)
                        error="Ladder already installed";
                if(!h.bag.Pay(BuildCost(B.Ladder,ladder.p),false)) error="Need "+Catalog.Cost(BuildCost(B.Ladder,ladder.p));
            }
            return ladder;
        }
    }
    public partial class Simulation
    {
        void Smelt(Piece b,float dt)
        {
            // Convert single-batch furnaces from earlier DLC saves.
            if(b.open){b.ironReady=Math.Min(99,b.ironReady+1);b.open=false;}
            if(b.fuel>0)
            {
                b.fuel=Max(0,b.fuel-dt);
                if(b.fuel==0){b.ironReady=Math.Min(99,b.ironReady+1);s.Sound(Sfx.pick,b.p);}
            }
            if(b.fuel==0 && b.oreQueued>=2 && b.woodQueued>=2 && b.ironReady<99)
            {b.oreQueued-=2;b.woodQueued-=2;b.fuel=23;s.Sound(Sfx.hiss,b.p);}
        }
        void FurnaceTransfer(Hunter h,Act action,int requested)
        {
            var f=s.FurnaceFocus(h,land);
            if(f==null || f.kind!=B.Furnace || Vector3.Distance(f.p,h.p)>3.6f)return;
            int amount=requested==0?99:Math.Min(99,requested);
            if(action==Act.FurnaceOre || action==Act.FurnaceFuel)
            {
                bool ore=action==Act.FurnaceOre;
                I item=ore?I.Ore:I.Wood;
                int count=Math.Min(amount,Math.Min(h.bag[item],99-(ore?f.oreQueued:f.woodQueued)));
                if(count<=0)return;
                h.bag[item]-=count;
                if(ore)f.oreQueued+=count;else f.woodQueued+=count;
            }
            else
            {
                bool ore=action==Act.FurnaceReturnOre,wood=action==Act.FurnaceReturnFuel;
                I item=ore?I.Ore:wood?I.Wood:I.Iron;
                int count=Math.Min(amount,ore?f.oreQueued:wood?f.woodQueued:f.ironReady);
                while(count>0 && !h.bag.Fits(item,count))count--;
                if(count==0){h.Say("No space or empty slot");return;}
                h.bag.Give(item,count);
                if(ore)f.oreQueued-=count;else if(wood)f.woodQueued-=count;else f.ironReady-=count;
            }
            s.Sound(Sfx.pick,f.p);
        }
        bool TryFreeLadder(Hunter h,Controls c)
        {
            Vector3 move=Dir(c.yaw)*c.forward+Dir(c.yaw+PI/2)*c.side;
            bool grip=c.vr && ((c.fingers>>4)>0 && s.RungContact(h,land,h.p+c.hand) ||
                (c.support>>4)>0 && s.RungContact(h,land,h.p+c.off));
            foreach(var p in s.structures)
                if(p.kind==B.Ladder && p.hp>0 && h.p.Y>=p.p.Y-.3f && h.p.Y<=p.p.Y+2.72f)
                {
                    var n=Dir(p.rot*PI/2);
                    var line=p.p+n*.34f;
                    if(Abs(Vector3.Dot(h.p-line,n))<.55f && Abs(Vector3.Dot(h.p-line,Dir(p.rot*PI/2+PI/2)))<.76f &&
                       (grip || Vector3.Dot(move,n)<-.12f || h.p.Y>p.p.Y+2.12f && Vector3.Dot(move,n)>.12f))
                    {MountFree(h,line,n,p.p.Y,p.p.Y+2.4f);return true;}
                }
            foreach(var tower in land.Near(h.p,5))
                if(tower.HighTower)
                {
                    var line=tower.pos-Vector3.UnitZ*2.72f;
                    if(D(h.p,line)<.88f && (grip || !c.vr && Vector3.Dot(move,Safe(line-h.p))>-.1f || move.LengthSquared()>.06f && Vector3.Dot(move,Safe(line-h.p))>-.1f) && h.p.Y>=tower.pos.Y-.65f && h.p.Y<=tower.pos.Y+tower.Platform+.25f)
                    {MountFree(h,line,-Vector3.UnitZ,tower.pos.Y,tower.pos.Y+tower.Platform);return true;}
                }
            return false;
        }
        void MountFree(Hunter h,Vector3 line,Vector3 normal,float start,float end)
        {
            h.climbing=h.freeLadder=true;h.flying=h.freeFlight=false;h.fall=0;
            h.climbNormal=normal;h.ladder=line;h.climbBase=start;h.landing=line+Up*(end-line.Y);
        }
        void FreeClimbStep(Hunter h,Controls c,float dt,bool authority)
        {
            var n=h.climbNormal;
            var across=Vector3.Cross(n,Up);
            float min=h.climbBase,max=h.landing.Y;
            // Resolve contiguous wall sections to permit uninterrupted climbing.
            bool changed=true,found=false;
            foreach(var tower in land.Near(h.p,5))
                if(tower.HighTower && D(h.ladder,tower.pos-Vector3.UnitZ*2.72f)<.2f)
                {min=tower.pos.Y;max=min+tower.Platform;found=true;break;}
            if(!found)
            {
                min=h.p.Y;max=h.p.Y;
                while(changed)
                {
                    changed=false;
                    foreach(var p in s.structures)
                        if(p.kind==B.Ladder && D(p.p+n*.34f,h.ladder)<.22f &&
                            p.p.Y<=max+.28f && p.p.Y+2.4f>=min-.28f)
                        {
                            found=true;
                            if(p.p.Y<min){min=p.p.Y;changed=true;}
                            if(p.p.Y+2.4f>max){max=p.p.Y+2.4f;changed=true;}
                        }
                }
            }
            if(!found){h.climbing=false;h.remount=.4f;return;}
            h.climbBase=min;h.landing.Y=max;
            var move=Dir(c.yaw)*c.forward+Dir(c.yaw+PI/2)*c.side;
            float horizontal=Vector3.Dot(move,across);
            float speed=c.vr && Abs(c.climb)>.01f ? c.climb*3.5f : -Vector3.Dot(move,n)*2.85f;
            if(c.menu){speed=horizontal=0;}
            float y=Clip(h.p.Y+speed*dt,min,max);
            float x=Clip(Vector3.Dot(h.p-h.ladder,across)+horizontal*dt*1.8f,-.84f,.84f);
            var q=h.ladder+across*x;q.Y=y;
            // At landings, lateral input or pushing onto the upper deck detaches.
            bool exit=Abs(x)>.65f && Abs(horizontal)>.15f || speed>0 && y>=max-.02f || speed<0 && y<=min+.02f;
            if(exit)
            {
                for(int j=0;j<3;j++)
                {
                    var candidate=q+(j==0?across*Sign(horizontal)*.38f:j==1?-n*.75f:n*.55f);
                    float floor=Ground(candidate);
                    if(Abs(floor-y)>.36f)continue;
                    candidate.Y=floor;
                    if(!Clear(candidate))continue;
                    h.p=candidate;h.climbing=false;h.remount=.55f;h.fall=0;return;
                }
                if(y<=min+.02f && speed<0){h.climbing=false;h.remount=.55f;}
            }
            if(authority && (int)(y*3)!=(int)(h.p.Y*3))s.Sound(Sfx.step,h.p,actor:h);
            h.p=q;h.fall=0;
        }
    }
    public partial class Game
    {
        int furnaceDrag=-1;
        void FurnaceMenu()
        {
            var f=S.FurnaceFocus(Self,session.Land);
            if(f==null || f.kind!=B.Furnace){page=Page.Play;return;}
            Panel("Furnace");
            if(page!=Page.Furnace){furnaceDrag=-1;return;}
            if(vr)
            {
                for(int j=0;j<3;j++)
                {
                    int x=212+302*j;
                    if(k.click && Hover(x,258,248,176)) furnaceDrag=3+j;
                    if(j<2 && k.click && Hover(x,447,248,73)) furnaceDrag=j;
                }
                if(furnaceDrag>=0 && (k.attackUp || !k.held))
                {
                    int j=furnaceDrag%3, x=212+302*j;
                    if(furnaceDrag<3 && Hover(x,258,248,176))
                        Send(j==0?Act.FurnaceOre:Act.FurnaceFuel,0);
                    else if(furnaceDrag>=3 && Hover(212,447,852,128))
                        Send(j==0?Act.FurnaceReturnOre:j==1?Act.FurnaceReturnFuel:Act.FurnaceTake,0);
                    furnaceDrag=-1;
                }
            }
            Text("Feeds itself until ore, fuel or output space runs out.",212,156,20,Ghost);
            void Slot(I item,int count,string heading,int x,Act add,Act take)
            {
                Text(heading,x,221,22,Amber);
                Rect(x,258,248,176,0x27352d);
                Icon((int)item,x+77,269,94);
                Text(Catalog.Name(item),x+124,369,22,Paper,255,true);
                Text(count+" / 99",x+124,402,20,Sea,255,true);
                if(vr)
                {
                    Rect(x,447,248,128,0x35483c);
                    if(add!=Act.None)
                    {
                        Icon((int)item,x+12,455,66);
                        Text("Pack: "+Self.bag[item],x+86,477,19);
                        Text("Grab and drop above",x+12,539,17,Ghost);
                    }
                    else Text("Drop into pack here",x+12,493,19);
                    return;
                }
                if(add!=Act.None)
                {
                    Text("Backpack: "+Self.bag[item],x,447,19);
                    if(Button("ADD 2",x,480,115,40,false,18))Send(add,2);
                    if(Button("ADD ALL",x+122,480,126,40,true,18))Send(add,0);
                }
                if(Button(add==Act.None?"COLLECT ALL":"TAKE BACK",x,531,248,43,false,20))Send(take,0);
            }
            Slot(I.Ore,f.oreQueued,"ORE INPUT",212,Act.FurnaceOre,Act.FurnaceReturnOre);
            Slot(I.Wood,f.woodQueued,"TIMBER FUEL",514,Act.FurnaceFuel,Act.FurnaceReturnFuel);
            Slot(I.Iron,f.ironReady,"IRON OUTPUT",816,Act.None,Act.FurnaceTake);
            if(vr && furnaceDrag>=0 && k.held)
                Icon((int)(furnaceDrag%3==0?I.Ore:furnaceDrag%3==1?I.Wood:I.Iron),k.mx-26,k.my-26,52);
            Text(f.fuel>0?"SMELTING  /  "+(int)Ceiling(f.fuel)+"s remaining":f.ironReady==99?"OUTPUT FULL":"Waiting for 2 ore and 2 timber",212,597,20,Amber);
            Rect(212,627,852,9,0x445248);
            if(f.fuel>0)Rect(212,627,852*Sat(1-f.fuel/23),9,Amber);
        }
    }
}

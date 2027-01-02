using System;
using System.Numerics;
using static System.MathF;
using static Ridge.M;
using static Ridge.Geo;
namespace Ridge
{
    public sealed partial class View
    {
        Hunter surveyor;
        static Geo EncounterProp(int e)
        {
            var g=new Geo();
            const int iron=0x292528, oak=0x77472c, gold=0xd09946;
            if(e==0 || e==2)
            {
                g.Box(Up*.78f,4,.38f,2,oak);
                for(int j=-1;j<=1;j+=2)
                {
                    for(int k=-1;k<=1;k+=2)
                    {
                        var p=V(j*1.37f,.51f,k);
                        g.Tube(p,p+V(0,0,k*.19f),.52f,.52f,iron,10);
                        g.Tube(p,p+V(0,0,k*.21f),.21f,.21f,gold,8);
                    }
                    g.Box(V(j*1.8f,1.56f,0),.17f,1.3f,2,oak);
                }
                if(e==0)g.Ball(Up*1.65f,2,1.13f,1.12f,0xbaab88,8);
                else
                {
                    g.Tube(V(1.7f,1.64f,0),V(5.3f,1.64f,0),.84f,.84f,iron,10);
                    g.Tube(V(4,2,0),V(4,3.42f,0),.23f,.4f,iron);
                    g.Box(V(5.32f,1.8f,0),.19f,.49f,.49f,0xffdb82);
                    g.Box(V(2.2f,2.91f,0),2,.25f,2.4f,oak);
                    for(int j=-1;j<=1;j+=2)g.Box(V(2,2,j),.16f,1.8f,.16f,oak);
                }
            }
            if(e==1 || e==3 || e==6)
            {
                bool dead=e==1;
                var feet=V(0,.18f,0);var head=dead?V(0,.22f,1.6f):Up*1.72f;
                g.Tube(feet,head,.4f,.23f,e==6?iron:0x735033);
                g.Ball(head,.24f,.29f,.23f,0xbb885e);
                g.Tube(head+Up*.17f,head+Up*.27f,.42f,.32f,iron);
                g.Box(V(.6f,.55f,0),.23f,.38f,.23f,0xffb042);
                if(e==6)g.Box(V(0,.65f,-.65f),2,1.4f,.54f,oak);
            }
            if(e==4)
            {
                for(int i=-1;i<=1;i+=2)g.Box(V(i,1.2f,0),.23f,3,.23f,oak);
                g.Box(Up*2.72f,2.6f,.25f,.31f,oak);
                g.Tube(Up*1.42f,Up*2.62f,.73f,.28f,gold,9);
                g.Ball(Up*1.27f,.14f,.25f,.14f,iron);
            }
            if(e==5)
            {
                g.Ball(Up*.29f,1.15f,.97f,1.14f,iron,7,5,.22f);
                for(int j=0;j<7;j++)g.Tube(Up*.21f,Dir(j*2.4f)*1.3f+Up*.53f,.17f,.03f,0xff6129);
            }
            return g;
        }
        static Geo Crypt()
        {
            var g=new Geo();
            for(int j=-1;j<=1;j+=2)
            {
                g.Box(V(0,1.65f+j*1.78f,0),6.6f,.26f,8.6f,0x473b32);
                g.Box(V(j*3.15f,1.6f,0),.3f,4,8.5f,0x554646);
                g.Box(V(0,1.6f,j*4.15f),6.4f,4,.3f,0x594a44);
                for(int i=-2;i<=2;i++)
                    g.Tube(V(j*2.8f,0,i*1.8f),V(j*2.8f,3.4f,i*1.8f),.24f,.2f,0x756351);
            }
            g.Box(V(0,.46f,3.52f),1.8f,.93f,.66f,0xad783c);
            return g;
        }
        static Geo BranchLine()
        {
            var g=new Geo();
            for(int x=-18;x<=18;x++)
                g.Box(V(x,.045f,0),.28f,.1f,2.65f,0x614836);
            for(int j=-1;j<=1;j+=2)
            {
                g.Box(V(0,.13f,j*.97f),37,.12f,.11f,0x7c7975);
                g.Box(V(j*18,.38f,0),.26f,.63f,2.6f,0x9e4a26);
            }
            return g;
        }
        Geo Rails(Vector3 end)
        {
            var g=new Geo();
            Vector3 Ground(int dx)=>land.Ground(end+Vector3.UnitX*dx)-end;
            var p=Ground(-5);
            for(int i=-4;i<=59;i++)
            {
                var q=Ground(i);
                g.Box(q+Up*.05f,.29f,.15f,2.6f,0x624734);
                for(int j=-1;j<=1;j+=2)
                {
                    var off=V(0,.15f,j*.98f);
                    g.Tube(p+off,q+off,.089f,.089f,0x716969,5);
                }
                p=q;
            }
            return g;
        }
        bool FieldScene()
        {
            if(title)return false;
            var crypt=land.EventPoint(4)-Up*16;
            if(D(eye,crypt)<5 && Abs(eye.Y-crypt.Y)<5)
            {
                Put(Get("crypt",Crypt),crypt);
                for(int j=-1;j<=1;j+=2)Blob(crypt+V(j*2,1.7f,2),0xffad41,.15f,.32f,.15f,5);
                return true;
            }
            for(int i=0;i<land.Stops.Length;i++)
            {
                var p=land.Stops[i];
                float distance=D(p,eye);
                if(distance>(mobile?190:320))continue;
                int kind=Wilderness.KindAt(i);
                Put(Get("outpost"+kind,()=>MonumentPlan.For(kind).g),p);
                if(kind>=Field.Fletcher && D(p,eye)<36)
                {
                    float done=state.FinishTime(i);
                    var port=land.StationPoint(i);
                    Blob(port,done==0?Art.Brass:done>state.elapsed?0xf56827:0x75efbc,.103f,.069f,.078f,6);
                    if(done>state.elapsed)
                    {
                        float pulse=.5f+.5f*Sin(time*7);
                        if(kind==Field.Forge)
                            Blob(port+V(0,.21f,.44f),0xff7124,.38f,.112f+.14f*pulse,.18f,7);
                        else Rod(port+V(-.47f,.04f,.22f),port+V(.46f,.16f+.15f*pulse,.22f),.036f,Art.Bone);
                    }
                    else if(done>0)
                        Put(tool(kind==Field.Forge?I.Lockwork:I.Bolt),port+V(.45f,.12f,.16f));
                }
                if(kind==5)
                {
                    if(i==5)
                    {
                        var end=land.EventPoint(2);
                        Put(Get("rail"+land.seed,()=>Rails(end)),end);
                    }
                    else Put(Get("branch-line",BranchLine),land.Entrance(i));
                }
                if(distance>55)continue;
                bool ready=surveyor.restoredSites.Contains(i), spent=surveyor.suppliedSites.Contains(i);
                var point=land.ConsolePoint(i,!ready);
                if(kind<Field.Fletcher && !spent)
                {
                    float pulse=.067f+.015f*Sin(time*3);
                    Blob(point+Up*(ready?.17f:.45f),ready?0x71ebd4:0xffbf57,pulse,pulse,pulse,5);
                }
                if(state.Night && !surveyor.gatheredFlowers.Contains(i))
                {
                    var flower=land.Moon(i);
                    Rod(flower,flower+Up*.56f,.034f,0x729a49);
                    for(int j=0;j<5;j++)Blob(flower+Up*.56f+Dir(j*Turn/5)*.13f,0xcbe6fc,.11f,.074f,.12f,5);
                }
            }
            if(!state.Night)return false;
            if(state.Happening(5) && state.clock<366)
            {
                float t=366-state.clock;
                var tip=land.EventPoint(5)+V(t*13,t*t*4,-t*9);
                Rod(tip,tip+V(9,6*t,-7),.34f,0xff9437);
                Blob(tip,0xffefad,.9f,.9f,.9f,7);
            }
            if(state.resinTree!=0 && D(eye,state.resin)<40)
                for(int j=0;j<5;j++)Blob(state.resin+Up*(1+j*.13f),0xad5925,.48f,.075f,.47f,5);
            var cave=land.CaveAt(eye);
            if(cave.id!=0 && land.Below(eye) && !state.Gone(cave.id-5000000))
            {
                var p=land.Cap(cave);
                for(int j=0;j<4;j++)
                {
                    var basePt=p+Dir(j*2.4f)*.35f;
                    Rod(basePt,basePt+Up*.32f,.04f,Art.Bone);
                    Blob(basePt+Up*.35f,0x69edc7,.22f,.11f,.19f,5);
                }
            }
            for(int i=0;i<Field.Events.Length;i++)
            {
                if(!state.Happening(i) || i==5 && state.clock<366)continue;
                var p=i==2?land.Train(state.clock):land.EventPoint(i);
                if(D(p,eye)>160)continue;
                int k=i;
                Put(Get("nightProp"+i,()=>EncounterProp(k)),p);
                Blob(p+Up*2.9f,0xffbf55,.1f,.1f,.1f,5);
            }
            return false;
        }
    }
}

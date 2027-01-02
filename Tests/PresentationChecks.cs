using System.Numerics;
using static Ridge.M;

namespace Ridge
{
    public static partial class Checks
    {
        static void FrontierChecks()
        {
            var sim = new Simulation(new Run {seed=7524});
            var h = sim.Join("Hunter");
            var world = sim.s;
            var use = new Controls { action=Act.Use };
            foreach(var item in new[]{I.Crossbow,I.Single,I.Lever,I.TrailRifle,I.Shotgun,I.Rifle})
            {
                h.held=item;
                h.bag[item]=1;
                h.bag[Belt.Ammo(item)]=8;
                h.cool=h.reload=0;
                h.vr=true;
                Belt.Change(h,-Belt.Loaded(h));
                int load=Belt.Transfer(h);
                sim.Do(h,new Controls{vr=true,action=Act.Reload,arg=(int)item});
                Expect(load>0 && Belt.Loaded(h)==load && Belt.Count(h)==8-load,"tracked reload / "+Catalog.Name(item));
                h.cool=0;
                sim.Do(h,new Controls{vr=true,action=Act.Attack,hand=V(.23f,1.36f,.48f)});
                Expect(Belt.Loaded(h)==load-1 && (item!=I.Crossbow || world.arrows.Count==1),"tracked shot / "+Catalog.Name(item));
                h.vr=false;
                h.cool=0;
                sim.Do(h,new Controls{action=Act.Reload});
                Expect(h.reload>1 && Belt.Count(h)==8-load,"timed PC reload / "+Catalog.Name(item));
            }
            h.cool=h.reload=0;
            h.held=I.Axe;
            var door=new Piece{p=h.p+V(0,0,1.17f),kind=B.Door,hp=100};
            world.structures.Add(door);
            h.pitch=0;h.yaw=System.MathF.PI;
            sim.Do(h,use);
            Expect(!door.open,"a door behind the camera stays shut");
            h.yaw=0;
            sim.Do(h,use);
            Expect(door.open,"crosshair opens a visible door");
            world.structures.Remove(door);
            var bench=new Piece{p=h.p+Vector3.UnitX*1.5f,kind=B.Bench,hp=100};
            world.structures.Add(bench);
            var recipe=System.Array.FindIndex(Catalog.Recipes,r=>r.item==I.Single);
            var price=Catalog.Recipes[recipe].cost;
            for(int n=0;n<price.Length;n+=2)h.bag[(I)price[n]]=price[n+1];
            h.bag[I.Single]=0;
            var craft=new Controls{action=Act.Craft,arg=recipe};
            world.day=3;
            sim.Do(h,craft);
            Expect(h.bag[I.Single]==0 && h.bag[I.Lockwork]==1,"host refuses an early gun without consuming lockwork");
            world.day=4;
            sim.Do(h,craft);
            Expect(h.bag[I.Single]==1 && h.bag[I.Lockwork]==0,"first firearm unlocks on day four");
            world.structures.Remove(bench);
            foreach(var kind in new[]{B.FishPot,B.Loop})
            {
                var trap=new Piece{p=h.p+Vector3.UnitZ*1.35f,kind=kind,hp=100};
                world.structures.Add(trap);
                h.pitch=sim.inputs[h.id].pitch=-.76f;
                h.bag[I.Berry]=1;
                var catchItem=kind==B.FishPot?I.Fish:I.Meat;
                int count=h.bag[catchItem];
                sim.Do(h,use);
                Expect(h.bag[I.Berry]==0 && trap.fuel>=145 && !trap.open,"baited "+kind+" waits for a catch");
                trap.fuel=.01f;
                sim.Tick(.025f);
                Expect(trap.open,"finished "+kind+" shows a catch");
                sim.Do(h,use);
                sim.Do(h,use);
                Expect(!trap.open && trap.fuel==0 && h.bag[catchItem]==count+1,"one catch per bait / "+kind);
                world.structures.Remove(trap);
            }
            var cabin=sim.land.Point(13,25);
            h.p=cabin+V(-1.28f,0,3.21f);
            h.pitch=-.55f;h.yaw=System.MathF.PI;
            sim.Do(h,use);
            Expect(world.Look(h,sim.land).piece==null,"a cabin wall blocks its supply chest");
            h.yaw=0;
            foreach(int i in new[]{Field.Fletcher,Field.Forge})
            {
                bool forge=i==Field.Forge;
                h.vr=forge;
                h.p=sim.land.Stops[i]-Vector3.UnitZ;
                h.hand=V(0,1.08f,.65f);
                h.pitch=-.4f;h.aimYaw=0;h.aimPitch=-.2f;
                I result=forge?I.Lockwork:I.Bolt;
                int start=h.bag[result];
                var cost=forge?Field.ForgeCost:Field.FletcherCost;
                for(int j=0;j<cost.Length;j+=2)h.bag[(I)cost[j]]=cost[j+1];
                var request=new Controls {action=Act.Use,vr=forge,hand=h.hand};
                sim.Do(h,request);
                sim.Do(h,request);
                Expect(world.FinishTime(i)>world.elapsed && h.bag[result]==start && h.bag[(I)cost[0]]==0,Field.Places[i]+" starts a paid shared batch");
                world.elapsed=world.FinishTime(i)+.1f;
                sim.Do(h,request);
                Expect(world.FinishTime(i)==0 && h.bag[result]==start+(forge?1:3),Field.Places[i]+" delivers the finished batch");
            }
        }
        static void PresentationChecks()
        {
            FrontierChecks();
            var sim = new Simulation(new Run { seed=3823 });
            var h = sim.Join("Loader");
            h.held = I.Rifle;
            h.vr = true;
            h.rounds = 2;
            h.bag[I.Round] = 4;
            h.bag[I.Shell] = 2;
            Expect(Belt.Transfer(h)==3 && Belt.Count(h)-Belt.Transfer(h)==1,
                "partial magazine preview leaves spare ammo on the belt");
            var belt = new Belt();
            var socket = V(.15f,1.3f,.49f);
            Keys Grip(bool held, bool down, Vector3 p, bool tracked = true)
            {
                var k = new Keys { vr=true, eye=Up*1.65f, other=p };
                belt.Move(h,k,socket,false,false,tracked,held,down);
                return k;
            }
            var pouch = Belt.Pouch(Up*1.65f,0,false,false);
            var mirrored = Belt.Pouch(Up*1.65f,0,true,true);
            Expect(pouch.X < 0 && mirrored.X == -pouch.X && mirrored.Y > pouch.Y,
                "seated belt raised on the non-dominant side");
            Expect(!Grip(true,true,socket).reload && Grip(true,true,pouch).ammo &&
                !Grip(false,false,pouch).ammo && !Grip(true,false,socket).reload && h.bag[I.Round] == 4,
                "grip at port cannot refill and cancelled reload preserves ammo");
            Grip(true,true,pouch);
            Expect(!Grip(true,false,socket,false).reload && !Grip(true,false,socket).ammo,
                "tracking loss cancels held magazine");
            Grip(true,true,pouch);
            Expect(Grip(true,false,socket).reload && !Grip(true,false,socket).reload,
                "one trigger per magazine insertion");
            void Load(I gun) => sim.Do(h,new Controls { vr=true, action=Act.Reload,arg=(int)gun });
            Load(I.Rifle);
            Expect(h.rounds==5 && h.bag[I.Round]==1 && h.reload==0,"partial rifle refill uses exact rounds");
            h.cool = 0;
            h.held = I.Shotgun;
            h.shells = 0;
            Load(I.Rifle);
            Expect(h.shells==0 && h.bag[I.Shell]==2, "stale magazine after weapon swap ignored");
            Load(I.Shotgun);
            Load(I.Shotgun);
            Expect(h.shells==1 && h.bag[I.Shell]==1, "load one shell per insertion");
            h.cool = 0;
            Load(I.Shotgun);
            h.cool = 0;
            Load(I.Shotgun);
            Expect(h.shells==2 && h.bag[I.Shell]==0 && !Grip(true,true,pouch).ammo, "full tube and empty belt");
            h.vr = false;
            h.shells = 0;
            h.bag[I.Shell]=2;
            sim.Do(h,new Controls {action=Act.Reload});
            Expect(h.reload>1 && h.shells==0,"PC keeps its timed reload");
            h.reload=0;
            h.held=I.Axe;
            h.actionTime=.4f;
            var wind=View.PcPose(h,.095f,out _);
            var hit=View.PcPose(h,.211f,out _);
            var rest=View.PcPose(h,.44f,out _);
            Expect(wind.Translation.Y > hit.Translation.Y+.21f && hit.Translation.Z > rest.Translation.Z+.18f &&
                wind.M32 > hit.M32+.6f,"PC axe winds up then strikes forward and recovers between snapshots");
            h.held=I.Rifle;
            h.aiming=true;
            var fire=View.PcPose(h,.04f,out _);
            var steady=View.PcPose(h,.42f,out var brace);
            Expect(fire.M32 > steady.M32+.12f && fire.Translation.Z < steady.Translation.Z-.065f &&
                brace.Z > steady.Translation.Z+.25f,"remote rifle kick and support grip");
            h.reload=1.1f;
            View.PcPose(h,0,out var mag);
            Expect(mag.Y < brace.Y-.3f,"PC support hand fetches magazine during reload");
            h.held=I.Bow;
            h.bowDraw=1;
            var bow=View.PcPose(h,.42f,out var stringHand);
            Expect(bow.Translation.Z > stringHand.Z+.48f, "fully drawn bowstring follows PC support hand");
        }
    }
}

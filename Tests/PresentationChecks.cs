using System.Numerics;
using static Ridge.M;

namespace Ridge
{
    public static partial class Checks
    {
        static void PresentationChecks()
        {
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

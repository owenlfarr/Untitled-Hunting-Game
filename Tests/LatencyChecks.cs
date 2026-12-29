using System.Collections.Concurrent;
using System.IO;
using System.Reflection;
using static Ridge.M;
namespace Ridge
{
    public static partial class Checks
    {
        // Inject world frames into the same queue the link reader uses. No sleeps
        // or socket timing are needed to exercise a late or reordered snapshot.
        public static void LatencyChecks(string root)
        {
            using var guest=new Session(Path.Combine(root,"delayed-input")){Remote=true};
            var sim=new Simulation(7524);
            var hostPlayer=sim.Join("Hemlock");
            var incoming=(ConcurrentQueue<Frame>)typeof(Session).GetField("incoming",BindingFlags.Instance | BindingFlags.NonPublic).GetValue(guest);
            void Deliver(float at)
            {
                sim.s.elapsed=at;
                incoming.Enqueue(new Frame { id=hostPlayer.id,run=sim.s.SnapshotCopy() });
            }
            Deliver(0);
            guest.Update(.005f,new Controls());
            var start=guest.Me.p;
            var go=new Controls{forward=1};
            guest.Update(.005f,go);
            Expect(go.seq>1 && guest.Me.p.Z>start.Z,"guest starts moving immediately between send intervals");
            var stop=new Controls();
            var moving=guest.Me.p;
            guest.Update(.005f,stop);
            Expect(stop.seq>go.seq && guest.Me.p==moving,"guest stop is sent without waiting for the next pose");
            var jump=new Controls{action=Act.Jump,vr=true,aimY=1.1f,aimP=.3f,eye=Up*1.6f};
            guest.Update(.01f,jump);
            Expect(guest.Me.p.Y>start.Y && guest.Me.aimYaw==jump.aimY && guest.Me.aimPitch==jump.aimP,
                "local jump and controller aim update before host acknowledgement");
            for(int n=0;n<14;n++) guest.Update(.015f,new Controls());
            float predictedY=guest.Me.p.Y;
            hostPlayer.ack=stop.seq;
            hostPlayer.p=moving;
            Deliver(.3f);
            guest.Update(.01f,new Controls());
            Expect(guest.Me.p.Y>=predictedY && guest.Me.fall>0,"delayed pre-jump acknowledgement cannot cancel predicted ascent");
            hostPlayer.hp=91;
            Deliver(.5f);
            hostPlayer.hp=99;
            Deliver(.4f);
            guest.Update(.01f,new Controls());
            Expect(guest.Me.hp==91 && guest.State.elapsed==.5f,"late snapshots cannot override newer authoritative damage");
            hostPlayer.p+=Dir(0)*20;
            Deliver(.65f);
            guest.Update(.01f,new Controls());
            Expect(D(hostPlayer.p,guest.Me.p)<.01f,"large host corrections still take authority");
        }
    }
}

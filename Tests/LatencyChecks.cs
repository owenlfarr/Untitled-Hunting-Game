using System.Collections.Concurrent;
using System.IO;
using System.Numerics;
using System;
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
            AudioChecks(root);
            MotionChecks(root);
        }

        static void AudioChecks(string root)
        {
            using var host = new Session(Path.Combine(root,"audio-host"));
            host.Start("Oak",false,false,7524);
            var state = host.State;
            var other = host.sim.Join("Ash");
            state.Sound(Sfx.gun,host.Me.Eye);
            host.Update(0,null);
            using var guest = new Session(Path.Combine(root,"audio-guest")) { Remote=true };
            var inbound = (ConcurrentQueue<Frame>)typeof(Session).GetField("incoming",BindingFlags.Instance | BindingFlags.NonPublic).GetValue(guest);
            inbound.Enqueue(new Frame { id=other.id,run=state.SnapshotCopy(),cues=new System.Collections.Generic.List<Cue>() });
            guest.Update(0,null);
            Expect(!guest.TakeSound(out _),"late join skips pre-existing gunshots");
            state.Sound(Sfx.step,host.Me.p);
            state.Sound(Sfx.axe,other.p);
            state.Sound(Sfx.gun,other.Eye);
            state.Sound(Sfx.thunder,host.Me.p,host.id);
            state.Sound(Sfx.thunder,other.p,other.id);
            host.Update(0,null);
            var batch = Codec.Decode<Frame>(Codec.Encode(new Frame { cues=state.sounds.GetRange(1,5) }));
            Expect(batch.Valid(),"serialized party sound batch passes validation");
            // A newer snapshot may overtake queued events. Play all five
            // events only for their intended listeners, even after expiry.
            var newer = state.SnapshotCopy();
            newer.sounds.Clear();
            newer.elapsed+=2;
            inbound.Enqueue(new Frame {run=newer});
            inbound.Enqueue(batch);
            inbound.Enqueue(batch);
            guest.Update(0,null);
            Expect(host.TakeSound(out var first) && first.sound==Sfx.gun,"host retains first shot");
            foreach(var kind in new[]{Sfx.step,Sfx.axe,Sfx.gun,Sfx.thunder})
            {
                bool both = host.TakeSound(out var a) && a.sound==kind &&
                    guest.TakeSound(out var b) && b.sound==kind &&
                    (kind==Sfx.thunder ? a.listener==host.id && b.listener==other.id : a.id==b.id && a.p==b.p && a.Pitch==b.Pitch);
                Expect(both,"host and guest ordered sound "+kind);
            }
            Expect(!guest.TakeSound(out _) && !host.TakeSound(out _),"no duplicate cues or stacked weather");
            var far=host.Me.Eye+Dir(0)*60;
            Expect(first.Volume(far)>0 && new Cue{sound=Sfx.step,p=host.Me.Eye}.Volume(far)==0,"gunshots carry farther than footsteps");
            batch.cues[0].listener=5;
            Expect(!batch.Valid(),"reject invalid sound listener");
            host.Checkpoint();
            using var resumed = new Session(host.root);
            resumed.Start("Oak",false,true);
            resumed.Update(0,null);
            Expect(!resumed.TakeSound(out _),"resuming a checkpoint does not replay audio");
        }

        static void MotionChecks(string root)
        {
            var sim = new Simulation(7524);
            var h = sim.Join("Ash");
            var hut = sim.land.Sites.Find(x=>x.kind==Node.Cabin);
            h.p = hut.pos + V(.94f,0,-2.9f);
            var move = new Controls { forward=1 };
            for (int i=0;i<32;i++) sim.Locomotion(h,move,.025f,true,out _);
            Expect(h.p.Z>hut.pos.Z && Math.Abs(h.p.X-hut.pos.X-.94f)<.001f &&
                Math.Abs(h.p.Y-hut.pos.Y-.07f)<.001f && h.fall==0,
                "walk through the visible side of a cabin opening onto level boards");
            h.p = hut.pos+V(1.5f,.07f,-1.92f);
            sim.Slide(h,V(0,0,-.65f));
            Expect(!Wilderness.Blocks(hut,h.p) && h.p.Z>=hut.pos.Z-1.94f,
                "client correction cannot cross a cabin wall");
            var pad = sim.land.Sites.Find(x=>x.Hut && sim.land.Shore(x.pos.X,x.pos.Z)>10);
            Expect(sim.land.Y(pad.pos.X+2,pad.pos.Z+2)==pad.pos.Y &&
                   sim.land.Y(pad.pos.X-2,pad.pos.Z-2)==pad.pos.Y,
                "terrain stays beneath the full cabin floor");
            var deck = new Piece { kind=B.Floor,p=sim.land.Point(0,0)+Up*.14f,hp=100 };
            sim.s.structures.Add(deck);
            h.p=sim.land.Point(0,-2);
            for(int i=0;i<22;i++) sim.Locomotion(h,move,.014f,false,out _);
            Expect(h.p.Z> -1.4f && Math.Abs(h.p.Y-deck.p.Y-.19f)<.001f && h.fall==0,
                "guest steps onto a built floor without bouncing");
            sim.s.structures.Clear();

            using var game = new Game(Path.Combine(root,"render-cadence"));
            var client = game.session;
            client.Remote = true;
            game.page = Page.Play;
            var inbox = (ConcurrentQueue<Frame>)typeof(Session).GetField("incoming",
                BindingFlags.Instance|BindingFlags.NonPublic).GetValue(client);
            h.p=sim.land.Point(0,0);
            var tree = sim.land.TileAt(0,0).Find(x=>x.id==-4);
            sim.s.elapsed=2;
            sim.s.spent[tree.id]=0;
            sim.s.timber.Add(new Timber { tree=tree,at=1 });
            void Packet() => inbox.Enqueue(new Frame { id=h.id,run=sim.s.SnapshotCopy() });
            Packet();
            var attack = new Controls { action=Act.Attack };
            client.Update(.01f,attack);
            float start=client.DisplayAction(client.Me,out _);
            Expect(start>0 && client.Me.actionTime==0 && client.State.elapsed==2,
                "client sees an immediate cosmetic swing without changing the world");
            Matrix4x4 axe=default,fall=default;
            game.view.draw=(geo,m,mode)=>{
                if (mode==0 && game.view.art.TryGetValue("gearAxe",out var tool) && tool==geo) axe=m;
                if (Vector3.DistanceSquared(m.Translation,tree.pos)<.00001f) fall=m;
            };
            game.Prepare(); game.Paint();
            bool smooth=axe!=default && fall!=default;
            for(int i=0;i<6;i++)
            {
                var oldAxe=axe;
                var oldTree=fall;
                client.Update(.013f,new Controls());
                game.Prepare(); game.Paint();
                smooth &= oldAxe!=axe && oldTree!=fall;
            }
            Expect(smooth && client.State.elapsed==2,"axe and timber transforms advance every render without packets");
            float prior=client.DisplayAction(client.Me,out _);
            h.ack=attack.seq;
            h.actionTime=.4f;
            sim.s.elapsed+=.05f;
            Packet();
            client.Update(.013f,new Controls());
            Expect(client.DisplayAction(client.Me,out _)<prior && client.Me.actionTime==.4f,
                "late confirmation does not restart an axe swing");
        }
    }
}

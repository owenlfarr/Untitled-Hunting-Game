using System.Numerics;
using System.Collections.Generic;
using static System.MathF;
using static Ridge.M;

namespace Ridge
{
    // The rendered rock and the projectile use the same release pose.
    internal static class WechugeThrow
    {
        internal static readonly Vector3 Shoulder=V(.378f,1.536f,.028f), Paw=V(.113f,-1.068f,.224f);
        internal static float Swing(float left)
        {
            float lift=Ease(Sat((1.06f-left)/.59f));
            float snap=Ease(Sat(1-left/.19f));
            return -.18f-2.52f*lift+1.21f*snap;
        }
        internal static Vector3 Release(Beast a) => Vector3.Transform(Paw,
            TR(Shoulder,0,Swing(0))*TR(a.p,a.yaw,0,0,Catalog.Size(a.kind)));
    }
    public class Shard
    {
        internal Shard Copy() => (Shard)MemberwiseClone();
        public Vector3 p, velocity;
        public bool ice;
        public float life = 3;
    }
    public partial class Run
    {
        public List<Shard> shards = new List<Shard>();
    }
    public partial class Simulation
    {
        // Lock the aim when the hand rises. A sidestep or solid cover can save a hunter.
        bool Throw(Beast a, Hunter target, float d, float dt)
        {
            bool ice = a.kind == K.Wechuge;
            var from = ice ? WechugeThrow.Release(a) : a.p + Up * (a.Height * .86f) + Dir(a.yaw + 1) * .49f;
            if (a.windup <= 0)
            {
                if (a.recovery > 0 || d < 4 || d > (ice ? 22 : 16) || !Visible(from, target.Eye)) return false;
                a.aim = target.p + Up * (.98f - target.lift * .5f);
                a.windup = ice ? 1.06f : .78f;
                s.Sound(ice ? Sfx.fracture : Sfx.whistle, a.p,voiceKind:a.kind);
            }
            a.windup -= dt;
            if (a.windup <= 0)
            {
                float duration = Max(.35f, Vector3.Distance(a.aim, from) / (ice ? 15 : 18));
                var v = (a.aim - from) / duration + Up * (4.9f * duration);
                s.shards.Add(new Shard { p = from, velocity = v, ice = ice });
                s.Sound(Sfx.thud, from);
                a.recovery = ice ? 6.2f : 4.4f;
            }
            return true;
        }
        void MoveShards(float dt)
        {
            for (int i = s.shards.Count - 1; i >= 0; i--)
            {
                var rock = s.shards[i];
                var delta = (rock.velocity - Up * (4.9f * dt)) * dt;
                rock.velocity -= Up * (9.8f * dt);
                rock.life -= dt;
                int steps = (int)Ceiling(delta.Length() / .12f);
                for (int j = 0; j < steps && rock.life > 0; j++)
                {
                    rock.p += delta / steps;
                    if (Impact(rock.p))
                    {
                        rock.life = 0;
                        break;
                    }
                    foreach (var h in s.players)
                    {
                        float y = rock.p.Y - h.p.Y;
                        if (!h.online || !h.Alive || y < -.08f || y > 1.91f - h.lift || D(h.p, rock.p) > .47f) continue;
                        h.damageYaw = Angle(-rock.velocity);
                        h.Hurt(rock.ice ? 34 : 17, rock.ice ? "Wechuge" : "Whistler");
                        // The heavy stone deals physical damage only.
                        rock.life = 0;
                        break;
                    }
                }
                if (rock.life <= 0)
                {
                    s.Sound(rock.ice ? Sfx.fracture : Sfx.impact, rock.p);
                    s.shards.RemoveAt(i);
                }
            }
        }
        void Swoop(Beast a, float d, float dt, ref float goal, out float speed, out bool attack)
        {
            // Bank around the party, dive through a clear approach, then climb out.
            float phase = a.age % 9;
            bool diving = phase >= 4 && phase < 7;
            float dive=Ease(Sat((phase-3.92f)/.78f))*Ease(Sat((7.88f-phase)/.88f));
            float desired=Mix(4.55f+Sin(a.age*1.8f)*.56f,.22f,dive);
            if (diving && !a.startled && d < 36) LocalCue(Sfx.wings, VoiceAt(a),voiceKind:a.kind);
            a.startled = diving;
            float side=a.id%2==0?1:-1;
            if (phase >= 7) goal += side*Mix(1.35f,2.74f,Sin((phase-7)*PI*.5f));
            else if (!diving && d<17) goal+=side*1.35f*Ease(Sat((4-phase)/.65f));
            foreach (var b in s.structures)
            {
                float roof = b.Top(a.p) - a.p.Y;
                if (roof > 0 && roof <= a.air + .1f) desired = Max(desired, roof + .1f);
            }
            a.air+=Clip(desired-a.air,-dt*8.9f,dt*7.9f);
            speed=Mix(6.4f,11.8f,dive);
            attack = diving && a.air < 1.35f;
        }
    }
}

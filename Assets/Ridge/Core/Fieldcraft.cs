using System.Collections.Generic;
using System.Numerics;
using static System.MathF;
using static Ridge.M;

namespace Ridge
{
    // Sample in rod space so locomotion and snap turns cannot wind the reel.
    internal sealed class RodMotion
    {
        float wind, angle, peak;
        bool winding, casting, sent;
        public void Reset() { winding=casting=sent=false; wind=0; }
        public bool Sample(bool line, bool bite, bool trigger, bool grip, float pitch, Vector3 reel)
        {
            if (!line)
            {
                wind=0; winding=false;
                if (!trigger) { casting=sent=false; return false; }
                if (!casting) { casting=true; peak=pitch; }
                peak=Max(peak,pitch);
                if (sent || peak-pitch<.38f || pitch>.46f) return false;
                return sent=true;
            }
            if (casting) Reset();
            if (!bite || sent || !grip || reel.LengthSquared()>.31f*.31f ||
                reel.Y*reel.Y+reel.Z*reel.Z<.0016f)
            { winding=false; return false; }
            float next=Atan2(reel.Y,reel.Z);
            float delta=Delta(angle,next);
            if (winding && Abs(delta)<1.35f) wind+=delta;
            winding=true;
            angle=next;
            if (Abs(wind)<Turn*.8f) return false;
            return sent=true;
        }
    }
    public class Shaft
    {
        internal Shaft Copy() => (Shaft)MemberwiseClone();
        public Vector3 tip, velocity;
        public float damage, remaining, stuck;
        public int owner;
    }
    public class Timber
    {
        public Spot tree;
        public float yaw, at;
    }
    public partial class Run
    {
        public List<Shaft> arrows = new List<Shaft>();
        public List<Timber> timber = new List<Timber>();
    }

    public partial class Simulation
    {
        void Flight(float dt)
        {
            for (int i = s.arrows.Count - 1; i >= 0; i--)
            {
                var a = s.arrows[i];
                if (a.stuck > 0)
                {
                    if ((a.stuck -= dt) <= 0) s.arrows.RemoveAt(i);
                    continue;
                }
                var delta = (a.velocity - Up * (4.9f * dt)) * dt;
                a.velocity -= Up * (9.8f * dt);
                int steps = (int)Ceiling(delta.Length() / .12f);
                for (int j = 0; j < steps; j++)
                {
                    a.tip += delta / steps;
                    a.remaining -= delta.Length() / steps;
                    if (a.remaining <= 0 || Impact(a.tip))
                    {
                        a.stuck = 5;
                        s.Sound(Sfx.thud, a.tip);
                        break;
                    }
                    foreach (var beast in s.animals)
                    {
                        if (beast.hp <= 0) continue;
                        float height = beast.Height;
                        var center = beast.p + Up * (beast.Lift + height * .74f);
                        if (Vector3.Distance(a.tip, center) > Clip(height * .49f, .29f, .84f) + .08f) continue;
                        Damage(beast, a.damage,s.Find(a.owner));
                        s.Find(a.owner)?.Say(beast.hp <= 0 ? beast.Monster ? "The woods fall silent" : "Game down" : "Hit", 1.3f);
                        a.stuck = .2f;
                        break;
                    }
                    if (a.stuck > 0) break;
                }
            }
        }
        bool Impact(Vector3 point)
        {
            if (land.RockAt(point)) return true;
            foreach (var b in s.structures)
                if (b.InsideSlab(point) || b.Blocks(point, .015f) && !(b.kind == B.Window && point.Y > b.p.Y + 1 && point.Y < b.p.Y + 2.15f))
                    return true;
            if (land.Below(point)) return false;
            foreach (var z in land.Near(point, 4))
                if ((z.Site || !s.Gone(z.id)) && Wilderness.Blocks(z, point) &&
                    point.Y < z.pos.Y + (z.Tree ? 9 : z.kind == Node.Rock ? .56f : 2.6f))
                    return true;
            return false;
        }
        void Fish(Hunter h, Controls input)
        {
            h.cool = .35f;
            if (h.bite > 0)
            {
                if (s.elapsed < h.bite) h.Say("Too soon / Cast again");
                else if (D(h.p, h.bobber) <= 10 && s.elapsed < h.bite + (input.vr ? 5f : 2.8f))
                {
                    Grant(h, I.Fish, 2);
                    Grant(h, I.Scales, 3);
                    if(s.Night && R()<.28f) Grant(h,I.Nightfish,1);
                    else if(Almanac.Region(h.bobber,s.seed)==3) Grant(h,I.Marshfish,1);
                    else h.Say("Trout / 2 portions and 3 scales");
                    s.Sound(Sfx.splash, h.bobber);
                }
                h.bite = 0;
                return;
            }
            for (float d = 1; d <= 8; d += .25f)
            {
                var p = h.p + Dir(input.vr ? input.aimY : h.yaw) * d;
                if (land.Shore(p.X, p.Z) > -.45f) continue;
                p.Y = .04f;
                if (!Visible(h.Eye, p)) break;
                h.bobber = p;
                h.bite = s.elapsed + 3 + 6 * R();
                h.actionTime = .4f;
                s.Sound(Sfx.splash, p);
                return;
            }
            h.Say("Face nearby open water");
        }
    }
}

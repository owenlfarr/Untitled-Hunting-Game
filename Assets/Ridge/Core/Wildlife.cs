using System;
using System.Numerics;
using System.Linq;
using static System.MathF;
using static Ridge.M;
namespace Ridge
{
    public partial class Simulation
    {
        public Beast AddAnimal(K kind, Vector3 p, float yaw = 0)
        {
            var a = new Beast { id = s.serial++, kind = kind, p = p, home = p, yaw = yaw, hp = Catalog.HP(kind), think = 3 + R() * 7, urge = 12 + R() * 18 };
            s.animals.Add(a);
            return a;
        }
        void Wild(Vector3 center)
        {
            float r = R();
            var p = land.Ground(center + Dir(R() * Turn) * (18 + R() * 49));
            if (p.Y < .28f || !Clear(p))
                return;
            var kind = r < .29f ? K.Buck : r < .4f ? K.Elk : r < .51f ? K.Turkey : r < .65f ? K.Rabbit : r < .72f ? K.Squirrel : r < .79f ? K.Fox : r < .85f ? K.Coyote : r < .9f ? K.Boar : r < .955f ? K.Bear : K.Wolf;
            AddAnimal(kind, p, R() * Turn);
            if (kind == K.Wolf && Clear(p + Vector3.UnitX * 2))
                AddAnimal(kind, land.Ground(p + Vector3.UnitX * 2), R() * Turn);
        }
        void Director(float dt)
        {
            if ((s.spawn -= dt) <= 0)
            {
                s.spawn = 9;
                s.animals.RemoveAll(a => !s.players.Any(m => m.online && D(m.p, a.p) < 115));
                foreach (var m in s.players)
                    if (m.Alive && m.online)
                    {
                        if (s.animals.Count(a => !a.Monster && D(a.p, m.p) < 70) < 14)
                            for (int j = 0; j < 3; j++)
                                Wild(m.p);
                        if (s.day > 4 && s.Night && s.clock > 510 && !s.animals.Any(x => x.Monster))
                            foreach (var a in land.Near(m.p, 16))
                                if (a.kind == Node.Cave && !s.animals.Any(b => b.kind == K.Burrower && D(a.pos, b.p) < 42) && R() < .38f)
                                    AddAnimal(K.Burrower, a.pos);
                    }
            }
            if (s.Night && (s.omen -= dt) <= 0)
            {
                s.omen = 12 + R() * 21;
                var listener = s.players.Find(a => a.online && a.Alive);
                if (listener != null)
                {
                    var cue = R();
                    var source = listener.p + Dir(listener.yaw + 2 + R() * 2) * (3 + 12 * R());
                    s.Sound(cue < .22f ? Sfx.rustle : cue < .41f ? Sfx.whistle : cue < .58f ? Sfx.rasp : cue < .72f ? Sfx.chime : cue < .88f ? Sfx.howl : Sfx.breath, source);
                    if (cue < .18f)
                        s.silence = 4;
                }
            }
            if (s.clock >= 360 && s.clock < 361 && s.nextEvent > 11)
                s.nextEvent = 9;
            if ((s.nextEvent -= dt) > 0)
                return;
            var party = s.players.Where(h => h.online && h.Alive).ToArray();
            if (party.Length == 0)
                return;
            var h = party[(int)(R() * party.Length) % party.Length];
            if (!s.Night)
            {
                if (s.clock > 307)
                {
                    s.nextEvent = 360 - s.clock + 10;
                    return;
                }
                s.nextEvent = 55 + R() * 85;
                if (s.day > 1 && R() < .12f)
                    s.Sound(Sfx.twig, h.p + Dir(h.yaw + PI) * 7);
                return;
            }
            float level = Sat((s.day - 1) / 38f);
            bool first = s.encounters == 0;
            // One shared budget for the whole party. Early sounds have no physical attacker.
            float grace = Max(65, 155 - 12 * (s.day - 1));
            if (s.clock < 360 + grace)
            {
                s.nextEvent = 360 + grace - s.clock + R() * 24;
                return;
            }
            int cap = s.day <= 4 ? 1 : s.day <= 12 ? 2 : 3;
            s.nextEvent = (130 + R() * 55) * (1 - .5f * level);
            if (s.animals.Count(a => a.Monster) >= cap) return;
            float r = R();
            K k = first ? K.Watcher : s.encounters == 1 ? K.Hollow : s.encounters == 2 ? K.Whistler :
                s.encounters == 3 ? K.Mimic : r < .25f ? K.Hollow : r < .5f ? K.Longman : r < .8f ? K.Mimic : K.Burrower;
            for (int attempt = 0; attempt < 32; attempt++)
            {
                var p = land.Ground(h.p + Dir(h.yaw + (R() - .5f) * (attempt < 12 ? 1.4f : Turn)) *
                    ((first ? 35 : 25) + R() * 9));
                if (p.Y < .08f || !Clear(p) || party.Any(m => D(m.p, p) < (first ? 34 : 24))) continue;
                var a = AddAnimal(k, p, Angle(h.p - p) + (k == K.Hollow ? 1.28f : 0));
                s.encounters++;
                s.Sound(k == K.Mimic ? Sfx.mimic : k == K.Whistler ? Sfx.whistle : k == K.Longman ? Sfx.chime : Sfx.rustle, p);
                s.visitors++;
                if (first)
                {
                    a.urge = 8;
                    a.think = 12;
                }
                return;
            }
        }
        bool Visible(Vector3 origin, Vector3 target)
        {
            var diff = target - origin;
            var dir = Safe(diff);
            float len = diff.Length();
            for (float t = .5f; t < len - .3f; t += .46f)
            {
                var point = origin + dir * t;
                if (land.Y(point.X, point.Z) > point.Y)
                    return false;
                foreach (var wall in s.structures)
                    if (wall.kind != B.Window && wall.Blocks(point, .18f))
                        return false;
                foreach (var z in land.Near(point, 3.1f))
                {
                    if (!z.Site && s.Gone(z.id))
                        continue;
                    if (Wilderness.Blocks(z, point) && point.Y < z.pos.Y + (z.Tree ? 9 : z.kind == Node.Rock ? .56f : 2.6f))
                        return false;
                }
            }
            return true;
        }
        void Think(Beast a, float dt)
        {
            if (a.hp <= 0)
                return;
            a.age += dt;
            a.think -= dt;
            a.cool -= dt;
            a.hurt -= dt;
            a.alert -= dt;
            Hunter target = null;
            float d = 130;
            bool seen = false, lit = false, focused = false, scoped = false;
            foreach (var h in s.players)
                if (h.Alive && h.online)
                {
                    float r = D(a.p, h.p);
                    if (r < d)
                    {
                        d = r;
                        target = h;
                    }
                    float dot = Vector3.Dot(Dir(h.yaw), Safe(V(a.p.X - h.p.X, 0, a.p.Z - h.p.Z)));
                    if (a.kind == K.Hollow && a.raise == 0 && r < 79)
                    {
                        var look = Safe(a.p + Up * 1.13f - h.Eye);
                        float align = Vector3.Dot(Dir(h.yaw, h.pitch), look);
                        if (align > (h.aiming ? .989f : .97f) && Visible(h.Eye, a.p + Up * 1.13f))
                        {
                            focused = true;
                            scoped |= h.aiming;
                        }
                    }
                    if (r < 46 && dot > .74f)
                        seen = true;
                    if (r < 21 && dot > .89f && (h.light || h.held == I.Torch))
                        lit = true;
                }
            if (target == null || d > 95)
                return;
            Vector3 diff = target.p - a.p;
            float face = Angle(diff), goal = a.yaw;
            float velocity = 0;
            a.grazing = false;
            if (!a.Monster)
            {
                bool pack = a.kind == K.Wolf;
                bool beast = pack || a.kind == K.Boar || a.kind == K.Bear || a.kind == K.Coyote;
                float scent = Max(0, Vector3.Dot(Dir(s.wind), Safe(-diff)));
                float radius = target.noise > 3 ? 49 : target.noise > 0 ? 16 : (target.lift > .2f ? 3.4f : 6.1f) + scent * 6;
                if (s.Wet)
                    radius *= .8f;
                if (d < radius && a.age > 2)
                    a.alert = 4;
                bool wasCharging = a.charging;
                a.charging = beast && (pack && d < (s.Night ? 22 : 10) || d < 4 || a.hp < Catalog.HP(a.kind) && d < 14 || s.Night && d < 7);
                if (a.charging)
                {
                    goal = face;
                    if (!wasCharging)
                        s.Sound(pack ? Sfx.howl : Sfx.roar, a.p);
                    if (pack && d > 4)
                        goal += (a.id % 2 == 0 ? 1 : -1) * .44f;
                    velocity = pack ? (d < 7 ? 7.35f : 5.51f) : a.kind == K.Boar ? 6.48f : 4.18f;
                }
                else if (a.alert > 0)
                {
                    goal = face + PI + .3f * Sin(a.age);
                    velocity = 5.4f;
                }
                else
                {
                    if (a.think <= 0)
                    {
                        a.think = 4 + R() * 9;
                        a.yaw += R() * 4 - 2;
                        a.speed = R() < .41f ? 0 : .85f;
                        if (land.Shore(a.p.X, a.p.Z) < 12 && R() < .44f)
                            a.yaw = Angle(V(land.Creek(a.p.Z) - a.p.X, 0, 0));
                        if (R() < .18f)
                            s.Sound(a.kind == K.Coyote ? Sfx.howl : Sfx.chirp, a.p);
                    }
                    goal = a.yaw;
                    velocity = a.speed;
                    a.grazing = velocity == 0 || land.Shore(a.p.X, a.p.Z) < 1.1f;
                }
            }
            else
            {
                goal = face;
                bool rage = a.age > a.urge + Max(2, 16 - s.day) || a.alert > 0 || d < 4;
                float pace = Min(5.62f, 3.56f + s.day * .065f);
                if (a.think <= 0)
                {
                    a.think = 8 + R() * 16;
                    s.Sound(a.kind == K.Whistler ? Sfx.whistle : a.kind == K.Mimic ? Sfx.mimic : a.kind == K.Burrower ? Sfx.twig : Sfx.breath, a.p);
                }
                switch (a.kind)
                {
                    case K.Hollow:
                        // The decoy has no automatic stand-up timer. Hold the stare,
                        // then turn the skull before unfolding and launching.
                        if (a.reveal <= 0 && a.raise <= 0)
                        {
                            a.grazing = a.gaze < .33f;
                            goal = face + 1.28f;
                            rage = false;
                            a.gaze = Max(0, a.gaze + dt * (scoped ? 3.2f : focused ? 1 : -1.2f));
                            if (a.gaze >= 2.05f || a.alert > 0 || d < 3.8f)
                            {
                                a.reveal = .001f;
                                s.Sound(Sfx.fracture, a.p);
                                s.silence = 4;
                            }
                            else if (a.age > 85)
                            {
                                goal = face + PI;
                                velocity = 4;
                            }
                        }
                        else
                        {
                            float prior = a.reveal;
                            a.reveal += dt;
                            if (prior < .58f && a.reveal >= .58f)
                                s.Sound(Sfx.scream, a.p);
                            a.raise = Max(a.raise, Sat((a.reveal - .55f) * 1.09f));
                            rage = a.raise >= 1 && a.reveal > 1.83f;
                            if (rage)
                            {
                                float phase = (a.reveal - 1.83f) % 7.4f;
                                velocity = phase < 2.75f ? 8.95f + Min(2, s.day * .052f) : phase < 5.75f ? 4.9f : 1.66f;
                                if (phase >= 5.75f && d > 3)
                                    goal += .98f;
                                if (a.reveal > 32 && d > 13 && a.alert < 0)
                                {
                                    rage = false;
                                    goal = face + PI;
                                    velocity = 6;
                                }
                            }
                        }
                        break;
                    case K.Whistler:
                        if (d < 8 || a.alert > 0)
                            a.charging = true;
                        if (d > 4)
                            goal += .63f * Sin(a.age * .89f);
                        if (a.age > 9)
                            rage = true;
                        velocity = rage ? (a.age % 6 < 2.4f ? 7.74f : pace) : d > 11 ? 1.7f : 0;
                        break;
                    case K.Watcher:
                        rage = a.alert > 0 || a.age > Max(46, 100 - s.day * 5);
                        velocity = rage ? pace * 1.82f : seen || d < 4 ? 0 : Min(.86f, a.age * .012f);
                        if (!rage && !a.startled && a.age > 38)
                            foreach (var window in s.structures)
                            {
                                if (window.kind != B.Window || D(window.p, target.p) > 4) continue;
                                var normal = Dir(window.rot * PI / 2);
                                if (Vector3.Dot(target.p - window.p, normal) > 0) normal = -normal;
                                if (Vector3.Dot(a.p - window.p, normal) <= 0) continue;
                                var outside = window.p + normal * .56f;
                                goal = Angle(outside - a.p);
                                float gap = D(outside, a.p);
                                velocity = gap < .32f ? 0 : gap < 3 ? 5 : seen ? 0 : 1.25f;
                                if (gap < .35f && seen && Abs(a.p.Y - window.p.Y) < 1.1f)
                                {
                                    a.startled = true;
                                    s.Sound(Sfx.scream, window.p);
                                    s.Sound(Sfx.impact, window.p);
                                    s.silence = 5;
                                }
                                break;
                            }
                        if (a.startled && !rage) velocity = -2;
                        break;
                    case K.Mimic:
                        bool alone = !s.players.Any(h => h != target && h.Alive && h.online && D(h.p, target.p) < 9);
                        velocity = alone || rage ? pace * 1.17f : 1.6f;
                        if (!alone && !rage)
                            goal += 1.41f;
                        rage |= alone;
                        break;
                    case K.Burrower:
                        if (D(a.p, a.home) > 17)
                        {
                            goal = Angle(a.home - a.p);
                            velocity = 2.6f;
                            rage = false;
                        }
                        else
                        {
                            rage = d < 14;
                            velocity = rage ? 4.5f : 0;
                        }
                        break;
                    case K.Longman:
                        velocity = lit ? -2.3f : pace * .93f;
                        rage = !lit;
                        break;
                }
                a.charging = a.kind == K.Hollow ? rage : rage || a.kind != K.Watcher && d < 2.3f;
                if (a.age > 110 && s.day < 4 && a.alert <= 0 && !(a.kind == K.Hollow && a.raise == 0))
                {
                    goal += PI;
                    velocity = 4;
                    a.charging = false;
                }
                if ((a.kind != K.Watcher || rage) && d < 6 && a.alert <= 0 && (target.sheltered || s.day < 3 && s.structures.Any(b => b.kind == B.Fire && b.fuel > 0 && D(target.p, b.p) < 3.6f)))
                {
                    velocity = -1.2f;
                    a.charging = false;
                }
            }
            a.yaw += Delta(a.yaw, goal) * Min(1, dt * 6.8f);
            if (d < 1.72f && Abs(diff.Y) < 2.25f && a.charging && a.cool <= 0 && !s.structures.Any(b => b.Blocks((a.p + target.p) * .5f, d * .5f) && b.kind == B.Window) && Visible(a.p + Up * .95f, target.p + Up * .97f))
            {
                a.cool = 2.2f;
                target.damageYaw = Angle(a.p - target.p);
                s.Sound(Sfx.impact, target.Eye);
                target.Hurt(a.kind == K.Longman ? 33 : a.Monster ? 21 + Min(12, s.day * .4f) : 13);
                s.Sound(a.Monster ? Sfx.rasp : Sfx.grunt, a.p);
            }
            if (d < 1.12f && a.charging)
                velocity = 0;
            var seek = land.Walk(a.p + Dir(a.yaw) * dt * velocity);
            seek.Y = Max(seek.Y, Ground(seek));
            foreach (var b in s.structures)
            {
                if (b.kind == B.Snare && D(b.p, seek) < .8f && b.hp > 0)
                {
                    Damage(a, 80);
                    b.hp = 0;
                    s.Sound(Sfx.axe, b.p);
                }
                if (b.Blocks(seek, .29f) && a.charging && a.cool <= 0)
                {
                    b.hp -= 18 + (int)Min(20, s.day * .46f);
                    a.cool = 1.52f;
                    s.Sound(Sfx.build, b.p);
                    if (b.kind == B.Spikes)
                        Damage(a, 29);
                }
            }
            if (velocity == 0)
                return;
            if ((!a.Monster && seek.Y < .1f) || !Clear(seek))
            {
                a.yaw += 1.56f;
                seek = land.Walk(a.p + Dir(a.yaw) * dt * velocity);
                if (!Clear(seek) || !a.Monster && seek.Y < .1f)
                    return;
            }
            a.p = seek;
            float old = a.gait;
            a.gait += dt * Abs(velocity) * 2.69f;
            if ((int)(old / 6) != (int)(a.gait / 6))
            {
                if (a.Monster && d < 13 && a.kind != K.Longman)
                    s.Sound(Sfx.step, a.p);
                if (d < 38 && s.tracks.Count < 100)
                    s.tracks.Add(new Trail { p = a.p, yaw = a.yaw, blood = a.hp < Catalog.HP(a.kind) });
            }
        }
    }
}

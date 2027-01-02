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
            if (kind==K.Mothman || kind==K.Tempest) a.air=4.5f;
            if (a.Monster) a.hp *= (s.day==1 ? .75f : s.day==2 ? .86f : Min(1.75f,.92f+.057f*(s.day-3))) +
                .12f*Max(0,s.players.Count(h=>h.online)-1);
            s.animals.Add(a);
            return a;
        }
        void Den(Vector3 nest, float yaw = 0)
        {
            int region = Almanac.Region(nest,s.seed);
            if (EarlyThreatActive || s.animals.Count(a => a.Monster && D(a.p,nest)<100) >= 3) return;
            AddAnimal(K.Burrower, nest, yaw).territory = region + 1;
        }
        void Wild(Vector3 center)
        {
            float r = R();
            var p = land.Ground(center + Dir(R() * Turn) * (34 + R() * 57));
            if (p.Y < .28f || !Clear(p) || s.players.Any(h=>h.online && D(h.p,p)<31))
                return;
            var kind = r < .22f ? K.Buck : r < .31f ? K.Elk : r < .41f ? K.Turkey : r < .54f ? K.Rabbit :
                r < .61f ? K.Squirrel : r < .68f ? K.Fox : r < .74f ? K.Coyote : r < .79f ? K.Boar :
                r < .83f ? K.BlackBear : r < .86f ? K.BrownBear : r < .9f ? K.Moose : r < .94f ? K.MountainLion :
                r < .96f ? K.Badger : K.Wolf;
            AddAnimal(kind, p, R() * Turn);
            if (kind == K.Wolf && Clear(p + Vector3.UnitX * 2))
                AddAnimal(kind, land.Ground(p + Vector3.UnitX * 2), R() * Turn);
        }
        // Leave the attack wind-ups audible. Nearby members of a pack share
        // one howl and their strides blend instead of stacking per frame.
        void LocalCue(Sfx sound, Vector3 source, float gap = 1.3f, float radius = 12, K voiceKind=K.Buck)
        {
            for (int i = s.sounds.Count - 1; i >= 0; --i)
            {
                var recent = s.sounds[i];
                if (s.elapsed - recent.at >= gap) break;
                if (recent.sound == sound && recent.voiceKind==voiceKind && Vector3.DistanceSquared(recent.p, source) < radius * radius) return;
            }
            s.Sound(sound, source,voiceKind:voiceKind);
        }

        static Vector3 VoiceAt(Beast a) => a.p + Up * (a.Lift + a.Height * .72f);
        static Sfx CreatureCall(Beast a) => a.kind switch
        {
            K.Wolf or K.Coyote => Sfx.howl,
            K.BlackBear or K.BrownBear or K.Moose or K.Boar or K.Badger => Sfx.grunt,
            K.MountainLion or K.Widow => Sfx.hiss,
            K.Turkey => Sfx.chirp,
            K.Squirrel or K.Burrower => Sfx.twig,
            K.Silbon => Sfx.call,
            K.Mothman or K.Tempest => Sfx.wings,
            K.Mimic or K.Wendigo => Sfx.mimic,
            K.Wechuge => Sfx.fracture,
            K.Whistler => Sfx.breath,
            K.Watcher => Sfx.breath,
            K.Raker => Sfx.rasp,
            K.Bellwether or K.Warden => Sfx.creak,
            K.Hollow when a.raise > 0 => Sfx.rasp,
            _ => Sfx.rustle
        };

        static Sfx BattleCry(K kind) => kind switch
        {
            K.Wolf or K.Coyote or K.Wendigo => Sfx.howl,
            K.BrownBear or K.BlackBear or K.MountainLion or K.Hollow or K.Warden or K.HollowKing => Sfx.roar,
            K.Widow or K.Badger or K.Raker => Sfx.hiss,
            K.Watcher or K.Mimic or K.Mothman => Sfx.scream,
            K.Wechuge => Sfx.fracture,
            K.Burrower or K.Silbon or K.Whistler or K.Tempest or K.Bellwether => Sfx.rasp,
            _ => Sfx.grunt
        };

        // Keep a single, shared point source per nearby party, including
        // parties that split up. Cave sounds have their own timer.
        float nextForestSound = 5;
        void ForestSound(Sfx cue, float offset, float range)
        {
            for (int i = 0; i < s.players.Count; i++)
            {
                var listener = s.players[i];
                if (!listener.online || !listener.Alive || land.Below(listener.p)) continue;
                bool nearby = false;
                for (int j = 0; j < i; ++j)
                {
                    var other = s.players[j];
                    if (other.online && other.Alive && D(listener.p,other.p) < 25 && !land.Below(other.p))
                    { nearby = true; break; }
                }
                if (!nearby)
                    LocalCue(cue, listener.Eye + Dir(listener.yaw + offset) * range);
            }
        }

        bool EarlyThreatActive => s.day<3 && (s.animals.Any(a=>a.Monster && a.hp>0) ||
            s.traveller?.change>0 || s.ambushes.Count>0);
        void Director(float dt)
        {
            if ((s.spawn -= dt) <= 0)
            {
                s.spawn = 29 + R()*17;
                s.animals.RemoveAll(a => a.kind!=K.HollowKing && !s.players.Any(m => m.online && D(m.p, a.p) < 115));
                foreach (var m in s.players)
                    if (m.Alive && m.online)
                    {
                        if (s.animals.Count(a => !a.Monster && D(a.p, m.p) < 100) < 4 && !land.Below(m.p))
                        {
                            int before = s.animals.Count;
                            for (int i=0;i<5 && s.animals.Count==before;i++) Wild(m.p);
                        }
                        if (s.day > 4 && s.Night && s.clock > 510 && !s.animals.Any(x => x.Monster))
                            foreach (var a in land.Near(m.p, 16))
                                if (a.kind == Node.Cave && !s.animals.Any(b => b.kind == K.Burrower && D(a.pos, b.p) < 42) && R() < .38f)
                                    Den(land.Chamber(a,0,11));
                    }
            }
            if (!s.Night && s.silence <= 0 && s.elapsed >= nextForestSound)
            {
                int beat = (int)s.elapsed;
                float soundRoll = Rand(s.seed, beat, 739);
                nextForestSound = s.elapsed + 15 + 16 * Rand(s.seed, beat, 740);
                bool windy = s.Wet || s.Weather == Sky.Wind;
                var sound = windy ? soundRoll < .5f ? Sfx.creak : Sfx.rustle :
                    soundRoll < .5f ? Sfx.chirp : soundRoll < .8f ? Sfx.rustle : Sfx.twig;
                ForestSound(sound, Turn * Rand(s.seed, beat, 741), 5 + soundRoll * 10);
            }
            if (s.Night && (s.omen -= dt) <= 0)
            {
                s.omen = 27 + R()*34;
                if (s.silence <= 0)
                    ForestSound(R()<.44f ? Sfx.whistle : Sfx.rustle, Turn*R(), 14+R()*13);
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
            float grace=Max(10,23-2*s.day);
            if(s.clock<360+grace){s.nextEvent=360+grace-s.clock+R()*5;return;}
            // Prefer the least pressured living hunter, rotating ties between groups.
            int pressure=int.MaxValue;
            for(int i=0;i<party.Length;i++)
            {
                var candidate=party[(i+s.encounters)%party.Length];
                if(land.Below(candidate.p) || candidate.inCrypt || candidate.onTrain || candidate.flying)continue;
                int nearby=s.animals.Count(a=>a.Monster && a.hp>0 && D(a.p,candidate.p)<65);
                if(nearby<pressure){h=candidate;pressure=nearby;}
            }
            s.nextEvent=6;
            if(pressure==int.MaxValue)return;
            int cap=s.day<3 ? 1 : Math.Min(8,1+party.Length+(s.day-1)/3);
            if(s.BloodMoon)cap=Math.Min(13,cap*2+1);
            int region=Almanac.Region(h.p,s.seed);
            if(pressure>=(s.BloodMoon?6:s.day<3?1:s.day<6?2:3) ||
               s.animals.Any(a=>a.Monster && D(a.p,h.p)<48 && a.age<(s.BloodMoon?8:18))) return;
            // Retire stranded encounters far from everyone, never a boss or a visible pursuer.
            s.animals.RemoveAll(a=>a.Monster && a.kind!=K.HollowKing && a.territory>0 && a.age>25 &&
                party.All(m=>D(m.p,a.p)>105));
            if(EarlyThreatActive || s.animals.Count(a=>a.Monster && a.hp>0)>=cap)return;
            float r = R();
            K k = Almanac.Choose(s.day,s.encounters,r);
            for (int attempt = 0; attempt < 32; attempt++)
            {
                var p = land.Ground(h.p + Dir(h.yaw + (R() - .5f) * (attempt < 12 ? 1.4f : Turn)) *
                    ((first ? 19 : 15) + R() * 8));
                if (p.Y < .08f || !Clear(p) || party.Any(m => D(m.p, p) < (first ? 18 : 14))) continue;
                if(attempt<15 && !Visible(h.Eye,p+Up*1.4f))continue;
                var a = AddAnimal(k, p, Angle(h.p - p) + (k == K.Hollow ? 1.28f : 0));
                a.territory = region + 1;
                s.encounters++;
                s.nextEvent=(32+R()*17)*Max(.64f,1-level)*(s.BloodMoon?.55f:1);
                a.urge=s.day<3 ? 26+R()*10-4*(s.day-1) : 6+R()*6;
                a.think = 8 + R()*7;
                s.visitors++;
                if (first)
                {
                    if(s.day>=3)a.urge = 8;
                    a.think = 12;
                }
                return;
            }
        }
        internal bool Visible(Vector3 origin, Vector3 target)
        {
            var diff = target - origin;
            var dir = Safe(diff);
            float len = diff.Length();
            for (float t = .5f; t < len - .3f; t += .46f)
            {
                var point = origin + dir * t;
                if (land.RockAt(point))
                    return false;
                foreach (var wall in s.structures)
                    if (wall.InsideSlab(point) || wall.kind != B.Window && wall.Blocks(point, .18f))
                        return false;
                if (land.Below(point)) continue;
                foreach (var z in land.Near(point, 3.1f))
                {
                    if (!z.Site && s.Gone(z.id))
                        continue;
                    if (z.Hut && Abs(point.Z-z.pos.Z)<1.12f && point.Y>z.pos.Y+1.09f &&
                        point.Y<z.pos.Y+2.08f) continue; // Side window in the cabin mesh.
                    if (Wilderness.Blocks(z, point) && point.Y < z.pos.Y + (z.Tree ? 9 : z.kind == Node.Rock ? .56f : 2.6f))
                        return false;
                }
            }
            return true;
        }
        // Commit to one trunk for a few seconds instead of scanning the forest every tick.
        void Stalk(Beast a, Hunter prey, float d, bool seen, ref float goal, ref float speed)
        {
            bool hide = a.kind == K.Hidebehind;
            if (hide && a.coverTree.id!=0 && !s.Gone(a.coverTree.id) && D(a.p,a.coverTree.pos)<2 && seen)
                a.seekCoverAt=Max(a.seekCoverAt,a.age+3);
            if (a.age >= a.seekCoverAt)
            {
                a.seekCoverAt = a.age + 4 + Rand(a.id,(int)a.age,s.seed)*2;
                a.coverTree = default;
                if(!hide && a.territory>0)
                {
                    float nearest=7;
                    void Corner(Vector3 edge,Vector3 outward)
                    {
                        var spot=land.Ground(edge-outward*.46f);
                        float dist=D(a.p,spot);
                        if(dist>=nearest || Abs(spot.Y-a.p.Y)>1 || !Clear(spot) || !Clear(spot+outward*1.2f))return;
                        nearest=dist;a.corner=spot;a.peekOffset=outward*1.2f;a.cornerUntil=a.age+3.65f;
                    }
                    foreach(var hut in land.Near(a.p,10))
                        if(hut.Hut)
                        {
                            float z=prey.p.Z>hut.pos.Z?-3:3;
                            for(int j=-1;j<=1;j+=2)Corner(hut.pos+V(j*2.7f,0,z),Vector3.UnitX*j);
                        }
                    foreach(var wall in s.structures)
                        if(wall.Solid && !wall.Low && D(a.p,wall.p)<9)
                        {
                            var n=Dir(wall.rot*PI/2);
                            if(Vector3.Dot(n,prey.p-wall.p)>0)n=-n;
                            for(int j=-1;j<=1;j+=2)
                            {
                                var end=Vector3.Cross(n,Up)*j;
                                Corner(wall.p+n*.7f+end*wall.Width,end);
                            }
                        }
                }
                float best = 12;
                foreach (var tree in land.Near(a.p,10))
                {
                    if (!tree.Tree || s.Gone(tree.id) || tree.scale < .85f) continue;
                    float distance = D(tree.pos,prey.p);
                    if (distance < 6 || distance > (hide ? d+2 : d-1) || Abs(tree.pos.Y-a.p.Y)>3) continue;
                    if (hide && (tree.scale<1.12f)) continue;
                    float score = D(a.p,tree.pos)+(hide ? .76f : .48f)*(distance-d);
                    if (score >= best) continue;
                    a.coverTree = tree;
                    best = score;
                }
            }
            // Approach the outside of a corner, lean past the edge, then duck back.
            if(a.territory>0 && !hide && a.cornerUntil>a.age)
            {
                float left=a.cornerUntil-a.age;
                var aim=a.corner+(left<1.65f && left>.42f?a.peekOffset:Vector3.Zero);
                float gapToCorner=D(a.p,aim);
                goal=gapToCorner<.09f?Angle(prey.p-a.p):Angle(aim-a.p);
                speed=gapToCorner<.09f?0:Min(4.6f,gapToCorner*7);
                return;
            }
            var trunk = a.coverTree;
            if (trunk.id == 0 || s.Gone(trunk.id)) return;
            var away = Safe(V(trunk.pos.X-prey.p.X,0,trunk.pos.Z-prey.p.Z));
            var behind = trunk.pos + away*(trunk.Radius+.56f);
            if (hide)
            {
                // A glance interrupts the peek, even midway through the slide.
                if(seen && a.age>=a.peekUntil && D(a.p,behind)>.16f && D(a.p,behind)<1.4f)
                    LocalCue(Sfx.rustle,VoiceAt(a),5,voiceKind:a.kind);
                if (seen) a.peekUntil=a.age+1.45f;
                var lateral=Vector3.Cross(Up,away)*((a.id&1)==0 ? 1 : -1);
                bool show=!seen && a.age>=a.peekUntil && D(a.p,behind)<trunk.Radius+1;
                var aim=behind+(show ? lateral*(trunk.Radius+.22f) : Vector3.Zero);
                float remaining=D(aim,a.p);
                goal=remaining<.045f ? Angle(prey.p-a.p) : Angle(aim-a.p);
                speed=remaining<.045f ? 0 : Min(remaining*16,seen ? 7 : remaining<1 ? 1.2f : 4);
                return;
            }
            bool peek = a.age < a.peekUntil;
            if (!peek && D(a.p,behind)<.23f && a.seekCoverAt-a.age>1.3f)
                a.peekUntil = a.age + 1.2f;
            var side = Vector3.Cross(Up,away)*((a.id&1)==0 ? 1 : -1);
            var dest = behind + side*(peek && a.peekUntil-a.age<.78f ? trunk.Radius+.32f : 0);
            float gap = D(dest,a.p);
            if (gap<.16f) { goal=Angle(prey.p-a.p); speed=0; }
            else { goal=Angle(dest-a.p); speed=Min(gap*3,seen ? 3.6f : 2.5f); }
        }
        void Think(Beast a, float dt)
        {
            if (a.hp <= 0)
                return;
            a.age += dt;
            if(a.snagged>0)
            {
                a.snagged=Max(0,a.snagged-dt);
                a.charging=false; a.cool=Max(.45f,a.cool-dt); return;
            }
            bool landing = a.leap > 0 && a.leap <= dt;
            a.leap = Max(0,a.leap - dt);
            a.recovery -= dt;
            a.p.Y = a.kind==K.Mothman || a.kind==K.Tempest ? land.Y(a.p.X,a.p.Z) : Ground(a.p);
            a.think -= dt;
            a.cool -= dt;
            a.hurt -= dt;
            a.alert -= dt;
            Hunter target = null;
            float d = 130;
            bool seen = false, focused = false, scoped = false;
            foreach (var h in s.players)
                if (h.Alive && h.online)
                {
                    if (Abs(a.p.Y-h.p.Y)>3 && land.Below(a.p)!=land.Below(h.p)) continue;
                    // A second hunter can pin the Watcher from across a region boundary.
                    if (a.kind == K.Watcher && !seen && !h.menu && D(a.p,h.p) < 110)
                    {
                        var chest = a.p + Up * 1.47f;
                        if (Vector3.Dot(Dir(h.yaw,h.pitch), Safe(chest-h.Eye)) > .70f &&
                            (Visible(h.Eye,chest) || Visible(h.Eye,chest+Up*.56f))) seen=true;
                    }
                    if(a.kind==K.Hidebehind && !h.menu && D(a.p,h.p)<80 &&
                        Vector3.Dot(Dir(h.yaw,h.pitch),Safe(a.p+Up*1.95f-h.Eye))>.979f)
                        focused=true;
                    float r = D(a.p, h.p);
                    if (r < d)
                    {
                        d = r;
                        target = h;
                    }
                    float dot = Vector3.Dot(Dir(h.yaw), Safe(V(a.p.X - h.p.X, 0, a.p.Z - h.p.Z)));
                    if (!h.menu && a.kind == K.Hollow && a.raise < 1 && r < 79)
                    {
                        var look = Safe(a.p + Up * 1.13f - h.Eye);
                        float align = Vector3.Dot(Dir(h.yaw, h.pitch), look);
                        if (align > (h.aiming ? .989f : .97f) && Visible(h.Eye, a.p + Up * 1.13f))
                        {
                            focused = true;
                            scoped |= h.aiming;
                        }
                    }
                    if (a.kind != K.Watcher && r < 46 && dot > .74f)
                        seen = true;
                }
            if (target == null || d > 95)
            {
                a.charging = false;
                return;
            }
            Vector3 diff = target.p - a.p;
            float face = Angle(diff), goal = a.yaw;
            float velocity = 0;
            if (landing && d < 25)
                LocalCue(a.kind == K.HollowKing ? Sfx.impact : Sfx.thud, a.p, .2f);
            bool wasCharging = a.charging;
            a.grazing = false;
            if (!a.Monster)
            {
                bool pack = a.kind == K.Wolf;
                bool beast = pack || a.kind == K.Boar  || a.kind == K.Coyote;
                float scent = Max(0, Vector3.Dot(Dir(s.wind), Safe(-diff)));
                float radius = target.noise > 3 ? 49 : target.noise > 0 ? 16 : (target.lift > .2f ? 3.4f : 6.1f) + scent * 6;
                if (s.Wet)
                    radius *= .8f;
                if (d < radius && a.age > 2)
                    a.alert = 4;
                a.charging = beast && (pack && d < (s.Night ? 22 : 10) || d < 4 || a.hp < Catalog.HP(a.kind) && d < 14 || s.Night && d < 7);
                bool wounded = a.hp < Catalog.HP(a.kind);
                switch (a.kind)
                {
                    case K.BlackBear:
                        // Usually retreats, but fights when wounded or crowded.
                        a.charging = d < 1.8f || wounded && d < 10;
                        if (!a.charging && d < 16) a.alert = 5;
                        break;
                    case K.BrownBear:
                        a.charging = d < (wounded ? 25 : wasCharging ? 16 : 9);
                        break;
                    case K.Moose:
                        a.charging = d < (wounded ? 22 : wasCharging ? 14 : 8);
                        break;
                    case K.Badger:
                        a.charging = d < 2.3f || wounded && d < 5;
                        break;
                    case K.MountainLion:
                        a.charging = d < (seen && !wasCharging ? 15 : 26);
                        break;
                }
                if (a.charging)
                {
                    goal = face;
                    if (!wasCharging)
                        LocalCue(BattleCry(a.kind), VoiceAt(a),voiceKind:a.kind);
                    if (pack && d > 4)
                        goal += (a.id % 2 == 0 ? 1 : -1) * .44f;
                    velocity = pack ? (d < 7 ? 7.35f : 5.51f) : a.kind == K.Boar ? 6.48f : 4.18f;
                    if (a.kind == K.Moose || a.kind == K.BrownBear)
                        velocity = a.kind == K.Moose ? 9.25f : 7.55f;
                    if (a.kind == K.MountainLion)
                    {
                        if (d > 5) goal += .92f * Sin(5.1f * a.age);
                        else if (d > 2 && a.recovery <= 0 && Visible(a.p + Up,target.Eye))
                        {
                            a.leap = .64f;
                            a.recovery = 4;
                            LocalCue(Sfx.hiss, VoiceAt(a));
                        }
                        velocity = a.leap > 0 ? 10.6f : 6.3f;
                    }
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
                        if (R() < .34f && d < 32 && s.silence <= 0 && !s.BloodMoon)
                            LocalCue(CreatureCall(a), VoiceAt(a),voiceKind:a.kind);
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
                if (a.think <= 0 && a.kind!=K.HollowKing)
                {
                    a.think = 14 + R() * 15;
                    // Silbon has a dedicated whistle timer.
                    if (d < 29 && (a.kind!=K.Hollow || a.raise>=1) && a.kind != K.Hidebehind && a.kind != K.Silbon && a.windup <= 0 && a.leap <= 0 && (s.silence <= 0 || s.BloodMoon))
                        LocalCue(CreatureCall(a), VoiceAt(a),voiceKind:a.kind);
                }
                switch (a.kind)
                {
                    case K.HollowKing:
                        KingHunt(a,target,d,dt,ref goal,ref velocity,ref rage);
                        break;
                    case K.Raker: case K.Bellwether: case K.Widow: case K.Warden: case K.Tempest:
                        NewThreat(a,target,d,dt,ref goal,ref velocity,ref rage);
                        break;
                    case K.Hollow:
                        // Wild decoys creep closer between glances, then commit to the scare.
                        if (a.reveal <= 0 && a.raise <= 0)
                        {
                            a.grazing = a.gaze < .33f;
                            goal = face + 1.28f;
                            rage = false;
                            a.gaze = Max(0, a.gaze + dt * (scoped ? 2.35f : focused ? 1.9f : -1.2f));
                            if(a.territory>0 && !seen && d>6){goal=face;velocity=2.75f;}
                            if (focused && a.gaze >= 2.05f || a.territory>0 && (a.age>Max(17,a.urge) || d<4 || a.alert>0))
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
                            if (a.territory==0 && !focused && a.raise < 1) { rage=false; break; }
                            float prior = a.reveal;
                            a.reveal += dt;
                            if (prior < .4f && a.reveal >= .4f)
                                s.Sound(Sfx.scream, a.p,voiceKind:a.kind);
                            a.raise = Max(a.raise, Sat((a.reveal - .4f) / .44f));
                            rage = a.raise >= 1 && a.reveal > .86f;
                            if (rage)
                            {
                                float phase = (a.reveal - .86f) % 7.4f;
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
                        if ((s.day>=3 || a.territory==0 || a.age>=a.urge || a.alert>0) && Throw(a,target,d,dt)) { rage=false; velocity=0; break; }
                        if (d>4 && d<13 && a.age<28)
                        {
                            goal+=1.62f;
                            velocity=3.6f;
                            rage=false;
                            break;
                        }
                        if (d > 4)
                            goal += .63f * Sin(a.age * .89f);
                        if (a.age > 9)
                            rage = true;
                        velocity = rage ? (a.age % 6 < 2.4f ? 7.74f : pace) : d > 11 ? 1.7f : 0;
                        break;
                    case K.Watcher:
                        rage = a.alert > 0 || a.age > Max(9, 19 - s.day);
                        velocity = rage ? pace * 1.82f : seen || d < 4 ? 0 : Min(3.8f, .9f+a.age*.26f);
                        if (a.alert<=0 && !a.startled && a.age > 6 && (!rage || d<5))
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
                                    a.startled = true;rage=false;velocity=0;
                                    s.Sound(Sfx.scream, window.p,voiceKind:a.kind);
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
                        if (D(a.p, a.home) > 17 && a.territory==0 && !land.Below(a.home))
                        {
                            goal = Angle(a.home - a.p);
                            velocity = 2.6f;
                            rage = false;
                        }
                        else
                        {
                            rage = d < 14 || a.territory>0 && a.age>7;
                            velocity = rage ? 4.5f : 0;
                        }
                        break;
                    case K.Hidebehind:
                        rage=d<3.6f || a.alert>0;
                        velocity=rage ? 7 : focused ? 0 : 2.75f;
                        if (!rage) Stalk(a,target,d,focused,ref goal,ref velocity);
                        break;
                    case K.Silbon:
                        // The sound originates at the hat. Each listener hears inverse distance.
                        if (a.recovery <= 0)
                        {
                            s.Sound(Sfx.call, VoiceAt(a));
                            a.recovery = 7;
                        }
                        goal = face + .11f*Sin(a.age*1.3f);
                        rage = d < 7 || a.alert > 0 || a.age > 24;
                        velocity = rage ? 7.8f : seen ? 1.1f : 4.4f;
                        break;
                    case K.Mothman:
                        Swoop(a,d,dt,ref goal,out velocity,out rage);
                        break;
                    case K.Wendigo:
                        rage = !seen || d < 5 || a.alert > 0 || target.noise > 0;
                        velocity = rage ? 9.4f : .38f;
                        if (d < 12 && !a.startled)
                        {
                            a.startled = true;
                            s.Sound(Sfx.mimic,target.p - Dir(target.yaw) * 2,voiceKind:a.kind);
                        }
                        break;
                    case K.Wechuge:
                        rage = !Throw(a,target,d,dt);
                        velocity = !rage ? 0 : a.age % 8 < 2.5f ? 8.6f : 3.8f;
                        break;
                }
                if ((a.kind==K.Mimic || a.kind==K.Wendigo || a.kind==K.Watcher && !seen) &&
                    a.age < a.urge && a.alert<=0 && d>8 && d<50 && !land.Below(a.p))
                {
                    rage=false;
                    velocity=seen ? .55f : 2.9f;
                    goal=face;
                    Stalk(a,target,d,seen,ref goal,ref velocity);
                }
                if(a.territory>0 && (a.kind==K.Mimic || a.kind==K.Wendigo || a.kind==K.Hidebehind) &&
                   a.alert<=0 && d>3.6f && a.age>=a.urge)
                {
                    float phase=a.age-a.urge;
                    int style=Hash(a.id,s.day,s.seed)%3;
                    float pause=style==0?2.6f:style==1?1.65f:3.25f;
                    if(phase<pause)
                    {
                        rage=false;goal=face;velocity=0;
                        // A false retreat or a sideways dash ends in a dead stop.
                        if(style==1 && phase<.8f)velocity=-3.4f;
                        if(style==2 && phase<1.45f){goal+=((a.id&1)==0?1:-1)*1.38f;velocity=4.4f;}
                        if(phase<dt && d<23)LocalCue(Sfx.twig,VoiceAt(a),voiceKind:a.kind);
                    }
                    else if(phase<pause+4.2f)
                    {
                        rage=true;goal=face;velocity=9.1f;
                        if(phase-dt<pause && a.kind==K.Hidebehind)
                            LocalCue(Sfx.scream,VoiceAt(a),voiceKind:a.kind);
                    }
                }
                if(a.territory>0 && s.day<3 && a.alert<=0 && !land.Below(a.p) && d>3.4f &&
                    a.age<a.urge && !(a.kind==K.Hollow && a.reveal>0) && !a.startled)
                {
                    // Watch a moving hunter from the side. Change cover when they turn.
                    float side=(a.id&1)==0 ? 1 : -1;
                    rage=false;
                    goal=face+side*(d<8 ? 2.12f : d<13 ? 1.46f : .62f);
                    velocity=seen ? d<9 ? 1.6f : 0 : d>15 ? 2.75f : 1.44f;
                    if(a.kind!=K.Hidebehind && a.kind!=K.Silbon && d>5)
                        Stalk(a,target,d,seen,ref goal,ref velocity);
                    velocity=Min(velocity,2.9f);
                }
                // In a pack the second hunter circles, leaving the direct approach to the lead.
                if(a.territory>0 && s.day>=3 && rage && d>5 && d<18 && a.windup<=0 && a.leap<=0 &&
                   a.kind!=K.Watcher && a.kind!=K.Mothman && a.kind!=K.Tempest && a.age%9<5)
                    foreach(var lead in s.animals)
                        if(lead.id<a.id && lead.Monster && lead.hp>0 && D(lead.p,target.p)<16)
                        {
                            var offset=Delta(face,Angle(target.p-lead.p));
                            if(Abs(offset)<1.24f)goal=face+(offset>=0?-.98f:.98f);
                            break;
                        }
                if (s.BloodMoon && a.kind!=K.HollowKing && velocity>0) velocity*=1.16f;
                a.charging = a.kind == K.Hollow || a.kind == K.Mothman ? rage : rage || a.kind != K.Watcher && d < 2.3f;
                if (a.kind != K.Silbon && a.age > 110 && s.day < 4 && a.alert <= 0 && !(a.kind == K.Hollow && a.raise == 0))
                {
                    goal += PI;
                    velocity = 4;
                    a.charging = false;
                }
                if (a.kind != K.Silbon && a.kind < K.Wendigo && (a.kind != K.Watcher || rage) && d < 6 && a.alert <= 0 && (target.sheltered || s.day < 3 && s.structures.Any(b => b.kind == B.Fire && b.fuel > 0 && D(target.p, b.p) < 3.6f)))
                {
                    velocity = -1.2f;
                    a.charging = false;
                }
            }
            // At arm's reach eye contact no longer pins it. Preserve the window scare.
            if (a.kind==K.Watcher && d<3 && Abs(diff.Y)<2.25f &&
                !s.structures.Any(b=>b.kind==B.Window && b.Blocks((a.p+target.p)*.5f,d*.5f)))
            {
                a.charging=true;
                goal=face;
                velocity=5.8f;
            }
            else if (a.kind == K.Watcher && seen)
            {
                a.charging = false;
                return;
            }
            if(a.Monster && s.day<3 && a.territory>0 && a.charging)
            {
                velocity=Min(velocity,s.day==1?5.45f:6.4f);
                if(a.cool>1.45f && d<4) { goal=face;velocity=-2.2f; }
            }
            // Threats with a dedicated projectile, dive or alarm already
            // announce those attacks at the point of commitment.
            if (a.Monster && !wasCharging && a.charging && d < 24 && d >= 1.72f &&
                (a.kind == K.Hollow || a.kind == K.Wendigo || a.kind == K.Watcher ||
                 a.kind == K.Burrower || a.kind == K.Mimic || a.kind == K.Warden))
                LocalCue(BattleCry(a.kind), VoiceAt(a),voiceKind:a.kind);
            bool sidestep=(a.kind==K.Hidebehind || a.cornerUntil>a.age || a.peekUntil>a.age) && !a.charging;
            bool flying=a.kind==K.Mothman || a.kind==K.Tempest;
            float turn=Delta(a.yaw,sidestep ? face : goal);
            if(flying)a.bank=Mix(a.bank,Clip(-turn*1.9f,-.66f,.66f),Min(1,dt*5.3f));
            a.yaw+=turn*Min(1,dt*(flying?4.7f:6.8f));
            if (d < 1.72f && Abs(diff.Y-a.Lift) < 2.25f && a.charging && a.cool <= 0 && !s.structures.Any(b => b.Blocks((a.p + target.p) * .5f, d * .5f) && b.kind == B.Window) && Visible(a.p + Up * (.95f+a.Lift), target.p + Up * .97f))
            {
                a.cool = a.Monster && s.day<3 ? 3.3f : 2.2f;
                target.damageYaw = Angle(a.p - target.p);
                s.Sound(Sfx.impact, target.Eye);
                float damage = a.kind == K.HollowKing ? 54 : a.kind == K.Wechuge ? 48 : a.kind == K.Wendigo ? 39 :
                    a.Monster ? 26 + Min(12,s.day * .6f) : a.kind == K.BrownBear ? 34 : a.kind == K.Moose ? 29 :
                    a.kind == K.MountainLion ? (a.leap > 0 ? 34 : 21) : a.kind == K.BlackBear ? 19 : 13;
                if (a.Monster) damage = damage*1.15f + Min(18,s.day*1.4f) + (a.kind==K.Warden?12:0);
                if(a.Monster && s.day<3)damage*=s.day==1?.54f:.68f;
                target.Hurt(damage, a.kind == K.Silbon ? "El Silbon" : a.kind.ToString());
                // Keep repeat bites short. Howls and screams carry across
                // several attack cycles and belong to the initial charge.
                var hitSound = a.kind switch
                {
                    K.Widow or K.Raker or K.MountainLion or K.Badger => Sfx.hiss,
                    K.HollowKing or K.Warden or K.BrownBear => Sfx.roar,
                    K.Wechuge => Sfx.fracture,
                    _ => a.Monster ? Sfx.rasp : Sfx.grunt
                };
                LocalCue(hitSound, VoiceAt(a),voiceKind:a.kind);
            }
            if (d < 1.12f && a.charging && velocity>0)
                velocity = 0;
            Vector3 Advance()
            {
                var p = a.p + Dir(sidestep ? goal : a.yaw) * dt * velocity;
                p.Y = a.kind==K.Mothman || a.kind==K.Tempest ? land.Y(p.X,p.Z) : Ground(p);
                return p;
            }
            bool Blocked(Vector3 p)
            {
                var feet=p+Up*a.Lift;
                if (p.Y>a.p.Y+.62f || !a.Monster && p.Y<.1f || !Clear(feet)) return true;
                foreach(var b in s.structures)
                {
                    float overhead=b.Top(p)-feet.Y;
                    if(overhead>.04f && overhead<a.Height+.16f) return true;
                }
                return false;
            }
            var seek = velocity == 0 ? a.p : Advance();
            foreach (var b in s.structures)
            {
                if ((b.kind==B.SpikeMat || b.kind==B.Tripwire) && b.hp>0 && !b.open && b.fuel<=0 &&
                    Abs(b.p.Y-seek.Y-a.Lift)<.58f && Abs(b.p.X-seek.X)<=b.Half.X+.13f && Abs(b.p.Z-seek.Z)<=b.Half.Z+.13f)
                {
                    if(b.kind==B.Tripwire)
                    {
                        b.open=true; a.snagged=a.kind==K.HollowKing ? .65f : 3.5f;
                        a.charging=false; a.windup=0;
                        s.Sound(Sfx.latch,b.p); s.Sound(Sfx.impact,b.p);
                        foreach(var listener in s.players)
                            if(listener.online && D(listener.p,b.p)<55) listener.Say("Trip line sprung / "+(int)D(listener.p,b.p)+" m");
                        return;
                    }
                    b.fuel=2.8f; b.hp-=17; s.Sound(Sfx.impact,b.p);
                    Damage(a,36); if(a.hp<=0)return;
                }
                if (b.kind == B.Snare && Abs(b.p.Y - seek.Y - a.Lift) < .6f && D(b.p, seek) < .8f && b.hp > 0)
                {
                    Damage(a, 80);
                    b.hp = 0;
                    s.Sound(Sfx.axe, b.p);
                    if(a.hp<=0)return;
                }
                if (b.Blocks(seek+Up*a.Lift, .29f) && a.charging && a.cool <= 0)
                {
                    if (!b.Indestructible) b.hp -= (a.kind == K.HollowKing ? 193 : a.kind == K.Wechuge ? 77 : a.kind == K.Warden ? 112 : a.Monster ? 43 : 22) + (int)Min(35, s.day * 1.4f);
                    a.cool = 1.52f;
                    LocalCue(b.hp <= 0 ? Sfx.fracture : Sfx.impact, b.p + Up, .2f);
                    if (b.hp <= 0) LocalCue(Sfx.creak, b.p);
                    if (b.kind == B.Spikes)
                        Damage(a, 29);
                }
            }
            if (velocity == 0)
                return;
            if (Blocked(seek))
            {
                if(flying)
                {
                    // Avoid snapping through a right angle on a blocked approach.
                    a.yaw+=dt*(a.id%2==0?4:-4);
                    a.air+=dt*2.6f;
                    return;
                }
                if (sidestep) goal+=1.56f;
                else a.yaw += 1.56f;
                seek = Advance();
                if (Blocked(seek))
                    return;
            }
            // Retain world altitude across slopes. Lift is measured above the ground.
            if(flying)a.air=Max(.14f,a.air+a.p.Y-seek.Y);
            a.p = seek;
            float old = a.gait;
            a.gait += dt * Abs(velocity) * 2.69f;
            if ((int)(old / 6) != (int)(a.gait / 6))
            {
                if (a.kind==K.Mothman || a.kind==K.Tempest)
                {
                    if(d<38 && s.tracks.Count<100 && (int)(a.gait/6)%4==0)
                        s.tracks.Add(new Trail {species=a.kind,p=land.Ground(a.p),yaw=a.yaw});
                    return;
                }
                if(a.leap>0) return;
                if (a.kind == K.HollowKing && d < 38) LocalCue(Sfx.impact, a.p, .27f);
                else if (d < 18 && (a.kind == K.Moose || a.kind == K.BrownBear || a.kind == K.Warden || a.kind == K.Wechuge))
                    LocalCue(Sfx.thud, a.p, .25f);
                else if (d < 14 && (a.Monster || a.charging || a.alert > 0))
                    LocalCue(a.kind == K.Widow || a.kind == K.Rabbit ? Sfx.rustle : Sfx.step, a.p, .25f);
                if (d < 38 && s.tracks.Count < 100)
                    s.tracks.Add(new Trail { species=a.kind, p = a.p, yaw = a.yaw, blood = a.hp < Catalog.HP(a.kind) });
            }
        }
    }
}

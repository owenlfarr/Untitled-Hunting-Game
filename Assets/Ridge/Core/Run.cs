using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using static System.MathF;
using static Ridge.M;

namespace Ridge
{
    public class Controls
    {
        internal Controls Copy() => (Controls)MemberwiseClone();
        public float yaw, pitch, side, forward, aimY, aimP, draw;
        public bool sprint, crouch, vr, left, aiming, menu, flyUp, flyDown;
        internal bool toggleFlight;
        public int seq; public float climb; public int fingers, support;
        public Vector3 hand, off, eye, bladeFrom, bladeTo;
        public Act action;
        public int arg, rot, visitor, post, destination;
        public bool Valid()
        {
            return Abs(yaw) < 100000 && Abs(pitch) < 1.6f && Abs(side) <= 1.01f && Abs(forward) <= 1.01f &&
              Abs(aimY) < 100000 && Abs(aimP) < 1.6f && hand.Length() < 3 && off.Length() < 3 && eye.Length() < 3 &&
              bladeFrom.LengthSquared() < 16 && bladeTo.LengthSquared() < 16 && Abs(climb) <= 1 && draw >= 0 && draw <= 1 && rot >= 0 && rot < 4 && arg >= 0 && arg < (int)I.Count;
        }
    }
    public partial class Hunter
    {
        public string name; public int id;
        internal Piece activeContainer;
        public bool online = true, light, dead, vr, left, moving, aiming, menu, climbing, sheltered;
        public Vector3 ladder, landing;
        public float glideSpeed, glideYaw, bank, bowDraw;
        public bool flying, freeFlight;
        internal bool invulnerable;
        public bool landingFromFlight;
        public int zipFrom, zipTo;
        public float zipTime;
        public Vector3 zipStart;
        public bool Riding => zipFrom!=0;
        public float aimYaw, aimPitch; public int ack; public float climbBase, remount, damageYaw; public int fingers, support;
        public Vector3 p, hand, off, eye;
        public float yaw, pitch, hp = 100, food = 90, water = 90, warm = 72, energy = 100, cell = 100, down, cool, flash, walk, fall, notice, hit, lift, noise, reload, actionTime;
        public string message = "", cause = "";
        public float bite, drip, web; public Vector3 bobber, strike;
        public Bag bag = new Bag();
        public int rounds, shells, trailRounds, leverRounds, breakShell, bolt;
        public I held = I.Axe;
        public bool Alive => !dead && hp > 0;
        internal Hunter PresentationCopy() => (Hunter)MemberwiseClone();
        public Vector3 Eye => p + (vr ? eye : Up * (1.66f - lift));
        public void Say(string msg, float len = 3)
        {
            message = msg;
            notice = len;
        }
        public void Hurt(float x, string reason = "", bool directional = true)
        {
            if (invulnerable || !Alive)
                return;
            hp = Max(0, hp - x * (x < 5 ? 1 : bag[I.ScaleArmor] > 0 ? .56f : bag[I.Vest] > 0 ? .72f : 1));
            cause = reason;
            hit = directional ? .46f : 0;
            if (hp <= 0)
            {
                down = 80;
                light = false;
                Say("Downed   /   A teammate can revive you", 5);
            }
        }
    }
    public class Beast
    {
        internal Beast Copy() => (Beast)MemberwiseClone();
        public int territory;
        public bool startled;
        internal Spot coverTree;
        internal float seekCoverAt, peekUntil, cornerUntil;
        internal Vector3 corner,peekOffset;
        public float leap, recovery, air, bank, windup, snagged;
        public Vector3 aim;
        public float Lift => kind == K.Mothman || kind == K.Tempest ? air : leap > 0 ? Sin(PI * Sat(leap / .64f)) * 1.12f : 0;
        public int id; public K kind; public Vector3 p, home;
        public float yaw, hp, think, speed, urge, cool, gait, raise, alert, age, hurt, gaze, reveal;
        public bool charging, grazing;
        public bool Monster => kind >= K.Hollow;
        public float Height => kind == K.Longman ? 3.25f : kind == K.Hollow ? 1.15f + raise * 1.54f : Monster ? kind == K.Burrower ? .8f : 1.92f * Catalog.Size(kind) : Catalog.Size(kind) * 1.2f;
    }
    public partial class Piece
    {
        internal Piece Copy() => (Piece)MemberwiseClone();
        public Vector3 p; public B kind; public int rot, hp, level; public float fuel;
        public bool open, mounted, hanging; public Bag box; public float hinge; public int site;
        public int postId;
        public bool Low => Catalog.SmallEdge(kind) || kind == B.Fence || kind == B.Gate || kind == B.Spikes;
        public float Width => Catalog.SmallEdge(kind) || kind == B.QuarterFloor ? .75f : 1.5f;
        public float Depth => Solid ? 0 : kind == B.QuarterFloor || kind == B.HalfFloor ? .75f : 1.5f;
        public float XExtent => rot % 2 == 0 ? Width : Depth;
        public float ZExtent => rot % 2 == 0 ? Depth : Width;
        public bool Door => kind == B.Wicket || kind == B.Door || kind == B.Gate;
        // Legacy roof IDs stay readable in existing saves and network snapshots.
        public const float Story = 2.4f;
        public bool Slab => Catalog.Deck(kind) || kind == B.Roof;
        public float Datum => p.Y + (kind == B.Roof ? Story : 0);
        public bool Covers(Vector3 q, float margin = 0) =>
            Abs(p.X - q.X) <= XExtent + margin && Abs(p.Z - q.Z) <= ZExtent + margin;
        public float Support(Vector3 q, float feet, float ground)
        {
            if (!Covers(q, .075f)) return ground;
            float top;
            if (Slab) top = Datum + .19f;
            else if (kind == B.Stand) top = p.Y + Story + .19f;
            else if (kind == B.Ramp)
            {
                float along=Vector3.Dot(q-p,Dir(rot*PI/2));
                // The next ramp's lower lip must not project onto the one below.
                if (along < -1.5001f) return ground;
                top=p.Y+.19f+Story*Sat(.5f+along/3);
            }
            else return ground;
            return top <= feet + .61f ? Max(ground, top) : ground;
        }
        public bool Solid => Catalog.Edge(kind);
        public bool Blocks(Vector3 v, float extra = .22f, bool closed = false)
        {
            if (kind == B.Bench)
            {
                var bounds = Half;
                return v.Y >= p.Y - 1.2f && v.Y < p.Y + 2 * bounds.Y &&
                    Abs(p.X-v.X) < bounds.X + extra && Abs(p.Z-v.Z) < bounds.Z + extra;
            }
            if (!Solid || v.Y > p.Y + (Low ? 1.15f : 2.54f) || v.Y < p.Y - 1.0f)
                return false;
            float x = Abs(p.X - v.X), z = Abs(p.Z - v.Z);
            if ((kind == B.Frame || Door && !closed && open && hinge > .57f) && (rot % 2 == 0 ? x : z) < (kind == B.Wicket ? .62f : kind == B.Gate ? 1.33f : .75f) - extra && v.Y < p.Y + 2.3f)
                return false;
            return (rot % 2 == 0 ? x < Width + .02f + extra && z < .09f + extra : x < .09f + extra && z < Width + .02f + extra);
        }
        public bool Indestructible => kind == B.Wall && level == 4;
        public int MaxHP => Catalog.Plans[(int)kind].life * (level==4 ? 12 : level==3 ? 7 : 1 + level);
        public string Grade => level==4 ? "Plated iron" : level==3 ? "Stone" : level==2 ? "Braced log" : level==1 ? "Timber" : "Basic";
        public I UpgradeItem => level<2 ? I.Scrap : level==2 ? I.Rock : I.Iron;
        public int UpgradeCost => level<2 ? 2 : level==2 ? 12 : 5;
    }
    public class Parcel
    {
        internal Parcel Copy() => (Parcel)MemberwiseClone();
        public K species; public float yaw; public Vector3 p; public I item; public int count; public float time = 920; public bool carcass;
    }
    public class Trail
    {
        public K species;
        internal Trail Copy() => (Trail)MemberwiseClone();
        public Vector3 p; public float yaw, life = 60; public bool blood;
    }
    public class Cue
    {
        public K voiceKind; public bool falseSeam, bolt;
        public int id, listener, actor; public I tool; public Sfx sound; public Vector3 p; public float at;
        // Use the same attenuation on both platforms. A gunshot carries much
        // farther than a tool hit or footstep. Leave room for concurrent cues.
        public static float WhistleGain(float distance)
        {
            float far=Sat(distance/54);
            return .004f + .76f * far * far;
        }
        public float Volume(Vector3 ear)
        {
            if (sound == Sfx.call) return WhistleGain(Vector3.Distance(ear,p));
            bool player = actor != 0;
            float range = sound == Sfx.gun ? 150 : sound == Sfx.step ? (player ? 38 : 26) :
                player && (sound == Sfx.axe || sound == Sfx.fracture) ? 90 :
                sound == Sfx.timber || sound == Sfx.thunder ? 100 : 64;
            float gain = sound == Sfx.step ? .43f : sound == Sfx.gun || sound == Sfx.impact ||
                sound == Sfx.thunder || sound == Sfx.fracture ? .56f : .71f;
            float d = Max(0,Vector3.Distance(ear,p)-2) / range;
            if (player) gain = sound == Sfx.step ? .68f : sound == Sfx.gun ? .94f : .84f;
            return gain * Sat(1-d) / (1+(player ? 1.55f : 2.6f)*d);
        }
        public float Pitch => sound == Sfx.call ? 1f : .935f + Rand(id,1,3)*.129f;
    }
    public struct Focus
    {
        public string label; public Spot s; public Hunter mate; public Piece piece; public Parcel loot; public bool creek, ladder; public int glider;
    }
    public partial class Run
    {
        public int encounters; public float omen, aftershock;
        public int seed, day = 1, serial = 1, peak, weather, visitors;
        public float clock, elapsed, wind, nextWeather = 215, nextEvent = 36, silence, lightning, spawn = 22;
        public bool ended, creative;
        // Null only on legacy saves, captured once when those worlds load.
        public int[] originalCamps, survey;
        public List<Hunter> players = new List<Hunter>();
        public List<Beast> animals = new List<Beast>();
        public List<Piece> structures = new List<Piece>();
        public List<Parcel> drops = new List<Parcel>();
        public List<Trail> tracks = new List<Trail>();
        public List<Cue> sounds = new List<Cue>();
        public Dictionary<int, int> spent = new Dictionary<int, int>();
        public int Season => ((day - 1) / 6) % 4;
        public Sky Weather => (Sky)weather;
        public int kingNight;
        public bool BloodMoon => day % 10 == 0 && Night;
        // Seed and day are part of every checkpoint and network snapshot.
        public int NightEnd => day % 10 == 0 ? 840 : 720 + Hash(day, 4867, seed) % 121;
        public bool Night => clock >= 360;
        public float Light => Min(Ease(Sat((clock + 22) / 51)) + Ease(Sat((clock - (NightEnd - 25)) / 47)), 1 - Ease(Sat((clock - 305) / 77)) + Ease(Sat((clock - (NightEnd - 25)) / 47)));
        public bool Wet => Weather == Sky.Storm || Weather == Sky.Rain || Weather == Sky.Hurricane || Weather == Sky.Hail;
        public void Sound(Sfx s, Vector3 p, int listener = 0, Hunter actor = null, K voiceKind=K.Buck, bool falseSeam=false, bool bolt=false)
        {
            // One harvest can grant several materials in a single tick.
            if (s == Sfx.pick && sounds.Count > 0)
            {
                var prev = sounds[sounds.Count-1];
                if (prev.sound==s && prev.at==elapsed && prev.p==p) return;
            }
            sounds.Add(new Cue { bolt=bolt, voiceKind=voiceKind, falseSeam=falseSeam, id = serial++, sound = s, p = p, at = elapsed, listener = listener, actor = actor?.id ?? 0, tool = actor?.held ?? I.None });
        }
        public Hunter Find(int id)
        {
            foreach (var player in players)
                if (player.id == id) return player;
            return null;
        }
        public bool Gone(int id) => spent.TryGetValue(id, out int n) && n <= 0;
        public bool AtBench(Hunter h) => structures.Exists(b => b.kind == B.Bench && b.hp > 0 && Vector3.Distance(b.p, h.p) < 3.6f);
        // A small cabin only needs timber. A larger roof span needs scavenged hardware.
        public int[] BuildCost(B part, Vector3 location)
        {
            if (creative) return Array.Empty<int>();
            int[] basePrice = Catalog.Plans[(int)part].cost;
            if (part != B.Roof)
                return basePrice;
            int roofs = 0;
            foreach (var piece in structures)
                if (piece.kind == B.Roof && D(piece.p, location) < 23)
                    roofs++;
            if (roofs < 2)
                return basePrice;
            return new[] { (int)I.Wood, 7, (int)I.Fiber, 2, (int)I.Scrap, roofs >= 6 ? 3 : 1 };
        }
        public string Hint(Hunter h, Wilderness w)
        {
            var field=FieldPrompt(h,w,out _,out _);
            if(field!=null) return field;
            if(h.Riding) return h.vr ? "Zipline  /  Grip to reverse" : "Zipline  /  E to reverse";
            if (w.Below(h.p) && w.VeinTarget(this,h,out var mineral,true))
                return mineral.Rarity + " " + Catalog.Name(mineral.item) + (Catalog.HardOre(mineral.item) && h.held!=I.IronPick ? " / Needs iron pickaxe" : Catalog.Pick(h.held) ? "  /  Swing to mine" : "  /  Needs pickaxe");
            if (FacingTrader(h)) return traveller.Offer;
            var focus=Look(h,w);
            // Show the same usable object that Use would choose, even with a tool in hand.
            if(focus.mate!=null)return h.vr?"Hold to revive "+focus.mate.name:focus.label;
            if(focus.piece!=null && (focus.piece.Door || Catalog.Loose(focus.piece.kind)))
            {
                if(h.vr && focus.piece.Door)return "Pull to "+(focus.piece.open?"close":"open");
                return h.vr?"Pull / "+focus.label:focus.label;
            }
            if(h.held==I.Camera) return (h.vr?"Aim and squeeze / Film ":"RMB aim   /   Click shutter   /   Film ")+h.bag[I.Film];
            var wall = h.vr ? null : Target(h);
            if (wall != null && wall.kind == B.Wall && wall.site == 0)
                return wall.Indestructible ? "Iron wall  /  Unbreakable" :
                    "[U] Reinforce  /  " + (wall.level >= 3 ? "5 iron bars" : wall.level == 2 ? "12 stone" : "12 stone or 2 scrap");
            if (Catalog.Axe(h.held))
            {
                var part = h.vr ? Target(h) : wall;
                if (part != null && !part.Door && !Catalog.Loose(part.kind) && part.kind != B.Stand)
                    return (h.vr ? "Hold trigger" : "Swing axe [LMB]") + " to dismantle " + Catalog.Plans[(int)part.kind].name;
            }
            if (h.held==I.Glider && !h.climbing)
            {
                if (h.vr) return h.flying ? "Left stick steers   /   Hold both grips to bank by hand" : "Step off a ledge to glide   /   Left stick steers";
                return h.flying ? "Auto glide   /   A D turn   W dive   S slow" : "Step off a ledge   /   A D steer   W dive   S flare";
            }
            if (h.held == I.Rod)
                return h.bite == 0 ? (h.vr ? "Hold trigger and flick rod forward" : "Cast into water") :
                    elapsed < h.bite ? "Wait for a bite" : h.vr ? "BITE! Grip and turn the reel" : "BITE! Reel in";
            if (h.vr)
            {
                if (focus.s.id != 0 && focus.s.Tree)
                    return "Swing axe at " + focus.s.kind;
                if (focus.s.id != 0 && (focus.s.kind==Node.Rock && Catalog.Pick(h.held) ||
                    (focus.s.kind==Node.Berry || focus.s.kind==Node.Fiber) && h.held==I.Sickle)) return "Swing to harvest";
                if (focus.s.id != 0 && !focus.s.Site)
                    return "Pull to collect " + focus.s.kind;
            }
            return focus.label;
        }
        public Focus Look(Hunter h, Wilderness w)
        {
            if (h.climbing)
                return new Focus { label = h.freeLadder ? (h.vr?"Grab and pull rungs / Strafe off at floors":"Move into ladder to climb / Strafe off at floors") : h.vr ? "Pull rungs  /  Grip" : "W S  /  climb     Space  /  release", ladder = true };
            var f = new Focus();
            float best=3.37f;
            Vector3 org=h.p;
            foreach(var tower in w.Near(h.p,5))
                if(tower.kind==Node.CellTower && Abs(h.p.Y-tower.pos.Y-tower.Platform)<1.5f)
                    for(int i=0;i<2;i++)
                    {
                        float score=AimBox(h,tower.GliderPoint(i)+Up*.27f,V(.49f,.32f,.44f));
                        if(score>=best || Gone(Spot.TowerGliderId(i)))continue;
                        best=score;f=new Focus{s=tower,glider=i+1,label="Take hang glider"};
                    }
            foreach(var m in players)
                if(m!=h && m.online && !m.dead && m.hp<=0)
                {
                    float score=AimBox(h,m.p+Up*.49f,V(.41f,.51f,.49f),2.8f);
                    if(score>=best)continue;
                    best=score;f=new Focus{mate=m,label="Revive "+m.name};
                }
            foreach(var a in drops)
            {
                float score=AimBox(h,a.p+Up*.22f,a.carcass?V(.51f,.41f,.51f):new Vector3(.26f));
                if(score>=best)continue;
                best=score;
                f=new Focus {loot=a,label=a.carcass?"Dress game":"Take "+a.count+" "+Catalog.Name(a.item)};
            }
            foreach (var b in structures)
            {
                var part = b.kind;
                if(part==B.Chest && b.site<=Field.CacheId(0))
                {
                    int stop=Field.CacheId(0)-b.site;
                    if(stop>=w.Stops.Length || !h.suppliedSites.Contains(stop) ||
                        Vector3.DistanceSquared(h.Eye,b.p)>36 ||
                        !Wilderness.Plan(stop).OpenLine(h.Eye-w.Stops[stop],Wilderness.Plan(stop).station))continue;
                }
                if (part==B.Ramp || part==B.Ladder || b.hp<=0)continue;
                float q=PartHit(h,b);
                if(b.Slab)
                {
                    if(q<best){best=q;f=new Focus();}
                    continue;
                }
                if (q < best)
                {
                    best = q;
                    string t = Catalog.Trap(part) ? b.TrapHint : part == B.ZipPost ? "Zipline post" : part == B.Furnace ? "Open furnace / "+b.ironReady+" iron ready" :
                        Catalog.Bed(part) ? h.held != I.Sickle ? "Equip a sickle to farm" : b.fuel == 0 ? "Sow " + Catalog.Name(Catalog.Crop(part)) : b.fuel >= 180 ? "Harvest " + Catalog.Name(Catalog.Crop(part)) : "Water bed / " + (int)(b.fuel / 1.8f) + "%" :
                  part == B.Lantern ? (b.open ? "Light lantern" : "Extinguish lantern") :
                  part == B.Wicket || part == B.Gate ? b.open ? "Close gate" : "Open gate" :
                  b.Door ? b.open ? "Close door" : "Open door" :
                  part == B.Fire ? Catalog.Raw(h.bag) != I.None && b.fuel > 0 ? "Roast meat" : h.bag[I.Dirty] > 0 && b.fuel > 0 ? "Boil water" : "Feed fire  /  " + (int)b.fuel + "s" :
                  part == B.Catcher ? (b.fuel >= 4 ? "FULL  4/4  /  Draw water" : b.fuel < 1 ? "Filling  0/4" : "Draw water  " + (int)b.fuel + "/4") : part == B.Stand ? "Walk into ladder" : part == B.Chest ? "Open cache" : part == B.Bench ? "Use workbench" : b.Grade + " " + Catalog.Plans[(int)part].name + "  " + b.hp + "/" + b.MaxHP + " HP";
                    f = new Focus { piece = b, label = t };
                }
            }
            if (w.Below(org))
            {
                var cave = w.CaveAt(org);
                if (!Gone(cave.id) && AimBox(h,w.Chamber(cave,0,28)+Up*.69f,V(1.47f,.85f,1.47f),2.65f)<best)
                    return new Focus { s=cave, label="Search the bone cairn" };
                return f;
            }
            foreach (var s in w.Near(org, 6))
            {
                if (!s.Site && Gone(s.id))
                    continue;
                if(s.Hut)
                {
                    float wall=CabinHit(h,s.pos);
                    if(wall<best){best=wall;f=new Focus();}
                }
                if (s.kind == Node.Stash || s.HighTower)
                    continue;
                if ((s.kind == Node.Tower || s.Summit) && D(org, s.pos - V(0, 0, 1.79f)) < 2.04f && (org.Y < s.pos.Y+1.4f || Abs(org.Y-s.pos.Y-s.Platform)<1) && best>3.35f && Vector3.Dot(Dir(h.yaw),s.pos-org)>0)
                {
                    best = -.5f;
                    f = new Focus { s = s, ladder = true, label = "Walk into ladder / Climb" };
                    continue;
                }
                if (s.kind == Node.Cave || s.kind >= Node.Mill && Gone(s.id)) continue;
                var mark = s.Site ? s.pos + V(.15f, .09f, -1) : s.pos;
                var size=s.Site ? s.Cache ? V(.31f,.21f,.39f) : V(.81f,1.04f,.72f) :
                    s.Tree ? V(s.Radius+.07f,1.68f,s.Radius+.07f) :
                    s.kind==Node.Log ? V(.56f,.27f,.83f) :
                    s.kind==Node.Sticks ? V(.44f,.16f,.49f) :
                    s.kind==Node.Rock ? V(s.Radius,.38f*s.scale,s.Radius) : V(.36f,.39f,.36f);
                if(!s.Site || !s.Cache)mark.Y+=size.Y;
                float q=AimBox(h,mark,size);
                if (s.Site && s.Cache)
                {
                    if (D(mark, org) > 1.85f || !h.vr && h.pitch > -.22f && s.kind != Node.Tower)
                        continue;
                    q += .25f;
                }
                if (q >= best)
                    continue;
                string label = s.kind == Node.Kiln && h.bag[I.Rock]>=3 ? "Smelt 3 stone for 3 scrap" : s.Site ? (s.Cache || Gone(s.id) ? "Read note" : "Search " + s.kind) : s.Tree ? "Chop " + s.kind : s.kind == Node.Rock ? (Catalog.Pick(h.held) ? "Swing to break stone" : "Gather stone") : s.kind == Node.Berry ? "Pick berries" : s.kind == Node.Fiber ? "Gather fiber" : "Collect " + s.kind;
                best = q;
                f = new Focus { s = s, label = label };
            }
            if (best > 3.35f && w.Shore(org.X, org.Z) < 2.4f &&
                (h.vr ? w.Shore(org.X+h.hand.X,org.Z+h.hand.Z)<.35f :
                    h.pitch<-.12f && w.Shore(org.X+Sin(h.yaw)*2,org.Z+Cos(h.yaw)*2)<.35f))
                f = new Focus { creek = true, label = "Collect water" };
            return f;
        }
        public Piece CacheFocus(Hunter h,Wilderness w)
        {
            return ContainerFocus(h,w,B.Chest);
        }
        internal Piece ContainerFocus(Hunter h,Wilderness w,B kind)
        {
            var panel=h.activeContainer;
            if(h.menu && panel!=null)
                return panel.kind==kind && panel.hp>0 && Vector3.Distance(panel.p,h.p)<3.95f &&
                    structures.Contains(panel) ? panel : null;
            var hit=Look(h,w).piece;
            return hit?.kind==kind ? hit : null;
        }
        public Piece Preview(Hunter h, Wilderness w, B b, int r, out string error)
        {
            if(h.vr)
            {
                h=h.PresentationCopy();
                h.yaw=h.aimYaw;h.pitch=h.aimPitch;
            }
            if(b==B.Ladder || Catalog.Loose(b))
            {
                var item=b==B.Ladder?LadderPreview(h,w,r,out error):FreePlace(h,w,b,r,out error);
                if(w.Yard(item.p.X,item.p.Z))error="Keep the landmark clear";
                return item;
            }
            bool upper = Catalog.Deck(b) && b != B.Footing && h.pitch > .22f;
            var shape = new Piece { kind = b, rot = r };
            bool fine = b == B.QuarterFloor || b == B.HalfFloor || Catalog.SmallEdge(b);
            float reach = upper && h.pitch > .85f ? 0 : Catalog.Edge(b) ? 1.65f : fine ? 2.24f : 2.62f;
            if ((fine || b == B.Fence || b == B.Gate || b == B.Ramp) && h.pitch < -.42f) reach = Clip(1.55f / Tan(-h.pitch), .05f, 3.85f);
            var v = h.p + Dir(h.yaw) * reach;
            var aim = v;
            Vector3 axis = Dir(r * PI / 2);
            if (Catalog.Edge(b))
                v -= axis * 1.5f;
            v = V(Round(v.X / 3) * 3, 0, Round(v.Z / 3) * 3);
            if (Catalog.Edge(b))
                v += axis * 1.5f;
            v.X = Round(v.X * 2) / 2;
            v.Z = Round(v.Z * 2) / 2;
            // Small panels occupy a 1.5 m grid. Edges lie on the grid lines.
            float Snap(float value, float extent)
            {
                float offset = extent == .75f ? .75f : 0;
                return Round((value - offset) / 1.5f) * 1.5f + offset;
            }
            if (fine || b == B.Fence || b == B.Gate)
                v = V(Snap(aim.X, shape.XExtent), 0, Snap(aim.Z, shape.ZExtent));
            v = w.Ground(v);
            float ground = v.Y;
            bool edge = Catalog.Edge(b), deck = Catalog.Deck(b), anchored = false, mismatch = false;
            float height = ground;
            float target = h.p.Y - .19f + (upper ? Piece.Story : 0);
            float best = 1.19f;
            void Consider(float datum)
            {
                float delta = Abs(datum - target);
                if (delta > best + .001f) return;
                if (anchored && Abs(delta - best) < .001f && Abs(height - datum) > .001f)
                    mismatch = true;
                else if (!anchored || delta < best - .001f)
                {
                    height = datum;
                    best = delta;
                    anchored = true;
                    mismatch = false;
                }
            }
            bool Touches(Piece a)
            {
                float dx = Abs(a.p.X - v.X) - shape.XExtent - a.XExtent;
                float dz = Abs(a.p.Z - v.Z) - shape.ZExtent - a.ZExtent;
                return dx <= .001f && dz <= .001f && (dx < -.001f || dz < -.001f);
            }
            foreach (var a in structures)
            {
                bool rim = a.Solid;
                if (!rim && !a.Slab && a.kind != B.Stand && a.kind != B.Ramp) continue;
                float x = Abs(a.p.X - v.X), z = Abs(a.p.Z - v.Z);
                if (!(rim && edge) && !Touches(a)) continue;
                if (rim && edge && x + z > 3.01f) continue;
                if (!edge && !rim && x + z > 0 && !deck && b != B.Ramp) continue;
                if (rim && edge && (Catalog.SmallEdge(b) || Catalog.SmallEdge(a.kind)) && x + z > 1.5f) continue;
                if (edge && rim && r % 2 == a.rot % 2 && (r % 2 == 0 ? z : x) != 0) continue;
                if(b==B.Ramp && a.kind==B.Ramp && a.rot==r && D(v,a.p+Dir(r*PI/2)*3)<.01f)
                {
                    float head=a.p.Y+Piece.Story;
                    if(!anchored && Abs(head-target)<=Piece.Story+.05f) best=Piece.Story+.05f;
                    Consider(head);
                    continue;
                }
                Consider(a.Datum);
                if (deck && (a.kind == B.Wall || a.kind == B.Window || a.kind == B.Frame ||
                    a.kind == B.Door || a.kind == B.Stand || a.kind == B.Ramp &&
                    Vector3.Dot(v - a.p, Dir(a.rot * PI / 2)) > 1.49f))
                    Consider(a.p.Y + Piece.Story);
            }
            foreach (var a in structures)
                if (anchored && a.Slab && (deck || edge) && Abs(a.Datum - height) > .001f &&
                    Abs(a.Datum - height) < 1.19f && Touches(a))
                    mismatch = true;
            if (!anchored && deck)
                for (int dx = -1; dx <= 1; dx++)
                    for (int dz = -1; dz <= 1; dz++)
                        height = Max(height, w.Y(v.X + dx * shape.XExtent, v.Z + dz * shape.ZExtent));
            if (!anchored && deck)
                height += .136f;
            v.Y = height;
            if (!edge && !deck && b != B.Roof && b != B.Ramp && b != B.Stand && structures.Exists(a => a.Slab && Abs(a.Datum - height) < .01f && D(a.p, v) < .1f))
                v.Y += .19f;
            Piece p = new Piece { kind = b, p = v, rot = r, hp = Catalog.Plans[(int)b].life, fuel = b == B.Fire ? 425 : 0, box = b == B.Chest ? new Bag() : null };
            error = "";
            if (v.Y < .15f || D(v, h.p) > 5 || Abs(v.Y - h.p.Y) > 3.2f || !anchored && height - ground > 6 || !(anchored && (deck || edge)) && ground > height + .28f)
                error = "Uneven ground";
            if (w.Below(h.p) || w.Portal(v)) error = "Keep the cave entrance clear";
            if (w.Yard(v.X,v.Z)) error = "Keep the landmark clear";
            if (mismatch)
                error = "Cannot bridge two base heights";
            if (upper && !anchored)
                error = "Aim at a wall top, ramp exit or upper floor";
            foreach (var s in w.Near(v, 5))
                if ((s.Site || !Gone(s.id)) && (s.Tree || s.Site || s.kind == Node.Rock) && D(v, s.pos) < s.Radius + (b == B.Fire ? .64f : 1.22f))
                    error = "Clear the site";
            foreach (var a in structures)
            {
                if (Catalog.Loose(a.kind) && a.Overlaps(p)) error = "Space occupied";
                if (deck && a.Slab && Abs(a.Datum - v.Y) < .6f &&
                    Abs(a.p.X-v.X) < a.XExtent+shape.XExtent-.001f && Abs(a.p.Z-v.Z) < a.ZExtent+shape.ZExtent-.001f)
                    error = "Space occupied";
                if (edge && a.Solid && Abs(a.p.Y-v.Y)<.6f && a.rot%2==r%2 && Touches(a)) error = "Fence or wall in the way";
                // Shared edges belong to the landing or the side rails, not the stairwell.
                bool overlap = Abs(a.p.X-v.X) < a.XExtent+shape.XExtent-.001f &&
                    Abs(a.p.Z-v.Z) < a.ZExtent+shape.ZExtent-.001f;
                if (D(a.p, v) > .5f && !(overlap && (b == B.Ramp || a.kind == B.Ramp))) continue;
                if ((deck && a.kind == B.Ramp && Abs(v.Y - a.p.Y - Piece.Story) < .1f) ||
                    (b == B.Ramp && a.Slab && Abs(a.Datum - v.Y - Piece.Story) < .1f))
                    error = "Leave the ramp opening clear";
                if (Abs(a.Datum - v.Y) > .6f)
                    continue;
                if (a.Slab == deck)
                    error = "Space occupied";
            }
            foreach (var m in players)
                if (m.online && (p.Blocks(m.p, .46f) || p.Blocks(m.p + Up * 1.45f, .46f) ||
                    (deck || b == B.Ramp) && p.Covers(m.p, .01f) &&
                    v.Y < m.p.Y + 1.8f && p.Support(m.p, v.Y + Piece.Story, v.Y) > m.p.Y + .6f))
                    error = "Move clear";
            var cost = BuildCost(b, v);
            if (!h.bag.Pay(cost, false))
                error = "Need " + Catalog.Cost(cost);
            return p;
        }
    }
}

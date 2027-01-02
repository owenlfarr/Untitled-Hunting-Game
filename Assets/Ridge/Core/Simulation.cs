using System;
using System.Collections.Generic;
using System.Numerics;
using System.Linq;
using static System.MathF;
using static Ridge.M;

namespace Ridge
{
    public partial class Simulation
    {
        public readonly Wilderness land;
        public readonly Run s;
        public readonly Dictionary<int, Controls> inputs = new Dictionary<int, Controls>();
        public Simulation(Run existing, Wilderness reuse = null)
        {
            s = existing;
            // Numeric slot 19 remains reserved so older saves keep their other creatures.
            if (reuse == null) s.animals.RemoveAll(a => a.kind == K.Longman);
            if (reuse == null)
                foreach (var hunter in s.players)
                    if (hunter.held == I.Hammer || hunter.held == I.Maul || hunter.held == I.Saber)
                        hunter.held = hunter.bag[I.Axe] > 0 ? I.Axe : I.None;
            if(reuse==null)
            {
                // A pre-survey save can contain a newer base than its waterway
                // migration. Protect all current builds without moving rivers.
                int[] occupied=null;
                if(s.originalCamps==null || !Wilderness.ValidSurvey(s.survey))
                    occupied=s.structures.Where(b=>b.site==0)
                        .Select(b=>Wilderness.Key((int)Floor(b.p.X/12),(int)Floor(b.p.Z/12))).Distinct().ToArray();
                if(s.originalCamps==null)s.originalCamps=occupied;
                land=new Wilderness(s.seed,s.originalCamps,s.survey,occupied);
                if(!Wilderness.ValidSurvey(s.survey))
                {
                    foreach(var piece in s.structures)
                    {
                        if(piece.kind!=B.Chest || piece.site>Field.CacheId(0))continue;
                        int index=Field.CacheId(0)-piece.site;
                        if(index<land.Stops.Length && Wilderness.KindAt(index)<Field.Fletcher)
                            piece.p=land.SupplyPoint(index);
                    }
                }
                if(s.forgeReady>0)s.workOrders[Field.Forge]=s.forgeReady;
                if(s.arrowsReady>0)s.workOrders[Field.Fletcher]=s.arrowsReady;
                s.forgeReady=s.arrowsReady=0;
                s.survey=land.PackSurvey();
            }
            else land=reuse;
            if (reuse != null)
                return;
            foreach (var h in s.players)
                inputs[h.id] = new Controls { yaw = h.yaw, pitch = h.pitch };
        }
        public Simulation(int seed) : this(new Run { seed = seed })
        {
            // A real, huntable animal on clear ground ahead of the starting trail.
            // Use the same population cap and safety distance as free roaming wildlife.
            var start = land.Point(0,0) + Up * 1.6f;
            for (int i=0;i<32;i++)
            {
                var p = land.Ground(Dir((i%2==0 ? 1 : -1)*(.04f+.025f*i))*(32+Rand(seed,i,817)*10));
                if (p.Y < .3f || !Clear(p) || !Visible(start,p+Up*1.12f)) continue;
                AddAnimal(seed%3==0 ? K.Elk : K.Buck,p,PI*.5f);
                break;
            }
            for (int i=0;i<10 && s.animals.Count<3;i++) Wild(Vector3.Zero);
        }
        float R() => Rand(s.serial++, s.seed, 32357);
        public Hunter Join(string name, int resume = 0)
        {
            Hunter h = s.Find(resume);
            if (s.ended || (h == null && s.players.Count >= 4) || h != null && h.online)
                return null;
            if (h == null)
            {
                int n = s.players.Count;
                h = new Hunter { id = n + 1, name = name, p = land.Point(n % 2, -n / 2) };
                h.bag.Give(I.Axe);
                h.bag.Give(I.Knife);
                h.bag.Give(I.Lamp);
                h.bag.Give(I.Water, 2);
                h.bag.Give(I.Wrap);
                h.bag.Give(I.Wood, 2);
                h.bag.Give(I.Rock, 1);
                if (s.creative)
                {
                    h.bag.unlimited=true;
                    for (int item = 1; item < (int)I.Count; item++) h.bag[(I)item] = 999;
                }
                s.players.Add(h);
                s.peak = s.players.Count;
            }
            h.online = true;
            h.invulnerable = s.creative;
            if (s.creative)
            {
                h.dead = false;
                h.down = h.hit = 0;
                h.hp = 100;
                h.cause = "";
                // Older Creative saves used the glider flag for permanent flight.
                if (h.held != I.Glider || h.freeFlight) h.flying = false;
            }
            else h.freeFlight = false;
            inputs[h.id] = new Controls { yaw = h.yaw, pitch = h.pitch };
            return h;
        }
        public void Tick(float dt)
        {
            if (s.ended || !s.players.Any(a => a.online))
                return;
            s.elapsed += dt;
            FieldTick(dt);
            s.clock += dt;
            s.silence -= dt;
            s.lightning -= dt;
            if (s.day%10==0) CrimsonClock(dt);
            if (s.clock >= s.NightEnd)
            {
                s.clock -= s.NightEnd;
                s.day++;
                s.nextEvent = 50;
                s.encounters = 0;
                // Regrow renewable resources without refilling looted outposts
                // or spawning harvested trees through a completed structure.
                var keep = s.spent.Where(pair => pair.Key <= -1000).ToDictionary(pair => pair.Key, pair => pair.Value);
                foreach (var structure in s.structures)
                    foreach (var node in land.Near(structure.p, 2.4f))
                        if (s.Gone(node.id))
                            keep[node.id] = 0;
                s.spent = keep;
                foreach (var h in s.players)
                {
                    if (h.dead || h.hp <= 0)
                    {
                        h.dead = false;
                        h.down = 0;
                        h.cause = "";
                        h.hp = 32;
                        h.food = Max(h.food, 35);
                        h.water = Max(h.water, 35);
                    }
                    h.Say("Day " + s.day + "   /   The ridge is quiet", 5);
                }
                s.animals.RemoveAll(a => a.Monster);
                s.shards.Clear();
            }
            if ((s.nextWeather -= dt) <= 0)
            {
                s.wind = R() * Turn;
                s.nextWeather = 125 + R() * 212;
                float r = R();
                s.weather = r < .42f ? 0 : r < .58f ? 1 : r < .76f ? 2 : r < .9f ? 3 : 4;
                if (s.Season == 2 && r > .54f)
                    s.weather = 5;
                if (s.day>=2 && r>.81f)
                {
                    s.weather=(int)(r>.95f && s.day>=4 ? Sky.Quake : r>.89f ? Sky.Hurricane : Sky.Hail);
                    s.nextWeather=s.Weather==Sky.Quake?16:46;
                    s.aftershock=3.5f;
                    foreach(var h in s.players)
                        if(h.online) h.Say(s.Weather==Sky.Quake?"Earthquake / Leave the caves":s.Weather==Sky.Hail?"Hail / Get under cover":"Hurricane / Crouch or find shelter",4);
                }
            }
            Hazard(dt);
            StormClock();
            if ((s.Weather==Sky.Storm || s.Weather==Sky.Hurricane) && s.strikeAt<=0 &&
                s.lightning < -9 && R()<dt*.12f)MarkStorm();
            foreach (var b in s.structures)
            {
                if (b.Door && !b.open && b.hinge > .57f &&
                    s.players.Any(m => m.online && b.Blocks(m.p, .25f, true)))
                    b.open = true;
                if (b.Door || b.kind == B.Chest)
                    b.hinge = Clip(b.hinge + (b.open ? 1 : -1) * dt * 2.7f, 0, 1);
                if (b.kind == B.Fire)
                    b.fuel = Max(0, b.fuel - dt * (s.Wet && !Cover(b.p,.6f) ? 1.25f : 1));
                if(b.kind==B.Furnace) Smelt(b,dt);
                if(b.kind==B.FishPot || b.kind==B.Loop)
                {
                    if(b.fuel>0 && !b.open && (b.fuel-=dt)<=0)
                    {
                        b.fuel=0; b.open=true;
                        s.Sound(b.kind==B.FishPot?Sfx.splash:Sfx.rustle,b.p);
                    }
                }
                if(b.kind==B.SpikeMat && b.fuel>0) b.fuel=Max(0,b.fuel-dt);
                if (Catalog.Bed(b.kind) && b.fuel > 0)
                    b.fuel = Min(180, b.fuel + dt * (s.Wet && !Cover(b.p,.35f) ? 2 : 1));
                if (b.kind == B.Catcher)
                    b.fuel = Min(4, b.fuel + dt * (Cover(b.p,1.02f) ? 0 : s.Wet ? .03f : .002f));
            }
            foreach (var h in s.players)
                if (h.online)
                {
                    Stock(h.p);
                    var i = inputs[h.id];
                    Move(h, i, dt);
                    if (h.Alive && i.action != Act.None)
                        Do(h, i);
                    i.action = Act.None;
                }
            CeilingHunters();
            Flight(dt);
            MoveShards(dt);
            s.timber.RemoveAll(t => s.elapsed - t.at > 4);
            Visitors(dt);
            Director(dt);
            foreach (var a in s.animals)
                Think(a, dt);
            s.animals.RemoveAll(a => a.hp <= 0 || a.kind!=K.HollowKing && a.age > (a.kind == K.Watcher ? 125 : 250) && a.Monster && !a.charging);
            if(s.cables.Count>0)
                foreach(var b in s.structures)
                    if(b.hp<=0 && b.kind==B.ZipPost) s.Unlink(b.postId);
            s.structures.RemoveAll(b => b.hp <= 0);
            s.drops.RemoveAll(d => (d.time -= dt) <= 0);
            s.tracks.RemoveAll(t => (t.life -= dt) <= 0);
            s.sounds.RemoveAll(c => c.at + 1.4f < s.elapsed);
            if (!s.players.Any(a => a.online && a.Alive))
                s.ended = true;
        }
        void Stock(Vector3 pos)
        {
            int index=land.CompoundAt(pos.X,pos.Z,6);
            if(index>=0 && Wilderness.KindAt(index)<Field.Fletcher)StockSite(index);
            foreach (var site in land.Near(pos, 10))
            {
                if(site.HighTower && !s.Gone(site.id))
                {
                    for(int floor=0;floor<site.Floors;floor++)
                    {
                        var loot=new Bag();
                        loot.Give(I.Scrap,2+floor);if(floor==1) loot.Give(I.Battery);
                        loot.Give(I.Wrap);loot.Give(I.Water);
                        if(floor==2){loot.Give(I.Cloth,2);loot.Give(I.Film,3);loot.Give(I.Silver);}
                        s.structures.Add(new Piece{kind=B.Chest,p=site.pos+V(1.35f,site.DeckHeight(floor),.85f),hp=110,box=loot,site=site.id});
                    }
                    s.spent[site.id]=0;continue;
                }
                if (!site.Cache || s.Gone(site.id))
                    continue;
                var bag = new Bag();
                int roll = Hash(site.id, 29, s.seed) % 100;
                if (site.kind == Node.Camp || site.kind == Node.Stash || roll < 25) bag.Give(I.Trap);
                bag.Give(I.Scrap, site.kind == Node.Stash ? 1 : 2);
                bag.Give(roll % 2 == 0 ? I.Wrap : I.Cloth, 1);
                bool rare=site.kind==Node.Ranger || site.kind==Node.Chapel || site.kind==Node.Relay || site.kind==Node.Graveyard;
                bag.Give(roll%3==0?I.Battery:roll%3==1?I.Water:I.Fiber,1);
                if(rare){bag.Give(I.Water);bag.Give(I.Scrap);}
                s.structures.Add(new Piece { kind = B.Chest, p = site.Chest, hp = 110, box = bag, site = site.id });
                s.spent[site.id] = 0;
            }
        }
        bool Clear(Vector3 p)
        {
            if (land.CaveWall(p) || land.FieldWall(p)) return false;
            if (!land.Below(p))
                foreach (var spt in land.Near(p, 3.5f))
                    if ((spt.Site || !s.Gone(spt.id)) && Wilderness.Blocks(spt, p))
                        return false;
            foreach (var b in s.structures)
                if (b.Blocks(p))
                    return false;
            return Abs(p.X) < Wilderness.Border && Abs(p.Z) < Wilderness.Border;
        }
        public float Ground(Vector3 v)
        {
            float y = s.Support(v, land.MonumentFloor(v,land.Surface(v)));
            if (land.Below(v)) return y;
            foreach (var a in land.Near(v, 3.3f))
                if(a.HighTower)
                {
                    var d=v-a.pos;
                    if(Abs(d.X)<2.65f && Abs(d.Z)<2.9f && (d.Z> -2.28f || Abs(d.X)>.62f))
                        for(int floor=0;floor<a.Floors;floor++)
                        {
                            float top=a.pos.Y+a.DeckHeight(floor);
                            if(v.Y>=top-.31f)y=Max(y,top);
                        }
                }
                else if (a.Hut && Abs(v.X - a.pos.X) <= 2.66f && Abs(v.Z - a.pos.Z) <= 2.32f)
                    y = Max(y, a.pos.Y + .07f);
                else if (D(v, a.pos) < 1.75f && (a.kind == Node.Tower || a.Summit) && v.Y > a.pos.Y + a.Platform-.32f)
                    y = Max(y, a.pos.Y + a.Platform);
            return y;
        }
        // The guest predicts motion only. Damage, supplies and combat remain host-owned.
        public float Locomotion(Hunter h, Controls c, float dt, bool authority, out bool run)
        {
            if(h.onTrain || h.inCrypt)
            {
                run=false;
                ExcursionMove(h,c,dt);
                return 0;
            }
            if(h.Riding)
            {
                run=false;
                RideStep(h,dt,authority);
                return 0;
            }
            h.remount=Max(0,h.remount-dt);
            if(!h.climbing && !h.flying && !h.freeFlight && c.action!=Act.Use && !c.menu && h.remount==0 && (Abs(c.forward)+Abs(c.side)>.25f || c.vr && ((c.fingers>>4)>0 || (c.support>>4)>0)) && h.fall<=0)
                WalkToLadder(h,c);
            if(h.climbing)
            {
                run=false;
                if(h.freeLadder) FreeClimbStep(h,c,dt,authority); else ClimbStep(h,c,dt,authority);
                return 0;
            }
            if(s.creative && h.freeFlight)
            {
                run=false;
                var free=Dir(c.yaw)*c.forward+Dir(c.yaw+PI/2)*c.side;
                if(free.LengthSquared()>1) free=Safe(free);
                h.p += free*(dt*10)+Up*((c.flyUp?1:0)-(c.flyDown?1:0))*(dt*8);
                const float edge = Wilderness.Border - .5f;
                h.p.X = Clip(h.p.X,-edge,edge);
                h.p.Z = Clip(h.p.Z,-edge,edge);
                h.p.Y = Max(h.p.Y,land.Surface(h.p));
                h.fall=0;
                h.lift=0;
                h.moving=free.LengthSquared()>.01f;
                return 0;
            }
            var v = Dir(c.yaw) * c.forward + Dir(c.yaw + PI / 2) * c.side;
            if (v.LengthSquared() > 1)
                v = Safe(v);
            h.lift = Mix(h.lift, c.crouch ? .58f : 0, Min(1, dt * 10));
            run = c.sprint && h.energy > 1 && v.LengthSquared() > .1f && !c.crouch;
            float speed = (run ? 6.4f : c.crouch ? 1.67f : 3.76f) * (h.p.Y < 0 && !land.Below(h.p) ? .58f : 1);
            v *= dt * speed * (h.web>0?.26f:1);
            if (!h.climbing && s.Weather==Sky.Hurricane && !Cover(h.p))
                v+=Dir(s.wind)*dt*(c.crouch || c.vr && c.eye.Y<1.26f ? .38f : 2.65f+1.45f*Sin(s.elapsed*2.1f));
            bool flight = Glide(h,c,dt,ref v,authority);
            if (flight){run=false;GlideTravel(h,v,dt,authority);return 0;}
            var start = h.p;
            Slide(h, v);
            float y = h.climbing ? h.p.Y : Ground(h.p);
            // Follow small changes in support going down a sill or a ramp.
            // Jump, glide and true drop physics still use the normal fall path.
            if (!flight && !h.climbing && h.fall == 0 && y < h.p.Y && h.p.Y-y <= .18f)
                h.p.Y = y;
            if (!flight) h.fall -= dt * 18;
            if(h.fall>0 && land.MonumentSolid(h.p+Up*(1.72f+h.fall*dt),.08f))h.fall=0;
            if (h.fall > 0)
                foreach (var b in s.structures)
                {
                    float ceiling = b.Top(h.p) - (b.kind == B.Footing ? .56f : .18f);
                    if (ceiling > h.p.Y + .62f && ceiling < h.p.Y + 1.8f - h.lift + h.fall * dt)
                        h.fall = 0;
                }
            h.p.Y += h.fall * dt;
            if (h.p.Y <= y)
            {
                if (authority && h.fall < -11)
                    h.Hurt((-h.fall - 11) * 6, "Fall", false);
                h.p.Y = y;
                h.flying=false;
                h.landingFromFlight=false;
                h.fall = 0;
            }
            // A fall, respawn or network correction can start inside solid geometry.
            if (!h.climbing && !Clear(h.p))
            {
                for (int ring = 1; ring <= 24; ring++)
                    for (int k = 0; k < 16; k++)
                    {
                        var q = h.p + Dir(k * Turn / 16) * (.125f * ring);
                        float floor = Ground(q);
                        if (floor > h.p.Y + .62f) continue;
                        q.Y = Max(q.Y, floor);
                        if (!Clear(q)) continue;
                        h.p = q;
                        return 0;
                    }
            }
            return flight ? 0 : D(start,h.p);
        }
        // Reconciliation must respect exactly the walls and steps used by input.
        internal void Slide(Hunter h, Vector3 v)
        {
            if (v.X == 0 && v.Z == 0) return;
            int steps = Math.Max(1, (int)Ceiling(v.Length() / .14f));
            for (int i = 0; i < steps; i++)
            {
                Step(h, V(v.X / steps, 0, 0));
                Step(h, V(0, 0, v.Z / steps));
            }
        }
        void Step(Hunter h, Vector3 offset)
        {
            if (offset == Vector3.Zero) return;
            var q = h.p + offset;
            float floor = Ground(q);
            if (floor >= h.p.Y + .62f) return;
            // The ramp can only be entered through its south opening.
            if (!h.flying && land.Portal(q) && !land.Below(h.p) && floor < h.p.Y - .7f) return;
            foreach (var b in s.structures)
            {
                float gap = b.Top(q) - h.p.Y;
                if (gap > .62f && gap < 1.95f - h.lift) return;
            }
            q.Y = Max(q.Y, floor);
            if (Clear(q)) h.p = q;
        }
        void Move(Hunter h, Controls c, float dt)
        {
            if (h.hp < 32 && h.Alive && (int)(s.elapsed / 2.4f) != (int)((s.elapsed - dt) / 2.4f))
                s.Sound(Sfx.pulse, h.Eye,h.id);
            if (h.bite > 0)
            {
                if (h.held != I.Rod || !h.Alive || D(h.p,h.bobber) > 10 || s.elapsed > h.bite + (h.vr ? 5f : 2.8f))
                { h.bite = 0; h.Say("Line went slack"); }
                else if (s.elapsed >= h.bite && s.elapsed - dt < h.bite) s.Sound(Sfx.splash,h.bobber);
            }
            h.web=Max(0,h.web-dt);
            h.notice -= dt;
            h.flash = Max(0, h.flash - dt);
            h.cool -= dt;
            h.hit -= dt;
            h.noise -= dt;
            h.actionTime -= dt;
            h.ack = c.seq;
            h.aimYaw = c.aimY;
            h.aimPitch = c.aimP;
            h.yaw = c.yaw;
            h.pitch = c.pitch;
            h.vr = c.vr;
            h.left = c.left;
            h.menu = c.menu;
            if(!c.menu)h.activeContainer=null;
            h.aiming = c.aiming;
            h.bowDraw = h.held == I.Bow && c.action != Act.Attack ? Sat(c.draw) : 0;
            h.fingers = c.fingers;
            h.support = c.support;
            h.moving = Abs(c.forward) + Abs(c.side) > .1f;
            h.eye = c.eye;
            h.hand = c.hand;
            h.off = c.off;
            if (!h.Alive)
            {
                h.zipFrom=h.zipTo=0;
                if ((h.down -= dt) <= 0)
                    h.dead = true;
                return;
            }
            if (h.reload > 0 && (h.reload -= dt) <= 0)
            {
                if(Catalog.Ranged(h.held)) Belt.Load(h,false);
            }
            bool falling = h.fall < -3.8f;
            float stride = Locomotion(h, c, dt, true, out bool run);
            int prev = (int)(h.walk / 1.82f);
            h.walk += stride;
            if (!h.climbing && !h.freeFlight && h.fall == 0 &&
                (falling || h.moving && !c.crouch && prev != (int)(h.walk / 1.82f)))
                s.Sound(h.p.Y <= 0 && !land.Below(h.p) ? Sfx.splash : falling ? Sfx.thud : Sfx.step, h.p, actor:falling ? null : h);
            if (s.creative)
            {
                h.hp = h.energy = h.water = h.food = 100;
                h.warm = 72;
                return;
            }
            h.energy = Clip(h.energy + dt * (run ? -13 : h.actionTime > 0 ? 0 : 8), 0, 100);
            h.food = Max(0, h.food - dt * (run ? .128f : .081f));
            h.water = Max(0, h.water - dt * (run ? .171f : .113f));
            bool underground=land.Below(h.p);
            if (underground) CaveEvent(h,dt);
            bool warm = false, shelter = Cover(h.p);
            foreach (var b in s.structures)
                if (D(h.p, b.p) < 4.7f && Abs(h.p.Y-b.p.Y)<3.2f)
                {
                    if (b.kind == B.Fire && b.fuel > 0)
                        warm = true;
                }
            h.sheltered = shelter && warm;
            if (h.sheltered)
                h.hp = Min(100, h.hp + dt * .45f);
            float target = 43 + 36 * s.Light + (warm ? 66 : 0) + (shelter ? 22 : 0) - (s.Wet && !shelter ? 23 : 0) - (s.Season == 2 ? 31 : 0)
                       + (h.bag[I.Coat] > 0 ? 23 : 0) + (h.bag[I.Froststone] > 0 ? 32 : 0) - h.p.Y * .25f - (h.p.Y < 0 && !underground ? 32 : 0);
            h.warm = Mix(h.warm, Clip(target, 0, 100), dt * (warm ? .085f : .014f));
            if (h.food <= 0 || h.water <= 0 || h.warm < 12)
                h.Hurt(dt * .67f, h.water <= 0 ? "Dehydration" : h.food <= 0 ? "Starvation" : "Hypothermia", false);
            else if (h.food > 70 && h.water > 65 && warm)
                h.hp = Min(100, h.hp + dt * .29f);
            if (h.light && (h.cell = Max(0, h.cell - dt * .127f)) <= 0)
                h.light = false;
        }
        void Grant(Hunter h, I item, int count)
        {
            if (!h.bag.Give(item, count))
            {
                Drop(h.p, item, count);
                h.Say("Pack full   /   Left on ground");
            }
            else
                h.Say("+ " + count + "  " + Catalog.Name(item));
            s.Sound(Sfx.pick, h.p);
        }
        void Drop(Vector3 p, I item, int n, bool meat = false) => s.drops.Add(new Parcel { item = item, count = n, p = p, carcass = meat });
        public void Do(Hunter h, Controls i)
        {
            int n = i.arg;
            I item = (I)n;
            var b = h.bag;
            if (!h.Alive || !i.Valid())
                return;
            if(h.Riding)
            {
                if(i.action==Act.Use) ReverseRide(h);
                return;
            }
            if(i.action==Act.Use && FieldUse(h)) return;
            if(i.action==Act.Attack && h.held==I.Camera) { Photograph(h); return; }
            if(i.action>=Act.FurnaceOre && i.action<=Act.FurnaceReturnFuel){FurnaceTransfer(h,i.action,n);return;}
            if(i.action==Act.Mount) { MakeTrophy(h,(K)n,i.rot); return; }
            if(h.onTrain || h.inCrypt) return;
            switch (i.action)
            {
                case Act.ZipBuy:
                case Act.ZipRide:
                    OperatePost(h,i);
                    break;
                case Act.MarkTrader:
                    var visitor = s.traveller;
                    if (visitor != null && visitor.id == i.visitor && visitor.change == 0 && !visitor.leaving)
                        visitor.impostor = true;
                    break;
                case Act.Jump:
                    if (s.creative && !i.vr && i.toggleFlight)
                    {
                        h.climbing = h.flying = false;
                        h.freeFlight = !h.freeFlight;
                        h.landingFromFlight = !h.freeFlight;
                        h.fall = h.lift = h.bank = 0;
                        h.remount = .35f;
                        h.Say(h.freeFlight ? "Flight on   /   SPACE up   CTRL down" : "Flight off", 2);
                        break;
                    }
                    if (h.freeFlight) break;
                    if (h.climbing)
                    {
                        h.climbing = h.freeLadder = false;
                        h.fall=-.15f;h.remount = .65f;
                        break;
                    }
                    if (h.fall == 0) h.fall = 5.3f;
                    break;
                case Act.Attack:
                    Attack(h, i);
                    break;
                case Act.Light:
                    if (b[I.Lamp] > 0 && h.cell > 0)
                    {
                        h.light = !h.light;
                        s.Sound(Sfx.latch, h.Eye);
                    }
                    else
                        h.Say("A charged flashlight is required");
                    break;
                case Act.Reload:
                    if (h.reload > 0 || h.cool > 0)
                        break;
                    if (i.vr)
                    {
                        if (item != h.held || !Catalog.Ranged(item) || Belt.Full(h) || h.climbing || Belt.Count(h) <= 0)
                            break;
                        Belt.Load(h,true);
                        h.cool = .12f;
                        s.Sound(Sfx.load, h.p, actor:h);
                        break;
                    }
                    if (Catalog.Ranged(h.held) && !Belt.Full(h) && Belt.Count(h)>0)
                    {
                        h.reload = h.held==I.Crossbow ? 1.85f : h.held==I.Single ? 1.18f : 1.5f;
                        s.Sound(Sfx.load, h.p, actor:h);
                    }
                    else
                        h.Say("No reload available");
                    break;
                case Act.Equip:
                    if (item <= 0 || item >= I.Count || b[item] == 0)
                    {
                        h.Say("Missing equipment");
                        break;
                    }
                    if(item==I.Salve || item==I.Elixir || item==I.Nightfish)
                    {
                        b[item]--;
                        if(item==I.Salve) h.hp=Min(100,h.hp+65);
                        else if(item==I.Elixir) { h.hp=Min(100,h.hp+35); h.warm=100; }
                        else { h.staminaUntil=s.elapsed+90; h.energy=100; }
                        h.Say(item==I.Nightfish ? "Nightfish / 90 seconds of stamina" : "Used "+Catalog.Name(item));
                        break;
                    }
                    if (Catalog.Tool(item))
                    {
                        h.reload = 0;
                        h.bite = 0;
                        if (h.held != item) s.Sound(Sfx.pick, h.p);
                        h.held = item;
                        h.Say(Catalog.Name(item));
                    }
                    else if (Catalog.Food(item) || item == I.Splint || item == I.Wrap || item == I.Battery)
                    {
                        if (Catalog.Produce(item))
                        {
                            h.food = Min(100,h.food+(item == I.Squash ? 28 : item == I.Corn ? 20 : 11));
                            if (item == I.Bean) h.energy = Min(100,h.energy+14);
                            if (item == I.Squash) h.water = Min(100,h.water+10);
                        }
                        if (item == I.Jerky)
                            h.food = Min(100, h.food + 34);
                        if (item == I.Tonic)
                        {
                            h.water = Min(100, h.water + 54);
                            h.energy = 100;
                            h.warm = Min(100, h.warm + 14);
                        }
                        if (item == I.Splint)
                            h.hp = Min(100, h.hp + 90);
                        if (item == I.Wrap)
                            h.hp = Min(100, h.hp + 45);
                        if (item == I.Water)
                            h.water = Min(100, h.water + 52);
                        if (item == I.Battery)
                            h.cell = 100;
                        if (item==I.Fillet || item==I.Haunch || item==I.RoastBird || item==I.Stew)
                        {
                            h.food=Min(100,h.food+(item==I.Stew ? 60 : item==I.Haunch ? 43 : item==I.RoastBird ? 24 : 25));
                            if(item==I.Stew){h.water=Min(100,h.water+24); h.warm=Min(100,h.warm+15);}
                        }
                        if (item == I.Steak || item == I.Berry)
                            h.food = Min(100, h.food + (item == I.Berry ? 2 : 36));
                        b[item]--;
                        s.Sound(item == I.Water ? Sfx.splash : Sfx.pick, h.p);
                        h.Say("Used " + Catalog.Name(item));
                    }
                    else
                        h.Say(item == I.Meat || item == I.Fish || item == I.Venison || item == I.Poultry || item == I.Dirty ? "Use a lit fire" : item == I.Coat || item == I.Vest || item == I.ScaleArmor ? "Worn automatically" : "Material or ammunition");
                    break;
                case Act.Craft:
                    if (n >= Catalog.Recipes.Length)
                        break;
                    var recipe = Catalog.Recipes[n];
                    if (!s.creative && s.day<Catalog.Unlock(recipe.item))
                    {
                        h.Say("Available day "+Catalog.Unlock(recipe.item)); break;
                    }
                    if (!s.AtBench(h))
                    {
                        h.Say("Stand next to a workbench");
                        break;
                    }
                    if (!b.CanCraft(recipe) && b.Pay(recipe.cost,false))
                        h.Say("Pack full");
                    else if (b.Pay(recipe.cost))
                        { Grant(h, recipe.item, recipe.count); if (h.held==I.IronAxe && b[I.IronAxe]==0) h.held=I.SteelAxe;
                          if (h.held==I.Pickaxe && b[I.Pickaxe]==0) h.held=I.IronPick; }
                    else
                        h.Say("Need " + Catalog.Cost(recipe.cost));
                    break;
                case Act.Place:
                    if (n < 0 || n >= Catalog.Plans.Length || (B)n == B.Roof || (B)n==B.Stand || (B)n==B.Trophy)
                        break;
                    var part = s.Preview(h, land, (B)n, i.rot, out string error);
                    if (error != "")
                    {
                        h.Say(error);
                        break;
                    }
                    if (b.Pay(s.PlacementCost(part)))
                    {
                        if(part.kind==B.ZipPost) part.postId=s.serial++;
                        s.structures.Add(part);
                        s.Sound(Sfx.build, part.p);
                        h.Say("Built " + Catalog.Plans[n].name);
                    }
                    break;
                case Act.Use:
                    Use(h);
                    break;
                case Act.Drop:
                case Act.Deposit:
                case Act.Withdraw:
                case Act.StoreStack:
                case Act.TakeStack:
                    if (item <= 0 || item >= I.Count)
                        return;
                    var chest = s.CacheFocus(h,land)?.box;
                    if(chest!=null && (i.action==Act.StoreStack || i.action==Act.TakeStack))
                    {
                        Bag from=i.action==Act.StoreStack?b:chest,to=from==b?chest:b;
                        int count=Math.Min(99,from[item]);
                        if(to.Give(item,count)) {from[item]-=count;s.Sound(Sfx.pick,h.p);}
                        else h.Say("No room for this stack");
                    }
                    if (i.action == Act.Drop && b[item] > 0)
                    {
                        b[item]--;
                        var spot=h.p + Dir(h.yaw)*1.4f;
                        spot.Y=Ground(spot);
                        var at = Abs(spot.Y-h.p.Y)<1 ? spot : h.p;
                        Drop(at,item,1);
                        s.Sound(Sfx.thud,at);
                    }
                    if (chest != null && i.action == Act.Deposit && b[item] > 0 && chest.Fits(item, 1, 24))
                    {
                        chest[item]++;
                        b[item]--;
                        s.Sound(Sfx.pick,h.p);
                    }
                    if (chest != null && i.action == Act.Withdraw && chest[item] > 0 && b.Give(item))
                    {
                        chest[item]--;
                        s.Sound(Sfx.pick,h.p);
                    }
                    if (b[h.held] == 0)
                        { h.held = I.None; h.bite = 0; }
                    break;
                case Act.Repair:
                case Act.Upgrade:
                case Act.Salvage:
                    var piece = s.Target(h);
                    if (piece == null || piece.site != 0)
                        break;
                    if (i.action == Act.Salvage)
                    {
                        if (piece.Indestructible) { h.Say("Iron wall  /  Unbreakable"); break; }
                        if (!Catalog.Axe(h.held)) { h.Say("Equip an axe to dismantle"); break; }
                        if (h.cool > 0) break;
                        if (piece.kind == B.Furnace && (piece.open || piece.fuel > 0 || piece.oreQueued>0 || piece.woodQueued>0 || piece.ironReady>0)) { h.Say("Collect the iron first"); break; }
                        if (piece.box?.Slots > 0) { h.Say("Empty the cache first"); break; }
                        h.strike = piece.p;
                        s.Sound(Sfx.fracture, piece.p, actor:h);
                        h.actionTime = .4f;
                        h.cool = .45f;
                        if(piece.kind==B.ZipPost) s.Unlink(piece.postId);
                        s.structures.Remove(piece);
                        var cost = Catalog.Plans[(int)piece.kind].cost;
                        for (int j=0;j<cost.Length;j+=2)
                            if (cost[j+1] >= 2) Grant(h,(I)cost[j],cost[j+1]/2);
                        h.Say("Dismantled " + Catalog.Plans[(int)piece.kind].name);
                        break;
                    }
                    if (i.action == Act.Repair && b[I.Wood] > 0 && piece.hp < piece.MaxHP)
                    {
                        piece.hp = Math.Min(piece.hp + 80, piece.MaxHP);
                        b[I.Wood]--;
                        h.Say("Repaired");
                    }
                    else if (i.action == Act.Upgrade && piece.kind == B.Wall && piece.level < 3 && b[I.Rock] >= 12)
                    {
                        b[I.Rock] -= 12;
                        piece.level = 3;
                        piece.hp = piece.MaxHP;
                        h.Say("Stone reinforcement / " + piece.hp + " HP");
                        s.Sound(Sfx.build,piece.p);
                    }
                    else if (i.action == Act.Upgrade && piece.level < 4 && b[piece.UpgradeItem] >= piece.UpgradeCost)
                    {
                        b[piece.UpgradeItem] -= piece.UpgradeCost;
                        piece.level++;
                        piece.hp = piece.MaxHP;
                        h.Say(piece.Grade + " / " + piece.hp + " HP");
                        s.Sound(Sfx.build,piece.p);
                    }
                    else
                        h.Say(i.action==Act.Repair ? "Repair needs 1 timber and a damaged piece" : piece.level==4 ? "Fully reinforced" : piece.kind==B.Wall && piece.level<3 ? "Reinforce with 12 stone or use "+piece.UpgradeCost+" "+Catalog.Name(piece.UpgradeItem) : "Upgrade needs "+piece.UpgradeCost+" "+Catalog.Name(piece.UpgradeItem));
                    break;
            }
        }
        Vector3 LadderFoot(Vector3 center,Vector3 front)
        {
            var p=land.Walk(center-front*1.94f);
            p.Y=s.Support(V(p.X,center.Y,p.Z),p.Y);
            return p;
        }
        void ClimbStep(Hunter h,Controls c,float dt,bool authority)
        {
            float speed=c.vr && Abs(c.climb)>.01f ? c.climb*3.5f : c.forward*2.28f;
            float y=Clip(h.p.Y+speed*dt,h.climbBase,h.landing.Y);
            var target=Vector3.Lerp(h.ladder,h.landing,Ease(Sat(1-(h.landing.Y-y)/.98f)));
            target.Y=y;
            var offset=target-h.p;
            float travel=offset.Length(), limit=dt*5.6f;
            float oldY=h.p.Y;
            h.p=travel>limit ? h.p+offset*(limit/travel) : target;
            if(authority && (int)(h.p.Y*3)!=(int)(oldY*3)) s.Sound(Sfx.step,h.p, actor:h);
            h.fall=0;
            if(travel<=limit && (speed>0 && y>=h.landing.Y || speed<0 && y<=h.climbBase))
                h.climbing=false;
        }
        void WalkToLadder(Hunter h, Controls c)
        {
            TryFreeLadder(h,c);
        }
        void Climb(Hunter h, Vector3 center, float height, int rotation)
        {
            var n=-Dir(rotation*PI/2);
            var line=center+n*(height>10?2.08f:height>3?1.96f:1.88f);
            MountFree(h,line,n,center.Y,center.Y+height);
        }
        void Use(Hunter h)
        {
            if (h.climbing)
            {
                h.climbing = false;
                h.remount=.35f;
                return;
            }
            if (s.FacingTrader(h)) { Trade(h); return; }
            Stock(h.p);
            var t = s.Look(h, land);
            var b = h.bag;
            if(t.glider>0)
            {
                if(!b.Give(I.Glider)){h.Say("Make room in your pack");return;}
                s.spent[Spot.TowerGliderId(t.glider-1)]=0;h.held=I.Glider;h.landingFromFlight=false;
                h.Say("Glider equipped / Step off the platform",5);s.Sound(Sfx.pick,h.p);return;
            }
            if (t.mate != null)
            {
                t.mate.cause = "";
                t.mate.hp = 37;
                t.mate.down = 0;
                t.mate.Say("Revived by " + h.name);
                s.Sound(Sfx.pick, h.p);
                return;
            }
            if (t.loot != null)
            {
                if (!b.Give(t.loot.item, t.loot.count))
                {
                    h.Say("Pack full");
                    return;
                }
                s.drops.Remove(t.loot);
                s.Sound(Sfx.pick, h.p);
                h.Say("+ " + t.loot.count + " " + Catalog.Name(t.loot.item));
                if (t.loot.carcass)
                    Grant(h, I.Hide, t.loot.count >= 8 ? 4 : t.loot.count >= 5 ? 2 : 1);
                return;
            }
            if (t.creek)
            {
                if (b[I.Dirty] + b[I.Water] < (b[I.Canteen] > 0 ? 8 : 3))
                    Grant(h, I.Dirty, 1);
                else
                    h.Say("Water capacity reached");
                return;
            }
            var o = t.piece;
            if (o != null)
            {
                if (Catalog.Trap(o.kind)) { WorkTrap(h,o);return; }
                if (o.Door)
                {
                    if (o.open && s.players.Any(m => m.online && o.Blocks(m.p, .3f, true)))
                    {
                        h.Say("Clear the doorway");
                        return;
                    }
                    o.open = !o.open;
                    s.Sound(Sfx.creak, o.p);
                }
                if (o.kind == B.Lantern) { o.open = !o.open; s.Sound(Sfx.latch,o.p); }
                if (Catalog.Bed(o.kind))
                {
                    if (h.held != I.Sickle || b[I.Sickle] <= 0) { h.Say("Equip a sickle to farm"); return; }
                    if (o.fuel >= 180) { o.fuel = 0; Grant(h,Catalog.Crop(o.kind),o.kind==B.BeanBed?6:o.kind==B.Garden?4:3); }
                    else if (o.fuel == 0) { o.fuel = 1; s.Sound(Sfx.rustle,o.p); h.Say("Planted / Rain helps it grow"); }
                    else if (o.fuel > 0 && b[I.Dirty] > 0) { b[I.Dirty]--; o.fuel = Min(180,o.fuel+60); s.Sound(Sfx.splash,o.p); }
                    else h.Say("Bring creek water or wait");
                }
                if(o.kind==B.Chest || o.kind==B.Furnace)h.activeContainer=o;
                if (o.kind == B.Chest)
                {
                    o.open = true;
                    int stop=Field.CacheId(0)-o.site;
                    if(stop>=0 && stop<land.Stops.Length)h.discoveries.Add(stop);
                    s.Sound(Sfx.latch, o.p);
                }
                if (o.kind == B.Catcher)
                {
                    if (o.fuel >= 1 && b.Give(I.Water))
                    {
                        o.fuel--;
                        s.Sound(Sfx.splash,o.p);
                        h.Say("Collected rainwater");
                    }
                    else
                        h.Say("Barrel empty or pack full");
                }
                if(o.kind==B.Furnace){h.Say("Open furnace to load ore and timber");return;}
                if (o.kind == B.Fire)
                {
                    I raw = Catalog.Raw(b);
                    if (o.fuel > 0 && raw != I.None)
                    {
                        b[raw]--;
                        Grant(h, raw==I.Fish?I.Fillet:raw==I.Poultry?I.RoastBird:raw==I.Venison?I.Haunch:I.Steak, 1);
                        o.fuel -= 6;
                        s.Sound(Sfx.hiss, o.p);
                    }
                    else if (o.fuel > 0 && b[I.Dirty] > 0)
                    {
                        b[I.Dirty]--;
                        Grant(h, I.Water, 1);
                        o.fuel -= 3;
                        s.Sound(Sfx.hiss, o.p);
                    }
                    else if (b[I.Wood] > 0 && o.fuel < 850)
                    {
                        o.fuel += 212;
                        b[I.Wood]--;
                        h.Say("Fire fed");
                        s.Sound(Sfx.creak, o.p);
                    }
                    else
                        h.Say("Bring timber, meat or creek water");
                }
                return;
            }
            var z = t.s;
            if (z.id == 0)
                return;
            if (z.Tree)
            {
                if (Catalog.Axe(h.held) && h.vr)
                    h.Say("Raise the axe, then swing");
                else if (Catalog.Axe(h.held))
                    Chop(h, z);
                else
                    h.Say("Equip a hatchet");
                return;
            }
            if (z.Site)
            {
                if (z.kind >= Node.Mill || z.kind == Node.Cave)
                {
                    Explore(h,z);
                    return;
                }
                if (t.ladder) return; // All ladders are entered by movement or a VR rung grip.
                if (!s.Gone(z.id))
                {
                    Grant(h, I.Scrap, 1 + (int)(R() * 3));
                    Grant(h,R()<.5f?I.Wrap:I.Water,2);
                    s.spent[z.id] = 0;
                }
                h.Say(z.kind == Node.Chapel ? "HYMN BOARD    /    COUNTY LINE\n\nAll the pews face the road. Nobody sits with their back\nto the tree line anymore." : z.kind == Node.Relay ? "DISPATCH    /    02.18\n\nWe took down the repeater last Monday. The calls from\nthe ridge are coming in on a dead wire." : z.kind == Node.Graveyard ? "RUBBING   /   E. ROSS\n\nI came to count the graves. There is a new one by the path.\nThe stone is warm." : Catalog.Notes[Hash(z.id, 9, s.seed) % Catalog.Notes.Length], 10);
                return;
            }
            s.spent[z.id] = 0;
            Grant(h, z.kind == Node.Berry ? I.Berry : z.kind == Node.Sticks ? I.Stick : z.kind == Node.Fiber ? I.Fiber : z.kind == Node.Log ? I.Wood : I.Rock, z.kind == Node.Log || z.kind == Node.Berry ? 2 : 3);
        }
        void CaveEvent(Hunter h,float dt)
        {
            if ((h.drip -= dt)>0) return;
            var cave = land.CaveAt(h.p);
            float z = h.p.Z-cave.pos.Z;
            h.drip = 7 + 8*R();
            var sound = land.Chamber(cave,R()<.5f?-1:1,Clip(z+R()*14-7,1,27));
            s.Sound(z<6 ? Sfx.creak : R()<.34f ? Sfx.breath : R()<.54f ? Sfx.rasp : Sfx.step,sound);
            if (z<6 || s.Gone(cave.id)) return;
            // A visible ceiling lure gets priority over a random den on the same tick.
            if(s.day<3 && z>=31)
                foreach(var lure in land.MineAt(cave).lures)
                    if(!s.spent.ContainsKey(lure.id) && D(h.p,lure.p)<=1.55f)return;
            s.silence=5;
            if (!s.animals.Any(a=>a.kind==K.Burrower && D(a.p,cave.pos)<38) && (z>17 || R()<.36f))
            {
                var nest=land.Chamber(cave,0,z<16 ? 17 : 26);
                if (D(nest,h.p)>4) Den(nest,PI);
            }
        }
        void Explore(Hunter h, Spot z)
        {
            if (s.Gone(z.id))
            {
                h.Say(z.kind + " / Picked clean");
                return;
            }
            s.spent[z.id] = 0;
            if(z.kind==Node.Dispatch || z.kind==Node.SearchCamp || z.kind==Node.Wreck || z.kind==Node.SurveyPost)
            {
                Grant(h,I.Scrap,1);Grant(h,I.Wrap,1);
            }
            switch (z.kind)
            {
                case Node.Waterworks:
                    h.water=100; Grant(h,I.Water,3); s.Sound(Sfx.splash,z.pos);
                    break;
                case Node.Wreck:
                    Grant(h,I.Battery,1); Grant(h,I.Scrap,2);
                    h.Say("MILE 14   /   The engine is cold. The radio is still warm.",6);
                    break;
                case Node.Circle:
                    Grant(h,I.Tonic,2); s.silence=12; s.Sound(Sfx.mimic,h.p-Dir(h.yaw)*3);
                    h.Say("There are eleven stones. Twelve shadows.",6);
                    break;
                case Node.Dispatch:
                    Grant(h,I.Lamp,1); Grant(h,I.Battery,3); s.Sound(Sfx.pick,z.pos);
                    h.Say("DISPATCH   /   Look for the tallest aerial. Two gliders on the upper deck.",7);
                    break;
                case Node.SearchCamp:
                    Grant(h,I.Splint,1); Grant(h,I.Cloth,4);
                    h.Say("SEARCH LOG   /   The missing hikers all signed back in last night.",7);
                    break;
                case Node.Logging:
                    Grant(h,I.Wood,4); Grant(h,I.Stick,3); s.Sound(Sfx.creak,z.pos);
                    break;
                case Node.Orchard:
                    Grant(h,I.Berry,5); Grant(h,I.Water,1); s.Sound(Sfx.rustle,z.pos);
                    break;
                case Node.SurveyPost:
                    Grant(h,I.Glass,1); Grant(h,I.Ore,1);
                    h.Say("SURVEY   /   On the tenth night, do not use a light in the open.",7);
                    break;
                case Node.Spring:
                    h.water = 100;
                    Grant(h,I.Water,2);
                    s.Sound(Sfx.splash,z.pos);
                    break;
                case Node.Mill:
                    Grant(h,I.Wood,5);
                    Grant(h,I.Stick,2);
                    s.Sound(Sfx.creak,z.pos);
                    break;
                case Node.Kiln:
                    if (h.bag[I.Rock] >= 3)
                    {
                        h.bag[I.Rock] -= 3;
                        Grant(h,I.Scrap,3);
                    }
                    else Grant(h,I.Scrap,1);
                    s.Sound(Sfx.hiss,z.pos);
                    break;
                case Node.Apiary:
                    h.food = Min(100,h.food+42);
                    Grant(h,I.Tonic,2);
                    break;
                case Node.Infirmary:
                    h.hp = 100;
                    Grant(h,I.Splint,1);
                    break;
                case Node.Fishery:
                    Grant(h,I.Rod,1);
                    Grant(h,I.Jerky,3);
                    break;
                case Node.Shrine:
                    s.silence = 9;
                    s.Sound(Sfx.breath,z.pos);
                    Grant(h,I.Scrap,2);
                    h.Say("OFFERING   /   The whistle\n\nA loud whistle means distance. When it fades,\nlook for the brim of a hat nearby.",9);
                    break;
                case Node.Cave:
                    Grant(h,I.Rock,8);
                    Grant(h,I.Scrap,2);
                    s.Sound(Sfx.rasp,h.p - Dir(h.yaw)*2);
                    s.silence=6;
                    break;
            }
        }
        internal static Vector3 ChopPoint(Hunter h, Spot z) =>
            z.pos + Up * Clip(h.Eye.Y - z.pos.Y - .47f, .38f, 1.55f) - Dir(Angle(z.pos-h.p)) * z.Radius;
        void Chop(Hunter h, Spot z)
        {
            if (h.cool > 0) return;
            if (D(h.p,z.pos) > 2.25f) { h.Say("Step closer to the trunk",.6f); return; }
            if (land.Below(h.p))
                return;
            int left = s.spent.TryGetValue(z.id, out int n) ? n : 6;
            if (left <= 0)
                return;
            int power = h.held == I.SteelAxe ? 3 : h.held == I.IronAxe ? 2 : 1;
            h.strike = ChopPoint(h, z);
            h.cool = h.vr ? .27f : .53f - .04f * power;
            h.actionTime = .43f;
            h.noise = 2;
            s.Sound(Sfx.axe, h.strike, actor:h);
            s.spent[z.id] = left = System.Math.Max(0, left - power);
            if (left == 0)
            {
                Grant(h, I.Stick, 2);
                Grant(h, I.Wood, 3);
                s.timber.Add(new Timber { tree = z, yaw = Angle(z.pos - h.p), at = s.elapsed + .21f });
                s.Sound(Sfx.timber, z.pos);
            }
            else
                h.Say("Timber    /    " + ((left + power - 1) / power) + " more hit" + (left <= power ? "" : "s"), 1);
        }
        // Intersect the tracked blade segment with a trunk cylinder or rock sphere.
        // The host chooses the nearest resource, validates reach and charges one hit.
        public static Spot BladeContact(Run s, Wilderness land, Hunter h, Controls c)
        {
            Vector3 a=h.p+c.bladeFrom, sweep=c.bladeTo-c.bladeFrom;
            bool tree=Catalog.Axe(h.held);
            if (!c.vr || sweep.LengthSquared()<.009f || sweep.LengthSquared()>.4f ||
                Vector3.Distance(c.bladeTo,c.hand)>.77f || Vector3.Distance(c.bladeFrom,c.hand)>.99f ||
                Vector3.Distance(c.hand,c.eye)>1.45f || land.Below(h.p)) return default;
            float best=2;
            Spot hit=default;
            foreach (var z in land.Near(h.p,3))
            {
                if ((tree ? !z.Tree : z.kind!=Node.Rock) || s.Gone(z.id) || D(h.p,z.pos)>2.25f) continue;
                var diff=z.pos+Up*.32f-a;
                var axis=sweep;
                if (tree) { axis.Y=0; diff.Y=0; }
                float u=Sat(Vector3.Dot(diff,axis)/Max(.00001f,axis.LengthSquared()));
                var point=a+u*sweep;
                if (u>=best || (diff-axis*u).Length()>z.Radius+.215f || point.Y<z.pos.Y-.12f ||
                    s.structures.Any(b=>b.Blocks(point,.09f) || b.InsideSlab(point) || b.Blocks((h.Eye+point)*.5f,.08f))) continue;
                hit=z;
                best=u;
            }
            return hit;
        }
        void Attack(Hunter h, Controls i)
        {
            if (h.cool > 0 || h.reload > 0 || h.climbing)
                return;
            I item = h.held;
            if(h.web>0 && (item==I.Knife || item==I.Sickle))
            { h.web=0; h.cool=.36f; h.actionTime=.4f; s.Sound(Sfx.rustle,h.p, actor:h); h.Say("Cut free");return; }
            bool melee = Catalog.Melee(item);
            if (item == I.Rod) { Fish(h,i); return; }
            if (Catalog.Pick(item) || item == I.Sickle)
            {
                bool mine=Catalog.Pick(item);
                if (mine && land.Below(h.p) && land.VeinTarget(s,h,out var vein))
                {
                    if(Catalog.HardOre(vein.item) && item!=I.IronPick)
                    { h.Say("Requires iron pickaxe");return; }
                    int remaining=s.spent.TryGetValue(vein.id,out int hp) ? hp : vein.Hits;
                    h.strike=vein.p; h.cool=h.vr ? .3f : .55f; h.actionTime=.42f;
                    s.Sound(Sfx.fracture,vein.p, actor:h);
                    s.spent[vein.id]=remaining=Math.Max(0,remaining-(item==I.IronPick && !Catalog.HardOre(vein.item)?2:1));
                    if (remaining>0) h.Say(Catalog.Name(vein.item)+" / "+remaining+" more hits");
                    else { Grant(h,vein.item,vein.amount); s.Sound(Sfx.pick,vein.p); }
                    return;
                }
                var node=i.vr && mine ? BladeContact(s,land,h,i) : s.Look(h,land).s;
                if(node.id!=0 && (mine ? node.kind==Node.Rock : node.kind==Node.Berry || node.kind==Node.Fiber) && D(h.p,node.pos)<2.65f)
                {
                    int left=s.spent.TryGetValue(node.id,out int hits)?hits:mine?3:1;
                    if(left<=0) return;
                    h.strike=node.pos+Up*.35f; h.cool=i.vr ? .27f : .55f; h.actionTime=.42f;
                    s.Sound(mine?Sfx.fracture:Sfx.rustle,node.pos, actor:h);
                    s.spent[node.id]=--left;
                    if (left>0) h.Say("Rock / "+left+" more hits");
                    else if (mine) { if(Hash(node.id,781,s.seed)%6==0) Grant(h,I.Ore,1);Grant(h,I.Rock,3); }
                    else Grant(h,node.kind==Node.Berry?I.Berry:I.Fiber,node.kind==Node.Berry ? 3 : 7);
                    return;
                }
            }
            if (melee && !Catalog.Axe(item) && h.energy < 6)
                return;
            if (!melee && item != I.Bow && !Catalog.Ranged(item))
                return;
            if (item == I.Bow && h.bag[I.Arrow] <= 0)
            {
                h.Say("Out of arrows");
                return;
            }
            if (Catalog.Ranged(item) && Belt.Loaded(h)<=0)
            {
                h.Say(i.vr ? "Pull "+Catalog.Name(Belt.Ammo(item))+" from belt to weapon" : "Reload first");
                return;
            }
            float range = melee ? item==I.Pike ? 4.25f : item == I.Spear ? 3.82f : 2.8f : Catalog.Scatter(item) ? 24 : item==I.Lever ? 79 : item==I.TrailRifle ? 64 : 120;
            Vector3 eye = i.vr ? h.p + i.hand : h.Eye, dir = i.vr ? Dir(i.aimY, i.aimP) : Dir(h.yaw, h.pitch);
            if (i.vr && Catalog.Ranged(item))
                eye += Dir(i.aimY, i.aimP + PI / 2) * (item == I.Rifle ? .174f : .081f);
            if (item == I.Bow)
            {
                h.bag[I.Arrow]--;
                h.cool = .72f;
                h.noise = 1.2f;
                h.actionTime = .4f;
                s.arrows.Add(new Shaft { owner = h.id, tip = eye, velocity = dir * (31 + 59 * i.draw) + Up * (3.05f * i.draw),
                    remaining = 44 + 102 * i.draw, damage = 26 + 49 * i.draw });
                s.Sound(Sfx.bow, eye, actor:h);
                return;
            }
            if(item==I.Crossbow)
            {
                Belt.Change(h,-1);
                h.cool=.88f; h.noise=1.8f; h.actionTime=.4f;
                s.arrows.Add(new Shaft{owner=h.id,tip=eye,velocity=dir*102+Up*1.7f,remaining=109,damage=85});
                s.Sound(Sfx.bow,eye,actor:h);
                return;
            }
            Beast hit = null;
            float close = range;
            foreach (var a in s.animals)
            {
                if (a.hp <= 0)
                    continue;
                float height = a.Height;
                var dv = a.p + Up * (a.Lift + height * .74f) - eye;
                float d = Vector3.Dot(dv, dir), radius = Max(.29f, Min(.84f, height * .49f));
                if (melee)
                {
                    d = D(h.p, a.p);
                    if (d > range || Abs(dv.Y) > 2.7f || Vector3.Dot(Safe(V(dv.X, 0, dv.Z)), Dir(h.yaw)) < .28f)
                        continue;
                }
                else if (d <= 0 || (dv - dir * d).Length() > radius + (Catalog.Scatter(item) ? d * .069f : .08f))
                    continue;
                if (d < close)
                {
                    close = d;
                    hit = a;
                }
            }
            if (melee && hit != null && !Visible(eye, hit.p+Up*(hit.Lift+hit.Height*.63f))) hit=null;
            if (melee && hit == null && Catalog.Axe(item))
            {
                // VR melee comes from controller velocity, including ordinary arm motion.
                // An explicit salvage action is the only way to remove a piece in VR.
                if (!i.vr && !h.vr && s.Target(h) != null)
                {
                    Do(h, new Controls { action = Act.Salvage });
                    return;
                }
                var z = i.vr ? BladeContact(s,land,h,i) : s.Look(h, land).s;
                if (z.id != 0 && z.Tree)
                {
                    Chop(h, z);
                    return;
                }
            }
            if (i.vr && hit==null && (Catalog.Axe(item) || Catalog.Pick(item))) return;
            if (Catalog.Gun(item)) Belt.Change(h,-1);
            h.strike = Vector3.Zero;
            if (melee && (!Catalog.Axe(item) || hit != null))
                h.energy = Max(0,h.energy - 6);
            h.actionTime = .4f;
            h.cool = melee ? item==I.Pike || item==I.Club ? .74f : Catalog.Axe(item) || item == I.Spear ? .58f : .35f :
                item==I.TrailRifle ? .34f : item==I.Lever ? .49f : .8f;
            h.flash = melee ? 0 : .12f;
            h.noise = h.flash > 0 ? 8 : 1.2f;
            s.Sound(melee ? Sfx.thud : Sfx.gun, eye, actor:h);
            if (hit == null)
                return;
            if (!melee)
                for (float t = .5f; t < close - .4f; t += .35f)
                {
                    var p = eye + dir * t;
                    if (Impact(p)) return;
                }
            Damage(hit, item==I.Club ? 29 : item==I.Pike ? 51 : item==I.TrailRifle ? 48 : item==I.Lever ? 76 :
                item==I.Single ? 89 : item == I.Shotgun ? 98 : item == I.Rifle ? 110 : item == I.Spear ? 36 : item == I.SteelAxe ? 49 : item == I.IronAxe ? 34 : item == I.Axe ? 22 : 17,h);
            h.Say(hit.hp <= 0 ? hit.Monster ? "The woods fall silent" : "Game down" : "Hit", 1.3f);
        }
        void Damage(Beast a, float amount, Hunter attacker=null)
        {
            if (a.hp <= 0)
                return;
            a.hp -= amount;
            if(a.Monster)
            {
                int bit=1<<(int)a.kind;
                if(attacker!=null) attacker.woundedSpecies|=bit;
                if(a.hp<=0)
                {
                    s.hunted|=bit;
                    Drop(a.p+Dir(a.yaw)*.42f,I.Soul,1);
                    Drop(a.p-Dir(a.yaw)*.45f,Field.Trophy(a.kind),1);
                }
            }
            a.alert = 9;
            a.hurt = .28f;
            LocalCue(a.hp <= 0 && a.Monster ? BattleCry(a.kind) : a.Monster ? Sfx.rasp : Sfx.grunt, VoiceAt(a), .38f);
            if (a.hp <= 0)
            {
                LocalCue(Sfx.thud, a.p, .2f);
                if (!a.Monster)
                    s.drops.Add(new Parcel { p = a.p, item = a.kind==K.Turkey ? I.Poultry : a.kind==K.Buck || a.kind==K.Elk || a.kind==K.Moose ? I.Venison : I.Meat, carcass = true, species = a.kind, yaw = a.yaw,
                        count = a.kind == K.Moose || a.kind == K.BrownBear ? 12 : a.kind == K.Elk || a.kind == K.BlackBear ? 9 : a.kind == K.Buck || a.kind == K.Boar ? 6 : 3 });
                else
                    Drop(a.p, I.Scrap, 1);
            }
        }
    }
}

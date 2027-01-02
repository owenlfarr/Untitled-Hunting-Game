using System;
using System.Linq;
using System.Numerics;
using static Ridge.M;
using static Ridge.Geo;
using static System.MathF;
namespace Ridge
{
    public sealed partial class View
    {
        // Foot targets follow a critically damped spring. Ground contact uses the
        // same terrain sampler as the simulation. Poses never move the camera.
        readonly Vector3[] soles = new Vector3[12], velocities = new Vector3[12];
        internal Spot[] titleTrees;
        internal float titleNight;
        float frameDt, focus, sight=18, precipitation, cloud, mist, muffling;
        bool snowing;
        public float HearthVolume { get; private set; }
        public float RainVolume => snowing ? 0 : .16f * precipitation * (1-.84f*muffling);
        public Vector4 caveVolume;
        public Vector3 nearPeak,secondPeak;
        void ReflectionPeaks()
        {
            float first=1500*1500,second=first;
            nearPeak=secondPeak=V(0,-1000,0);
            foreach(var crest in land.Summits)
            {
                float d=Vector3.DistanceSquared(eye,crest);
                if(d<first)
                {
                    secondPeak=nearPeak; second=first;
                    nearPeak=crest; first=d;
                }
                else if(d<second) { secondPeak=crest; second=d; }
            }
        }
        readonly System.Collections.Generic.List<Piece> roofs = new System.Collections.Generic.List<Piece>();
        readonly System.Collections.Generic.List<Spot> sites = new System.Collections.Generic.List<Spot>();

        void WeatherFrame(Run run, Wilderness map, bool menu)
        {
            var cave = map.CaveAt(eye);
            caveVolume = new Vector4(cave.pos,cave.id==0 ? 0 : 1);
            bool falling = !menu && (run.Wet || run.Weather==Sky.Snow);
            if (falling) snowing=run.Weather==Sky.Snow;
            precipitation = Sat(precipitation + (falling ? frameDt/7 : -frameDt/5));
            mist = Sat(mist + (run.Weather==Sky.Mist ? frameDt : -frameDt)/6);
            cloud = Max(.7f*precipitation,.57f*mist);
            roofs.Clear(); sites.Clear();
            if (precipitation <= 0) { muffling=0; return; }
            foreach (var b in run.structures)
                if ((b.Slab || b.kind==B.Stand || b.kind==B.Ramp) && D(eye,b.p)<15) roofs.Add(b);
            foreach (var site in map.Near(eye,16))
                if (site.Hut || site.kind==Node.Tower) sites.Add(site);
            muffling=Mix(muffling,Sheltered(eye)?1:0,1-Exp(-frameDt*5));
        }
        internal bool Sheltered(Vector3 point)
        {
            foreach (var roof in roofs)
                if (roof.Top(point) >= point.Y-.05f) return true;
            foreach (var site in sites)
                if (site.RoofOver(point)) return true;
            return land.UnderMonument(point) || caveVolume.W>0 && land.Below(point);
        }
        public readonly Vector3[] joints = new Vector3[12];
        readonly Vector3[] anchors = new Vector3[12], footGoals = new Vector3[12];
        readonly bool[] stepping = new bool[12];
        Vector3 Foot(int id, Vector3 home, Hunter h)
        {
            // Friction pins the loaded foot. Once the pelvis moves outside its
            // support area the free foot is accelerated towards a new contact.
            float FloorAt(Vector3 p)
            {
                p.Y = h.p.Y;
                float y = state.Support(p, land.Surface(p));
                return y + .074f;
            }
            home.Y = Max(FloorAt(home), h.p.Y + .07f);
            if (h.climbing || h.Riding || Abs(h.fall) > 1.2f)
            {
                anchors[id] = home;
                stepping[id] = false;
                return PlantFoot(id, home + Up * .17f);
            }
            if (Vector3.DistanceSquared(home, anchors[id]) > .97f)
            {
                anchors[id] = home;
                stepping[id] = false;
            }
            var travel = home - anchors[id];
            if (!stepping[id] && D(home, anchors[id]) > .215f && (!stepping[id ^ 1] || D(home, anchors[id]) > .56f))
            {
                stepping[id] = true;
                footGoals[id] = home + Safe(travel) * .162f;
            }
            if (!stepping[id])
                return PlantFoot(id, anchors[id]);
            var goal = footGoals[id];
            goal.Y = Max(FloorAt(goal), h.p.Y + .07f);
            float left = D(soles[id], goal);
            var result = PlantFoot(id, goal + Up * Min(.131f, left * .73f));
            if (left < .079f)
            {
                stepping[id] = false;
                anchors[id] = goal;
            }
            return result;
        }
        static Vector3 Bend(Vector3 a, Vector3 b, Vector3 hint, float upper, float lower)
        {
            var diff = b - a;
            float d = Max(.001f, diff.Length());
            var axis = diff / d;
            var plane = Safe(hint - axis * Vector3.Dot(hint, axis));
            float along = Clip((upper * upper - lower * lower + d * d) / (2 * d), 0, d);
            return a + axis * along + plane * Sqrt(Max(.0002f, upper * upper - along * along));
        }
        int cachedSeason = -1;
        Vector3 PlantFoot(int id, Vector3 target)
        {
            if (Vector3.DistanceSquared(soles[id], target) > .92f)
            {
                soles[id] = target;
                velocities[id] = Vector3.Zero;
            }
            float dt = frameDt;
            while (dt > 0)
            {
                float h = Min(.007f, dt);
                dt -= h;
                velocities[id] += ((target - soles[id]) * 680 - velocities[id] * 49) * h;
                soles[id] += velocities[id] * h;
            }
            soles[id].Y = Max(soles[id].Y, land.Surface(soles[id]) + .062f);
            return soles[id];
        }
        public Action worldComplete;
        public bool leftHand, blur; Matrix4x4 lastPose; I prior;
        public float squeeze, auxSqueeze, crimson;
        public Matrix4x4? supportPose;
        Geo Glove(bool left, float t, int bits = 0)
        {
            int phase = (int)Round(Sat(t) * 8);
            bits &= 15;
            return Get("glove" + phase + left + bits, () => Art.Hand(left, phase / 8f, bits == 0 ? -1 : (bits & 3) / 3f, (bits & 4) != 0));
        }
        public void Begin(Run run, Wilderness map, Hunter h, float now, bool menu, bool quest, bool zoom)
        {
            if (land != map || cachedSeason != run.Season || mobile!=quest)
            {
                foreach (var g in tiles.Values)
                    release?.Invoke(g);
                tiles.Clear();
                foreach(var pair in silhouettes.Values)
                {
                    release?.Invoke(pair.shade);
                }
                silhouettes.Clear();
                landmarks.Clear();
                foreach(var site in map.Sites) if(TallSite(site.kind)) landmarks.Add(site);
                foreach (var grove in groves.Values)
                    release?.Invoke(grove.geo);
                groves.Clear();
                cachedSeason = run.Season;
            }
            frameDt = Clip(now - time, 0, .08f);
            state = run;
            surveyor = h;
            animationTime = run.elapsed;
            impact = Sat(h.hit * 2);
            land = map;
            time = now;
            title = menu;
            mobile = quest;
            eye = menu ? V(-1.44f, 2.94f, .41f) : h.Eye + Up * (h.Alive ? 0 : -.99f);
            dir = menu ? Dir(.035f * Sin(time * .063f), .034f) : Dir(h.yaw, h.pitch);
            light = menu ? Mix(.91f,.075f,titleNight) : Sat(run.Light + Max(0, run.lightning) * 2.8f);
            WeatherFrame(run,map,menu);
            if (xr) ReflectionPeaks();
            clock = run.clock;
            if (zoom) sight = h.held==I.Glass ? 19 : h.held==I.Rifle ? 18 : 37;
            focus = menu ? 0 : Sat(focus + (zoom ? frameDt/.17f : -frameDt/.14f));
            fov = Mix(67,sight,Ease(focus));
            float over = cloud;
            float gold = Sat(1 - Abs(light - .54f) * 2.18f);
            int top = Blend(Blend(0x04061a, 0x4a86b4, light), 0x7b8989, over * (.05f + .95f * light));
            int horizon = Blend(Blend(Blend(0x111831, 0xe3e7da, light), 0xffb067, gold), 0x9da5a3, over * (.05f + .95f * light));
            sky = RGB(top);
            haze = RGB(horizon);
            star = Safe(V(.397f, .194f + .44f * (menu ? 0 : Abs(Sin(clock * .0087f))), .9f));
            fog = (quest ? 174 : 260) * (.53f + .47f * light) * (1-Max(.59f*mist,.31f*precipitation));
            crimson = !menu && run.BloodMoon ? Ease(Sat(Min(clock-360,run.NightEnd-clock)/18)) : 0;
            if (crimson>0)
            {
                fog=Mix(fog,Min(fog,39),crimson);
                sky=Vector3.Lerp(sky,RGB(0x100411),crimson);
                haze=Vector3.Lerp(haze,RGB(0x310f17)+RGB(0xed281b)*Max(0,run.lightning)*2,crimson);
                light*=1-.46f*crimson;
            }
            fire = V(0, -1000, 0);
            lantern = beacon = fire;
            firePower = 0;
            foreach (var b in run.structures)
                if (b.kind==B.Beacon && Vector3.DistanceSquared(b.p,eye)<Vector3.DistanceSquared(beacon,eye))
                    beacon=b.p+Up*2.76f;
                else if (b.kind == B.Lantern && !b.open && Vector3.Distance(b.p,eye)<Vector3.Distance(lantern,eye))
                    lantern=b.p+Up*.47f;
                else if ((b.kind==B.Fire || b.kind==B.Furnace) && b.fuel > 0 && Vector3.Distance(b.p,eye)<Vector3.Distance(fire,eye))
                {
                    fire = b.p + Up * .72f;
                    firePower = .42f + .026f * Sin(now * 13);
                }
            HearthVolume = firePower>0 ? Sat(1-Vector3.Distance(fire,eye)/9) : 0;
            if (run.traveller != null && run.traveller.change < .65f &&
                Vector3.Distance(run.traveller.p,eye) < Vector3.Distance(lantern,eye))
                lantern = run.traveller.p + Up*1.02f + Dir(run.traveller.yaw+.74f)*.55f;
            if (menu && xr)
            {
                fire = land.Point(-2.99f,2.7f)+Up*.53f;
                firePower = .59f+.034f*Sin(time*9);
                lantern = land.Point(-.29f,1.94f)+Up*1.21f;
            }
            flash = !menu && h.light ? 1 : 0;
            beam = dir;
            beamOrigin = eye;
            if (!menu && h.held == I.Torch)
            {
                fire = eye + dir * .61f;
                firePower = .84f;
            }
            if (!menu && h.flash > 0)
            {
                fire = eye + dir * .83f;
                firePower = 1.32f * Sat(h.flash / .11f);
            }
        }
        internal Session party;
        public void Render(Hunter h, int plan, int rot, float drawStrength, bool zoom, bool pack, Vector3? wrist = null, Matrix4x4? aimPose = null, K trophySpecies=K.Hollow)
        {
            World();
            if(!title && h.vr && state.FieldGripPoint(h,land,out var fieldHandle) &&
               Vector3.Distance(fieldHandle,h.Eye)<5)
            {
                Blob(fieldHandle,0xe4ba67,.085f,.085f,.085f,6);
            }
            if(title && titleTrees!=null)
                foreach(var tree in titleTrees)Put(plant(tree,false),tree.pos,tree.yaw,tree.scale);
            if (title && xr) Campsite();
            foreach(var rider in state.players)
                if(rider.online && rider.Riding && rider.Alive && D(eye,rider.p)<85) Trolley(rider,rider.id==h.id);
            foreach (var m in state.players)
                if (m.online && m.id != h.id && !m.dead)
                    Body(m, false, party?.PresentedPlayer(m));
            worldComplete?.Invoke();
            if (title)
                return;
            if (precipitation>0)
                Rain();
            if (!h.Alive)
                return;
            if (h.Riding && !h.vr) return;
            if (plan >= 0 && !h.Riding)
            {
                string error;var b=plan==(int)B.Trophy?state.TrophyPreview(h,land,trophySpecies,rot,out error):state.Preview(h,land,(B)plan,rot,out error);
                Put(b.kind==B.Ladder?LadderMesh(b):b.kind==B.Trophy?TrophyMesh(b):part(b.kind, false), b.p, b.rot * PI / 2, 1, error == "" ? 6 : 7);
            }
            float hit = Sat(h.actionTime / .4f), load = Sin(Sat(h.reload / 1.5f) * PI);
            var head = TR(eye, h.yaw, -h.pitch);
            bool gun = Catalog.Ranged(h.held);
            bool bow = h.held == I.Bow;
            bool spear = Catalog.Spear(h.held);
            var pos = gun ? V(.186f, -.264f, .419f) : bow ? V(-.191f + .127f * drawStrength, -.108f, .552f + drawStrength * .107f) :
                spear ? V(.2f, -.182f, .42f) : V(.295f, -.268f, .498f);
            float recoil = Sat(h.flash / .12f);
            pos.Y += Sin(h.walk * 3.3f) * .008f + .004f * Sin(time * 2.1f) - load * .127f;
            pos.X += Cos(h.walk * 1.65f) * .008f;
            float arc = (Catalog.Melee(h.held)) ? Sin(hit * PI) : 0;
            if (spear)
                pos.Z += .39f * arc;
            else
                pos.X -= arc * .214f;
            if (gun)
                pos.Z -= recoil * .086f;
            float pitch = gun ? -recoil * .119f : bow ? 0 : spear ? -.08f : Catalog.Melee(h.held) || h.held == I.Torch ? .31f + arc * .94f : 0;
            var mat = TR(pos, gun || spear ? -.126f : bow ? .074f : -.25f, pitch, bow ? -.17f : -.045f - load * .94f + .2f * arc) * head;
            if (!h.vr && (Catalog.Axe(h.held) || Catalog.Pick(h.held) || h.held==I.Sickle) && hit > 0)
            {
                float u = 1-hit;
                float windup = Sin(PI * Sat(u / .51f));
                float follow = Sin(PI * Sat((u-.49f)/.51f));
                float contact = Ease(Sat((u-.17f)/.32f)) * (1-Ease(Sat((u-.57f)/.43f)));
                var gripPoint = Vector3.Transform(V(.29f+.21f*windup,-.27f+.3f*windup,.49f-.19f*windup-.06f*follow),head);
                var target = h.strike == Vector3.Zero ? eye + dir * 1.26f - Up*.23f : h.strike;
                var rotation = TR(Vector3.Zero,h.yaw+.57f*windup-.22f*contact,.31f-h.pitch-.93f*windup+contact*.99f,-.42f*windup+.31f*contact);
                var handle = target - Vector3.TransformNormal(V(0,.405f,.25f),rotation);
                rotation.Translation = Vector3.Lerp(gripPoint,handle,contact) - Up*(.084f*follow) - dir*(follow*.039f);
                mat = rotation;
                if (h.strike != Vector3.Zero && u > .48f)
                    for (int n=0;n<8;n++)
                    {
                        float t = (u-.48f)*.67f;
                        var chip = target + (Dir(n*2.4f)*2 - dir*1.26f + Up*(1+n*.31f))*t - Up*(7*t*t);
                        Blob(chip,Art.Honey,.014f,.033f,.01f);
                    }
            }
            bool dominantLeft = h.vr ? leftHand : bow;
            if (h.vr)
            {
                mat = aimPose ?? TR(h.p + h.hand, h.yaw, -h.pitch);
                mat.Translation = h.p + h.hand;
                if (gun)
                    mat = TR(V(0, 0, -recoil * .021f), 0, -recoil * .036f) * mat;
                Body(h, true);
                if (h.strike != Vector3.Zero && h.actionTime > .19f && (Catalog.Axe(h.held) || Catalog.Pick(h.held)))
                {
                    float age = .43f - h.actionTime;
                    for (int n=0; n<7; n++)
                        Blob(h.strike + (Dir(n*2.4f)*1.75f + Up*(.55f+.39f*n))*age - Up*(8*age*age),
                            Catalog.Pick(h.held) ? Art.Iron : Art.Honey, .013f,.026f,.011f);
                }
                if (pack)
                    Draw(Get("pack", Art.Pack), TR(h.p + h.off, h.yaw, .13f));
            }
            if (zoom && !h.vr && (!gun || h.held == I.Rifle))
                return;
            if (!h.vr && zoom)
                mat = TR(V(0, -.123f, .41f - recoil * .052f), 0, -recoil * .1f) * head;
            if (h.held==I.Glider && !h.climbing && !h.Riding && !pack)
            {
                Wing(h);
                if (!h.vr) return;
            }
            bool free = h.Riding || h.held==I.Glider || h.climbing || h.held == I.None || h.vr && pack;
            if (!free)
            {
                Draw(tool(h.held), mat);
                if (h.held == I.Rod && h.bite > 0)
                {
                    var bob = h.bobber + Up * (state.elapsed >= h.bite ? .08f*Sin(time*23) : .018f*Sin(time*4));
                    Rod(Vector3.Transform(V(0,.63f,1.74f),mat),bob,.004f,Art.Bone);
                    Blob(bob,0xff4d26,.06f,.082f,.06f,5);
                }
                if (blur && (h.actionTime > 0 || h.reload > 0) && prior == h.held && frameDt < .07f)
                {
                    float travel = Vector3.DistanceSquared(mat.Translation, lastPose.Translation);
                    if ((travel > .0011f || Abs(mat.M21 - lastPose.M21) > .13f) && travel < .09f)
                    {
                        // One trailing silhouette instead of three full tool redraws.
                        if (frameDt < .025f)
                            Draw(tool(h.held), Matrix4x4.Lerp(mat, lastPose, .31f), 9);
                    }
                }
                prior = h.held;
                lastPose = mat;
            }
            var gripLocal = gun ? V(.015f, -.037f, -.012f) : bow ? V(-.014f, -.041f, 0) : h.held == I.Glass ? V(.079f, -.01f, 0) : V(.012f, -.01f, 0);
            float side = dominantLeft ? -1 : 1; // Local palm normal is -Y. Roll it towards the opposite hand.
            var grip = TR(gripLocal, 0, h.vr ? 0 : gun ? .125f : spear ? 0 : -.45f, side * (h.vr ? -1.38f : gun ? .69f : 1.28f)) * mat;
            if (!free || h.vr)
                Draw(Glove(dominantLeft, h.vr ? free ? squeeze : Max(gun ? .61f : .72f, squeeze) : 1, h.vr ? h.fingers & 15 : 0), grip);
            var nock = Vector3.Transform(V(.021f, .022f, -.278f - (h.vr ? .374f : .254f) * drawStrength), mat);
            var aux = TR(gun ? V(-.017f, -.017f + load * .08f, .347f - load * .24f) : spear ? V(-.012f, -.026f, .32f) : V(-.07f, -.01f, 0), 0, 0, -1.68f) * mat;
            if (bow)
                aux = TR(nock + V(.034f, -.013f, -.022f), h.yaw, -h.pitch, -1.21f);
            if (h.vr)
            {
                aux = supportPose ?? TR(h.p + h.off, h.yaw, -h.pitch);
                aux = TR(Vector3.Zero, 0, 0, side * 1.38f) * aux;
                aux.Translation = h.p + h.off;
                if (drawStrength > .01f)
                    nock = aux.Translation;
            }
            bool twoHands = gun || bow || spear || h.held == I.Glass;
            if (twoHands && !free || h.vr)
                Draw(Glove(!dominantLeft, h.vr ? auxSqueeze : .82f, h.vr ? h.support & 15 : 0), aux);
            if (h.vr && gun && !free && !pack && !h.menu)
                ShowAmmo(h, mat, aux);
            if (bow && !free)
            {
                for (int sign = -1; sign <= 1; sign += 2)
                    Rod(Vector3.Transform(V(0, sign * .816f, -.278f), mat), nock, .0034f, Art.Bone);
                if (h.bag[I.Arrow] > 0)
                {
                    var axis = Safe(Vector3.Transform(V(.022f, .022f, .08f), mat) - nock);
                    var arrow = nock + axis * .827f;
                    Rod(nock, arrow, .007f, Art.Honey);
                    Rod(arrow - axis * .048f, arrow, .014f, Art.Iron);
                    Rod(nock + axis * .045f, nock + axis * .117f, .012f, Art.Rust);
                }
            }
            if (h.held==I.Crossbow && !free) CrossbowString(mat,h);
            if (Catalog.Gun(h.held) && !free)
                Muzzle(mat, h);
            if (!h.vr && !free)
            {
                Rod(Vector3.Transform(V(.33f * side, -.36f, .14f), head), grip.Translation, .069f, Sleeve(h));
                if (twoHands)
                    Rod(Vector3.Transform(V(-.32f * side, -.402f, .12f), head), aux.Translation, .065f, Sleeve(h));
            }
        }
        void CrossbowString(Matrix4x4 mat,Hunter h)
        {
            Vector3 At(float x,float y,float z)=>Vector3.Transform(V(x,y,z),mat);
            float seat=h.bolt>0 ? -.028f : .405f;
            for(int side=-1;side<=1;side+=2)
                Rod(At(side*.53f,.076f,.407f),At(0,.087f,seat),.004f,Art.Bone);
            if(h.bolt==0)return;
            Rod(At(0,.089f,seat),At(0,.089f,.625f),.008f,Art.Honey);
            Rod(At(0,.089f,.61f),At(0,.089f,.694f),.014f,Art.Iron);
        }
        void Muzzle(Matrix4x4 mat, Hunter h)
        {
            var p = Vector3.Transform(V(0, .081f, .965f), mat);
            if (h.flash > 0)
            {
                float a = h.flash / .12f;
                Blob(p, 0xffb343, .089f * a, .104f * a, .146f * a, 5);
                Blob(p, 0xffeb9d, .038f, .043f, .197f, 5);
            }
            if (h.actionTime > 0 && h.actionTime < .36f)
            {
                float age = .4f - h.actionTime;
                for (int i = 0; i < 4; i++)
                {
                    float size = (.023f + age * .069f) * Sat(h.actionTime * 12);
                    Blob(p + V(Sin(i + age * 6) * age * .134f, age * (.45f + i * .21f), age * .22f), i % 2 == 0 ? 0x8d8c82 : 0xb2aea3, size, size * 1.38f, size, 4);
                }
            }
        }
        public void MenuRay(Vector3 start, Vector3 end)
        {
            Rod(start, end, .0019f, 0xffb354);
            Blob(start, Art.Ink, .035f,.04f,.047f);
        }
        static int Sleeve(Hunter h) => h.bag[I.Coat] > 0 ? 0x92613a : h.id % 2 == 0 ? Art.Pine : Art.Rust;
        void Rain()
        {
            bool snow = snowing;
            for (int j = 0; j < (int)((mobile ? 46 : 142)*precipitation); j++)
            {
                var p = eye + V((Rand(j, 8, 45) - .5f) * 16, 4.9f - (Rand(j, 12, 5) * 10 + time * (snow ? 1.72f : 14)) % 10, (Rand(11, j, 5) - .5f) * 16);
                if (xr && Vector3.Dot(p-eye,dir) < -.71f) continue;
                if (Sheltered(p)) continue;
                if (state.Weather==Sky.Hail)
                    Blob(p,0xade0ff,.043f,.045f,.043f);
                else if (snow)
                    Blob(p, 0xeae7df, .021f, .025f, .021f);
                else
                {
                    var tip = p + (state.Weather==Sky.Hurricane ? Up*.36f-Dir(state.wind)*.56f : V(.063f,.41f,.041f));
                    if (!Sheltered(tip)) Rod(p,tip,.008f,0x9caeb4);
                }
            }
        }
        readonly System.Collections.Generic.Dictionary<int,Geo> rods = new System.Collections.Generic.Dictionary<int,Geo>();
        void Rod(Vector3 a, Vector3 b, float radius, int color, int mode=0)
        {
            var d = b - a;
            float len = d.Length();
            if (len < .0001f)
                return;
            if (!rods.TryGetValue(color,out var rod))
            {
                rod = new Geo();
                rod.Tube(Vector3.Zero,Vector3.UnitZ,1,.87f,color,7);
                art["rod"+color] = rod;
                rods.Add(color,rod);
            }
            Draw(rod,
                Matrix4x4.CreateScale(radius, radius, len) * TR(a, Angle(d), -Asin(Clip(d.Y / len, -1, 1))),mode);
        }
        void Wing(Hunter h)
        {
            float course=h.flying ? h.glideYaw : h.yaw;
            var axis=Dir(course+PI/2);
            var center=h.Eye+Dir(course)*.49f-Up*.34f;
            var a=h.vr ? h.p+h.hand : center+axis*.31f;
            var b=h.vr ? h.p+h.off : center-axis*.31f;
            var top=h.Eye+Up*.64f;
            Draw(Get("deltaWing",Art.WingFrame),TR(top,course,.03f*Sin(time*4),h.flying ? -.4f*h.bank : 0));
            Rod(a,b,.027f,Art.Iron);
            Rod(a,top,.02f,Art.Iron);
            Rod(b,top,.02f,Art.Iron);
            if (!h.vr)
            {
                Draw(Glove(false,1),TR(a,course,0,-1.31f));
                Draw(Glove(true,1),TR(b,course,0,1.31f));
                Rod(a,h.Eye+axis*.27f-Up*.39f,.063f,Sleeve(h));
                Rod(b,h.Eye-axis*.27f-Up*.39f,.063f,Sleeve(h));
            }
        }
        readonly Geo[] rangerHeads=new Geo[4], rangerJackets=new Geo[3];
        void Body(Hunter m, bool self = false, Hunter presented = null)
        {
            bool timed = presented != null && !ReferenceEquals(m,presented);
            if (timed) m = presented;
            if (!self && m.strike != Vector3.Zero && m.actionTime > .05f && m.actionTime < .24f &&
                (Catalog.Axe(m.held) || Catalog.Pick(m.held)) && D(eye,m.strike) < 32)
            {
                float age = .24f - m.actionTime;
                for (int i=0; i<6; i++)
                    Blob(m.strike + (Dir(i*2.4f)*1.7f + Up*(.5f+i*.46f))*age - Up*(8*age*age),
                        Catalog.Pick(m.held) ? Art.Iron : Art.Honey, .018f,.036f,.014f);
            }
            if (!self && m.held==I.Glider && !m.climbing && !m.Riding) Wing(m);
            int jacket = Sleeve(m);
            var origin = m.p + (m.vr ? V(m.eye.X, 0, m.eye.Z) : Vector3.Zero);
            if (self && m.vr)
                origin -= Dir(m.yaw) * Mix(.145f, .268f, Ease(Sat((1.59f-m.eye.Y)/.5f)));
            var frame = TR(origin, m.yaw, m.Alive ? 0 : 1.38f);
            Vector3 At(float x, float y, float z) => Vector3.Transform(V(x, y, z), frame);
            float tall = m.vr ? Clip(m.eye.Y, 1.06f, 2.04f) : 1.66f - m.lift;
            var shoulder = At(0, tall - .28f, -.056f);
            if (!self)
            {
                if(!m.climbing && !m.Riding && m.fall==0) Shadow(m.p,.4f,.61f);
                int face=(m.id-1)&3,style=m.bag[I.Coat]>0 ? 2 : m.id&1;
                var head=rangerHeads[face] ??= Art.RangerHead(face);
                var coat=rangerJackets[style] ??= Art.RangerJacket(jacket);
                Draw(head,TR(At(0,tall,0),m.yaw,-Clip(m.pitch,-.63f,.63f)*.65f));
                Draw(coat,TR(At(0,tall,0),m.yaw,m.Alive ? 0 : 1.38f));
                Draw(Get("pack", Art.Pack), TR(At(0, tall - .401f, -.242f), m.yaw));
            }
            else Rod(At(0, tall - .79f, -.09f), shoulder, .219f, jacket);
            if (m.bag[I.Coat] > 0)
            {
                Rod(At(0,tall-.86f,-.07f),shoulder,.25f,jacket);
                Blob(At(0,tall-.287f,-.064f),0xd7bd8c,.285f,.089f,.218f);
                Rod(At(0,tall-.82f,.183f),At(0,tall-.335f,.172f),.015f,Art.Bark);
            }
            if (m.bag[I.ScaleArmor]>0)
            {
                Draw(Get("troutMail",()=>{
                    var g=new Geo();
                    g.Box(Vector3.Zero,.46f,.47f,.12f,0x253937);
                    for(int i=0;i<5;i++) for(int j=0;j<5;j++)
                        g.Ball(V((i-2)*.085f+.019f*(j%2),(j-2)*.082f,.075f),.053f,.073f,.029f,
                            (i+j)%3==0 ? 0x9bdbc9 : 0x529693,5,3);
                    return g;
                }),TR(At(0,tall-.522f,.188f),m.yaw));
            }
            else if (m.bag[I.Vest] > 0)
            {
                Draw(Get("cuirass",()=>{var g=new Geo();g.Box(Vector3.Zero,.442f,.414f,.118f,0x353d3a);
                    for(int r=0;r<3;r++)g.Box(V(0,r*.12f-.12f,.07f),.378f,.09f,.033f,0x64706b);
                    return g;}),TR(At(0,tall-.522f,.188f),m.yaw));
                for(int side=-1;side<=1;side+=2)
                    Rod(At(side*.14f,tall-.25f,-.16f),At(side*.14f,tall-.35f,.24f),.047f,0x333832);
            }
            bool pc = !m.vr && !self && m.Alive && !m.climbing && !m.Riding && m.held != I.Glider;
            bool left = m.left ^ (pc && m.held == I.Bow);
            Vector3 support = default;
            var desktop = pc ? PcPose(m, timed ? 0 : Max(0, animationTime-state.elapsed), out support) : default;
            for (int j = -1; j <= 1; j += 2)
            {
                float swing = m.vr ? 0 : Sin(m.walk * 2.78f) * j * (m.moving ? .99f : .1f);
                var hip = At(j * .104f, tall - .774f, -.057f);
                var foot = At(.14f * j, .097f, swing * .243f);
                if (!m.vr)
                    foot.Y = Max(foot.Y - .062f, land.Surface(foot) + .062f) + Max(0, Cos(m.walk * 2.78f) * j) * .082f;
                if (m.vr)
                    foot = Foot(m.id * 2 + (j == 1 ? 1 : 0), foot, m);
                var knee = Bend(hip, foot, Dir(m.yaw), .47f, .455f);
                Rod(hip, knee, .111f, 0x3a4141);
                Rod(knee, foot, .091f, 0x404541);
                Draw(Get("boot",Art.HikingBoot), TR(foot,m.yaw));
                var hand = m.vr ? m.p + ((j == 1) ^ m.left ? m.hand : m.off) : At(j * .25f, tall - .75f, .24f - .19f * swing);
                if(m.Riding && !m.vr)
                {
                    var end=state.Post(m.zipTo);
                    var axis=end==null ? m.yaw : Angle(end.p-m.p);
                    hand=m.p+Up*1.82f+Dir(axis)*.35f+Dir(axis+PI/2)*(.305f*j);
                }
                if (pc) hand = ((j == 1) ^ left) ? desktop.Translation : support;
                var top = At(j * .222f, tall - .268f, 0);
                var elbow = Bend(top, hand, At(.45f * j, -1, -.67f) - origin, .343f, .314f);
                if (self)
                {
                    int slot = j == 1 ? 6 : 0;
                    joints[slot] = top;
                    joints[slot + 1] = elbow;
                    joints[slot + 2] = hand;
                    joints[slot + 3] = hip;
                    joints[slot + 4] = knee;
                    joints[slot + 5] = foot;
                }
                Rod(top, elbow, .091f, jacket);
                Rod(elbow, hand, .068f, jacket);
                Blob(elbow, jacket, .078f, .082f, .078f);
                if (!self)
                {
                    if (m.vr)
                    {
                        bool primary = (j == 1) ^ m.left;
                        int bits = primary ? m.fingers : m.support;
                        Draw(Glove(j < 0, ((bits >> 4) & 7) / 4f, bits & 15), TR(Vector3.Zero,0,0,-j*1.38f) * TR(hand,primary ? m.aimYaw : m.yaw, primary ? -m.aimPitch : 0));
                    }
                    else if(!m.Riding) Blob(hand, Art.Bark, .061f, .068f, .064f);
                    if (!m.Riding && m.held!=I.Glider && ((j == 1) ^ left))
                    {
                        var pose = pc ? desktop : TR(hand, m.vr ? m.aimYaw : m.yaw, m.vr ? -m.aimPitch : -m.pitch);
                        Draw(tool(m.held), pose);
                        if(m.held==I.Crossbow) CrossbowString(pose,m);
                        if (Catalog.Gun(m.held))
                            Muzzle(pose, m);
                        if (pc && m.held == I.Bow)
                        {
                            for (int end = -1; end <= 1; end += 2)
                                Rod(Vector3.Transform(V(0,end*.816f,-.278f), pose), support, .004f, Art.Bone);
                            if (m.bowDraw > .01f && m.bag[I.Arrow] > 0)
                            {
                                var dir = Safe(Vector3.Transform(V(0,.018f,.08f),pose)-support);
                                Rod(support,support+dir*.827f,.007f,Art.Honey);
                                Rod(support+dir*.78f,support+dir*.827f,.014f,Art.Iron);
                            }
                        }
                    }
                }
            }
        }
    }
}

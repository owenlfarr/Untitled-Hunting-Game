using System;
using System.Collections.Generic;
using System.Numerics;
using static System.MathF;
namespace Ridge
{
    public static class M
    {
        public const float Turn = PI * 2;
        public static float Sat(float x) => Min(1, Max(0, x));
        public static float Mix(float a, float b, float t) => a + (b - a) * t;
        public static float Ease(float t) => t * t * (3 - 2 * t);
        public static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        public static Vector3 Up = Vector3.UnitY;
        public static Vector3 Dir(float yaw, float pitch = 0) => V(Sin(yaw) * Cos(pitch), Sin(pitch), Cos(yaw) * Cos(pitch));
        public static float Angle(Vector3 v) => Atan2(v.X, v.Z);
        public static float D(Vector3 a, Vector3 b) => Sqrt((a.X - b.X) * (a.X - b.X) + (a.Z - b.Z) * (a.Z - b.Z));
        public static float Delta(float a, float b) => Atan2(Sin(b - a), Cos(b - a));
        public static float Clip(float a, float lo, float hi) => Min(hi, Max(lo, a));
        public static Vector3 Safe(Vector3 v) => v.LengthSquared() < .00001f ? Vector3.Zero : Vector3.Normalize(v);
        public static Matrix4x4 TR(Vector3 p, float y = 0, float x = 0, float z = 0, float s = 1) =>
            Matrix4x4.CreateScale(s) * Matrix4x4.CreateFromYawPitchRoll(y, x, z) * Matrix4x4.CreateTranslation(p);
        public static int Hash(int a, int b, int seed)
        {
            unchecked
            {
                uint h = (uint)(a * 168129413 + b * 54715371 + seed * 795353);
                h = (h ^ (h >> 16)) * 0x7feb352du;
                h = (h ^ (h >> 15)) * 0x846ca68bu;
                return (int)((h ^ (h >> 16)) & 2147483647);
            }
        }
        public static float Rand(int a, int b, int seed) => Hash(a, b, seed) / 2147483648f;
    }
    public enum I
    {
        None, Axe, Bow, Knife, Rifle, Shotgun, Glass, Torch, Arrow, Round, Shell, Wood, Rock, Stick, Fiber, Berry, Hide, Scrap, Cloth, Meat, Steak, Water, Dirty, Wrap, Coat, Battery, Lamp, Trap, Canteen, Spear, Maul, Saber, Jerky, Tonic, Vest, Splint, Hammer, Rod, IronAxe, SteelAxe, Pickaxe, Sickle, Ore, Sulfur, Iron, Fish, Fillet, Poultry, RoastBird, Venison, Haunch, Stew, Corn, Bean, Squash, Glider, Diamond, Scales, ScaleArmor, Froststone, Hardwood, Herb, Obsidian, Crystal, Coal, Silver, Reed, Venom, Marshfish, Relic, Artifact, Moonflower, Ghostcap, Resin, Nightfish, Soul, StarMetal, Camera, Film, Salve, Elixir, HollowTrophy, WhistlerTrophy, WatcherTrophy, MimicTrophy, BurrowerTrophy, LongmanTrophy, SilbonTrophy, MothmanTrophy, WendigoTrophy, WechugeTrophy, RakerTrophy, BellwetherTrophy, WidowTrophy, WardenTrophy, TempestTrophy, HollowKingTrophy, HidebehindTrophy, IronPick, Crossbow, Bolt, Pike, Club, TrailRifle, Lever, Single, Lockwork, Count
    }
    public enum B
    {
        Fire, Floor, Wall, Window, Door, Roof, Ramp, Fence, Chest, Bench, Catcher, Spikes, Stand, Snare, Footing, Frame, Gate, Lantern, Garden, Furnace, HalfFloor, QuarterFloor, Rail, Wicket, BeanBed, SquashBed, Beacon, ZipPost, Ladder, Trophy, FishPot, Loop, SpikeMat, Tripwire
    }
    public enum K
    {
        Buck, Elk, BlackBear, Coyote, Turkey, Rabbit, Squirrel, Wolf, Fox, Boar, BrownBear, Moose, MountainLion, Badger, Hollow, Whistler, Watcher, Mimic, Burrower, Longman, Silbon, Mothman, Wendigo, Wechuge, Raker, Bellwether, Widow, Warden, Tempest, HollowKing, Hidebehind
    }
    public enum Node
    {
        Pine, Oak, Birch, Rock, Berry, Sticks, Fiber, Log, Cabin, Tower, Camp, Cave, Marker, Ranger, Shed, Chapel, Relay, Graveyard, Stash, Drop, Carcass, Mill, Spring, Apiary, Kiln, Infirmary, Fishery, Shrine, Waterworks, Wreck, Circle, Dispatch, SearchCamp, Logging, Orchard, SurveyPost, Firewatch, CellTower
    }
    public enum Act
    {
        None, Use, Attack, Equip, Craft, Place, Repair, Upgrade, Reload, Drop, Deposit, Withdraw, Light, Climb, Jump, Salvage, MarkTrader, ZipBuy, ZipRide, Mount, StoreStack, TakeStack, FurnaceOre, FurnaceFuel, FurnaceTake, FurnaceReturnOre, FurnaceReturnFuel
    }
    public enum Sky
    {
        Clear, Mist, Rain, Wind, Storm, Snow, Hurricane, Hail, Quake
    }
    public enum Sfx
    {
        step, axe, thud, splash, bow, gun, load, pick, build, whistle, scream, twig, grunt, thunder, howl, breath, mimic, chirp, hiss, roar, fracture, impact, chime, creak, rasp, pulse, latch, rustle, timber, wings, call
    }
    public class Recipe
    {
        public I item; public int count; public bool bench; public int[] cost;
        public Recipe(I i, int n, bool b, params int[] req)
        {
            item = i;
            count = n;
            bench = true;
            cost = req;
        }
        public string Label => Catalog.Name(item) + (count > 1 ? " x" + count : "");
    }
    public class Blueprint
    {
        public string name; public int[] cost; public int life;
        public Blueprint(string s, int h, params int[] req)
        {
            name = s;
            life = h;
            cost = req;
        }
    }
    public static class Catalog
    {
        static readonly string[] items = { "Empty", "Hatchet", "Longbow", "Field knife", "Rifle", "Shotgun", "Binoculars", "Pitch torch", "Arrow", "Cartridge", "Shell", "Timber", "Stone", "Stick", "Fiber", "Blackberry", "Pelt", "Scrap", "Cloth", "Raw meat", "Roast", "Drinking water", "Creek water", "Bandage", "Hide coat", "Battery", "Flashlight", "Jaw trap", "Canteen", "Hunting spear", "War hammer", "Machete", "Dried venison", "Berry cordial", "Plate vest", "Trauma kit", "Claw hammer", "Fishing rod", "Iron axe", "Steel axe", "Pickaxe", "Sickle", "Iron ore", "Sulfur", "Iron bar", "Trout", "Grilled trout", "Raw fowl", "Roast fowl", "Venison", "Seared venison", "Hunter stew", "Sweet corn", "Snap beans", "Squash", "Hang glider", "Diamond", "Fish scales", "Scale armor", "Froststone", "Hardwood", "Healing herb", "Obsidian", "Peak crystal", "Coal", "Silver", "River reed", "Venom", "Marsh bass", "Cursed relic", "Old artifact", "Moonflower", "Ghost mushroom", "Black resin", "Nightfish", "Soul fragment", "Meteor iron", "Film camera", "Camera film", "Moon salve", "Ghost tonic", "Hollow trophy", "Whistler trophy", "Watcher trophy", "Mimic trophy", "Burrower trophy", "Longman trophy", "Silbon trophy", "Mothman trophy", "Wendigo trophy", "Wechuge trophy", "Raker trophy", "Bellwether trophy", "Widow trophy", "Warden trophy", "Tempest trophy", "HollowKing trophy", "Hidebehind trophy", "Iron pickaxe", "Crossbow", "Bolt", "Boar spear", "Stone club", "Trail rifle", "Lever carbine", "Break shotgun", "Lockwork" };
        public static string Name(I i) => items[(int)i];
        public static string Cost(int[] c)
        {
            var s = "";
            for (int n = 0; n < c.Length; n += 2)
                s += (n > 0 ? "  /  " : "") + c[n + 1] + " " + items[c[n]];
            return s;
        }
        const int w = (int)I.Wood, r = (int)I.Rock, t = (int)I.Stick, f = (int)I.Fiber, m = (int)I.Scrap, h = (int)I.Hide, c = (int)I.Cloth;
        public static Recipe[] Recipes ={
        new Recipe(I.Bow,1,true,t,3,f,3),new Recipe(I.Arrow,3,true,t,3,r,2,f,1),
        new Recipe(I.Wrap,1,true,c,1,f,2),new Recipe(I.Torch,1,true,t,1,f,2),
        new Recipe(I.Cloth,1,true,f,3),new Recipe(I.Stick,4,true,w,1),
        new Recipe(I.Axe,1,true,t,2,r,2,f,1),new Recipe(I.Knife,1,true,t,1,r,1),
        new Recipe(I.Trap,1,true,m,2,w,1),new Recipe(I.Coat,1,true,h,2,c,2),
        new Recipe(I.Canteen,1,true,m,2,h,1),new Recipe(I.Glass,1,true,m,4,c,1),
        new Recipe(I.Spear,1,true,w,2,t,2,r,2,f,2),
        new Recipe(I.Vest,1,true,h,3,c,3,m,6),
        new Recipe(I.Jerky,2,true,(int)I.Steak,1,(int)I.Berry,2),
        new Recipe(I.Tonic,1,true,(int)I.Berry,4,(int)I.Water,1),new Recipe(I.Splint,1,true,(int)I.Wrap,2,t,2,c,1),
        new Recipe(I.Lamp,1,true,m,3,(int)I.Battery,1),new Recipe(I.Round,2,true,(int)I.Iron,1,(int)I.Sulfur,2),new Recipe(I.Shell,2,true,m,3,(int)I.Sulfur,2),
        new Recipe(I.Rifle,1,true,m,14,(int)I.Iron,7,(int)I.Glass,1,(int)I.Lockwork,1),new Recipe(I.Shotgun,1,true,m,10,w,8,(int)I.Lockwork,1,(int)I.Iron,5),
        new Recipe(I.Rod,1,true,t,3,f,4),
        new Recipe(I.IronAxe,1,true,w,4,(int)I.Iron,3),new Recipe(I.SteelAxe,1,true,(int)I.IronAxe,1,m,7,h,2,(int)I.Iron,5),
        new Recipe(I.Pickaxe,1,true,w,3,r,6,f,3),new Recipe(I.Sickle,1,true,(int)I.Iron,1,t,3,f,2),
        new Recipe(I.Stew,2,true,(int)I.Haunch,1,(int)I.Water,1,(int)I.Berry,3),
        new Recipe(I.ScaleArmor,1,true,(int)I.Scales,12,c,2,f,4),
        new Recipe(I.Battery,1,true,m,3,(int)I.Sulfur,2,(int)I.Iron,1),
        new Recipe(I.Water,1,true,(int)I.Dirty,1,c,1,r,2),
        new Recipe(I.Scrap,3,true,(int)I.Iron,1,(int)I.Sulfur,1),
        new Recipe(I.Fiber,2,true,c,1),
        new Recipe(I.Camera,1,true,m,4,(int)I.Glass,1,(int)I.Hardwood,2),
        new Recipe(I.Film,6,true,c,1,(int)I.Coal,1,(int)I.Silver,1),
        new Recipe(I.Salve,2,true,(int)I.Moonflower,1,(int)I.Herb,1,c,1),
        new Recipe(I.Elixir,2,true,(int)I.Ghostcap,1,(int)I.Water,1,(int)I.Reed,1),
        new Recipe(I.SteelAxe,1,true,(int)I.IronAxe,1,(int)I.Obsidian,2,(int)I.Resin,1,(int)I.Hardwood,2),
        new Recipe(I.Arrow,12,true,(int)I.Reed,2,(int)I.Venom,1,r,1),
        new Recipe(I.Iron,2,true,(int)I.StarMetal,1),
        new Recipe(I.IronPick,1,true,(int)I.Pickaxe,1,(int)I.Iron,4,m,3,h,1),
        new Recipe(I.Club,1,true,t,2,r,2,f,1),
        new Recipe(I.Pike,1,true,(int)I.Hardwood,1,(int)I.Iron,1,f,3),
        new Recipe(I.Crossbow,1,true,w,7,m,4,f,6,h,1),
        new Recipe(I.Bolt,4,true,t,3,m,1,f,1),
        new Recipe(I.Single,1,true,(int)I.Lockwork,1,w,6,m,4,(int)I.Iron,2),
        new Recipe(I.TrailRifle,1,true,(int)I.Lockwork,1,h,2,m,5,(int)I.Iron,3),
        new Recipe(I.Lever,1,true,(int)I.Lockwork,1,(int)I.Hardwood,2,m,9,(int)I.Iron,5),
        new Recipe(I.Fillet,3,true,(int)I.Marshfish,1),
        new Recipe(I.Stew,2,true,(int)I.Fillet,1,(int)I.Corn,1,(int)I.Bean,1,(int)I.Water,1)
    };
        public static Blueprint[] Plans ={
        new Blueprint("Campfire",70,w,3,r,2),new Blueprint("Floor",180,w,10),new Blueprint("Wall",160,w,9),
        new Blueprint("Window",130,w,8),new Blueprint("Door",120,w,9,t,3),new Blueprint("Roof",125,w,6,f,1),
        new Blueprint("Ramp",125,w,9),new Blueprint("Fence",85,w,3),new Blueprint("Cache",110,w,3,t,1),
        new Blueprint("Workbench",145,w,5,r,2),new Blueprint("Rain barrel",90,w,2,c,1),
        new Blueprint("Stakes",120,w,2,t,3),new Blueprint("Hunting stand",180,w,14,f,2),
        new Blueprint("Jaw trap",50,(int)I.Trap,1),new Blueprint("Foundation",240,r,11,w,8),
        new Blueprint("Doorframe",145,w,2), new Blueprint("Fence gate",100,w,4,t,1),
        new Blueprint("Oil lantern",50,m,1,f,2), new Blueprint("Corn bed",80,w,3,f,2),new Blueprint("Furnace",220,r,16,m,5,w,6),
        new Blueprint("Half floor",115,w,5),new Blueprint("Quarter floor",80,w,3),
        new Blueprint("Short fence",65,w,2),new Blueprint("Short gate",85,w,3,t,1),
        new Blueprint("Bean bed",80,w,3,f,2),new Blueprint("Squash bed",80,w,4,f,2),
        new Blueprint("Diamond beacon",440,(int)I.Diamond,20),
        new Blueprint("Zipline post",260,w,18,m,5,(int)I.Iron,3),
        new Blueprint("Ladder",110,t,6,f,2),
        new Blueprint("Trophy display",100,(int)I.Soul,1,(int)I.Hardwood,1),
        new Blueprint("Fish basket",65,t,6,f,5),
        new Blueprint("Rabbit snare",45,t,3,f,3),
        new Blueprint("Spike mat",85,w,4,t,7,f,2),
        new Blueprint("Trip line",55,t,4,f,5,m,1)
    };
        public static string[] Notes ={
        "WARDEN LOG    /    06 OCT\n\nThree deer on the salt lick. Four reflections in the creek.\nI broke camp before the sun went down.",
        "GUS,\n\nIf I whistle twice, get inside. If you hear it a third time,\nshut the door. I only know how to whistle out.",
        "SURVEY CREW    /    LINE 12\n\nWe cut a blaze into every fourth tree. This morning every\nblaze faced the other way. Even the one in the stove.",
        "MISSING    /    ELI ROSS\n\nLast seen at North Fork, wearing a rust red jacket.\nHis brother says he still answers on channel six.",
        "TOWER TRANSCRIPT    /    02:17\n\n'Stay where I can see you.'\n'Which one of you said that?'\n[Carrier open for nine minutes.]",
        "HUNTER'S ALMANAC    /    Back cover\n\nThe tall thing hates the lamp. The one among the trees\nonly moves once you look away. Take turns watching.",
        "FIELD TAPE    /    SIDE B\n\nThe animal made no tracks until it stood up. After that\nit wore the same boots as my father.",
        "PENCIL ON A BEAM\n\nKeep the fire fed. When the birds go quiet, count the legs."
    };
        static readonly int[] Health = { 44, 76, 105, 39, 19, 12, 9, 55, 22, 92, 210, 154, 89, 36, 305, 220, 275, 320, 245, 350, 260, 310, 385, 495, 295, 355, 325, 590, 520, 1160, 285 };
        static readonly float[] Sizes = { 1, 1.33f, .92f, .68f, .66f, .34f, .22f, .88f, .51f, .77f, 1.39f, 1.53f, .83f, .39f, 1, 1, 1, 1, 1, 1, 1.14f, 1.09f, 1.34f, 1.5f, .93f, 1.27f, .86f, 1.54f, 1.42f, 2.08f, 1.12f };
        public static int HP(K k) => Health[(int)k];
        public static float Size(K k) => Sizes[(int)k];
        public static bool Axe(I i) => i == I.Axe || i == I.IronAxe || i == I.SteelAxe;
        public static bool Melee(I i) => Axe(i) || Pick(i) || i == I.Club || i == I.Pike || i == I.Sickle || i == I.Knife || i == I.Spear;
        public static bool Tool(I i) => i > I.None && i <= I.Torch || i == I.Lamp || i == I.Rod || i==I.Glider || i==I.Camera || Melee(i) || Ranged(i);
        public static bool Food(I i) => Produce(i) || i == I.Berry || i == I.Water || i == I.Steak || i == I.Jerky || i == I.Tonic || i == I.Fillet || i == I.RoastBird || i == I.Haunch || i == I.Stew;
        public static I Raw(Bag b) => b[I.Fish]>0 ? I.Fish : b[I.Poultry]>0 ? I.Poultry : b[I.Venison]>0 ? I.Venison : b[I.Meat]>0 ? I.Meat : I.None;
        public static bool Pick(I i) => i == I.Pickaxe || i == I.IronPick;
        public static bool Spear(I i) => i == I.Spear || i == I.Pike;
        public static bool Scatter(I i) => i == I.Shotgun || i == I.Single;
        public static bool Gun(I i) => Scatter(i) || i == I.Rifle || i == I.TrailRifle || i == I.Lever;
        public static bool Ranged(I i) => Gun(i) || i == I.Crossbow;
        public static int Unlock(I i) => i==I.Rifle ? 6 : i==I.Shotgun || i==I.Lever ? 5 : Gun(i) ? 4 : 1;
        public static bool HardOre(I i) => i==I.Diamond || i==I.Froststone;
        public static bool TrophyItem(I i) => i>=I.HollowTrophy && i<=I.HidebehindTrophy;
        public static bool Trap(B b) => b>=B.FishPot && b<=B.Tripwire;
        public static bool Produce(I i) => i == I.Corn || i == I.Bean || i == I.Squash;
        public static bool Bed(B b) => b == B.Garden || b == B.BeanBed || b == B.SquashBed;
        public static I Crop(B b) => b == B.BeanBed ? I.Bean : b == B.SquashBed ? I.Squash : I.Corn;
        public static bool SmallEdge(B b) => b == B.Rail || b == B.Wicket;
        public static bool Edge(B b) => SmallEdge(b) || b == B.Gate || b == B.Door || b == B.Frame || b == B.Fence || b == B.Window || b == B.Wall || b == B.Spikes;
        public static bool Loose(B b) => !Edge(b) && !Deck(b) && b != B.Stand && b != B.Ramp && b != B.Roof;
        public static bool Deck(B b) => b == B.HalfFloor || b == B.QuarterFloor || b == B.Floor || b == B.Footing;
    }
    public class Bag
    {
        public int[] qty = new int[(int)I.Count];
        [System.Runtime.Serialization.OnDeserialized]
        void Upgrade(System.Runtime.Serialization.StreamingContext _)
        {
            if (qty == null) return;
            if (qty.Length==(int)I.IronPick || qty.Length==(int)I.Hardwood || qty.Length == 40 || qty.Length == (int)I.Corn || qty.Length==(int)I.Glider || qty.Length==(int)I.Diamond) Array.Resize(ref qty,(int)I.Count);
            if (qty.Length != (int)I.Count) return;
            int retired = this[I.Maul] + this[I.Hammer] + this[I.Saber];
            if (retired > 0)
            {
                this[I.Maul] = this[I.Hammer] = this[I.Saber] = 0;
                this[I.Scrap] = Math.Min(99, this[I.Scrap] + retired * 3);
            }
        }
        public int this[I i] { get => qty[(int)i]; set => qty[(int)i] = value; }
        public bool unlimited;
        int Stacks(int n) => n<=0 ? 0 : unlimited ? 1 : 1+(n-1)/99;
        public int StackCount(int slot)
        {
            for(int j=1;j<qty.Length;j++)
            {
                int count=Stacks(qty[j]);
                if(slot<count) return unlimited ? qty[j] : Math.Min(99,qty[j]-99*slot);
                slot-=count;
            }
            return 0;
        }
        public int Slots
        {
            get
            {
                int n = 0;
                for (int i = 1; i < qty.Length; i++)
                    n+=Stacks(qty[i]);
                return n;
            }
        }
        public bool Fits(I i, int n, int limit = 24) => i > I.None && i < I.Count && n>0 &&
            (unlimited || Stacks(this[i]+n)-Stacks(this[i])<=Math.Max(0,limit-Slots));
        public bool CanCraft(Recipe recipe)
        {
            if(!Pay(recipe.cost,false)) return false;
            if(Fits(recipe.item,recipe.count)) return true;
            int slots=Slots;
            for(int j=0;j<recipe.cost.Length;j+=2)
            {
                int have=qty[recipe.cost[j]];
                slots+=Stacks(have-recipe.cost[j+1])-Stacks(have);
            }
            return slots+Stacks(this[recipe.item]+recipe.count)-Stacks(this[recipe.item])<=24;
        }
        public bool Give(I i, int n = 1)
        {
            if (!Fits(i, n))
                return false;
            this[i] += n;
            return true;
        }
        public bool Pay(int[] cost, bool spend = true)
        {
            for (int j = 0; j < cost.Length; j += 2)
                if (qty[cost[j]] < cost[j + 1])
                    return false;
            if (spend)
                for (int j = 0; j < cost.Length; j += 2)
                    qty[cost[j]] -= cost[j + 1];
            return true;
        }
        public I At(int slot)
        {
            for (int j = 1; j < qty.Length; j++)
                if ((slot-=Stacks(qty[j]))<0)
                    return (I)j;
            return I.None;
        }
    }
}

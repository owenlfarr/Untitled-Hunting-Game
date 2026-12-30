using System.Linq;
using System.Numerics;
using static Ridge.M;

namespace Ridge
{
    public static partial class Checks
    {
        static void CreatureSoundChecks()
        {
            var sim = new Simulation(new Run { seed = 7524, nextEvent = 999, spawn = 999, omen = 999 });
            var s = sim.s;
            var hunter = sim.Join("Hunter");
            var near = sim.land.Point(0, 6);
            var wolf = sim.AddAnimal(K.Wolf, near);
            sim.AddAnimal(K.Wolf, sim.land.Point(1, 6));
            for (int i = 0; i < 8; i++) sim.Tick(.025f);
            Expect(s.sounds.Count(q => q.sound == Sfx.howl) == 1 && wolf.charging,
                "a nearby pack shares one charge howl");

            s.animals.Clear();
            s.sounds.Clear();
            var flyer = sim.AddAnimal(K.Mothman, near);
            flyer.age = 3.99f;
            sim.Tick(.025f);
            Expect(s.sounds.Any(q => q.sound == Sfx.wings && q.p.Y > near.Y + 3),
                "Mothman dive cue begins overhead");

            s.animals.Clear();
            s.sounds.Clear();
            var raker = sim.AddAnimal(K.Raker, sim.land.Point(0, 2));
            raker.leap = .02f;
            sim.Tick(.025f);
            Expect(s.sounds.Any(q => q.sound == Sfx.thud), "Raker lands with a thud");

            s.animals.Clear();
            s.sounds.Clear();
            var far = sim.AddAnimal(K.Widow, sim.land.Point(0, 72));
            far.think = 0;
            sim.Tick(.025f);
            Expect(!s.sounds.Any(q => q.sound == Sfx.hiss), "faraway monster chatter stays out of the sound queue");

            s.animals.Clear();
            s.sounds.Clear();
            var guest = sim.Join("Scout");
            guest.p = sim.land.Point(80, 10);
            sim.Join("Companion").p = hunter.p;
            s.elapsed = 6;
            s.weather = (int)Sky.Wind;
            sim.Tick(.025f);
            var wind = s.sounds.Where(q => q.sound == Sfx.creak || q.sound == Sfx.rustle).ToArray();
            Expect(wind.Length == 2 && wind.Any(q => Vector3.Distance(q.p, guest.p) < 17) &&
                wind.Any(q => Vector3.Distance(q.p, hunter.p) < 17),
                "forest sounds reach separated parties without stacking on nearby hunters");
        }
    }
}

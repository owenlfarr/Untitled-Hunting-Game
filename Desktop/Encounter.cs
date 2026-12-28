using System;
using System.IO;
using static System.MathF;
using static Ridge.M;
using static Raylib_cs.Raylib;
using Raylib_cs;
namespace Ridge
{
    // A repeatable camera and animation check. This runs in a disposable profile.
    public static class Encounter
    {
        public static void Film(Game g, DesktopDraw renderer, Texture2D atlas, string destination)
        {
            Directory.CreateDirectory(destination);
            g.Start(false, false, 7524);
            var h = g.Self;
            var w = g.session.Land;
            var s = g.S;
            s.animals.Clear();
            s.spawn = 999;
            s.nextEvent = 999;
            s.omen = 999;
            h.bag[I.Rifle] = 1;
            h.rounds = 5;
            h.bag[I.Bow] = 1;
            h.bag[I.Arrow] = 6;
            h.bag[I.Stick] = 4;
            h.bag[I.Fiber] = 3;
            using var cues = File.CreateText(Path.Combine(destination, "sounds.csv"));
            int serial = 0;
            // A camera route and test loadout. The decoy and its attack run in the live simulation.
            for (int i = 0; i < 300; i++)
            {
                float t = i / 24f;
                var keys = new Keys();
                if (i < 56)
                {
                    h.p = w.Point(-44, 33);
                    s.clock = 322 + t * 4;
                    h.held = I.Spear;
                    g.pitch = .14f;
                    g.yaw = -.24f + .21f * t;
                }
                else if (i < 101)
                {
                    float u = (i - 56) / 45f;
                    h.p = w.Point(61, 58 + 2 * u);
                    s.clock = 287;
                    g.pitch = .17f + u * .15f;
                    g.yaw = .12f - .19f * u;
                    h.held = I.Axe;
                    if (i == 56)
                        s.Sound(Sfx.chime, w.Point(61, 71));
                }
                else if (i < 147)
                {
                    g.page = i < 123 ? Page.Pack : Page.Craft;
                    g.select = 0;
                    if (i == 101 || i == 123)
                        s.Sound(Sfx.pick, h.p);
                }
                else if (i < 182)
                {
                    g.page = Page.Play;
                    s.clock = 518;
                    h.p = w.Point(-40, 42);
                    g.pitch = .61f - (i - 147) * .006f;
                    g.yaw = .41f;
                    h.held = I.Rifle;
                    if (i == 147)
                        s.Sound(Sfx.whistle, h.p - Dir(0) * 6);
                }
                else
                {
                    if (i == 182)
                    {
                        h.p = w.Point(0, 0);
                        s.clock = 521;
                        h.light = true;
                        g.session.sim.AddAnimal(K.Hollow, w.Point(0, 12), -1.85f);
                    }
                    g.yaw = 0;
                    g.pitch = -.039f + .078f * Ease(Sat((i - 212) / 29f)) + .108f * Ease(Sat((i - 266) / 22f));
                    keys.right = i >= 197 && i < 266;
                    keys.click = i == 272;
                }
                g.Step(keys, 1 / 24f);
                foreach (var sound in s.sounds)
                    if (sound.id > serial)
                    {
                        serial = sound.id;
                        cues.WriteLine($"{i},{sound.sound}");
                    }
                g.Prepare();
                BeginDrawing();
                ClearBackground(Color.Black);
                renderer.Begin(g.view);
                g.Paint();
                renderer.End();
                foreach (var q in g.ui)
                    DrawTexturePro(atlas, new Rectangle(q.sx, q.sy, q.sw, q.sh), new Rectangle(q.x, q.y, q.w, q.h), System.Numerics.Vector2.Zero, 0, DesktopDraw.ColorOf(q.color, q.alpha));
                EndDrawing();
                string name = i.ToString("D4") + ".png";
                TakeScreenshot(name);
                var output = Path.Combine(destination, name);
                if (File.Exists(name) && Path.GetFullPath(name) != Path.GetFullPath(output))
                    File.Move(name, output, true);
                if (i % 36 == 0)
                    Console.WriteLine(i);
            }
        }
    }
}

using System;
using System.Linq;
using System.Numerics;
using System.Collections.Generic;
using static Ridge.M;
using static System.MathF;
namespace Ridge
{
    public static partial class Checks
    {
        static void ReleaseScenarios()
        {
            var sim = new Simulation(7524);
            var w = sim.land;
            var s = sim.s;
            var h = sim.Join("Woods");
            var c = sim.inputs[h.id];
            void Advance(int n)
            {
                for (int i = 0; i < n; i++)
                    sim.Tick(.025f);
            }
            s.animals.Clear();
            s.spawn = 9000;
            Expect(w.Sites.Any(x => x.kind == Node.Chapel) && w.Sites.Any(x => x.kind == Node.Relay) && w.Sites.Any(x => x.kind == Node.Graveyard) && w.Sites.Count(x => x.kind == Node.Stash) > 500, "monuments and scattered supplies");
            var view = new View();
            view.Begin(s, w, h, 1, false, false, false);
            for (int i = -2; i <= 2; i++)
            {
                var a = view.Terrain(i, 3, false);
                var b = view.Terrain(i + 1, 3, true);
                float x = 24 * (i + 1);
                var fine = a.pos.Where(p => p.X == x && p.Z == Round(p.Z) && p.Y == w.Y(p.X, p.Z)).ToHashSet();
                var coarse = b.pos.Where(p => p.X == x).ToHashSet();
                Expect(fine.Count == 25 && fine.SetEquals(coarse), "shared fine / coarse terrain edge " + i);
            }
            Expect(w.Sites.All(a => a.kind != Node.Stash || a.pos.Y > .1f), "all supply stashes clear the waterline");
            float steep = 0;
            Vector3 steepest=default;
            for (int z = -900; z < 900; z += 7)
                for (int j = 3; j <= 30; j++)
                {
                    float x=w.Creek(z)+j;
                    float slope=Abs(w.Y(x,z)-w.Y(x+1,z));
                    if(slope>steep) { steep=slope; steepest=w.Point(x,z); }
                }
            Expect(steep < .33f, "shallow river approaches, max rise "+steep+" at "+steepest);
            int rx = 0, rz = 0;
            for (int x = 300; x < 520 && rx == 0; x += 3)
                for (int z = 201; z < 591; z += 3)
                {
                    float delta = w.Y(x, z) - w.Y(x, z + 3);
                    if (delta > .43f && delta < 1.4f && w.Shore(x, z) > 40 && !w.Near(w.Point(x, z), 6).Any(q => q.Site))
                    {
                        rx = x;
                        rz = z;
                        break;
                    }
                }
            Expect(rx != 0, "locate real sloping terrain");
            h.p = w.Point(rx, rz);
            c.yaw = h.yaw = 0;
            foreach (var o in w.Near(h.p, 12))
                s.spent[o.id] = 0;
            h.bag[I.Wood] = 80;
            var deck = new Piece { kind = B.Floor, p = h.p, hp = 180 };
            s.structures.Add(deck);
            var next = s.Preview(h, w, B.Floor, 0, out var reason);
            Expect(reason == "" && next.p.Y == deck.p.Y && next.p.Z == deck.p.Z + 3, "downslope deck inherits exact height");
            sim.Do(h, new Controls { action = Act.Place, arg = (int)B.Floor });
            var wall = s.Preview(h, w, B.Wall, 0, out reason);
            Expect(reason == "" && wall.p.Y == deck.p.Y && wall.p.Z == deck.p.Z + 1.5f, "wall shares floor datum");
            s.structures.Add(wall);
            h.pitch = .5f;
            var upper = s.Preview(h, w, B.Floor, 0, out reason);
            Expect(reason == "" && upper.p.Y == deck.p.Y + Piece.Story, "floor snaps to wall top");
            s.structures.Add(upper);
            Expect(Abs(sim.Ground(next.p) - next.p.Y - .19f) < .001f, "walk below upper floor");
            h.p = upper.p + Up * .19f;
            for (int level = 1; level <= 4; level++)
            {
                h.pitch = 0;
                var side = s.Preview(h, w, B.Wall, 0, out reason);
                Expect(reason == "" && Abs(side.p.Y - h.p.Y + .19f) < .001f, "wall on upper floor " + level);
                s.structures.Add(side);
                h.pitch = 1;
                var lid = s.Preview(h, w, B.Floor, 0, out reason);
                Expect(reason == "" && Abs(lid.p.Y - side.p.Y - Piece.Story) < .001f, "stack floor " + level);
                s.structures.Add(lid);
                h.p = lid.p + Up * .19f;
            }
            h.fall = -8;
            sim.Locomotion(h, new Controls(), .05f, true, out _);
            Expect(h.fall == 0 && h.p.Y > deck.p.Y + 12, "solid landing high above terrain");
            s.structures.Clear();
            s.structures.Add(deck);
            s.structures.Add(next);
            s.structures.Add(upper);
            for(int side=-1;side<=1;side+=2)
                s.structures.Add(new Piece {kind=B.Wall, hp=190, rot=1, p=deck.p+Vector3.UnitX*(1.5f*side)});
            h.p = deck.p + Up * .19f - Vector3.UnitZ * 1.4f;
            h.pitch=-.95f;
            h.bag[I.Wood]=80;
            var stairs=s.Preview(h,w,B.Ramp,0,out reason);
            Expect(reason=="" && stairs.p==deck.p, "indoor ramp between two walls against a built landing " + reason);
            sim.Do(h,new Controls {action=Act.Place,arg=(int)B.Ramp});
            Expect(s.structures.Last().kind==B.Ramp && h.bag[I.Wood]==71,"host accepts indoor stairs and charges once");
            s.Preview(h,w,B.Ramp,0,out reason);
            Expect(reason=="Space occupied","no duplicate ramp");
            h.pitch = 1;
            s.Preview(h, w, B.Floor, 0, out reason);
            Expect(reason == "Leave the ramp opening clear", "keep stairwell open");
            for (int j = 0; j < 45; j++)
                sim.Locomotion(h, new Controls { forward = 1 }, .025f, false, out _);
            Expect(Abs(h.p.Y - upper.p.Y - .19f) < .001f, "predicted ramp to landing");
            h.pitch = 0;
            var extension = s.Preview(h, w, B.Floor, 0, out reason);
            Expect(reason == "" && extension.p.Y == upper.p.Y, "same-level upper extension");
            s.structures.Add(extension);
            for (int j = 0; j < 30; j++)
                sim.Locomotion(h, new Controls { forward = 1 }, .025f, false, out _);
            Expect(D(h.p, extension.p) < 1 && h.fall == 0 && Abs(h.p.Y - upper.p.Y - .19f) < .001f, "guest crosses upper seam");
            s.structures.RemoveRange(2, 3);
            h.p = deck.p;
            h.pitch = 0;
            var door = s.Preview(h, w, B.Door, 0, out _);
            s.structures.Add(door);
            sim.Do(h, new Controls { action = Act.Use });
            Advance(8);
            Expect(door.open && door.hinge > 0 && door.hinge < 1, "door swings through intermediate angles");
            Advance(20);
            Expect(!door.Blocks(door.p) && door.Blocks(door.p + Vector3.UnitX), "doorway clears but frame remains solid");
            var saved = h.p;
            h.p = door.p + Vector3.UnitX;
            sim.Locomotion(h, new Controls(), .025f, true, out _);
            Expect(!door.Blocks(h.p), "recover from embedded frame");
            h.p = door.p; door.open = false; Advance(1);
            Expect(door.open, "door reverses on occupied threshold");
            h.p = saved;
            foreach (var b in Catalog.Recipes)
                Expect(b.bench && b.cost.Length % 2 == 0 && b.cost.Length > 0, "bench recipe " + b.Label);
            foreach (var item in Game.Quick)
                Expect(Art.Tool(item).Count > 0, "held model " + item);
            s.structures.Clear();
            h.p = w.Point(0, 0);
            var price = s.BuildCost(B.Roof, h.p);
            for (int j = 0; j < 2; j++)
                s.structures.Add(new Piece { kind = B.Roof, hp = 121, p = h.p + Vector3.UnitX * j * 3 });
            Expect(price.Length == 4 && s.BuildCost(B.Roof, h.p).Length == 6 && s.BuildCost(B.Roof, h.p + Vector3.UnitZ * 40).Length == 4, "roof hardware cost scales locally");
            var fire = new Piece { kind = B.Fire, p = h.p, hp = 70, fuel = 300 };
            s.structures.Add(fire);
            h.food = 40;
            h.water = 40;
            h.hp = 50;
            Advance(50);
            Expect(h.sheltered && h.hp > 50, "healing in warm roofed shelter");
            fire.fuel = 0;
            Advance(4);
            Expect(!h.sheltered, "shelter bonus ends with fuel");
            h.hp = 100;
            s.structures.Clear();
            h.p = w.Point(11.72f, 24.58f);
            c.pitch = -.52f;
            Advance(2);
            var focus = s.Look(h, w);
            var chest = focus.piece;
            Expect(chest?.kind == B.Chest && chest.box.Slots > 0, "cabin chest wins over note");
            int before = chest.box[I.Scrap];
            sim.Do(h, new Controls { action = Act.Withdraw, arg = (int)I.Scrap });
            Advance(5);
            Expect(h.bag[I.Scrap] == 1 && chest.box[I.Scrap] == before - 1, "loot transferred once");
            h.p = w.Point(13.15f, 23.26f);
            c.pitch = -1.13f;
            Advance(1);
            Expect(s.Look(h, w).label == "Read note", "independent cabin lore target");
            h.p = w.Point(-25, 40);
            c.pitch = 0;
            Advance(2);
            Expect(s.Look(h, w).ladder, "ladder selected from approach");
            float bottom = h.p.Y;
            c.forward = 1;
            Advance(23);
            Expect(h.climbing && h.p.Y > bottom + .5f && h.p.Y < bottom + 3, "continuous rung ascent");
            for(int i=0;i<78 && h.climbing;i++)Advance(1);
            c.forward = 0;
            Expect(!h.climbing && h.p.Y > bottom + 3.7f, "tower arrival");
            s.structures.Clear();
            s.clock = 400;
            s.nextEvent = 9000;
            h.p = w.Point(0, 0);
            c.yaw = PI;
            var hollow = sim.AddAnimal(K.Hollow, w.Point(0, 12));
            Advance(1400);
            Expect(hollow.raise == 0 && hollow.grazing, "unseen decoy stays on four legs beyond old timer");
            c.yaw = 0;
            c.pitch = -.04f;
            c.aiming = true;
            Advance(40);
            Expect(hollow.reveal > 0 && hollow.raise == 0 && s.sounds.Any(q => q.sound == Sfx.fracture), "scoped look starts audible head turn");
            Advance(27);
            Expect(hollow.raise > 0 && hollow.raise < 1, "visible intermediate deer transformation");
            Advance(55);
            Expect(hollow.raise == 1 && hollow.charging && D(hollow.p, h.p) < 8, "deer lunges after reveal");
            Advance(32);
            Expect(h.hp < 100 && s.sounds.Any(q => q.sound == Sfx.impact), "close attack damage and impact cue");
            s.animals.Clear();
            s.encounters = 0;
            s.clock = 550;
            h.hp = 100;
            s.ended = false;
            var kinds = new HashSet<K>();
            for (int j = 0; j < 24; j++)
            {
                s.nextEvent = 0;
                Advance(1);
                foreach (var a in s.animals)
                    if (a.Monster)
                        kinds.Add(a.kind);
                s.animals.Clear();
            }
            Expect(kinds.Contains(K.Watcher) && kinds.Any(k=>k!=K.Watcher && k!=K.Hollow) &&
                kinds.All(k=>Almanac.Book.Any(e=>e.kind==k && e.night==1)),
                "first night draws from multiple regions without late threats");
            c.yaw = h.yaw = 0;
            var pane = new Piece { kind = B.Window, p = h.p + Vector3.UnitZ, hp = 100 };
            s.structures.Add(pane);
            var watcher = sim.AddAnimal(K.Watcher, pane.p + Vector3.UnitZ * .56f);
            watcher.age = 40;
            Advance(1);
            Expect(watcher.startled && !watcher.charging && s.sounds.Any(x => x.sound == Sfx.scream && x.p == pane.p), "window scare before attack");
            watcher.age = 98;
            float paneHP = h.hp;
            Advance(1);
            Expect(h.hp == paneHP, "window blocks melee");
            s.structures.Clear();
            s.animals.Clear();
            c.vr = true;
            c.eye = V(0, 1.66f, 0);
            c.hand = V(.32f, 1.29f, .51f);
            c.off = V(-.31f, 1.37f, .43f);
            c.aiming = false;
            Advance(1);
            int draws = 0;
            view.draw = (geo, mat, mode) => { if (!float.IsFinite(mat.M11 + mat.M42)) throw new Exception("Non-finite transform"); draws++; };
            view.Begin(s, w, h, 2, false, true, false);
            view.Render(h, -1, 0, 0, false, false);
            Expect(draws > 50 && Vector3.Distance(view.joints[8], h.p + c.hand) < .001f && Vector3.Distance(view.joints[2], h.p + c.off) < .001f, "tracked wrists and finite VR rendering");
            h.flash = .1f;
            Advance(60);
            Expect(h.flash == 0, "recoil returns to neutral and stops");
        }
    }
}

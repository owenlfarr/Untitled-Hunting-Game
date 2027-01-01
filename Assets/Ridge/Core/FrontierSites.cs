using System.Numerics;
using static Ridge.M;
using static System.MathF;

namespace Ridge
{
    internal sealed partial class MonumentPlan
    {
        const int Timber = 0x68432f, CutWood = 0xaf7849, Soot = 0x332e2c, LinenTrim = 0xe1d5ae,
                  Beacon = 0xffbd56, Window = 0x426675, Patina = 0x345b55, Stove = 0x414040,
                  Signal = 0xb64026, Chalk = 0xd2e2df, Brasswork = 0xd59a45;

        void Frontier(int kind)
        {
            switch (kind)
            {
                case 0: RangerPost(); break;
                case 1: Lodge(); break;
                case 2: IceCamp(); break;
                case 4: Colliery(); break;
                case 5: Depot(); break;
            }
        }

        // Closed rectangular beams for curved roof segments, timber trusses and braces.
        void Girder(Vector3 from, Vector3 to, float width, float thickness, int ink)
        {
            var v = to - from;
            var beam = new Geo();
            beam.Box(Vector3.Zero, width, thickness, v.Length() + .035f, ink);
            g.Join(beam, TR((from + to) * .5f, Angle(v), -Atan2(v.Y, D(from, to))));
        }

        void Sash(float x, float z, float y, float w, float h, int pane, int frame = LinenTrim)
        {
            Box(x, y, z, w + .23f, h + .23f, .12f, frame);
            Box(x, y, z, w, h, .16f, pane);
            Box(x, y, z, .09f, h, .20f, frame);
            Box(x, y, z, w, .09f, .20f, frame);
            Box(x, y - h * .5f - .12f, z, w + .4f, .14f, .31f, frame);
        }

        void FrontierLamp(float x, float y, float z)
        {
            Box(x, y, z, .28f, .5f, .28f, Beacon);
            Box(x, y - .26f, z, .36f, .1f, .36f, Soot);
            g.Tube(V(x, y + .22f, z), V(x, y + .45f, z), .38f, .11f, Stove, 6);
        }

        void CaseStack(float x, float z, int count, int ink = CutWood)
        {
            Block(x, z, 1.5f, 1.06f, count * .85f);
            for (int j = 0; j < count; j++)
            {
                float y = .44f + j * .85f;
                Box(x, y, z, 1.46f, .81f, .99f, ink);
                for (int side = -1; side <= 1; side += 2)
                    Box(x + side * .53f, y, z, .1f, .84f, 1.04f, Stove);
                Box(x, y, z - .51f, .54f, .27f, .04f, LinenTrim);
                Box(x, y + .37f, z, 1.49f, .085f, 1.06f, Geo.Tint(ink, .82f));
            }
        }

        void Cot(float x, float z, int blanket)
        {
            Block(x, z, 1.15f, 2.45f, .72f);
            Box(x, .42f, z, 1.14f, .21f, 2.45f, Stove);
            Box(x, .56f, z, 1.1f, .17f, 2.4f, LinenTrim);
            Box(x, .65f, z + .8f, .84f, .2f, .43f, Chalk);
            Box(x, .6f, z - .39f, 1.17f, .22f, 1.65f, blanket);
            for (int i = -1; i <= 1; i += 2)
                Box(x, .24f, z + i * 1.1f, 1.02f, .45f, .1f, Stove);
        }

        // A central doorway with actual air below the lintel. All doors face -Z.
        void EntryWall(float x, float z, float span, float height, int color, float gap)
        {
            float side = (span - gap) * .5f;
            for (int j = -1; j <= 1; j += 2)
            {
                Solid(x + j * (gap + side) * .5f, z, side, .36f, height, color);
                Box(x + j * (gap * .5f + .1f), 1.36f, z, .22f, 2.72f, .5f, Soot);
            }
            Solid(x, z, gap, .36f, height - 2.7f, color, 2.7f);
            Box(x, 2.75f, z, gap + .8f, .23f, .53f, Soot);
        }

        void GableHall(float x, float z, float width, float depth, float h,
                       float rise, int siding, int roof, float door = 3f, int trim = Timber)
        {
            float a = width * .5f, b = depth * .5f;
            Floor(x, z, width, depth, Geo.Tint(siding, .71f));
            Canopy(x, z, width, depth, h);
            EntryWall(x, z - b, width, h, siding, door);
            Solid(x, z + b, width, .36f, h, siding);
            for (int side = -1; side <= 1; side += 2)
            {
                float edge = x + a * side, end = z + b * side;
                Solid(edge, z, .36f, depth, h, Geo.Tint(siding, .91f));
                Box(edge, h - .13f, z, .58f, .36f, depth + .93f, trim);
                Box(edge, .36f, z, .49f, .68f, depth, Soot);
                for (int p = 0; p <= 4; p++)
                    Box(edge, h * .5f, z - b + p * depth * .25f, .52f, h, .51f, trim);

                // Rake overhang extends down the slope past the wall, not just horizontally.
                float far = edge + side * .5f, low = h - .5f * rise / a;
                Girder(V(x, h + rise, z), V(far, low, z), depth + 1, .34f, roof);
                for (int j = -1; j <= 1; j += 2)
                {
                    Girder(V(x, h + rise, z + j * (b + .51f)), V(far, low, z + j * (b + .51f)), .16f, .39f, trim);
                    float face = end + j * .18f;
                    g.Tri(V(x - a * j, h - .02f, face), V(x + a * j, h - .02f, face),
                          V(x, h + rise, face), siding);
                }
                Box(x, h - .1f, end, width, .34f, .54f, trim);
                Box(x, h + rise * .44f, end, .19f, rise, .45f, trim);
                for (int n = 1; n < 4; n++)
                {
                    float line = z - b + n * depth * .25f;
                    Girder(V(x, h + rise - .21f, line), V(edge, h - .21f, line), .22f, .23f, trim);
                    Girder(V(x, h + rise + .18f, line), V(far, low + .18f, line), .09f, .08f, Geo.Tint(roof, 1.33f));
                }
            }
            // Timber bays, service windows and vents break up the approach from the woods.
            float back = z + b + .22f;
            Box(x, .36f, back, width, .66f, .12f, Soot);
            for (int j = -1; j <= 1; j += 2)
            {
                float edge = x + j * (a + .215f);
                for (int k = 0; k < 4; k++)
                {
                    float at = z - b + (k + .5f) * depth * .25f;
                    float w = depth * .15f;
                    if (k == 1 || k == 2)
                    {
                        Box(edge, h * .49f, at, .17f, h * .42f, w + .23f, trim);
                        Box(edge, h * .49f, at, .21f, h * .42f - .24f, w, Window);
                        Box(edge, h * .49f, at, .26f, .11f, w, trim);
                        Box(edge, h * .49f, at, .25f, h * .42f, .1f, trim);
                        Box(edge, h * .28f, at, .42f, .15f, w + .42f, trim);
                    }
                    else
                        Girder(V(edge, .62f, at + w * .72f), V(edge, h - .28f, at - w * .72f), .13f, .19f, trim);
                }
                if (width > 10)
                {
                    float offset = width == 20 ? 5 : width == 22 ? 7.13f : 9;
                    float y = width == 28 ? 4.3f : 2.1f;
                    Sash(x + j * offset, back, y, width == 28 ? 3.2f : 2.65f, width == 28 ? 1.15f : 1.4f, Window, trim);
                    Box(x + j * a * .28f, h * .5f, back, .32f, h, .26f, trim);
                    Girder(V(x + j * a * .72f, h, back), V(x, h + rise * .77f, back), .17f, .21f, trim);
                }
                else Sash(x + j * width * .33f, z - b - .19f, 1.81f, .77f, 1.24f, Window, trim);
            }
            float vent = width > 10 ? h + rise * .32f : h * .6f;
            Box(x, vent, back + .15f, 1.47f, 1.13f, .19f, Soot);
            for (int i = -2; i <= 2; i++) Box(x, vent + i * .18f, back + .27f, 1.24f, .084f, .18f, trim);
            Box(x, h + rise + .12f, z, .53f, .29f, depth + 1.08f, roof);
        }

        void RangerPost()
        {
            const int wall = 0x9f643a, trim = 0x3a3027;
            GableHall(0, 7.5f, 20, 15, 4.6f, 3.9f, wall, Patina, 3.2f, trim);
            // The covered porch doubles as a trailhead. Painted pine above a route board.
            Solid(0, -1.95f, 20.5f, 3.75f, .27f, Patina, 3.18f);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int col = 4; col <= 9; col += 5)
                {
                    float px = side * col;
                    Solid(px, -3.43f, .34f, .34f, 3.2f, trim);
                    Girder(V(px, 2.35f, -3.43f), V(px - side * .87f, 3.2f, -3.43f), .18f, .18f, trim);
                }
                Sash(side * 7.26f, -.2f, 1.85f, 2.74f, 1.53f, Window);
                Box(side * 2.27f, 2.63f, -.31f, .12f, .09f, .49f, trim);
                FrontierLamp(side * 2.27f, 2.2f, -.42f);
                g.Tri(V(-1.18f, 5.16f, side * .24f), V(1.18f, 5.16f, side * .24f), V(0, 7.73f, side * .24f), Patina);
                Box(0, 5.29f, side * .23f, .29f, .81f, .09f, Patina);
            }
            Box(4.1f, 1.74f, -.23f, 2.2f, 1.6f, .14f, trim);
            Box(4.1f, 1.74f, -.31f, 2, 1.4f, .06f, LinenTrim);
            for (int i = 0; i < 5; i++)
            {
                var a = V(3.38f + i * .29f, 1.35f + .18f * i + Sin(i * 2) * .22f, -.36f);
                Box(a.X, a.Y, a.Z, .105f, .105f, .06f, Signal);
                if (i != 0) Girder(V(a.X - .29f, 1.35f + .18f * (i - 1) + Sin((i - 1) * 2) * .22f, a.Z), a, .044f, .039f, Patina);
            }
            // First aid ward and supply room behind reception.
            Solid(0, 10.5f, .36f, 9, 4.6f, trim);
            for (int side = -1; side <= 1; side += 2)
            {
                EntryWall(side * 5, 6, 10, 4.6f, wall, 2.8f);
                Sash(side * 7.94f, 5.8f, 2, 1.95f, 1.24f, Window);
                Sash(side * 5, 14.8f, 2.1f, 2.5f, 1.3f, Window);
            }
            Solid(-5, 2.85f, 6.6f, 1.15f, .91f, trim);
            Box(-5, .94f, 2.85f, 6.78f, .12f, 1.25f, CutWood);
            Box(-4, 1.04f, 2.65f, .59f, .06f, .41f, LinenTrim);
            Box(-6, 1.27f, 2.62f, .97f, .58f, .5f, Stove);
            for (int i = 0; i < 4; i++) Box(-6.3f + .18f * i, 1.26f, 2.36f, .085f, .26f, .06f, Soot);
            Box(5, 3.82f, 5.78f, 1.42f, 1.42f, .12f, LinenTrim);
            Box(5, 3.82f, 5.7f, .32f, 1.12f, .13f, Signal);
            Box(5, 3.82f, 5.7f, 1.12f, .32f, .13f, Signal);
            for (int i = 0; i < 3; i++)
            {
                CaseStack(-8, 8.43f + 2 * i, 3 - i, Patina);
                CaseStack(-1.7f, 8.43f + 2 * i, i + 1);
                Cot(8.61f, 8.56f + i * 2.46f, Patina);
            }
            Cot(1.6f, 11, Patina);
            Station(6, 12, 0xc24531);

            // Detached radio hut and lattice relay mast.
            GableHall(-11, -8, 6, 9, 3.6f, 1.75f, wall, Patina, 2.55f);
            Clue(-11, -6, Patina);
            for (int j = 0; j < 3; j++)
            {
                float x = -12.48f + 1.48f * j;
                Box(x, 2.04f, -3.75f, 1.36f, 1.16f, .21f, Stove);
                for (int n = 0; n < 4; n++) Box(x, 1.72f + .22f * n, -3.89f, .96f, .075f, .09f, n == j ? Beacon : Soot);
            }
            float cx = -15.91f;
            Block(cx, -6.5f, 2.59f, 2.59f, 13);
            for (int i = 0; i < 4; i++)
            {
                Vector3 Leg(int level, int corner)
                {
                    float r = 1.21f - .21f * level;
                    return V(cx + ((corner & 2) == 0 ? r : -r), level * 3.12f, -6.5f + (corner % 4 == 1 || corner % 4 == 2 ? r : -r));
                }
                for (int j = 0; j < 4; j++)
                {
                    int paint = j % 2 == 0 ? LinenTrim : Signal;
                    Girder(Leg(j, i), Leg(j + 1, i), .16f, .16f, paint);
                    Girder(Leg(j, i), Leg(j + 1, i + 1), .11f, .11f, paint);
                    Girder(Leg(j + 1, i), Leg(j + 1, i + 1), .1f, .1f, paint);
                }
            }
            Box(cx, 13.7f, -6.5f, .11f, 2.5f, .11f, Stove);
            Box(cx, 15, -6.5f, .28f, .3f, .28f, 0xff4023);
            for (int i = 0; i < 3; i++) Box(cx, 12.84f + i * .48f, -6.5f, 3.37f - i * .66f, .083f, .091f, LinenTrim);
            Girder(V(cx, 10, -6.5f), V(-8.9f, 4.65f, 0), .055f, .055f, Soot);

            // Emergency water tanks in the yard.
            for (int j = 0; j < 2; j++)
            {
                float z = -7 + j * 4;
                Block(13, z, 2.96f, 2.96f, 3);
                g.Tube(V(13, 0, z), V(13, 3, z), 1.5f, 1.5f, 0x547776, 10);
                for (int k = 0; k < 3; k++)
                    g.Tube(V(13, .23f + k * 1.31f, z), V(13, .35f + k * 1.31f, z), 1.55f, 1.55f, Stove, 10);
                g.Tube(V(13, 3, z), V(13, 3.52f, z), 1.55f, .33f, Stove, 10);
            }
        }

        void Lodge()
        {
            GableHall(0, 6, 22, 18, 5.2f, 6, 0x894b2c, 0x423e39, 4, 0x492f22);
            var skull = new Geo();
            Art.StagSkull(skull);
            g.Join(skull, TR(V(0, 6.65f, -3.84f), PI, 0, 0, 3.65f));
            // A stone hearth rises through the ridge. Recessed brick, grate and split wood.
            Solid(0, 13.39f, 4.3f, 2.82f, 5.76f, 0x766359);
            Solid(0, 13.72f, 2.33f, 2.4f, 7.36f, 0x655955, 5.76f);
            Box(0, 13.12f, 13.72f, 2.62f, .36f, 2.62f, Soot);
            Box(0, 1.29f, 11.96f, 2.7f, 2.53f, .13f, 0x221e1d);
            Box(0, 2.94f, 11.84f, 4.91f, .28f, .69f, CutWood);
            Solid(0, 11.73f, 4.6f, .68f, .22f, Soot);
            for (int i = 0; i < 9; i++) Box((i - 4) * .28f, .58f, 11.51f, .072f, .73f, .084f, Stove);
            Box(0, .64f, 11.53f, 2.52f, .12f, .1f, Stove);
            g.Join(skull, TR(V(0, 4.12f, 11.6f), PI, 0, 0, 1.46f));
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 6; i++)
                    Box(side * 1.75f, .27f + .46f * i, 11.86f, .69f, .41f, .31f, i % 2 == 0 ? 0x655951 : 0x908074);
                // Log end caps and horizontal sill beams.
                for (int j = 0; j < 12; j++)
                {
                    float y = .22f + j * .431f;
                    Box(side * 6.5f, y, -3.17f, 8.98f, .075f, .087f, 0x623421);
                    g.Tube(V(side * 11, y, -3.13f), V(side * 11, y, -3.53f), .22f, .21f, CutWood, 7);
                }
                Sash(side * 7.44f, -3.22f, 2.59f, 4, 2.59f, Window, Soot);
                Box(side * 2.66f, 2.78f, -3.31f, .12f, .09f, .49f, Stove);
                FrontierLamp(side * 2.66f, 2.35f, -3.42f);
                Solid(side * 3.3f, 10.99f, .36f, 8.02f, 5.2f, Timber);
                EntryWall(side * 7.15f, 7, 7.7f, 5.2f, Timber, 2.87f);
                Sash(side * 7.13f, 14.8f, 2.1f, 2.74f, 1.41f, 0x6f8787);
                // Communal trestle tables and benches flanking the aisle.
                float x = side * 6.61f;
                Block(x, 1.55f, 1.7f, 5.8f, 1);
                Box(x, .94f, 1.55f, 1.72f, .16f, 5.8f, CutWood);
                for (int j = -1; j <= 1; j += 2)
                {
                    Box(x, .46f, 1.55f + j * 2.23f, 1.28f, .89f, .33f, Timber);
                    Solid(x + j * 1.54f, 1.55f, .62f, 5.62f, .49f, 0x764726);
                    g.Tube(V(x, 1.02f, 1.55f + j), V(x, 1.11f, 1.55f + j), .17f, .29f, LinenTrim, 8);
                }
                FrontierLamp(x, 1.34f, 1.55f);
                for (int j = 0; j < 3; j++)
                {
                    float z = 1.5f + j * 4.5f;
                    Solid(4 * side, z, .49f, .49f, 5.19f, 0x553421);
                    Girder(V(side * 4, 3.85f, z), V(side * 2.52f, 5.08f, z), .26f, .26f, Timber);
                    Girder(V(side * 4, 3.85f, z), V(side * 5.48f, 5.08f, z), .26f, .26f, Timber);
                    if (side == 1)
                    {
                        Box(0, 5.1f, z, 22, .38f, .37f, Timber);
                        Box(0, 4.45f, z, .06f, 1.28f, .06f, Stove);
                        FrontierLamp(0, 3.63f, z);
                    }
                }
            }
            for (int i = 0; i < 2; i++)
            {
                Cot(9.47f, 9.56f + 3 * i, 0x91352a);
                Cot(5, 9.56f + 3 * i, 0x91352a);
                CaseStack(-9.57f, 10.27f + i * 2, i + 1);
            }
            // The three identical mounts echo the guide's ledger.
            for (int i = 0; i < 3; i++)
            {
                float x = -9.37f + i * 2.23f;
                Box(x, 4.17f, 14.62f, 1.48f, 1.85f, .21f, Soot);
                g.Join(skull, TR(V(x, 4.06f, 14.36f), PI, 0, 0, 1.33f));
                Box(x, 3.51f, 14.45f, .37f, .14f, .16f, Brasswork);
            }
            Station(-7, 11, Brasswork);

            // Hanging cuts in the brick smokehouse, with a matching hide rack out west.
            GableHall(12, -9, 7, 8, 3.8f, 2.2f, 0x724334, Soot, 2.61f);
            Solid(14.37f, -6.1f, 1.4f, 1.43f, 7.46f, 0x8d533f);
            Box(14.37f, 7.44f, -6.1f, 1.61f, .24f, 1.6f, Soot);
            Box(9.58f, 3.15f, -9, .16f, .15f, 5.65f, Stove);
            for (int i = 0; i < 5; i++)
            {
                Box(9.58f, 2.92f, -11 + i, .04f, .47f, .04f, Stove);
                g.Tube(V(9.58f, 2.73f, -11 + i), V(9.58f, 1.89f, -11 + i), .14f, .29f, i == 3 ? 0x623126 : 0x8d4131, 6);
            }
            Block(9.58f, -9, .54f, 4.59f, 3.15f);
            Clue(12, -7, CutWood);
            for (int i = 0; i < 3; i++) Solid(-15 + i * 4, -9, .23f, .29f, 3.57f, Timber);
            Box(-11, 3.23f, -9, 8.52f, .21f, .26f, CutWood);
            for (int i = 0; i < 2; i++)
            {
                int x = -13 + i * 4;
                Block(x, -9, 2.1f, .1f, 3.25f);
                Box(x, 2.11f, -9, 2.14f, 2.2f, .08f, i == 1 ? 0xa46643 : 0x6d5041);
                for (int j = -1; j <= 1; j += 2)
                    Girder(V(x + j * .76f, 1.28f, -9), V(x + j * 1.22f, .48f, -9), .33f, .11f, i == 1 ? 0xa46643 : 0x6d5041);
            }
        }

        void IceCamp()
        {
            // Faceted field shelters. Solid gable ends match the hoops around the roof.
            void Shelter(float x, float z, float a, float b, int cloth)
            {
                float crown = a * .86f;
                Floor(x, z, a * 2, b * 2, 0x455c64);
                Canopy(x, z, a * 2, b * 2, 3.07f);
                EntryWall(x, z - b, a * 2, 3.12f, cloth, 2.62f);
                Solid(x, z + b, a * 2, .36f, 3.12f, cloth);
                Vector3 Hoop(float t, float offset) => V(x + a * Sin(t), 3.09f + crown * Cos(t), z + offset);
                for (int j = -1; j <= 1; j += 2)
                {
                    Solid(x + j * a, z, .31f, 2 * b, 3.12f, cloth);
                    Box(x + j * a, .46f, z, .39f, .74f, 2 * b, 0x273b47);
                    Sash(x + j * (a - 1.23f), z - b - .2f, 1.89f, 1.27f, .76f, Window, LinenTrim);
                    Box(x + j * (a - 1.23f), .46f, z - b - .2f, 2.46f, .74f, .08f, 0x273b47);
                }
                for (int i = 0; i < 8; i++)
                {
                    float a0 = PI * (i - 4) / 8, a1 = PI * (i - 3) / 8;
                    Girder(Hoop(a0, 0), Hoop(a1, 0), 2 * b + .55f, .22f, i < 2 || i > 5 ? cloth : Chalk);
                    for (int j = -1; j <= 1; j += 2)
                    {
                        for (int face = -1; face <= 1; face += 2)
                        {
                            float end = j * (b + face * .18f);
                            float first = face * j > 0 ? a1 : a0, last = face * j > 0 ? a0 : a1;
                            g.Tri(Hoop(first, end), Hoop(last, end), V(x, 3.09f, z + end), cloth);
                        }
                    }
                    for (int j = -2; j <= 2; j++)
                        Girder(Hoop(a0, b * .5f * j), Hoop(a1, b * .5f * j), .15f, .34f, 0x364858);
                }
                for (int j = -1; j <= 1; j += 2)
                {
                    float end = z + b + .21f;
                    Sash(x + j * a * .53f, end, 1.87f, 1.97f, .93f, Window, Chalk);
                    Box(x + j * a, 2.44f, z, .39f, .21f, b * 2, Chalk);
                    for (int i = -2; i <= 2; i++)
                    {
                        float at = z + b * .5f * i;
                        Box(x + j * a, 1.56f, at, .44f, 3.12f, .15f, 0x364858);
                        Box(x + j * a, .51f, at, .55f, .17f, .28f, Brasswork);
                    }
                    Girder(V(x + j * a, .63f, end), V(x, 3.69f, end), .1f, .17f, 0x364858);
                }
                Box(x, 3.5f, z - b - .24f, 2.95f, .32f, .16f, Chalk);
                Box(x, 3.98f, z + b + .24f, 2.95f, .29f, .16f, Chalk);
            }
            Shelter(-11, -6, 4, 5, 0xc94e23);
            Shelter(11, 0, 4, 7, 0xb54628);
            Shelter(0, 7, 5, 8, 0x43728c);
            Clue(-11, -4, Signal);
            Station(0, 11, 0x56adbc);

            // Sealed specimen tubes flank the laboratory aisle.
            EntryWall(0, 5.65f, 10, 3.9f, 0x375665, 2.6f);
            for (int j = -1; j <= 1; j += 2)
            {
                Sash(j * 3.2f, 5.47f, 1.9f, 2.47f, 1.71f, Window);
                for (int i = 0; i < 3; i++)
                {
                    float x = j * 3.45f, z = 8.13f + 2.45f * i;
                    int tint = i == 2 && j < 0 ? 0x363341 : 0x7fc6dc;
                    Block(x, z, 1.45f, 1.45f, 3.46f);
                    g.Tube(V(x, .06f, z), V(x, 3.18f, z), .63f, .63f, tint, 8);
                    g.Tube(V(x, 0, z), V(x, .59f, z), .77f, .74f, Stove, 8);
                    g.Tube(V(x, 2.96f, z), V(x, 3.46f, z), .74f, .77f, Stove, 8);
                    Box(x, 3.18f, z - .73f, .31f, .12f, .1f, Beacon);
                    Box(x, 1.73f, z - .62f, .14f, 2.25f, .08f, Chalk);
                    Cot(11 + j * 2.64f, i * 3 - 2.96f, 0xb84a2a);
                    CaseStack(-11 + j * 2.41f, -8.55f + i * 2.44f, 1 + (i % 2), 0x324858);
                }
                CaseStack(j * 3, 1.58f, 2, Signal);
                Box(j * 2.05f, 3.73f, 4.46f, .24f, .2f, 8, 0xbcecf8);
                for (int i = 0; i < 2; i++)
                    Box(j * 2.05f, 5.46f, 1.37f + i * 6, .12f, 3.4f, .15f, Stove);
            }
            // Wind sock, anemometer and flagged perimeter.
            Solid(-15.75f, -11.76f, .22f, .22f, 9.8f, Stove);
            for (int j = 0; j < 5; j++)
                g.Tube(V(-15.75f + .89f * j, 8.72f - .24f * j, -11.76f),
                       V(-15.75f + .89f * (j + 1), 8.72f - .24f * (j + 1), -11.76f),
                       .59f - j * .074f, .59f - (j + 1) * .074f, j % 2 == 1 ? Chalk : Signal, 8);
            for (int i = 0; i < 3; i++)
            {
                var center = V(-15.75f, 9.65f, -11.76f);
                var end = center + Dir(Turn * i / 3) * 1.27f;
                Girder(center, end, .08f, .08f, Stove);
                g.Ball(end, .24f, .24f, .24f, Signal, 5, 3);
            }
            for (int i = -1; i <= 1; i += 2)
            {
                for (int j = 0; j < 3; j++)
                {
                    float x = i * 3.4f, z = -14 + 5 * j;
                    Solid(x, z, .11f, .11f, 2.32f, 0x374248);
                    g.Tri(V(x, 2.26f, z), V(x + i * 1.18f, 1.91f, z), V(x, 1.56f, z), Signal);
                }
                for (int j = 0; j < 5; j++)
                {
                    float x = i * (7.78f + j * 1.92f);
                    g.Ball(V(x, -.31f, 12.39f), 2, 1.86f, 3.57f, j % 2 == 0 ? Chalk : 0x98c4d6, 6, 4, .12f);
                }
                Block(i * 11.59f, 12.4f, 10.42f, 5.28f, 1.52f);
            }
        }

        void Colliery()
        {
            const int shale = 0x524b4b, scree = 0x61595a, rail = 0x8a7c71, ore = 0xc07c40;
            // A covered drift and flanking galleries are built into the rock cut.
            Floor(0, 7, 24, 16, 0x383538);
            Solid(0, 7, 24.7f, 16.7f, .84f, shale, 4.51f);
            Solid(0, 15, 24, .59f, 4.6f, scree);
            EntryWall(0, -1, 24, 4.6f, scree, 4.4f);
            Solid(0, -1, 4.4f, .56f, .53f, Timber, 2.7f);
            for (int j = -1; j <= 1; j += 2)
            {
                Solid(j * 12, 7, .59f, 16, 4.6f, shale);
                Solid(j * 3.1f, 1.89f, .49f, 5.94f, 4.6f, scree);
                Solid(j * 9, 3.1f, 5.9f, .52f, 4.6f, shale);
                Solid(j * 2.65f, 12, .59f, 6, 4.6f, scree);
                // Weathered exterior buttresses and stepped boulder crown.
                for (int k = 0; k < 4; k++)
                {
                    float x = j * (4.11f + 2.38f * k);
                    float depth = 1.2f + .87f * (k % 3);
                    float height = 5.1f + 1.31f * (k % 2);
                    Solid(x, -1 - depth * .5f, 2.44f, depth, height, k % 2 == 0 ? shale : scree);
                    g.Ball(V(x, height - .18f, -1), 1.91f, 1.89f, 1.98f, k % 2 == 0 ? scree : shale, 6, 4, .21f);
                    g.Ball(V(x, 5, 6.56f), 2.62f, k % 2 == 0 ? 3.44f : 2.96f, 7.46f, shale, 6, 4, .12f);
                }
                for (int k = 0; k < 5; k++)
                {
                    float z = -1.27f + k * 2.33f;
                    Solid(j * 2.3f, z, .4f, .45f, 3.78f, Timber);
                    Girder(V(j * 2.3f, 2.49f, z), V(j * 1.21f, 3.63f, z), .42f, .26f, CutWood);
                    if (j == 1) Box(0, 3.72f, z, 5.3f, .42f, .57f, Timber);
                    if (j == -1 && k % 2 == 0) FrontierLamp(-1.83f, 2.49f, z - .28f);
                }
                Solid(j * 8.8f, 12.32f, .44f, .44f, 4.6f, Timber);
                Box(j * 7.18f, 4.26f, 12.32f, 9.12f, .49f, .53f, Timber);
                Box(j * 6, 3.64f, 12.32f, .065f, .96f, .07f, Stove);
                FrontierLamp(j * 6, 2.91f, 12.32f);
                CaseStack(j * 9.3f, 1.43f, 2, Timber);
            }
            // The return air duct winds around both sides and across the rear of the drift.
            for (int j = -1; j <= 1; j += 2)
            {
                g.Tube(V(j * 12.63f, 3.48f, .31f), V(j * 12.63f, 3.48f, 15.77f), .37f, .37f, Stove, 8);
                for (int i = 0; i < 5; i++)
                {
                    float at = .64f + 3.5f * i;
                    float h = 4.92f + .36f * (i % 3);
                    Solid(j * 12.35f, at, 1.56f, 1.24f, h, i % 2 == 0 ? scree : shale);
                    Box(j * 12.74f, 3.47f, at, .94f, .21f, 1.31f, ore);
                    g.Ball(V(j * 11.58f, h - .34f, at), 2.18f, 2.07f, 2.15f, scree, 6, 3, .19f);
                }
                for (int i = 0; i < 3; i++)
                {
                    float x = j * (4 + 3.5f * i);
                    Solid(x, 15.77f, 1.24f, 1.26f, 5.37f, Timber);
                    Girder(V(x - j * 3.48f, .31f, 15.52f), V(x, 4.11f, 15.52f), .3f, .28f, Timber);
                }
                g.Tube(V(j * 12.93f, 3.48f, 15.64f), V(j * 1.6f, 3.48f, 15.64f), .37f, .37f, Stove, 8);
            }
            Solid(0, 15.64f, 4.76f, 1.27f, 5.48f, Soot);
            for (int j = 0; j < 9; j++) Box(0, 1.17f + .39f * j, 16.31f, 4.15f, .22f, .28f, Stove);
            Box(0, 4.86f, 16.32f, 4.51f, .21f, .19f, Brasswork);
            Solid(0, 8.99f, 12, .57f, 4.6f, shale);
            for (int k = 0; k < 12; k++)
                Box(k - 5.5f, 1.93f, 8.61f, .91f, 3.79f, .25f, k % 2 == 0 ? Timber : 0x744e37);
            for (int k = 0; k < 3; k++)
                Box(0, .62f + 1.31f * k, 8.38f, 12, .23f, .33f, Soot);
            for (int j = -1; j <= 1; j += 2)
            {
                Box(j * .8f, .145f, -5.15f, .11f, .15f, 23.27f, rail);
                Girder(V(j * 1.25f, 2.86f, 8.18f), V(j * 2.73f, 1.92f, 8.18f), .13f, .28f, Brasswork);
                Girder(V(j * 1.25f, .98f, 8.18f), V(j * 2.73f, 1.92f, 8.18f), .13f, .28f, Brasswork);
            }
            for (int i = 0; i < 23; i++) Box(0, .064f, -16 + i, 2.26f, .09f, .31f, Timber);
            // Parked ore cart on a short spur out of the way of the approach.
            Block(-5.38f, -10, 2.24f, 3.65f, 1.97f);
            for (int j = -1; j <= 1; j += 2)
            {
                Box(-5.38f + j * .8f, .093f, -10, .12f, .17f, 9.36f, rail);
                for (int k = -1; k <= 1; k += 2)
                    g.Tube(V(-5.38f + j * .69f, .53f, -10 + k), V(-5.38f + j * .99f, .53f, -10 + k), .35f, .35f, Stove, 8);
            }
            Box(-5.38f, 1.13f, -10, 2.21f, 1.12f, 3.56f, 0x86412e);
            Box(-5.38f, 1.67f, -10, 2.34f, .18f, 3.71f, 0x37282b);
            for (int k = 0; k < 8; k++)
                g.Ball(V(-5.8f + k % 2 * .85f, 1.75f, -11.25f + k / 2 * .82f), .58f, .48f, .65f, k == 3 ? ore : Soot, 6, 3, .2f);
            // Wheel house on top of the shaft, cable descending to the generator shed.
            for (int j = -1; j <= 1; j += 2)
            {
                for (int k = -1; k <= 1; k += 2)
                {
                    Girder(V(j * 2.94f, 5.23f, 4 + k * 2.71f), V(j * 1.22f, 14, 4 + k), .43f, .42f, Timber);
                    Girder(V(j * 2.94f, 5.23f, 4 + k * 2.71f), V(-j * 1.22f, 14, 4 + k), .27f, .19f, CutWood);
                }
                Box(j * 1.28f, 13.67f, 4, .56f, .56f, 3.41f, Timber);
            }
            g.Tube(V(0, 14, 3.55f), V(0, 14, 4.45f), 1.53f, 1.53f, Stove, 12);
            g.Tube(V(0, 14, 3.43f), V(0, 14, 4.56f), .53f, .53f, Signal, 8);
            Girder(V(0, 15.46f, 4), V(12, 5.71f, -8), .096f, .096f, Soot);
            Girder(V(1.46f, 14, 4), V(1.46f, 5.31f, 4), .15f, .15f, Soot);
            GableHall(12, -8.5f, 7, 8, 3.86f, 1.89f, 0x744936, 0x853c2a, 2.8f);
            Solid(14.36f, -8, 1.19f, 3.6f, 1.83f, Stove);
            for (int j = 0; j < 6; j++)
                Box(13.74f, 1.15f, -9.15f + .45f * j, .17f, .97f, .19f, 0x302925);
            g.Tube(V(14.36f, 1.74f, -7), V(14.36f, 6.72f, -7), .19f, .21f, Stove, 7);
            Clue(12, -6, ore);
            // Separator drum, feed cone and the ore chute feeding the assay counter.
            Solid(-5.13f, 13.52f, 2.3f, 1.69f, 1.27f, Stove);
            g.Tube(V(-5.13f, 1.26f, 13.52f), V(-5.13f, 2.28f, 13.52f), .71f, .71f, 0x795441, 10);
            g.Tube(V(-5.13f, 2.28f, 13.52f), V(-5.13f, 3.76f, 13.52f), .42f, 1.06f, ore, 10);
            g.Tube(V(-5.13f, 3.76f, 13.52f), V(-5.13f, 3.82f, 13.52f), 1.12f, 1.12f, Soot, 10);
            Girder(V(-5.44f, 1.88f, 13.07f), V(-7, .93f, 12.21f), .34f, .21f, rail);
            Block(-6.49f, 12.74f, 1.24f, 1.16f, 1.64f);
            Station(-7, 12, ore);
            for (int i = 0; i < 3; i++) CaseStack(4.57f + i * 2.42f, 13.94f, 1 + (i % 2), Stove);
        }

        void Depot()
        {
            const int brick = 0x92523f, blue = 0x2b454b, platform = 0x877e71;
            GableHall(0, 6, 28, 18, 5.47f, 3.68f, brick, blue, 4, LinenTrim);
            // Clock cupola over the concourse. Two hands show the same departure every night.
            Box(0, 8.12f, -1.52f, 5.74f, 6.29f, 4.79f, brick);
            for (int j = -1; j <= 1; j += 2)
            {
                Box(2.63f * j, 8.16f, -3.94f, .34f, 6.39f, .24f, LinenTrim);
                Sash(5 * j, -3.21f, 2.65f, 3.96f, 3.35f, Window);
                Sash(10.33f * j, -3.21f, 2.65f, 3.96f, 3.35f, Window);
                Sash(9 * j, 14.79f, 4.3f, 3.2f, 1.15f, Window);
                Box(9 * j, .43f, -3.24f, 10.25f, .78f, .21f, Soot);
                Box(j * 2.37f, 2.67f, -3.31f, .12f, .09f, .49f, Soot);
                FrontierLamp(j * 2.37f, 2.24f, -3.47f);
            }
            Box(0, 11.28f, -1.52f, 6.31f, .42f, 5.19f, LinenTrim);
            for (int i = 0; i < 8; i++)
                Box(0, 11.58f + i * .29f, -1.52f, 6.53f - .68f * i, .34f, 5.54f - .51f * i, blue);
            g.Tube(V(0, 8.76f, -3.89f), V(0, 8.76f, -4.11f), 2.13f, 2.13f, Soot, 20);
            g.Tube(V(0, 8.76f, -4.08f), V(0, 8.76f, -4.15f), 1.96f, 1.96f, LinenTrim, 20);
            for (int i = 0; i < 12; i++)
            {
                float a = i * Turn / 12;
                Box(1.68f * Sin(a), 8.76f + 1.68f * Cos(a), -4.17f, .13f, .15f, .07f, Soot);
            }
            Girder(V(0, 8.76f, -4.24f), V(1.06f, 9.18f, -4.24f), .16f, .15f, Soot);
            Girder(V(0, 8.76f, -4.26f), V(1.46f, 8.42f, -4.26f), .12f, .12f, Signal);

            // Separate ticket office, waiting benches, arrivals board and freight sorting bays.
            for (int j = -1; j <= 1; j += 2)
            {
                Solid(j * 4, 10.87f, .4f, 8.26f, 5.47f, brick);
                EntryWall(j * 9, 6.8f, 10, 5.47f, brick, 3.03f);
                Sash(j * 6, 6.59f, 1.85f, 2.08f, 1.17f, Window);
                Sash(j * 12, 6.59f, 1.85f, 2.08f, 1.17f, Window);
                for (int k = 0; k < 3; k++)
                {
                    float z = -.37f + 2.21f * k;
                    Block(8.89f * j, z, 7.53f, .73f, 1.1f);
                    Box(8.89f * j, .5f, z, 7.53f, .15f, .73f, CutWood);
                    Box(8.89f * j, .9f, z + .34f, 7.53f, .39f, .12f, Timber);
                    for (int leg = -1; leg <= 1; leg++)
                    {
                        Box(8.89f * j + 3.36f * leg, .25f, z, .16f, .47f, .63f, blue);
                        Box(8.89f * j + 3.36f * leg, .78f, z + .34f, .12f, .51f, .08f, blue);
                    }
                }
            }
            Box(0, 2.64f, 14.77f, 6.18f, 3.76f, .27f, Soot);
            for (int i = 0; i < 6; i++)
            {
                for (int k = 0; k < 3; k++)
                    Box(-1.88f + 1.86f * k, 1.34f + .51f * i, 14.61f, .77f + .35f * ((i + k) % 3), .16f, .08f, k == 2 ? Beacon : LinenTrim);
            }
            for (int k = 0; k < 4; k++)
            {
                CaseStack(5.46f, 8.48f + k * 1.61f, 1 + k % 3, 0x735443);
                CaseStack(12.66f, 8.48f + k * 1.61f, 1 + k % 2, Patina);
                Solid(-12.5f + k * 2.3f, 13.46f, 1.99f, 1.02f, 3.58f, Timber);
                for (int t = 0; t < 5; t++)
                {
                    Box(-12.5f + k * 2.3f, .51f + .64f * t, 12.93f, 1.77f, .53f, .12f, Soot);
                    Box(-12.73f + k * 2.3f, .41f + .64f * t, 12.84f, .74f, .21f, .21f, LinenTrim);
                }
            }
            // Unclaimed mail fills the stationmaster's pigeonholes behind the desk.
            Solid(9, 14.21f, 5.27f, .78f, 2.96f, Timber);
            for (int i = 0; i < 6; i++)
            {
                for (int k = 0; k < 4; k++)
                {
                    float x = 6.87f + .85f * i, y = .65f + .62f * k;
                    Box(x, y, 13.81f, .73f, .51f, .057f, Soot);
                    if ((i + 2 * k) % 3 != 0)
                        Box(x, y - .11f, 13.71f, .56f, .18f, .24f, (i + k) % 2 == 0 ? LinenTrim : 0xb88c68);
                }
            }
            Station(10, 11, Brasswork);
            GableHall(-12, -10.5f, 6.47f, 7.27f, 3.75f, 1.72f, Patina, blue, 2.68f);
            Clue(-12, -9, Signal);
            for (int k = 0; k < 4; k++)
            {
                float z = -12.64f + .82f * k;
                Solid(-14.2f, z, .83f, .72f, .81f, Stove);
                var end = V(-14.2f, 1.94f, z + .35f * (k % 2 == 0 ? -1 : 1));
                Girder(V(-14.2f, .75f, z), end, .13f, .13f, Soot);
                g.Ball(end, .17f, .17f, .17f, k == 3 ? Signal : Brasswork, 6, 3);
            }
            Floor(0, -16.15f, 34, 3.62f, platform);
            Solid(1, -15.77f, 16, 4.31f, .29f, blue, 4.14f);
            for (int i = 0; i < 4; i++)
            {
                float x = i * 4.7f - 6.1f;
                Solid(x, -15.65f, .28f, .29f, 4.17f, blue);
                Box(x, .38f, -15.65f, .43f, .76f, .44f, Soot);
                for (int j = -1; j <= 1; j += 2)
                    Girder(V(x, 2.92f, -15.65f), V(x, 4.15f, -15.65f + j * 1.84f), .23f, .21f, blue);
            }
            for (int n = -8; n <= 8; n++) Box(n * 2, .066f, -17.69f, 1.61f, .043f, .22f, Brasswork);
            // Mechanical semaphore facing the midnight line.
            Solid(14.74f, -15.68f, .29f, .39f, 7.73f, LinenTrim);
            Box(14.74f, 6.39f, -15.98f, .77f, 1.64f, .32f, Soot);
            for (int i = -1; i <= 1; i += 2)
                g.Tube(V(14.74f, 6.39f + i * .35f, -16.1f), V(14.74f, 6.39f + i * .35f, -16.24f), .25f, .25f, i == 1 ? Signal : 0x426750, 8);
            Box(13.01f, 6.76f, -15.95f, 3.21f, .54f, .16f, Signal);
            Box(11.97f, 6.76f, -15.95f, .52f, .56f, .2f, LinenTrim);
        }
    }
}

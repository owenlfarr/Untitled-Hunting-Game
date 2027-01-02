using System;
using System.IO;
using System.Threading;
using System.Diagnostics;
using System.Numerics;
using Raylib_cs;
using static Raylib_cs.Raylib;
using Key = Raylib_cs.KeyboardKey;
using static Ridge.M;
namespace Ridge
{
    public class Program
    {
        static bool Hold(Key key) => IsKeyDown(key);
        static bool Tap(Key key) => IsKeyPressed(key);
        static Keys Input(Game game)
        {
            var k = new Keys();
            var mouse = GetMousePosition();
            var delta = GetMouseDelta();
            k.mx = mouse.X * 1280 / GetScreenWidth();
            k.my = mouse.Y * 720 / GetScreenHeight();
            k.dx = delta.X;
            k.dy = delta.Y;
            k.x = (Hold(Key.D) ? 1 : 0) - (Hold(Key.A) ? 1 : 0);
            k.y = (Hold(Key.W) ? 1 : 0) - (Hold(Key.S) ? 1 : 0);
            k.held = IsMouseButtonDown(MouseButton.Left);
            k.click = IsMouseButtonPressed(MouseButton.Left);
            k.right = game.plan >= 0 ? IsMouseButtonPressed(MouseButton.Right) : IsMouseButtonDown(MouseButton.Right);
            k.attackUp = IsMouseButtonReleased(MouseButton.Left);
            k.wheel = GetMouseWheelMove();
            k.shift = Hold(Key.LeftShift);
            k.duck = Hold(Key.LeftControl);
            k.jump = Tap(Key.Space);
            k.jumpHeld = Hold(Key.Space);
            k.map = Tap(Key.M);
            k.craft = Tap(Key.C);
            k.tab = Tap(Key.Tab);
            k.build = Tap(Key.B);
            k.interact = Tap(Key.E);
            k.devNight = Tap(Key.L);
            k.spawn = Tap(Key.P);
            k.light = Tap(Key.F);
            k.heal = Tap(Key.H);
            k.useFood = Tap(Key.G);
            k.useWater = Tap(Key.T);
            k.reload = Tap(Key.R);
            k.repair = Tap(Key.J);
            k.upgrade = Tap(Key.U);
            k.salvage = Tap(Key.Delete);
            k.accept = Tap(Key.Enter);
            k.back = Tap(Key.Escape);
            k.ptt = IsWindowFocused() && Hold(Key.V);
            k.drop = Tap(Key.Q);
            k.del = Tap(Key.Backspace);
            for (int i = 1; i <= 6; i++)
                if (Tap((Key)(48 + i)))
                    k.number = i;
            for (int ch = GetCharPressed(); ch > 0; ch = GetCharPressed())
                if (ch < 127)
                    k.typed += (char)ch;
            if (game.page == Page.Join && (k.duck || (OperatingSystem.IsMacOS() && (Hold(Key.LeftSuper) || Hold(Key.RightSuper)))) && Tap(Key.V)) k.typed = GetClipboardText_() ?? "";
            if (Tap(Key.F11))
            {
                // Keep the same window, graphics context, input capture and network session.
                ToggleBorderlessWindowed();
                if (game.Captured) DisableCursor();
                k.dx=k.dy=0;
                k.click=k.back=false;
            }
            return k;
        }
        static void Server(string root, string code)
        {
            using var s = new Session(root, true);
            using var lobby = new Lobby();
            if (code != null && code != Lobby.Public && Lobby.Normalize(code).Length != 12)
                throw new ArgumentException("Use PUBLIC, a 12-character invite, or omit to generate a fresh private code.");
            s.Start("Server", true, s.CanResume, 0, code == Lobby.Public || code == null ? code : Lobby.Normalize(code), true);
            lobby.Host(s);
            Console.WriteLine("Untitled Hunting Game | " + Lobby.Format(s.code));
            bool stop = false;
            Console.CancelKeyPress += (o, e) => { e.Cancel = true; stop = true; };
            Stopwatch clock = Stopwatch.StartNew();
            while (!stop && !s.State.ended)
            {
                float dt = (float)clock.Elapsed.TotalSeconds;
                clock.Restart();
                lobby.Poll();
                if (lobby.failed) throw new IOException("Lobby service stopped");
                lobby.Publish(s);
                s.Update(dt, null);
                Thread.Sleep(8);
            }
            if (s.State.ended)
            {
                Thread.Sleep(1500);
                Console.WriteLine("Run ended. Recorded " + (s.State.day - 1) + " days.");
            }
        }
        public static void Main(string[] args)
        {
            var root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "NorthFork", "HushRidge-DLC");
            if (args.Length > 0 && (args[0] == "--lobby-test" || args[0] == "--internet-test"))
            {
                Checks.LobbyChecks(args[0] == "--internet-test");
                return;
            }
            if (args.Length > 0 && args[0] == "--network-test")
            {
                Checks.ConnectionChecks();
                return;
            }
            if (args.Length > 0 && args[0] == "--test")
            {
                Checks.RunAll();
                return;
            }
            if (args.Length > 0 && args[0] == "--server")
            {
                Server(root, args.Length > 1 ? args[1] : null);
                return;
            }
            if (args.Length > 0 && args[0] == "--models")
            {
                Gallery.Export(args.Length > 1 ? args[1] : "Gallery");
                return;
            }
            bool store = args.Length > 1 && args[0] == "--store";
            string storePath = store ? Path.GetFullPath(args[1]) : null;
            bool film = args.Length > 1 && args[0] == "--film";
            bool review = store || film || args.Length > 0 && args[0] == "--review";
            if (review)
                root = Path.Combine(Path.GetTempPath(), "HushQA-" + Guid.NewGuid().ToString("N"));
            var assets = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../Resources"));
            Directory.SetCurrentDirectory(OperatingSystem.IsMacOS() && File.Exists(Path.Combine(assets, "Print.png"))
                ? assets : AppContext.BaseDirectory);
            using var game = new Game(root);
            SetTraceLogLevel(TraceLogLevel.Warning);
            SetConfigFlags(ConfigFlags.ResizableWindow | ConfigFlags.AlwaysRunWindow | ConfigFlags.Msaa4xHint | (review ? ConfigFlags.HiddenWindow : 0));
            InitWindow(store ? 1920 : 1280, store ? 1080 : 720, "Untitled Hunting Game");
            SetWindowMinSize(854, 480);
            SetExitKey(Key.Null);
            SetTargetFPS(75);
            var render = new DesktopDraw(game.view);
            var print = LoadTexture("Print.png");
            SetTextureFilter(print, TextureFilter.Bilinear);
            if (store)
            {
                StoreGallery.Capture(game, render, storePath);
                CloseWindow();
                return;
            }
            if (film)
            {
                Encounter.Film(game, render, print, args[1]);
                CloseWindow();
                return;
            }
            if (args.Length > 0 && args[0] == "--creative")
                game.Start(false, creative: true);
            using var mixer = new Soundstage(game, review);
            bool capture = false;
            int frame = 0;
            while (!game.exit && !WindowShouldClose())
            {
                if (review && frame > 57)
                    break;
                Keys k = review ? Review(game, frame) : Input(game);
                float dt = review ? .035f : GetFrameTime();
                game.Step(k, dt);
                if (capture != game.Captured && !review)
                {
                    capture = game.Captured;
                    if (capture)
                        DisableCursor();
                    else
                        EnableCursor();
                }
                game.Prepare();
                mixer.Update();
                BeginDrawing();
                ClearBackground(Color.Black);
                render.Begin(game.view);
                game.Paint();
                render.End();
                float sx = GetScreenWidth() / 1280f, sy = GetScreenHeight() / 720f;
                foreach (var q in game.ui)
                {
                    DrawTexturePro(print, new Rectangle(q.sx, q.sy, q.sw, q.sh), new Rectangle(q.x * sx, q.y * sy, q.w * sx, q.h * sy), Vector2.Zero, 0, DesktopDraw.ColorOf(q.color, q.alpha));
                }
                EndDrawing();
                if (review)
                    CaptureReview(frame);
                frame++;
            }
            CloseWindow();
        }
        // Read the actual viewport. The Windows screenshot helper applies desktop DPI a second time.
        static unsafe void CaptureReview(int frame)
        {
            int w=GetScreenWidth(), h=GetScreenHeight();
            var shot=new Image { Width=w, Height=h, Mipmaps=1, Format=PixelFormat.UncompressedR8G8B8A8, Data=Rlgl.ReadScreenPixels(w,h) };
            try { ExportImage(shot,"test"+frame+".png"); }
            finally { UnloadImage(shot); }
        }
        static Keys Review(Game g, int frame)
        {
            var k = new Keys();
            if (frame>=49)
            {
                if(frame==49) g.Start(false,false,7524);
                g.S.clock=130;
                g.page=Page.Play;
                g.yaw=g.pitch=0;
                if(frame<=53)
                {
                    g.Self.held=I.Rifle;
                    g.Self.bag[I.Rifle]=1;
                    k.right=true;
                }
                if(frame==54)
                {
                    for(int id=(int)I.Pickaxe;id<(int)I.Count;id++) g.Self.bag[(I)id]=1;
                    g.page=Page.Pack;
                }
                if(frame==55) { g.page=Page.Pause; k.mx=720; k.my=503; k.click=true; }
                if(frame==56) { g.page=Page.Guide; k.wheel=-1; }
                if(frame==57) { g.page=Page.Map; k.mx=800; k.my=105; k.click=true; }
                return k;
            }
            if (frame >= 46)
            {
                if (frame == 46)
                {
                    Environment.SetEnvironmentVariable("HUSH_TRANSPORT", "lan");
                    Environment.SetEnvironmentVariable("HUSH_TEST_GROUP", Guid.NewGuid().ToString("N"));
                    g.ReturnToBrowser();
                }
                else if (frame == 47)
                {
                    g.publicHost = true;
                    g.lobby.rooms.Add(new Lobby.Event { name = "Pine", used = 2, online = 2, day = 7, ms = 54 });
                    g.lobby.rooms.Add(new Lobby.Event { name = "Spruce", used = 4, online = 4, day = 5, lan = true });
                    g.lobby.rooms.Add(new Lobby.Event { name = "Blackwater", used = 4, online = 3, day = 16, ms = 126 });
                }
                return k;
            }
            if (frame == 1)
            {
                g.Start(false, false, 7524);
                g.S.clock = 128;
                if (g.S.animals.Count == 0) g.session.sim.AddAnimal(K.Buck,g.session.Land.Point(0,6));
                g.S.animals[0].p = g.session.Land.Point(.54f, 5.55f);
                g.S.animals[0].yaw = -1.71f;
            }
            if (frame == 2)
            {
                g.S.clock = 430;
                g.S.animals[0].p = g.session.Land.Point(0, 4.64f);
                g.S.animals[0].kind = K.Hollow;
                g.S.animals[0].raise = 1;
                g.S.animals[0].yaw = 3.2f;
                g.S.animals[0].urge = 0;
                g.Self.light = true;
            }
            if (frame == 3)
                k.craft = true;
            if (frame == 4)
                k.build = true;
            if (frame == 5)
                k.tab = true;
            if (frame == 6)
            {
                k.back = true;
                g.S.clock = 22;
                g.Self.light = false;
                g.plan = 0;
                g.Self.bag.Give(I.Wood, 3);
                g.Self.bag.Give(I.Rock, 5);
            }
            if (frame == 7)
            {
                g.plan = -1;
                g.page = Page.Pause;
            }
            if (frame == 8)
                g.page = Page.Guide;
            if (frame == 9)
                g.page = Page.Options;
            if (frame == 10)
            {
                g.page = Page.Map;
            }
            if (frame >= 11)
            {
                g.page = Page.Play;
                g.pitch = 0;
                g.yaw = 0;
                g.S.clock = 140;
                g.Self.held = I.Rifle;
                g.Self.rounds = 5;
                g.Self.bag[I.Rifle] = 1;
                g.Self.bag[I.Arrow] = 8;
                if (frame == 12)
                {
                    g.S.animals[0].p = g.session.Land.Point(0, 11);
                    k.right = true;
                    g.Self.light = true;
                    g.S.clock = 472;
                }
                if (frame == 13)
                {
                    g.Self.held = I.Bow;
                    g.pull = .56f;
                    k.held = true;
                }
                if (frame == 14)
                {
                    g.Self.held = I.Shotgun;
                    k.click = true;
                    g.Self.shells = 2;
                }
                if (frame == 15)
                {
                    g.Self.notice = g.Self.actionTime = g.Self.flash = g.Self.cool = 0;
                    g.Self.p = g.session.Land.Point(61, 61);
                    g.pitch = .28f;
                    g.Self.light = false;
                }
                if (frame == 16)
                {
                    g.Self.p = g.session.Land.Point(-40, 42);
                    g.pitch = .56f;
                    g.yaw = .44f;
                    g.S.clock = 514;
                }
                if (frame == 17)
                {
                    g.Self.p = g.session.Land.Point(11.72f, 24.58f);
                    g.pitch = -.52f;
                }
                if (frame == 18)
                {
                    g.pitch = -.52f;
                    k.interact = true;
                }
                if (frame == 19)
                {
                    g.Self.p = g.session.Land.Point(-25, 40);
                    g.Self.held = I.Knife;
                }
                if (frame == 20)
                {
                    g.Self.p = g.session.Land.Point(0, 0);
                    g.Self.held = I.Spear;
                    g.S.structures.Add(new Piece { kind = B.Door, p = g.session.Land.Point(0, 3), open = true, hinge = 1, hp = 120 });
                }
                if (frame >= 22)
                {
                    var w = g.session.Land;
                    g.S.animals.Clear();
                    g.S.structures.Clear();
                    g.Self.p = w.Point(0,0);
                    g.Self.light = false;
                    g.Self.held = I.Axe;
                    g.Self.notice = g.Self.actionTime = g.Self.cool = 0;
                    g.Self.bag[I.Axe] = g.Self.bag[I.Rod] = g.Self.bag[I.SteelAxe] = 1;
                    if (frame == 22) { g.page = Page.Craft; g.select = 24; }
                    if (frame == 23) { g.page = Page.Build; g.select = (int)B.Garden; }
                    if (frame == 24) { g.Self.p = w.Point(39,-38); g.Self.light = true; }
                    if (frame == 25)
                    {
                        g.S.clock=500;
                        g.Self.light=true;
                        g.session.sim.AddAnimal(K.Mothman,w.Point(0,7),MathF.PI);
                        g.pitch=.51f;
                    }
                    if (frame == 26)
                    {
                        g.S.clock=500;
                        g.pitch=-.25f;
                        g.S.structures.Add(new Piece {kind=B.Fire,p=w.Point(-1,3),hp=60,fuel=200});
                        g.S.structures.Add(new Piece {kind=B.Garden,p=w.Point(1,3),hp=60,fuel=180});
                        g.S.structures.Add(new Piece {kind=B.Gate,p=w.Point(0,4.5f),hp=60});
                        g.S.structures.Add(new Piece {kind=B.Lantern,p=w.Point(1.4f,2),hp=50});
                    }
                    if (frame == 27)
                    {
                        g.session.sim.AddAnimal(K.BrownBear,w.Point(-2,5),MathF.PI);
                        g.session.sim.AddAnimal(K.BlackBear,w.Point(0,5),MathF.PI);
                        g.session.sim.AddAnimal(K.Moose,w.Point(2,5),MathF.PI);
                    }
                    if (frame == 28)
                    {
                        g.Self.p = w.Point(3.7f,1.2f);
                        g.Self.actionTime=.245f;
                        g.Self.strike=w.Point(3.7f,2.38f)+Up*1.18f;
                    }
                    if (frame == 29)
                    {
                        g.S.clock=500;
                        g.Self.light=true;
                        g.session.sim.AddAnimal(K.Wendigo,w.Point(-1.3f,5),MathF.PI);
                        g.session.sim.AddAnimal(K.Wechuge,w.Point(1.3f,5),MathF.PI);
                    }
                    if (frame == 30) g.Self.p=w.Point(-132,49);
                    if (frame == 31) { g.Self.p=w.Point(8,175); g.S.clock=490; g.Self.light=true; }
                    if (frame >= 33)
                    {
                        var cave=w.Sites.Find(z=>z.kind==Node.Cave);
                        g.Self.p=w.Chamber(cave,0,frame==33 ? 1 : frame==34 ? 11 : 24);
                        g.Self.light=true;
                        g.yaw=frame==34 ? MathF.PI/2 : 0;
                        g.pitch=frame==33 ? -.44f : -.12f;
                    }
                    if (frame >= 36)
                    {
                        g.Self.light=false;
                        g.Self.p=w.Point(-.3f,.1f+(frame-36)*.16f);
                        g.pitch=-.12f;
                        g.yaw=.01f*(frame-36);
                    }
                    if (frame == 32) { g.Self.held=I.Rod; g.Self.p=w.Point(-9,0); g.yaw=-MathF.PI/2; g.pitch=-.27f; k.click=true; }
                }
                if (frame == 21)
                {
                    g.Self.p = g.session.Land.Point(-44, 33);
                    g.pitch = .19f;
                    g.S.clock = 327;
                    g.Self.held = I.Spear;
                }
            }
            return k;
        }
    }
}

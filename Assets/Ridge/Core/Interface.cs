using System;
using System.Numerics;
using System.Linq;
using static Ridge.M;
using static System.MathF;
namespace Ridge
{
    public struct Print
    {
        public float x, y, w, h, sx, sy, sw, sh; public int color, alpha;
    }
    public partial class Game
    {
        const int Paper = 0xffefd3, Amber = 0xffae5a, Red = 0xe76c48, Ghost = 0xadb7a6, Dark = 0x101916, Sea = 0x89c7c7;
        int group; bool friends;
        void Quad(float x, float y, float w, float h, float sx, float sy, float sw, float sh, int c, int a = 255)
        {
            if (w > 0 && h > 0)
                ui.Add(new Print { x = x, y = y, w = w, h = h, sx = sx, sy = sy, sw = sw, sh = sh, color = c, alpha = a });
        }
        void Rect(float x, float y, float w, float h, int c, int a = 255) => Quad(x, y, w, h, 989, 28, 3, 3, c, a);
        void Text(string text, float x, float y, float size = 22, int c = Paper, int a = 255, bool mid = false)
        {
            float start = x, step = size * .484f;
            if (mid)
                x -= step * text.Length * .5f;
            foreach (char ch in text)
            {
                if (ch == '\n')
                {
                    y += size * 1.08f;
                    x = start;
                    continue;
                }
                int j = ch - 32;
                if (j > 0 && j < 96)
                    Quad(x - size * .106f, y, size * .6667f, size, (j % 16) * 32, (j / 16) * 48, 32, 48, c, a);
                x += step;
            }
        }
        bool Hover(float x, float y, float w, float h) => k.mx >= x && k.mx < x + w && k.my >= y && k.my < y + h;
        bool Button(string text, float x, float y, float w, float h = 44, bool active = false, float font = 22)
        {
            bool over = Hover(x, y, w, h);
            Rect(x, y, w, h, over ? Amber : active ? 0x694329 : 0x26332e, over ? 255 : 225);
            if (active && !over)
                Rect(x, y, 4, h, Amber);
            Text(text, x + 16, y + (h - font) * .49f, font, over ? Dark : active ? Amber : Paper);
            return over && k.click;
        }
        void Panel(string heading)
        {
            if (!vr) Rect(0, 0, 1280, 720, 0x08110e, 139);
            else
            {
                Rect(154,40,972,640,0x583622);
                Rect(160,46,960,628,0xcdab77);
                Rect(173,53,934,614,Dark);
                for (int y=83;y<660;y+=62) Rect(149,y,38,11,0xe2bd7d);
            }
            Rect(173, 53, 934, 614, Dark, 246);
            Text(heading, 211, 83, 37, Paper);
            Rect(212, 138, 854, 2, 0x556057);
            if (Button("BACK", 947, 80, 118, 42, false, 21))
            {
                if(page==Page.Confirm && replaceAsHost) { page=Page.Join; return; }
                if(page==Page.Guide) leaf=-1;
                if (page == Page.Guide || page == Page.Options || page == Page.Records)
                {
                    page = backPage;
                    Codec.Save(config, settings);
                }
                else
                    page = Live ? Page.Play : Page.Title;
            }
        }
        void Open(Page p)
        {
            backPage = page;
            page = p;
        }
        static string CreatureLabel(K kind)
        {
            string name = kind.ToString();
            var label = new System.Text.StringBuilder(name.Length + 8);
            for (int i = 0; i < name.Length; i++)
            {
                if (i > 0 && char.IsUpper(name[i])) label.Append(' ');
                label.Append(name[i]);
            }
            return label.ToString().ToUpperInvariant();
        }
        static readonly K[] spawnKinds = (K[])Enum.GetValues(typeof(K));
        static readonly string[] spawnLabels = spawnKinds.Select(CreatureLabel).ToArray();
        static readonly string[] spawnActions = spawnLabels.Select(label => "SPAWN " + label + " AHEAD").ToArray();
        void SpawnMenu()
        {
            Panel("CREATURE SPAWNER");
            if (!Live || !S.creative || session.Remote)
            {
                Text("Available in Creative mode.", 212, 190, 22, Ghost);
                return;
            }
            if (Button("WILDLIFE", 212, 158, 200, 42, !spawnMonsters, 19)) spawnMonsters = false;
            if (Button("MONSTERS", 425, 158, 200, 42, spawnMonsters, 19)) spawnMonsters = true;
            Text(spawnMonsters ? "Choose a creature from the dark." : "Choose an animal to bring into the world.", 212, 216, 18, Ghost);
            if ((spawnKind >= K.Hollow) != spawnMonsters)
                spawnKind = spawnMonsters ? K.Hollow : K.Buck;
            int start = spawnMonsters ? (int)K.Hollow : 0;
            int end = spawnMonsters ? spawnKinds.Length : (int)K.Hollow;
            for (int index = start; index < end; index++)
            {
                int i = index - start;
                float x = 212 + (i % 3) * 286;
                float y = 252 + (i / 3) * 51;
                if (Button(spawnLabels[index], x, y, 270, 43, spawnKind == spawnKinds[index], 17))
                    spawnKind = spawnKinds[index];
            }
            if (Button(spawnActions[(int)spawnKind], 212, 565, 420, 52, true, 20))
            {
                Vector3 p = session.Land.Ground(Self.p + Dir(Self.yaw) * 7);
                session.sim.AddAnimal(spawnKind, p, Self.yaw + PI);
                Self.Say(spawnLabels[(int)spawnKind] + " spawned", 2.2f);
                page = Page.Play;
            }
            Text("P opens this menu  /  E or ESC closes it", 653, 581, 17, Ghost);
        }
        void Layout()
        {
            watchDrawn = false;
            switch (page)
            {
                case Page.Title:
                    Title();
                    break;
                case Page.Furnace:
                    FurnaceMenu();
                    break;
                case Page.Zip:
                    ZipMenu();
                    break;
                case Page.Spawn:
                    SpawnMenu();
                    break;
                case Page.Map:
                    MapScreen();
                    break;
                case Page.Confirm:
                    SavedWorlds();
                    break;
                case Page.Play:
                    if (Live && vr) FieldWatch();
                    else if (Live) DrawHud();
                    break;
                case Page.Pause:
                    Pause();
                    break;
                case Page.Join:
                    Connect();
                    break;
                case Page.Wait:
                    Panel(session.Remote ? "Joining expedition..." : "Finding host...");
                    if (page != Page.Wait) ReturnToBrowser();
                    else Text("Back to cancel", 214, 201, 21, Ghost);
                    break;
                case Page.Records:
                    Records();
                    break;
                case Page.Options:
                    Options();
                    break;
                case Page.Guide:
                    Guide();
                    break;
                case Page.End:
                    Results();
                    break;
                default:
                    if (Live)
                        Inventory();
                    break;
            }
            if (vr && page != Page.Play && k.mx>=0 && k.mx<1280 && k.my>=0 && k.my<720)
            {
                Rect(k.mx - 5, k.my - 5, 10, 10, Amber);
                Rect(k.mx - 2, k.my - 2, 4, 4, Paper);
            }
        }
        string[] worldFiles=Array.Empty<string>();
        int worldPage;
        void BrowseWorlds(bool host)
        {
            replaceAsHost=host;
            worldFiles=session.Worlds();
            worldPage=0;
            page=Page.Confirm;
        }
        void SavedWorlds()
        {
            Panel(replaceAsHost ? "Host a saved world" : "Saved worlds");
            for(int i=0;i<6 && worldPage*6+i<worldFiles.Length;i++)
            {
                string file=worldFiles[worldPage*6+i];
                var parts=System.IO.Path.GetFileNameWithoutExtension(file).Split('-');
                string label=parts.Length>=5 ? parts[2]+"   /   Seed "+parts[3] : "Original expedition";
                string date=System.IO.File.GetLastWriteTime(file).ToString("MMM d, yyyy  HH:mm");
                if(Button(label+"      "+date,212,168+i*60,850,50,false,21))
                {
                    session.SelectWorld(file);
                    Start(replaceAsHost,true);
                    return;
                }
            }
            if(worldPage>0 && Button("Previous",212,550,190,45)) worldPage--;
            if((worldPage+1)*6<worldFiles.Length && Button("Next",420,550,190,45)) worldPage++;
            if(vr && !replaceAsHost && Button("New solo",856,550,206,45)) Start(false);
        }
        void Title()
        {
            if (vr) { CampBoard(); return; }
            Quad(0, 0, 874, 720, 1, 710, 957, 8, 0x060f0d, 248);
            Quad(72, 49, 46, 39, 0, 756, 259, 209, Amber);
            Text("APPALACHIAN  /  SURVIVAL HORROR", 129, 59, 19, Paper);
            Quad(65, 141, 535, 134, 0, 320, 600, 150, 0xffffff);
            Rect(67, 295, 528, 2, Amber, 172);
            string[] list = session.CanResume ? new[] { "Continue", "Saved worlds", "New solo run", "Creative mode", "Multiplayer", "Records", "Options", "Field guide" } : new[] { "New solo run", "Multiplayer", "Creative mode", "Records", "Options", "Field guide" };
            float y = list.Length==8 ? 323 : 350;
            for (int i = 0; i < list.Length; i++, y += 42)
            {
                bool over = Hover(62, y, 350, 41);
                bool act = over && k.click || k.accept && i == 0;
                if (over)
                {
                    Rect(66, y + 1, 335, 40, Amber, 244);
                    Text(">", 369, y + 6, 25, Dark);
                }
                else if (i == 0)
                    Rect(67, y + 6, 4, 29, Amber);
                Text(list[i].ToUpperInvariant(), 85, y + 7, 24, over ? Dark : i == 0 ? Amber : Paper);
                if (act)
                    switch (list[i])
                    {
                        case "Continue":
                            Start(false, true);
                            break;
                        case "Saved worlds":
                            BrowseWorlds(false);
                            break;
                        case "New solo run":
                            Start(false);
                            break;
                        case "Creative mode":
                            Start(false, false, 0, true);
                            break;
                        case "Multiplayer":
                            ReturnToBrowser();
                            break;
                        case "Records":
                            Open(Page.Records);
                            break;
                        case "Options":
                            Open(Page.Options);
                            break;
                        case "Field guide":
                            Open(Page.Guide);
                            break;
                    }
            }
            if (Button("QUIT", 1130, 643, 104, 42, false, 20))
                exit = true;
            if (status != "")
            {
                Rect(45, 666, 1000, 37, Dark, 220);
                Text(status, 64, 673, 19, Amber);
            }
        }
        void Scope()
        {
            // Scan-line lens mask, etched duplex crosshair and range dots.
            const int r = 303;
            for (int y = -360; y < 360; y += 3)
            {
                float dx = Sqrt(Max(0, r * r - y * y));
                Rect(0, 360 + y, 640 - dx, 3, 0x050606);
                Rect(640 + dx, 360 + y, 640 - dx, 3, 0x050606);
                if (dx < 1)
                    continue;
                float inner = Sqrt(Max(0, (r - 16) * (r - 16) - y * y));
                Rect(640 - dx, 360 + y, dx - inner, 3, 0x384341, 189);
                Rect(640 + inner, 360 + y, dx - inner, 3, 0x252b2b, 225);
            }
            // Knurled metal, worn index ticks, recessed screws and elevation cap.
            for (int tick=0;tick<120;tick++)
            {
                float a=tick*Turn/120;
                float sx=Sin(a), sy=-Cos(a);
                int length=tick%10==0 ? 11 : tick%5==0 ? 7 : 3;
                for(int d=0;d<length;d+=2)
                    Rect(Round(639+sx*(301-d)),Round(359+sy*(301-d)),2,2,
                        tick%10==0 ? 0xd1b079 : 0x89938c,210);
                if (tick%30==15)
                {
                    float x=Round(640+sx*295),y=Round(360+sy*295);
                    Rect(x-6,y-6,12,12,0x101316);
                    Rect(x-4,y-4,8,8,0xa79c83);
                    Rect(x-3,y-1,6,2,0x433f38);
                }
            }
            Rect(598,31,84,25,0x343a38);
            Rect(602,27,76,4,0x7c7764);
            for(int j=0;j<14;j++) Rect(601+j*6,34,3,18,0x111614);
            Rect(638,50,4,15,0xe3b66c);
            Rect(353, 359, 574, 2, 0x0c0d0c);
            Rect(639, 73, 2, 574, 0x0c0d0c);
            for (int j = -1; j <= 1; j += 2)
            {
                Rect(640 + (j < 0 ? -287 : 106), 357, 181, 6, 0x0c0d0c);
                for (int q = 1; q < 6; q++)
                {
                    Rect(639 + 18 * j * q, 354, 2, 12, 0x0c0d0c);
                    Rect(633, 359 + 18 * j * q, 14, 2, 0x0c0d0c);
                }
            }
            Rect(637, 357, 6, 6, 0xf05234);
            Rect(636, 467, 8, 176, 0x0d0e0d);
            for (int n=1;n<=3;n++)
            {
                int span=7+9*n;
                Rect(640-span,359+n*36,span*2,2,0x101411);
                Text((n*2).ToString(),646+span,350+n*36,15,0x171b17);
            }
            Text("4X   /   40", 697, 542, 15, 0xb2ceb8);
        }
        public void DrawHud()
        {
            var h = Self;
            if (zoom && !vr && h.held == I.Rifle)
                Scope();
            if (h.held==I.Camera && zoom)
            {
                for(int x=-1;x<=1;x+=2) for(int y=-1;y<=1;y+=2)
                {
                    Rect(640+x*280-(x>0?55:0),360+y*180,55,3,Paper);
                    Rect(640+x*280,360+y*180-(y>0?55:0),3,55,Paper);
                }
                Rect(635,359,11,2,Paper);Rect(639,355,2,11,Paper);
                Text("FILM   "+h.bag[I.Film],640,505,20,Amber,255,true);
            }
            if (h.held == I.Glass && (zoom || vr && h.aiming)) BinocularMask();
            float seconds = (S.Night ? S.NightEnd : 360) - S.clock;
            string phase = S.BloodMoon ? "RED " : S.Night ? "NIGHT " : "DAY ";
            var sky = S.Weather.ToString().ToUpperInvariant();
            if (h.Alive && (h.water <= 0 || h.food <= 0 || h.warm < 12))
                Text(h.water <= 0 ? "DEHYDRATION" : h.food <= 0 ? "STARVATION" : "HYPOTHERMIA", 640, 452, 21, Red, 255, true);
            if (h.hit > 0)
            {
                float alpha = Sat(h.hit * 1.8f);
                float angle = Delta(h.yaw, h.damageYaw);
                for (int n = 0; n < 15; n++)
                {
                    int shade = (int)(alpha * (156 - 10 * n));
                    Rect(n * 7, 0, 7, 720, 0xb5351d, shade);
                    Rect(1273 - n * 7, 0, 7, 720, 0xb5351d, shade);
                    Rect(0, n * 5, 1280, 5, 0xb5351d, shade);
                    Rect(0, 715 - n * 5, 1280, 5, 0xb5351d, shade);
                    Rect(636 + Sin(angle) * (99 + n) - n * .5f, 356 - Cos(angle) * (99 + n), 8 + n, 4, 0xff492c);
                }
                Rect(556, 415, 168, 37, 0x260e09, 195);
                Text("HIT   /   " + (int)h.hp + " HP", 640, 422, 23, Red, 255, true);
            }
            Rect(28, 24, 228, 76, Dark, 181);
            Rect(28, 24, 4, 76, S.Night ? Sea : Amber);
            int region=Almanac.Region(h.p,S.seed);
            Text(Almanac.Names[region].ToUpperInvariant(),46,91,16,Almanac.Ink[region]);
            Text(phase + S.day.ToString("00"), 46, 32, 27);
            Text(((int)seconds / 60).ToString("00") + ":" + ((int)seconds % 60).ToString("00"), 158, 35, 21, Amber);
            Text(new[] { "Summer", "Autumn", "Winter", "Spring" }[S.Season] + " / " + sky, 46, 67, 17, Ghost);
            if (S.creative && !vr && !zoom)
            {
                Rect(28, 116, 272, h.freeFlight ? 70 : 49, Dark, 191);
                Text(h.freeFlight ? "CREATIVE  /  FLYING" : "CREATIVE  /  P  SPAWN", 43, 120, 18, Sea);
                Text(h.freeFlight ? "Double-tap SPACE to land" : "Double-tap SPACE to fly", 43, 141, 17);
                if (h.freeFlight) Text("SPACE up   CTRL down   P spawn", 43, 162, 16, Amber);
            }
            string[] compass = { "N", "NE", "E", "SE", "S", "SW", "W", "NW" };
            if (settings.pinSeed == S.seed && settings.pinned[settings.pinIndex])
            {
                var pin = settings.pins[settings.pinIndex];
                float difference = Delta(yaw,Angle(pin-h.p));
                float distance = D(pin,h.p);
                string hint = distance < 4 ? "ARRIVED" : ((int)distance + " m");
                float px = 640+Clip(difference*237,-318,318);
                Rect(px-70,66,140,27,Dark,191);
                Text((difference<-.09f ? "< " : "")+"P"+(settings.pinIndex+1)+"  "+hint+(difference>.09f ? " >" : ""),px,69,17,Amber,255,true);
            }
            int cardinal = ((int)Round(yaw * 4 / PI) % 8 + 8) % 8;
            Rect(578, 24, 124, 33, Dark, 151);
            Text(compass[cardinal] + "  " + (((int)(yaw * 180 / PI) % 360 + 360) % 360).ToString("000"), 640, 29, 21, Paper, 255, true);
            if (session.Serving || session.Remote)
            {
                Rect(980, 24, 266, 41 + S.players.Count * 26, Dark, 191);
                Text("PARTY  /  " + RoomLabel, 999, 32, 18, Amber);
                if (session.Serving && lobby != null)
                {
                    Rect(980, 65 + S.players.Count * 26, 266, 30, Dark, 191);
                    Text(lobby.status, 999, 67 + S.players.Count * 26, 17, Sea);
                }
                int j = 0;
                foreach (var player in S.players)
                    Text(player.name + "  " + (!player.online ? "AWAY" : player.Alive ? ((int)player.hp) + " HP" : "DOWN"), 999, 63 + 26 * j++, 18, player.Alive ? Paper : Red);
            }
            string[] labels = { "HEALTH", "FOOD", "WATER", "WARMTH", "STAMINA" };
            float[] values = { h.hp, h.food, h.water, h.warm, h.energy };
            int[] colors = { Red, 0xe6bc70, Sea, 0xe99152, 0x9eb976 };
            Rect(28, 539, 235, 150, Dark, 187);
            for (int i = 0; i < 5; i++)
            {
                float y = 553 + i * 26;
                Text(labels[i], 43, y, 17, values[i] < 18 ? Red : Paper);
                Rect(124, y + 5, 121, 8, 0x495149);
                Rect(124, y + 5, 121 * Sat(values[i] / 100), 8, colors[i]);
            }
            if (!h.Alive)
            {
                Rect(380, 286, 520, 117, Dark, 222);
                Text(h.cause, 640, 285, 24, Amber, 255, true);
                Text(h.dead ? "SPECTATING  /  " + POV.name : "DOWNED   /   " + (int)h.down + "s", 640, 311, 27, Red, 255, true);
                Text(h.dead ? "Survive to dawn to regroup" : "A teammate can revive you", 640, 356, 21, Paper, 255, true);
                return;
            }
            string eq = Catalog.Name(h.held).ToUpperInvariant();
            if(h.held==I.Camera) eq+="  "+h.bag[I.Film];
            if(!vr && !zoom && S.day==1 && S.clock<90) Text("M   /   FIELD LOG",44,475,17,Amber);
            if (h.held == I.Bow)
                eq += "   " + h.bag[I.Arrow];
            if (Catalog.Ranged(h.held))
                eq += "   " + Belt.Loaded(h) + "/" + Belt.Count(h);
            Rect(982, 610, 265, 79, Dark, 181);
            Text(h.reload > 0 ? "RELOADING" : eq, 1002, 622, 22, Paper);
            Text((h.light ? "LIGHT ON " : "LIGHT OFF ") + (int)h.cell + "%", 1002, 654, 17, Amber);
            if (VoiceParty)
            {
                Rect(982, 575, 265, 31, Dark, 181);
                Text(MicLabel, 995, 581, 16, voiceDown && micActive ? Sea : Amber);
            }
            if (plan < 0)
            {
                if (!zoom && !vr)
                {
                    Rect(637, 357, 6, 6, Dark);
                    Rect(638, 358, 4, 4, Paper);
                }
                if (h.sheltered)
                    Text("WARM SHELTER  +", 44, 510, 18, Sea);
                if (!vr && !zoom)
                {
                    DrawHotbar(h, 439, 561, false);
                }
                if (pull > 0)
                    Rect(591, 379, 98 * pull, 4, Amber);
                string hint = zoom ? null : vr && vrRideFrom!=0 ? "Hold the gold bar with both hands" : S.Hint(h, session.Land);
                if (hint != null)
                {
                    var t = (hint.StartsWith("[U]") || hint.StartsWith("RMB aim") || hint.StartsWith("Iron wall") ? "" : h.held == I.Rod && (hint.StartsWith("Cast ") || hint.StartsWith("Wait for a bite") || hint.Contains("Reel in")) ? (vr ? "" : "[LMB]   ") : h.climbing || hint.StartsWith("Swing") ? "" : vr ? "GRIP   " : "[E]   ") + hint;
                    float w = t.Length * 10.9f + 40;
                    Rect(640 - w * .5f, 492, w, 44, Dark, 215);
                    Text(t, 640, 503, 22, Paper, 255, true);
                }
                if (S.day == 1 && S.clock < 64)
                {
                    Rect(363, 634, 554, 55, Dark, 180);
                    Text(vr ? "B   PACK     X   BUILD     Y   CRAFT" : "TAB  PACK    C  CRAFT    B  BUILD    F  LIGHT", 640, 642, 18, Paper, 255, true);
                    Text("Campfire  3 timber + 2 stone    /    Bench  5 timber + 2 stone", 640, 664, 17, Amber, 255, true);
                }
            }
            else
            {
                string err;var ghost = plan==(int)B.Trophy?S.TrophyPreview(h,session.Land,trophySpecies,rot,out err):S.Preview(h,session.Land,(B)plan,rot,out err);
                Rect(310, 167, 660, 105, Dark, 221);
                Text(Catalog.Plans[plan].name + "   /   " + Catalog.Cost(S.PlacementCost(ghost)), 640, 179, 22, Amber, 255, true);
                Text(err != "" ? err : Catalog.Deck((B)plan) ? (h.pitch > .22f ? "Upper floor  /  Aim level to lower" : "Floor  /  Aim up for next story") : "Ready to place", 640, 209, 19, err != "" ? Red : Sea, 255, true);
                Text(vr ? "Main trigger  Place    A  Rotate    B  Exit" : "LMB  Place    R  Rotate    Esc  Exit", 640, 239, 19, Paper, 255, true);
            }
            if (h.notice > 0)
                Notice(h.message);
            if (vr && settings.comfort && Abs(k.x) + Abs(k.y) > .3f)
            {
                Rect(0, 0, 1280, 35, 0, 98);
                Rect(0, 685, 1280, 35, 0, 98);
            }
        }
        void Notice(string s)
        {
            if (string.IsNullOrEmpty(s))
                return;
            if (s.Contains("\n"))
            {
                Rect(260, 139, 760, 186, Dark, 240);
                Text(s, 286, 164, 21, Paper);
            }
            else
            {
                float w = Min(884, s.Length * 10 + 42);
                Rect(640 - w / 2, 111, w, 42, Dark, 199);
                Text(s, 640, 122, 20, Amber, 255, true);
            }
        }
        public void SwapToolHand()
        {
            settings.left = !settings.left;
            pull = 0;
            Codec.Save(config, settings);
        }
        void HandButton(float x, float y, float width)
        {
            if (Button(settings.left ? "Switch to right hand" : "Switch to left hand", x, y, width, 40, false, 20))
                SwapToolHand();
        }
        void Pause()
        {
            Panel(session.Serving || session.Remote ? "Party  /  Time continues" : "Paused");
            if (Button("Return to woods", 211, 165, 410))
                page = Page.Play;
            if (Button("Field guide", 211, 224, 410))
                Open(Page.Guide);
            if (Button("Options", 211, 283, 410))
                Open(Page.Options);
            if (Button("Records", 211, 342, 410))
                Open(Page.Records);
            if (Button("Map", 211, 401, 410))
                page = Page.Map;
            if (Button(session.Remote ? "Disconnect" : "Save and leave", 211, 485, 410))
                Leave();
            if (!Live)
                return;
            Text("SEED   " + S.seed, 679, 175, 23, Amber);
            Text("East " + (int)Self.p.X + "   North " + (int)Self.p.Z, 679, 221, 20);
            Text("Wind   " + ((int)(S.wind * 180 / PI)) + " deg", 679, 252, 20);
            if (session.Serving || session.Remote)
                Text(session.code == Lobby.Public ? "Public lobby" : "Invite   " + RoomLabel, 679, 303, 24, Sea);
            if (session.Serving && lobby != null)
                Text(lobby.status,679,340,20,lobby.failed ? Red : lobby.listed ? Sea : Amber);
            if (vr) HandButton(679, 425, 330);
            if (Button("Monster book", 679, 485, 330))
            {
                leaf = Almanac.First(Almanac.Region(Self.p,S.seed));
                Open(Page.Guide);
            }
            Text("Dawns survived   " + (S.day - 1), 679, 386, 22);
        }
        void Edit(string name, ref string value, int idx, float y, int max)
        {
            Text(name, 213, y + 9, 20, Ghost);
            if (Button(value + (field == idx ? "_" : ""), 425, y, 635, 43, field == idx, 21))
                field = idx;
            if (field == idx)
            {
                if (k.del && value.Length > 0)
                    value = value.Substring(0, value.Length - 1);
                foreach (char ch in k.typed)
                    if (value.Length < max && (ch >= ' ' && ch < 127))
                        value += ch;
            }
        }
        void Keyboard(float y)
        {
            string chars = "1234567890.QWERTYUIOPASDFGHJKLZXCVBNM-_";
            for (int i = 0; i < chars.Length; i++)
                if (Button("" + chars[i], 211 + i % 14 * 60, y + i / 14 * 44, 56, 40))
                {
                    char a = chars[i];
                    if (field == 0 && settings.name.Length < 15)
                        settings.name += a;
                    if (field == 2 && invite.Length < 12)
                        invite = Lobby.Normalize(invite + a);
                }
            if (Button("DELETE", 893, y + 88, 156, 40))
            {
                string v = field == 0 ? settings.name : invite;
                if (v.Length > 0)
                    v = v.Substring(0, v.Length - 1);
                if (field == 0)
                    settings.name = v;
                if (field == 2)
                    invite = v;
            }
        }
        void Records()
        {
            Panel(session.Remote ? "Server records" : "Local records");
            for (int i = 0; i < 5; i++)
                if (Button(i == 0 ? "All" : i + "P", 212 + i * 105, 164, 95, 39, group == i, 19))
                    group = i;
            if (Button(friends ? "Friends only" : "All crews", 772, 164, 288, 39, friends, 19))
                friends = !friends;
            if (friends)
                Edit("Friends (CSV)", ref settings.friends, 5, 219, 55);
            var names = settings.friends.ToLowerInvariant().Split(',').Select(x => x.Trim()).ToArray();
            int row = 0;
            foreach (var r in session.scores)
            {
                if ((group != 0 && r.players.Length != group) || (friends && !r.players.Any(x => names.Contains(x.ToLowerInvariant()))))
                    continue;
                float y = 297 + row * 40;
                Text((row + 1).ToString("00"), 213, y, 20, Ghost);
                Text(string.Join("  ", r.players), 264, y, 19);
                Text(r.days + " days", 937, y, 20, Amber);
                if (++row == 8)
                    break;
            }
            if (row == 0)
                Text("No completed runs in this group.", 212, 313, 22, Ghost);
        }
        bool Toggle(string label, bool val, int x, int y) => Button(label + "   " + (val ? "ON" : "OFF"), x, y, 404, 40, val, 19) ? !val : val;
        void Options()
        {
            Panel("Options");
            var p = settings;
            if (Button("Volume      " + (int)(p.sound * 100) + "%", 212, 168, 404, 40))
                p.sound = p.sound >= .99f ? 0 : p.sound + .125f;
            if (vr)
            {
                if (Button("Hand pitch   "+p.handPitch.ToString("+0;-0;0")+" deg",212,219,404,40))
                    p.handPitch = p.handPitch>=30 ? -30 : p.handPitch+5;
            }
            else if (Button("Look speed  " + p.sensitivity.ToString("0.00"), 212, 219, 404, 40))
                p.sensitivity = p.sensitivity >= 2 ? .5f : p.sensitivity + .25f;
            p.low = Toggle("Short view distance", p.low, 212, 270);
            bool voice = Toggle("Mic / push to talk", p.voice, 212, 321);
            if (voice != p.voice)
            {
                if (!voice) session.ForgetVoice();
                p.voice = voice;
                micError = null;
            }
            p.mute = Toggle("Mute nearby players", p.mute, 212, 372);
            bool allow = Toggle("Let mimics replay me", p.allowEcho, 212, 423);
            if (!allow && p.allowEcho)
                session.ForgetVoice();
            p.allowEcho = allow;
            if (vr) HandButton(652, 168, 404);
            else p.left = Toggle("Left hand", p.left, 652, 168);
            p.seated = Toggle("Seated VR", p.seated, 652, 219);
            p.smooth = Toggle("Smooth turn", p.smooth, 652, 270);
            p.comfort = Toggle("Comfort edges", p.comfort, 652, 321);
            if (Button("Height   " + p.height.ToString("+0.0;-0.0;0.0") + " m", 652, 372, 404, 40))
                p.height = p.height > .39f ? -.4f : p.height + .1f;
            if (vr)
            {
                if (Button("Reset hand pitch",652,423,404,40)) p.handPitch=0;
            }
            else p.blur = Toggle("Tool motion blur", p.blur, 652, 423);
            Text(vr ? "Hold the off-hand trigger to talk to nearby players." :
                "Hold V to talk to nearby players. Release to mute your mic.", 212, 496, 20);
            Text("Mimic replay keeps recent speech in host memory until you leave\nor opt out. Use voice only with a trusted party.", 212, 541, 20, Ghost);
        }
        void Guide()
        {
            if (leaf >= 0) { Bestiary(); return; }
            Panel("Field guide");
            if (Button("Open research journal", 211, 599, 370))
                leaf = Live ? Almanac.First(Almanac.Region(Self.p,S.seed)) : 0;
            string[] pc = { "WASD  Move    Shift  Run    Ctrl  Crouch    Space  Jump", "E  Interact / revive    LMB  Attack    RMB  Aim    R  Reload", "1-6  Use slot / assign in pack    Wheel  Tools    F  Light    V  Talk    Esc  Pause", "Tab  Pack    C  Craft    B  Build    R  Rotate    LMB  Place", "H  Heal   G  Eat   T  Drink   J  Repair   U  Upgrade   Axe  Dismantle   M  Map" };
            string[] xr = { "Left stick moves. Right turns. Menu opens map and saves.", "Grip and pull to grab. Swing to chop. Hold trigger to dismantle.", "B pack   X build   Y craft   A light / rotate   Main trigger places", "Raise your off wrist and look at it. Press A to cycle the watch.", "Draw with off grip. Grip belt ammo and insert into gun.", "Release grips and triggers. Hands close + Y swaps hands." };
            int i = 0;
            foreach (var line in vr ? xr : pc)
                Text(line, 212, 165 + (vr ? 30 : 34) * i++, 21);
            Text("BEFORE DARK", 212, 361, 20, Amber);
            Text("Build a fire for 3 timber and 2 stone. Cook or boil with it.\nPlace a workbench for 5 timber and 2 stone. Stand by it to craft.\nRecipes > More has picks and sickles. Mine rocks. Smelt ore in a furnace.", 212, 404, 21, Paper);
            Text("AT NIGHT", 212, 503, 20, Amber);
            Text("Keep the Watcher in sight. A roof by a lit fire restores health.\nStep out of strike circles. Stop the Warden before it breaches your walls.", 212, 544, 21, Paper);
        }
        void Results()
        {
            if (vr) Rect(170,98,940,524,Dark);
            else Rect(0, 0, 1280, 720, 0x0c1512, 216);
            Text("THE RIDGE WENT QUIET", 640, 201, 48, Paper, 255, true);
            if (!string.IsNullOrEmpty(Self.cause)) Text("Cause / " + Self.cause, 640, 262, 22, Red, 255, true);
            Text((S.day - 1) + "  DAWNS SURVIVED", 640, 303, 32, Amber, 255, true);
            Text(S.players.Count + " PLAYERS   /   SEED " + S.seed, 640, 376, 22, Ghost, 255, true);
            if (Button("RETURN TO TITLE", 488, 474, 304, 54, true))
                Leave();
        }
    }
}

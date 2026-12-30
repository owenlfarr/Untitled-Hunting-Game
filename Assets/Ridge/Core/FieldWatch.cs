using System;
using System.Numerics;
using static Ridge.M;
using static System.MathF;

namespace Ridge
{
    public partial class Game
    {
        public bool watchDrawn;
        public int watchPage;
        static readonly string[] bearings = { "N", "NE", "E", "SE", "S", "SW", "W", "NW" };

        void CampBoard()
        {
            // Transparent space around the planks keeps both sides of the trail visible.
            Quad(248,84,84,68,0,756,259,209,Amber);
            Text("NORTH FORK   /   APPALACHIA",359,97,36,Paper);
            Quad(245,186,320,96,0,320,600,181,Paper);
            Quad(584,186,320,96,0,503,600,181,0xff8347);
            Rect(246,303,778,3,0xe0a15f);
            bool saved = session.CanResume;
            if (Button(saved ? "CONTINUE" : "SOLO EXPEDITION",244,330,378,72,true,36))
                Start(false,saved);
            if (Button("MULTIPLAYER",649,330,378,72,false,36)) ReturnToBrowser();
            if (Button("FIELD GUIDE",244,418,378,65,false,31)) Open(Page.Guide);
            if (Button("OPTIONS",649,418,378,65,false,31)) Open(Page.Options);
            if (Button("RECORDS",244,498,244,62,false,29)) Open(Page.Records);
            if (saved && Button("NEW SOLO",506,498,259,62,false,29))
            {
                replaceAsHost = false;
                page = Page.Confirm;
            }
            if (Button("QUIT",783,498,244,62,false,29)) exit = true;
            FitLine(status.Length > 0 ? status : "POINT TO SELECT    /    PRESS TRIGGER",599,24,status.Length > 0 ? Red : Amber,780);
        }

        void FitLine(string value, float y, float size, int ink, float width = 1160)
        {
            if (!string.IsNullOrEmpty(value))
                Text(value,640,y,Min(size,width/(.49f*value.Length)),ink,255,true);
        }

        void FieldWatch()
        {
            watchDrawn = true;
            if (k.watch) watchPage = (watchPage+1)%3;
            var h = Self;
            int seconds = Math.Max(0,(int)((S.Night ? S.NightEnd : 360)-S.clock));
            string time = (seconds/60).ToString("00")+":"+(seconds%60).ToString("00");
            Rect(0,0,1280,720,0x101d1c);
            Rect(26,20,1228,116,0x243d37);
            Text((S.BloodMoon ? "RED " : S.Night ? "NIGHT " : "DAY ")+S.day,58,32,84,S.Night ? Sea : Amber);
            Text(time,527,24,99);
            Text("A "+(watchPage+1)+"/3",936,39,72,Sea);
            if (!h.Alive)
            {
                FitLine(h.cause,200,86,Red);
                FitLine(h.dead ? "WATCHING "+POV.name : "DOWN  "+(int)h.down+"s",332,98,Amber);
                FitLine(h.dead ? "Regroup at dawn" : "A teammate can revive you",515,76,Paper);
                return;
            }
            if (plan >= 0)
            {
                var ghost = S.Preview(h,session.Land,(B)plan,rot,out string error);
                FitLine(Catalog.Plans[plan].name,171,87,Amber);
                FitLine(Catalog.Cost(S.BuildCost((B)plan,ghost.p)),283,74,Paper);
                FitLine(error != "" ? error : "Tap main trigger to place",399,78,error != "" ? Red : Sea);
                FitLine("A ROTATE     B CANCEL",552,76,Amber);
                return;
            }
            if (h.notice>0 && h.message.Contains("\n"))
            {
                var lines = h.message.Split('\n');
                float row = Min(92,510f/lines.Length);
                for (int i=0;i<lines.Length;i++) FitLine(lines[i],168+i*row,row*.88f,Paper);
                return;
            }
            if (watchPage == 0)
            {
                void Gauge(string name, float amount, int y, int color)
                {
                    Text(name,55,y,70,amount<19 ? Red : Paper);
                    Rect(361,y+16,645,36,0x344944);
                    Rect(361,y+16,645*Sat(amount/100),36,color);
                    Text(((int)amount).ToString(),1065,y,68,Paper);
                }
                Gauge("HEALTH",h.hp,149,0xf28262);
                Gauge("WATER",h.water,232,Sea);
                Gauge("FOOD",h.food,315,Amber);
                Gauge("WARMTH",h.warm,398,0xef995d);
                Gauge("STAMINA",h.energy,481,0xa9d481);
            }
            else if (watchPage == 1)
            {
                int deg = ((int)(yaw*180/PI)%360+360)%360;
                FitLine(bearings[((int)Round(yaw*4/PI)%8+8)%8]+"   "+deg.ToString("000")+" deg",141,112,Paper);
                int i = settings.pinIndex;
                string pin = "NO PIN   /   MENU > MAP";
                if (settings.pinSeed == S.seed && settings.pinned[i])
                {
                    Vector3 p = settings.pins[i];
                    float delta = Delta(yaw,Angle(p-h.p));
                    pin = "P"+(i+1)+"  "+(D(p,h.p)<4 ? "ARRIVED" :
                        (delta<-.09f?"< LEFT":delta>.09f?"RIGHT >":"AHEAD")+"  "+(int)D(p,h.p)+"m");
                }
                FitLine(pin,274,90,Amber);
                FitLine(Almanac.Names[Almanac.Region(h.p,S.seed)]+" / "+S.Weather,383,76,Sea);
                FitLine("E "+(int)h.p.X+"   N "+(int)h.p.Z,474,73,Paper);
            }
            else
            {
                string item = Catalog.Name(h.held).ToUpperInvariant();
                if(h.held==I.Bow) item+="   "+h.bag[I.Arrow];
                if(h.held==I.Shotgun) item+="   "+h.shells+"/"+h.bag[I.Shell];
                if(h.held==I.Rifle) item+="   "+h.rounds+"/"+h.bag[I.Round];
                FitLine(h.reload>0 ? "RELOADING" : item,145,83,Amber);
                FitLine((h.light ? "LAMP ON " : "LAMP OFF ")+(int)h.cell+"%"+(voiceDown ? "   MIC ON" : ""),247,69,Sea);
                if (session.Serving || session.Remote)
                {
                    FitLine("PARTY   "+RoomLabel,320,60,Amber);
                    int row=0;
                    foreach(var m in S.players)
                        if (m!=h) FitLine(m.name+"    "+(!m.online ? "AWAY" : m.Alive ? (int)m.hp+" HP" : "DOWN"),380+59*row++,57,Paper);
                }
                else
                {
                    FitLine(h.sheltered ? "SHELTERED" : "IN THE OPEN",352,74,Paper);
                    FitLine("B PACK   X BUILD   Y CRAFT",454,72,Amber);
                }
            }
            string hint = h.water<=0 ? "DEHYDRATION" : h.food<=0 ? "STARVATION" : h.warm<12 ? "HYPOTHERMIA" :
                h.notice>0 ? h.message : S.Hint(h,session.Land);
            Rect(35,568,1210,3,0x547267);
            FitLine(string.IsNullOrEmpty(hint) ? "A   NEXT SCREEN" : hint,594,70,Amber);
        }
    }
}

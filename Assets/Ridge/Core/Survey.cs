using System;
using System.Numerics;
using System.Linq;
using static System.MathF;
using static Ridge.M;
namespace Ridge
{
    public partial class Game
    {
        void MapScreen()
        {
            if (!Live)
            {
                page = Page.Title;
                return;
            }
            Panel("Ridge survey   /   North up");
            var origin = Self.p;
            var w = session.Land;
            const int u = 523, v = 396;
            const float scale = 1.54f;
            int X(Vector3 p) => (int)(u + (p.X - origin.X) * scale);
            int Y(Vector3 p) => (int)(v - (p.Z - origin.Z) * scale);
            int Level(float x, float z) => (int)(w.Y(x, z) * .22f);
            Rect(209, 165, 623, 468, 0x817962);
            for (int j = -28; j <= 28; j++)
                for (int i = -38; i <= 38; i++)
                {
                    float x = origin.X + i * 8 / scale, z = origin.Z - j * 8 / scale;
                    float elev = w.Y(x, z);
                    int level = (int)(elev * .22f);
                    bool contour = Level(x + 5, z) != level || Level(x, z + 5) != level;
                    int c = elev < .15f ? 0x4c7981 : Abs(w.Road(z) - x) < 2.7f ? 0xbba889 : contour ? 0x85825d : Geo.Blend(0x414d36, 0x94875c, Sat(.1f + elev / 61));
                    Rect(u + i * 8 - 4, v + j * 8 - 4, 8, 8, c);
                }
            for (int j = -3; j <= 3; j++)
                Rect(u - 308, v + j * 72, 616, 1, Paper, 43);
            for (int j = -4; j <= 4; j++)
                Rect(u + j * 72, v - 228, 1, 456, Paper, 43);
            void Marker(Vector3 p, string ch, int c)
            {
                int x = X(p), y = Y(p);
                if (x < 224 || x > 815 || y < 181 || y > 610)
                    return;
                Rect(x - 10, y - 10, 20, 20, Dark, 226);
                Text(ch, x, y - 10, 19, c, 255, true);
            }
            foreach (var p in w.Near(origin, 210))
                if (p.Site && p.kind != Node.Stash)
                    Marker(p.pos, p.kind == Node.Cave ? "?" : p.kind == Node.Tower ? "T" : p.kind == Node.Camp ? "C" : "+", S.Gone(p.id) ? Ghost : Paper);
            foreach (var b in S.structures)
                if (b.kind == B.Fire)
                    Marker(b.p, "F", Amber);
            foreach (var h in S.players)
                if (h.online && h != Self)
                    Marker(h.p, h.Alive ? "o" : "!", h.Alive ? Sea : Red);
            for (int i = 0; i < 14; i++)
                Rect(u - 1 + Sin(yaw) * i * 1.68f, v - 1 - Cos(yaw) * i * 1.68f, 3, 3, Amber);
            Rect(u - 5, v - 5, 10, 10, Paper);
            if (settings.pinSeed != S.seed)
            {
                settings.pinned = new bool[3];
                settings.pinSeed = S.seed;
            }
            if (k.click && Hover(209,165,623,468))
            {
                int slot = settings.pinIndex;
                settings.pins[slot] = w.Point(origin.X+(k.mx-u)/scale,origin.Z-(k.my-v)/scale);
                settings.pinned[slot] = true;
                Codec.Save(config,settings);
            }
            for (int i=0;i<3;i++)
            {
                if (settings.pinned[i]) Marker(settings.pins[i],(i+1).ToString(),i==settings.pinIndex?Amber:Sea);
                if (Button((i+1).ToString(),858+i*66,450,59,38,settings.pinIndex==i,18))
                {
                    settings.pinIndex=i;
                    Codec.Save(config,settings);
                }
            }
            if (Button("CLEAR PIN",858,496,191,36,false,18))
            {
                settings.pinned[settings.pinIndex]=false;
                Codec.Save(config,settings);
            }
            Text("Select a slot and tap the map", 210, 635, 17, Sea);
            Text("FIELD KEY", 859, 181, 21, Amber);
            Text("+  Landmark\n\nC  Campsite\n\nT  Lookout\n\n?  Cave\n\nF  Your fire\n\no  Teammate\n\n!  Downed", 859, 207, 16);
            Text("E " + (int)origin.X + " / N " + (int)origin.Z, 859, 538, 18, Sea);
            Rect(855, 598, 77, 3, Paper);
            Text("50 m", 955, 587, 19);
        }
    }
}

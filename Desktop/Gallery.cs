using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Numerics;
using System.Globalization;
using static Ridge.M;
namespace Ridge
{
    public static class Gallery
    {
        public static void Export(string directory)
        {
            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
            Directory.CreateDirectory(directory);
            void Save(string name, params (string part, Geo geo, Vector3 pos)[] parts)
            {
                using var f = File.CreateText(Path.Combine(directory, name + ".obj"));
                using var m = File.CreateText(Path.Combine(directory, name + ".mtl"));
                f.WriteLine("# Untitled Hunting Game / metres / Y up");
                f.WriteLine("mtllib " + name + ".mtl");
                var colors = new HashSet<int>();
                int vertex = 1;
                foreach (var part in parts)
                {
                    Geo geo = part.geo;
                    if (geo.Count == 0)
                        continue;
                    f.WriteLine("o " + part.part);
                    foreach (var vert in geo.pos)
                    {
                        var v = vert + part.pos;
                        f.WriteLine($"v {v.X:F5} {v.Y:F5} {v.Z:F5}");
                    }
                    int last = -1;
                    for (int i = 0; i < geo.Count; i += 3)
                    {
                        int col = geo.col[i];
                        if (colors.Add(col))
                        {
                            var c = Geo.RGB(col);
                            m.WriteLine($"newmtl pigment_{col:x6}\nKd {c.X:F3} {c.Y:F3} {c.Z:F3}\nillum 1");
                        }
                        if (last != col)
                            f.WriteLine("usemtl pigment_" + col.ToString("x6"));
                        last = col;
                        f.WriteLine($"f {vertex} {vertex + 1} {vertex + 2}");
                        vertex += 3;
                    }
                }
            }
            foreach (var k in Enum.GetValues<K>())
            {
                var r = Art.Animal(k);
                if (r.portWing!=null)
                {
                    r.core.Join(Art.FoldedWings(r),Matrix4x4.Identity);
                    r.core.Join(r.extra,TR(V(0,.94f,-.135f)));
                    r.extra=new Geo();
                }
                Vector3 left = V(-1, 1, 1);
                Save(k.ToString(), ("Chest", r.core, Vector3.Zero), ("Head", r.head, r.neck), ("Fore_L", r.left, r.shoulder * left), ("Fore_R", r.right, r.shoulder), ("Hind_L", r.hindL, r.hip * left), ("Hind_R", r.hindR, r.hip), ("Reveal", r.extra, r.neck));
            }
            foreach (var k in Enum.GetValues<B>())
                Save("Build_" + k, ("Structure", Art.Building(k), Vector3.Zero));
            foreach (var k in Game.Quick)
                Save("Tool_" + k, ("Gear", Art.Tool(k), Vector3.Zero));
            for (Node k = Node.Pine; k <= Node.Stash; k++)
                Save("World_" + k, ("Site", k >= Node.Cabin ? Art.Site(k) : Art.Plant(k, 2, false, 0), Vector3.Zero));
            for (Node k = Node.Mill; k <= Node.Shrine; k++)
                Save("World_" + k, ("Site", Art.Site(k), Vector3.Zero));
            Save("Pack", ("Backpack", Art.Pack(), Vector3.Zero));
            Console.WriteLine("Exported " + Directory.GetFiles(directory, "*.obj").Length + " models");
        }
    }
}

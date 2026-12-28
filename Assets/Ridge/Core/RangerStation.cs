using System.Numerics;
using static Ridge.M;
using static System.MathF;

namespace Ridge
{
    public sealed partial class View
    {
        // Presentation only. This grove never enters the simulation or a saved run.
        Geo Trailhead()
        {
            var grove = new Geo();
            void Place(Node kind, float x, float z, float scale, int variant)
            {
                var s = new Spot(variant,kind,land.Point(x,z));
                grove.Join(plant(s,false),TR(s.pos,variant*1.73f,0,0,scale));
            }
            Place(Node.Pine,-3.78f,2.24f,.79f,1);
            Place(Node.Birch,.84f,2.97f,1.12f,3);
            Place(Node.Pine,2.8f,5.8f,1.19f,2);
            Place(Node.Oak,-4.95f,6.5f,1.28f,0);
            Place(Node.Birch,-4.4f,8.1f,.94f,1);
            Place(Node.Pine,1.7f,9.45f,.87f,3);
            Place(Node.Pine,-3.7f,12.1f,1.08f,1);
            Place(Node.Pine,.1f,15.1f,.76f,0);
            for (int i=0;i<42;i++)
            {
                float angle = .66f + Rand(i,21,76)*(Turn-1.32f);
                float r = 1.42f + 3.14f * Rand(i,7,72);
                Place(i%7==0 ? Node.Rock : i%4==0 ? Node.Berry : Node.Fiber,
                      -1.44f+r*Sin(angle),.41f+r*Cos(angle),.73f+Rand(i,1,33)*.83f,i%4);
            }
            return grove;
        }
        void Campsite()
        {
            Draw(Get("station/grove",Trailhead),Matrix4x4.Identity);
            var coal = land.Point(-2.99f,2.7f);
            Put(part(B.Fire,false),coal);
            for (int i=0;i<7;i++)
            {
                var ember = coal+Dir(i*2.4f)*.094f+Up*(.28f+.024f*Sin(time*7+i));
                Blob(ember,i%2==0 ? 0xff8a34 : 0xffdd87,.065f,.14f+.054f*Sin(time*8+i),.066f,5);
            }
            for (int i=0;i<14;i++)
            {
                float t = (time*.48f + i*.41f)%1;
                Blob(coal+Up*(.45f+t*.92f)+Dir(i*1.7f+t*3)*(.04f+.21f*t),0xffbf65,.009f,.018f,.009f,5);
            }
            var lamp = land.Point(-.29f,1.94f);
            Put(part(B.Lantern,false),lamp+Up*.88f);
            Rod(lamp,lamp+Up*.89f,.064f,Art.Bark);
            Blob(lamp+Up*1.21f,0xffde88,.09f,.15f,.09f,5);
        }
        public void Furniture(Matrix4x4 pose, bool watch, bool sign)
        {
            if(watch)
            {
                Draw(Get("station/watch",()=>{
                    var g = new Geo();
                    g.Box(V(0,0,.044f),.078f,.119f,.057f,0x493225);
                    g.Box(V(0,0,.017f),.168f,.101f,.028f,0x303b3c);
                    g.Box(V(0,0,.009f),.155f,.089f,.014f,0xa28554);
                    g.Box(V(.086f,.012f,.02f),.011f,.031f,.017f,0xf69632);
                    for(int i=-1;i<=1;i+=2)
                        for(int j=-1;j<=1;j+=2)
                            g.Box(V(.079f*i,.044f*j,.004f),.005f,.005f,.003f,Art.Iron);
                    return g;
                }),pose);
                return;
            }
            if (sign)
            {
                Draw(Get("station/board",()=>{
                    var g = new Geo();
                    for (int i=-3;i<=3;i++)
                    {
                        g.Box(V(0,i*.132f,.044f),1.305f,.13f,.074f,Geo.Tint(0x573826,.82f+.055f*(i+3)));
                        for (int j=-1;j<=1;j+=2)
                            g.Box(V(j*.588f,i*.132f,.005f),.026f,.026f,.007f,0xab895c);
                    }
                    for(int side=-1;side<=1;side+=2)
                    {
                        g.Box(V(side*.556f,-.84f,.125f),.097f,2.69f,.11f,Art.Bark);
                        g.Box(V(side*.552f,.41f,.041f),.129f,.03f,.107f,Art.Iron);
                    }
                    g.Box(V(0,.49f,.055f),1.42f,.071f,.234f,0x503327);
                    return g;
                }),pose);
                return;
            }
            Draw(Get("station/journal",()=>{
                var g = new Geo();
                g.Box(V(0,0,.039f),1.46f,.97f,.067f,0x49342a);
                g.Box(V(0,0,.021f),1.419f,.934f,.032f,0xc9b58d);
                g.Box(V(.696f,.267f,.017f),.06f,.12f,.019f,Art.Rust);
                for(int i=-4;i<=4;i++)
                    g.Tube(V(-.699f,.09f*i,-.016f),V(-.631f,.09f*i,-.016f),.008f,.008f,Art.Iron);
                return g;
            }),pose);
        }
    }
}

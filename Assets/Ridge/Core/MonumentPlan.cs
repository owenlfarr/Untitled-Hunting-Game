using System;
using System.Collections.Generic;
using System.Numerics;
using static System.MathF;
using static Ridge.M;

namespace Ridge
{
    // Instanced by type, in metres relative to a level survey pad. Both clients
    // and host use the same solid dimensions as the mesh, including doorways.
    internal sealed partial class MonumentPlan
    {
        internal readonly Geo g = new Geo();
        internal Vector3 clue, station;
        internal readonly float highest;
        readonly List<Bounds> walls = new List<Bounds>();
        struct Bounds
        {
            internal Vector3 center, half;
            internal bool Over(float x,float z,float r) =>
                Abs(center.X-x)<half.X+r && Abs(center.Z-z)<half.Z+r;
        }
        static readonly Lazy<MonumentPlan>[] plans =
            Array.ConvertAll(Indices(),i=>new Lazy<MonumentPlan>(()=>new MonumentPlan(i)));
        static int[] Indices()
        {
            var ids=new int[Field.Places.Length];
            for(int i=0;i<ids.Length;i++)ids[i]=i;
            return ids;
        }
        internal static MonumentPlan For(int kind)=>plans[kind].Value;
        MonumentPlan(int kind)
        {
            if(kind>=Field.Fletcher)
            {
                Workshops(kind);
                bool smith=kind==Field.Forge;
                station=clue=V(0,1.03f,.42f);
                Solid(0,.95f,2.14f,.95f,.98f,smith?0x673e30:0x997046);
                Box(0,1.01f,.48f,.72f,.1f,.12f,0xd59444);
                if(smith)
                {
                    Solid(0,1.44f,1.15f,.96f,5.8f,0x554949);
                    Box(0,1.39f,.94f,1,.77f,.17f,0x281c21);
                    for(int j=0;j<5;j++)Box(0,1.1f+.12f*j,.81f,.97f,.04f,.08f,0x49414a);
                    Box(-.68f,1.06f,.78f,.34f,.19f,.34f,0x333128);
                    Box(-.68f,1.21f,.78f,.65f,.13f,.33f,0x474957);
                    g.Tube(V(-.41f,1.21f,.78f),V(-.14f,1.21f,.78f),.082f,0,0x333128,6);
                }
                else for(int k=0;k<9;k++)
                {
                    float x=-.78f+.19f*k;
                    var a=V(x,1,.98f); var b=a+V(.12f,.68f+.09f*(k%3),.15f);
                    g.Tube(a,b,.018f,.018f,0x875836,5);
                    g.Box(b,.061f,.174f,.044f,k%2==0?0xb9462c:0xe4d4af);
                }
            }
            else if(kind==3 || kind>=11)Industrial(kind);
            else if(kind<6)Frontier(kind);
            else Historic(kind);
            foreach(var v in g.pos)highest=Max(highest,v.Y);
        }
        void Box(float x,float y,float z,float w,float h,float d,int color) =>
            g.Box(V(x,y,z),w,h,d,color);
        void Floor(float x,float z,float w,float d,int color) =>
            Box(x,-.12f,z,w,.32f,d,color);
        void Block(float x,float z,float width,float depth,float height,float bottom=0) =>
            walls.Add(new Bounds { center=V(x,bottom+height*.5f,z),half=V(width,height,depth)*.5f });
        void Solid(float x,float z,float width,float depth,float height,int color,float bottom=0)
        {
            Block(x,z,width,depth,height,bottom);
            Box(x,bottom+height*.5f,z,width,height,depth,color);
        }
        void Canopy(float x,float z,float width,float depth,float eaves) =>
            Block(x,z,width,depth,.16f,eaves);
        void Clue(float x,float z,int color)
        {
            clue=V(x,1.02f,z-.4f);
            Solid(x,z,1.2f,.72f,.87f,0x473831);
            Box(x,.9f,z,1.26f,.12f,.8f,color);
            Box(x,1.22f,z+.21f,1.15f,.58f,.12f,0x292a28);
            for(int i=-1;i<=1;i++)
            {
                Box(x+i*.31f,1.24f,z+.136f,.235f,.38f,.04f,i==1?0xe0aa54:0xf1deaf);
                Box(x+i*.31f,1.29f,z+.108f,.16f,.047f,.03f,0x61594e);
                Box(x+i*.31f,1.17f,z+.108f,.12f,.035f,.03f,0x61594e);
            }
            Box(x,.99f,z-.14f,.62f,.05f,.35f,0xffe6bc);
            Box(x,.63f,z-.38f,.83f,.09f,.06f,color);
        }
        void Station(float x,float z,int color)
        {
            station=V(x,.83f,z-.4f);
            // The networked chest supplies its own moving lid and collision.
            Box(x,.055f,z,1.7f,.05f,1.03f,color);
        }
        internal bool Occupied(Vector3 feet,float height=1.69f,float radius=.26f)
        {
            foreach(var b in walls)
                if(b.Over(feet.X,feet.Z,radius) && feet.Y < b.center.Y+b.half.Y-.005f &&
                   feet.Y+height>b.center.Y-b.half.Y) return true;
            return false;
        }
        internal bool Sheltered(Vector3 eye)
        {
            foreach(var b in walls)
                if(b.center.Y-b.half.Y>eye.Y && b.Over(eye.X,eye.Z,0))return true;
            return false;
        }
        internal float Support(Vector3 p)
        {
            float y=0;
            foreach(var b in walls)
            {
                float top=b.center.Y+b.half.Y;
                if(top>y && top<=p.Y+.24f && b.Over(p.X,p.Z,.03f))y=top;
            }
            return y;
        }
        internal bool OpenLine(Vector3 from,Vector3 to)=>FirstWall(from,to)>=1;
        internal float FirstWall(Vector3 from,Vector3 to)
        {
            float nearest=1;
            var delta=to-from;
            bool Axis(float d,float v,float limit,ref float enter,ref float exit)
            {
                if(Abs(v)<.00001f)return Abs(d)<limit;
                float a=(-limit-d)/v, b=(limit-d)/v;
                enter=Max(enter,Min(a,b));exit=Min(exit,Max(a,b));
                return enter<=exit;
            }
            foreach(var wall in walls)
            {
                var d=from-wall.center;
                float enter=0,exit=1;
                if(Axis(d.X,delta.X,wall.half.X,ref enter,ref exit) &&
                   Axis(d.Z,delta.Z,wall.half.Z,ref enter,ref exit) &&
                   Axis(d.Y,delta.Y,wall.half.Y,ref enter,ref exit))nearest=Min(enter,nearest);
            }
            return nearest;
        }
    }
}

using System.Collections.Generic;
using System.Numerics;
using static System.MathF;
using static Ridge.M;

namespace Ridge
{
    public partial class Game
    {
        int zipMenu,zipTarget,vrRideFrom,vrRideTo;
        readonly List<Print> zipChart=new List<Print>();
        readonly List<Piece> stations=new List<Piece>();
        readonly Dictionary<int,Vector2> chartPins=new Dictionary<int,Vector2>();
        Vector3 chartCenter;
        float chartScale;
        const int ChartX=492,ChartY=372;

        void ChartTerrain(Vector3 center,float scale)
        {
            if(zipChart.Count!=0 && chartCenter==center && chartScale==scale) return;
            chartCenter=center;
            chartScale=scale;
            int start=ui.Count;
            for(int j=-26;j<26;j++)
            for(int i=-35;i<35;i++)
            {
                float x=center.X+(i+.5f)*8/scale,z=center.Z-(j+.5f)*8/scale;
                float h=session.Land.Y(x,z);
                int col=h<0 ? 0x32647a : h<1 ? 0x887e56 : h>90 ? 0xc4d2cc :
                    Geo.Blend(0x293e31,0x9d956a,Sat(.13f+h/82));
                if(h>1 && (int)Floor(h*.42f)%5==0) col=Geo.Tint(col,.8f);
                Rect(ChartX+8*i,ChartY+8*j,8,8,col);
            }
            for(int i=-4;i<=4;i++) Rect(ChartX+i*60,164,1,416,Paper,38);
            for(int j=-3;j<=3;j++) Rect(212,ChartY+j*60,560,1,Paper,38);
            for(int i=start;i<ui.Count;i++) zipChart.Add(ui[i]);
            ui.RemoveRange(start,ui.Count-start);
        }
        void ChartCable(Vector2 a,Vector2 b,int color,bool dashed)
        {
            int steps=(int)Ceiling(Vector2.Distance(a,b)/(dashed ? 8 : 2));
            for(int j=1;j<steps;j++)
            {
                var p=Vector2.Lerp(a,b,j/(float)steps);
                Rect(Round(p.X)-1,Round(p.Y)-1,3,3,color);
            }
        }
        void ZipMenu()
        {
            var post=S.Post(zipMenu);
            if(post==null || !Self.Alive || Vector3.Distance(post.p,Self.p)>3.6f)
            { page=Page.Play; return; }
            Panel("Zipline network");
            if(page!=Page.Zip) return;
            stations.Clear();
            chartPins.Clear();
            Vector3 lo=post.p,hi=post.p;
            foreach(var p in S.structures)
            {
                if(p.kind!=B.ZipPost || p.hp<=0) continue;
                stations.Add(p);
                lo=Vector3.Min(lo,p.p);
                hi=Vector3.Max(hi,p.p);
            }
            // Fit the whole network, with a stable scale while standing at
            // a post. Sampling the terrain happens only when bounds change.
            float scale=Min(2.7f,Min(492/Max(1,hi.X-lo.X),340/Max(1,hi.Z-lo.Z)));
            var center=(lo+hi)*.5f;
            ChartTerrain(center,scale);
            ui.AddRange(zipChart);
            int nearest=0;
            float best=18*18;
            var cursor=new Vector2(k.mx,k.my);
            foreach(var p in stations)
            {
                var v=new Vector2(Round(ChartX+(p.p.X-center.X)*scale),Round(ChartY-(p.p.Z-center.Z)*scale));
                chartPins[p.postId]=v;
                float d=Vector2.DistanceSquared(v,cursor);
                if(p!=post && d<best) { best=d; nearest=p.postId; }
            }
            foreach(var line in S.cables)
                if(chartPins.TryGetValue(line.a,out var a) && chartPins.TryGetValue(line.b,out var b))
                    ChartCable(a,b,Sea,false);
            if(nearest!=0 && k.click) zipTarget=nearest;
            // Neighbouring markers can overlap on a continent-wide network.
            // Arrows also reach every post using a VR pointer.
            if(stations.Count>1)
            {
                int step=Button("<",945,163,48,38) ? -1 : Button(">",1004,163,48,38) ? 1 : 0;
                if(step!=0)
                {
                    int n=stations.IndexOf(S.Post(zipTarget) ?? post);
                    do n=(n+stations.Count+step)%stations.Count; while(stations[n]==post);
                    zipTarget=stations[n].postId;
                }
            }
            var target=S.Post(zipTarget);
            bool linked=target!=null && S.Linked(zipMenu,zipTarget);
            if(target!=null)
                ChartCable(chartPins[zipMenu],chartPins[zipTarget],Amber,!linked);
            foreach(var p in stations)
            {
                var pt=chartPins[p.postId];
                int col=p==post ? Amber : p==target || p.postId==nearest ? Paper : Sea;
                int size=p==target || p==post || p.postId==nearest ? 10 : 7;
                Rect(pt.X-size-2,pt.Y-size-2,2*size+4,2*size+4,Dark);
                Rect(pt.X-size,pt.Y-size,2*size,2*size,col);
                if(p!=post && p!=target) Rect(pt.X-4,pt.Y-4,8,8,Dark);
            }
            Text("N",226,174,20);
            Rect(228,550,100,3,Paper);
            Text((int)Round(100/scale)+" m",339,541,17);
            Rect(212,608,12,12,Amber); Text("You",234,603,18);
            Rect(299,608,12,12,Paper); Text("Selected",321,603,18);
            Rect(425,613,26,3,Sea); Text("Connected",462,603,18);
            Text(vr ? "Interact to exit" : "[E] Close",640,603,17,Ghost);
            Text("DESTINATION",799,173,19,Amber);
            if(target==null)
            {
                Text(stations.Count==1 ? "Build a second post\nto connect a line." :
                    "Click another post\nto see the price.\n\nUse the arrows for\nposts close together.",799,236,21);
                Text(stations.Count+" posts   /   "+S.cables.Count+" lines",799,465,18,Sea);
                Text("Cable range  12-840 m",799,502,18,Ghost);
                return;
            }
            float distance=Vector3.Distance(post.p,target.p);
            Text(Almanac.Names[Almanac.Region(target.p,S.seed)],799,219,24);
            Text("E "+(int)target.p.X+"  /  N "+(int)target.p.Z,799,251,17,Ghost);
            Text((int)Ceiling(distance)+" m   /   "+(int)Ceiling(Zipline.Duration(post.p,target.p,S.CableRise(post.postId,target.postId)))+" s",799,284,22,Sea);
            Rect(799,327,253,2,0x556057);
            void Command(Act action)
            {
                Send(action);
                cmd.post=zipMenu;
                cmd.destination=zipTarget;
                page=Page.Play;
            }
            if(linked)
            {
                Text("CONNECTED",799,355,19,Sea);
                Text(vr?"Select, then grab the\npost bar with both hands.":"Ride either way.\nUse interact during\nthe ride to reverse.",799,409,20);
                if(Button(vr?"SELECT HARNESS":"RIDE LINE",799,545,253,57,true))
                {
                    if(vr){vrRideFrom=zipMenu;vrRideTo=zipTarget;page=Page.Play;}
                    else Command(Act.ZipRide);
                }
                return;
            }
            string error=Zipline.Limits(post.p,target.p);
            var cost=Zipline.Price(distance);
            Text("CABLE",799,347,18,Amber);
            Text("Have / Need",936,347,18,Ghost);
            for(int j=0;j<cost.Length;j+=2)
            {
                int y=386+22*j;
                var item=(I)cost[j];
                int stock=Self.bag[item];
                Icon((int)item,797,y-5,31);
                Text(Catalog.Name(item),834,y,19);
                Text(stock+" / "+cost[j+1],954,y,19,stock>=cost[j+1] ? Sea : Red);
            }
            if(error!="") Text(error,799,555,16,Red);
            else if(!Self.bag.Pay(cost,false)) Text("Need more supplies",799,555,20,Red);
            else if(Button("CONNECT",799,545,253,57,true)) Command(Act.ZipBuy);
        }
    }
}

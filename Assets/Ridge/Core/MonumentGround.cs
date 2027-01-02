using System;
using System.Numerics;
using System.Collections.Generic;
using static Ridge.M;
using static System.MathF;

namespace Ridge
{
    public sealed partial class Wilderness
    {
        // The first circuit hosts the original scripted encounters. Subsequent
        // circuits have independent supplies and journal pins, even across dawn.
        const int Circuits=12;
        internal static int StopCount=>Field.Places.Length*Circuits;
        // Pack two integral metre coordinates for the save and the join frame.
        // Keeps every client on the host layout across changes to platform math.
        internal int[] PackSurvey()=>Array.ConvertAll(Stops,p=>((int)p.X+Border)*10000+(int)p.Z+Border);
        internal static bool ValidSurvey(int[] survey)
        {
            if(survey==null || survey.Length!=StopCount)return false;
            foreach(int pair in survey)
                if(pair<0 || Abs(pair/10000-Border)>Border-95 || Abs(pair%10000-Border)>Border-95)return false;
            return true;
        }
        public readonly Vector3[] Stops=new Vector3[StopCount];
        public static int KindAt(int index)=>index%Field.Places.Length;
        internal static float Extent(int kind)=>kind==3 || kind>=11 && kind<Field.Fletcher?26:18;
        internal static MonumentPlan Plan(int i)=>MonumentPlan.For(KindAt(i));
        public Vector3 Entrance(int i)=>Stops[i]-Vector3.UnitZ*(Extent(KindAt(i))+3);
        public Vector3 Moon(int i)=>Entrance(i)+Vector3.UnitX*5;
        public Vector3 EventPoint(int i)=>Entrance(Field.Host[i]);
        public Vector3 Train(float clock)=>Ground(EventPoint(2)+Vector3.UnitX*(Ease(Sat((clock-490)/32))*52));
        public Vector3 ConsolePoint(int i,bool clue)=>Stops[i]+(clue?Plan(i).clue:Plan(i).station);

        readonly Dictionary<int,List<int>> compounds=new Dictionary<int,List<int>>();
        static int District(float x,float z)=>Key((int)Floor(x/64),(int)Floor(z/64));
        internal int CompoundAt(float x,float z,float margin=0)
        {
            if(compounds.TryGetValue(District(x,z),out var list))
                foreach(int i in list)
                {
                    float r=Extent(KindAt(i))+margin;
                    if(Abs(x-Stops[i].X)<=r && Abs(z-Stops[i].Z)<=r)return i;
                }
            return -1;
        }
        internal bool Yard(float x,float z)
        {
            if(CompoundAt(x,z,5)>=0)return true;
            var t=EventPoint(2);
            return Abs(t.Z-z)<3 && x>=t.X-8 && x<t.X+63;
        }
        internal bool FieldWall(Vector3 p)
        {
            int i=CompoundAt(p.X,p.Z,1);
            return i>=0 && Plan(i).Occupied(p-Stops[i]);
        }
        internal bool MonumentSolid(Vector3 p,float padding=.08f)
        {
            int i=CompoundAt(p.X,p.Z,1);
            return i>=0 && Plan(i).Occupied(p-Stops[i]-Up*padding,padding*2,padding);
        }
        internal float MonumentFloor(Vector3 p,float y)
        {
            int i=CompoundAt(p.X,p.Z,1);
            return i<0 ? y : Max(y,Stops[i].Y+Plan(i).Support(p-Stops[i]));
        }
        internal bool UnderMonument(Vector3 p)
        {
            int i=CompoundAt(p.X,p.Z,1);
            return i>=0 && Plan(i).Sheltered(p-Stops[i]);
        }
        float Grade(float x,float z)
        {
            int i=CompoundAt(x,z,21);
            if(i<0)return NaturalHeight(x,z);
            var p=Stops[i];
            float edge=Max(Abs(x-p.X),Abs(z-p.Z))-Extent(KindAt(i))-5;
            if(edge<=0)return p.Y;
            // Taper into the original bank, never extend dry land across a stream.
            float weight=Min(1-Ease(Sat(edge/16)),Ease(Sat(Shore(x,z)/5)));
            return Mix(NaturalHeight(x,z),p.Y,weight);
        }

        // Search habitat patches nearest each seeded target. Round positions
        // before validation so the same save has identical pads on PC and Quest.
        void SurveyLand(int[] camps,int[] survey)
        {
            if(ValidSurvey(survey))
            {
                for(int i=0;i<Stops.Length;i++)
                    Stops[i]=Point(survey[i]/10000-Border,survey[i]%10000-Border);
            }
            else SelectSites(camps);
            IndexSurvey();
        }
        void SelectSites(int[] camps)
        {
            var habitats=new List<Vector3>[5];
            for(int n=0;n<5;n++) habitats[n]=new List<Vector3>();
            for(int a=-11;a<=11;a++)for(int b=-11;b<=11;b++)
                habitats[Almanac.Habitat(a,b,seed)].Add(Almanac.Center(a,b,seed));
            var excluded=new List<Vector3>();
            if(camps!=null)foreach(int key in camps)
                excluded.Add(V((key/2048-1000)*12+6,0,(key%2048-1000)*12+6));
            for(int i=0;i<Stops.Length;i++)
            {
                int kind=KindAt(i), ring=i/Field.Places.Length;
                int biome=Field.RegionFor(kind);
                float r=Extent(kind);
                var target=Almanac.Anchor(biome,seed);
                if(ring>0)
                {
                    float angle=Turn*(kind/(float)Field.Places.Length+ring*.381966f+Rand(47,2,seed));
                    float distance=850+ring*305+Rand(i,802,seed)*250;
                    var axis=Dir(angle);
                    target=axis*(distance/Max(Abs(axis.X),Abs(axis.Z)));
                }
                var patches=habitats[biome];
                patches.Sort((a,b)=>{
                    float Dist(Vector3 q)=>Round(Vector3.DistanceSquared(q,target)/256);
                    int cmp=Dist(a).CompareTo(Dist(b));
                    if(cmp!=0)return cmp;
                    cmp=a.X.CompareTo(b.X);
                    return cmp==0?a.Z.CompareTo(b.Z):cmp;
                });
                float best=float.MaxValue;
                foreach(var patch in patches)
                {
                    for(int attempt=0;attempt<36;attempt++)
                    {
                        float angle=Rand(i,attempt,seed+355)*Turn;
                        var q=patch+Dir(angle)*(20+Rand(i,attempt,seed+417)*191);
                        q=V(Round(q.X),0,Round(q.Z));
                        if(Max(Abs(q.X),Abs(q.Z))>Border-95 || D(q,Vector3.Zero)<121 ||
                           Abs(q.X)<r+48 || Almanac.Region(q,seed)!=biome) continue;
                        bool occupied=false;
                        for(int j=0;j<i;j++)
                            if(D(Stops[j],q)<(KindAt(j)==kind?815:ring==0?151:315)){occupied=true;break;}
                        if(occupied || !SafePad(q,r,i==5,excluded,out float relief))continue;
                        float score=relief*5+D(q,target)*.005f;
                        if(score>=best)continue;
                        best=score;
                        Stops[i]=Point(q.X,q.Z);
                        if(relief<1.65f)break;
                    }
                    if(best<float.MaxValue)break;
                }
                if(best==float.MaxValue)throw new InvalidOperationException("No safe monument pad for "+Field.Places[kind]);
            }
        }
        void IndexSurvey()
        {
            // Only index after placement, so generating one pad cannot change
            // the eligibility or height of another.
            for(int i=0;i<Stops.Length;i++)
            {
                var p=Stops[i];
                float r=Extent(KindAt(i))+21;
                for(int x=(int)Floor((p.X-r)/64);x<=(int)Floor((p.X+r)/64);x++)
                for(int z=(int)Floor((p.Z-r)/64);z<=(int)Floor((p.Z+r)/64);z++)
                {
                    int key=Key(x,z);
                    if(!compounds.TryGetValue(key,out var list))compounds[key]=list=new List<int>();
                    list.Add(i);
                }
            }
        }
        bool SafePad(Vector3 q,float r,bool train,List<Vector3> excluded,out float relief)
        {
            relief=0;
            float margin=r+27;
            if(Shore(q.X,q.Z)<r+9)return false;
            bool Overlap(Vector3 p,float extra)=>
                Abs(p.Z-q.Z)<margin+extra && p.X>q.X-margin-extra && p.X<q.X+(train?68:margin)+extra;
            foreach(var site in Sites)
            {
                if(Overlap(site.pos,site.Alpine?132:site.kind==Node.Cave?88:0))return false;
            }
            foreach(var p in excluded)if(Overlap(p,9))return false;
            float level=Y(q.X,q.Z);
            for(int x=-1;x<=1;x++)for(int z=-1;z<=1;z++)
            {
                float px=q.X+x*(r+7),pz=q.Z+z*(r+7);
                if(Shore(px,pz)<7)return false;
                relief=Max(relief,Abs(Y(px,pz)-level));
                if(relief>5.5f)return false;
            }
            // Catch narrow meanders between the elevation samples.
            for(float offset=-r-6;offset<=r+6;offset+=3)
                for(int side=-1;side<=1;side+=2)
                    if(Shore(q.X+offset,q.Z+side*(r+6))<8 || Shore(q.X+side*(r+6),q.Z+offset)<8)
                        return false;
            if(train)for(int dx=20;dx<=62;dx+=3)
            {
                float x=q.X+dx,z=q.Z-r-3;
                if(Shore(x,z)<6 || Abs(Y(x,z)-level)>3 || Slope(x,z)>.28f)return false;
            }
            return true;
        }
    }
}

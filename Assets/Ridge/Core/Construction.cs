using System.Numerics;
using static System.MathF;
using static Ridge.M;

namespace Ridge
{
    public partial class Piece
    {
        public float Top(Vector3 at)
        {
            return Support(at, float.PositiveInfinity, float.NegativeInfinity);
        }

        public bool InsideSlab(Vector3 at)
        {
            float gap = Top(at) - at.Y;
            return gap >= 0 && gap <= (kind == B.Footing ? .56f : .21f);
        }

        internal Vector3 Half
        {
            get
            {
                Vector3 v = Solid ? V(Width, Low ? .58f : 1.28f, .09f) :
                    kind == B.Chest || kind == B.Bench ? V(.76f, .5f, .42f) :
                    kind == B.ZipPost ? V(.76f,Zipline.Height*.5f,.76f) :
                    kind == B.Beacon ? V(.72f,1.69f,.72f) :
                    kind == B.Lantern ? V(.16f, .31f, .16f) :
                    kind == B.Furnace ? V(.65f,.84f,.65f) :
                    kind == B.Ladder ? V(.64f,LadderHeight*.5f,.10f) :
                    kind == B.Trophy ? V(.55f,.9f,.4f) :
                    Catalog.Bed(kind) ? V(.84f, .24f, .57f) :
                    kind == B.Fire ? V(.66f, .4f, .66f) :
                    kind == B.Snare ? V(.32f, .13f, .36f) :
                    kind == B.FishPot ? V(.43f,.37f,.43f) :
                    kind == B.Loop ? V(.42f,.39f,.33f) :
                    kind == B.SpikeMat ? V(.74f,.23f,.53f) :
                    kind == B.Tripwire ? V(1.08f,.36f,.12f) :
                    kind == B.Catcher ? V(.48f, .52f, .48f) : V(Width, 1.28f, Depth);
                return rot % 2 == 0 ? v : V(v.Z, v.Y, v.X);
            }
        }
        public bool Overlaps(Piece other)
        {
            var size = Half;
            var extent = other.Half + size;
            var d = Vector3.Abs(other.p - p);
            if (d.X >= extent.X || d.Z >= extent.Z) return false;
            if (Catalog.Loose(other.kind) || other.Solid)
                return p.Y + 2 * size.Y > other.p.Y && other.p.Y + 2 * other.Half.Y > p.Y;
            if (other.kind == B.Ramp) return p.Y < other.p.Y + 2.6f && p.Y + 2 * size.Y > other.p.Y;
            if (other.kind == B.Stand && Abs(d.X - 1.26f) < size.X + .09f && Abs(d.Z - 1.26f) < size.Z + .09f && p.Y < other.p.Y + 2.59f) return true;
            float top = other.Top(other.p);
            return top > p.Y + .01f && top - (other.kind == B.Footing ? .56f : .18f) < p.Y + size.Y * 2;
        }
        public bool Contains(Vector3 at)
        {
            if (InsideSlab(at)) return true;
            var d = Vector3.Abs(at - p);
            if (kind == B.Stand)
                return d.Y < 2.59f && Abs(d.X - 1.26f) <= .12f && Abs(d.Z - 1.26f) <= .12f;
            if (!Solid && !Catalog.Loose(kind)) return false;
            var size = Half;
            return d.X <= size.X && d.Z <= size.Z && at.Y >= p.Y && at.Y <= p.Y + 2 * size.Y;
        }
    }

    public partial class Run
    {
        // Return the first intersection along the crosshair or tracked controller.
        // A nearby tracked hand can also grasp a surface without pointing through it.
        internal static float AimBox(Hunter h,Vector3 center,Vector3 half,float reach=3.35f,float grab=.37f,bool surface=false)
        {
            Vector3 start=h.vr?h.p+h.hand:h.Eye;
            if(Vector3.DistanceSquared(start,center)>49)return 999;
            var delta=center-start;
            if(h.vr)
            {
                float near=Vector3.Max(Vector3.Abs(delta)-half,Vector3.Zero).Length();
                if(near<=grab)return near-.5f;
            }
            else if(!surface && Vector3.Dot(center-h.p,Dir(h.yaw))<-.01f)return 999;
            Vector3 ray=h.vr?Dir(h.aimYaw,h.aimPitch):Dir(h.yaw,h.pitch);
            float min=.015f,max=reach;
            bool ClipAxis(float d,float r,float radius)
            {
                if(Abs(r)<.00001f)return Abs(d)<=radius;
                float t=d/r,w=Abs(radius/r);
                min=Max(min,t-w);max=Min(max,t+w);
                return min<=max;
            }
            return ClipAxis(delta.X,ray.X,half.X) && ClipAxis(delta.Z,ray.Z,half.Z) &&
                ClipAxis(delta.Y,ray.Y,half.Y) ? min : 999;
        }
        static float PartHit(Hunter h,Piece b)
        {
            if(Vector3.DistanceSquared(h.p,b.p)>49)return 999;
            if(b.Slab)
            {
                float thickness=b.kind==B.Footing?.56f:.21f;
                return AimBox(h,V(b.p.X,b.Datum+.19f-thickness*.5f,b.p.Z),
                    V(b.XExtent,thickness*.5f,b.ZExtent),grab:-1,surface:true);
            }
            var half=b.Half;
            if(!b.Door)
            {
                if(b.kind==B.Chest)half.Y=b.open?.76f:.48f;
                if(b.kind==B.ZipPost)half=b.rot%2==0?V(.27f,half.Y,.24f):V(.24f,half.Y,.27f);
                if(b.kind==B.Lantern)half+=new Vector3(.075f);
                if(b.kind==B.Window || b.kind==B.Frame)
                {
                    var line=Dir((b.rot+1)*PI/2);
                    float hit=999;
                    for(int side=-1;side<=1;side+=2)
                        hit=Min(hit,AimBox(h,b.p+line*side*1.13f+Up*1.28f,
                            b.rot%2==0 ? V(.39f,1.28f,.1f) : V(.1f,1.28f,.39f)));
                    hit=Min(hit,AimBox(h,b.p+Up*2.48f,V(half.X,.24f,half.Z)));
                    if(b.kind==B.Window)hit=Min(hit,AimBox(h,b.p+Up*.53f,V(half.X,.56f,half.Z)));
                    return hit;
                }
                return AimBox(h,b.p+Up*half.Y,half);
            }
            float width=b.kind==B.Door?.72f:b.kind==B.Wicket?.621f:1.35f;
            float y=b.kind==B.Door?1.18f:.59f;
            float yaw=b.rot*PI/2;
            var tangent=Dir(yaw+PI/2);
            var pivot=b.p-tangent*width+Up*y;
            float angle=yaw-(b.kind==B.Door?1.72f:1.58f)*Ease(b.hinge);
            var along=Dir(angle+PI/2);
            // Short sections follow the animated leaf, even with the doorway clear.
            float best=999;
            for(int j=0;j<10;j++)
            {
                var center=pivot+along*((j+.5f)*width*.2f);
                best=Min(best,AimBox(h,center,Vector3.Abs(along)*(width*.1f)+V(.067f,y,.067f)));
            }
            return best;
        }
        // Match the openings in the built-in cabin mesh, including its side windows.
        static float CabinHit(Hunter h,Vector3 cabin)
        {
            var origin=(h.vr?h.p+h.hand:h.Eye)-cabin;
            var ray=h.vr?Dir(h.aimYaw,h.aimPitch):Dir(h.yaw,h.pitch);
            float best=999;
            for(int side=-1;side<=1;side+=2)
            {
                if(Abs(ray.Z)>.0001f)
                {
                    float t=(side*2.25f-origin.Z)/ray.Z;
                    var at=origin+ray*t;
                    if(t>0 && Reaches(at) && Abs(at.X)<2.61f &&
                        (side==1 || Abs(at.X)>1.30f || at.Y>2.28f))best=Min(best,t);
                }
                if(Abs(ray.X)>.0001f)
                {
                    float t=(side*2.6f-origin.X)/ray.X;
                    var at=origin+ray*t;
                    if(t>0 && Reaches(at) && Abs(at.Z)<2.26f &&
                        (Abs(at.Z)>.75f || at.Y<1.08f || at.Y>2.28f))best=Min(best,t);
                }
            }
            return best;
            bool Reaches(Vector3 p)=>p.Y>=-.24f && p.Y<=2.55f;
        }
        public Piece Target(Hunter h)
        {
            var origin=h.vr?h.p+h.hand:h.Eye;
            var aim=h.vr?Dir(h.aimYaw,h.aimPitch):Dir(h.yaw,h.pitch);
            Piece target=null;
            float best=3.36f;
            foreach(var b in structures)
            {
                if(b.hp<=0 || Vector3.DistanceSquared(b.p,h.p)>49)continue;
                if(b.kind==B.Ramp || b.kind==B.Stand)
                {
                    for(float t=.04f;t<best;t+=.045f)
                        if(b.Contains(origin+aim*t)){best=t;target=b;break;}
                    continue;
                }
                float q=PartHit(h,b);
                if(q<best){best=q;target=b;}
            }
            return target?.site==0 ? target : null;
        }

        public float Support(Vector3 at, float terrain)
        {
            float y = terrain;
            foreach (var b in structures) y = b.Support(at, at.Y, y);
            return y;
        }

        Piece FreePlace(Hunter h, Wilderness w, B kind, int rot, out string error)
        {
            float reach = h.pitch < -.38f ? Clip((h.Eye.Y - h.p.Y) / Tan(-h.pitch), .55f, 4.1f) : 2.62f;
            // Preserve lateral aim while sliding the footprint flush to a wall.
            var v = h.p + Dir(h.yaw) * reach;
            bool mounted = false, hanging = false;
            if (kind == B.Lantern)
            {
                var origin=h.vr ? h.p+h.hand : h.Eye;
                var ray = h.vr ? Dir(h.aimYaw,h.aimPitch) : Dir(h.yaw,h.pitch);
                float nearest = 4.15f;
                foreach (var wall in structures)
                {
                    if(wall.Slab && ray.Y>.08f)
                    {
                        float underside=wall.Datum+.19f-(wall.kind==B.Footing ? .56f : .21f);
                        float upDistance=(underside-origin.Y)/ray.Y;
                        var anchor=origin+ray*upDistance;
                        if(upDistance>.12f && upDistance<nearest && wall.Covers(anchor,-.18f))
                        {
                            nearest=reach=upDistance;
                            v=anchor-Up*.74f;
                            mounted=hanging=true;
                        }
                        continue;
                    }
                    if (wall.kind != B.Wall) continue;
                    var normal = Dir(wall.rot * PI/2);
                    float dot = Vector3.Dot(normal,ray);
                    if (Abs(dot)<.08f) continue;
                    float t = Vector3.Dot(normal,wall.p-origin)/dot;
                    if (t <= .38f || t >= nearest) continue;
                    var hit = origin + ray*t;
                    if (Abs(Vector3.Dot(hit-wall.p,Dir((wall.rot+1)*PI/2))) > wall.Width-.19f ||
                        hit.Y < wall.p.Y+.64f || hit.Y > wall.p.Y+2.38f) continue;
                    nearest = reach = t;
                    rot = (wall.rot + (dot>0 ? 2 : 0))%4;
                    v = hit + Dir(rot*PI/2)*.33f;
                    v.Y = Clip(hit.Y-wall.p.Y-.32f,.44f,1.76f)+wall.p.Y;
                    mounted = true;
                    hanging = false;
                }
                if(w.Below(h.p))
                {
                    var cave=w.CaveAt(h.p);
                    for(float t=.04f;t<nearest;t+=.04f)
                    {
                        var point=origin+ray*t;
                        if(!w.RockAt(point)) continue;
                        var inside=point-ray*.04f;
                        float above=inside.Y-w.Surface(inside);
                        if(above<.62f) break;
                        if(above>3.43f && ray.Y>0)
                        {
                            v=inside-Up*.74f;
                            hanging=true;
                        }
                        else
                        {
                            var d=inside-cave.pos;
                            rot=-1;
                            for(int face=0;face<4;face++)
                                if(!w.Open(cave,d-Dir(face*PI/2)*.055f)) { rot=face; break; }
                            if(rot<0) { rot=0; break; }
                            v=inside+Dir(rot*PI/2)*.39f-Up*.32f;
                            hanging=false;
                        }
                        mounted=true;
                        reach=t;
                        break;
                    }
                }
            }
            if (!mounted) foreach (var b in structures)
            {
                if (!b.Solid || Abs(h.p.Y - b.p.Y) > 1.3f) continue;
                var normal = Dir(b.rot * PI / 2);
                var along = Dir((b.rot + 1) * PI / 2);
                float depth = kind == B.Lantern ? .16f : kind == B.Chest || kind == B.Bench ? (rot % 2 == b.rot % 2 ? .42f : .76f) : 0;
                if (depth == 0 || Abs(Vector3.Dot(v - b.p, along)) > b.Width) continue;
                float side = System.Math.Sign(Vector3.Dot(h.p - b.p, normal));
                float gap = Vector3.Dot(v - b.p, normal) * side;
                if (gap >= -.15f && gap < depth + .1f)
                    v += normal * side * (depth + .1f - gap);
            }
            float ground = w.Surface(v);
            if (!mounted) v.Y = Support(v, ground);
            var part = new Piece
            {
                p = v, mounted = mounted, hanging = hanging,
                kind = kind,
                rot = rot,
                hp = Catalog.Plans[(int)kind].life,
                box = kind == B.Chest ? new Bag() : null,
                fuel = kind == B.Fire ? 425 : 0
            };
            error = "";
            if (kind==B.ZipPost && w.Below(v)) error="Needs open sky";
            if (kind == B.Bench && players.Exists(m => m.online && part.Blocks(m.p,.27f))) error = "Move clear";
            if (kind==B.FishPot)
            {
                if (w.Below(v) || w.Shore(v.X,v.Z)>-.08f || ground>-.04f || Abs(h.p.Y)>1.6f) error="Place in shallow water";
                part.p.Y=v.Y=-.19f;
            }
            else if (kind==B.Loop && (w.Below(v) || Abs(ground-v.Y)>.05f)) error="Set on woodland soil";
            else if (!mounted && (v.Y < .12f && !w.Below(v) || Abs(v.Y - h.p.Y) > 1.5f || (ground == v.Y && w.Slope(v.X, v.Z) > .42f)))
                error = "Uneven ground";
            foreach (var b in structures)
                if (part.Overlaps(b))
                    error = "Space occupied";
            for (float t = .1f; t < reach; t += .1f)
            {
                var point = Vector3.Lerp(h.Eye, v + Up * .2f, t / reach);
                if (w.RockAt(point) && kind!=B.FishPot) error = "Blocked";
                foreach (var b in structures)
                    if (b.Blocks(point, .01f) || b.InsideSlab(point)) error = "Blocked";
            }
            if ((!hanging && D(h.p, v) < .44f) || w.CaveWall(v)) error = "Clear the passage";
            if (!w.Below(v)) foreach (var node in w.Near(v, 5))
                    if (node.Site ? Wilderness.Blocks(node, v) : !Gone(node.id) && (node.Tree || node.kind == Node.Rock) &&
                        D(v, node.pos) < node.Radius + (kind == B.Lantern ? .17f : .68f) && Abs(node.pos.Y - v.Y) < (node.Tree ? 10 : 1))
                        error = "Clear the site";
            var cost = BuildCost(kind, v);
            if (!h.bag.Pay(cost, false)) error = "Need " + Catalog.Cost(cost);
            return part;
        }
    }
}

using System.Numerics;
using static Ridge.M;
using static System.MathF;

namespace Ridge
{
    public sealed partial class View
    {
        // Reconstruct PC gestures on both renderers from the host's action clock.
        // The leading hand owns the tool. Solve the support hand from its local grip.
        internal static Matrix4x4 PcPose(Hunter h, float elapsed, out Vector3 support)
        {
            float side = (h.left ^ (h.held == I.Bow)) ? -1 : 1;
            float stride = Sin(h.walk * 2.78f) * (h.moving ? .99f : .1f) * side;
            var body = TR(h.Eye, h.yaw);
            Vector3 BodyPoint(float x, float y, float z) => Vector3.Transform(V(side*x,y,z), body);
            float remaining = Max(0, h.actionTime - elapsed);
            float u = 1 - Sat(remaining/.4f);
            float pitch = Clip(h.pitch,-1.25f,1.25f);
            support = BodyPoint(-.28f,-.75f,.17f+.16f*stride);
            var pos = BodyPoint(.28f,-.67f,.23f-.13f*stride);
            if (Catalog.Ranged(h.held))
            {
                float lift = h.aiming ? 1 : Ease(Sat(remaining/.24f));
                float kick = Ease(Sat((remaining-.16f)/.22f));
                float load = Sin(PI * Sat((h.reload-elapsed)/1.5f));
                float elevation = pitch - .31f*(1-lift) + .19f*kick;
                pos = BodyPoint(.168f,-.39f+.21f*lift-.11f*load,.042f)
                    + Dir(h.yaw,elevation)*(.196f-.106f*kick);
                var gun = TR(pos,h.yaw,-elevation,-side*.84f*load);
                var grip = Vector3.Transform(V(-.026f*side,-.015f,.322f),gun);
                var port = Vector3.Transform(Belt.Socket(h.held),gun);
                var reach = Ease(Sat((1.5f-h.reload+elapsed)*3))*Ease(Sat((h.reload-elapsed)*3));
                var fetch = Sin(PI * Sat((1.5f-h.reload+elapsed)/.84f));
                support = Vector3.Lerp(grip,Vector3.Lerp(port,BodyPoint(-.24f,-.72f,.16f),fetch),reach);
                return gun;
            }
            if (h.held == I.Bow)
            {
                float draw = Sat(h.bowDraw);
                float release = Sat(remaining/.4f);
                float lift = Ease(Sat(3*draw + release*2));
                var aim = TR(BodyPoint(.075f,-.41f+.27f*lift,0),h.yaw,-pitch);
                var bow = TR(V(0,0,.42f+.15f*lift),0,-.11f*release,side*(.41f-.34f*lift)) * aim;
                support = Vector3.Transform(V(-side*.024f,.018f,-.278f-.253f*draw),bow);
                return bow;
            }
            if (Catalog.Spear(h.held) || h.held == I.Knife)
            {
                float reach = Sin(u*PI);
                pos = BodyPoint(.25f-.09f*reach,-.378f+.15f*reach,.1f) + Dir(h.yaw,pitch)*(.138f+.29f*reach);
                var stab = TR(pos,h.yaw,-pitch-.08f,side*.22f*reach);
                if (Catalog.Spear(h.held)) support = Vector3.Transform(V(0,0,.28f-.19f*reach),stab);
                return stab;
            }
            if (Catalog.Axe(h.held) || Catalog.Pick(h.held) || h.held == I.Sickle || h.held == I.Hammer)
            {
                float wind = Sin(PI*Sat(u/.5f));
                float hit = Ease(Sat((u-.21f)/.3f)) * Ease(Sat((1-u)/.4f));
                float follow = Sin(PI*Sat((u-.5f)*2));
                pos = BodyPoint(.28f+.166f*wind-.206f*hit,-.52f+.56f*wind+.24f*hit-.19f*follow,
                    .29f-.21f*wind+.26f*hit-.055f*stride);
                var axe = TR(pos,h.yaw+side*(.48f*wind-.24f*hit),.3f-pitch-.98f*wind+1.04f*hit,
                    side*(-.48f*wind+.3f*hit));
                if (h.strike != Vector3.Zero && hit > 0)
                {
                    var delta = h.strike - Vector3.Transform(V(0,.405f,.25f),axe);
                    axe.Translation += Safe(delta) * Min(.24f,delta.Length()) * hit;
                }
                support = Vector3.Lerp(support,BodyPoint(-.36f,-.31f,.31f),.71f*wind+.36f*hit);
                return axe;
            }
            return TR(pos,h.yaw,-pitch);
        }
    }
}

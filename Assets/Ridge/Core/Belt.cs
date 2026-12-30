using System;
using System.Numerics;
using static Ridge.M;
namespace Ridge
{
    // A held magazine is a preview of the reserve. Only a confirmed reload
    // action can consume it, so dropping ammo or losing tracking is harmless.
    internal sealed class Belt
    {
        I carrying;
        bool waitForRelease;
        internal static Vector3 Pouch(Vector3 eye,float yaw,bool left,bool seated) =>
            eye + Dir(yaw)*(seated?.32f:.21f) + Dir(yaw+MathF.PI/2)*(left?.235f:-.235f)
                - Up*(seated?.43f:.625f);
        internal static Vector3 Socket(I gun) => gun==I.Shotgun ? V(0,-.049f,.18f) : V(0,-.086f,.13f);
        internal static int Count(Hunter h) => h.bag[h.held==I.Shotgun?I.Shell:I.Round];
        internal static bool Full(Hunter h) => h.held==I.Shotgun?h.shells>=2:h.rounds>=5;
        internal static int Transfer(Hunter h) =>
            Math.Min(Count(h), h.held==I.Shotgun ? (Full(h)?0:1) : Math.Max(0,5-h.rounds));
        internal void Reset(){carrying=I.None;waitForRelease=false;}
        internal bool Move(Hunter h, Keys k, Vector3 socket, bool left, bool seated, bool valid, bool held, bool down)
        {
            k.belt=Pouch(k.eye,k.yaw,left,seated);
            if(!valid || !held || !h.Alive || !Catalog.Gun(h.held) || h.climbing || h.menu ||
                carrying!=I.None && carrying!=h.held) { Reset(); return false; }
            if(waitForRelease)return true;
            float distance=Vector3.Distance(k.belt,k.other);
            if(down && distance<.235f && !k.openPack && Count(h)>0 && !Full(h)) carrying=h.held;
            if(carrying==I.None)return false;
            if(Count(h)==0 || Full(h)) { Reset(); return false; }
            k.openPack=k.click=k.interact=false;
            k.ammo=true;
            if(!down && distance>.17f && Vector3.Distance(k.other,socket)<.14f && h.cool<=0 && h.reload<=0)
            {
                k.reload=true;
                k.ammo=false;
                carrying=I.None;
                waitForRelease=true;
            }
            return true;
        }
    }
    public sealed partial class View
    {
        internal bool carryingAmmo;
        internal Vector3 belt;
        void ShowAmmo(Hunter h,Matrix4x4 gun,Matrix4x4 hand)
        {
            bool shells=h.held==I.Shotgun;
            var pouch=TR(h.p+belt,h.yaw);
            var bag=Get("waist-pouch",()=>{
                var g=new Geo();
                g.Box(V(0,-.047f,0),.192f,.127f,.095f,0x513c29);
                g.Box(V(0,-.012f,0),.198f,.03f,.102f,0x92683d);
                g.Box(V(0,-.034f,.055f),.038f,.037f,.009f,Art.Honey);
                return g;
            });
            var ammo=Get(shells?"shell-red":"mag-ribbed",()=>{
                var g=new Geo();
                if(shells){
                    g.Tube(V(0,-.048f,0),V(0,.042f,0),.018f,.018f,0xcb351f,10);
                    g.Tube(V(0,-.055f,0),V(0,-.029f,0),.02f,.02f,0xffbd55,10);
                }else{
                    g.Box(Vector3.Zero,.049f,.154f,.077f,0x34424b);
                    for(int i=0;i<4;i++)g.Box(V(0,-.061f+i*.027f,0),.052f,.008f,.08f,0x17222a);
                    g.Tube(V(0,.077f,-.028f),V(0,.077f,.034f),.01f,.009f,0xf5ba57,9);
                }
                return g;
            });
            Draw(bag,pouch);
            int reserves=Belt.Count(h)-(carryingAmmo?Belt.Transfer(h):0);
            int count=Math.Min(shells?4:2,shells?reserves:(reserves+4)/5);
            for(int i=0;i<count;i++)Draw(ammo,TR(V((i-(count-1)*.5f)*(shells?.041f:.071f),.035f,0))*pouch);
            if(!shells && h.rounds>0)Draw(ammo,TR(V(0,-.057f,.13f))*gun);
            if(!carryingAmmo)return;
            var port=Vector3.Transform(Belt.Socket(h.held),gun);
            var mag=TR(hand.Translation+Up*.051f,h.yaw);
            if(shells)mag=TR(hand.Translation+Up*.048f,h.yaw,1.57f);
            Draw(ammo,mag);
            Blob(port,0xffbd55,.017f,.012f,.024f,5);
        }
    }
}

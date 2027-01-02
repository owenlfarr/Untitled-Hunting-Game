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
        internal static Vector3 Socket(I gun) => gun==I.Crossbow ? V(0,.09f,.23f) :
            Catalog.Scatter(gun) ? V(0,-.049f,.18f) : V(0,-.086f,.13f);
        internal static I Ammo(I gun) => gun==I.Crossbow ? I.Bolt : Catalog.Scatter(gun) ? I.Shell : I.Round;
        internal static int Count(Hunter h) => h.bag[Ammo(h.held)];
        internal static int Capacity(I gun) => gun switch
        {
            I.Rifle=>5, I.Shotgun=>2, I.TrailRifle=>6, I.Lever=>4, I.Single or I.Crossbow=>1, _=>0
        };
        internal static int Loaded(Hunter h) => h.held switch
        {
            I.Rifle=>h.rounds, I.Shotgun=>h.shells, I.TrailRifle=>h.trailRounds,
            I.Lever=>h.leverRounds, I.Single=>h.breakShell, I.Crossbow=>h.bolt, _=>0
        };
        internal static void Change(Hunter h,int delta)
        {
            switch(h.held)
            {
                case I.Rifle: h.rounds+=delta;break;
                case I.Shotgun: h.shells+=delta;break;
                case I.Lever: h.leverRounds+=delta;break;
                case I.TrailRifle: h.trailRounds+=delta;break;
                case I.Single: h.breakShell+=delta;break;
                case I.Crossbow: h.bolt+=delta;break;
            }
        }
        internal static bool Full(Hunter h) => Loaded(h)>=Capacity(h.held);
        internal static int Transfer(Hunter h) =>
            Math.Min(Count(h), Math.Max(0,Math.Min(Capacity(h.held)-Loaded(h),Catalog.Scatter(h.held)?1:Capacity(h.held))));
        internal static void Load(Hunter h,bool byHand)
        {
            int count=byHand ? Transfer(h) : Math.Min(Count(h),Capacity(h.held)-Loaded(h));
            if(count<=0)return;
            h.bag[Ammo(h.held)]-=count;
            Change(h,count);
        }
        internal void Reset(){carrying=I.None;waitForRelease=false;}
        internal bool Move(Hunter h, Keys k, Vector3 socket, bool left, bool seated, bool valid, bool held, bool down)
        {
            k.belt=Pouch(k.eye,k.yaw,left,seated);
            if(!valid || !held || !h.Alive || !Catalog.Ranged(h.held) || h.climbing || h.menu ||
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
            bool shells=Catalog.Scatter(h.held), bolt=h.held==I.Crossbow;
            var pouch=TR(h.p+belt,h.yaw);
            var bag=Get("waist-pouch",()=>{
                var g=new Geo();
                g.Box(V(0,-.047f,0),.192f,.127f,.095f,0x513c29);
                g.Box(V(0,-.012f,0),.198f,.03f,.102f,0x92683d);
                g.Box(V(0,-.034f,.055f),.038f,.037f,.009f,Art.Honey);
                return g;
            });
            var ammo=Get(bolt?"belt-bolt":shells?"shell-red":"mag-ribbed",()=>{
                var g=new Geo();
                if(bolt){
                    g.Tube(-Up*.11f,Up*.19f,.009f,.009f,Art.Honey,6);
                    g.Tube(Up*.19f,Up*.244f,.019f,0,Art.Iron,5);
                    g.Box(-Up*.073f,.038f,.063f,.005f,Art.Rust);
                }else if(shells){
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
            int count=Math.Min(shells || bolt ? 4 : 2, shells || bolt ? reserves : (reserves+Belt.Capacity(h.held)-1)/Belt.Capacity(h.held));
            for(int i=0;i<count;i++)Draw(ammo,TR(V((i-(count-1)*.5f)*(shells?.041f:.071f),.035f,0))*pouch);
            if(!shells && !bolt && Belt.Loaded(h)>0)Draw(ammo,TR(V(0,-.057f,.13f))*gun);
            if(!carryingAmmo)return;
            var port=Vector3.Transform(Belt.Socket(h.held),gun);
            var mag=TR(hand.Translation+Up*.051f,h.yaw);
            if(shells || bolt)mag=TR(hand.Translation+Up*.048f,h.yaw,1.57f);
            Draw(ammo,mag);
            Blob(port,0xffbd55,.017f,.012f,.024f,5);
        }
    }
}

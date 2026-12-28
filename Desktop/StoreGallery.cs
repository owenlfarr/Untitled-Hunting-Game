using System;
using System.IO;
using System.Numerics;
using Raylib_cs;
using static Raylib_cs.Raylib;
using static System.MathF;
using static Ridge.M;

namespace Ridge
{
    // HUD-free stills taken through the desktop renderer in a disposable world.
    // Only the camera, time, poses, weather and world contents are staged.
    public static class StoreGallery
    {
        public static unsafe void Capture(Game game, DesktopDraw render, string path)
        {
            Directory.CreateDirectory(path);
            game.Start(false,false,7524);
            var s=game.S;
            var w=game.session.Land;
            var h=game.Self;
            game.settings.blur=false;
            int number=0;
            float fov=58;
            Vector3 P(float x,float z)=>w.Point(x,z);
            void Scene(float x,float z,float yaw,float pitch,I tool,float clock,float angle=58,bool light=false,Sky weather=Sky.Clear)
            {
                s.animals.Clear();s.players.RemoveAll(p=>p!=h);s.structures.Clear();s.timber.Clear();s.arrows.Clear();s.shards.Clear();s.spent.Clear();
                s.weather=(int)weather; s.clock=clock; s.lightning=0; s.day=1;
                h.p=P(x,z);h.held=tool;h.yaw=yaw;h.pitch=pitch;h.lift=0;h.walk=.3f;
                h.light=light;h.flash=h.actionTime=h.reload=0;h.strike=Vector3.Zero;h.vr=false;
                h.bag[I.Arrow]=12; h.bag[I.Coat]=0;
                game.now=s.elapsed=12+number*.37f;game.k=new Keys();game.pull=0;
                fov=angle;
            }
            Beast Animal(K k,float x,float z,float yaw=PI,float gait=0)
            {
                var a=game.session.sim.AddAnimal(k,P(x,z),yaw);
                a.gait=gait;
                return a;
            }
            Hunter Ally(float x,float z,float yaw,I gear,bool coat=true,bool vest=false)
            {
                var m=game.session.sim.Join("Hunter"+s.players.Count);
                m.p=P(x,z);m.yaw=yaw;m.held=gear;m.bag[gear]=1;
                m.bag[I.Coat]=coat?1:0;m.bag[I.Vest]=vest?1:0;
                m.moving=true;m.walk=.47f;
                m.eye=Up*1.68f;m.vr=true;m.aimYaw=yaw;
                m.hand=Vector3.TransformNormal(V(.24f,1.17f,.37f),TR(Vector3.Zero,yaw));
                m.off=Vector3.TransformNormal(V(-.24f,1.02f,.23f),TR(Vector3.Zero,yaw));
                m.fingers=75;m.support=44;
                if(Catalog.Gun(gear))m.off=Vector3.TransformNormal(V(.14f,1.16f,.63f),TR(Vector3.Zero,yaw));
                return m;
            }
            void PieceAt(B b,float x,float z,int r=0,float fuel=0,bool open=false)
            {
                s.structures.Add(new Piece{p=P(x,z),kind=b,hp=130,rot=r,fuel=fuel,open=open,hinge=open?1:0});
            }
            void Brace()
            {
                h.vr=true; h.held=I.None; h.eye=Up*1.63f;
                h.hand=V(.255f,1.59f,.44f);h.off=V(-.28f,1.55f,.51f);
                h.fingers=h.support=8;
                game.k.pose=TR(h.p+h.hand,.2f,-1.02f,.57f);
                game.k.support=TR(h.p+h.off,-.2f,-1.26f,-.92f);
            }
            void Shot(string name)
            {
                game.Prepare();
                game.view.fov=fov;
                BeginDrawing(); ClearBackground(Color.Black);
                render.Begin(game.view);game.Paint();render.End();
                Rlgl.DrawRenderBatchActive();
                var img=new Image{Width=GetScreenWidth(),Height=GetScreenHeight(),Mipmaps=1,Format=PixelFormat.UncompressedR8G8B8A8,Data=Rlgl.ReadScreenPixels(GetScreenWidth(),GetScreenHeight())};
                try
                {
                    if(!ExportImage(img,Path.Combine(path,(++number).ToString("00")+"-"+name+".png")))throw new IOException(name);
                }
                finally {UnloadImage(img);}
                EndDrawing();
            }

            Scene(0,0,0,.16f,I.None,510,63,true);
            Brace(); h.bag[I.Coat]=1;s.lightning=.108f;h.flash=.037f;
            var hollow=Animal(K.Hollow,-.08f,2.9f,PI+.02f,1.2f);
            hollow.reveal=3;hollow.raise=1;
            Shot("the-false-deer");

            Scene(-44,33,.025f,-.155f,I.Bow,324,61);
            h.p+=Up*1.46f;
            Animal(K.Elk,-43.1f,41,1.18f); Animal(K.Buck,-40,40.5f,2.1f); Animal(K.Elk,-48,44,2.45f);
            game.pull=.45f;
            Shot("last-light");

            Scene(0,0,.06f,.053f,I.Spear,226,60);
            Animal(K.Moose,1.18f,5.85f,-2.58f,.75f);
            Animal(K.Moose,-1.66f,10,1.68f);
            Shot("bull-moose");

            Scene(3.41f,1.35f,.16f,-.24f,I.SteelAxe,198,68);
            h.actionTime=.189f; h.strike=P(3.7f,2.6f)+V(0,1.24f,-.26f);
            Ally(1.54f,4.75f,2.49f,I.Axe);
            Shot("timber");

            Scene(0,0,0,-.11f,I.Bow,306,58);
            game.pull=.94f; Animal(K.BrownBear,.87f,5.24f,-2.8f,1.21f); Animal(K.BlackBear,-2.2f,7,1.3f);
            Shot("two-bears");

            Scene(0,0,.08f,.07f,I.Rifle,491,56,true);
            var haunt=Animal(K.Wendigo,-.4f,4.52f,3.04f,.98f);
            s.lightning=.047f;
            Shot("wendigo");

            Scene(0,0,.02f,-.18f,I.Knife,351,61);
            PieceAt(B.Fire,-.65f,3.3f,0,213);PieceAt(B.Lantern,1.48f,3.32f);
            Ally(.38f,4.45f,-2.65f,I.Axe,true,true);
            Ally(-1.93f,4.24f,2.06f,I.Rifle,false);
            Shot("night-watch");

            Scene(0,0,0,.43f,I.Shotgun,515,59,true);
            var moth=Animal(K.Mothman,-.33f,5.17f,PI,1.2f);moth.air=2.26f;
            game.now=5.14f;s.lightning=.084f;
            Shot("mothman");

            Scene(61,60,.042f,.25f,I.Axe,289,63);
            Ally(59.58f,64.81f,.3f,I.Bow);
            Animal(K.Fox,62.41f,64.52f,-1.29f);
            Shot("mountain-chapel");

            Scene(-44,33,-.044f,-.16f,I.Rifle,277,56,false,Sky.Snow);
            s.day=13;
            Animal(K.Wolf,-44.21f,37.13f,2.84f,1.34f);
            Animal(K.Wolf,-46.4f,38.9f,2.1f,-1);
            Animal(K.Wolf,-41.58f,39.44f,-2.31f,.32f);
            Shot("pack-hunt");

            Scene(61,60,0,-.068f,I.Rifle,505,57,true);
            s.lightning=.074f;
            var spider=Animal(K.Widow,60.9f,63.3f,PI,.84f);
            spider.windup=.5f;spider.aim=h.p;
            Shot("web-spinner");

            Scene(0,0,0,-.141f,I.Hammer,329,61);
            PieceAt(B.Furnace,-1.32f,3.58f,0,12,true);PieceAt(B.Bench,1.55f,4.3f);
            PieceAt(B.Lantern,1.52f,3.32f);PieceAt(B.Chest,-2.5f,4.97f);
            Ally(.05f,3.52f,-2.15f,I.Pickaxe,true,true);
            Shot("the-forge");

            Scene(39,-38,0,.035f,I.Axe,295,62,true);
            Ally(37.37f,-34.7f,.44f,I.Torch);
            Shot("cave-mouth");

            Scene(0,0,.02f,-.235f,I.Rifle,449,62,true);
            var cave=w.Sites.Find(z=>z.kind==Node.Cave);
            h.p=w.Chamber(cave,0,24);
            var crawler=Animal(K.Burrower,0,0,PI,1.78f);
            crawler.p=w.Chamber(cave,-.19f,26.85f);
            Shot("below-the-ridge");

            Scene(0,0,0,.08f,I.Shotgun,488,60,true);
            var ice=Animal(K.Wechuge,-.65f,5.95f,3.11f,1.3f);
            ice.windup=.68f;s.shards.Add(new Shard{ice=true,p=h.Eye+V(.77f,.37f,2.98f),velocity=V(.18f,-.27f,-1)});
            s.lightning=.066f;
            Shot("ice-thrower");

            Scene(-9,0,-PI/2,-.2f,I.Rod,258,63);
            h.bobber=P(-15,0);h.bobber.Y=0;h.bite=1;
            Animal(K.Elk,-19.9f,-2.2f,.92f);Animal(K.Buck,-20.4f,1.24f,2.1f);
            Shot("creek-fishing");

            Scene(-25,33,0,-.024f,I.Rifle,317,56,false,Sky.Mist);
            var lion=Animal(K.MountainLion,-25.36f,36.58f,3.01f,1.23f);
            lion.leap=.32f;
            Shot("ambush");

            Scene(8,175,0,.17f,I.Axe,513,61,true);
            Animal(K.Silbon,6.63f,179.4f,2.9f);
            s.lightning=.092f;
            Shot("the-whistler");

            Scene(-25,33,.02f,.257f,I.Glass,303,65);
            Ally(-26.17f,36.93f,.4f,I.Rifle);
            Ally(-23.54f,37.73f,-.5f,I.Axe,false);
            Shot("scouting-party");

            Scene(0,0,.09f,.095f,I.Shotgun,467,65,true,Sky.Hurricane);
            PieceAt(B.Fence,-1.53f,3.37f);PieceAt(B.Gate,1.47f,3.37f);
            var brute=Animal(K.Warden,-.53f,4.22f,3.16f,1.19f);
            brute.windup=.53f;s.lightning=.118f;
            Shot("siege");

            Scene(0,0,0,-.07f,I.Spear,512,62,true);
            var raker=Animal(K.Raker,.07f,3.1f,PI,-1.31f);raker.leap=.54f;
            Shot("the-raker");

            Scene(0,0,0,.3f,I.Bow,512,66,true,Sky.Storm);
            var tempest=Animal(K.Tempest,-.36f,6.67f,PI);
            tempest.windup=.83f;tempest.air=2.36f;tempest.aim=P(-.24f,4);
            game.pull=.79f;game.now=4.28f;s.lightning=.12f;
            Shot("tempest");

            Scene(0,0,0,-.28f,I.Sickle,214,63);
            PieceAt(B.Garden,-1.17f,3.2f,0,180);PieceAt(B.Garden,1.04f,3.44f,0,134);
            PieceAt(B.Gate,0,5.2f);PieceAt(B.Fence,-3,5.2f);PieceAt(B.Fence,3,5.2f);
            Ally(-2.5f,4.33f,2.25f,I.Sickle,false);
            Shot("homestead");

            Scene(8,175,0,.065f,I.Knife,516,57,true);s.lightning=.08f;
            Animal(K.Bellwether,7.63f,179,PI);
            Shot("the-bell");

            Scene(-44,33,.27f,.025f,I.Knife,330,55);
            Ally(-44.1f,36.5f,.25f,I.Bow);
            Ally(-41.48f,37,-2.38f,I.Rifle,true,true);
            Shot("together-at-dusk");
        }
    }
}

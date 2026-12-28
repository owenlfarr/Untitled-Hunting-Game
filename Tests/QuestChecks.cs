using System;
using System.IO;
using System.Linq;
using System.Numerics;
using static Ridge.M;

namespace Ridge
{
    public static partial class Checks
    {
        static void QuestChecks(string root)
        {
            string dir = Path.Combine(root, "watch");
            var k = new Keys { vr=true, eye=Up*1.63f, hand=V(.22f,1.15f,.4f), other=V(-.3f,1.28f,.33f) };
            using var game = new Game(dir);
            void Frame()
            {
                game.Prepare();
                game.Paint();
            }
            int calls = 0;
            game.view.draw = (geo, pose, mode) => { if (geo.Count>0) calls++; };
            game.Step(k,.015f);
            Frame();
            game.view.Furniture(Matrix4x4.Identity,false,true);
            Expect(!game.watchDrawn && calls>50 && game.view.art.ContainsKey("station/grove") &&
                game.view.art.ContainsKey("station/board") && game.backdrop.s.animals.Count>=2,"Quest trailhead trees, sign and wildlife");
            k.click=true; k.mx=311; k.my=365;
            game.Step(k,.015f);
            k.click=false;
            Expect(game.Captured && game.Live,"Quest sign starts a solo expedition");
            game.Start(false,false,3031);
            var h = game.Self;
            var state = game.S;
            game.Step(k,.03f);
            Frame();
            Expect(game.watchDrawn && game.ui.Count>25 && !game.view.mobile && !game.view.blur &&
                game.view.xr && game.view.fog > 91, "Quest watch replaces overlay and uses normal world distance");
            Expect(state.animals.Any(a=>!a.Monster && D(a.p,h.p)<44 && D(a.p,h.p)>30), "gameplay wildlife near trail");
            var resources=game.session.Land.Near(Vector3.Zero,8).Where(s=>s.id<0 && s.id>=-6).ToArray();
            int ResourceMask(bool xr)
            {
                int mask=0;
                var camera = new View { xr=xr };
                var player=h.PresentationCopy();
                player.vr=xr;
                camera.draw=(geo,pose,mode)=>{
                    for(int i=0;i<resources.Length;i++)
                        if(mode==0 && (pose.Translation-resources[i].pos).LengthSquared()<.0001f)
                            mask |= 1<<i;
                };
                camera.Begin(state,game.session.Land,player,1,false,false,false);
                camera.Render(player,-1,0,0,false,false);
                return mask;
            }
            int desktop = ResourceMask(false);
            Expect(resources.Length==6 && desktop==63 && ResourceMask(true)==desktop,
                "Quest and PC both submit pine, oak, berry, fiber, rock and sticks");
            bool sawScene = false, drewHeldTool=false;
            game.view.worldComplete=()=>sawScene=true;
            game.view.draw=(geo,pose,mode)=>{
                if(sawScene && game.view.art.TryGetValue("gearGlass",out var glasses) && geo==glasses)
                    drewHeldTool=true;
            };
            h.held=I.Glass;
            Frame();
            Expect(sawScene && drewHeldTool, "magnified scene excludes the held binoculars");
            h.held=I.Axe;
            game.view.worldComplete=null;
            k.watch=true;
            for (int i=1;i<=3;i++)
            {
                game.Step(k,.012f);
                Expect(game.watchPage==i%3 && game.watchDrawn && game.ui.Count>15, "watch screen "+i);
            }
            k.watch=false;
            k.tab=true;game.Step(k,.014f);k.tab=false;
            Expect(game.page==Page.Pack && !game.watchDrawn && game.ui.Count>40,"Quest pack replaces wrist display");
            k.back=true;game.Step(k,.014f);k.back=false;
            k.y=1;
            game.Step(k,.04f);
            var p = game.session.RenderFeet;
            var end = h.p;
            game.Step(k,.004f);
            Expect(end.Z>p.Z && game.session.RenderFeet.Z>p.Z && game.session.RenderFeet.Z<=h.p.Z, "interpolated headset movement");
            k.y=0;
            k.hand.X+=.05f;
            game.Step(k,.001f);
            var originalHand = h.hand;
            Frame();
            Expect(Vector3.Distance(game.view.joints[8],game.session.RenderFeet+k.hand)<.001f && h.hand==originalHand,
                "render follows newest hand pose without changing simulation");
            var origin=h.p;
            foreach(B b in Enum.GetValues(typeof(B)))
                state.structures.Add(new Piece {kind=b,p=origin+V((int)b%6*3-6,0,3+(int)b/6*3),hp=120});
            Frame();
            Expect(state.structures.Where(x=>x.site==0).All(x=>
                game.view.art.ContainsKey("part"+x.kind+(x.Door || x.kind==B.Chest))),"Quest draws each construction blueprint");
            var floor = state.structures.First(x=>x.kind==B.Floor);
            var floorGeo = game.view.art["partFloorFalse"];
            bool floorDrawn = false;
            game.view.draw = (geo,pose,mode) => { if (geo==floorGeo) floorDrawn=true; };
            h.p=game.session.Land.Point(190,190);
            Frame();
            Expect(!floorDrawn && state.structures.Contains(floor),"distant floor only culled");
            h.p=origin;
            Frame();
            Expect(floorDrawn,"return to wood floor submits its mesh");
            Expect(state.structures.Count(x=>x.site==0)==Catalog.Plans.Length,"floor and full build list survive return");
            game.session.Checkpoint();
            game.Start(false,true);
            Expect(game.Live && game.S.structures.Count(x=>x.site==0)==Catalog.Plans.Length &&
                game.S.structures.Any(b=>b.kind==B.Floor && b.p==floor.p),"Quest checkpoint restores built floors");
            var sim = new Simulation(232);
            var player = sim.Join("Wrist");
            player.vr=true;
            player.hand=V(0,1.25f,.16f);
            player.eye=Up*1.65f;
            player.aimPitch=-1.4f;
            var deck = new Piece { kind=B.Floor,p=player.p,hp=110 };
            sim.s.structures.Add(deck);
            Expect(sim.s.Target(player)==deck,"controller points at wood floor");
            sim.Do(player,new Controls { action=Act.Attack,vr=true,hand=player.hand,aimP=player.aimPitch });
            Expect(sim.s.structures.Contains(deck),"ordinary VR axe swing cannot dismantle");
            player.cool=0;
            sim.Do(player,new Controls { action=Act.Salvage,vr=true });
            Expect(!sim.s.structures.Contains(deck),"intentional VR salvage removes build");
        }
    }
}

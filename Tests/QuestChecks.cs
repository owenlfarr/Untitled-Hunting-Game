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
            Expect(game.view.light>.8f && game.backdrop.s.animals[0].raise==0,"opening starts in daylight");
            for(int i=0;i<29;i++)game.Step(k,.2f);
            Frame();
            Expect(game.NightReveal>.95f && game.view.light<.15f && game.backdrop.s.animals[0].raise>.95f,"night cut transforms the deer");
            for(int i=0;i<10;i++)game.Step(k,.2f);
            Frame();
            Expect(game.NightReveal==0 && game.view.light>.8f && game.backdrop.s.animals[2].reveal>.5f,"day returns with a figure behind the tree");
            k.click=true; k.mx=311; k.my=365;
            game.Step(k,.015f);
            k.click=false;
            Expect(game.Captured && game.Live,"Quest sign starts a solo expedition");
            game.Start(false,false,3031);
            var h = game.Self;
            var state = game.S;
            var rod = new RodMotion();
            Expect(!rod.Sample(false,false,true,false,.76f,default) &&
                rod.Sample(false,false,true,false,.19f,default) &&
                !rod.Sample(false,false,true,false,.02f,default),"one forward VR flick casts once");
            int catches=0;
            for(int i=0;i<40;i++)
            {
                float a=i*.32f;
                if(rod.Sample(true,true,false,true,0,V(.11f,.1f*MathF.Sin(a),.1f*MathF.Cos(a)))) catches++;
            }
            Expect(catches==1,"offhand circles reel once per bite");
            var downed = new Hunter();
            downed.Hurt(200);
            Expect(downed.down==80,"80 seconds for a revive");
            var equipped = h.held;
            game.Step(new Keys { vr=true, tab=true }, .03f);
            game.Step(new Keys { vr=true, click=true, mx=515, my=98 }, .03f);
            Expect(game.settings.left && Codec.Decode<Prefs>(File.ReadAllText(game.config)).left &&
                h.held==equipped, "pack transfers equipped tool to left hand and saves preference");
            game.Step(new Keys { vr=true, back=true },.03f);
            game.Step(new Keys { vr=true, back=true },.03f);
            game.Step(new Keys { vr=true, click=true, mx=745,my=444 },.03f);
            Expect(!game.settings.left && h.held==equipped, "pause transfers tool back to right hand");
            game.Step(new Keys { vr=true, back=true },.03f);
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
            // The press that selected a blueprint can still be held as play resumes.
            game.Start(false,false,3031);
            game.Self.bag[I.Wood]=15;
            game.Self.bag[I.Rock]=10;
            game.plan=(int)B.Fire;
            int Fires()=>game.S.structures.Count(b=>b.site==0 && b.kind==B.Fire);
            k.held=true; game.Step(k,.05f);
            k.held=false; k.reload=true; game.Step(k,.05f); k.reload=false;
            Expect(Fires()==0 && game.rot==1,"VR build selection and A rotate do not place");
            k.click=k.held=true; game.Step(k,.05f); k.click=false;
            Expect(Fires()==1,"VR trigger places without moving or gripping");
            k.yaw=k.aimYaw=MathF.PI;
            for(int i=0;i<12;i++)game.Step(k,.05f);
            Expect(Fires()==1,"holding the trigger at a new build site does not repeat");
            k.held=false; game.Step(k,.05f);
            k.click=k.held=true; game.Step(k,.05f); k.click=k.held=false;
            Expect(Fires()==2,"a fresh trigger press places the next piece");
            k.back=true; game.Step(k,.05f); k.back=false;
            Expect(game.plan<0 && game.Captured,"VR build cancel returns to play");
            game.Start(false,false,7524);
            var pilot=game.Self;
            var peak=game.session.Land.Sites.Single(x=>x.Summit);
            pilot.p=peak.pos+Up*peak.Platform;
            pilot.held=I.Glider;
            pilot.bag[I.Glider]=1;
            var flight=new Keys { vr=true,eye=Up*1.65f,hand=V(.05f,1.21f,.31f),other=V(-.05f,1.21f,.31f),y=1 };
            for(int i=0;i<110 && !pilot.flying;i++)game.Step(flight,1f/72);
            Expect(pilot.vr && pilot.flying && pilot.hp==100,"Quest auto-launches glider without grips or hand span");
            var takeoff=pilot.p;
            flight.y=0; flight.x=.75f;
            for(int i=0;i<48;i++)game.Step(flight,1f/72);
            Expect(pilot.flying && D(pilot.p,takeoff)>3 && pilot.bank>.5f && takeoff.Y-pilot.p.Y<3,"Quest left stick steers a sustained glide");
            flight.x=0; flight.squeeze=flight.auxSqueeze=1;
            flight.hand=V(.34f,1.43f,.35f); flight.other=V(-.34f,1.01f,.36f);
            for(int i=0;i<60;i++)game.Step(flight,1f/72);
            Expect(pilot.flying && pilot.bank<-.5f,"Quest two-grip steering banks toward lower hand");
            flight.squeeze=flight.auxSqueeze=0;
            for(int i=0;i<60;i++)game.Step(flight,1f/72);
            Expect(pilot.flying && MathF.Abs(pilot.bank)<.05f,"releasing both grips levels the wings without dropping the glider");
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

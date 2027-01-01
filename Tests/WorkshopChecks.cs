using System;
using System.IO;
using System.Linq;
using System.Numerics;
using static Ridge.M;
namespace Ridge
{
    public static partial class Checks
    {
        static void WorkshopChecks(string root)
        {
            using var game=new Game(Path.Combine(root,"workshop"));
            game.Start(false,false,7524);
            var sim=game.session.sim;var s=sim.s;var w=sim.land;var h=game.Self;
            s.animals.Clear();s.spawn=s.nextEvent=9000;
            var origin=w.Point(0,0);
            var wall=origin+V(0,0,1.5f);
            h.bag[I.Stick]=20;h.bag[I.Fiber]=20;
            s.structures.Add(new Piece{kind=B.Wall,p=wall,hp=160});
            s.structures.Add(new Piece{kind=B.Wall,p=wall+Up*2.4f,hp=160});
            var ladder=s.Preview(h,w,B.Ladder,0,out string error);
            Expect(error=="" && ladder.mounted && ladder.rot==2,"ladder snaps to wall facing hunter");
            sim.Do(h,new Controls{action=Act.Place,arg=(int)B.Ladder});
            var bottom=s.structures.First(x=>x.kind==B.Ladder);
            s.structures.Add(new Piece{kind=B.Ladder,p=bottom.p+Up*2.4f,rot=bottom.rot,hp=110});
            h.p=bottom.p+Dir(bottom.rot*MathF.PI/2)*.47f;h.yaw=0;
            var c=new Controls{forward=1,yaw=0};
            for(int i=0;i<48;i++)sim.Locomotion(h,c,.025f,true,out _);
            Expect(h.climbing && h.freeLadder && h.p.Y>bottom.p.Y+2.4f,"walk up two contiguous ladder sections");
            h.p.Y=bottom.p.Y+2.59f;
            s.structures.Add(new Piece{kind=B.HalfFloor,p=bottom.p+V(1.4f,2.4f,-.34f),hp=120});
            c.forward=0;c.side=1;
            for(int i=0;i<40 && h.climbing;i++)sim.Locomotion(h,c,.025f,true,out _);
            Expect(!h.climbing && h.p.X>.65f && MathF.Abs(h.p.Y-bottom.p.Y-2.59f)<.1f,"sideways exit at intermediate floor");
            h.p=bottom.p+Dir(bottom.rot*MathF.PI/2)*.47f;
            h.remount=0;h.climbing=h.freeLadder=false;
            var reach=bottom.p+Up*1.35f-h.p;
            Expect(s.RungContact(h,w,h.p+reach) && !s.RungContact(h,w,h.p+reach+V(2,0,0)),"VR rung contact checks actual reach");
            var grip=new Controls{vr=true,fingers=32,hand=reach,climb=.7f};
            sim.Locomotion(h,grip,.025f,true,out _);
            Expect(h.climbing && h.freeLadder,"VR grip mounts ladder without stick");
            float previous=h.p.Y;
            for(int i=0;i<10;i++)sim.Locomotion(h,grip,.025f,true,out _);
            Expect(h.p.Y>previous+.2f,"VR rung pulls advance vertically");
            h.p=bottom.p+Dir(bottom.rot*MathF.PI/2)*.34f+Up*1.5f;
            h.climbing=false;h.freeLadder=false;h.remount=0;h.fall=0;
            var walk=new Controls{forward=1,yaw=0};
            sim.Locomotion(h,walk,.025f,true,out _);
            Expect(h.climbing,"catch ladder at an intermediate height");
            walk.forward=0;walk.side=-1;
            for(int i=0;i<50 && h.climbing;i++)sim.Locomotion(h,walk,.025f,true,out _);
            Expect(!h.climbing && h.fall<0,"walk beyond rail and fall with no floor");
            s.structures.Clear();
            h.p=origin;h.vr=false;h.yaw=0;h.pitch=1.04f;h.bag[I.Stick]=h.bag[I.Fiber]=99;
            var ceiling=new Piece{kind=B.Floor,hp=180,p=origin+V(0,4.8f,2.6f)};
            s.structures.Add(ceiling);
            var suspended=s.Preview(h,w,B.Ladder,0,out var hangingError);
            Expect(hangingError=="" && suspended.LadderHeight>4 && suspended.mounted &&
                s.PlacementCost(suspended)[1]>=12,"attach a long ladder to a ceiling without a wall "+hangingError);
            s.structures.Clear();
            var rock=w.Near(origin,24).First(x=>x.kind==Node.Rock);
            Expect(Wilderness.Blocks(rock,rock.pos) && !Wilderness.Blocks(rock,rock.pos+Up*(rock.scale+.2f)),
                "rock collisions cease above its actual height");
            var tower=w.Sites.First(x=>x.kind==Node.CellTower);
            Expect(w.Sites.Any(x=>x.kind==Node.Firewatch) && tower.Platform==84 && tower.Floors==3,"firewatch and 84 metre three-deck tower");
            var mesh=Art.Site(Node.CellTower);
            Expect(mesh.pos.Max(v=>v.Y)>95,"tower mesh reaches 96 metres");
            h.p=tower.pos-Vector3.UnitZ*2.72f;h.climbing=h.freeLadder=false;h.remount=0;h.fall=0;
            c.side=0;c.forward=1;c.yaw=0;
            sim.Locomotion(h,c,.025f,true,out _);
            Expect(h.climbing,"walk into cell tower ladder");
            sim.Tick(.025f);
            Expect(s.structures.Count(x=>x.site==tower.id && x.kind==B.Chest)==3,"each tower deck has a separate loot cache");
            for(int i=0;i<tower.Floors;i++)
            {
                var p=tower.pos+V(1.5f,tower.DeckHeight(i),.8f);
                Expect(MathF.Abs(sim.Ground(p)-p.Y)<.01f,"tower deck supports players "+i);
            }
            var recipe=Catalog.Recipes.First(x=>x.item==I.Scrap);
            Expect(recipe.cost.Contains((int)I.Sulfur) && recipe.cost.Contains((int)I.Iron),"scrap uses iron and sulfur");
        }
    }
}

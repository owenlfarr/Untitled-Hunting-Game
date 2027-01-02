using System;
using static Ridge.M;
namespace Ridge
{
    public partial class Game
    {
        void Icon(int id, float x, float y, float size, int alpha = 255)
        {
            if(id==200+(int)B.Ladder)
            {
                float u=size/24;
                for(int j=0;j<2;j++)Rect(x+(5+j*12)*u,y+2*u,2*u,20*u,0xb27b48,alpha);
                for(int j=0;j<6;j++)Rect(x+6*u,y+(3+j*3)*u,12*u,1.5f*u,0xe2bd7d,alpha);
                return;
            }
            if(id>=200+(int)B.FishPot)
            {
                float u=size/24;
                for(int j=0;j<4;j++)
                {
                    Rect(x+(3+j*5)*u,y+(id==200+(int)B.SpikeMat?6:9)*u,2*u,11*u,0xc29768,alpha);
                    Rect(x+3*u,y+(10+j*2)*u,17*u,u,id==200+(int)B.FishPot?Sea:Amber,alpha);
                }
                return;
            }
            if(id>=200) id-=160;
            else if(id>=40)
            {
                Supply((I)id,x,y,size,alpha);
                return;
            }
            if (id >= 36 && id <= 39 || id >= 56)
            {
                float unit=size/24;
                void Block(int u,int v,int w,int h,int c) => Rect(x+u*unit,y+v*unit,w*unit,h*unit,c,alpha);
                const int wood=0xb26b3a, steel=0x9caeb7, edge=0xf2e5be;
                if (id==36 || id==38 || id==39)
                {
                    for (int j=0;j<15;j++) Block(3+j,19-j,3,3,wood);
                    for (int j=0;j<10;j++) Block(9+j,3+j,4,3,id==39 ? Sea : steel);
                    Block(13,6,3,3,id==39 ? Amber : Dark);
                    if (id==36) { Block(18,10,4,6,edge); Block(7,4,5,2,steel); Block(6,5,2,3,steel); }
                    else
                    {
                        for (int j=0;j<7;j++) Block(12+j,12+j/2,3,3,edge);
                        if (id==39) { Block(6,2,7,3,edge); Block(5,4,4,4,edge); }
                    }
                }
                else if (id==37)
                {
                    for(int j=0;j<15;j++) Block(3+j,19-j,2,2,j<6 ? wood : Amber);
                    Block(8,16,4,4,steel); Block(18,5,2,2,Amber);
                    Block(19,7,1,9,edge); Block(18,15,3,3,Red); Block(18,18,3,2,edge);
                }
                else if(id==40+(int)B.ZipPost)
                {
                    Block(4,4,3,18,wood); Block(18,3,3,19,wood);
                    Block(2,4,7,3,Amber); Block(16,3,7,3,Amber);
                    for(int j=0;j<13;j++) Block(6+j,5+Math.Min(j,12-j)/3,1,2,steel);
                    Block(10,7,5,3,edge); Block(12,10,1,4,steel); Block(10,14,5,2,Amber);
                }
                else if(id==40+(int)B.Beacon)
                {
                    Block(3,19,18,3,steel); Block(10,11,4,8,wood);
                    for(int j=0;j<6;j++) Block(6+j,7+j,12-2*j,1,0x5fe8ed);
                    Block(7,4,10,3,0xa3ffff); Block(1,6,4,1,edge); Block(19,6,4,1,edge);
                }
                else if(id==56)
                {
                    for (int j=0;j<6;j++) Block(3+j*3,5,2,15,wood);
                    Block(2,7,19,2,Amber); Block(2,16,19,2,Amber);
                    for(int j=0;j<16;j++) Block(4+j,16-j/2,2,2,edge);
                    Block(18,10,4,3,steel);
                }
                else if (id == 60 || id == 61)
                {
                    int width=id==60?20:11;
                    for (int row=0;row<4;row++) Block(2,6+row*3,width,3-1,row%2==0?wood:edge);
                }
                else if (id == 62 || id == 63)
                {
                    Block(5,5,2,15,wood); Block(17,5,2,15,wood);
                    Block(6,8,12,2,edge); Block(6,15,12,2,edge);
                    if(id==63) for (int n=0;n<9;n++) Block(7+n,16-n,2,2,Amber);
                }
                else if(id==59)
                {
                    Block(4,9,16,12,steel);Block(7,6,10,4,steel);Block(10,2,4,5,wood);
                    Block(7,13,10,7,Dark);Block(9,15,6,4,Amber);
                }
                else if(id==57)
                {
                    Block(8,2,8,6,steel); Block(10,3,4,4,Dark);
                    Block(6,7,12,14,steel); Block(7,9,10,10,Amber); Block(10,10,4,8,edge);
                    Block(5,6,14,3,wood); Block(5,19,14,3,wood);
                }
                else
                {
                    Block(3,12,18,8,wood); Block(2,12,20,2,Amber); Block(4,16,16,2,0x653221);
                    for(int j=0;j<3;j++)
                    {
                        Block(6+5*j,6,2,6,0x89be68);
                        Block(4+5*j,4,3,4,0x62984c);
                        Block(7+5*j,7,3,3,id==64?0x91c255:id==65?0xe5882c:Amber);
                    }
                }
                return;
            }
            Quad(x, y, size, size, 616 + (id % 8) * 48, 80 + (id / 8) * 48, 48, 48, 0xffffff, alpha);
        }
        // Pixel sprites use a 24 x 24 grid even in the small material-cost row.
        void Supply(I item,float x,float y,float size,int alpha)
        {
            float u=size/24;
            void P(int a,int b,int w,int h,int c) => Rect(x+a*u,y+b*u,w*u,h*u,c,alpha);
            const int steel=0xa8bbbe, shine=0xe6eee4, shadow=0x50606a, gold=0xf6c554,
                brown=0xa56637, green=0x729a42, lime=0xb6cd69, bone=0xe8d6ad;
            if(item>=I.IronPick)
            {
                if(item==I.Lockwork){P(4,9,16,7,steel);P(6,6,4,5,gold);P(14,13,3,7,brown);P(10,11,3,3,shadow);return;}
                if(Catalog.Gun(item) || item==I.Crossbow)
                {
                    P(2,13,7,5,brown);P(7,11,10,4,item==I.Lever?gold:brown);P(11,9,11,item==I.Single?3:2,steel);
                    P(9,14,3,3,shadow);
                    if(item==I.Crossbow){P(17,3,2,18,gold);P(15,4,2,2,steel);P(15,18,2,2,steel);}
                    if(item==I.TrailRifle)P(12,14,3,4,steel);
                    return;
                }
                for(int j=0;j<16;j++)P(3+j,18-j,2,2,brown);
                if(item==I.IronPick) {P(9,3,13,3,steel);P(12,6,4,2,gold);}
                else if(item==I.Club)P(13,2,7,8,shadow);
                else { P(17,2,5,4,steel);if(item==I.Pike)P(12,7,8,2,gold);else P(2,17,5,5,0xcc5735); }
                return;
            }
            if(Catalog.TrophyItem(item))
            {
                P(4,5,16,13,brown);P(6,18,12,2,brown);P(9,20,6,2,brown);
                P(6,7,12,9,bone);P(9,15,6,4,bone);
                for(int j=0;j<2;j++){P(3+j*15,2,3,7,gold);P(7+j*7,10,3,3,shadow);}
                P(11,15,2,3,shadow);return;
            }
            if(item>=I.Hardwood)
            {
                int tint=item switch {I.Obsidian=>0x725595,I.Silver=>steel,I.Coal=>0x4b4645,I.StarMetal=>0xe46c3c,
                    I.Resin=>0x995331,I.Soul=>0x89eeba,I.Herb=>lime,I.Moonflower=>0xc2caff,I.Venom=>0xa2c847,
                    I.Salve=>0xe07363,I.Elixir=>0x77d4bf,I.Relic=>0xb793cf,I.Artifact=>gold,_=>0x75cbec};
                switch(item)
                {
                    case I.Camera:
                        P(3,6,18,14,steel);P(3,9,18,10,shadow);P(5,4,5,2,gold);P(9,8,9,9,shine);P(10,9,7,7,0x242828);P(11,10,3,3,tint);break;
                    case I.Film:
                        P(4,4,10,16,gold);P(3,3,12,3,steel);P(3,18,12,2,steel);P(14,7,7,10,shadow);
                        for(int j=0;j<3;j++)P(18,8+3*j,2,1,shine);break;
                    case I.Herb: case I.Moonflower: case I.Reed:
                        P(11,5,2,17,green);P(6,13,6,3,lime);P(13,11,6,3,green);P(8,4,8,6,tint);P(10,2,4,10,tint);P(10,6,4,3,gold);break;
                    case I.Ghostcap:
                        P(10,9,4,12,bone);P(4,8,16,4,0x7bf8cc);P(6,5,12,4,0x7bf8cc);P(9,3,6,4,shine);break;
                    case I.Venom: case I.Salve: case I.Elixir:
                        P(9,3,6,6,brown);P(5,8,14,13,steel);P(6,11,12,9,tint);P(8,10,2,6,shine);break;
                    case I.Marshfish: case I.Nightfish:
                        P(4,8,14,8,item==I.Marshfish?green:tint);P(2,10,2,4,bone);P(18,7,3,10,steel);P(6,10,2,2,shadow);P(8,15,7,2,bone);break;
                    case I.Hardwood:
                        for(int j=0;j<3;j++){P(3,5+5*j,18,4,brown);P(4,6+5*j,3,3,bone);}break;
                    default:
                        P(6,5,12,14,tint);P(4,8,16,8,tint);P(9,3,6,18,tint);P(6,8,3,6,shine);P(9,5,5,3,shine);P(15,12,3,6,shadow);break;
                }
                return;
            }
            switch(item)
            {
                case I.Diamond:
                case I.Froststone:
                    int gem=item==I.Diamond ? 0x41dce8 : 0xb394ff;
                    for(int i=0;i<9;i++) P(3+i,10+i,18-2*i,1,gem);
                    P(3,8,18,2,shine); P(5,5,14,3,gem); P(7,6,3,2,shine);
                    for(int i=0;i<7;i++) P(8+i/2,10+i,2,1,0x617ba6);
                    break;
                case I.ScaleArmor:
                case I.Scales:
                    if(item==I.ScaleArmor) { P(4,3,5,17,brown); P(15,3,5,17,brown); P(5,8,14,13,shadow); }
                    for(int r=0;r<3;r++) for(int j=0;j<3;j++)
                    {
                        int scaleX=4+j*5+r%2;
                        P(scaleX,7+r*4,5,4,0x41868f); P(scaleX+1,9+r*4,3,3,0x8cd9c2); P(scaleX+1,8+r*4,2,1,shine);
                    }
                    break;
                case I.Glider:
                    for(int i=0;i<11;i++)
                    {
                        P(11-i,4+i,2+i*2,1,i==6 ? shine : gold);
                        P(11-i,4+i,1,1,brown);
                        P(12+i,4+i,1,1,brown);
                    }
                    P(11,6,2,14,steel); P(7,19,10,1,brown); break;
                case I.Iron:
                    for(int i=0;i<5;i++)
                    {
                        P(3+i,11-i,14,7,shadow); P(3+i,10-i,14,3,steel);
                        P(16+i,11-i,1,7,0x75858c);
                    }
                    P(4,10,12,1,shine); P(7,7,9,1,shine); P(5,13,10,3,0x87959b);
                    P(8,9,4,1,shine); P(17,13,1,3,steel); break;
                case I.Pickaxe:
                case I.Sickle:
                    for(int j=0;j<12;j++) P(3+j,19-j,3,2,j<6?brown:0xba8750);
                    if(item==I.Pickaxe)
                    {
                        for(int i=0;i<12;i++) P(7+i,3+i,4,2,steel);
                        P(5,2,6,2,shine); P(19,14,2,5,shadow); P(12,7,5,5,shadow); P(13,8,3,3,bone);
                    }
                    else
                    {
                        P(9,3,9,3,steel); P(6,5,5,2,shine); P(14,5,6,3,steel);
                        P(18,7,3,7,steel); P(15,13,5,3,steel); P(10,15,7,2,shine);
                        P(14,6,4,4,brown); P(17,8,2,5,shine);
                    }
                    break;
                case I.Ore:
                case I.Sulfur:
                    bool sulfur=item==I.Sulfur;
                    P(3,10,17,9,sulfur?0xb5842f:0x66483c); P(6,6,11,12,sulfur?0xe5ac36:0x826851);
                    P(8,4,6,4,sulfur?gold:steel); P(4,10,4,4,sulfur?gold:0xd78753);
                    P(13,9,6,4,sulfur?0xffdf52:steel); P(9,14,5,3,sulfur?0xffdc57:0xc97948);
                    P(7,7,3,2,shine); P(15,10,3,1,shine); break;
                case I.Fish:
                case I.Fillet:
                    bool grilled=item==I.Fillet;
                    int skin=grilled?0xd28646:0x67a6a5;
                    P(2,8,4,9,skin); P(5,10,15,5,skin); P(9,8,12,7,skin); P(13,6,3,3,skin);
                    P(8,14,11,2,bone); P(17,9,3,3,shine); P(18,10,2,2,Dark);
                    for(int j=0;j<3;j++) P(8+j*3,10+j%2,1,grilled?4:2,grilled?0x86452a:shadow);
                    break;
                case I.Poultry:
                case I.RoastBird:
                    bool roast=item==I.RoastBird;
                    P(3,16,5,4,bone); P(5,15,5,6,bone); P(7,13,5,5,bone);
                    P(9,7,10,9,roast?0x893f26:0xb56660); P(12,4,9,10,roast?brown:0xe89990);
                    P(11,8,7,5,roast?0xcf7339:0xe89990); P(13,6,5,2,roast?gold:bone); break;
                case I.Venison:
                case I.Haunch:
                    int meat=item==I.Venison?0xbc4942:0x9a482c;
                    P(3,9,17,9,bone); P(9,5,11,11,bone); P(4,10,14,6,meat); P(10,6,11,8,meat);
                    P(7,8,6,4,meat); P(13,8,4,4,bone); P(14,9,2,2,meat);
                    P(6,11,3,2,item==I.Venison?0xf18a80:0x5c2e20); break;
                case I.Stew:
                    P(3,10,18,6,brown); P(5,16,14,3,brown); P(7,19,10,2,bone); P(3,9,18,3,bone);
                    P(5,9,14,2,0xaf4d26); P(7,8,3,3,green); P(13,8,4,2,gold);
                    P(8,3,1,3,shine); P(13,4,2,3,steel); P(5,13,3,3,0xcf8642); break;
                case I.Corn:
                    P(9,3,6,17,gold); P(8,5,8,11,0xd89729);
                    for(int row=0;row<4;row++) for(int n=0;n<3;n++) P(8+n*3,5+3*row,2,2,gold);
                    for(int n=0;n<6;n++) { P(4+n,10+n,3,5,green); P(17-n,11+n,3,5,lime); }
                    P(10,17,4,5,green); break;
                case I.Bean:
                    for(int j=0;j<14;j++)
                    {
                        P(4+j,15-j+j*j/35,3,4,green); P(6+j,18-j+j*j/39,2,3,lime);
                    }
                    P(17,4,3,4,green); P(9,11,2,2,lime); P(14,8,2,2,lime); break;
                case I.Squash:
                    P(11,3,3,6,green); P(13,3,4,2,lime); P(3,9,18,9,0xd66926);
                    P(5,7,14,13,0xe2842d); P(9,7,6,13,gold);
                    P(6,10,2,7,gold); P(16,9,2,8,0xb75424); P(10,9,2,6,bone); break;
            }
        }
        string NotesFor(I i)
        {
            if(Catalog.TrophyItem(i))return "Build a trophy display with\n1 soul fragment + 1 hardwood.\nOr trade at the black market.";
            if(i>=I.Hardwood)return i switch
            {
                I.IronPick=>"Mines diamond and froststone.\nFaster on iron and sulfur.",
                I.Crossbow=>vr?"Seat a belt bolt on the rail.\nBrace, aim and squeeze.":"Quiet / one bolt. R to load.",
                I.Bolt=>"Single shot crossbow ammo.",
                I.Club=>"Heavy close swing.",
                I.Pike=>"Long reach. Thrust to strike.",
                I.Single=>"One shell / break action.",
                I.Lever=>"Four cartridges / fast cycling.",
                I.TrailRifle=>"Six rounds / small game.",
                I.Lockwork=>"Make at Cinder Forge or\ntrade a trophy after dark.",
                I.Camera=>"Aim at a monster and fire.\nOne frame per shot.",
                I.Film=>"One frame per photograph.\nCoal Run has both minerals.",
                I.Moonflower=>"Near landmarks at night.\nBrew moon salve.",
                I.Ghostcap=>"Night caves / ghost tonic.",
                I.Soul=>"Monster drop / trophy mounts.",
                I.Resin=>"Check trees near monsters.\nUse for a steel axe.",
                I.Salve=>"Use to heal serious wounds.",
                I.Elixir=>"Use for healing and warmth.",
                I.Nightfish=>"Fish after dark. Eat to\nrecover stamina faster.",
                I.StarMetal=>"Falling star / yields 2 iron.",
                I.Marshfish=>"Sunken village / fillets.",
                _=>"Found at the "+Field.Places[Array.IndexOf(Field.Finds,i)]+"\nM / Field log for directions."
            };
            switch (i)
            {
                case I.Bow:
                    return "Hold to draw, release to shoot.\nNeeds arrows.";
                case I.Arrow:
                    return "Ammunition for your longbow.";
                case I.Sulfur: return "Mine yellow cave veins for ammo.";
                case I.Round: return "For all three rifles. Craft at a\nbench with sulfur and iron.";
                case I.Shell: return "Fits both shotguns. Make at a\nbench with sulfur and scrap.";
                case I.Ore: return "Smelt two ore with two timber.";
                case I.Axe:
                    return "Chop trees or swing at a build\nto dismantle it.";
                case I.Diamond: return "20 power a field beacon. Mine deep.";
                case I.Froststone: return "Summit crystal. Carry one for warmth.";
                case I.Scales: return "Fish for scales. Craft armor at a bench.";
                case I.ScaleArmor: return "Worn automatically. Cuts heavy hits 44%.";
                case I.Glider: return "Equip before stepping off a high ledge.";
                case I.Pickaxe: return "Mine cave iron and sulfur.";
                case I.Sickle: return "Equip to sow, water and harvest crops.";
                case I.IronAxe: return "Fells a tree in three strikes.";
                case I.SteelAxe: return "Fells a tree in two strikes.";
                case I.Corn: return "Restores 20 hunger.";
                case I.Bean: return "Restores hunger and energy.";
                case I.Squash: return "Restores hunger and thirst.";
                case I.Rod: return vr ? "Hold trigger, flick forward.\nOn bite, grip and circle reel." : "Click to cast by water.\nClick on a bite to reel in.";
                case I.Knife:
                    return "Quick close-range strikes.";
                case I.Spear:
                    return "Keep teeth at a distance.";
                case I.Glass:
                    return "Study movement at long range.";
                case I.Rifle:
                    return "Scoped rifle. Five cartridges.";
                case I.Shotgun:
                    return "Two shells. Best up close.";
                case I.Berry:
                    return "Eat for 2 food. Save four for\na cordial at the workbench.";
                case I.Tonic:
                    return "Restores stamina, warmth and\nthirst.";
                case I.Canteen:
                    return "Carry eight servings of water.";
                case I.Meat:
                    return "Roast at a lit campfire.";
                case I.Dirty:
                    return "Boil at a lit campfire.";
                case I.Steak:
                    return "Eat for 36 food.";
                case I.Water:
                    return "Drink for 52 water.";
                case I.Jerky:
                    return "Eat for 34 food.";
                case I.Wrap:
                    return "Restore 45 health.";
                case I.Splint:
                    return "Restore 90 health.";
                case I.Coat:
                    return "Worn automatically. Insulates\nagainst cold.";
                case I.Vest:
                    return "Worn automatically. Reduces\nheavy hits by 28%.";
                case I.Wood:
                    return "Chop trees or collect logs.\nUse for building and fuel.";
                case I.Rock:
                    return "Collect from loose rocks.\nUse in fires and tools.";
                case I.Fiber:
                    return "Gather from green plants.";
                case I.Stick:
                    return "Collect branches or split\ntimber at a bench.";
                case I.Scrap:
                    return "Look in supply caches.";
                case I.Hide:
                    return "Dress hunted animals.";
                case I.Battery:
                    return "Refill your flashlight.";
                case I.Trap:
                    return "Place from the Build tab.";
                case I.Torch:
                    return "Hold to light your way.";
                case I.Lamp:
                    return "Toggle a beam in the dark.";
                default:
                    return "Keep in your field pack.";
            }
        }
        static int PlanId(int slot) => slot >= (int)B.Trophy-2 ? slot+3 : slot >= (int)B.Stand-1 ? slot+2 : slot >= (int)B.Roof ? slot+1 : slot;
        static string[] plansInfo ={
    "Cook, boil and keep warm.","Aim up to build a ceiling.","U + 12 stone to reinforce.","Shoot through the opening.","Open and close with interact.","Shelter over a fire heals you.",
    "Aim down indoors. Leave top open.","A low barrier.","Store extra supplies.","Craft nearby.","Collect clean water.","Hurts attackers.","A raised lookout with a ladder.","Triggers once on contact.","Reinforced stone base.","Leave a passage open.","A hinged fence section.","Aim at floor, wall or ceiling.","Equip a sickle to sow corn.","Queue ore and timber.","3 x 1.5 m / Rotate to turn.","1.5 x 1.5 m balcony tile.","Fits half a floor edge.","1.5 m hinged gate.","Equip a sickle to sow beans.","Equip a sickle to sow squash.","Lights a field up to 68 m away.","Link two posts with interact.","Aim at wall or ceiling edge.","Trophy mount.","Set in water. Bait with berries.","Bait on land with berries.","Hurts enemies on contact.","Snags and alerts. Pull to reset."};

        I draggedItem, pendingItem;
        int sourceSlot = -1;

        void CancelHotbarEdit()
        {
            draggedItem = pendingItem = I.None;
            sourceSlot = -1;
        }

        // Slot numbers never depend on bag order or how many items are owned.
        // Reassigning an existing shortcut trades places with the destination.
        void AssignSlot(int index, I item)
        {
            var row = settings.hotbar;
            if (index < 0 || index >= row.Length || row[index] == item) return;
            int previous = item == I.None ? -1 : Array.IndexOf(row,item);
            if (previous >= 0) row[previous] = row[index];
            row[index] = item;
            try { Codec.Save(config, settings); }
            catch (System.IO.IOException) { Self.Say("Could not save hotbar to disk"); }
            catch (UnauthorizedAccessException) { Self.Say("Could not save hotbar to disk"); }
        }

        void DrawHotbar(Hunter h, int left, int top, bool editing, I selected = I.None)
        {
            var slots = settings.hotbar;
            int hovered = -1;
            if (editing)
            {
                for (int j=0;j<slots.Length;j++)
                    if (Hover(left+68*j,top,62,62)) hovered = j;
                if (k.number >= 1 && k.number <= slots.Length && selected != I.None && h.bag[selected]>0)
                {
                    AssignSlot(k.number-1,selected);
                    CancelHotbarEdit();
                }
                else if (hovered >= 0 && (k.right || k.del) && draggedItem==I.None)
                {
                    AssignSlot(hovered,I.None);
                    CancelHotbarEdit();
                }
                else if (hovered >= 0 && k.click && pendingItem != I.None && draggedItem==I.None)
                {
                    if(h.bag[pendingItem]>0) AssignSlot(hovered,pendingItem);
                    CancelHotbarEdit();
                }
                else if (hovered >= 0 && k.click && slots[hovered] != I.None)
                {
                    draggedItem = slots[hovered];
                    sourceSlot = hovered;
                }
                if (draggedItem != I.None && (k.attackUp || !k.held))
                {
                    if (hovered >= 0 && (sourceSlot >= 0 || h.bag[draggedItem] > 0))
                    {
                        AssignSlot(hovered,draggedItem);
                        pendingItem = I.None;
                    }
                    else if (sourceSlot < 0 && h.bag[draggedItem] > 0)
                        pendingItem = draggedItem;
                    draggedItem = I.None;
                    sourceSlot = -1;
                }
            }
            for (int j=0;j<slots.Length;j++)
            {
                int x = left + 68*j;
                I item = slots[j];
                bool owned = item != I.None && h.bag[item] > 0;
                bool active = owned && item == h.held;
                bool over = j == hovered;
                int border = over ? Sea : active ? Amber : 0x697b6e;
                Rect(x,top,62,62,border,245);
                Rect(x+2,top+2,58,58,over ? 0x324942 : active ? 0x694329 : Dark,248);
                if (item != I.None)
                {
                    Icon((int)item,x+12,top+9,43,owned ? 255 : 80);
                    if (h.bag[item] != 1)
                    {
                        Rect(x+19,top+41,41,19,Dark,240);
                        Text("x"+h.bag[item],x+40,top+42,16,owned ? Paper : Red,255,true);
                    }
                }
                // Draw the key after the icon on its own opaque badge.
                Rect(x,top,21,21,over ? Sea : active ? Amber : Paper);
                Text((j+1).ToString(),x+10,top,20,Dark,255,true);
            }
            if (editing && draggedItem != I.None && k.held)
            {
                Rect(k.mx-24,k.my-24,48,48,Dark,214);
                Icon((int)draggedItem,k.mx-22,k.my-22,44);
            }
        }
        readonly int[] visiblePlans=new int[Math.Max(Catalog.Plans.Length,Catalog.Recipes.Length)];
        int vrRecipeDrag=-1;
        Page vrRecipePage;
        bool filterReady;
        Page filterPage;
        void Inventory()
        {
            var old = page;
            if(vrRecipePage!=page){vrRecipeDrag=-1;vrRecipePage=page;}
            var h = Self;
            var bag = h.bag;
            var box = MenuPiece(B.Chest)?.box;
            if (page == Page.Cache && box == null)
            {
                page = Page.Pack;
                select = 0;
                return;
            }
            bool bench = S.AtBench(h);
            Panel("Field pack");
            if (page != old)
                return;
            if (vr) {
                if(Button("LOG",360,80,95,42,false,18)){fieldLog=true;page=Page.Map;return;}
                if (Button(settings.left ? "L > R" : "R > L", 472, 80, 105, 42, false, 21)) SwapToolHand();
            } else Text("IN HAND", 510, 95, 17, Ghost);
            Icon((int)h.held, 590, 76, 48);
            Text(Catalog.Name(h.held), 650, 89, 24, Amber);
            Page[] pages = { Page.Pack, Page.Craft, Page.Build, Page.Cache };
            string[] labels = { "BACKPACK", "RECIPES", "BUILD", "CACHE" };
            int n = box == null ? 3 : 4;
            for (int j = 0; j < n; j++)
                if (Button(labels[j], 212 + j * 124, 154, 119, 41, page == pages[j], 17))
                {
                    page = pages[j];
                    select = 0;
                    return;
                }
            bool craft = page == Page.Craft, build = page == Page.Build, cache = page == Page.Cache;
            Text(bench ? "WORKBENCH IN REACH" : "AWAY FROM BENCH", 857, 165, 17, bench ? Sea : Ghost);
            var src = cache ? box : bag;
            int total = craft ? Catalog.Recipes.Length : build ? Catalog.Plans.Length - 3 : src.Slots;
            if(filterPage!=page){filterPage=page;filterReady=false;}
            if(build || craft)
            {
                if(Button(filterReady?"SHOW ALL":"READY ONLY",714,155,131,39,filterReady,17))
                {
                    filterReady=!filterReady;
                    select=0;
                }
                int shown=0;
                for(int j=0;j<total;j++)
                    if(!filterReady || (build ? S.creative || bag.Pay(S.BuildCost((B)PlanId(j),h.p),false) :
                        bench && (S.creative || S.day>=Catalog.Unlock(Catalog.Recipes[j].item)) && bag.CanCraft(Catalog.Recipes[j]))) visiblePlans[shown++]=j;
                total=shown;
            }
            if (total > 0)
                select = (select + total + (k.wheel < 0 ? 1 : k.wheel > 0 ? -1 : 0)) % total;
            else
                select = 0;
            Text(build ? "BLUEPRINTS" : craft ? "RECIPES" : cache ? "CACHE CONTENTS" : bag.unlimited ? "CREATIVE" : bag.Slots + " / 24 SLOTS", 212, 213, 17, Paper);
            int perPage = build ? 25 : 24;
            Text(total > perPage && (craft||build) ? "Green = ready" : total > perPage ? "" : build || craft ? "Green = ready" : "Stacks of 99", total>perPage ? 333:516, 213, 16, Ghost);
            int start = select / perPage * perPage;
            if(total>perPage)
            {
                int count=(total+perPage-1)/perPage;
                Text((start/perPage+1)+" / "+count,546,212,16,Paper,255,true);
                if(Button("<",468,204,45,33,false,18)) {select=(start+perPage*(count-1))%(count*perPage);return;}
                if(Button(">",601,204,45,33,false,18)) {select=(start+perPage)%(count*perPage);return;}
            }
            I pointed = I.None;
            int cols = build ? 5 : 6;
            int cell = build ? 58 : 73;
            for (int i = start; i < start + perPage; i++)
            {
                int x = 212 + i % cols * (build ? 92 : 78), y = 243 + (i - start) / cols * (cell + 5);
                bool hover = Hover(x, y, build ? 87 : 73, cell) && i < total;
                if (hover && k.click)
                    select = i;
                bool active = select == i && i < total;
                Rect(x, y, build ? 87 : 73, cell, active ? Amber : hover ? Sea : 0x42544a);
                Rect(x + 2, y + 2, build ? 83 : 69, cell-4, active ? 0x553f29 : hover ? 0x35483c : 0x1c2a25);
                if (i >= total)
                    continue;
                int id=build||craft?visiblePlans[i]:i;
                var it = craft ? Catalog.Recipes[id].item : build ? I.None : src.At(i);
                if(vr && hover && k.click && (craft || build || cache))
                    vrRecipeDrag=craft||build?id:(int)it;
                if (page == Page.Pack && hover)
                {
                    pointed = it;
                    if (k.click)
                    {
                        pendingItem = I.None;
                        draggedItem = it;
                        sourceSlot = -1;
                    }
                }
                if(hover || active)
                {
                    string caption=build ? Catalog.Plans[PlanId(id)].name : Catalog.Name(it);
                    if(hover) Text(caption,862,210,19,Amber,255,true);
                }
                Icon(build ? 200 + PlanId(id) : (int)it, x + (build ? 27 : craft ? 15 : 9), y + 3, build ? 32 : craft ? 43 : 54);
                if (build || craft)
                {
                    string tag=build ? Catalog.Plans[PlanId(id)].name : Catalog.Name(it);
                    int font=Math.Min(16,(build?165:137)/tag.Length);
                    Text(tag,x+(build?43:36),y+cell-23,font,active?Amber:Paper,255,true);
                    var cost = build ? S.BuildCost((B)PlanId(id), h.p) : Catalog.Recipes[id].cost;
                    if (build ? S.creative || bag.Pay(cost,false) : bench && (S.creative || S.day>=Catalog.Unlock(it)) && bag.CanCraft(Catalog.Recipes[id]))
                        Rect(x + 8, y + cell - 5, build ? 71 : 57, 3, 0xaad37e);
                }
                else
                {
                    if (!cache && it == h.held)
                    {
                        Rect(x + 4, y + 4, 17, 17, Amber);
                        Text("E", x + 8, y + 3, 17, Dark);
                    }
                    int shortcut = cache ? -1 : Array.IndexOf(settings.hotbar,it);
                    if (shortcut >= 0)
                    {
                        Rect(x+3,y+51,19,19,Paper);
                        Text((shortcut+1).ToString(),x+12,y+51,18,Dark,255,true);
                    }
                    Rect(x + 44, y + 51, 26, 19, Dark, 236);
                    Text(src.StackCount(i).ToString(), x + 57, y + 51, 18, Paper, 255, true);
                }
            }
            Rect(699, 240, 365, 306, 0x1c2925);
            if (total == 0)
            {
                if (page == Page.Pack) DrawHotbar(h,212,573,true);
                if(craft || build)
                {
                    Text("Nothing ready",722,264,25);
                    Text(craft && !bench?"Stand beside a workbench.":"Check your materials and space.",722,316,18,Amber);
                    if(Button("SHOW ALL",718,390,290,44,true))filterReady=false;
                    return;
                }
                Text("Empty", 722, 264, 26);
                Text(cache ? "Pick a Backpack item to store." : "Collect supplies in the woods.", 722, 328, 20, Ghost);
                return;
            }
            int choice=build||craft?visiblePlans[select]:select;
            I item = craft ? Catalog.Recipes[choice].item : build ? I.None : src.At(select);
            string name = craft ? Catalog.Recipes[choice].Label : build ? Catalog.Plans[PlanId(choice)].name : Catalog.Name(item);
            Icon(build ? 200 + PlanId(choice) : (int)item, 715, 250, 64);
            Text(name,793,262,Math.Min(24,400/name.Length),Paper);
            Text(build ? "BLUEPRINT" : craft ? bag[item] + " IN PACK" : cache ? src[item] + " IN CACHE" : src[item] + " IN PACK", 793, 292, 16, Sea);
            Rect(721, 324, 320, 1, 0x485a50);
            if (craft || build)
            {
                int[] price = craft ? Catalog.Recipes[choice].cost : S.BuildCost((B)PlanId(choice), h.p);
                Text("MATERIAL", 724, 335, 16, Ghost);
                Text("HAVE / NEED", 939, 335, 16, Ghost);
                for (int j = 0; j < price.Length; j += 2)
                {
                    var req = (I)price[j];
                    int y = 358 + j * 15;
                    Icon((int)req, 718, y - 2, 31);
                    Text(Catalog.Name(req), 759, y + 3, 19);
                    Text(bag[req] + " / " + price[j + 1], 947, y + 3, 19, bag[req] >= price[j + 1] ? Sea : Red);
                }
                bool locked=craft && !S.creative && S.day<Catalog.Unlock(item);
                bool ready = build ? S.creative || bag.Pay(price,false) : !locked && bag.CanCraft(Catalog.Recipes[choice]);
                Text(build ? plansInfo[PlanId(choice)] : NotesFor(item).Split('\n')[0], 721, 510, 17, Amber);
                if (locked)
                {
                    Text("Available on day "+Catalog.Unlock(item)+" / Find Cinder Forge in the field log.",212,571,19,Amber);
                    Text("Forge lockwork there or trade a trophy at the black market.",212,600,18,Ghost);
                }
                else if (craft && !bench)
                {
                    Text("Build a workbench, then stand beside it.", 212, 569, 19, Amber);
                    Text("You can browse every recipe here.", 212, 600, 18, Ghost);
                    if (Button("SHOW WORKBENCH", 699, 564, 365, 55, true) || k.accept)
                    {
                        page = Page.Build;
                        select = (int)B.Bench - 1; // Roof is omitted from the grid.
                    }
                }
                else
                {
                    bool full=craft && !ready && bag.Pay(price,false);
                    Text(ready ? (build ? (vr ? "Point and grip to set. Off grip turns." : "Left click places. R rotates.") : "Crafted items go to your backpack.") : full ? "Free a backpack slot for the result." : "Collect the missing materials in red.", 212, 570, 19, ready ? Sea : Red);
                    Text(build ? "Aim down for precise railing placement." : Catalog.Gun(item) ? "Lockwork / Cinder Forge or black market." : "Open Backpack to equip your gear.", 212, 601, 18, Ghost);
                    if ((Button(ready ? build ? "PLACE " + name.ToUpperInvariant() : "CRAFT " + name.ToUpperInvariant() : full ? "PACK FULL" : "NEED MATERIALS", 699, 564, 365, 55, ready, name.Length>18?16:20) || k.accept || vr && k.attackUp && vrRecipeDrag==choice && Hover(699,564,365,55)) && ready)
                    {
                        if (craft)
                            Send(Act.Craft, choice);
                        else
                        {
                            plan = PlanId(choice);
                            page = Page.Play;
                        }
                    }
                }
            }
            else
            {
                Text(NotesFor(item), 721, 344, 19);
                bool usable = Catalog.Tool(item) || Catalog.Food(item) || item==I.Salve || item==I.Elixir || item==I.Nightfish || item == I.Wrap || item == I.Battery || item == I.Splint;
                if (!cache && Catalog.TrophyItem(item))
                {
                    int species=(int)K.Hollow+(int)item-(int)I.HollowTrophy;
                    bool ready=S.creative || bag[item]>0 && bag[I.Soul]>0 && bag[I.Hardwood]>0;
                    Text("1 trophy + 1 soul + 1 hardwood",718,405,17,ready?Sea:Red);
                    if(Button(ready?"PLACE TROPHY":"NEED MATERIALS",718,430,327,48,ready,19) && ready)
                    {
                        trophySpecies=(K)species;plan=(int)B.Trophy;page=Page.Play;
                    }
                }
                else if (cache || usable)
                {
                    if (Button(cache ? "TAKE ONE" : Catalog.Tool(item) ? "EQUIP" : "USE ONE", 718, 430, 327, 48, true) || k.accept)
                    {
                        Send(cache ? Act.Withdraw : Act.Equip, (int)item);
                        if (!cache && Catalog.Tool(item))
                            page = Page.Play;
                    }
                }
                else
                    Text(item == I.ScaleArmor || item == I.Vest || item == I.Coat ? "EQUIPPED" : "MATERIAL / SUPPLY", 722, 439, 18, Sea);
                if (!cache)
                {
                    if (Button("DROP", 718, 490, 124, 40, false, 18) || k.drop)
                        Send(Act.Drop, (int)item);
                    if(box!=null)
                    {
                        if(Button("STORE 1",850,490,93,40,false,16))Send(Act.Deposit,(int)item);
                        if(Button("STACK",949,490,96,40,false,16) ||
                            vr && k.attackUp && draggedItem==item && Hover(850,490,195,40))
                            Send(Act.StoreStack,(int)item);
                    }
                }
                if (cache)
                {
                    Text("Open Backpack to deposit supplies.",212,572,19,Ghost);
                    if(Button("TAKE STACK",718,490,327,40,false,18) || vr && k.attackUp && vrRecipeDrag==(int)item && Hover(718,490,327,40))Send(Act.TakeStack,(int)item);
                }
                if (Button("BUILD FIRE", 699, 565, 173, 49, false, 18))
                {
                    page = Page.Build;
                    select = 0;
                }
                if (Button("WORKBENCH", 884, 565, 180, 49, false, 18))
                {
                    page = Page.Build;
                    select = (int)B.Bench - 1; // Roof is omitted from the grid.
                }
            }
            if(vr && vrRecipeDrag>=0)
            {
                if(k.held && (craft||build||cache))Icon(build?200+PlanId(vrRecipeDrag):craft?(int)Catalog.Recipes[vrRecipeDrag].item:vrRecipeDrag,k.mx-26,k.my-26,52);
                if(!k.held)vrRecipeDrag=-1;
            }
            if (h.notice > 0 && h.message.Length < 51)
                Text(h.message, 212, 637, 17, Amber);
            if (page == Page.Pack)
            {
                DrawHotbar(h,212,573,true,pointed == I.None ? item : pointed);
                Text(pendingItem != I.None ? "Choose a slot for " + Catalog.Name(pendingItem) :
                     vr ? "Grab items and drag to a slot" :
                     "HOTBAR   Drag or press 1-6   /   Right-click to clear",212,551,17,pendingItem != I.None ? Sea : Ghost);
            }
        }
    }
}

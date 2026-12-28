using System;
using static Ridge.M;
namespace Ridge
{
    public partial class Game
    {
        void Icon(int id, float x, float y, float size, int alpha = 255)
        {
            Quad(x, y, size, size, 616 + (id % 8) * 48, 80 + (id / 8) * 48, 48, 48, 0xffffff, alpha);
        }
        static string NotesFor(I i)
        {
            switch (i)
            {
                case I.Bow:
                    return "Hold to draw, release to shoot.\nNeeds arrows.";
                case I.Arrow:
                    return "Ammunition for your longbow.";
                case I.Axe:
                    return "Three good strikes fell a tree.";
                case I.Knife:
                    return "Quick close-range strikes.";
                case I.Spear:
                    return "Keep teeth at a distance.";
                case I.Maul:
                    return "Slow swing, heavy impact.";
                case I.Saber:
                    return "Fast cuts through thick hide.";
                case I.Glass:
                    return "Study movement at long range.";
                case I.Rifle:
                    return "Scoped rifle. Five cartridges.";
                case I.Shotgun:
                    return "Two shells. Best up close.";
                case I.Berry:
                    return "Eat for 4 food. Save four for\na cordial at the workbench.";
                case I.Tonic:
                    return "Restores stamina, warmth and\nthirst.";
                case I.Canteen:
                    return "Carry eight servings of water.";
                case I.Meat:
                    return "Roast at a lit campfire.";
                case I.Dirty:
                    return "Boil at a lit campfire.";
                case I.Steak:
                    return "Eat for 51 food.";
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
        static int PlanId(int slot) => slot >= (int)B.Roof ? slot + 1 : slot;
        static string[] plansInfo ={
    "Cook, boil and keep warm.","Aim up to build a ceiling.","Blocks attacks.","Shoot through the opening.","Open and close with interact.","Shelter over a fire heals you.",
    "Leave the ramp top open.","A low barrier.","Store extra supplies.","Unlocks every recipe nearby.","Collect clean water.","Hurts attackers.","A raised lookout with a ladder.","Triggers once on contact.","Reinforced stone base.","Leave a passage open."};

        void Inventory()
        {
            var old = page;
            var h = Self;
            var bag = h.bag;
            var box = S.Look(h, session.Land).piece?.box;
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
            Text("IN HAND", 510, 95, 17, Ghost);
            Icon((int)h.held, 590, 76, 48);
            Text(Catalog.Name(h.held), 650, 89, 24, Amber);
            Page[] pages = { Page.Pack, Page.Craft, Page.Build, Page.Cache };
            string[] labels = { "BACKPACK", "RECIPES", "BUILD", "CACHE" };
            int n = box == null ? 3 : 4;
            for (int j = 0; j < n; j++)
                if (Button(labels[j], 212 + j * 147, 154, 140, 41, page == pages[j], 19))
                {
                    page = pages[j];
                    select = 0;
                    return;
                }
            bool craft = page == Page.Craft, build = page == Page.Build, cache = page == Page.Cache;
            Text(bench ? "WORKBENCH IN REACH" : "AWAY FROM BENCH", 857, 165, 17, bench ? Sea : Ghost);
            var src = cache ? box : bag;
            int total = craft ? Catalog.Recipes.Length : build ? Catalog.Plans.Length - 1 : src.Slots;
            if (total > 0)
                select = (select + total + (k.wheel < 0 ? 1 : k.wheel > 0 ? -1 : 0)) % total;
            else
                select = 0;
            Text(build ? "SELECT A BLUEPRINT" : craft ? "SELECT A RECIPE" : cache ? "CACHE CONTENTS" : bag.Slots + " / 24 SLOTS", 212, 213, 17, Paper);
            Text(build || craft ? "Green = ready" : "Numbers show quantity", 516, 213, 16, Ghost);
            int cols = 6;
            for (int i = 0; i < 24; i++)
            {
                int x = 212 + i % cols * 78, y = 243 + i / cols * 78;
                bool hover = Hover(x, y, 73, 73) && i < total;
                if (hover && k.click)
                    select = i;
                bool active = select == i && i < total;
                Rect(x, y, 73, 73, active ? Amber : hover ? Sea : 0x42544a);
                Rect(x + 2, y + 2, 69, 69, active ? 0x553f29 : hover ? 0x35483c : 0x1c2a25);
                if (i >= total)
                    continue;
                var it = craft ? Catalog.Recipes[i].item : build ? I.None : src.At(i);
                Icon(build ? 40 + PlanId(i) : (int)it, x + 9, y + 6, 54);
                if (build || craft)
                {
                    var cost = build ? S.BuildCost((B)PlanId(i), h.p) : Catalog.Recipes[i].cost;
                    if ((build || bench) && bag.Pay(cost, false))
                        Rect(x + 8, y + 65, 57, 3, 0xaad37e);
                }
                else
                {
                    if (!cache && it == h.held)
                    {
                        Rect(x + 4, y + 4, 17, 17, Amber);
                        Text("E", x + 8, y + 3, 17, Dark);
                    }
                    Rect(x + 44, y + 51, 26, 19, Dark, 236);
                    Text(src[it].ToString(), x + 57, y + 51, 18, Paper, 255, true);
                }
            }
            Rect(699, 240, 365, 306, 0x1c2925);
            if (total == 0)
            {
                Text("Empty", 722, 264, 26);
                Text(cache ? "Pick a Backpack item to store." : "Collect supplies in the woods.", 722, 328, 20, Ghost);
                return;
            }
            I item = craft ? Catalog.Recipes[select].item : build ? I.None : src.At(select);
            string name = craft ? Catalog.Recipes[select].Label : build ? Catalog.Plans[PlanId(select)].name : Catalog.Name(item);
            Icon(build ? 40 + PlanId(select) : (int)item, 715, 250, 64);
            Text(name, 793, 262, 25, Paper);
            Text(build ? "BLUEPRINT" : craft ? bag[item] + " IN PACK" : cache ? src[item] + " IN CACHE" : src[item] + " IN PACK", 793, 292, 16, Sea);
            Rect(721, 324, 320, 1, 0x485a50);
            if (craft || build)
            {
                int[] price = craft ? Catalog.Recipes[select].cost : S.BuildCost((B)PlanId(select), h.p);
                Text("MATERIAL", 724, 335, 16, Ghost);
                Text("HAVE / NEED", 939, 335, 16, Ghost);
                for (int j = 0; j < price.Length; j += 2)
                {
                    var req = (I)price[j];
                    int y = 359 + j * 17;
                    Icon((int)req, 718, y - 2, 31);
                    Text(Catalog.Name(req), 759, y + 3, 19);
                    Text(bag[req] + " / " + price[j + 1], 947, y + 3, 19, bag[req] >= price[j + 1] ? Sea : Red);
                }
                bool ready = bag.Pay(price, false);
                Text(build ? plansInfo[PlanId(select)] : NotesFor(item).Split('\n')[0], 721, 510, 17, Amber);
                if (craft && !bench)
                {
                    Text("Build a workbench, then stand beside it.", 212, 569, 19, Amber);
                    Text("You can browse every recipe here.", 212, 600, 18, Ghost);
                    if (Button("SHOW WORKBENCH", 699, 564, 365, 55, true) || k.accept)
                    {
                        page = Page.Build;
                        select = (int)B.Bench;
                    }
                }
                else
                {
                    Text(ready ? (build ? (vr ? "Grip and lower to place. A rotates." : "Left click places. R rotates.") : "Crafted items go to your backpack.") : "Collect the missing materials in red.", 212, 570, 19, ready ? Sea : Red);
                    Text(build ? "Start with a fire and a workbench." : "Open Backpack to equip your gear.", 212, 601, 18, Ghost);
                    if ((Button(ready ? build ? "PLACE " + name.ToUpperInvariant() : "CRAFT " + name.ToUpperInvariant() : "NEED MATERIALS", 699, 564, 365, 55, ready, 20) || k.accept) && ready)
                    {
                        if (craft)
                            Send(Act.Craft, select);
                        else
                        {
                            plan = PlanId(select);
                            page = Page.Play;
                        }
                    }
                }
            }
            else
            {
                Text(NotesFor(item), 721, 344, 19);
                bool usable = Catalog.Tool(item) || Catalog.Food(item) || item == I.Wrap || item == I.Battery || item == I.Splint;
                if (cache || usable)
                {
                    if (Button(cache ? "TAKE ONE" : Catalog.Tool(item) ? "EQUIP" : "USE ONE", 718, 430, 327, 48, true) || k.accept)
                    {
                        Send(cache ? Act.Withdraw : Act.Equip, (int)item);
                        if (!cache && Catalog.Tool(item))
                            page = Page.Play;
                    }
                }
                else
                    Text(item == I.Vest || item == I.Coat ? "EQUIPPED" : "MATERIAL / SUPPLY", 722, 439, 18, Sea);
                if (!cache)
                {
                    if (Button("DROP", 718, 490, 124, 40, false, 18) || k.drop)
                        Send(Act.Drop, (int)item);
                    if (box != null && Button("STORE ONE", 851, 490, 194, 40, false, 18))
                        Send(Act.Deposit, (int)item);
                }
                Text(cache ? "Take supplies, or open Backpack to deposit." : "E marks the item in your hands.", 212, 572, 19, Ghost);
                if (Button("BUILD FIRE", 699, 565, 173, 49, false, 18))
                {
                    page = Page.Build;
                    select = 0;
                }
                if (Button("WORKBENCH", 884, 565, 180, 49, false, 18))
                {
                    page = Page.Build;
                    select = (int)B.Bench;
                }
            }
            if (h.notice > 0 && h.message.Length < 51)
                Text(h.message, 212, 637, 17, Amber);
        }
    }
}

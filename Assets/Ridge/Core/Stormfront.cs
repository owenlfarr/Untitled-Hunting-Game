using System;
using System.Numerics;
using static System.MathF;
using static Ridge.M;

namespace Ridge
{
    public partial class Simulation
    {
        // New species have a guaranteed introduction and then enter the random pool.
        static K ExtraEncounter(int day, bool first, float roll, K fallback)
        {
            if (first)
            {
                if (day == 3) return K.Raker;
                if (day == 5) return K.Bellwether;
                if (day == 7) return K.Widow;
                if (day == 9) return K.Warden;
                if (day == 12) return K.Tempest;
                if (day <= 12) return fallback;
            }
            if (day >= 12 && roll < .12f) return K.Tempest;
            if (day >= 9 && roll >= .12f && roll < .25f) return K.Warden;
            if (day >= 7 && roll >= .25f && roll < .36f) return K.Widow;
            if (day >= 5 && roll >= .36f && roll < .46f) return K.Bellwether;
            if (day >= 3 && roll >= .46f && roll < .59f) return K.Raker;
            return fallback;
        }
        bool Cover(Vector3 p)
        {
            if (land.Below(p)) return true;
            foreach (var b in s.structures)
                if ((b.Slab || b.kind == B.Stand) && b.Covers(p) && b.Top(p) > p.Y + 1.6f && b.Top(p) < p.Y + 9) return true;
            foreach (var spot in land.Near(p, 4))
                if (spot.Hut && D(spot.pos,p) < 2.5f) return true;
            return false;
        }

        void Hazard(float dt)
        {
            if (s.Weather != Sky.Quake && s.Weather != Sky.Hurricane && s.Weather != Sky.Hail) return;
            if ((s.aftershock -= dt)>0) return;
            bool quake = s.Weather==Sky.Quake, hail = s.Weather==Sky.Hail;
            s.aftershock = quake ? 3.6f : hail ? 2.6f : 6.8f;
            foreach (var h in s.players)
            {
                if (!h.Alive || !h.online) continue;
                bool safe = Cover(h.p);
                if (quake)
                {
                    s.Sound(Sfx.fracture,h.p+Dir(s.wind)*5);
                    if (land.Below(h.p)) h.Hurt(8,"Rockfall",false);
                }
                else if (!safe && hail) h.Hurt(h.bag[I.Coat]>0 ? 1 : 4,"Hail",false);
                else if (!safe) s.Sound(Sfx.thunder,h.p+Dir(s.wind)*8);
            }
            if (!hail)
                foreach (var b in s.structures)
                {
                    if (b.site != 0 || b.kind==B.Footing || b.kind==B.Chest) continue;
                    if (quake && (b.Solid || b.Slab)) b.hp -= b.level > 0 ? 2 : 7;
                    else if (!quake && (b.kind==B.Fence || b.kind==B.Gate || b.kind==B.Wall)) b.hp-=4;
                }
        }

        void NewThreat(Beast a, Hunter target, float d, float dt, ref float goal, ref float velocity, ref bool rage)
        {
            rage = true;
            switch(a.kind)
            {
                case K.Raker:
                    // A low, audible wind-up commits the beast to a straight leap.
                    if (a.leap>0) { goal=Angle(a.aim-a.p); velocity=12; }
                    else if (a.windup>0)
                    {
                        velocity=0;
                        if ((a.windup-=dt)<=0) { a.leap=.64f; a.recovery=4; a.gait=0; }
                    }
                    else if (a.recovery<=0 && d>3 && d<8 && Visible(a.p+Up,target.Eye))
                    {
                        a.aim=target.p+Safe(target.p-a.p)*1.4f;
                        a.windup=.51f; s.Sound(Sfx.hiss,a.p);
                    }
                    else { velocity=6.7f; if(d>4)goal+=Sin(a.age*2.4f)*.9f; }
                    break;
                case K.Bellwether:
                    // An alarm wakes other hunters and drains stamina unless line of sight is broken.
                    velocity = d>13 ? 4.5f : d<6 ? -2.1f : .65f;
                    if (a.recovery<=0 && d<17)
                    {
                        if(a.windup<=0){a.windup=1.28f;s.Sound(Sfx.chime,a.p);}
                        velocity=0;
                        if ((a.windup-=dt)<=0)
                        {
                            a.recovery=7.4f; s.Sound(Sfx.scream,a.p);
                            foreach(var h in s.players)
                                if(h.online && h.Alive && D(a.p,h.p)<17 && Visible(a.p+Up*1.5f,h.Eye))
                                {
                                    h.energy=Max(0,h.energy-50); h.noise=8;
                                    h.Hurt(13,"Bellwether",false); h.Say("Ringing ears / Break line of sight");
                                }
                            foreach(var b in s.animals) if(b.Monster && b!=a && D(a.p,b.p)<40)b.alert=10;
                        }
                    }
                    break;
                case K.Widow:
                    velocity=d>12 ? 5.2f : d<4 ? 4 : 2.7f;
                    if(d>=4 && d<=12) goal+=1.34f;
                    if(a.windup>0)
                    {
                        velocity=0;
                        if((a.windup-=dt)<=0)
                        {
                            a.recovery=5.2f;
                            if(D(target.p,a.aim)<1.7f && Visible(a.p+Up,target.Eye))
                            {
                                target.web=3.1f; target.Say("Snared / Cut free with a blade");
                                target.Hurt(14,"Widow",false); s.Sound(Sfx.rustle,target.p);
                            }
                        }
                    }
                    else if (a.recovery<=0 && d<12 && Visible(a.p+Up,target.Eye))
                    {
                        a.aim=target.p; a.windup=.94f;s.Sound(Sfx.hiss,a.p);
                    }
                    break;
                case K.Warden:
                    // Follow the shortest route to a barricade between the target and the brute.
                    velocity=3.6f;
                    Piece barrier=null;
                    float best=12;
                    foreach(var b in s.structures)
                    {
                        float dist=D(a.p,b.p);
                        if(b.site!=0 || !b.Solid || b.open || dist>best || Abs(b.p.Y-a.p.Y)>2 ||
                            D(target.p,b.p)>d+1.25f)continue;
                        best=dist;barrier=b;
                    }
                    if(barrier!=null)
                    {
                        goal=Angle(barrier.p-a.p);
                        if(best<2.2f)
                        {
                            velocity=0; rage=false;
                            if(a.recovery<=0)
                            {
                                if(a.windup<=0){a.windup=1.14f;s.Sound(Sfx.creak,barrier.p);}
                                if((a.windup-=dt)<=0)
                                {
                                    a.recovery=1.3f;barrier.hp-=98+s.day*2;
                                    s.Sound(Sfx.fracture,barrier.p);
                                    if(barrier.kind==B.Spikes)Damage(a,38);
                                }
                            }
                        }
                    }
                    else a.windup=0;
                    break;
                case K.Tempest:
                    a.air=3.4f+.74f*Sin(a.age*2.1f);
                    velocity=5; goal+=d<13?1.42f:.32f;
                    if(a.windup>0)
                    {
                        if((a.windup-=dt)<=0)
                        {
                            s.Sound(Sfx.thunder,a.aim); s.lightning=.16f; a.recovery=5.4f;
                            foreach(var h in s.players)
                                if(h.Alive && h.online && D(h.p,a.aim)<2.6f && !Cover(h.p))h.Hurt(46,"Tempest",false);
                            foreach(var b in s.structures)
                                if(b.site==0 && b.Slab && D(b.p,a.aim)<2.4f)b.hp-=42;
                        }
                    }
                    else if(a.recovery<=0 && d<23)
                    {
                        a.aim=target.p; a.windup=1.58f;
                        s.Sound(Sfx.wings,a.p);target.Say("Lightning / Move or take cover",1.5f);
                    }
                    break;
            }
        }
    }
}

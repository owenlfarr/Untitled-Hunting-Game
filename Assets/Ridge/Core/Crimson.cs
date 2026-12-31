using System.Linq;
using System.Numerics;
using static System.MathF;
using static Ridge.M;

namespace Ridge
{
    public partial class Simulation
    {
        void CrimsonClock(float dt)
        {
            bool Crossed(int t) => s.clock>=t && s.clock-dt<t;
            if (Crossed(18) || Crossed(224) || Crossed(328) || Crossed(360))
                foreach (var h in s.players)
                    if (h.online) h.Say(s.Night ? "Blood Moon   /   Stay out of the open" :
                        s.clock<100 ? "Red sunrise   /   Blood Moon tonight" : "Blood Moon in " + (int)(360-s.clock) + " seconds   /   Brace the walls",6);
            if (!s.Night || s.clock>=s.NightEnd) return;
            s.silence=1;
            if (s.lightning < -24 && R()<dt*.047f)
            {
                s.lightning=.21f;
                s.Sound(Sfx.thunder,s.players[0].p+Dir(s.wind)*25);
            }
            // One attempt per second, never rolled again after death or reconnect.
            if (s.kingNight==s.day || s.clock<405+Hash(s.day,9,s.seed)%65 ||
                !Crossed((int)s.clock) || s.animals.Any(a=>a.kind==K.HollowKing)) return;
            var party=s.players.Where(h=>h.online && h.Alive && !land.Below(h.p)).ToArray();
            if (party.Length==0) return;
            var hunter=party[Hash(s.seed,s.day,1)%party.Length];
            for (int n=0;n<24;n++)
            {
                var p=land.Ground(hunter.p+Dir(hunter.yaw+Turn*R())*(32+R()*13));
                if (p.Y<.14f || !Clear(p) || party.Any(h=>D(h.p,p)<28)) continue;
                var king=AddAnimal(K.HollowKing,p,Angle(hunter.p-p));
                s.kingNight=s.day;
                king.aim=hunter.p;
                king.think=6;
                king.alert=9;
                s.Sound(Sfx.roar,p,voiceKind:K.HollowKing);
                s.Sound(Sfx.fracture,p);
                break;
            }
        }
        void KingHunt(Beast a,Hunter prey,float d,float dt,ref float goal,ref float velocity,ref bool rage)
        {
            // Only reacquire by sight or sound. Remember the last contact, then fan out.
            if (a.recovery<=0)
            {
                a.recovery=.22f;
                bool heard=prey.noise>0 && d<12+prey.noise*6;
                bool sight=d<(prey.light ? 56 : prey.lift>.26f ? 16 : 36) && Visible(a.p+Up*2.4f,prey.Eye);
                if (heard || sight) { a.aim=prey.p; a.alert=6.5f; }
                else if (a.alert<=0 && D(a.p,a.aim)<2)
                    a.aim=a.p+Dir(a.yaw+1.3f+R()*3.6f)*(5+R()*11);
            }
            float gap=D(a.p,a.aim);
            goal=Angle(a.aim-a.p);
            if (a.think<=0)
            {
                s.Sound(Sfx.roar,a.p,voiceKind:a.kind);
                s.Sound(a.alert>0 ? Sfx.scream : Sfx.breath,a.p);
                a.think=7+R()*10;
            }
            bool watch=a.age<3 || gap>14 && a.age%19<2.8f;
            rage=!watch && a.alert>0 && (gap<14 || a.age%19>8);
            if (rage && gap>3 && gap<7 && a.urge<=a.age)
            {
                a.leap=.64f;
                a.urge=a.age+5;
                s.Sound(Sfx.scream,a.p,voiceKind:a.kind);
            }
            if (!rage && gap>8) goal+=.66f*Sin(a.age*.8f);
            velocity=watch ? 0 : rage ? a.leap>0 ? 13 : 9.6f : a.alert>0 ? 3.6f : 1.65f;
            a.speed=Mix(a.speed,rage ? 1 : 0,Min(1,dt*5));
        }
    }
}

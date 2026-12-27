using UnityEngine;
using C=Sillyeok.NightCatalog;

namespace Sillyeok
{
    // Cosmetic only. Each row follows the four actors in NightCatalog.Stage,
    // not the ordinal of the current street or boss fight.
    internal enum MaterialHit { Felt, Steel, Water, Ice, Electric, Fire, Ticket, Wind, Count, None=-1 }

    // The same surface determines the pitch under a heavy hit and how the
    // object flexes after impact. One time unit is a 20 Hz simulation tick.
    internal readonly struct RivalResponse
    {
        public readonly float Pitch,Lift;
        readonly float torque,frequency,drag;

        RivalResponse(float pitch,float lift,float torque,float frequency,float drag)
        {
            Pitch=pitch;
            Lift=lift;
            this.torque=torque;
            this.frequency=frequency;
            this.drag=drag;
        }

        public float Twist(float motion)
        {
            if(motion<=0 || motion>=6) return 0;
            float ring=Mathf.Sin(frequency*motion)*Mathf.Exp(-drag*motion);
            return torque*ring*(1-Mathf.SmoothStep(0,1,Mathf.Clamp01((motion-4)*.5f)));
        }

        // Same order as the floor sounds. Three quick opponents, then
        // the eight MaterialHit values. A heavy cabinet barely lifts.
        public static readonly RivalResponse[] Profiles={
            new RivalResponse(68,.91f, 9,1.95f,.54f), // Capsule drum
            new RivalResponse(58,.80f, 7,2.65f,.49f), // Speaker
            new RivalResponse(64,1.32f,13,1.28f,.34f), // Plush tiger
            new RivalResponse(79,1.24f,12,1.36f,.33f), // Felt
            new RivalResponse(61,.72f, 7,2.72f,.66f), // Steel
            new RivalResponse(76,1.06f,10,1.62f,.42f), // Water
            new RivalResponse(80,.92f, 6,2.95f,.54f), // Ice
            new RivalResponse(73,.95f, 9,2.55f,.51f), // Electric
            new RivalResponse(57,1.11f, 8,1.89f,.55f), // Fire
            new RivalResponse(83,1.21f,11,2.03f,.41f), // Ticket
            new RivalResponse(72,1.27f,10,1.12f,.32f) // Wind
        };
    }

    internal static class RivalImpact
    {
        public const int First=9; // Four crew, three quick rivals, two kinds of healing.
        const MaterialHit F=MaterialHit.Felt, S=MaterialHit.Steel, W=MaterialHit.Water, I=MaterialHit.Ice,
            E=MaterialHit.Electric, B=MaterialHit.Fire, T=MaterialHit.Ticket, G=MaterialHit.Wind;
        public static readonly MaterialHit[] Actors={
            S,E,S,F,   F,E,S,T,   F,F,S,S,   F,G,S,G,   S,F,E,E,  // Prize alley to pinball
            W,W,G,W,   E,W,E,E,   B,G,S,S,   I,I,I,I,   W,I,W,W,  // Pool to speedway
            B,W,S,B,   F,W,E,S,   T,T,T,T,   I,S,S,T,   G,F,G,B,  // Snacks to kitchen
            G,I,I,I,   B,G,F,S,   F,S,E,T,   S,E,I,S,   I,E,I,I,  // Mirrors to lab
            G,T,T,G,   B,W,B,B,   E,E,T,E,   G,T,E,E,   F,S,F,G,  // Parade to balloons
            T,S,F,S,   T,W,G,W,   S,E,F,E,   S,S,G,G,   T,F,G,G   // Bus to plane
        };
        public static readonly int[] Paint={0xc71f66,0x366090,0x035dee,0x6036dd,0x4916bd,0xf22526,0xa72a32,0x008270};
        public static readonly int[] Light={0xff99b4,0xffbd3d,0x38ecff,0xacf6ff,0xfff02e,0xffb81e,0xffde36,0x53ffba};
        public static readonly string[] Noise={"퐁!","쾅!","촤악!","쨍!","파직!","펑!","탁!","휙!"};

        public static MaterialHit Agent(int art) => (uint)art<Actors.Length?Actors[art]:MaterialHit.None;

        public static MaterialHit Material(int art,int source)
        {
            if(NightScratch.Is(source)) return T;
            switch(source) {
                case C.Spark: case C.Pop: return B;
                case C.Zap: return E;
                case C.Fare: return T;
                case C.Frost: return I;
                case C.Launch: return G;
                default: return Agent(art);
            }
        }
    }

    public sealed partial class FestivalGame
    {
        // The live queue may have moved on to another actor. Use the exact
        // unit recorded with the hit, even for a replay or a self hit.
        MaterialHit NightMaterial(HitBeat beat,int? recordedActor=null)
        {
            var h=beat.Hit;
            if(!OnNight || h==null || h.From>=0 || h.Cause==Technique.Overtime) return MaterialHit.None;
            int art=Trip.Enemy;
            if(Street) {
                var trail=Trip.Pack.Trail;
                // Photo indices can refer to contacts the room has discarded.
                int by=recordedActor??((uint)beat.Index<trail.Count?trail[beat.Index].By:-1);
                art=(uint)by<Trip.Units?Trip.UnitArt(by):-1;
            }
            return RivalImpact.Material(art,h.Source-1);
        }

        static bool IsFareOrScratch(Impact h) => h.From<0 && (h.Source==C.Fare+1 || NightScratch.Is(h.Source-1));

        void WindRival(ref Figure body,float part)
        {
            float load=part*StyleAmount,side=body.Left?1:-1;
            body.Ground.x+=side*load*19;
            body.Tilt-=side*5*load;
            body.Lift-=12*load;
        }

        // A self-targeting rival starts in its usual wind-up. Roll over
        // the planted feet and meet the contact on the idle mark. Use
        // the same motion whether this roll will hurt, heal or do nothing.
        void RivalMisfire(ref Figure body,HitBeat beat)
        {
            float progress=Mathf.Clamp01(1+beat.Age/HitBeat.Flight);
            WindRival(ref body,1-Smooth(progress));
            int style=LandingStyle(beat);
            float spring=style<0?1:RivalResponse.Profiles[style].Lift;
            body.ResponseLean=(body.Left?1:-1)*9*spring*Hop(progress)*StyleAmount;
        }

        // A mouthful, a buoyant hop, then a nod. The response rides
        // on the existing bob so the first and last frames meet the idle.
        static void HealReaction(float spring,float age,out float rise,out float lean)
        {
            float airtime=4.1f*Mathf.Sqrt(spring);
            float takeoff=.8f,landing=takeoff+airtime;
            float arc=Hop((age-takeoff)/airtime);
            rise=spring*arc;
            lean=7*Hop(age/(2*takeoff))-9*arc+4*Hop((age-landing)/1.6f);
        }

        void ReceiveRivalHeal(ref Figure body,HitBeat beat)
        {
            if(feedback==0 || ShowingHistory || game.Picking || beat.Motion>=7.2f) return;
            int style=LandingStyle(beat);
            if(style<0) return;
            HealReaction(RivalResponse.Profiles[style].Lift,beat.Motion,out float rise,out float lean);
            body.Pose=4;
            // Cars and platform toys stay on their own base. The shadow,
            // health gauge and incoming medicine never move to another slot.
            bool mounted=Street && (StreetFloor.Supports(Trip.Goal) || Trip.Goal==StreetGoal.Cars);
            if(!mounted) body.Lift+=Mathf.Min(23,body.Size*.135f)*rise*StyleAmount;
            body.ResponseLean=(body.Left?1:-1)*lean*StyleAmount;
        }

        int ImpactCue(HitBeat beat,int? recordedActor=null)
        {
            if(beat.Hit.Cause==Technique.Overtime) return VerdictCue(VerdictOf(beat.Hit));
            if(SealHit(beat.Hit)) return FirstSealCue+beat.Hit.Cause;
            int code=beat.Damaging?ActivePart(beat.Hit):-1;
            if(code>=0) return FirstPartCue+PartImpact.Family(code);
            var material=NightMaterial(beat,recordedActor);
            return material==MaterialHit.None?Smack+Weapon(beat.Hit.From):FirstMaterialCue+(int)material;
        }

        int ImpactInk(HitBeat beat,int? recordedActor=null)
        {
            var material=NightMaterial(beat,recordedActor);
            return material==MaterialHit.None?Weapon(beat.Hit.From):RivalImpact.First+(int)material;
        }
    }
}

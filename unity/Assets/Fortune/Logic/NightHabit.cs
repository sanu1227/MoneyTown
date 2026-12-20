using System;
using C=Sillyeok.NightCatalog;

namespace Sillyeok
{
    // The first real health change leaves a mark for this expedition only.
    // Trait one sets the reply, two sets its force, three changes the lottery.
    public static class NightHabit
    {
        public const int Start=NightCarry.End+1, Count=24, End=Start+Count-1;
        public const int Plain=0, Flip=1, Rush=2, Faces=256, Windup=20;
        public static readonly string[] Impressions={
            "성실 사원","우정 파괴자","셀프 펀치","적의 주치의","구급 대장","나부터 살자"
        };
        public static readonly string[] First={"적 공격","동료 공격","내게 피해","적 회복","동료 회복","내게 회복"};
        public static readonly string[] Replies={"한 번 더","정반대로","건너편에","건너편에 반대로"};
        public static readonly string[] Force={"이번 구간 번호 + 1","체력 절반 이하면 7, 넘으면 3",
            "첫인상 수치 + 1, 최대 8","직전 합동기 잔량 + 2"};
        public static readonly string[] Names={
            "추가 근무","진심 어린 사과","실전 교육","치료비 송금",
            "뒤끝 작렬","우정 봉합","범인 정정","책임 전가",
            "두 번 꽈당","셀프 산재","너도 한 번","옆집 위로금",
            "단골 환자","진료비 청구","이직 성공","약병 투척",
            "평생 보증","붕대 압박","병문안 길치","진통제 직구",
            "간식 독점","체할 때까지","떡 하나 더","빈 도시락"
        };
        public static readonly string[] Endings={"그대로","반전","폭주"};
        static readonly int[] Reversal={48,8,96,64};
        static readonly int[] Burst={16,8,32,1};
        static readonly int[] Factor={3,2,4,10};
        public static bool Is(int code) => (uint)(code-Start)<Count;
        public static int Kind(int seat,int to,int delta) => (delta>0?3:0)+(to<0?0:to==seat?2:1);
        public static int Department(NightKit k,int slot) =>
            k.Items[slot]<0?-1:NightWork.Department(k.Items[slot]/C.PerFamily);
        public static int Code(int owner,NightKit k)
        {
            int style=Department(k,4);
            return !k.Habit.Known || style<0?-1:Start+4*Kind(owner,k.Habit.Target,k.Habit.Delta)+style;
        }
        public static string Label(int code) => Names[code-Start];
        public static string Detail(int code) => First[(code-Start)/4]+"   ·   "+Replies[(code-Start)%4];
        public static int Aim(int style,int target,int owner,int count) =>
            style<2?target:target<0?(owner+1)%count:-1;
        public static int Sign(int style,int delta) => style%2==0?Math.Sign(delta):-Math.Sign(delta);
        public static int Power(int dept,int leg,int delta,bool low,int charge)
        {
            switch(dept) {
                case -1: return 3;
                case 0: return leg+2;
                case 1: return low?7:3;
                case 2: return Math.Min(8,Math.Abs(delta)+1);
                case 3: return charge+2;
                default: throw new ArgumentOutOfRangeException(nameof(dept));
            }
        }
        public static int Weight(int dept,int ending)
        {
            if(dept< -1 || dept>=4 || (uint)ending>=3) return 0;
            if(dept<0) return ending==Plain?Faces:0;
            return ending==Rush?Burst[dept]:ending==Flip?Reversal[dept]:Faces-Burst[dept]-Reversal[dept];
        }
        public static int Pick(int dept,int face)
        {
            if((uint)face>=Faces || dept< -1 || dept>=4) throw new ArgumentOutOfRangeException();
            return face<Weight(dept,Plain)?Plain:face<Faces-Weight(dept,Rush)?Flip:Rush;
        }
        public static int Multiplier(int dept,int ending)
        {
            if(Weight(dept,ending)==0) throw new ArgumentOutOfRangeException(nameof(ending));
            return ending==Plain?1:ending==Flip?-1:Factor[dept];
        }
        public static string Rate(int dept,int ending) =>
            (100m*Weight(dept,ending)/Faces).ToString("0.######",System.Globalization.CultureInfo.InvariantCulture)+"%";

        public static int Raw(NightKit k,int key,bool low,int charge,int ending)
        {
            int second=key<C.RewardAt(5)?-1:Department(k,5), third=key<C.RewardAt(6)?-1:Department(k,6);
            return Sign(Department(k,4),k.Habit.Delta)*Power(second,key/4,k.Habit.Delta,low,charge)*Multiplier(third,ending);
        }
        public static bool CanLearn(Impact h) => h.Order==0 && h.From>=0 && h.Partner<0 &&
            h.Cause==Technique.Basic && h.Delta!=0;
    }

    [Serializable]
    public struct HabitNote
    {
        // A value type so no prediction or rehearsal can mutate a live kit.
        public int Target, Delta, FirstKey, FirstAt, FirstTurn;
        public int Log, Key, Root, At, To, Change, Health, Charge;
        public bool Known => Delta!=0;
        public int Mark(int leg) => (Log>>(leg*2))&3;
        public int Ending => Mark(Key/4)-1;
        public bool Empty => !Known && Target==0 && FirstKey==0 && FirstAt==0 && FirstTurn==0 && Unused;
        public bool Unused => Log==0 && Key==0 && Root==0 && At==0 && To==0 && Change==0 && Health==0 && Charge==0;
        public bool Matches(Impact h) => Log!=0 && h.Root==Root && h.At==At && h.To==To &&
            h.Delta==Change && h.Order==1 && h.Cause==Technique.NightEffect && h.ChargeBefore==Charge;
    }

    public sealed partial class NightState
    {
        public bool Habits;
        [NonSerialized] internal bool HabitReel;
        public int HabitRoll, HabitTurn;
        public bool Repeating(Frame s) => Habits && HabitRoll>0 && s.Roll==HabitRoll && s.Streak==1 &&
            s.Phase==Phase.Fight && !s.Between && s.Latest?.Root==HabitRoll && s.Latest.Order==0;

        internal bool ValidHabits(Frame s)
        {
            if(Habits && (!Visitors || s.Turn==null) || HabitRoll<0 || HabitRoll>s.Roll || HabitRoll!=0 && (!Habits || Key<3 || HabitTurn<1 || HabitTurn>s.Turn.Number) || HabitRoll==0 && HabitTurn!=0) return false;
            int latest=0;
            for(int seat=0;seat<s.Count;seat++) {
                var kit=Kits[seat];
                var a=kit.Habit;
                if(!Habits || !a.Known) {
                    if(!a.Empty || NightHabit.Is(kit.Last)) return false;
                    continue;
                }
                if(!Actor(a.Target) || a.Delta< -s.MaxTeam || a.Delta>s.MaxTeam ||
                    (uint)a.FirstKey>Key || (Visited&(1<<a.FirstKey))==0 || a.FirstAt<1 || a.FirstAt>s.Now ||
                    a.FirstTurn<1 || a.FirstTurn>s.Roll || a.FirstKey==Key && a.FirstTurn>s.Turn.Number) return false;
                if(a.Log==0) {
                    if(!a.Unused || NightHabit.Is(kit.Last)) return false;
                    continue;
                }
                int code=NightHabit.Code(seat,kit);
                if(code<0 || a.Key<Math.Max(3,a.FirstKey) || a.Key>Key || (Visited&(1<<a.Key))==0 ||
                    a.At<=a.FirstAt || a.At>s.Now || a.Root<1 || a.Root>s.Roll ||
                    a.Key==Key && s.Phase==Phase.Draw || a.Health<1 || a.Health>s.MaxTeam ||
                    (uint)a.Charge>s.Capacity || !Actor(a.To) || a.Change< -s.MaxTeam || a.Change>s.MaxTeam ||
                    (uint)a.Log>>(2*(a.Key/4+1))!=0 || a.Ending<0 ||
                    NightHabit.Is(kit.Last) && (kit.Last!=code || a.Key!=Key || kit.At!=a.At)) return false;
                for(int leg=0;leg<=a.Key/4;leg++) {
                    int mark=a.Mark(leg);
                    if(mark!=0 && (leg<a.FirstKey/4 || leg<4 && mark>1)) return false;
                }
                if(a.Key==Key) latest=Math.Max(latest,a.Root);
            }
            if(NightHabit.Is(LastCode) && (LastOwner<0 || LastCode!=NightHabit.Code(LastOwner,Kits[LastOwner]) ||
                LastAt!=Kits[LastOwner].Habit.At || LastTarget!=Kits[LastOwner].Habit.To)) return false;
            if(Repeating(s)) {
                if(s.Actor<0 || s.Latest.From!=s.Actor || s.Latest.To!=Kits[s.Actor].Habit.Target || HabitTurn!=s.Turn.Number || s.Latest.Partner>=0 || s.Latest.Cause!=Technique.Basic ||
                    s.Cause!=Technique.NightEffect || NightHabit.Code(s.Actor,Kits[s.Actor])<0 ||
                    Kits[s.Actor].Habit.Mark(Leg)!=0 || HabitRoll<=latest) return false;
            } else if(HabitRoll!=latest) return false;
            foreach(var h in s.Hits) {
                if(Habits && NightHabit.CanLearn(h)) {
                    if((uint)h.From>=s.Count) return false;
                    var observed=Kits[h.From].Habit;
                    if(!observed.Known || observed.FirstAt>h.At || observed.FirstAt==h.At &&
                        (observed.FirstKey!=Key || observed.Delta!=h.Delta || observed.Target!=h.To)) return false;
                }
                if(!NightHabit.Is(h.Source-1)) continue;
                if(!Habits || (uint)h.From>=s.Count) return false;
                var k=Kits[h.From];
                var a=k.Habit;
                if(a.Key!=Key || !a.Matches(h) || h.Source!=NightHabit.Code(h.From,k)+1 ||
                    h.Original!=NightHabit.Aim(NightHabit.Department(k,4),a.Target,h.From,s.Count) ||
                    h.Raw!=NightHabit.Raw(k,Key,a.Health*2<=s.MaxTeam,a.Charge,a.Ending)) return false;
            }
            return true;
        }
    }

    internal sealed partial class NightCombat
    {
        DrawBag habits;
        internal void HabitSeed(uint seed) { habits=new DrawBag(seed^0x2cb8f65du); }

        void ObserveFirst(Impact h)
        {
            if(!n.Habits || !NightHabit.CanLearn(h)) return;
            ref var a=ref K(h.From).Habit;
            if(a.Known) return;
            a.Target=h.To; a.Delta=h.Delta; a.FirstKey=n.Key; a.FirstAt=h.At; a.FirstTurn=s.Turn.Number;
        }
        void QueueHabit(Impact h)
        {
            // Never replace a special, a mixed outfit, a courier, or a taped
            // skill. The same four-contact cap applies to the whole reaction.
            if(!n.Habits || n.HabitTurn==s.Turn.Number || playSlot<1 || playSlot>3 || n.MixRoll==s.Roll || n.BonusRoll==s.Roll || h.Tape!=0 ||
                h.Cause!=Technique.Basic || h.Combo!=0 || n.Mounted(h) || s.Turn.Kind!=Surprise.Normal ||
                GoldTicket.Applies(s.Turn) || n.CanDeliver && h.From!=n.Incoming.Sender) return;
            var kit=K(h.From);
            int code=NightHabit.Code(h.From,kit);
            if(code<0 || kit.Habit.Target!=h.To || kit.Habit.Mark(n.Leg)!=0) return;
            int to=NightHabit.Aim(NightHabit.Department(kit,4),kit.Habit.Target,h.From,Count);
            priority=-1;
            Hit(h.From,to,0,code);
            priority=0;
        }
        // No face or raw result is generated before contact. Use the actual
        // pre-contact HP and charge, including the opening card's effects.
        void DrawHabit()
        {
            var k=K(current.By);
            int dept=NightHabit.Department(k,6);
            current.Extra=dept<0?0:NightHabit.Pick(dept,habits.Pick(NightHabit.Faces));
            current.Amount=NightHabit.Raw(k,n.Key,2*s.Team<=s.MaxTeam,s.Charge,current.Extra);
        }
        void LandHabit(Impact h,int health)
        {
            ref var a=ref K(h.From).Habit;
            a.Log|=(current.Extra+1)<<(2*n.Leg);
            a.Key=n.Key; a.Root=h.Root; a.At=h.At; a.To=h.To; a.Change=h.Delta;
            a.Health=health; a.Charge=h.ChargeBefore;
            Fire(h.From,current.Code,0,h.To);
        }
    }
}

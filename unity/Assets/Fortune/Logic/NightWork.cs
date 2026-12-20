using System;

namespace Sillyeok
{
    // One errand per street, one punch per errand. Punches belong to the
    // whole team and expire at the end of the district, even after a defeat.
    public static class NightWork
    {
        public static readonly string[] Titles={
            "동료 검진","사내 복지","셀프 정비","추가 주문",
            "경쟁사 지원","산재 접수","두 배 적립","단체 사진",
            "꼬리 물기","소음 민원","과잉 친절","손님 찬스"
        };
        public static readonly string[] Jobs={
            "동료를 때려 피해 주기","우리 편이 팀 체력 회복","적이 스스로 피해 입기","연쇄 2타 이상",
            "우리 편이 적 체력 회복","자기 자신을 때려 피해 입기","우리 편 두 배 카드 발동","합동기 한 번 발동",
            "연쇄 3타 이상","우리 편이 한 번에 피해 5 이상 주기","회복이 넘쳐 체력 낭비","적이 우리 팀을 회복"
        };
        // Rows follow the 30 venues, columns the three approaches. Easier
        // contacts lead into an accident, then a combo or reversal.
        static readonly byte[] Schedule={
            0,6,9,  2,4,8,  3,7,10, 1,5,11, 0,4,8,
            1,7,11, 2,5,9,  0,6,8,  3,4,10, 2,7,9,
            1,4,10, 3,5,8,  0,5,11, 2,6,9,  1,7,10,
            2,5,11, 0,7,10, 3,6,8,  1,4,9,  2,4,11,
            3,7,8,  0,6,10, 1,5,8,  3,4,9,  2,6,11,
            0,7,9,  1,6,11, 3,5,10, 2,7,8,  3,4,11
        };
        public static int Task(int zone,int road) => (uint)zone<30 && (uint)road<3?Schedule[zone*3+road]:-1;
        internal static bool Meets(int job,Impact h)
        {
            if(h.Cause==Technique.Overtime) return false;
            bool own=h.From>=0, team=h.To>=0;
            switch(job) {
                case 0: return own && team && h.From!=h.To && h.Delta<0;
                case 1: return own && team && h.Delta>0;
                case 2: return !own && !team && h.Delta<0;
                case 3: return h.Order>=1;
                case 4: return own && !team && h.Delta>0;
                case 5: return own && h.From==h.To && h.Delta<0;
                case 6: return own && h.Double;
                case 7: return h.Cause==Technique.Duet;
                case 8: return h.Order>=2;
                case 9: return own && h.Delta<=-5;
                case 10: return h.Overflow>0;
                case 11: return !own && team && h.Delta>0;
                default: return false;
            }
        }

        // Family zero is fireworks, not an empty loadout. Both department
        // axes are visible from the opening package. Finishing a set or a
        // weapon transformation improves whichever contract was rolled.
        public static readonly string[] Dept={"발사반","구호반","공연반","배달반"};
        public static readonly string[] Lead={"피해로 고정","회복으로 고정","적에게 피해 2/3 · 회복 1/3","옆 동료 회복 75% · 피해 25%"};
        public static readonly string[] Assist={"항상 위력 +","체력 절반 이하면 위력 +","원래 표적이 아군이면 위력 +","반반으로 위력 1 또는 +"};
        public static readonly string[] Names={
            "축포 직배송","최후의 폭죽","팀킬 시상식","불량 도화선",
            "고압 구급차","야간 응급실","단체 비타민","복불복 처방",
            "앵콜 폭탄","눈물의 독창","객석 난입","시청률 내기",
            "착불 택배","구호 물자","옆집 오배송","수상한 소포"
        };
        static readonly byte[] Group={0,2,1,1,3,2,0,3,3,2,2,1,0,3,0,1};
        public static int Department(int family) => Group[family];
        public static int Combo(NightKit kit) => 4*Group[kit.Main]+Group[kit.Support];
        public static int Rank(NightKit kit) => 1+(kit.Form>=0?1:0)+Math.Max(0,kit.Pieces-1);
        public static int Bonus(int department,int rank) => rank*(department==0?1:department==1?3:2);
        public static int Amount(NightKit kit) => Bonus(Group[kit.Support],Rank(kit));
        public static string Rule(NightKit kit) => Lead[Group[kit.Main]]+" · "+Assist[Group[kit.Support]]+Amount(kit);

        internal static void Play(Frame s,DrawBag bag,ref int target,ref int value)
        {
            var n=s.Night;
            if(n==null || !n.Boss || !s.Turn.Expanded || n.PunchesLeft<=0) return;
            int seat=s.Actor;
            var k=n.Kits[seat];
            int combo=Combo(k),bonus=Amount(k);
            int power=Math.Abs(value);
            switch(combo%4) {
                case 0: power+=bonus; break;
                case 1: if(s.Team*2<=s.MaxTeam) power+=bonus; break;
                case 2: if(target>=0) power+=bonus; break;
                case 3: power=bag.Pick(2)==0?1:power+bonus; break;
            }
            value=value<0?-power:power;
            switch(combo/4) {
                case 0: value=-power; break;
                case 1: value=power; break;
                case 2: target=-1; value=bag.Pick(3)==0?power:-power; break;
                case 3: target=(seat+1)%s.Count; value=bag.Pick(4)==0?-power:power; break;
            }
            n.WorkRanks|=1<<(seat*4+Rank(k)-1);
            n.WorkRoll=s.Roll;
            n.WorkSpent+=1<<(n.Leg*2);
        }
    }

    public sealed partial class NightState
    {
        public int WorkDone, WorkSpent, WorkRoll, WorkAt=-1, WorkBy=-1;

        // A nibble per seat. Keep the last boss receipt separate: a player
        // can rejoin (or retry saving) during the next, still unpaid district.
        public int WorkRanks, PaidRanks, PaidBlack, PaidGold, PaidVisitors, PaidMenus;
        // A copy of the settled log. The live turn mask can already include
        // events from a later, unpaid leg when a disconnected player returns.
        public int[] PaidMasks=Array.Empty<int>();
        public int FiredMenus {
            get {
                int mask=0;
                for(int i=0;i<Kits.Length;i++)
                    if((Kits[i].Fired&NightRecipe.Flag)!=0) mask|=1<<i;
                return mask;
            }
        }
        public int SignedRanks(int seat) => (PaidRanks>>(seat*4))&15;
        internal void ClearReceipts()
        {
            PaidMasks=Array.Empty<int>();
            PaidMenus=PaidVisitors=PaidClauses=PaidSignals=PaidMix=PaidGold=PaidBlack=PaidRanks=WorkRanks=0;
        }
        internal void SignWork(Frame s)
        {
            PaidVisitors=Scored?s.Turn?.VisitorMask??0:0;
            PaidMasks=Scored && Masks && s.Turn?.MaskLog?.Length==MaskTicket.Fits?
                (int[])s.Turn.MaskLog.Clone():Array.Empty<int>();
            PaidMix=FiredMix;
            PaidMenus=Scored?FiredMenus:0;
            PaidRanks=WorkRanks;
            PaidClauses=Scored?s.Turn?.ClauseMask??0:0;
            PaidSignals=Scored?s.Turn?.SignalMask??0:0;
            PaidBlack=s.Turn?.BlackMask??0; PaidGold=s.Turn?.GoldMask??0;
        }
        public int TaskIndex => NightWork.Task(Zone,Round);
        public int Earned(int leg) => NightCatalog.Bits((WorkDone>>(leg*4))&7);
        public int Spent(int leg) => (WorkSpent>>(leg*2))&3;
        public int PunchesLeft => Earned(Leg)-Spent(Leg);
        public bool TaskDone => (WorkDone&Mask)!=0;

        internal void NoteWork(Frame s,Impact hit)
        {
            if(s.Turn?.Expanded!=true || Boss || TaskDone || !NightWork.Meets(TaskIndex,hit)) return;
            WorkDone|=Mask; WorkAt=s.Now; WorkBy=hit.From;
        }
        internal bool WorkValid(Frame s)
        {
            if(PaidMasks?.Length>0) {
                if(!Scored || !Masks || Settled==0 || PaidMasks.Length!=MaskTicket.Fits ||
                    s.Turn?.MaskLog?.Length!=MaskTicket.Fits) return false;
                for(int i=0;i<MaskTicket.Fits;i++) {
                    int current=s.Turn.MaskLog[i];
                    if((PaidMasks[i]&~current)!=0 || Settled>Leg && PaidMasks[i]!=current) return false;
                }
            }
            if((PaidVisitors&~(s.Turn?.VisitorMask??0))!=0 || (Settled==0 || !Visitors || !Scored) && PaidVisitors!=0) return false;
            if(s.Turn?.Expanded!=true)
                return WorkDone==0 && WorkSpent==0 && WorkRoll==0 && WorkRanks==0 && PaidRanks==0 && PaidBlack==0 && PaidGold==0;
            if((uint)WorkRanks>=(1<<(4*s.Count)) || (PaidRanks&~WorkRanks)!=0 ||
                (PaidBlack&~s.Turn.BlackMask)!=0 || (PaidGold&~s.Turn.GoldMask)!=0 ||
                (Settled==0 && (PaidBlack!=0 || PaidGold!=0))) return false;
            if((WorkDone&~(Visited&0x777777))!=0 || (uint)WorkSpent>=4096 || (uint)WorkRoll>s.Roll ||
                (!Boss && WorkRoll!=0) || (WorkAt>=0)!=TaskDone || WorkAt< -1 || WorkAt>s.Now ||
                WorkBy< -1 || WorkBy>=s.Count || (!TaskDone && WorkBy!=-1)) return false;
            int spent=0,signed=0;
            for(int i=0;i<6;i++) {
                int count=Spent(i);
                if(count>Earned(i) || (count>0 && (Visited&(8<<(4*i)))==0)) return false;
                spent+=count;
                if(i<Settled) signed+=count;
            }
            return NightCatalog.Bits(PaidRanks)<=signed && NightCatalog.Bits(WorkRanks)<=spent &&
                NightCatalog.Bits(WorkRanks&~PaidRanks)<=spent-signed && (!Boss || (Spent(Leg)>0)==(WorkRoll>0));
        }
    }
}

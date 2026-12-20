using System;
using C=Sillyeok.NightCatalog;

namespace Sillyeok
{
    public sealed partial class NightState
    {
        public bool Masks;
    }

    // Six previously ordinary stubs. The printed number, costume and fit all
    // come from one draw. Inspecting the costume never advances another bag.
    public static class MaskTicket
    {
        public const int Envelope=185, Groups=6, PerGroup=5, Suits=Groups*PerGroup, Fits=5;
        public const int Faces=10000, First=VisitorTicket.Last+1, Count=Suits*Fits, Last=First+Count-1;
        public const int FitsWell=0, Backwards=1, Giant=2, Promotion=3, Jammed=4;
        public const double SpecialRate=VisitorTicket.SpecialRate+(double)Groups/TurnTable.Tickets;
        public static readonly int[] Weight={6000,3000,998,1,1};
        public static readonly string[] Modes={"정사이즈","앞뒤 반대","공기 과다","정직원 발탁","지퍼 고장"};
        public static readonly string[] Rates={"0.06%","0.03%","0.00998%","0.00001%","0.00001%"};
        public static readonly string[] Odds={"60%","30%","9.98%","0.01%","0.01%"};
        public static readonly string[] Effects={
            "탈 기술 그대로","공격은 다음 직원에게 · 회복은 적에게","첫 타 위력 3배",
            "팀 완치 · 적에게 피해 80","합동기 0 · 다음 직원에게 피해 80"
        };
        public static readonly int[] Family={
            3,10,1,9,13, 2,6,8,12,14, 0,10,8,7,15,
            5,4,5,7,12, 11,0,6,9,14, 4,15,13,2,11
        };
        public static readonly string[] Acts={
            "솜 보충","땡땡땡","두 바퀴 반","안장 교대","핀볼 당기기",
            "비상 튜브","콘센트 찾기","금화 두 닢","입김 한 방","등지느러미",
            "뚜껑 열기","마스터키","영수증 반품","당일 배송","오늘의 수프",
            "거울 바꿔치기","열세 번째 문","대역의 대역","정각 알람","급속 해동",
            "짝꿍 찾기","불꽃 점호","음량 최대로","한 곡 더","콧바람",
            "급브레이크","봉투 뜯기","없는 역입니다","정원 초과","활주로 개방"
        };
        // Only the first contact borrows the head. If the fight continues,
        // the prop follows the actual recipient, even through a redirect.
        public static readonly string[] Rules={
            "팀 회복 3 · 잃은 체력 5마다 +1 (최대 9)",
            "피해 3 · 팀 체력 끝자리가 7이면 17",
            "피해 4 · 지금까지 소환 한 번에 +2 (최대 12)",
            "홀수 턴 피해 7 · 짝수 턴 회복 7",
            "피해 4 · 누군가 자석이 있으면 10",
            "팀 체력 절반 이하면 회복 10 · 아니면 4",
            "피해 3 · 전하 한 곳마다 +3 (최대 12)",
            "피해 4 · 모은 승차권 한 장에 +2",
            "피해 5 · 적에게 서리가 있으면 11",
            "피해 4 · 매달린 풍선 하나에 +2 (최대 12)",
            "팀 만피면 피해 10 · 아니면 회복 5",
            "피해 3 · 내 손에 남은 카드 한 장마다 +2",
            "팀 회복 2 · 적이 맞은 횟수만큼 추가 (최대 10)",
            "피해 5 · 예약이 하나라도 있으면 12",
            "팀 회복 5 · 내게 설탕이 있으면 10",
            "직전 타격의 절댓값에 3 더한 피해 (최대 13)",
            "피해 5 · 팀 체력 13 이하면 13",
            "피해 4 · 내 무기에 변형이 있으면 11",
            "세 턴마다 회복 12 · 나머지 턴은 피해 4",
            "팀 회복 3 · 서리 한 곳마다 +3 (최대 12)",
            "피해 4 · 내 세트 장비 한 벌당 +3 (최대 13)",
            "피해 6 · 불씨가 하나라도 있으면 12",
            "피해 3 · 합동기 게이지 한 칸마다 +1",
            "합동기 가득 차면 피해 13 · 아니면 5",
            "피해 4 · 내 풍선 한 개에 +4",
            "피해 5 · 내 방어막 한 칸마다 +2",
            "팀 회복 4 · 이번 구역 일반전 승리당 +2",
            "피해 4 · 네 번째 턴마다 피해 16",
            "피해 4 · 양쪽 방어막 합이 3 이상이면 12",
            "피해 4 · 동료 한 명마다 +2"
        };
        public enum Prop { Pad, Spark, Charge, Frost, Pull, Salt, Sugar, Air }
        public static readonly string[] Tags={"방어막 2","불씨","전하","서리","자석","소금","설탕","풍선 2"};
        public static readonly Prop[] Props={
            Prop.Pad,Prop.Spark,Prop.Charge,Prop.Pull,Prop.Pull,
            Prop.Air,Prop.Charge,Prop.Salt,Prop.Frost,Prop.Air,
            Prop.Spark,Prop.Pull,Prop.Sugar,Prop.Charge,Prop.Sugar,
            Prop.Frost,Prop.Salt,Prop.Spark,Prop.Charge,Prop.Pad,
            Prop.Pull,Prop.Spark,Prop.Charge,Prop.Salt,Prop.Air,
            Prop.Pull,Prop.Sugar,Prop.Frost,Prop.Salt,Prop.Air
        };
        public static bool Is(int stub) => (uint)(stub-First)<Count;
        public static bool Reserved(int stub) => (uint)(stub-Envelope)<Groups;
        public static int Suit(int stub) => (stub-First)/Fits;
        public static int Fit(int stub) => (stub-First)%Fits;
        public static int Boss(int suit) => 4*suit+3;
        public static string Title(int suit) => C.Stage[Boss(suit)];
        public static string Tag(int suit) => Tags[(int)Props[suit]];
        public static string Name(int stub) => Title(Suit(stub))+" 탈";
        public static string Number(int stub) => (Envelope+Suit(stub)/PerGroup).ToString()+(char)('A'+Suit(stub)%PerGroup)+(Fit(stub)+1);
        public static string Rule(int stub) => Modes[Fit(stub)]+" · "+(Fit(stub)>=Promotion?Effects[Fit(stub)]:Acts[Suit(stub)]+" · "+Tag(Suit(stub)));
        public static bool Reverse(int stub) => Fit(stub)==Backwards || Fit(stub)==Jammed;
        public static bool Matching(int suit,NightKit k) => k.Main==Family[suit] || k.Weapon==Family[suit];

        public static int Ticket(int stub,int face)
        {
            if(!Reserved(stub) || (uint)face>=PerGroup*Faces) throw new ArgumentOutOfRangeException();
            int id=First+((stub-Envelope)*PerGroup+face%PerGroup)*Fits;
            face/=PerGroup;
            for(int i=0;i<Fits;i++) {
                if(face<Weight[i]) return id+i;
                face-=Weight[i];
            }
            throw new InvalidOperationException("costume weights");
        }
        internal static int Deal(int stub,int roll) => Reserved(stub)?Ticket(stub,roll/TurnTable.Tickets):stub;

        // Signed base before equipment, wards and the clinic. No appearance,
        // gesture, timing or choice of a player-controlled prop is consulted.
        internal static int Base(Frame s,int id)
        {
            var n=s.Night;
            var k=n.Kits[s.Turn.Star];
            var me=n.On(s.Turn.Star);
            int turn=s.Turn.Number;
            int summons=0,current=0,air=0,frost=0,pads=0;
            bool magnet=false,pending=false,lit=false;
            foreach(var status in n.Status) {
                summons+=status.Summons;
                if(status.Charge) current++;
                if(status.Ice) frost++;
                if(status.Magnet) magnet=true;
                if(status.Pending>0) pending=true;
                if(status.Spark) lit=true;
                air+=status.Balloons;
                pads+=status.Shield;
            }
            switch(id) {
                case 0: return Math.Min(9,3+(s.MaxTeam-s.Team)/5);
                case 1: return s.Team%10==7?-17:-3;
                case 2: return -Math.Min(12,4+2*summons);
                case 3: return turn%2==1?-7:7;
                case 4: return magnet?-10:-4;
                case 5: return s.Team*2<=s.MaxTeam?10:4;
                case 6: return -Math.Min(12,3+3*current);
                case 7: return -4-2*n.Tickets;
                case 8: return n.On(-1).Ice?-11:-5;
                case 9: return -Math.Min(12,4+2*air);
                case 10: return s.Team==s.MaxTeam?-10:5;
                case 11: return -3-2*C.Bits(k.Hand);
                case 12: return Math.Min(10,2+n.On(-1).Hits);
                case 13: return pending?-12:-5;
                case 14: return me.Sugar?10:5;
                case 15: return -Math.Min(13,3+Math.Abs(s.Latest?.Delta??0));
                case 16: return s.Team<=13?-13:-5;
                case 17: return k.Form>=0?-11:-4;
                case 18: return turn%3==0?12:-4;
                case 19: return Math.Min(12,3+3*frost);
                case 20: return -4-3*k.Pieces;
                case 21: return lit?-12:-6;
                case 22: return -3-s.Charge;
                case 23: return s.Charge==s.Capacity?-13:-5;
                case 24: return -4-4*me.Balloons;
                case 25: return -5-2*me.Shield;
                case 26: return 4+n.Wins*2;
                case 27: return turn%4==0?-16:-4;
                case 28: return pads>=3?-12:-4;
                case 29: return -4-2*(s.Count-1);
                default: throw new ArgumentOutOfRangeException(nameof(id));
            }
        }
        internal static int Power(Frame s)
        {
            var t=s.Turn;
            int id=Suit(t.Stub),fit=Fit(t.Stub);
            if(fit>=Promotion) return -80;
            int amount=Base(s,id);
            if(Matching(id,s.Night.Kits[t.Star])) amount+=Math.Sign(amount)*2;
            return fit==Giant?amount*3:amount;
        }
        public static int Target(TurnState t)
        {
            bool reverse=Reverse(t.Stub);
            if((t.MaskPower>0)==reverse) return -1;
            return reverse?t.Order[1]:t.Star;
        }
        internal static void Open(Frame s)
        {
            var t=s.Turn;
            TurnTable.PlaceRival(t,true);
            t.Star=t.Order[0];
            t.MaskPower=Power(s);
            if(Fit(t.Stub)==Promotion) s.Team=s.MaxTeam;
            if(Fit(t.Stub)==Jammed) s.Charge=0;
        }
        internal static void Card(Frame s,ref int target,ref int value)
        {
            var t=s.Turn;
            if(t.Position!=0 || s.Actor!=t.Star) return;
            target=Target(t);
            value=t.MaskPower;
            s.Spotlight=true;
        }
    }

    internal sealed partial class NightCombat
    {
        // Props go through the ordinary status rules. An umbrella can block
        // a spark and a third balloon can interrupt the rest of the combo.
        void CostumeProp(Impact h)
        {
            var t=s.Turn;
            if(t==null || t.Position!=0 || !MaskTicket.Is(t.Stub) || h.From!=t.Star) return;
            int by=h.From,to=h.To;
            switch(MaskTicket.Props[MaskTicket.Suit(t.Stub)]) {
                case MaskTicket.Prop.Pad: Shield(to,2); break;
                case MaskTicket.Prop.Spark: Ignite(by,to,C.Spark); break;
                case MaskTicket.Prop.Charge: Electricity(by,to); break;
                case MaskTicket.Prop.Frost: Ice(by,to); break;
                case MaskTicket.Prop.Pull: Magnet(by,to); break;
                case MaskTicket.Prop.Salt: Season(by,to,false); break;
                case MaskTicket.Prop.Sugar: Season(by,to,true); break;
                case MaskTicket.Prop.Air: Balloon(by,to,2,C.Pop); break;
            }
        }
    }
}

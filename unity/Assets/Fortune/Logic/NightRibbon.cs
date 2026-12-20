using System;
using C=Sillyeok.NightCatalog;

namespace Sillyeok
{
    // A ribbon belongs to the recipient. It alters a single existing strike.
    // No roll is made for an unused ultimate, a ten-second wait or a wish.
    public static class NightRibbon
    {
        public const int Colors=4, Count=C.Families*Colors, Faces=10000, Jackpot=32;
        public const int Straight=0, Reversed=1, DayOff=2, Overtime=3;
        public static readonly string[] Color={"불꽃","크림","확성기","반송"};
        public static readonly string[] Rule={"피해 쪽으로","회복 쪽으로","같은 방향으로","방향 뒤집고"};
        public static readonly string[] Events={"정상 배송","반대로 붙임","유급 휴가","주말 출근"};
        public static readonly string[] Rates={"95%","4.98%","0.01%","0.01%"};
        public static readonly string[] Conditions={
            "불씨가 한 곳이라도 있으면", "누구든 소환한 적 있으면", "보낸 친구에게 방어막이 있으면", "팀 체력이 절반 이하면",
            "보낸 친구가 맞은 적 있으면", "보낸 친구가 궁극기를 썼으면", "전하가 한 곳이라도 있으면", "도착할 예약이 있으면",
            "첫 표적이 우리 편이면", "합동기가 두 칸 이상이면", "팀 체력이 홀수면", "보낸 친구의 기질과 유물이 맞으면",
            "서리가 한 곳이라도 있으면", "자석이 한 곳이라도 있으면", "풍선이 한 개라도 있으면", "소금이나 설탕이 묻어 있으면"
        };
        public static readonly string[] Names={
            "심지 추가","촛불 케이크","불꽃놀이 연장","역화 주의",
            "포탑 과열","정비 간식","두 대 출동","로봇 반란",
            "불타는 펜스","쿠션 증정","이중 잠금","입구와 출구",
            "화끈한 파스","생크림 처방","두 배 용량","약 봉투 바뀜",
            "보복 폭죽","사과 선물","경적 두 번","후진 주차",
            "필름 소각","보정 한 스푼","사진 두 장","좌우 반전",
            "탄 냄새","충전 완료","앰프 합선","극이 반대",
            "속달 폭탄","아침 배달","오늘 두 건","수취인 불명",
            "영수증 소각","위로금","할인 중복","결제 취소",
            "무대 특수 효과","축하 케이크","볼륨 최대로","거꾸로 재생",
            "꽝도 꽝","참가상","판돈 두 배","앞면의 뒷면",
            "우정 테스트","간식 당번","단체 함성","서로 바꿔",
            "해동 버튼","아이스크림","추가 눈보라","냉장고 뒷면",
            "쇳가루 불꽃","붙이는 밴드","스피커 자석","밀고 당기기",
            "불붙은 풍선","구름 한 입","공기 주입","역풍 주의",
            "불맛 추가","휘핑 추가","곱빼기","옆 테이블 주문"
        };

        public static int Id(int ultimate,int gift) => C.Fits(10,ultimate) && C.Fits(11,gift)?
            ultimate/C.PerFamily*Colors+NightWork.Department(gift/C.PerFamily):-1;
        public static int Id(NightKit k) => Id(k.Items[10],k.Items[11]);
        public static bool Paired(int ultimate,int gift) => C.Fits(10,ultimate) && C.Fits(11,gift) && ultimate+1==gift;
        public static int Power(int ultimate,int gift,bool ready) => 2+(Paired(ultimate,gift)?1:0)+(ready?2:0);
        public static int Outcome(int face)
        {
            if((uint)face>=Faces) throw new ArgumentOutOfRangeException(nameof(face));
            return face<9500?Straight:face<9998?Reversed:face==9998?DayOff:Overtime;
        }

        // Positive values heal. A red or cream ribbon can cross zero.
        // Reverse the whole subtotal on a misprint, never a future target.
        public static int Tied(int id,int power,int raw,int target,int result)
        {
            if((uint)id>=Count || power<2 || power>5 || raw==0 || raw< -512 || raw>512 || (uint)result>Overtime)
                throw new ArgumentOutOfRangeException();
            if(result>=DayOff) return (target<0)==(result==DayOff)?-Jackpot:Jackpot;
            int value;
            switch(id%Colors) {
                case 0: value=raw-power; break;
                case 1: value=raw+power; break;
                case 2: value=raw+Math.Sign(raw)*power; break;
                default: value=-raw-Math.Sign(raw)*power; break;
            }
            return result==Reversed?-value:value;
        }

        public static bool Allowed(Surprise kind) => kind==Surprise.Normal || kind==Surprise.Ride;
        public static bool Ready(Frame s,int seat,int target)
        {
            var n=s.Night;
            var k=n.Kits[seat];
            int family=k.Items[10]/C.PerFamily;
            switch(family) {
                case 2: return n.On(k.Giver).Shield>0;
                case 3: return s.Team*2<=s.MaxTeam;
                case 4: return n.On(k.Giver).Hits>0;
                case 5: return (n.Kits[k.Giver].Used&(1<<10))!=0;
                case 8: return target>=0;
                case 9: return s.Charge>=2;
                case 10: return (s.Team&1)==1;
                case 11: return n.Kits[k.Giver].Main==k.Items[11]/C.PerFamily;
            }
            foreach(var a in n.Status)
                if(family==0 && a.Spark || family==1 && a.Summons>0 || family==6 && a.Charge ||
                    family==7 && a.Pending>0 || family==12 && a.Ice || family==13 && a.Magnet ||
                    family==14 && a.Balloons>0 || family==15 && (a.Salt || a.Sugar)) return true;
            return false;
        }
    }

    [Serializable]
    public struct RibbonNote
    {
        public int Root, At, Stub, Result, Raw, Aim, To, Delta;
        public const int Pulled=1, Covered=2, SharedHeal=4;
        public int Route;
        public bool Bonus;
        public bool Seen => Root!=0;
        internal static bool ValidRoute(int route,int aim,int to,int amount)
        {
            bool magnet=(route&Pulled)!=0,guard=(route&Covered)!=0,share=(route&SharedHeal)!=0;
            if((uint)route>5 || route!=0 && amount==0 ||
                route==0 && aim!=to || route==Pulled && aim==to ||
                (guard || share) && (to<0 || !magnet && (aim<0 || aim==to)) ||
                guard && amount>=0 || share && amount<=0) return false;
            return true;
        }
        public int Power(NightKit k) => NightRibbon.Power(k.Items[10],k.Items[11],Bonus);
        public int Amount(NightKit k) => NightRibbon.Tied(NightRibbon.Id(k),Power(k),Raw,Aim,Result);
        public bool Matches(Impact h) => h!=null && Seen && h.Root==Root && h.Order==0 && h.At==At &&
            h.Cause==Technique.Basic && !h.Double && h.Source==0 && h.Partner<0 &&
            h.Tape==0 && h.Raw==Raw && h.Original==Aim && h.To==To && h.Delta==Delta;
    }

    public sealed partial class NightState
    {
        public bool Ribbons;
        public RibbonNote[] Ties=Array.Empty<RibbonNote>();
        public RibbonNote Tie(int seat) => Ties!=null && (uint)seat<Ties.Length?Ties[seat]:default;
        public bool Tied(Impact h) => h!=null && Tie(h.From).Matches(h);
        internal bool ValidTies(Frame s)
        {
            if(!Ribbons) return Ties==null || Ties.Length==0;
            if(!Masks || Ties==null) return false;
            if(!Final) return Ties.Length==0;
            if(Ties.Length!=s.Count) return false;
            for(int i=0;i<Ties.Length;i++) {
                var a=Ties[i];
                if(!a.Seen) {
                    if(a.At!=0 || a.Stub!=0 || a.Result!=0 || a.Raw!=0 || a.Aim!=0 || a.To!=0 ||
                        a.Delta!=0 || a.Route!=0 || a.Bonus) return false;
                    continue;
                }
                if(s.Phase==Phase.Draw || a.Root<=0 || a.Root>s.Roll || a.At<=0 || a.At>s.Now ||
                    a.Stub<=TurnTable.Rare || a.Stub>=200 || MaskTicket.Reserved(a.Stub) || VisitorTicket.Reserved(a.Stub) ||
                    (uint)a.Result>NightRibbon.Overtime || a.Raw==0 || a.Raw< -512 || a.Raw>512 ||
                    !Actor(a.Aim) || !Actor(a.To) || a.Delta< -s.MaxTeam || a.Delta>s.MaxTeam ||
                    NightRibbon.Id(Kits[i])<0 || s.Hits.Count==0) return false;
                int amount=a.Amount(Kits[i]);
                if(!RibbonNote.ValidRoute(a.Route,a.Aim,a.To,amount)) return false;
                for(int j=0;j<i;j++) if(Ties[j].Root==a.Root || Ties[j].At==a.At) return false;
                bool found=false;
                foreach(var h in s.Hits) {
                    if(h.At!=a.At && (h.Root!=a.Root || h.Order!=0)) continue;
                    if(h.From!=i || !a.Matches(h) || h.Drawn!=0 && h.Drawn!=Kits[i].Items[10]+1) return false;
                    found=true;
                }
                if(!found && a.At>=s.Hits[0].At) return false;
                if((Kits[i].Used&(1<<10))==0 && (s.Team>0 && s.Enemy>0 || s.Latest.At!=a.At)) return false;
            }
            return true;
        }
    }

    internal sealed partial class NightCombat
    {
        DrawBag ribbonFaces;
        internal void RibbonSeed(uint seed) { ribbonFaces=new DrawBag(seed^0x71a3df49u); }
        void TieRibbon(Impact h,ref int amount)
        {
            if(!n.Ribbons || !n.Final || playSlot!=10 || h.Cause!=Technique.Basic || h.Double ||
                h.Partner>=0 || amount==0 || !NightRibbon.Allowed(s.Turn.Kind)) return;
            ref var note=ref n.Ties[h.From];
            if(note.Seen) return;
            note=new RibbonNote { Root=h.Root, At=h.At, Stub=s.Turn.Stub, Raw=h.Raw, Aim=h.Original,
                Result=NightRibbon.Outcome(ribbonFaces.Pick(NightRibbon.Faces)),
                Bonus=NightRibbon.Ready(s,h.From,h.Original) };
            amount=note.Amount(K(h.From));
        }
    }
}

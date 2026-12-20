using System;

namespace Sillyeok
{
    // The first employee with an unmodified card after the first knockout
    // rides the prop. The wheel, movement, cosmetics and card order never
    // consult this random stream. No pending outcomes go over the wire.
    public static class NightStunt
    {
        public const int Windup=34, Faces=8, Acts=4;
        public const int Opponent=0, Rider=1, Next=2;
        public const string Trigger="첫 적 퇴장 뒤 보통 표로 움직이는 첫 직원 · 길마다 한 번";
        public static readonly string[] Props={
            "인간 뽑기","튜브 급류","착불 특송","귀신 거울","인간 대포","막차 돌진"
        };
        public static readonly string[] Local={
            "당첨자 집게","동전 교환기","인형 포장기","목마 크레인","핀볼 집게",
            "너울 튜브","수중 엘리베이터","해적선 파도","빙산 미끄럼틀","고속 부표",
            "야식 오토바이","주인 찾기","반품 컨베이어","오발송 센터","급식 배식대",
            "쌍둥이 거울","퇴마 카메라","심야 재상영","시계 속 유령","복제 실험대",
            "행진 발사대","불꽃 대포","속보 생중계","앙코르 포대","풍선 추진기",
            "막차 버스","막배 셔틀","막차 특급","공항 곤돌라","활주로 셔틀"
        };
        public static readonly string[] Names={
            "경품 투하","수령인 착오","특대 당첨","집게 미끄럼",
            "파도타기","역류 주의","구조 성공","적 구조 성공",
            "폭탄 배달","야식 도착","반품 폭탄","적 회식",
            "귀신 들림","거울 반사","대리 치료","악령 소생",
            "축포 발사","불발 사고","앵콜 공연","역방향 발사",
            "정시 출발","문에 끼임","급행 통과","무임승차"
        };
        public static readonly string[] Lines={
            "나 뽑혔어!","수령인이 너래!","사은품 나야!","손이 미끄러…",
            "나 서핑 배웠어!","난 물에 약해!","살았다!","잘못 건졌다!",
            "착불입니다!","내가 시켰어!","반품 안 돼요!","맛있게 드세요!",
            "뒤에 누구야?","앞에 나잖아!","의사 선생님?","그걸 살려?",
            "나도 불꽃이다!","불 붙인 거 맞아?","한 번 더!","대포가 거꾸로야!",
            "안 타면 간다!","내려요! 내려!","정차 안 합니다!","넌 표도 없잖아!"
        };
        // Each district visits all four departments once plus one overloaded
        // site. The order changes with the route; the assignment never does.
        public static readonly byte[] Motor={
            0,2,3,1,4, 1,4,0,2,3, 1,2,0,3,4,
            2,0,4,3,1, 3,0,1,2,4, 3,1,4,2,0
        };
        public static readonly byte[] To={
            0,2,0,1,  0,1,1,0,  0,2,2,0,
            0,1,2,0,  0,2,0,1,  0,2,0,0
        };
        public static readonly int[] Force={
            -1,-1,-2,-2,  -1,-1,1,1,  -1,1,-2,2,
            -1,-1,1,1,  -1,-1,-2,-2,  -1,-1,-2,1
        };
        public static readonly string[] Extras={
            "집게가 직원을 들어 올려 던진다","공격은 맞지 않은 편, 회복은 받는 편에 방어막 +2",
            "반품 폭탄과 적 회식은 위력 두 배","직전 체력 변화의 크기만큼 위력 추가 · 최대 +4",
            "적에게 쏘면 합동기 가득 · 우리에게 쏘면 0","모은 승차권 한 장마다 위력 +1"
        };

        public static int Pick(int roll) => (uint)roll>=Faces?throw new ArgumentOutOfRangeException(nameof(roll)):
            roll<4?0:roll<6?1:roll-4;
        public static string Rate(int which) => which%Acts==0?"50%":which%Acts==1?"25%":"12.5%";
        public static int Seat(int which,int actor,int count) =>
            To[which]==Opponent?-1:To[which]==Rider?actor:(actor+1)%count;
        public static string Target(int which) => To[which]==Opponent?"적":To[which]==Rider?"자신":"옆 동료";
        public static string Effect(int which) => Target(which)+(Force[which]<0?" 피해":" 회복")+
            (Math.Abs(Force[which])==2?" ×2":"");
        public static int Bonus(int zone,NightKit k) => Motor[zone]==4?1:
            NightWork.Department(k.Main)==Motor[zone]?2:0;
        public static int Base(int zone,NightKit k) => 2+NightWork.Rank(k)+Bonus(zone,k);
        public static string MotorText(int zone) => Motor[zone]==4?"과부하 · 모두 +1":NightWork.Dept[Motor[zone]]+" +2";
        public static int Extra(Frame s) => s.Night.Leg==5?s.Night.Tickets:
            s.Night.Leg==3 && s.Latest!=null?Math.Min(4,Math.Abs(s.Latest.Delta)):0;

        public static bool Ready(Frame s)
        {
            var n=s?.Night;
            return n!=null && n.Stunts && !n.Boss && n.StuntRoll==0 && n.Pack.Gone!=0;
        }

        // Called only on a normal, non-gilded employee action. Equipment,
        // contact limits and reactions keep using the full normal resolver.
        internal static void Mount(Frame s,DrawBag bag,ref int target,ref int value)
        {
            if(!Ready(s)) return;
            var n=s.Night;
            int which=n.Leg*Acts+Pick(bag.Pick(Faces));
            n.StuntRoll=s.Roll;
            n.StuntAt=s.Now;
            n.StuntBy=s.Actor;
            n.StuntId=which;
            n.StuntPower=Base(n.Zone,n.Kits[s.Actor])+Extra(s);
            n.ActsSeen|=n.Mask;
            target=Seat(which,s.Actor,s.Count);
            value=Force[which]*n.StuntPower;
        }
    }

    public sealed partial class NightState
    {
        public bool Stunts;
        public int StuntRoll, StuntAt, StuntBy, StuntId, StuntPower, ActsSeen;
        // Hits only retains the twelve newest contacts. Keep the rider's
        // receipt for the rest of this street, including late reconnects.
        public int StuntSeat, StuntDelta, StuntTeam, StuntEnemy, StuntCharge;
        public bool Arrived => StuntSeat!=0;
        public int StuntTo => StuntSeat-2;
        internal void NoteRide(Frame s,Impact h)
        {
            if(!Mounted(h)) return;
            StuntSeat=h.To+2; StuntDelta=h.Delta;
            // A heal can carry a parade across the finish. Record the
            // health actually left on the float, before the cast runs off.
            StuntTeam=s.Team; StuntEnemy=Parade>0?Pack.Total:s.Enemy; StuntCharge=s.Charge;
        }
        public int StuntCount => NightCatalog.Bits(ActsSeen);
        public bool Mounted(Frame s) => StuntRoll!=0 && StuntRoll==s.Roll && s.Streak==0 && s.Phase==Phase.Fight && !s.Between;
        public bool Mounted(Impact h) => StuntRoll!=0 && h!=null && h.Root==StuntRoll && h.Order==0;
        public string StuntTitle => StuntRoll==0?"":NightStunt.Names[StuntId];
        internal bool ValidStunt(Frame s)
        {
            if(!Stunts && (ActsSeen!=0 || StuntRoll!=0) || Stunts && s.Turn?.Gold!=true ||
                (ActsSeen&~(Visited&0x777777))!=0 || (StuntRoll!=0)!=((ActsSeen&Mask)!=0)) return false;
            if(!Arrived && (StuntDelta!=0 || StuntTeam!=0 || StuntEnemy!=0 || StuntCharge!=0)) return false;
            if(Arrived && (StuntRoll==0 || StuntTo< -1 || StuntTo>=s.Count ||
                (uint)StuntTeam>s.MaxTeam || (uint)StuntEnemy>s.MaxEnemy || (uint)StuntCharge>s.Capacity ||
                StuntDelta< -s.MaxTeam || StuntDelta>s.MaxTeam ||
                (uint)((StuntTo<0?StuntEnemy:StuntTeam)-StuntDelta)>(StuntTo<0?s.MaxEnemy:s.MaxTeam))) return false;
            if(Parade>0 && Arrived && Mounted(s.Latest) && (s.Latest.At==s.Now || s.Phase!=Phase.Fight) && StuntEnemy!=Pack.Total) return false;
            if(StuntRoll==0) return StuntAt==0 && StuntBy==0 && StuntId==0 && StuntPower==0;
            if((uint)StuntRoll>s.Roll || (uint)StuntBy>=s.Count || (uint)(StuntId-4*Leg)>=4 ||
                StuntAt<s.Since && s.Phase==Phase.Fight || (uint)StuntAt>s.Now ||
                s.Phase==Phase.Draw || Boss || Pack.Gone==0) return false;
            int power=NightStunt.Base(Zone,Kits[StuntBy]);
            if(StuntPower<power || StuntPower>power+(Leg==5?Tickets:Leg==3?4:0) ||
                Leg==5 && StuntPower!=power+Tickets) return false;
            if(Arrived==Mounted(s)) return false;
            if(Mounted(s) && (s.TargetAt-s.PhaseTicks>NightStunt.Windup+(Pack.LastEntry==StuntAt?8:0) ||
                s.Actor!=StuntBy || s.Turn.Kind!=Surprise.Normal || s.Turn.Gilded!=0 ||
                s.Turn.Step!=TurnStep.Acting || NightStunt.Extra(s)+power!=StuntPower)) return false;
            foreach(var h in s.Hits)
                if(Mounted(h) && (h.To!=StuntTo || h.Delta!=StuntDelta || h.From!=StuntBy || h.At<StuntAt || h.Original!=NightStunt.Seat(StuntId,StuntBy,s.Count))) return false;
            return true;
        }
    }
}

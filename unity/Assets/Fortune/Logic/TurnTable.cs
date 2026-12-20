using System;

namespace Sillyeok
{
    public enum TurnStep { None, Picking, Spinning, Showing, Acting, Landing }
    public enum Surprise { Normal, Lucky, Unlucky, Odd, Ride, Black, Gold, Signal, Clause, Visitor, Mask }

    // The 200 equally likely stubs are the single source for the printed ranges,
    // the relay and both forecasts. Two faces for each ride, one per side.
    public static class TurnTable
    {
        public const int Tickets=200, Rare=12, RideFace=20, LastRide=Rare+RideFace*2;
        public const int Spin=7, Landing=12, OnlineSeconds=8;
        public static Surprise Kind(int stub) => MaskTicket.Is(stub)?Surprise.Mask:VisitorTicket.Is(stub)?Surprise.Visitor:ClauseTicket.Is(stub)?Surprise.Clause:SignalTicket.Is(stub)?Surprise.Signal:GoldTicket.Is(stub)?Surprise.Gold:BlackTicket.Is(stub)?Surprise.Black:stub<1 || stub>LastRide?Surprise.Normal:
            stub<=4?Surprise.Lucky:stub<=8?Surprise.Unlucky:stub<=Rare?Surprise.Odd:Surprise.Ride;
        public static bool GoodRide(int stub) => stub>Rare && stub<=Rare+RideFace;
        public static int Duration(int stub) => MaskTicket.Is(stub)?(MaskTicket.Fit(stub)>=MaskTicket.Promotion?96:65):VisitorTicket.Is(stub)?66:ClauseTicket.Is(stub)?147:SignalTicket.Is(stub)?123:GoldTicket.Is(stub)?144:BlackTicket.Is(stub)?(stub>=209?91:70):stub<=Rare?46:stub<=LastRide?24:4;
        public static readonly string[] Categories={"보통","대박","쪽박","기묘","장치","검은 표","금박 표","방송 사고","깨알 약관","손님 난입","탈 대타"};
        public static readonly string[] Names={
            "", "퇴근 도장","평생 이용권","백발백중","안전 요원",
            "체력 압류","무한 리필","전원 자폭","철벽 서비스",
            "몸값 교환","거꾸로 데이","모 아니면 도","인기 폭발"
        };
        // Basic here includes charged duets. Equipment, status and chain
        // reactions still resolve after changing the underlying card.
        public static readonly string[] Rules={
            "", "나와 있는 적 전원 체력 1", "팀 체력과 합동기 모두 가득", "우리 카드 전부 적에게 피해 8", "우리 카드로 아군을 때리면 회복",
            "팀 체력 1, 합동기 0", "나와 있는 적 전부 완치, 우리 회복도 적에게", "우리 카드 전부 자신에게 피해 4", "우리 카드로 적을 때리면 적 회복",
            "팀과 출전 중인 적의 체력 비율 교환", "우리 카드의 피해와 회복 반전", "우리 카드 위력이 1 또는 8, 반반", "우리 카드 전부 한 사람에게 집중"
        };
        public static readonly string[] Rides={
            "경품 집게","코인 피버","인형 배달","회전목마","핀볼 범퍼",
            "인공 파도","심해 기포","물대포","고드름 비","쾌속 보트",
            "야식 카트","분실물 택배","반송 특급","컨베이어","급식 시간",
            "반사 거울","유령 등불","심야 영사기","뻐꾸기 시계","광선 실험",
            "꽃가루 행진","폭죽 발사","생방송","무대 조명","풍선 비행",
            "막차 버스","야간 여객선","순환 열차","구름 곤돌라","이륙 신호"
        };
        public static int Zone(Frame s) => s.Night!=null?s.Night.Zone:s.Stage==0?0:s.Stage==1?4:24;
        public static string RideName(Frame s) => s.Night!=null?Rides[s.Night.Zone]:
            s.Stage==0?"부두 집게":s.Stage==1?"범퍼카":"경품 풍선";
        public static readonly string[] RideRules={
            "우리 카드로 적을 때리면 피해 +2 (최대 8)", "우리 카드로 적을 때리면 피해 -2 (최소 1)",
            "나온 적마다 남은 체력 ¼ 감소", "팀의 남은 체력 ¼ 감소",
            "팀 최대 체력의 20% 회복", "나온 적마다 최대 체력의 20% 회복",
            "우리 회복 카드 전부 아군에게", "우리 회복 카드 전부 적에게",
            "우리 카드의 적 피해 2배 (최대 8)", "우리 카드의 아군 피해 2배 (최대 8)",
            "적 맨 마지막, 합동기 가득", "적 맨 처음, 합동기 0"
        };
        public static string RideRule(Frame s,bool good) => RideRules[(Zone(s)/5)*2+(good?0:1)];
        public static string Number(int stub) => MaskTicket.Is(stub)?MaskTicket.Number(stub):VisitorTicket.Is(stub)?VisitorTicket.Number(stub):ClauseTicket.Is(stub)?ClauseTicket.Number(stub):SignalTicket.Is(stub)?SignalTicket.Number(stub):GoldTicket.Is(stub)?GoldTicket.Number(stub):BlackTicket.Number(stub);
        public static string Rate(int stub) => MaskTicket.Is(stub)?MaskTicket.Rates[MaskTicket.Fit(stub)]:VisitorTicket.Is(stub)?VisitorTicket.Rate(stub):ClauseTicket.Is(stub)?ClauseTicket.Rate:SignalTicket.Is(stub)?SignalTicket.Rate:GoldTicket.Is(stub)?GoldTicket.Rate:BlackTicket.Rate(stub);
        public static string Name(Frame s,int stub) => MaskTicket.Is(stub)?MaskTicket.Name(stub):VisitorTicket.Is(stub)?VisitorTicket.Names[stub-VisitorTicket.First]:ClauseTicket.Is(stub)?ClauseTicket.Names[stub-ClauseTicket.First]:SignalTicket.Is(stub)?SignalTicket.Names[stub-SignalTicket.First]:GoldTicket.Is(stub)?GoldTicket.Names[stub-GoldTicket.First]:BlackTicket.Is(stub)?BlackTicket.Names[stub-BlackTicket.First]:stub<1 || stub>LastRide?"보통":stub<=Rare?Names[stub]:RideName(s);
        public static string Rule(Frame s,int stub) => MaskTicket.Is(stub)?MaskTicket.Rule(stub):VisitorTicket.Is(stub)?VisitorTicket.Rules[stub-VisitorTicket.First]:ClauseTicket.Is(stub)?ClauseTicket.Rules[stub-ClauseTicket.First]:SignalTicket.Is(stub)?SignalTicket.Rules[stub-SignalTicket.First]:GoldTicket.Is(stub)?GoldTicket.Rules[stub-GoldTicket.First]:BlackTicket.Is(stub)?BlackTicket.Rules[stub-BlackTicket.First]:stub<1 || stub>LastRide?"기본 확률대로 진행":stub<=Rare?Rules[stub]:
            RideRule(s,GoodRide(stub));

        // Never finish a fight without a hit. Only visible living enemies
        // participate, so the next wave and uncollected keys remain valid.
        static int Change(int stub,int life,int cap,int other,int otherMax)
        {
            switch(stub) {
                case 1: case 5: return 1;
                case 2: case 6: return cap;
                case 9: return Math.Max(1,(other*cap+otherMax/2)/otherMax);
                default: return life;
            }
        }
        static int RideLife(int area,int life,int cap) =>
            area==1?Math.Max(1,life-(life+3)/4):Math.Min(cap,life+(cap+4)/5);

        internal static void PlaceRival(TurnState t,bool last)
        {
            int index=Array.IndexOf(t.Order,-1),end=t.Order.Length-1;
            if(last) Array.Copy(t.Order,index+1,t.Order,index,end-index);
            else Array.Copy(t.Order,0,t.Order,1,index);
            t.Order[last?end:0]=-1;
        }

        internal static void Apply(Frame s,DrawBag tricks)
        {
            var t=s.Turn;
            int stub=t.Stub,area=Zone(s)/5;
            bool good=GoodRide(stub),ride=Kind(stub)==Surprise.Ride;
            bool street=s.Night!=null && !s.Night.Boss;
            var pack=street?s.Night.Pack:null;
            int team=s.Team,foes=s.Enemy,charge=s.Charge;
            int current=foes,cap=s.MaxEnemy,live=0;
            if(street) {
                current=cap=0;
                live=pack.InPlay;
                for(int i=0;i<pack.Count;i++) if((live&(1<<i))!=0) {
                    current+=pack.Life[i]; cap+=s.Night.UnitHP(i);
                }
            }
            if(stub==2 || stub==5 || stub==9) s.Team=Change(stub,team,s.MaxTeam,current,cap);
            if(stub==2 || stub==5) s.Charge=stub==2?s.Capacity:0;
            if(ride && (area==1 || area==2) && (area==2)==good) s.Team=RideLife(area,team,s.MaxTeam);
            bool affectFoes=ride && (area==1 || area==2) && (area==1)==good;
            if(stub==1 || stub==6 || stub==9 || affectFoes) {
                if(street) {
                    for(int i=0;i<pack.Count;i++) if((live&(1<<i))!=0) {
                        int hp=pack.Life[i],max=s.Night.UnitHP(i);
                        pack.Life[i]=affectFoes?RideLife(area,hp,max):Change(stub,hp,max,team,s.MaxTeam);
                    }
                    s.Enemy=pack.Total;
                } else s.Enemy=affectFoes?RideLife(area,foes,cap):Change(stub,foes,cap,team,s.MaxTeam);
            }
            if(ride && area==5) {
                PlaceRival(t,good);
                s.Charge=good?s.Capacity:0;
            }
            if(BlackTicket.Is(stub)) BlackTicket.Open(s);
            if(GoldTicket.Is(stub)) GoldTicket.Open(s);
            if(SignalTicket.Is(stub)) SignalTicket.Open(s);
            if(ClauseTicket.Is(stub)) ClauseTicket.Open(s);
            if(VisitorTicket.Is(stub)) VisitorTicket.Open(s,tricks);
            if(MaskTicket.Is(stub)) MaskTicket.Open(s);
            if(street && s.Night.Detour>0) s.Night.AfterReveal();
            t.TeamChange=s.Team-team; t.FoeChange=s.Enemy-foes; t.PowerChange=s.Charge-charge;
        }

        internal static void Card(Frame s,DrawBag bag,ref int target,ref int value)
        {
            var t=s.Turn;
            int stub=t.Stub;
            // Only ordinary turns inherit the gold card rule. Other events
            // resolve in full, and unused work punches stay available.
            if(MaskTicket.Is(stub)) { MaskTicket.Card(s,ref target,ref value); return; }
            if(VisitorTicket.Is(stub)) { VisitorTicket.Card(s,bag,ref target,ref value); return; }
            if(ClauseTicket.Is(stub)) { ClauseTicket.Card(s,bag,ref target,ref value); return; }
            if(SignalTicket.Is(stub)) { SignalTicket.Card(s,bag,ref target,ref value); return; }
            if(GoldTicket.Applies(t)) { GoldTicket.Card(s,bag,ref target,ref value); return; }
            // Other players' card choices, timing and movement never consume this stream.
            switch(stub) {
                case 3: target=-1; value=-8; break;
                case 4: if(target>=0 && value<0) value=-value; break;
                case 6: if(value>0) target=-1; break;
                case 7: target=s.Actor; value=-4; break;
                case 8: if(target<0 && value<0) value=-value; break;
                case 10: value=-value; break;
                case 11: value=Math.Sign(value)*(bag.Pick(2)==0?1:8); break;
                case 12: target=t.Star; break;
                default:
                    if(BlackTicket.Is(stub)) { BlackTicket.Card(s,ref target,ref value); return; }
                    var kind=Kind(stub);
                    if(kind==Surprise.Normal) {
                        NightStunt.Mount(s,bag,ref target,ref value);
                        NightWork.Play(s,bag,ref target,ref value);
                    }
                    // Opening-only tickets (1, 2, 5 and 9) have already
                    // changed HP. They must not also roll a hostile ride.
                    if(kind!=Surprise.Ride) return;
                    bool good=GoodRide(stub);
                    switch(Zone(s)/5) {
                        case 0:
                            if(value<0 && target<0) value=good?Math.Max(-8,value-2):Math.Min(-1,value+2);
                            break;
                        case 3:
                            if(value>0) target=good?bag.Pick(s.Count):-1;
                            break;
                        case 4:
                            if(value<0 && (target<0)==good) value=Math.Max(-8,value*2);
                            break;
                    }
                    break;
            }
        }
    }
}

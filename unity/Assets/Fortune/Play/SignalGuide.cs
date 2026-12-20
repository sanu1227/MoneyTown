using UnityEngine;
using C=Sillyeok.NightCatalog;
using static Sillyeok.Board;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        static readonly int[] BroadcastColors={0x80efd2,0xff8793,Sun,0x95dfff,0xcbadff,0xffb068};
        static readonly ParkProp[] BroadcastArt={ParkProp.Lightning,ParkProp.Vinyl,ParkProp.Gift,
            ParkProp.FirstAid,ParkProp.Cup,ParkProp.Token};
        static readonly string[] BroadcastText={
            "첫 타자가 적에게 피해 77.\n나머지는 첫 타자를 7씩 회복.",
            "첫 타자가 옆 동료에게 피해 77.\n나머지는 첫 타자를 7씩 회복.",
            "친구들이 포수 체력을 7씩 회복.\n포수는 적 또는 자신에게 피해 77. 반반!",
            "양쪽 체력 1. 첫 타자는 39 회복,\n나머지는 7 피해. 대상은 매번 반반.",
            "차례대로 피해 7 → 14 → 28 → 56.\n매번 적과 자신 중 반반.",
            "저금통에 피해 7씩. 마지막에 적에게\n잃은 팀 체력 × 4 + 1 피해. 최대 77."
        };
        // Labels live only in the gallery. In a live broadcast no possible
        // outcome, target or hidden coin is read from the footage.
        static readonly string[] BroadcastPairs={
            "마지막 출근","인수인계","비밀 채팅","스피커폰","오발 주의","배송 완료",
            "구조 성공","VIP 손님","전석 매진","피날레","만기 해지","잔액 부족"
        };
        static readonly string[] BroadcastEnd={
            "한마디에 남은 체력 60이 다 날아갔다.",
            "한 명은 퇴사했는데 아직 출근 대기자가 있다.",
            "팀 체력 5. 다행히 회식 메뉴는 사탕 두 배.",
            "옆 사람에게 갈 뒷담화를 막차가 대신 들었다.",
            "다 같이 살려 놓은 포수가 자기한테 쐈다.",
            "박스는 멀쩡하다. 막차가 안 보인다.",
            "팀 체력 1에서 79로. 이번엔 사람을 살렸다.",
            "막차에 인공호흡한 사람 누구야?",
            "네 명이 차례로 자기한테 앵콜을 요청했다.",
            "두 번은 우리 쪽, 두 번은 저쪽. 순서가 살렸다.",
            "저금통이 69를 갚고 막차가 남은 3을 냈다.",
            "체력 21에서 7씩 세 번. 찾으러 갈 사람이 없다."
        };

        bool HasSignals => OnNight && Trip.Signals && game.Turn!=null;
        bool Scheduled => HasSignals && Trip.ShowSlot && (game.Phase==Phase.Draw ||
            game.Turn.Number==1 && (game.Picking || game.Turn.Step==TurnStep.Spinning));
        int RemainingShows => SignalTicket.Count-C.Bits(Trip.Shown);
        string ShowOdds(int left)
        {
            if(left==1) {
                int remaining=SignalTicket.All&~Trip.Shown;
                if(remaining==0) return "마지막 방송";
                int at=0;
                while((remaining&(1<<at))==0) at++;
                return SignalTicket.Names[at]+" 확정";
            }
            return "남은 "+left+"종   ·   각각 1/"+left;
        }
        string BroadcastRates() => Scheduled?
            "특집 첫 턴   /   "+ShowOdds(RemainingShows)+"   ·   F9 편성표":
            "희귀 6%   검은 표 0.5%   금박 0.00004%   방송 0.000006%   장치 20%";

        // The two check columns are drawn from the same masks as the server.
        // They describe which shows have aired, never which is up next.
        void BroadcastGuide()
        {
            bool party=Trip.Party;
            ui.NextGroup();
            ui.Box(0,0,1600,900,Ink,0,.92f);
            ui.Box(0,0,1600,8,Sun);
            ui.Badge(61,34,166,66,Coral,8);
            ui.Oval(92,67,19,19,Ink);
            ui.Words("198",108,32,105,66,38,Ink);
            ui.Words(party?"특집 편성표":"방송 사고",254,23,403,88,47,Sun,Left);
            string header=party?Scheduled?"이번 첫 턴    "+ShowOdds(RemainingShows):"첫 길과 보스전 첫 턴에 한 번씩":
                "원정 한 턴마다   /   종류당 1억 분의 1";
            ui.Words(header,619,42,620,61,27,White,Left);
            Button("turnSignals","F9   기본표",1254,40,160,61,Aqua,21);
            Button("turnGuide","닫기",1422,40,130,61,Milk,21);
            ui.Words(party?"첫 길용과 보스전용 표가 6장씩 있어. 뽑은 표는 다시 넣지 않아.":
                "198번을 뽑으면 50만 장 중 6장에 방송이 들어 있어. 종류당 0.000001%, 여섯 종류 합쳐 0.000006%.",
                68,118,1475,56,23,Milk,Left);
            InsertCards(false,false,false);
            string footer=party?"특집 외 턴은 정규 확률   ·   특집 원정은 수첩과 보상에서 제외돼.":
                "사건은 한 턴 동안 우리 카드와 합동기에 적용돼. 자석과 방어막은 그 뒤에 작동해.";
            ui.Words(footer,67,804,1040,65,22,Aqua,Left);
            ui.Words(network?game.Picking?"선택 "+game.Turn.Seconds+"초 남음":"온라인 진행 중":"F2   닫기",1105,804,430,65,23,Sun,Right);
        }

        void InsertCards(bool clauses,bool cinema,bool stamps)
        {
            bool inGame=!cinema && !stamps;
            bool party=inGame && !clauses && Trip.Party;
            float top=stamps?332:cinema?204:187;
            float gap=stamps?175:201;
            float height=gap-15;
            if(cinema) {
                ui.Words(clauses?"깨알 약관 6종   ·   한 턴에 각각 10억 분의 1":"방송 사고 6종   ·   한 턴에 각각 1억 분의 1",66,137,760,57,26,Sun,Left);
                ui.Words("한 장에 두 편씩. 옆의 얼굴을 누르면 시작해.",818,137,714,57,24,Milk,Right);
            }
            if(stamps) {
                ui.Words((clauses?"깨알 약관":"방송 사고")+"    /    정규 원정에서 만난 뒤 구간 정산 시 도장이 찍혀.",
                    62,265,977,58,23,Milk,Left);
                ui.Words("특집·체험·시연은 기록 제외",1075,265,455,58,22,Aqua,Right);
            }
            for(int i=0;i<6;i++) {
                float x=57+i%2*752,y=top+i/2*gap;
                int color=clauses?ClauseHues[i]:BroadcastColors[i],bit=1<<i;
                int ticket=clauses?ClauseTicket.First+i:SignalTicket.First+i;
                int mask=stamps?(clauses?Stamps.Clauses:Stamps.Broadcasts):
                    inGame?(clauses?game.Turn.ClauseMask:game.Turn.SignalMask):0;
                bool signed=(mask&bit)!=0;
                ui.Box(x+3,y+6,735,height,Ink,12);
                ui.Box(x,y,735,height,Milk,12);
                ui.Box(x+6,y+6,111,height-12,color,10);
                ui.Words(TurnTable.Number(ticket),x+10,y+9,104,45,23,Ink);
                float mid=y+height*.57f;
                ui.Prop(clauses?ClauseArt[i]:BroadcastArt[i],new Vector2(x+59,mid+10),81,81,-10);
                ui.Words(TurnTable.Name(null,ticket),x+134,y+8,326,55,31,Ink,Left);
                ui.Words(clauses?ClauseText[i]:BroadcastText[i],x+134,y+56,354,height-63,20,Indigo,Left);
                if(stamps && signed) {
                    ui.Badge(x+365,y+18,102,32,Berry,7);
                    ui.Words("목격",x+365,y+16,102,34,18,White);
                }
                if(cinema || stamps) {
                    for(int j=0;j<2;j++) {
                        int id=i*2+j,index=(clauses?TurnSample.ClauseStart:TurnSample.SignalStart)+id;
                        float a=x+498+j*113;
                        bool hit=Area(stamps?"nightSealShow"+id:"turnFilmPick"+index,a,y+10,107,height-20);
                        ui.Box(a,y+10,106,height-20,hit?Sun:Ink,7);
                        float face=stamps?75:87;
                        ui.Portrait(j==0,TurnSample.Performer(index),a+53-face/2,y+18,face,j==1);
                        ui.Words(TurnSample.Boss(index)?"막차":clauses?"일반전":"첫 길",a+2,y+height-77,102,29,17,hit?Ink:color);
                        ui.Words(clauses?ClausePairs[id]:BroadcastPairs[id],a+1,y+height-50,104,33,19,hit?Ink:White);
                    }
                } else if(clauses && Trip.Waiver) SignatureStatus(x+501,y+37,bit,color);
                else if(party) {
                    for(int j=0;j<2;j++) {
                        bool used=((j==0?Trip.StreetShows:Trip.BossShows)&bit)!=0;
                        float a=y+27+j*70;
                        bool next=Scheduled && Trip.Boss==(j==1) && !used;
                        ui.Box(x+501,a,211,58,next?color:used?Indigo:Ink,7);
                        ui.Words((j==0?"첫 길     ":"보스     ")+(used?"방송 끝":next?RemainingShows==1?"확정":"1/"+RemainingShows:"대기"),x+509,a,193,54,22,next?Ink:used?Aqua:White);
                    }
                } else {
                    ui.Box(x+500,y+34,207,117,Ink,11);
                    ui.Words(TurnTable.Rate(ticket),x+503,y+40,202,53,clauses?25:28,color);
                    ui.Words(signed?"이번 원정에 등장":clauses?"10억 분의 1":"1억 분의 1",x+501,y+89,206,51,19,White);
                }
            }
        }
    }
}

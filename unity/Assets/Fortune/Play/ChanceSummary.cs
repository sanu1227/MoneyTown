using System.Globalization;
using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        // The normal slice is the remainder, not a second probability roll.
        // Keep the full precision on the linked tables. The diagram rounds
        // the two slices that can contain sub-million ticket faces.
        const double DeviceShare=2.0*TurnTable.RideFace/TurnTable.Tickets;
        static string RoundedShare(double ratio)
        {
            double tenths=System.Math.Round(1000*ratio);
            string prefix=System.Math.Abs(tenths-1000*ratio)>1e-9?"약 ":"";
            return prefix+(tenths/10).ToString("0.#",CultureInfo.InvariantCulture)+"%";
        }

        void GuideClock(bool brief)
        {
            var t=game.Turn;
            bool timed=network && game.Picking,due=false;
            string label=game.Phase==Phase.Result?"결산":!network?"잠시 멈춤":
                timed?PanelClock(out due):"온라인 진행 중";
            int color=due && t.Seconds<=3?Coral:due?Sun:Aqua;
            if(brief) ui.Words(label,945,36,353,56,25,color,Right);
            else ui.Words(label,1264,88,257,42,21,color,Right);
#if FESTIVAL_PROBE
            if(brief) summaryClock=ui.LastDropText;
#endif
        }

        void ShareLabel(float x,int color,string label,double chance)
        {
            ui.Box(x,510,22,30,color,5);
            ui.Words(label,x+43,491,211,68,29,Milk,Left);
            ui.Words(RoundedShare(chance),x+211,485,193,78,39,color,Right);
#if FESTIVAL_PROBE
            sharesRead[summaryIndex++]=ui.LastDropText;
#endif
        }

        // One basic action first picks a side, then one of its players.
        // Keep the same rounding on the pre-fight guide and the hit photo.
        static string PerPersonChance(int faces,int count)
        {
            int percent=ActionOdds.Percent(faces);
            return (percent*100%count==0?"":"약 ")+
                ((double)percent/count).ToString("0.##",CultureInfo.InvariantCulture)+"%";
        }

        (int count,int rule,string who,string misfire,string heal) seatChances;
        static readonly string[] SurfaceNotes=System.Array.ConvertAll(NightCatalog.Footing,
            floor=>floor+"    /    어디에 서도 뽑힐 확률은 같아");
        void ActionContext()
        {
#if FESTIVAL_PROBE
            summaryWho=summaryMisfire=summaryHeal=guideSurface=null;
#endif
            if(Street) {
                ui.Words(SurfaceNotes[(int)StreetMap.Floor(Trip.Zone)],530,325,999,49,23,Slate);
#if FESTIVAL_PROBE
                guideSurface=ui.LastDropText;
#endif
            }
            if(OnNight) return;
            if(game.Rule==MarketRule.Popular) {
                ui.Words("보통 표   ·   오발과 회복은 ‘인기 폭발’이 붙은 한 사람에게만 가",530,325,999,49,24,Milk);
#if FESTIVAL_PROBE
                summaryWho=ui.LastDropText;
#endif
                return;
            }
            int count=game.Count;
            if(seatChances.count!=count || seatChances.rule!=game.Rule)
                seatChances=(count,game.Rule,count+"명 중 나에게",
                    "오발 "+PerPersonChance(OddsFaces[1],count),"회복 "+PerPersonChance(OddsFaces[2],count));
            ui.Words(seatChances.who,530,325,250,49,24,Milk);
#if FESTIVAL_PROBE
            summaryWho=ui.LastDropText;
#endif
            ui.Words(seatChances.misfire,780,325,250,49,26,OddsColors[1]);
#if FESTIVAL_PROBE
            summaryMisfire=ui.LastDropText;
#endif
            ui.Words(seatChances.heal,1030,325,250,49,26,OddsColors[2]);
#if FESTIVAL_PROBE
            summaryHeal=ui.LastDropText;
#endif
            ui.Words("보통 표 기준",1280,325,249,49,23,Slate);
        }

        void SummarySheet()
        {
            var t=game.Turn;
            ui.Words("확률 한눈에",89,18,431,89,47,Sun,Left);
            GuideClock(true);

            bool known=OnNight?prediction.Battles>0 || nightTask!=null:oddsStage==game.Stage && !string.IsNullOrEmpty(estimate);
            int team=WaitingForFace?game.Team-t.TeamChange:game.Team;
            string number=known?(OnNight?WinGuess():estimate):team+" / "+game.MaxTeam;
            string caption=known?(OnNight?"이번 전투":Roster.Rounds[game.Stage])+" 시작 전 승률":"우리 팀 체력";
            ui.Box(85,128,417,218,Sun,17);
            ui.Box(94,136,398,202,Ink,15);
            ui.Words(caption,119,145,344,52,29,Milk);
#if FESTIVAL_PROBE
            summaryScope=ui.LastDropText;
#endif
            ui.Words(number,112,190,362,103,76,Sun);
#if FESTIVAL_PROBE
            summaryWin=ui.LastDropText;
#endif
            string basis=known?"모의전 "+(OnNight?prediction.Battles.ToString("N0",CultureInfo.InvariantCulture):SampleSize)+"판 기준":
                game.Count+"명이 함께 써";
            if(known && OnNight && prediction.Battles==0) basis="모의전 진행 중";
            ui.Words(basis,104,288,368,44,23,Slate);
            ui.Words(Signing || Scheduled?"둘째 턴부터 기본 행동":"우리 팀 기본 행동",552,124,472,63,33,Milk,Left);
            ui.Words("어떤 동작을 골라도 같아",1024,135,473,47,24,Aqua,Right);
            SetChances(game.Rule);
            ChanceColumns(530,204,999,showChanges:false);
            ActionContext();

            var rate=SpecialShare(t.Expanded,t.Gold,HasSignals,HasClauses,HasVisitors,HasMasks);
            double normal=1-DeviceShare-rate;
            ui.Box(75,385,1452,247,Indigo,18);
            ui.Words(sample!=null?"실제 경기의 턴 추첨":Signing || Scheduled?"둘째 턴부터 사건 추첨":"턴마다 한 장 추첨",
                113,393,579,85,37,Sun,Left);
            string note=WaitingForFace?(network?"추첨 중   ·   공개되면 여기에 표시돼":"확률표를 닫으면 추첨이 이어져"):
                Signing?"첫 턴에는 약관이 반드시 나와":Scheduled?"첫 턴에는 방송이 반드시 나와":
                sample!=null?"지금은 미리 정해진 사건 시연이야":
                t.Draws==0?"대박과 쪽박 모두 희귀 사건에 들어가":
                t.SpecialCount==0?"이번 판   "+t.Draws+"턴째   ·   아직 희귀 사건 없음":
                "희귀 "+t.SpecialCount+"회   ·   최근   "+TurnTable.Name(game,t.Rare[0]);
            ui.Words(note,693,411,793,52,25,Milk,Right);
#if FESTIVAL_PROBE
            summaryNote=ui.LastDropText;
            summaryIndex=0;
#endif
            ShareLabel(115,Milk,"보통",normal);
            ShareLabel(598,Aqua,"구역 장치",DeviceShare);
            ShareLabel(1075,Sun,"희귀 사건",rate);
            const float width=1368;
            float split=width*(float)normal,device=width*(float)DeviceShare;
            ui.Box(115,577,split-3,21,Milk);
            ui.Box(115+split,577,device-3,21,Aqua);
            ui.Box(115+split+device,577,width-split-device,21,Sun);
            ui.Words("종류별로 자세히 보기",90,654,495,62,27,Slate,Left);
            ui.Words(OnNight?"사건과 장비에 따라 실제 결과가 달라져":"사건과 도장에 따라 실제 결과가 달라져",562,651,940,62,23,Milk,Right);
        }
    }
}

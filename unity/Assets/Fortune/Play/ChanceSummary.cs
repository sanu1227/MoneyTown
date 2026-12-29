using System.Globalization;
using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        void GuideClock(bool brief)
        {
            var t=game.Turn;
            bool timed=network && game.Picking,due=false;
            string label=game.Phase==Phase.Result?"결과":!network?"일시 정지":
                timed?PanelClock(out due):"온라인 진행 중";
            int color=due && t.Seconds<=3?Coral:due?Sun:Aqua;
            if(brief) ui.Words(label,945,36,353,56,25,color,Right);
            else ui.Words(label,1264,88,257,42,21,color,Right);
#if FESTIVAL_PROBE
            if(brief) summaryClock=ui.LastDropText;
#endif
        }

        void DrawCount(float x,int color,string label,int count)
        {
            ui.Box(x,525,20,27,color,5);
            ui.Words(label,x+34,499,216,77,28,Milk,Left);
            ui.Words(count+"회",x+228,497,163,80,37,color,Right);
#if FESTIVAL_PROBE
            summaryCounts[summaryIndex++]=ui.LastDropText;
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

        void SummarySheet()
        {
            var t=game.Turn;
            ui.Words("전투 정보",89,18,431,89,47,Sun,Left);
            GuideClock(true);
            // The actual result is committed before the ticket turns over.
            // Keep both the health and event history at their public state.
            int team=WaitingForFace?game.Team-t.TeamChange:game.Team;
            ui.Box(85,128,417,218,Sun,17);
            ui.Box(94,136,398,202,Ink,15);
            ui.Words("팀 체력",119,145,344,52,29,Milk);
#if FESTIVAL_PROBE
            summaryScope=ui.LastDropText;
            guideSurface=null;
#endif
            ui.Words(team+" / "+game.MaxTeam,112,194,362,95,63,Sun);
#if FESTIVAL_PROBE
            summaryHealth=ui.LastDropText;
#endif
            ui.Words("난이도    "+Shift.Names[t.Level],104,288,368,44,24,Aqua);
            string title=Street?RoadGoal[(int)Trip.Goal]:OnNight?NightCatalog.Stage[Trip.Enemy]:
                Roster.Rounds[game.Stage]+"    ·    "+Roster.Beasts[game.Stage];
            ui.Words(title,556,125,943,67,36,White,Left);
#if FESTIVAL_PROBE
            summaryObjective=ui.LastDropText;
#endif
            ui.Words(BattleRule(),557,199,936,90,27,Milk,Left);
#if FESTIVAL_PROBE
            summaryRule=ui.LastDropText;
#endif
            if(Street) {
                ui.Words(RoadNote+"    ·    서 있는 위치는 대상 선정에 영향을 주지 않습니다.",557,295,950,59,23,Slate,Left);
#if FESTIVAL_PROBE
                guideSurface=ui.LastDropText;
#endif
            } else {
                ui.Words(OnNight?NightCatalog.StageRule[Trip.Enemy]:Roster.Signatures[game.Stage]+"    ·    "+Customs[game.Stage],557,286,936,76,24,Aqua,Left);
            }

            ui.Box(75,385,1452,247,Indigo,18);
            bool history=t.Draws>0 && !WaitingForFace;
            ui.Words(history?"이번 판 기록":"동작 선택",113,393,429,85,35,Sun,Left);
            string note=WaitingForFace?(network?"사건 공개 중":"닫으면 추첨이 이어집니다."):
                Signing?"첫 턴에 보스 규칙이 적용됩니다.":Scheduled?"첫 턴에 방송 사고가 발생합니다.":
                sample!=null?"선택한 사건 연습 중":t.Draws==0?"":
                t.SpecialCount==0?"총 "+t.Draws+"턴":"최근 사건    "+TurnTable.Name(game,t.Rare[0]);
            if(note.Length>0) ui.Words(note,542,411,944,52,26,Milk,Right);
#if FESTIVAL_PROBE
            summaryNote=note.Length==0?null:ui.LastDropText;
            summaryIndex=0;
            System.Array.Clear(summaryCounts,0,summaryCounts.Length);
            summaryHint=null;
#endif
            ui.Box(115,480,1368,2,Slate,0,.35f);
            if(history) {
                DrawCount(115,Milk,"일반 턴",t.Totals[0]);
                DrawCount(598,Aqua,"구역 장치",t.Totals[4]);
                DrawCount(1075,Sun,"희귀 사건",t.SpecialCount);
            } else {
                ui.Words("동작을 고르면 공격이나 회복이 무작위로 정해집니다.",116,494,1365,55,27,White,Left);
#if FESTIVAL_PROBE
                summaryHint=ui.LastDropText;
#endif
                ui.Words("아군을 맞히거나 적을 회복시킬 수도 있습니다.",116,551,1365,53,25,Aqua,Left);
            }
            ui.Words("사건 도감",90,654,495,62,27,Slate,Left);
        }
    }
}

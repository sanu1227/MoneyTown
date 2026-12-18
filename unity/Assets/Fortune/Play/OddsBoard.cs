using System.Globalization;
using System.Threading.Tasks;
using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        static readonly string[] OddsLabels={"상대 공격","아군 오발","아군 회복","상대 회복"};
        static readonly int[] OddsFaces={ActionOdds.Attack,ActionOdds.Misfire,ActionOdds.Heal,ActionOdds.Gift};
        static readonly string[] OddsValues=System.Array.ConvertAll(OddsFaces,n=>ActionOdds.Percent(n)+"%");
        static readonly int[] OddsColors={Sun,0xff887e,Aqua,0xe6acff};
        static readonly string SampleSize=Match.RoundOdds.Trials.ToString("N0",CultureInfo.InvariantCulture);
        Task<int> oddsJob;
        readonly string[] roundForecasts=new string[3];
        int oddsStage=-1,openingWins=-1;
        string estimate,sampleLine,signatureOdds;

        void ClearOdds(bool newRun=true)
        {
            if(newRun) {
                System.Array.Clear(roundForecasts,0,roundForecasts.Length);
                lastChime=0;
            }
            oddsJob=null;
            oddsStage=openingWins=-1;
            estimate=sampleLine=signatureOdds=null;
        }

        void StartOdds()
        {
            ClearOdds(false);
            bingoHint=CardHint();
            oddsStage=game.Stage;
            signatureOdds=Roster.SignatureInfo(game.Stage);
            estimate="계산 중";
            sampleLine="모의전 "+SampleSize+"판";
            // Start once on entry, not on every network snapshot. The worker has no
            // reference to the player. Skipping the intro or retrying never waits for it.
            var snapshot=new Match.RoundOdds(game);
            oddsJob=Task.Run(snapshot.CountWins);
        }

        void UpdateOdds()
        {
            if(oddsJob==null || !oddsJob.IsCompleted) return;
            if(oddsJob.Status==TaskStatus.RanToCompletion) {
                openingWins=oddsJob.Result;
                estimate=Match.RoundOdds.Estimate(openingWins);
                roundForecasts[oddsStage]=estimate;
                sampleLine="모의전 "+SampleSize+"판 중 "+openingWins.ToString("N0",CultureInfo.InvariantCulture)+"승";
            } else {
                if(oddsJob.Exception!=null) Debug.LogException(oddsJob.Exception);
                estimate="–";
                sampleLine="예측을 불러오지 못했어";
            }
            oddsJob=null;
        }

        void WinForecast()
        {
            // The fixed 1600 x 900 design surface is fitted by Board.Resize.
            ui.Box(928,35,510,120,Ink,24);
            ui.Box(918,23,510,120,Ink,24);
            ui.Box(923,28,500,110,Sun,23);
            ui.Box(926,31,272,104,Ink,22);
            ui.Words("이번 경기 예상 승률",943,41,232,47,26,Sun);
            ui.Words(sampleLine,938,88,224,36,19,White);
            ui.Words(estimate,1198,30,199,100,openingWins<0?39:65,Ink);
        }

        void ActionChances()
        {
            const float left=65,width=768,cell=width/4;
            ui.Words("우리 팀 행동 확률",left,346,267,49,29,White,TextAnchor.MiddleLeft);
            ui.Words("기본 행동 · 합동기   /   아군은 나 포함",left+284,351,width-284,43,22,Slate,TextAnchor.MiddleRight);
            const float mark=(cell-26)/ActionOdds.Faces;
            for(int i=0;i<OddsFaces.Length;i++) {
                int color=OddsColors[i];
                float column=left+i*cell;
                // Keep the ten faces above their own outcome, including in small windows.
                for(int j=0;j<ActionOdds.Faces;j++)
                    ui.Box(column+14+j*mark,400,mark-3,12,j<OddsFaces[i]?color:0x43435f,3);
                if(i>0) ui.Box(column,432,2,65,0x43435f);
                ui.Words(OddsValues[i],column,413,cell,63,46,color);
                ui.Words(OddsLabels[i],column,474,cell,38,23,White);
            }
        }

        void OddsRecap()
        {
            // Never describe a changing fight as though the estimate were live.
            bool available=oddsStage==game.Stage;
            ui.Box(547,143,476,available?197:142,Ink,9,.96f);
            int y=155;
            if(available) {
                ui.Words("시작 전 예상 승률",573,y,275,50,26,Sun,TextAnchor.MiddleLeft);
                ui.Words(estimate,833,y,155,50,34,Sun,TextAnchor.MiddleRight);
                y+=55;
            }
            ui.Words("우리 기본 행동 · 합동기",573,y,418,38,21,Slate,TextAnchor.MiddleLeft);
            for(int i=0;i<OddsFaces.Length;i++) {
                float x=573+(i%2)*221,line=y+37+i/2*36;
                ui.Words(OddsLabels[i],x,line,120,37,21,White,TextAnchor.MiddleLeft);
                ui.Words(OddsValues[i],x+115,line,68,37,23,OddsColors[i],TextAnchor.MiddleRight);
            }
        }
    }
}

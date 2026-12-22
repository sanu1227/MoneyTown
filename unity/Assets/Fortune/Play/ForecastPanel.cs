using System.Globalization;
using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        bool detailsOpen;
        readonly TrialSheet[] sheets=new TrialSheet[3];
        static readonly string[] Exits={"예선 탈락","준결승 탈락","결승 탈락","경품 획득"};
        static readonly int[] ExitColors={0xff836c,0xc7a1ff,Aqua,Sun};

        // Keep just the aggregate of the same simulations that produced the
        // opening prediction. Browsing the sheet cannot start another draw.
        sealed class TrialSheet
        {
            public readonly Match.RoundOdds.Forecast Sample;
            public readonly int[] Occurred,Ends=new int[4];
            public readonly string Returns;
            public readonly string[] Rates=new string[6],Totals=new string[4],Percent=new string[4];
            public readonly string[] Draw=new string[4],Counts=new string[4];

            public TrialSheet(Match.RoundOdds.Forecast f)
            {
                Sample=f;
                int rule=f.Rule;
                if(rule==MarketRule.Payback)
                    Returns="되갚기 예상    오발 "+Match.RoundOdds.Estimate(f.PaidDamage)+
                        "     회복 "+Match.RoundOdds.Estimate(f.PaidHeal)+"     둘 다 "+Match.RoundOdds.Estimate(f.PaidBoth);
                Occurred=new[]{f.Attacks,f.Misfires,f.Saves,f.Gifts,f.Duets,f.Doubles};
                var odds=ActionOdds.ForTeam(rule);
                int[] faces={odds.Attack,odds.Misfire,odds.Heal,odds.Gift};
                for(int i=0;i<4;i++) {
                    Draw[i]=ActionOdds.Percent(faces[i])+"%";
                    Counts[i]=Occurred[i].ToString("N0",CultureInfo.InvariantCulture)+"판";
                    Ends[i]=f.FinishCount(i);
                    Totals[i]=Ends[i].ToString("N0",CultureInfo.InvariantCulture)+"판";
                    Percent[i]=Match.RoundOdds.Estimate(Ends[i]);
                }
                for(int i=0;i<Rates.Length;i++) Rates[i]=Match.RoundOdds.Estimate(Occurred[i]);
            }
        }

        bool CanInspect => CanRead || (page==Page.Game && !menu && receiptOpen &&
            film==null && game?.Phase==Phase.Result);

        void ToggleDetails()
        {
            if(!CanInspect) return;
            // Reading the detailed sheet should never cost a solo player
            // the rest of the draw. Online clocks still belong to the host.
            if(!detailsOpen && CanRead && !network && !studyOdds && !FirstPreview) ReadLonger();
            detailsOpen=!detailsOpen;
            if(!detailsOpen && receiptOpen && !Invited) { ReturnToResult("oddsMore"); return; }
            focus=0;
            ClearChoices(options);
        }

        void OddsDetail(int stage,bool after)
        {
            var sheet=sheets[stage];
            if(sheet==null) {
                ui.Words(pendingOdds[stage]!=null?"모의전 "+SampleSize+"판 계산 중…":"모의전 결과를 불러오지 못했어.",
                    103,262,1388,227,43,Sun);
                return;
            }
            // All comparisons refer to the entire team in this one round,
            // even if the player entered from a single seat's receipt.
            var actual=after?RoundReceipt.Read(game,stage,-1):null;
            ui.Box(69,133,858,614,Ink,19);
            ui.Box(59,124,858,614,Milk,19);
            ui.Badge(88,146,253,60,Ink,11);
            ui.Words("우리 팀 행동",90,145,248,60,32,Sun);
            ui.Words(Roster.Rounds[stage]+"   /   "+Roster.Rules[game.Starts[stage].Rule],
                355,149,512,54,26,Indigo,TextAnchor.MiddleRight);
            ui.Words("기본 · 합동기",97,222,160,50,23,Indigo);
            ui.Words("매 추첨",256,222,149,50,23,Indigo);
            ui.Words("이 경기에서 한 번 이상",408,222,329,50,24,Indigo);
            ui.Words(after?"실제":"모의전",747,222,131,50,23,Indigo);
            ui.Box(94,272,781,4,Indigo);
            for(int i=0;i<4;i++) {
                int dye=DrawInk[i];
                float y=279+70*i;
                ui.Box(97,y+12,9,42,dye,2);
                ui.Words(OddsLabels[i],121,y,147,63,25,Ink,TextAnchor.MiddleLeft);
                ui.Words(sheet.Draw[i],264,y,131,63,29,Indigo);
                ui.Box(418,y+23,178,20,0xded3bf,4);
                ui.Box(418,y+23,178f*sheet.Occurred[i]/Match.RoundOdds.Trials,20,dye,4);
                ui.Words(sheet.Rates[i],595,y,148,63,28,dye);
                int times=actual==null?0:i==0?actual.Attacks:i==1?actual.Misfires:i==2?actual.Saves:actual.Gifts;
                string count=actual==null?sheet.Counts[i]:times+"번";
                ui.Words(count,749,y,123,63,24,Ink);
            }
            ui.Box(94,564,781,3,Indigo);
            for(int i=0;i<2;i++) {
                int x=99+394*i;
                ui.Box(x,590,372,66,Indigo,10);
                ui.Words(i==0?"합동기":"더블",x+15,589,104,66,22,Milk);
                ui.Words(sheet.Rates[4+i],x+113,589,145,66,28,Aqua);
                ui.Words(actual==null?"한 번 이상":(i==0?actual.Duets:actual.Doubles)+"번",x+253,589,109,66,19,Milk);
            }
            ui.Words(sheet.Returns??"같은 행동이 세 번 나와도 ‘한 번 이상’에선 한 판으로 세.",95,665,785,54,22,Ink);

            ExitChart(sheet,after);
        }

        void ExitChart(TrialSheet sheet,bool after)
        {
            int stage=sheet.Sample.Stage;
            int end=game.Won?3:game.Stage;
            ui.Box(948,128,592,611,Ink,18,.98f);
            ui.Words(SampleSize+"판의 최종 결과",976,151,523,77,36,Milk,TextAnchor.MiddleLeft);
            ui.Box(980,232,521,3,Slate);
            float start=980;
            for(int i=stage;i<=3;i++) {
                float w=521f*sheet.Ends[i]/Match.RoundOdds.Trials;
                if(w>0) ui.Box(start,258,w,36,ExitColors[i],0);
                start+=w;
            }
            int rows=4-stage;
            float gap=rows==4?69:rows==3?86:102;
            for(int i=stage;i<=3;i++) {
                float y=447+(i-stage-(rows-1)*.5f)*gap-31;
                int hue=ExitColors[i];
                ui.Box(981,y+8,10,46,hue,2);
                ui.Words(Exits[i],1007,y,163,62,26,hue,TextAnchor.MiddleLeft);
                ui.Words(sheet.Totals[i],1170,y,138,62,25,Milk,TextAnchor.MiddleRight);
                ui.Words(sheet.Percent[i],1325,y,170,62,31,hue,TextAnchor.MiddleRight);
                if(after && i==end) ui.Box(989,y+60,507,4,hue);
            }
            ui.Box(980,617,521,3,Indigo);
            if(after) {
                ui.Badge(986,641,504,67,ExitColors[end]);
                ui.Words("실제 결과     "+Exits[end],991,639,490,68,29,Ink);
            } else {
                ui.Words("이번 경기 승률",979,630,288,44,23,Milk,TextAnchor.MiddleLeft);
                ui.Words(roundForecasts[stage],1258,625,229,51,31,White,TextAnchor.MiddleRight);
                ui.Words(stage==2?"결승을 이기면 인형 획득!":"최종 우승 확률",979,676,347,44,23,Sun,TextAnchor.MiddleLeft);
                if(stage<2) ui.Words(titleForecasts[stage],1258,671,229,51,31,Sun,TextAnchor.MiddleRight);
            }
        }
    }
}

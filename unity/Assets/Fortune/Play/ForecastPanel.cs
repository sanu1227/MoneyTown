using System.Globalization;
using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        bool detailsOpen;
#if FESTIVAL_PROBE
        readonly TrialSheet[] sheets=new TrialSheet[3];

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

#endif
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

        void RoundDetails(int stage,bool after)
        {
            var opening=game.Starts[stage];
            var actual=after?RoundReceipt.Read(game,stage,-1):null;
            Paper(59,124,858,614,Milk,19);
            ui.Words(after?"팀 기록":"이번 라운드 도장",100,147,477,69,37,Ink,TextAnchor.MiddleLeft);
            ui.Words(Roster.Rounds[stage],587,151,278,61,28,Indigo,TextAnchor.MiddleRight);
            ui.Box(100,227,773,4,Indigo);
            if(after) {
                for(int i=0;i<4;i++) {
                    float y=242+89*i;
                    int times=i==0?actual.Attacks:i==1?actual.Misfires:i==2?actual.Saves:actual.Gifts;
                    ui.ChanceIcon(i,138,y+42,59);
                    ui.Words(OddsLabels[i],199,y,390,82,30,Ink,TextAnchor.MiddleLeft);
                    ui.Words(times+"회",605,y,234,82,35,Ink,TextAnchor.MiddleRight);
                }
                ui.Box(100,610,773,87,Indigo,10);
                ui.Words("합동기    "+actual.Duets+"회",113,608,360,87,27,Milk);
                ui.Words("두 배    "+actual.Doubles+"회",486,608,360,87,27,Milk);
            } else {
                float height=468f/game.Count;
                for(int i=0;i<game.Count;i++) {
                    int seat=PreviewSeat(i),stamp=opening.Stamps[seat];
                    float y=247+(i+.5f)*height;
                    if(seat==me) ui.Box(88,y-53,795,106,Sun,10);
                    ui.Seal(stamp,new Vector2(146,y),81);
                    ui.Words(NameOf(seat),211,y-45,243,90,28,Ink,TextAnchor.MiddleLeft);
                    ui.Words(Roster.Seals[stamp],459,y-49,390,51,28,Ink,TextAnchor.MiddleLeft);
                    ui.Words(Roster.EffectsFor(opening.Rule)[stamp],460,y,394,51,23,Indigo,TextAnchor.MiddleLeft);
                }
            }
            int level=game.Turn?.Level??0;
            ui.Box(948,124,592,614,Ink,18,.98f);
            ui.Words("난이도    "+Shift.Names[level],985,148,513,64,32,Sun,TextAnchor.MiddleLeft);
            ui.Words(Shift.Rules[level],986,213,513,51,25,Milk,TextAnchor.MiddleLeft);
            ui.Box(986,282,514,3,Indigo);
            ui.Words(Roster.Rules[opening.Rule],985,299,513,65,31,Aqua,TextAnchor.MiddleLeft);
            ui.Words(Roster.RuleInfo[opening.Rule],985,365,513,123,25,White,TextAnchor.UpperLeft);
            ui.Box(986,507,514,3,Indigo);
            ui.Words(Roster.Beasts[stage]+"   ·   "+Roster.Signatures[stage],985,524,513,68,30,Sun,TextAnchor.MiddleLeft);
            ui.Words(Customs[stage],986,599,513,105,25,White,TextAnchor.UpperLeft);
        }
    }
}

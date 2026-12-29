using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        static readonly string[] OddsLabels={"상대 공격","아군 오발","아군 회복","상대 회복"};
        readonly int[] OddsFaces=new int[4],oddsShift=new int[4];
        readonly string[] OddsValues=new string[4];
        bool changedOdds;
        int weightsRule=int.MinValue;
        static readonly int[] OddsColors=DuoArt.ChanceColors;
        static readonly string SampleSize=Match.RoundOdds.Trials.ToString("N0",CultureInfo.InvariantCulture);
        readonly Task<Match.RoundOdds.Forecast>[] pendingOdds=new Task<Match.RoundOdds.Forecast>[3];
        readonly string[] roundForecasts=new string[3];
        readonly string[] titleForecasts=new string[3];
        readonly int[] stagedWins={-1,-1,-1},stagedTitles={-1,-1,-1};
        int oddsStage=-1,openingWins=-1,titleWins=-1;
        string estimate,sampleLine,signatureOdds,titleEstimate;

        void SetWeight(int column,int faces,int normal)
        {
            OddsFaces[column]=faces;
            OddsValues[column]=ActionOdds.Percent(faces)+"%";
            oddsShift[column]=faces-normal;
            changedOdds|=faces!=normal;
        }

        void SetChances(int rule)
        {
            if(weightsRule==rule) return;
            weightsRule=rule;
            var current=ActionOdds.ForTeam(rule);
            var normal=ActionOdds.Standard;
            changedOdds=false;
            SetWeight(0,current.Attack,normal.Attack);
            SetWeight(1,current.Misfire,normal.Misfire);
            SetWeight(2,current.Heal,normal.Heal);
            SetWeight(3,current.Gift,normal.Gift);
        }

        // Keep all rounds of a tournament alive across reconnects.
        // Night predictions apply to just the current stop.
        CancellationTokenSource forecastLifetime;
        CancellationToken ForecastToken => (forecastLifetime??=new CancellationTokenSource()).Token;

        void CancelForecasts()
        {
            var old=forecastLifetime;
            forecastLifetime=null;
            System.Array.Clear(pendingOdds,0,pendingOdds.Length);
            nightTask=null;
            if(old==null) return;
            old.Cancel();
            old.Dispose();
        }

        void ClearOdds()
        {
            CancelForecasts();
            nightKey=-1;
            prediction=default;
            historyTick=-1;
            detailsOpen=false;
            System.Array.Clear(sheets,0,sheets.Length);
            System.Array.Clear(roundForecasts,0,roundForecasts.Length);
            System.Array.Clear(titleForecasts,0,titleForecasts.Length);
            for(int i=0;i<3;i++) stagedWins[i]=stagedTitles[i]=-1;
            lastChime=0;
            oddsStage=openingWins=titleWins=-1;
            estimate=sampleLine=signatureOdds=titleEstimate=null;
        }

        void StartOdds()
        {
            // A reconnect during a fight can skip one or more entire draws.
            // Use the original public slips. Never simulate from remaining HP.
            bingoHint=CardHint();
            oddsStage=game.Stage;
            SetChances(game.Rule);
            signatureOdds=Roster.SignatureInfo(game.Stage);
            estimate=titleEstimate="계산 중";
            sampleLine="모의전 "+SampleSize+"판";
            openingWins=titleWins=-1;
            for(int i=oddsStage;i>=0;i--) {
                if(stagedWins[i]>=0 || pendingOdds[i]!=null) continue;
                var snapshot=i==game.Stage && game.Phase==Phase.Draw ?
                    new Match.RoundOdds(game) : RoundStart.Estimate(game,i);
                var token=ForecastToken;
                pendingOdds[i]=Task.Run(()=>snapshot.Simulate(token),token);
            }
            DisplayOdds();
        }

        void DisplayOdds()
        {
            if(oddsStage<0 || stagedWins[oddsStage]<0) return;
            openingWins=stagedWins[oddsStage];
            titleWins=stagedTitles[oddsStage];
            estimate=roundForecasts[oddsStage];
            titleEstimate=titleForecasts[oddsStage];
            sampleLine="모의전 "+SampleSize+"판 중 "+openingWins.ToString("N0",CultureInfo.InvariantCulture)+"승";
        }

        static bool AcceptsForecast(Frame round,int slot,Match.RoundOdds.Forecast f)
        {
            if(round==null || round.Night!=null || slot<0 || slot>round.Stage || f.Stage!=slot) return false;
            return slot==round.Stage?round.Rule==f.Rule:
                slot<round.Starts.Count && round.Starts[slot].Rule==f.Rule;
        }

        void UpdateOdds()
        {
            for(int i=0;i<pendingOdds.Length;i++) {
                var job=pendingOdds[i];
                if(job==null || !job.IsCompleted) continue;
                pendingOdds[i]=null;
                if(job.Status==TaskStatus.RanToCompletion) {
                    // The screen may already be showing another tournament.
                    // Use the rule the worker actually simulated, and never
                    // index a newer session's slips with the old stage.
                    var f=job.Result;
                    if(!AcceptsForecast(session,i,f)) continue;
                    sheets[i]=new TrialSheet(f);
                    stagedWins[i]=f.Wins;
                    stagedTitles[i]=f.Titles;
                    roundForecasts[i]=Match.RoundOdds.Estimate(stagedWins[i]);
                    titleForecasts[i]=Match.RoundOdds.Estimate(stagedTitles[i]);
                    if(i==oddsStage) DisplayOdds();
                } else {
                    if(job.Exception!=null) Debug.LogException(job.Exception);
                    if(i!=oddsStage) continue;
                    estimate=titleEstimate="–";
                    sampleLine="예측을 불러오지 못했어";
                }
            }
        }

        // A restored match can finish its three estimates out of order.
        // Only hide a pending number. Keep completed rounds in their slots.
        static string TitleSeries(int last,string[] rates,int waiting)
        {
            string label=last>0?"우승 확률 변화   ":"예선 직전 우승 확률   ";
            if(waiting==(1<<(last+1))-1) return label+"계산 중";
            for(int i=0;i<=last;i++) {
                if(i>0) label+="  ›  ";
                label+=(waiting&(1<<i))!=0?"…":rates[i]??"–";
            }
            return label;
        }

        void TitlePath(int stage)
        {
            // Keep all the forecasts visible. On a focused film, name the
            // round in which that particular title chance was calculated.
            if(Invited) return;
            string label;
            if(stage>=0) {
                string rate=pendingOdds[stage]!=null?"계산 중":titleForecasts[stage];
                if(rate==null) return;
                label=Roster.Rounds[stage]+" 직전 우승 확률   "+rate;
            } else {
                int waiting=0;
                for(int i=0;i<=game.Stage;i++) if(pendingOdds[i]!=null) waiting|=1<<i;
                if(waiting==0 && titleForecasts[0]==null) return;
                label=TitleSeries(game.Stage,titleForecasts,waiting);
            }
            ui.Words(label,443,104,398,50,22,stage>=0?Aqua:Sun);
#if FESTIVAL_PROBE
            resultTitleOdds=ui.LastDropText;
#endif
        }
    }
}

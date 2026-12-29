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
        static readonly int[] OddsColors=DuoArt.ChanceColors;
        int oddsStage=-1;

        void ClearOdds()
        {
            nightKey=oddsStage=historyTick=-1;
            detailsOpen=false;
            lastChime=0;
#if FESTIVAL_PROBE
            ClearForecasts();
#endif
        }

        void StartRound()
        {
            bingoHint=CardHint();
            oddsStage=game.Stage;
#if FESTIVAL_PROBE
            StartForecasts();
#endif
        }

#if FESTIVAL_PROBE
        // Only QA checks compare sampled outcomes to completed rounds.
        readonly int[] OddsFaces=new int[4],oddsShift=new int[4];
        readonly string[] OddsValues=new string[4];
        bool changedOdds;
        int weightsRule=int.MinValue;
        static readonly string SampleSize=Match.RoundOdds.Trials.ToString("N0",CultureInfo.InvariantCulture);
        readonly Task<Match.RoundOdds.Forecast>[] pendingOdds=new Task<Match.RoundOdds.Forecast>[3];
        readonly string[] roundForecasts=new string[3];
        readonly string[] titleForecasts=new string[3];
        readonly int[] stagedWins={-1,-1,-1},stagedTitles={-1,-1,-1};
        int openingWins=-1,titleWins=-1;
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

        void ClearForecasts()
        {
            CancelForecasts();
            prediction=default;
            System.Array.Clear(sheets,0,sheets.Length);
            System.Array.Clear(roundForecasts,0,roundForecasts.Length);
            System.Array.Clear(titleForecasts,0,titleForecasts.Length);
            for(int i=0;i<3;i++) stagedWins[i]=stagedTitles[i]=-1;
            openingWins=titleWins=-1;
            estimate=sampleLine=signatureOdds=titleEstimate=null;
        }

        void StartForecasts()
        {
            // A reconnect during a fight can skip one or more entire draws.
            // Use the original public slips. Never simulate from remaining HP.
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
#endif
    }
}

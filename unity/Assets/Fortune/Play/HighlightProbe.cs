#if FESTIVAL_PROBE
using System;
using System.Collections;
using System.IO;
using UnityEngine;
using H=Sillyeok.NightHighlight;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        // Feed finished, unaltered expeditions to the ordinary results UI.
        static Frame HighlightRun(int count) => HighlightRun(count,0,out _);

        static Frame HighlightRun(int count,uint scenario,out Match.NightOdds final)
        {
            int[] heroes=count==2?new[]{1,2}:count==3?new[]{1,0,3}:new[]{0,1,2,3};
            // A blank column (2), a wholesale gift and two duets (3),
            // then an exchanged gift, stunts, comic and winning finish (4).
            uint seed=count==2?12455u:count==3?37253u:4080u;
            if(scenario!=0) seed=scenario;
            var match=Match.ForNight(seed,heroes,new NightRoutes(seed+314).Next(),31).WithTurns(false,count-1);
            var s=match.State;
            final=null;
            while(s.Phase!=Phase.Result && s.Now<75000) {
                if(s.Phase==Phase.Draw && s.Night.Final) final=new Match.NightOdds(s);
                match.NextNightBeat();
            }
            return s;
        }

        IEnumerator CheckHighlights()
        {
            var end=new WaitForEndOfFrame();
            int visits=Notes.Completed,people=0,columns=0,saved=feedback;
            int zero=0,multi=0,rides=0,events=0,pairs=0,bills=0,keys=0;
            for(int size=2;size<=4;size++) {
                game=HighlightRun(size);
                network=false; local=null; nightMode=true; me=size-1;
                feedback=size==2?0:2;
                Go(Page.Game);
                yield return end;
                var n=Trip;
                CheckThat(ShowPeaks && n.Valid(game) && peakSeat==-1 && Notes.Completed==visits+size-1,
                    "fresh result "+size);
                CheckThat(options.Exists(o=>o.Id=="nightCarry") && options.Exists(o=>o.Id=="nightPhoto"),
                    "result kept delivery and ending");
                Shot("peak-team"+size);
                for(int i=0;i<size;i++) {
                    if(i==0) Select("nightPeak0");
                    else CheckThat(PeakKeys(k=>k==KeyCode.Alpha1+i),"number shortcut");
                    yield return end;
                    CheckThat(peakSeat==i && peakGood==n.BestSide(i,true) && peakBad==n.BestSide(i,false) &&
                        options.Exists(o=>o.Id=="again") && options.Exists(o=>o.Id=="nightSheet"),"peak pair");
                    people++;
                    goodAt=badAt=Clock-1; yield return end;
                    if(size==4) {
                        Shot("peak-pair"+i);
                        Select("nightSheet"); yield return end;
                        CheckThat(ReadingNight && nightSeat==i,"selected player's equipment");
                        Select("nightClose"); yield return end;
                    }
                    for(int c=0;c<4;c++) {
                        Select("nightPeakCol"+c); yield return end;
                        int selectedColumn=H.Helps(c)?peakGood:peakBad;
                        CheckThat(c==selectedColumn && n.Highlight(i,c).Seen==(game.Players[i].Stat(c)>0),
                            "column selection "+c);
                        columns++;
                        var a=n.Highlight(i,c);
                        goodAt=badAt=Clock-1; yield return end;
                        if(a.Ticket!=0) {
                            CheckThat(PeakEvent(a).Length>0,"incident label");
                            if(events++==0) Shot("peak-event");
                        }
                        if(PeakPair(a,out var pair)) {
                            CheckThat(PeakEvent(a).Contains(ActRate(pair)) && PeakCause(a,true).StartsWith(PairLabel(pair)) &&
                                a.Delta==pair.Delta && pair.Lead==i,"tandem with partner and outcome");
                            if(pairs++==0) Shot("peak-duet");
                        }
                        if(NightCharm.Is(a.Source-1)) {
                            var key=n.CharmAt(a.Key/4);
                            CheckThat(key.Matches(a,i) && PeakEvent(a).Contains(CharmRate(key)) &&
                                PeakCause(a,true)==CharmName(key),"pendant highlight "+size);
                            if(keys++==0) Shot("peak-pendant");
                        }
                        if(NightBonus.Is(a.Source-1)) {
                            var gift=n.BonusAt(a.Key/4);
                            CheckThat(gift.Seen && gift.Owner==i && gift.Delta==a.Delta && gift.At==a.At &&
                                PeakEvent(a).Contains(BonusRate(gift)) && PeakCause(a,true)==NightBonus.Label(gift.Id),
                                "gift linked to the same printed receipt "+size);
                            bills|=1<<gift.Result;
                            Shot("peak-bill"+size);
                        }
                        if(a.Spill>0 && multi++==0) Shot("peak-spill");
                        if(a.Ride>0 && rides++==0) Shot("peak-ride");
                        if(!a.Seen && zero++==0) Shot("peak-zero");
                        if(size==4 && i==2 && c==H.EnemyHeal) {
                            Shot("peak-help");
                            CheckThat(!PeakPrinted && PeakKeys(k=>k==KeyCode.P),"peak print key");
                            yield return end;
                            CheckPeakPrint("help");
                        }
                        if(size==4 && i==2 && c==H.Friendly) {
                            CheckThat(!PeakPrinted,"different pair");
                            Select("nightPeakSave"); yield return end;
                            CheckPeakPrint("friend");
                        }
                    }
                    CheckThat(PeakKeys(k=>k==KeyCode.Q) && peakGood==H.Damage && peakBad==H.Friendly &&
                        PeakKeys(k=>k==KeyCode.E) && peakBad==H.EnemyHeal,"quick swaps");
                    yield return end;
                    CheckThat(PeakPrinted==(size==4 && i==2),"only saved pair remembered");
                }
                Select("nightSheet"); yield return end;
                Select("nightClose"); yield return end;
                CheckThat(peakSeat==me && !ReadingNight,"return to comparison");
                if(size==4) {
                    Select("turnCut"); yield return end;
                    CheckThat(ComicOpen,"open strip over peak");
                    Select("turnCutBack"); yield return end;
                    CheckThat(!ComicOpen && peakSeat==me,"return from strip");
                }
                if(size==2) Select("nightPeakBack");
                else CheckThat(PeakKeys(k=>k==KeyCode.Escape),"escape");
                yield return end;
                CheckThat(peakSeat==-1 && options.Exists(o=>o.Id=="nightPhoto"),"back to totals");
                if(size==4) {
                    // Simulate only the missing field of an older host.
                    var old=n.Highlights;
                    n.Highlights=Array.Empty<H>();
                    yield return end;
                    CheckThat(n.Valid(game) && !ShowPeaks && !options.Exists(o=>o.Id.StartsWith("nightPeak")) &&
                        !PeakKeys(k=>k==KeyCode.Alpha1),"legacy summary");
                    Shot("peak-legacy");
                    n.Highlights=old;
                }
            }
            CheckThat(Notes.Completed==visits+3 && zero*multi*rides*events>0 && pairs>=4,"no double payout and several scene types");
            CheckThat((bills&(1<<NightBonus.Exchange))!=0 && (bills&(1<<NightBonus.Wholesale))!=0,
                "exchanged and wholesale gifts in highlights");
            CheckThat(keys>=3,"pendants from multiple seats "+keys);
            // Preserve both old runs under their original rules. The extra
            // hit can otherwise displace an earlier gold highlight.
            for(int rules=0;rules<3;rules++) {
                int column=rules==1?H.Damage:H.EnemyHeal;
                uint route=rules==0?4720u:rules==1?4701u:4705u;
                var gold=Match.ForNight(28179624,new[]{0,1,2},new NightRoutes(route).Next(),31,spread:rules==2)
                    .WithTurns(true,rules==0?3:rules==1?1:5,charms:rules>0,kicks:rules==2);
                while(gold.State.Phase!=Phase.Result && gold.State.Now<75000) gold.NextNightBeat();
                game=gold.State; me=0;
                Go(Page.Game); yield return end;
                Select("nightPeak0"); yield return end;
                Select("nightPeakCol"+column); yield return end;
                var peak=Trip.Highlight(0,column);
                CheckThat(peak.Kept && peak.Turn==2 && PeakEvent(peak).StartsWith("금박 유지") &&
                    !PeakPrinted && Trip.Valid(game),"kept without a second rare draw "+rules);
                goodAt=badAt=Clock-1; yield return end;
                Shot(rules==0?"peak-old-gold":rules==1?"peak-court-gold":"peak-gold");
            }
            var late=Match.ForNight(20986346,new[]{0,1,2},new NightRoutes(4720).Next(),31,spread:false)
                .WithTurns(true,4,tunes:false);
            while(late.State.Phase!=Phase.Result && late.State.Now<75000) late.NextNightBeat();
            game=late.State; me=1;
            Go(Page.Game); yield return end;
            Select("nightPeak1"); yield return end;
            Select("nightPeakCol"+H.Recovery); yield return end;
            var goal=Trip.Highlight(1,H.Recovery);
            var shoe=Trip.KickAt(5);
            CheckThat(shoe.Matches(goal,1) && goal.Delta==12 && PeakEvent(goal).Contains(KickOdds(shoe)) &&
                PeakCause(goal,true)==KickName(shoe) && Trip.Valid(game),"recovery by shoe");
            goodAt=badAt=Clock-1; yield return end;
            Shot("peak-shoe");
            Select("nightPeakSave"); yield return end;
            CheckPeakPrint("shoe");
            // A different, unmodified playthrough under current rules:
            // the partner's repair heals the boss and takes the column.
            var repair=Match.ForNight(20991869,new[]{0,1,2},new NightRoutes(4720).Next(),31)
                .WithTurns(true,4);
            while(repair.State.Phase!=Phase.Result && repair.State.Now<75000) repair.NextNightBeat();
            game=repair.State; me=0;
            Go(Page.Game); yield return end;
            Select("nightPeak0"); yield return end;
            Select("nightPeakCol"+H.EnemyHeal); yield return end;
            var entry=Trip.Highlight(0,H.EnemyHeal);
            var machine=Trip.TuneAt(4);
            CheckThat(machine.Matches(entry,0) && entry.Delta==4 && Trip.Valid(game) &&
                PeakCause(entry,true)==TuneName(machine) && PeakEvent(entry).Contains(TuneRate(machine)) &&
                PeakEvent(entry).Contains(RepairPair(machine.Owner,machine.Mate)),"machine in highlight");
            goodAt=badAt=Clock-1; yield return end;
            Shot("peak-repair");
            Select("nightPeakSave"); yield return end;
            CheckPeakPrint("repair");
            yield return ResultChoices();
            feedback=saved;
            Debug.Log("FESTIVAL_HIGHLIGHTS_OK groups=3 people="+people+" columns="+columns+
                " legacy=1 prints=4 gold=1 empty="+zero+" area="+multi+" rides="+rides+" duets="+pairs+" bonusMask="+bills+" pendants="+keys+" oldGold=1 shoe=1 repair=1 goldSets=3");
        }

        void CheckPeakPrint(string id)
        {
            CheckThat(PeakPrinted && !string.IsNullOrEmpty(folder),"card saved "+id);
            // Keep evidence in the ordinary managed camera set for this probe only.
            // No other file in FrontPages is opened or moved.
            string dir=Path.GetFullPath(Path.Combine(folder,"night","FrontPages"));
            var names=Directory.GetFiles(dir,"실력겜_오늘의한방_*.png");
            CheckThat(Path.GetFullPath(PrintDirectory)==dir && names.Length==1 &&
                Directory.GetFiles(dir,"*.tmp").Length==0,"one file per card "+id);
            byte[] raw=File.ReadAllBytes(names[0]);
            CheckThat(raw.Length>10000 && raw[16]==0 && raw[17]==0 && raw[18]==6 && raw[19]==64 &&
                raw[20]==0 && raw[21]==0 && raw[22]==3 && raw[23]==132,"1600x900 card "+id);
            File.Move(names[0],Path.Combine(folder,"night-peak-print-"+id+".png"));
            noticeUntil=0;
        }
    }
}
#endif

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Sillyeok;
using C=Sillyeok.NightCatalog;

internal static partial class NightChecks
{
    static void Check(bool valid,string what)
    {
        if(!valid) throw new Exception(what);
    }
    static int[] Heroes(int n) => Enumerable.Range(0,n).ToArray();
    static uint Seed(int i) => unchecked((uint)i*2654435761u);
    static readonly int[] Owned=new int[288], Fired=new int[288], Seen=new int[120], Badges=new int[16],
        StageWins=new int[120], Signatures=new int[120];
    static void Main(string[] args)
    {
        if(args.Length==1 && args[0]=="--search") { CheckSearch(); return; }
        if(args.Length==2 && args[0]=="--journal-curve") { JournalCurve(int.Parse(args[1])); return; }
        if(args.Length==1 && args[0]=="--stamps") { CheckSouvenirs(); StampChecks(); DiscoveryChecks(); CrewChecks(); return; }
        if(args.Length==2 && args[0]=="--bonuses") { CheckBonuses(int.Parse(args[1])); return; }
        if(args.Length==1 && args[0]=="--charm-guide") { ExportCharmPreview(); return; }
        if(args.Length==1 && args[0]=="--drink-guide") { ExportDrinkPreview(); return; }
        if(args.Length==1 && args[0]=="--dodge-guide") { ExportDodgePreview(); return; }
        if(args.Length==1 && args[0]=="--tune-guide") { ExportTunePreview(); return; }
        if(args.Length==1 && args[0]=="--kick-guide") { ExportKickPreview(); return; }
        if(args.Length==1 && args[0]=="--tune-cast") { CastTunes(); return; }
        if(args.Length==1 && args[0]=="--kick-cast") { CastKicks(); return; }
        if(args.Length==1 && args[0]=="--dodge-cast") { CastDodges(); return; }
        if(args.Length==1 && args[0]=="--charm-cast") { CastCharms(); return; }
        if(args.Length==1 && args[0]=="--drink-cast") { CastDrinks(); return; }
        if(args.Length==3 && args[0]=="--seal-deals") { CheckSealDeals(int.Parse(args[1]),int.Parse(args[2])); return; }
        if(args.Length==2 && args[0]=="--deals") { CheckDeals(int.Parse(args[1])); return; }
        if(args.Length==2 && args[0]=="--growth-deals") { CheckGrowth(int.Parse(args[1])); return; }
        if(args.Length==2 && args[0]=="--scratch") { CheckScratches(int.Parse(args[1])); return; }
        if(args.Length==2 && args[0]=="--tunes") { CheckTunes(int.Parse(args[1])); return; }
        if(args.Length==2 && args[0]=="--kicks") { CheckKicks(int.Parse(args[1])); return; }
        if(args.Length==2 && args[0]=="--dodges") { CheckDodges(int.Parse(args[1])); return; }
        if(args.Length==2 && args[0]=="--charms") { CheckCharms(int.Parse(args[1])); return; }
        if(args.Length==2 && args[0]=="--fizz") { CheckFizz(int.Parse(args[1])); return; }
        if(args.Length==2 && args[0]=="--rescues") { CheckRescues(int.Parse(args[1])); return; }
        if(args.Length==1 && args[0]=="--rescue-guide") { ExportRescuePreview(); return; }
        if(args.Length==1 && args[0]=="--rescue-cast") { CastRescues(); return; }
        if(args.Length==1 && args[0]=="--bonus-cast") { CastBonuses(); return; }
        if(args.Length==2 && args[0]=="--tandems") { CheckTandems(int.Parse(args[1])); return; }
        if(args.Length==2 && args[0]=="--finishes") { CheckFinishes(int.Parse(args[1])); return; }
        if(args.Length==2 && args[0]=="--highlights") { HighlightGames(int.Parse(args[1])); return; }
        if(args.Length==1 && args[0]=="--tandem-cast") { CastTandems(); return; }
        if(args.Length==1 && args[0]=="--transfer-cast") { CastTransfers(); return; }
        if(args.Length==2 && args[0]=="--transfers") { TransferGames(int.Parse(args[1])); return; }
        if(args.Length==2 && args[0]=="--ribbons") { CheckRibbons(int.Parse(args[1])); return; }
        if(args.Length==1 && args[0]=="--ribbon-cast") { CastRibbons(); return; }
        if(args.Length==2 && args[0]=="--masks") { CheckMasks(int.Parse(args[1])); return; }
        if(args.Length==1 && args[0]=="--mask-cast") { CastMasks(); return; }
        if(args.Length==2 && args[0]=="--menu-book") { CheckMenuReceipts(int.Parse(args[1])); return; }
        if(args.Length==2 && args[0]=="--recipes") { RecipeRuns(int.Parse(args[1])); return; }
        if(args.Length==2 && args[0]=="--recipe-cast") { CastMenus(int.Parse(args[1])); return; }
        if(args.Length==2 && args[0]=="--hands") { CheckHandCards(int.Parse(args[1])); return; }
        if(args.Length==2 && args[0]=="--parades") { CheckParades(int.Parse(args[1])); return; }
        if(args.Length==2 && args[0]=="--booths") { CheckBooths(int.Parse(args[1])); return; }
        if(args.Length==2 && args[0]=="--detours") { CheckDetours(int.Parse(args[1])); return; }
        if(args.Length==1 && args[0]=="--habit-cast") { CastHabits(); return; }
        if(args.Length==2 && args[0]=="--habits") { CheckHabits(int.Parse(args[1])); return; }
        if(args.Length==1 && args[0]=="--visitor-cast") { CastVisitors(); return; }
        if(args.Length==2 && args[0]=="--visitors") { CheckVisitors(int.Parse(args[1])); return; }
        if(args.Length==1 && args[0]=="--tape-actions") { CastTapeActions(); return; }
        if(args.Length==1 && args[0]=="--tape-cast") { CastTapes(); return; }
        if(args.Length==2 && args[0]=="--tapes") { TapeChecks(int.Parse(args[1])); return; }
        if(args.Length==2 && args[0]=="--build-untaped") { BuildReport(int.Parse(args[1]),false); return; }
        if(args.Length==2 && args[0]=="--build-report") { BuildReport(int.Parse(args[1])); return; }
        if(args.Length==2 && args[0]=="--opening-pace") { OpeningPace(int.Parse(args[1])); return; }
        if(args.Length==2 && args[0]=="--pace") { PaceChecks(int.Parse(args[1])); return; }
        if(args.Length==2 && args[0]=="--last-call") { CheckTimeLimit(int.Parse(args[1])); return; }
        if(args.Length==2 && args[0]=="--balance") { CheckZeroTurns(int.Parse(args[1])); return; }
        if(args.Length==2 && args[0]=="--readout") { ReadoutChecks(int.Parse(args[1])); return; }
        if(args.Length==1 && args[0]=="--band-cast") { CastBands(); return; }
        if(args.Length==2 && args[0]=="--bands") { BandChecks(int.Parse(args[1])); return; }
        if(args.Length==1 && args[0]=="--clauses") { CheckClauses(); return; }
        if(args.Length==2 && args[0]=="--waiver") { Shifts(int.Parse(args[1]),waiver:true); return; }
        if(args.Length==1 && args[0]=="--clause-cast") { CastClauses(); return; }
        if(args.Length==2 && args[0]=="--roads") { RoadTests(int.Parse(args[1])); return; }
        if(args.Length==1 && args[0]=="--road-cast") { CastRoads(); return; }
        if(args.Length==2 && args[0]=="--cases") { ParcelTests(int.Parse(args[1])); return; }
        if(args.Length==1 && args[0]=="--case-cast") { CastCases(); return; }
        if(args.Length==2 && args[0]=="--mix") { CheckMix(int.Parse(args[1])); return; }
        if(args.Length==2 && args[0]=="--stunts") { CheckStunts(int.Parse(args[1])); return; }
        if(args.Length==2 && args[0]=="--jobs") { CheckWork(int.Parse(args[1])); return; }
        if(args.Length==1 && args[0]=="--signal-boss") { CastSignals(true); return; }
        if(args.Length==1 && args[0]=="--signal-cast") { CastSignals(false); return; }
        if(args.Length==1 && args[0]=="--gold") { CheckGold(); return; }
        if(args.Length==1 && args[0]=="--mix-cast") { CastMix(); return; }
        if(args.Length==1 && args[0]=="--stunt-cast") { CastStunts(); return; }
        if(args.Length==1 && args[0]=="--cast") { Cast(); return; }
        if(args.Length==1 && args[0]=="--signals") { CheckSignals(); return; }
        if(args.Length==2 && args[0]=="--special") { Shifts(int.Parse(args[1]),true); return; }
        if(args.Length==1 && args[0]=="--verify-survey") { VerifySurvey(); return; }
        if(args.Length==2 && args[0]=="--quick-survey") { Shifts(int.Parse(args[1]),quickOnly:true); return; }
        if(args.Length==2 && args[0]=="--shifts") { Shifts(int.Parse(args[1])); return; }
        var time=Stopwatch.StartNew();
        Invariants();
        PrepaidBoots();
        TurnChecks();
        CheckTimeLimit(6);
        CheckZeroTurns(6);
        ReadoutChecks(12);
        PaceChecks(3);
        CheckPacks();
        CheckBooths(30);
        CheckParades(50);
        CheckRescues(60);
        CheckFizz(80);
        CheckCharms(30);
        CheckDodges(30);
        CheckKicks(50);
        CheckTunes(50);
        CheckScratches(60);
        CheckDeals(6000);
        CheckGrowth(6000);
        CheckOutlook();
        Rehearsals();
        Archive();
        CheckSouvenirs();
        StampChecks();
        DiscoveryChecks();
        CrewChecks();
        CheckMenuReceipts(144);
        CheckGold();
        CheckVisitors(1);
        CheckMasks(1);
        CheckRibbons(4);
        TransferGames(18);
        HighlightGames(18);
        CheckFinishes(18);
        CheckSurvey();
        CheckBonuses(24);
        CheckTandems(12);
        CheckSignals();
        CheckClauses();
        BandChecks(120);
        TapeChecks(36);
        CheckHabits(160);
        ParcelTests(100);
        RoadTests(100);
        CheckStunts(75);
        CheckMix(500);
        Check(C.StageMove.Length==120 && C.Stage.Length==C.StageMove.Length &&
            C.StageRule.Length==C.Stage.Length && C.StageMove.Distinct().Count()==120 &&
            C.StageHint.Length==C.Stage.Length && C.StageHint.All(text=>text.Length>0 && text.Length<=27) &&
            C.StageMove.All(text=>text.Length>0 && text.Length<=8 && text.Trim()==text),"rival signs");
        int runs=args.Length==0?500:int.Parse(args[0]);
        for(int count=2;count<=4;count++) Series(count,runs);
        var cold=Enumerable.Range(0,Fired.Length).Where(i=>Fired[i]==0).ToArray();
        Console.WriteLine($"Activation {Fired.Length-cold.Length}/288, stages {Seen.Count(v=>v>0)}, signatures {Signatures.Count(v=>v>0)}, badges {Badges.Count(v=>v>0)}");
        Console.WriteLine("Pending IDs: "+string.Join(",",cold));
        Console.WriteLine("Badges "+string.Join(" ",Badges));
        Console.WriteLine("Rarest parts: "+string.Join(", ",Enumerable.Range(0,224).OrderBy(i=>(double)Fired[i]/Math.Max(1,Owned[i])).Take(14).Select(i=>i+"="+Fired[i]+"/"+Owned[i])));
        Console.WriteLine("Finals: "+string.Join(", ",Enumerable.Range(0,5).Select(i=>103+4*i).Select(i=>C.Stage[i]+" "+StageWins[i]+"/"+Seen[i])));
        var watch=Stopwatch.StartNew();
        var game=Match.ForNight(Seed(74),Heroes(4),new NightRoutes(112).Next()).WithTurns();
        var odds=new Match.NightOdds(game.State);
        var chance=odds.Simulate();
        Console.WriteLine($"Forecast {chance.WinPercent}% / {chance.HomePercent}% · {watch.ElapsedMilliseconds}ms");
        Check(game.State.Now==0 && game.State.Night.Key==0,"odds mutated original");
        if(runs>=500) Check(Seen.All(i=>i>0) && Signatures.All(i=>i>0) && cold.Length==0,"encounters / triggers");
        Console.WriteLine($"Night checks passed · {time.Elapsed.TotalSeconds:0.00}s");
    }

    static void Series(int count,int runs)
    {
        var routes=new NightRoutes((uint)count);
        int wins=0, overtime=0, fourth=0, battles=0, slips=0, launches=0, goals=0;
        int[] lengths=new int[runs],groups=new int[4],won=new int[4],stars=new int[6];
        var cast=Heroes(count);
        var totals=new int[TurnTable.Categories.Length];
        for(int i=0;i<runs;i++) {
            var route=routes.Next();
            var game=Match.ForNight(Seed(i+1),cast,route,31).WithTurns();
            var s=game.State;
            var n=s.Night;
            try {
                int steps=0, start=0, visits=0, bosses=0, specials=0;
                while(s.Phase!=Phase.Result) {
                    Check(++steps<9000,"stalled");
                    if(s.Phase==Phase.Draw) {
                        Check(s.Team>0 && s.Enemy>0 && s.Team<=s.MaxTeam && s.Charge<=s.Capacity,"entry");
                        Check(n.Settled==n.Leg,"premature settlement");
                        Seen[n.Enemy]++; visits++;
                        if(n.Boss) {
                            Check(s.Team==count*(14+2*n.Wins),"boss HP");
                            bosses++;
                        }
                        start=s.Now;
                        specials=0;
                    }
                    if(i<25) Check(n.Valid(s),"invalid "+s.Phase+" frame @"+s.Now+" last "+s.Latest?.Cause+" from "+s.Latest?.From+" source "+s.Latest?.Source);
                    game.NextNightBeat();
                    var h=s.Latest;
                    if(h!=null && s.Now==h.At) {
                        if(h.Order==3) fourth++;
                        if(h.Cause==Technique.Overtime) overtime++;
                        if(h.Cause==Technique.NightSpecial) {
                            if(h.Source==C.Launch+1) {
                                Check(n.Final && specials==0,"departure");
                                launches++; if(h.Original<0) goals++;
                            } else Signatures[n.Boss?n.Enemy:n.UnitArt(n.Pack.Trail[^1].Cast)]++;
                            specials++;
                        }
                        Check(h.From>=-1 && h.From<count && h.To>=-1 && h.To<count &&
                            h.Order<=3 && h.Order>=0 && h.Source>=0 && (h.Source<=C.Fare+1 ||
                            // A rival may wake a queued drone or parcel before it was due.
                            n.Recipes && NightRecipe.Is(h.Source-1) &&
                            (h.Order>0?h.Cause==Technique.NightEffect:h.Cause==Technique.NightSpecial && h.Drawn==0) ||
                            n.Scratches && n.Key==ScratchNote.Key && NightScratch.Is(h.Source-1) && n.Scratch.Matches(h) ||
                            n.Tunes && n.Boss && NightTune.Is(h.Source-1) && n.TuneAt(n.Leg).Matches(h) ||
                            n.Kicks && !n.Boss && NightKick.Is(h.Source-1) && n.KickAt(n.Leg).Matches(h) ||
                            n.Dodges && !n.Boss && NightDodge.Is(h.Source-1) && n.DodgeAt(n.Leg).Matches(h) ||
                            n.Charms && n.Boss && NightCharm.Is(h.Source-1) && n.CharmAt(n.Leg).Matches(h) ||
                            n.Drinks && !n.Boss && NightFizz.Is(h.Source-1) && n.DrinkAt(n.Leg).Matches(h) ||
                            n.Rescues && !n.Boss && NightRescue.Is(h.Source-1) && n.RescueAt(n.Leg).Matches(h) ||
                            n.Bonuses && n.Boss && NightBonus.Is(h.Source-1) && n.BonusAt(n.Leg).Matches(h) ||
                            n.Transfers && NightTransfer.Is(h.Source-1) && h.From>=0 && h.Order>0 &&
                            h.Cause==Technique.NightEffect && n.Transfer(h.From).Root==h.Root &&
                            h.Source==NightTransfer.Start+1+n.Transfer(h.From).Result-NightTransfer.Eject &&
                            h.Original==(h.Source==NightTransfer.Start+1?-1:h.From) ||
                            n.MixedGear && NightMix.Is(h.Source-1) && h.From>=0 && h.Order==1 &&
                            h.Source==1+NightMix.Code(n.Kits[h.From]) ||
                            n.Carries && NightCarry.Is(h.Source-1) && n.Incoming.Matches(h) ||
                            n.Habits && NightHabit.Is(h.Source-1) && h.From>=0 && n.Kits[h.From].Habit.Matches(h) &&
                            h.Source==1+NightHabit.Code(h.From,n.Kits[h.From])),
                            $"impact {h.From} -> {h.To}, source {h.Source-1}, order {h.Order}, cause {h.Cause}");
                        Check(s.Team>=0 && s.Team<=s.MaxTeam && s.Enemy>=0 && s.Enemy<=s.MaxEnemy,"health");
                        foreach(var status in n.Status) Check(status.Shield>=0 && status.Shield<=4 && status.Balloons>=0 &&
                            status.Balloons<3 && status.Pending>=0 && status.Summons>=0,"status");
                        if(s.Phase==Phase.Replay) {
                            Check(s.Now>start && (s.Team==0)!=(s.Enemy==0),"ending");
                            if(s.Enemy==0) StageWins[n.Enemy]++;
                            if(!n.Boss && s.Team==0) slips++;
                        }
                    }
                }
                Check(n.Valid(s),"invalid result");
                Check(bosses==6 && visits==n.Played && visits>=12 && visits<=24 && n.Settled==6,"six bosses");
                Check(n.Tickets>=0 && n.Tickets<=5 && n.Final && s.Won==(s.Enemy==0),"result");
                battles+=visits;
                lengths[i]=s.Now;
                for(int k=0;k<totals.Length;k++) totals[k]+=s.Turn.Total(k);
                stars[n.Tickets]++;
                if(s.Won) wins++;
                foreach(var k in n.Kits) {
                    Check(k.Items.Distinct().Count()==12 && k.Gifts.Contains(k.Items[11]) &&
                        k.Unwrapped==k.Items[11],"gift");
                    int kind=(k.Form>=0?1:0)+(k.Suit>=0?2:0);
                    groups[kind]++;
                    if(s.Won) won[kind]++;
                    if(k.BadgeAt>=0) Badges[k.Main]++;
                    for(int slot=0;slot<12;slot++) {
                        int code=k.Items[slot];
                        Check(C.Fits(slot,code),"wrong slot");
                        Owned[code]++; if(k.FiredSlot(slot)) Fired[code]++;
                    }
                    if(k.Form>=0) { int id=224+k.Form; Owned[id]++; if((k.Fired&NightKit.FormFlag)!=0) Fired[id]++; }
                    for(int p=2;p<=k.Pieces;p++) {
                        int id=C.SuitBase+2*k.Suit+p-2; Owned[id]++;
                        if((k.Fired&(p==2?NightKit.PairFlag:NightKit.TripleFlag))!=0) Fired[id]++;
                    }
                }
            } catch(Exception ex) {
                throw new Exception($"trial {i+1} / {count} players / opponent {n.Enemy} / step {n.Key} / {s.Roll}.{s.Streak}",ex);
            }
        }
        Array.Sort(lengths);
        Console.WriteLine($"{count}P × {runs} · escape {100.0*wins/runs:0.00}% · {(double)battles/runs:0.00} fights · seconds avg {lengths.Average()/20:0} p10 {lengths[runs/10]/20} p50 {lengths[runs/2]/20} p90 {lengths[runs*9/10]/20}");
        Console.WriteLine($"Turns {totals.Sum()} ({(double)totals.Sum()/runs:0.00}/run), count {string.Join("/",totals)} · rate {string.Join(" ",totals.Select(t=>(100.0*t/totals.Sum()).ToString("0.000")+"%"))}");
        Console.WriteLine($"Tickets {string.Join("/",stars)}, launch self {goals}/{launches} · KO {slips} · overtime {overtime}/{battles} · chain4 {fourth}");
        Console.WriteLine("Escape no boost/form/set/both "+string.Join(" ",Enumerable.Range(0,4).Select(j=>(100.0*won[j]/Math.Max(groups[j],1)).ToString("0.00")+"%")));
    }
}

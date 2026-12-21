using System.Globalization;
using Sillyeok;

// Replay a fixed prefix of full runs for each party size. Optional calibration
// simulates only the requested prefix so ordinary balance checks stay cheap.
var format=(CultureInfo)CultureInfo.InvariantCulture.Clone();
format.NumberFormat.PercentPositivePattern=1;
CultureInfo.CurrentCulture=format;
bool turns=args.Length>0 && args[0]=="--turns";
bool spread=turns;
if(turns) {
    args=args[1..];
    if(args.Length>0 && args[0]=="--legacy-seals") {
        spread=false;
        args=args[1..];
    }
    Console.WriteLine("동시 선택 턴제 · 선택 대기 제외 · "+(spread?"첫 도장 중복 1회 재추첨":"이전 도장 규칙"));
}
if(args.Length>0 && args[0]=="--openings") return OpeningStudy.Run(args,turns,spread);
int games=10_000,forecast=0,skip=0;
bool bands=args.Length>=3 && args[2]=="--bands";
if(args.Length>4 || (args.Length>=3 && !bands) ||
   (args.Length>0 && (!int.TryParse(args[0],out games) || games<1 || games>1_000_000)) ||
   (args.Length>1 && (!int.TryParse(args[1],out forecast) || forecast<0 || forecast>games)) ||
   (bands && forecast==0) ||
   (args.Length==4 && (!int.TryParse(args[3],out skip) || skip<0 || skip>int.MaxValue-games))) {
    Console.Error.WriteLine("사용법  FortuneBalance [--turns [--legacy-seals]] [인원별 판 수 1~1000000] [승률 대조 판 수 0~전체 판 수] [--bands [건너뛸 판 수]]");
    return 2;
}
if(bands) Console.WriteLine($"추첨 순번 {skip+1:N0}~{skip+games:N0} · 10%p 간격, 하한 포함 · 100%는 마지막 구간에 포함");
Console.WriteLine($"인원별 {games:N0}판  ·  앞 {forecast:N0}판에 확률표 적용  ·  모의전 {Match.RoundOdds.Trials:N0}회");
for(int n=2;n<=4;n++) {
    int[] heroes=Enumerable.Range(0,n).ToArray();
    var rounds=new SortedDictionary<int,Round>();
    var estimates=Enumerable.Range(0,3).Select(_=>new Calibration(bands)).ToArray();
    var openers=new SortedDictionary<int,Calibration>();
    var paid=new PaybackForecasts();
    int wins=0,overtime=0,lines=0;
    long total=0;
    long[] tickets=new long[TurnTable.Categories.Length];
    int rareGames=0;
    var distribution=new int[games];
    for(int run=0;run<games;run++) {
        var match=QuickInput.Open(skip+run+1,heroes,turns,spread);
        var f=match.State;
        int first=f.Rule;
        while(f.Phase!=Phase.Result) {
            if(f.Phase!=Phase.Draw || f.Age!=0) throw new InvalidOperationException("잘못된 경기 시작");
            Match.RoundOdds.Forecast draw=default;
            if(run<forecast) {
                draw=new Match.RoundOdds(f).Simulate();
                if(draw.Titles>draw.Wins || (f.Stage==2 && draw.Wins!=draw.Titles))
                    throw new InvalidOperationException("잘못된 우승 수");
                estimates[f.Stage].Read(draw);
                if(f.Stage==0) {
                    if(!openers.ContainsKey(first)) openers[first]=new Calibration();
                    openers[first].Read(draw);
                }
            }
            while(f.Phase==Phase.Draw) match.Tick();
            int start=f.Now;
            bool seal=false,four=false,extra=false;
            int paybacks=0,mask=0;
            while(f.Phase==Phase.Fight) {
                QuickInput.Advance(match);
                var h=f.Latest;
                if(h==null || h.At!=f.Now) continue;
                seal|=Technique.IsSeal(h.Cause);
                four|=h.Order==3;
                extra|=h.Cue!=SealCue.None || h.Cause==Technique.Pouch || h.Cause==Technique.Payback;
                if(h.Cause==Technique.Payback) {
                    mask|=h.From<0?Technique.ReturnHeal:Technique.ReturnDamage;
                    paybacks++;
                }
                if(h.Cause==Technique.Overtime) overtime++;
            }
            if(!rounds.TryGetValue(f.Rule,out var stage)) rounds[f.Rule]=stage=new Round();
            stage.Add(f.Team>0,f.Now-start,seal,four,extra,paybacks);
            if(mask!=f.Repaid) throw new InvalidOperationException("실제 되갚기와 사용한 도장이 다릅니다.");
            if(run<forecast && f.Rule==MarketRule.Payback) paid.Record(draw,mask);
            while(f.Phase==Phase.Replay) match.Tick();
        }
        if(run<forecast) {
            openers[first].Observe(f.Stage>0 || f.Won,f.Won);
            for(int i=0;i<=f.Stage;i++) estimates[i].Observe(i<f.Stage || f.Won,f.Won);
        }
        if(turns) {
            if(f.Turn.Draws!=f.Turn.Id) throw new InvalidOperationException("턴 추첨 횟수 불일치");
            for(int i=0;i<tickets.Length;i++) tickets[i]+=f.Turn.Total(i);
            if(f.Turn.SpecialCount>0) rareGames++;
        }
        if(f.Won) wins++;
        if(new BingoView(f.Bingo).Total>0) lines++;
        distribution[run]=f.Now;
        total+=f.Now;
    }
    Array.Sort(distribution);
    double p90=distribution[(games*9-1)/10]/(double)Frame.Rate;
    Console.WriteLine($"{n}인  우승 {(double)wins/games:P2}  평균 {(double)total/games/Frame.Rate:F1}초  " +
        $"90백분위 {p90:F1}초  빙고 {(double)lines/games:P2}  끝장 추첨 {overtime:N0}회");
    if(turns) {
        long count=tickets.Sum();
        Console.WriteLine($"  평균 {count/(double)games:F2}턴 · 희귀 사건 한 번 이상 {rareGames/(double)games:P3} · 전체 {count:N0}턴");
        Console.WriteLine("  "+string.Join(" · ",tickets.Select((value,i)=>$"{TurnTable.Categories[i]} {value/(double)count:P3}")));
    }
    foreach(var pair in rounds) Console.WriteLine($"  {Roster.Rules[pair.Key]}  {pair.Value}");
    foreach(var pair in openers) Console.WriteLine($"  확률표 · {Roster.Rules[pair.Key]}  {pair.Value}");
    paid.Print();
    for(int i=0;i<estimates.Length;i++) if(estimates[i].Count!=0) {
        Console.WriteLine($"  {Roster.Rounds[i]}  {estimates[i]}");
        estimates[i].PrintBands(i<2);
    }
}
return 0;

// Use the same stamp as the player. Choosing on the first available tick
// removes waiting time, but still runs every reveal, hit and regroup.
static class QuickInput
{
    public static Match Open(int ordinal,int[] heroes,bool turns,bool spread)
    {
        var match=Match.ForRoom(unchecked((uint)ordinal*2654435761u),heroes,true,spread);
        return turns?match.WithTurns():match;
    }

    public static void Advance(Match match)
    {
        var f=match.State;
        if(f.Picking) for(int seat=0;seat<f.Count;seat++)
            if(!match.Stamp(seat,f.Turn.Id,5+(seat+f.Turn.Id)%4))
                throw new InvalidOperationException("동시 선택에 실패했습니다.");
        match.Tick();
    }
}

sealed class Round
{
    int count,success,seals,full,bonus,one,both;
    long ticks;
    public void Add(bool won,int time,bool seal,bool four,bool extra,int paybacks)
    {
        count++;
        if(won) success++;
        if(seal) seals++;
        if(four) full++;
        if(extra) bonus++;
        if(paybacks>=1) one++;
        if(paybacks==2) both++;
        if(paybacks>2) throw new InvalidOperationException("되갚기 횟수 초과");
        ticks+=time;
    }
    public override string ToString() =>
        $"{count:N0}판  통과 {(double)success/count:P2}  전투 {(double)ticks/count/Frame.Rate:F1}초  " +
        $"도장 {(double)seals/count:P1}  4연쇄 {(double)full/count:P1}"+
        (bonus==0?"":$"  특별 발동 {(double)bonus/count:P1}")+
        (one==0?"":$"  되갚기 {one:N0}판  두 번 다 {both:N0}판 ({(double)both/count:P2})");
}

// The three displayed probabilities refer to the same set of semifinals.
sealed class PaybackForecasts
{
    readonly long[] expected=new long[4];
    readonly int[] happened=new int[4];
    int samples;
    public void Record(Match.RoundOdds.Forecast f,int mask)
    {
        samples++;
        expected[Technique.ReturnDamage]+=f.PaidDamage;
        expected[Technique.ReturnHeal]+=f.PaidHeal;
        expected[Technique.ReturnDamage|Technique.ReturnHeal]+=f.PaidBoth;
        for(int i=1;i<=3;i++) if((mask&i)==i) happened[i]++;
    }

    public void Print()
    {
        if(samples==0) return;
        string[] labels={"","친구 오발","상대 회복","두 번 다"};
        for(int i=1;i<=3;i++) Console.WriteLine($"  되갚기 · {labels[i]}  {samples:N0}판  "+
            $"예상 {expected[i]/((double)samples*Match.RoundOdds.Trials):P2}  실제 {(double)happened[i]/samples:P2}");
    }
}

sealed class Calibration
{
    public int Count { get; private set; }
    readonly ForecastBands byRound,byTitle;
    Match.RoundOdds.Forecast pending;
    bool awaiting;
    public Calibration(bool bands=false)
    {
        if(bands) {
            byRound=new ForecastBands();
            byTitle=new ForecastBands();
        }
    }
    public void PrintBands(bool beforeFinal)
    {
        byRound?.Print("승리",Count,expectedRound,rounds);
        if(beforeFinal) byTitle?.Print("우승",Count,expectedTitle,titles);
    }
    long expectedRound,expectedTitle;
    int rounds,titles;
    public void Read(Match.RoundOdds.Forecast forecast)
    {
        if(awaiting) throw new InvalidOperationException("결과를 받기 전 중복 예측");
        awaiting=true;
        pending=forecast;
        expectedRound+=forecast.Wins;
        expectedTitle+=forecast.Titles;
    }
    public void Observe(bool won,bool title)
    {
        if(!awaiting) throw new InvalidOperationException("대조할 예측이 없습니다.");
        awaiting=false;
        byRound?.Add(pending.Wins,won);
        byTitle?.Add(pending.Titles,title);
        Count++;
        if(won) rounds++;
        if(title) titles++;
    }
    public override string ToString()
    {
        double samples=(double)Count*Match.RoundOdds.Trials;
        return $"{Count:N0}판  승리 예상 {expectedRound/samples:P2} 실제 {(double)rounds/Count:P2}  " +
            $"우승 예상 {expectedTitle/samples:P2} 실제 {(double)titles/Count:P2}";
    }
}

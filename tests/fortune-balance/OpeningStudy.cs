using Sillyeok;

// Calibration of the first public draw only. Never carry predictions across runs in the game.
static class OpeningStudy
{
    const int Trials=Match.RoundOdds.Trials;
    readonly record struct Opening(int Rule,int Seals);

    // One dictionary per roster. At the first draw all other public inputs must be constant,
    // and each player has exactly one seal. The order matters for forced effects.
    static Opening Key(Frame start)
    {
        if(start.Stage!=0 || start.Age!=0 || start.Phase!=Phase.Draw || start.Team!=20*start.Count ||
            start.Enemy!=Technique.Health(0,start.Count) || !start.AllowPayback || start.Charge!=0 ||
            !MarketRule.Allowed(0,start.Rule)) throw new InvalidOperationException("예선 조건이 달라졌습니다.");
        int seals=0;
        for(int i=0;i<start.Count;i++) {
            var p=start.Players[i];
            if(p.Hero!=i || !p.ValidSeals(0)) throw new InvalidOperationException("선수와 도장을 확인해 주세요.");
            seals=6*seals+p.LastSeal;
        }
        return new Opening(start.Rule,seals);
    }

    sealed class Events
    {
        static readonly string[] names={"상대 공격","아군 오발","아군 회복","상대 회복","합동기","더블"};
        readonly long[] predicted=new long[6];
        readonly int[] observed=new int[6];
        public void Record(Match.RoundOdds.Forecast odds,RoundReceipt result)
        {
            void Add(int index,int chance,int rolls)
            {
                predicted[index]+=chance;
                if(rolls>0) observed[index]++;
            }
            Add(0,odds.Attacks,result.Attacks);
            Add(1,odds.Misfires,result.Misfires);
            Add(2,odds.Saves,result.Saves);
            Add(3,odds.Gifts,result.Gifts);
            Add(4,odds.Duets,result.Duets);
            Add(5,odds.Doubles,result.Doubles);
        }

        public void Print(int count)
        {
            for(int i=0;i<names.Length;i++)
                Console.WriteLine($"  한 번 이상 · {names[i]}  예상 {predicted[i]/((double)Trials*count):P3}  실제 {(double)observed[i]/count:P3}  {observed[i]:N0}판");
        }
    }

    public static int Run(string[] args,bool turns)
    {
        int skip=0;
        if(args.Length<2 || args.Length>3 || !int.TryParse(args[1],out int count) || count<1 || count>1_000_000 ||
            (args.Length==3 && (!int.TryParse(args[2],out skip) || skip<0 || skip>int.MaxValue-count))) {
            Console.Error.WriteLine("사용법  FortuneBalance [--turns] --openings 인원별판수 [건너뛸판수]");
            return 2;
        }
        Console.WriteLine($"예선 공개 조건 대조 · 추첨 순번 {skip+1:N0}~{skip+count:N0} · 조건마다 {Trials:N0}회");
        for(int seats=2;seats<=4;seats++) {
            int[] heroes=Enumerable.Range(0,seats).ToArray();
            var forecasts=new Dictionary<Opening,Match.RoundOdds.Forecast>();
            var events=new Events();
            var total=new Calibration(true);
            var byRule=new SortedDictionary<int,Calibration>();
            int titles=0,passes=0;
            for(int i=0;i<count;i++) {
                var game=new Match(unchecked((uint)(skip+i+1)*2654435761u),heroes);
                if(turns) game.WithTurns();
                var f=game.State;
                var key=Key(f);
                if(!forecasts.TryGetValue(key,out var draw)) {
                    forecasts[key]=draw=new Match.RoundOdds(f).Simulate();
                }
                if(!byRule.TryGetValue(key.Rule,out var subset)) byRule[key.Rule]=subset=new Calibration();
                total.Read(draw);
                subset.Read(draw);
                // The trial summary is shared. Play each separate game all the way to its own result.
                while(f.Phase!=Phase.Result) QuickInput.Advance(game);
                bool passed=f.Stage>0;
                total.Observe(passed,f.Won);
                subset.Observe(passed,f.Won);
                if(passed) passes++;
                if(f.Won) titles++;
                events.Record(draw,RoundReceipt.Read(f,0,-1));
            }
            Console.WriteLine($"{seats}인  조건 {forecasts.Count:N0}개  실제 통과 {passes:N0}판  우승 {titles:N0}판");
            foreach(var row in byRule) Console.WriteLine($"  확률표 · {Roster.Rules[row.Key]}  {row.Value}");
            Console.WriteLine($"  예선  {total}");
            total.PrintBands(true);
            events.Print(count);
        }
        return 0;
    }
}

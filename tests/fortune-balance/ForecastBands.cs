using Sillyeok;

// Compare unrounded forecasts with outcomes from the very same tournaments.
// Include 0% and 100% in the outer bands even when all 4096 trials agree.
sealed class ForecastBands
{
    const int Trials=Match.RoundOdds.Trials;
    struct Band
    {
        public long Total;
        public int Count,Successes;
        public double Mean => Total/((double)Count*Trials);
        public double Rate => (double)Successes/Count;
    }
    readonly Band[] samples=new Band[10];
    long squared;

    public void Add(int wins,bool success)
    {
        if(wins<0 || wins>Trials) throw new ArgumentOutOfRangeException(nameof(wins));
        ref var band=ref samples[Math.Min(9,wins*10/Trials)];
        band.Total+=wins;
        band.Count++;
        if(success) band.Successes++;
        long error=wins-(success?Trials:0);
        squared+=error*error;
    }

    public void Print(string label,int total,long draws,int victories)
    {
        if(total<=0 || samples.Sum(s=>s.Count)!=total || samples.Sum(s=>s.Total)!=draws ||
           samples.Sum(s=>s.Successes)!=victories)
            throw new InvalidOperationException("승률 구간과 전체 결과가 다릅니다.");
        double gap=0;
        for(int i=0;i<samples.Length;i++) {
            var b=samples[i];
            if(b.Count==0) continue;
            gap+=Math.Abs(b.Mean-b.Rate)*b.Count;
            Console.WriteLine($"    {label} {10*i,2}~{10*i+10,3}%  {b.Count,7:N0}판  " +
                $"예상 {b.Mean:P2}  실제 {b.Rate:P2}  차이 {(b.Rate-b.Mean)*100:+0.00;-0.00;0.00}%p");
        }
        double brier=squared/((double)total*Trials*Trials);
        Console.WriteLine($"    {label} {total:N0}판  구간별 가중 절대 차이 {100*gap/total:F3}%p  브라이어 점수 {brier:F5}");
    }
}

using System;
using Sillyeok;

static class FortuneChecks
{
    static void Must(bool ok,string name)
    {
        if(!ok) throw new Exception("Fortune invariant failed: "+name);
    }

    static void BadRoster(int[] heroes)
    {
        try { new Match(42,heroes); }
        catch(ArgumentException) { return; }
        throw new Exception("invalid roster accepted");
    }

    public static void Run()
    {
        BadRoster(null);
        BadRoster(new[]{0});
        BadRoster(new[]{0,0});
        BadRoster(new[]{0,4});
        BadRoster(new[]{0,1,2,3,4});
        int seenRules=0,seenTraits=0,longest=0,miracles=0,friendly=0;
        const int runs=1000;
        for(int n=2;n<=4;n++) {
            int wins=0,time=0,inactive=0;
            int[] actors=new int[n];
            for(uint seed=1;seed<=runs;seed++) {
                for(int i=0;i<n;i++) actors[i]=((int)seed+i)%4;
                var idle=new Match(seed,actors);
                Array.Reverse(actors);
                var frantic=new Match(seed,actors);
                Frame a=idle.State,b=frantic.State;
                Must(a.Team==n*20 && a.Enemy==n*6 && a.Phase==Phase.Draw,"start");
                int zones=0;
                foreach(var p in a.Players) zones|=1<<((p.X>800?2:0)+(p.Y>600?0:1));
                Must((zones&5)==5 && (n!=4 || zones==15),"both sides occupied");
                int lastStage=-1,oldHp=a.Team,oldEnemy=0,used=0,root=0;
                int[] prior=new int[n];
                Impact last=null;
                while(a.Phase!=Phase.Result) {
                    Must(a.Now<3*(Frame.Limit+Frame.IntroTicks+Frame.ReplayTicks+160),"bounded round");
                    Must(a.Phase==b.Phase && a.Team==b.Team && a.Enemy==b.Enemy && a.Stage==b.Stage &&
                        a.Actor==b.Actor && a.TargetAt==b.TargetAt && a.Favorite==b.Favorite && a.Roll==b.Roll,"input/timing independence");
                    if(lastStage!=a.Stage) {
                        Must(a.Phase==Phase.Draw && a.Team==oldHp && a.Stage==lastStage+1 && a.Hits.Count==0,"health carry");
                        lastStage=a.Stage;
                        seenRules |= 1<<a.Rule;
                        oldEnemy=n*new[]{6,8,12}[lastStage];
                        Must(a.Enemy==oldEnemy && a.MaxEnemy==a.Enemy,"enemy reset");
                        for(int i=0;i<n;i++) {
                            var player=a.Players[i];
                            int bit=1<<player.LastSeal;
                            Must((prior[i]&bit)==0 && (prior[i]|bit)==player.Seals && player.Seals==b.Players[i].Seals,"seals unique + permanent");
                            prior[i]=player.Seals;
                        }
                    }
                    var h=a.Latest;
                    if(h!=null && h!=last) {
                        last=h;
                        Must(h.From==b.Latest.From && h.To==b.Latest.To && h.Delta==b.Latest.Delta && h.Cause==b.Latest.Cause,"hit identity");
                        Must(h.Order>=0 && h.Order<=3 && a.Hits.Count<=12,"chain limit");
                        if(h.Root!=root) { root=h.Root; used=0; Must(h.Order==0,"first effect"); }
                        if(h.Cause>=0 && h.Cause<6) {
                            int key=1<<(h.From*6+h.Cause);
                            Must(a.Players[h.From].Has(h.Cause) && (used&key)==0,"only own seal once");
                            used|=key;
                            seenTraits|=1<<h.Cause;
                        }
                        if(h.Cause==6) inactive++;
                        if(h.Cause==-1 && a.Rule==2 && h.To>=0) Must(h.To==a.Favorite,"popular");
                        if(h.To>=0) oldHp+=h.Delta; else oldEnemy+=h.Delta;
                        if(h.From>=0 && h.To==-1 && h.Delta>0) miracles++;
                        if(h.From>=0 && h.To>=0 && h.From!=h.To && h.Delta<0) friendly++;
                        Must(oldHp==a.Team && oldEnemy==a.Enemy,"actual clamped impact");
                        Must(a.Team>=0 && a.Team<=a.MaxTeam && a.Enemy>=0 && a.Enemy<=a.MaxEnemy,"clamp");
                        if(a.Team==0 || a.Enemy==0) Must(a.Phase==Phase.Replay,"immediate stop");
                    }
                    if(a.Phase==Phase.Replay) Must(a.Latest==last && oldHp==a.Team && oldEnemy==a.Enemy,"no replay damage");
                    int seat=a.Now%n;
                    if(frantic.Press(seat,1+a.Now%8)) {
                        var moving=b.Players[seat];
                        Must(moving.X>=150 && moving.X<=1450 && moving.Y>=405 && moving.Y<=755,"safe arena bounds");
                        Must(!frantic.Press(seat,5),"shared cooldown");
                    }
                    Must(!idle.Press(-1,1) && !idle.Press(n,2) && !idle.Press(0,99),"reject invalid input");
                    idle.Tick();
                    frantic.Tick();
                }
                Must(a.Won==b.Won && a.Won==(a.Stage==2 && a.Enemy==0) && (a.Won || a.Team==0),"team result");
                int stop=a.Now;
                idle.Tick();
                Must(stop==a.Now && !idle.Press(0,1),"frozen result");
                Must(frantic.State.Players[0].Inputs>0,"controls worked");
                int who;
                Must(a.Award(out who).Length>0 && who>=0 && who<n,"real award");
                if(a.Won) wins++;
                longest=Math.Max(longest,a.Best);
                time+=a.Now;
            }
            Console.WriteLine($"{n}P x {runs} matched seed pairs | wins {wins} | mean {time/(double)runs/Frame.Rate:F1}s | overtime {inactive}");
            Must(wins>0 && wins<runs,"reachable outcomes");
        }
        Must(seenRules==31 && seenTraits==63 && longest==4 && miracles>0 && friendly>0,"all content reachable");
        Console.WriteLine($"Fortune checks passed | 6 seals | 4 rules | longest {longest} | boss heals {miracles} | friendly fire {friendly}");
    }
}

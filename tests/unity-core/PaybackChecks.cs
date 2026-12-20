using System;
using Sillyeok;

static class PaybackChecks
{
    static void Check(bool test,string why)
    {
        if(!test) throw new Exception("Payback: "+why);
    }

    // Captured on 9849d9c before the new rule was added. Use the immutable
    // fight stream, public forecasts and award, independent of presentation.
    static ulong Classic(int count)
    {
        ulong hash=14695981039346656037UL;
        void Roll(int number) => hash=unchecked((hash^(uint)number)*1099511628211UL);
        for(uint seed=1;seed<=256;seed++) {
            var roster=new int[count];
            for(int i=0;i<count;i++) roster[i]=(i+(int)seed)%4;
            var match=Match.ForRoom(seed*2654435761u,roster,false);
            var s=match.State;
            while(s.Phase!=Phase.Result) {
                if(s.Phase==Phase.Draw && s.Age==0) {
                    Roll(s.Rule);
                    foreach(var p in s.Players) Roll(p.LastSeal);
                    if(seed==1) {
                        var sims=new Match.RoundOdds(s).Simulate();
                        Roll(sims.Wins);
                        Roll(sims.Titles);
                    }
                }
                match.Tick();
                var h=s.Latest;
                if(h!=null && h.At==s.Now) {
                    Roll(h.At); Roll(h.From); Roll(h.To); Roll(h.Partner);
                    Roll(h.Delta); Roll(h.Cause); Roll((int)h.Cue);
                    Roll(s.Team); Roll(s.Enemy); Roll(s.Charge);
                }
            }
            Roll(s.Won?1:0); Roll(s.Prize); Roll(s.Star);
        }
        return hash;
    }

    static void CheckPrediction(Frame start)
    {
        var sample=new Match.RoundOdds(start).Simulate();
        int overlap=sample.PaidBoth;
        int any=sample.PaidDamage+sample.PaidHeal-overlap;
        Check(sample.Stage==1 && sample.Rule==MarketRule.Payback && overlap>0 && any<=Match.RoundOdds.Trials &&
            sample.PaidDamage>=overlap && sample.PaidHeal>=overlap &&
            sample.PaidDamage<sample.Misfires && sample.PaidHeal<sample.Gifts,
            "only effective hits can trigger either seal");
        var copy=RoundStart.Estimate(start,1);
        Check(sample.Equals(copy.Simulate()),"opening replay includes both returns");
    }

    public static void Run()
    {
        Check(Classic(2)==0x5e814b6d10559abcUL && Classic(3)==0xfe8c73074df1662eUL &&
            Classic(4)==0x029ef37a9f33a002UL,"0.10.0 room regression");
        int choices=0,sides=0,both=0,damaged=0,healed=0,clamped=0,back=0,duet=0,terminal=0,capped=0;
        int[] predictions=new int[5];
        for(int n=2;n<=4;n++) for(uint seed=1;seed<=1200;seed++) {
            var roster=new int[n];
            for(int i=0;i<n;i++) roster[i]=(i+(int)seed)%4;
            var match=new Match(seed*2654435761u,roster);
            var s=match.State;
            while(s.Stage==0 && s.Phase!=Phase.Result) match.Tick();
            if(s.Stage!=1 || s.Rule!=MarketRule.Payback) continue;
            choices++;
            if(predictions[n]++<3) CheckPrediction(s);
            int paid=0;
            Impact pending=null;
            while(s.Stage==1 && s.Phase!=Phase.Result) {
                int hp=s.Team,boss=s.Enemy;
                match.Tick();
                if(s.Stage!=1) break;
                var hit=s.Latest;
                if(hit==null || hit.At!=s.Now) continue;
                if(pending!=null) {
                    var old=pending;
                    Check(hit.Cause==Technique.Payback && hit.From==old.To && hit.Order==1 &&
                        old.Root==hit.Root && hit.Partner<0 && !hit.Double && hit.Cue==SealCue.None &&
                        hit.At-old.At>=Technique.Windup(hit.Cause,false),"return follows source");
                    Check(hit.To==-1 || hit.To==old.From,"only originator or rival");
                    int room=hit.To<0?boss:hp;
                    int max=hit.To<0?s.MaxEnemy:s.MaxTeam;
                    Check(hit.Delta==Math.Max(0,Math.Min(max,room+old.Delta))-room,"use actual change then clamp");
                    if(hit.Delta!=old.Delta) clamped++;
                    if(old.Delta<0) damaged++; else healed++;
                    if(hit.To==old.From) back++;
                    if(old.Partner>=0) duet++;
                    sides|=1<<((old.Delta>0?2:0)+(hit.To<0?1:0));
                    pending=null;
                } else {
                    Check(hit.Cause!=Technique.Payback,"unearned reply");
                    bool opener=hit.Order==0 && hit.From>=0;
                    int eventType=opener && hit.From!=hit.To && hit.To>=0 && hit.Delta<0?1:
                        opener && hit.To<0 && hit.Delta>0?2:0;
                    if(opener && hit.Delta==0 && hit.To<0) capped++;
                    if(eventType!=0 && (paid&eventType)==0) {
                        if(s.Phase==Phase.Replay) terminal++;
                        else {
                            paid|=eventType;
                            pending=hit;
                            Check(s.Cause==Technique.Payback && !s.Spotlight && s.Actor==hit.To &&
                                s.Healing==(hit.Delta>0) && s.Streak==1 && !s.Double,"visible pending return");
                        }
                    }
                }
                Check(s.Repaid==paid,"both stamps only once");
            }
            Check(pending==null && (s.Stage==1 || s.Repaid==0),"no delayed reply in finals");
            if(paid==3) both++;
        }
        int total=damaged+healed;
        Check(choices>650 && choices<1100 && damaged>0 && healed>0 && clamped>0 && duet>0 &&
            sides==15 && both>0 && terminal>0 && capped>0,"varied returned and cancelled outcomes");
        Check(Math.Abs(total-2*back)*5<total,"coin reaches both sides");
        Console.WriteLine($"Payback checks passed | {choices} semifinals | {damaged} misfires, {healed} gifts | both {both} | " +
            $"originator {back} | {clamped} capped | {duet} duets | 768 original tournaments");
    }
}

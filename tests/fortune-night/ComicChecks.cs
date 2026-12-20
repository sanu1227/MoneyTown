using System;
using System.Linq;
using Sillyeok;

internal static partial class NightChecks
{
    static void ComicChecks()
    {
        int paired=0,gags=0,verified=0,entries=0,changed=0,blunders=0,lanes=0;
        for(int size=2;size<=4;size++)
        for(int run=0;run<100;run++) {
            bool night=run%2==0;
            int[] path=new NightRoutes(Seed(run+72)).Next();
            Match Make() => (night?Match.ForNight(Seed(run+34),Heroes(size),path):
                new Match(Seed(run+34),Heroes(size))).WithTurns(false,run%6);
            var game=Make(); var alt=Make();
            var s=game.State; var b=alt.State; var t=s.Turn;
            int latest=0,previous=0;
            while(s.Phase!=Phase.Result && s.Now<120000) {
                if(s.Picking) {
                    for(int i=0;i<size;i++) {
                        Check(game.Stamp(i,t.Id,5+(run+i+t.Id)%4) &&
                            alt.Stamp(i,t.Id,5+(run+i+t.Id+2)%4),"two different boasts");
                    }
                }
                game.Tick(); alt.Tick();
                if(s.Now!=s.Latest?.At && s.Age!=0 && !s.Picking) continue;
                Check(s.Team==b.Team && s.Enemy==b.Enemy && s.Charge==b.Charge && s.Won==b.Won &&
                    s.RoundKey==b.RoundKey && s.Now==b.Now && t.Id==b.Turn.Id && t.Stub==b.Turn.Stub &&
                    s.Latest?.Delta==b.Latest?.Delta && s.Latest?.From==b.Latest?.From &&
                    s.Latest?.To==b.Latest?.To && s.Latest?.Combo==b.Latest?.Combo,"comic changed gameplay");
                if(night && s.Night.Crossing.Hit && s.Now==s.Night.Crossing.At) {
                    Check(s.Night.Crossing.Equals(b.Night.Crossing),"boast changed reaction or target");
                    lanes++;
                }
                Check(TurnState.Valid(s) && TurnState.Valid(b),"cut validation");
                if(s.Latest?.Blunder==true && s.Now==s.Latest.At) blunders++;
                if(t.CutCount==0) continue;
                var c=t.Cuts[0];
                Check(c.At>=latest && (c.Turn==previous || c.At==s.Now || latest==0),"lost latest joke");
                Check(c.Turn==t.Id || c.At<=s.Now,"cut from future");
                latest=c.At; previous=c.Turn;
                if(c.At!=s.Now) continue;
                gags|=1<<(int)c.Joke;
                if(c.Joke==Gag.Boarding && c.Mate>=0) {
                    Check(c.Mate==s.Latest.Partner && c.Speak==s.Latest.From,"duet on ride");
                    paired++;
                }
                if(b.Turn.CutCount==0 || b.Turn.Cuts[0].Verb!=c.Verb) changed++;
                var h=s.Latest;
                Check(h.From==c.From && h.To==c.To && h.Delta==c.Delta && c.At==h.At &&
                    c.Round==s.RoundKey && c.Number==t.Number && c.Combo==h.Combo &&
                    (c.Speak<0 || c.Verb==t.Picks[c.Speak]),"cut transcript");
                if(s.Night!=null && !s.Night.Boss) {
                    var contact=s.Night.Pack.Trail[^1];
                    Check(c.Unit==(h.To<0?contact.To:contact.By),"unit after reinforcement");
                }
                verified++;
            }
            Check(s.Phase==Phase.Result && b.Phase==Phase.Result,"paired finish");
            entries+=t.FunnyCount;
            if(t.CutCount==0) continue;
            var keep=t.Cuts[0];
            void Reject(Outtake bad) {
                t.Cuts[0]=bad;
                Check(!TurnState.Valid(s),"forged cut");
                t.Cuts[0]=keep;
            }
            var bad=keep; bad.Turn=t.Draws+1; Reject(bad);
            bad=keep; bad.Speak=size; Reject(bad);
            bad=keep; bad.Stub=200; Reject(bad);
            bad=keep; bad.Unit=-2; Reject(bad);
            bad=keep; bad.Ride=25; Reject(bad);
            bad=keep; bad.Band=6; Reject(bad);
            bad=keep; bad.Vehicle=9; Reject(bad);
            bad=keep; bad.Combo=17; Reject(bad);
            bad=keep; bad.Delta=int.MinValue; Reject(bad);
            if(t.CutCount>1) Reject(t.Cuts[1]);
            var cuts=t.Cuts; t.Cuts=null;
            Check(!TurnState.Valid(s),"missing cuts");
            t.Cuts=cuts;
            Check(TurnState.Valid(s),"restored cuts");
        }
        var old=new Match(4391,0,1,2).WithTurns(true,0,false);
        while(old.State.Phase!=Phase.Result) old.Tick();
        Check(old.State.Turn.CutCount==0,"do not add captions to legacy rooms");
        int types=NightCatalog.Bits(gags);
        Check(lanes>500 && (gags&(1<<(int)Gag.Traffic))!=0,"road delivery and black box");
        Check(paired>0 && (gags&(1<<(int)Gag.Boarding))!=0 && blunders>1000 && changed>1000 && types>=13 && entries>3000,"natural comedy coverage");
        Console.WriteLine($"Comic checks · 300 games in pairs, {types} punchlines, {entries} turns, {verified} exact hits, {changed} different captions, {paired} duet rides, {lanes} identical vehicle stamps");
    }
}

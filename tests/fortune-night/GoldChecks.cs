using System;
using System.Linq;
using Sillyeok;

internal static partial class NightChecks
{
    // These games begin with natural draws. No state or wheel is substituted.
    static readonly uint[] GoldStarts={629742,1688994,8352056,4161968,20986346,12652386,14117586,28179624};
    static void CheckGold()
    {
        int[] mass=new int[GoldTicket.Last+1],groups=new int[TurnTable.Categories.Length];
        for(int i=0;i<GoldTicket.Range;i++) {
            int code=GoldTicket.Ticket(i);
            mass[code]++;
            groups[(int)TurnTable.Kind(code)]++;
        }
        for(int i=1;i<mass.Length;i++) {
            int expected=i==199?49996:i==200?0:i>=213?1:i>=201?100*BlackTicket.Weight(i):50000;
            Check(mass[i]==expected,"face count "+i+" "+mass[i]);
        }
        Check(groups.SequenceEqual(new[]{7349996,200000,200000,200000,2000000,50000,4,0,0,0,0}),"group counts");
        Check(Math.Abs(GoldTicket.SpecialRate-.0650004)<1e-10,"gold rate");

        int trips=0,inspected=0,passive=0,absorbed=0,departed=0,previous=0;
        foreach(int count in new[]{2,3,4})
        foreach(int level in Shift.Order)
        for(int sample=0;sample<GoldStarts.Length;sample++)
        foreach(int version in new[]{0,53,54,55,57,58,60}) {
            bool night=version!=0, charms=version>=54, dodges=version>=55, kicks=version>=57, tunes=version>=58, scratches=version>=60;
            int i=sample%GoldTicket.Count;
            uint seed=GoldStarts[sample];
            int code=GoldTicket.First+i;
            var m=(night?Match.ForNight(seed,Heroes(count),new NightRoutes(4701).Next(),31,spread:version>=60):
                new Match(seed,Heroes(count))).WithTurns(true,level,charms:charms,dodges:dodges,kicks:kicks,tunes:tunes,scratches:scratches);
            var s=m.State; var t=s.Turn;
            var view=new Report {Protocol=Wire.Protocol,Code="ABCDEF",Ticket=new string('A',32),Run=1,
                Self=0,Expedition=night,Shelf=31,NewRules=true,GoldRules=true,StuntRules=night,MixRules=night,SignalRules=night,CarryRules=night,TrafficRules=night,ClauseRules=night,BandRules=night,TapeRules=night,VisitorRules=night,HabitRules=night,DetourRules=night,RecipeRules=night,MaskRules=night,RibbonRules=night,BoothRules=night,TransferRules=night,TandemRules=night,BonusRules=night,ParadeRules=night,RescueRules=night,DrinkRules=night,CharmRules=charms,DodgeRules=dodges,KickRules=kicks,TuneRules=tunes,ScratchRules=scratches,Level=level,Playing=true,
                Seats=Heroes(count).Select(k=>new Seat {Hero=k,Name="폐장조"+k,Online=true}).ToArray(),State=s};
            int guard=100000,actions=0;
            bool witnessed=false,reset=false;
            while(true) {
                if(s.Picking || s.Age==0 || t.At==s.Now || s.Latest?.At==s.Now || s.Phase==Phase.Result) {
                    Check(view.IsValid(),"gold view "+code+" "+night+" step="+t.Step+" phase="+s.Phase+" now="+s.Now+
                        " delta="+s.Latest?.Delta+" actor="+s.Actor+" r="+s.RoundKey+" c="+count);
                    if(night && s.Latest is Impact h) {
                        var n=s.Night;
                        if(n.Parade>0 && n.Mounted(h) && h.To<0 && h.Delta>0 && s.Enemy==0 && h.At==s.Now) {
                            Check(n.StuntEnemy==n.Pack.Life.Sum() && n.StuntEnemy>=h.Delta,"heal before exit");
                            int saved=n.StuntEnemy; n.StuntEnemy=0;
                            Check(!view.IsValid(),"departed enemies still had HP");
                            n.StuntEnemy=saved;
                            departed++;
                        }
                        var a=n.BonusAt(n.Leg);
                        if(a.Seen && a.Matches(h) && t.Step==TurnStep.Showing && t.At==s.Now) {
                            int now=a.To<0?s.Enemy:s.Team;
                            if(now!=a.Left) {
                                int slot=Array.IndexOf(n.BonusLog,a);
                                Check(now-a.Left==(a.To<0?t.FoeChange:t.TeamChange),"new draw after coupon");
                                n.BonusLog[slot].Left=now;
                                Check(!view.IsValid(),"reject altered receipt after new ticket");
                                n.BonusLog[slot]=a;
                                previous++;
                            }
                        }
                    }
                    inspected++;
                }
                if(s.RoundKey==0 && t.Draws==1 && !witnessed) {
                    Check(t.Stub==code && t.Gilded==code && t.GoldMask==1<<i && t.GoldCount==1 && t.BlackCount==0 &&
                        t.Rare[0]==code && t.Total((int)Surprise.Gold)==1 && t.SpecialCount==1,"real opening "+code);
                    var decode=Wire.Decode<Report>(Wire.Encode(view));
                    Check(decode.IsValid() && decode.State.Turn.Gilded==code,"reconnect at reveal");
                    var temp=decode.State.Turn;
                    temp.Gold=false; Check(!decode.IsValid(),"legacy client cannot use gold"); temp.Gold=true;
                    int stand=temp.StandIn;
                    temp.StandIn=count+1; Check(!decode.IsValid(),"bad stand-in"); temp.StandIn=stand;
                    temp.GoldMask=0; Check(!decode.IsValid(),"missing punch");
                    witnessed=true;
                }
                if(s.RoundKey==0 && witnessed && t.Step==TurnStep.Showing && t.Number>1 && t.At==s.Now) {
                    Check(t.Gilded==code && GoldTicket.Applies(t)==(t.Kind==Surprise.Normal),"carried rule");
                    if(t.Kind==Surprise.Normal) passive++; else absorbed++;
                }
                if(s.RoundKey>0 && !reset) {
                    Check(t.Gilded==0 && t.StandIn==0 && t.GoldMask==1<<i,"reset at next fight"); reset=true;
                }
                if(night && s.Night.Settled>=1) Check(s.Night.PaidGold==1<<i,"black and gold held separately");
                if(s.RoundKey==0 && s.Latest?.At==s.Now && s.Latest.From>=0 && s.Latest.Order==0 &&
                    GoldTicket.Applies(t)) {
                    var hit=s.Latest;
                    Check(hit.Tape==0,"gold always overrides tape");
                    if(!night) {
                        int who=hit.From;
                        if(i==0) Check(hit.To<0 && hit.Delta<0,"buyout");
                        if(i==1) Check(hit.To==(who+1)%count && hit.Delta<0,"pay deduction");
                        if(i==2) Check((hit.To==who || hit.To<0) && hit.Delta<0,"button");
                        if(i==3) Check((who==t.StandIn-1?hit.To<0:hit.To==t.StandIn-1) && hit.Delta<0,"impersonation");
                    }
                    actions++;
                }
                if(s.Phase==Phase.Result) break;
                if(s.Picking) for(int j=0;j<count;j++) m.Stamp(j,t.Id,5+j);
                m.Tick();
                Check(--guard>0,"gold stall");
            }
            Check(witnessed && actions>0 && (night?reset:true),"saw gold");
            if(night) {
                var b=NightBook.Blank();
                Check(b.Record(s,0,100) && b.Valid() && b.Stamps.Gold==1<<i,"gold in archive");
            }
            trips++;
        }
        Check(passive>0 && absorbed>0,"no passive sample "+passive+"/"+absorbed);
        Check(previous>0 && departed>0,"late coupon or healed float coverage");
        Console.WriteLine($"CARRY_HP_OK arrivals={departed} receipts={previous}");
        Console.WriteLine($"Gold · {GoldTicket.Range} faces · {trips} games · {inspected} states · {passive} carry, {absorbed} other turns");
    }
}

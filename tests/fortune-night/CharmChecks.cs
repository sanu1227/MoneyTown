using System;
using System.Linq;
using Sillyeok;
using K=Sillyeok.NightCharm;

internal static partial class NightChecks
{
    // Produce a compact oracle for the offline guide, including wraparound
    // from the last employee, late turns, actual refunds and both histories.
    static void ExportCharmPreview()
    {
        var line=new System.Text.StringBuilder();
        for(int z=0;z<NightCharm.Count;z++)
        for(int r=0;r<NightCharm.Rings;r++)
        for(int count=2;count<=4;count++)
        foreach(bool won in new[]{true,false})
        foreach(int turn in new[]{1,2,3,4,5,6,7,14})
        foreach(int paid in new[]{1,2,3,4,7,8,9,20*count}) {
            int owner=(turn+paid)%count;
            line.Clear();
            line.Append(z).Append(',').Append(r);
            for(int face=0;face<NightCharm.Win.Length;face++) {
                NightCharm.Cast(z,r,face,won,owner,count,turn,paid,out int to,out int raw);
                line.Append(',').Append(to).Append(',').Append(raw);
            }
            Console.WriteLine(line.ToString());
        }
    }
    static void CharmTable()
    {
        Check(K.Names.Length==K.Count && K.Names.Distinct().Count()==25 && K.Effects.Length==25 &&
            K.Engravings.Length==16 && K.Engravings.Distinct().Count()==16,"keyring shelf");
        foreach(bool won in new[]{false,true}) {
            var faces=new int[K.Win.Length];
            for(int i=0;i<K.Faces;i++) faces[K.Draw(i,won)]++;
            Check(faces.SequenceEqual(won?new[]{7000000,2000000,990000,9998,1,1}:
                new[]{5000000,4000000,990000,9998,1,1}),"keyring distribution");
            Check(K.Rate(won,K.Dismiss)=="0.00001%" && K.Rate(won,K.Giant)=="0.09998%","small print");
        }
        int calls=0;
        foreach(int players in new[]{2,3,4})
        for(int z=0;z<25;z++) for(int ring=0;ring<16;ring++) for(int owner=0;owner<players;owner++)
        foreach(int turn in new[]{1,2,3,4,8,int.MaxValue}) foreach(int fee in new[]{1,3,7,8,9,39}) {
            int x=Math.Min(fee,8);
            K.Cast(z,ring,K.Forward,true,owner,players,turn,fee,out int to,out int raw);
            K.Cast(z,ring,K.Reverse,false,owner,players,turn,fee,out int rev,out int backwards);
            Check(to>=-1 && to<players && raw!=0 && Math.Abs(raw)<=32 && (to<0)==(raw<0),"keyring forward");
            if(ring==8) Check(rev==owner && backwards==x,"returns clasp");
            else Check(rev==to && raw*backwards<0 && (ring==3 || ring==4 || backwards==-raw),"opposite sign");
            foreach(bool won in new[]{false,true}) for(int i=2;i<=5;i++) {
                K.Cast(z,ring,i,won,owner,players,turn,fee,out int target,out int value);
                Check(target==(i==4 || i==3 && won?-1:owner) &&
                    value==(i==2?fee:i==3?-3*x:-99),"special keyring");
            }
            calls+=10;
        }
        void Reject(Action action) {
            try { action(); } catch(ArgumentOutOfRangeException) { return; }
            throw new Exception("keyring invalid argument accepted");
        }
        Reject(()=>K.Draw(-1,true)); Reject(()=>K.Draw(K.Faces,false));
        Reject(()=>K.Cast(-1,2,1,false,0,2,1,1,out _,out _));
        Reject(()=>K.Cast(25,2,1,false,0,2,1,1,out _,out _));
        Reject(()=>K.Cast(2,16,1,false,0,2,1,1,out _,out _));
        Reject(()=>K.Cast(2,3,6,false,0,2,1,1,out _,out _));
        Reject(()=>K.Cast(2,3,1,false,2,2,1,1,out _,out _));
        Reject(()=>K.Cast(2,3,1,false,0,1,1,1,out _,out _));
        Reject(()=>K.Cast(2,3,1,false,0,2,0,1,out _,out _));
        Reject(()=>K.Cast(2,3,1,false,0,2,1,int.MaxValue,out _,out _));
        Console.WriteLine($"CHARM_TABLE_OK 400 pairs, {calls} formula checks, {K.Faces*2} faces");
    }

    static void AlterCharm(Frame s)
    {
        var n=s.Night;
        int k=n.CharmLog.Length-1;
        var original=n.CharmLog[k];
        Check(n.Valid(s) && original.Matches(s.Latest),"keyring before mutation");
        void Invalid(string field) {
            Check(!n.Valid(s),"changed keyring "+field);
            n.CharmLog[k]=original;
        }
        n.CharmLog[k].Leg=0; Invalid("first zone");
        n.CharmLog[k].Zone=(original.Zone+1)%25; Invalid("previous boss");
        n.CharmLog[k].Fee=int.MinValue; Invalid("fee");
        n.CharmLog[k].Owner=int.MaxValue; Invalid("recipient");
        n.CharmLog[k].Order=1; Invalid("must follow a surcharge");
        n.CharmLog[k].Ring=(original.Ring+1)%16; Invalid("wrong clasp");
        n.CharmLog[k].Result=6; Invalid("bad result");
        n.CharmLog[k].Original=original.Original<0?0:-1; Invalid("drawn side");
        n.CharmLog[k].Raw++; Invalid("raw");
        n.CharmLog[k].At--; Invalid("timestamp");
        n.CharmLog[k].Left++; Invalid("remaining");
        n.CharmLog[k].Delta--; Invalid("change");
        n.CharmLog[k].Blocked++; Invalid("block");
        n.CharmLog[k].Overflow++; Invalid("overfill");
        var saved=n.CharmLog;
        n.CharmLog=null; Check(!n.Valid(s),"missing keyring log"); n.CharmLog=saved;
        var fee=s.Hits[^2];
        int delta=fee.Delta;
        fee.Delta=0; Check(!n.Valid(s),"zero surcharge"); fee.Delta=delta;
        n.Charms=false; Check(!n.Valid(s),"old room cannot claim keyrings"); n.Charms=true;
        Check(n.Valid(s),"restored receipt");
    }

    static void CheckCharms(int per)
    {
        CharmTable();
        var seen=new bool[K.Count*K.Rings];
        int opened=0,sealedCount=0,third=0,fourth=0,goal=0,stopped=0,flipped=0,escaped=0,rare=0;
        for(int count=2;count<=4;count++) {
            var routes=new NightRoutes(540076);
            int oldWins=0,wins=0,changed=0,hits=0,any=0;
            for(int r=0;r<per;r++) {
                uint seed=Seed(r+449218);
                var route=routes.Next();
                Match Play(bool on) => Match.ForNight(seed,Heroes(count),route,31).WithTurns(true,r%6,charms:on,dodges:false);
                var match=Play(true);
                var s=match.State;
                var n=s.Night;
                var other=Play(false);
                var repeat=r<10?Play(true):null;
                int guard=16000,legs=0;
                if(r<8) {
                    Check(new Match.NightOdds(s).Trial(95).State.Night.Charms &&
                        !new Match.NightOdds(other.State).Trial(95).State.Night.Charms,"forecast negotiated charm");
                    Check(!Match.ForNight(seed,Heroes(count),route,31).WithTurns(true,drinks:false).State.Night.Charms,
                        "needs previous rules");
                }
                while(s.Phase!=Phase.Result && --guard>0) {
                    var fee=s.Latest;
                    bool ready=n.CharmRoll!=0;
                    if(ready) {
                        sealedCount++;
                        Check(n.HasCharm && n.Jingling(s) && CharmNote.Paid(fee) && fee.To==s.Actor &&
                            fee.Order+1==s.Streak && !s.Healing && !s.Double && s.TargetAt-s.PhaseTicks==K.Windup &&
                            s.Turn.Kind==Surprise.Normal && !GoldTicket.Applies(s.Turn) &&
                            (legs&(1<<n.Leg))==0 && !n.CharmAt(n.Leg).Seen && n.Valid(s),
                            $"sealed keyring {seed} {n.Key} {s.Now}");
                        if(r<12) {
                            var clone=Wire.Decode<Frame>(Wire.Encode(s));
                            Check(clone.Night.Valid(clone) && clone.Night.Jingling(clone) &&
                                clone.Night.CharmLog.SequenceEqual(n.CharmLog),"rejoin before keyring");
                            int owner=clone.Actor;
                            clone.Actor=(owner+1)%count;
                            Check(!clone.Night.Valid(clone),"wrong catcher");
                            clone.Actor=owner;
                            clone.Night.CharmRoll++;
                            Check(!clone.Night.Valid(clone),"wrong jingle");
                        }
                    }
                    match.NextNightBeat();
                    repeat?.NextNightBeat();
                    if(repeat!=null) {
                        var v=repeat.State;
                        Check(v.Team==s.Team && v.Enemy==s.Enemy && v.Now==s.Now && v.Night.CharmRoll==n.CharmRoll &&
                            v.Night.CharmLog.SequenceEqual(n.CharmLog),"keyring stable on replay");
                    }
                    var h=s.Latest;
                    bool charm=h!=null && h.At==s.Now && K.Is(h.Source-1);
                    Check(ready==charm,"no missing or invented keyring");
                    if(!charm) continue;
                    var a=n.CharmAt(n.Leg);
                    Check(n.Boss && n.Leg>=1 && a.Matches(h) && a.Follows(fee) && n.CharmRoll==0 &&
                        !n.HasCharm && n.Valid(s),$"keyring receipt {seed} {s.Now}");
                    if(r<6) AlterCharm(s);
                    if(r<20) {
                        var clone=Wire.Decode<Frame>(Wire.Encode(s));
                        Check(clone.Night.Valid(clone) && clone.Night.CharmLog.SequenceEqual(n.CharmLog),"joined after charm");
                        var copy=n.Snapshot(); copy.CharmLog[^1].Delta++;
                        Check(a.Matches(h) && n.CharmAt(n.Leg).Delta==h.Delta,"copy does not alter keyring history");
                    }
                    if(a.Order==2) third++; else fourth++;
                    if(a.To!=a.Original) escaped++;
                    if(a.Result==K.Reverse) flipped++;
                    if(a.Result>=K.Giant) rare++;
                    if(a.Blocked+a.Overflow>0) stopped++;
                    if(s.Phase==Phase.Replay) goal++;
                    seen[a.Zone*K.Rings+a.Ring]=true;
                    hits++; opened++; legs|=1<<n.Leg;
                }
                Check(guard>0 && n.Valid(s) && n.CharmLog.Length==NightCatalog.Bits(legs),"keyring finish");
                if(legs!=0) any++;
                while(other.State.Phase!=Phase.Result && --guard>0) other.NextNightBeat();
                var prior=other.State;
                Check(guard>0 && prior.Night.Valid(prior) && prior.Night.Drinks &&
                    !prior.Night.Charms && prior.Night.CharmLog.Length==0 && prior.Night.CharmRoll==0,"previous run");
                if(s.Won) wins++;
                if(prior.Won) oldWins++;
                if(s.Won!=prior.Won) changed++;
                if(legs==0) Check(s.Team==prior.Team && s.Enemy==prior.Enemy && s.Now==prior.Now &&
                    n.Victories==prior.Night.Victories && n.TriggerCount==prior.Night.TriggerCount,"no charm, no changes");
            }
            Console.WriteLine($"CHARM_RATE {count}p runs={per} any={any} triggers={hits} wins={oldWins}->{wins} changed={changed}");
        }
        Check(sealedCount==opened && (per<25 || third>0 && fourth>0 && flipped>0 && stopped>0 && goal>0),"charm coverage");
        Console.WriteLine($"CHARM_OK count={opened} pairs={seen.Count(x=>x)} third={third} fourth={fourth} reverse={flipped} rare={rare} stopped={stopped} moved={escaped} finished={goal}");
    }
}

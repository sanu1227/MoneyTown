using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Sillyeok;
using T=Sillyeok.NightTune;

internal static partial class NightChecks
{
    // Compact interface for the offline guide. Each block uses exactly
    // the same set of valid target/sign choices as the device picker.
    static void ExportTunePreview()
    {
        for(int id=0;id<T.Count;id++) {
            int machine=T.Device(id),strength=machine==4?4:2;
            var row=new List<int> { id,T.Power(id),TurnSample.TuneStart+TurnSample.TuneItem(id)+1 };
            for(int face=0;face<T.Outcomes;face++) {
                row.Add(T.Weight(id,face));
                row.Add(T.Code(id,face)-T.Start);
            }
            for(int count=2;count<=4;count++)
            for(int lead=0;lead<count;lead++) for(int mate=0;mate<count;mate++) {
                if(lead==mate) continue;
                for(int input=-1;input<count;input++)
                for(int sign=machine==0?1:-1;sign<=1;sign+=2)
                foreach(int turn in new[]{1,2,11}) {
                    for(int face=0;face<T.Outcomes;face++) {
                        T.Apply(id,face,lead,mate,turn,input,sign*strength,out int to,out int raw,out int charge);
                        row.Add((to+1)*65536+(raw+99)*256+charge+99);
                    }
                }
            }
            Console.WriteLine(string.Join(",",row));
        }
    }

    static void TuneTables()
    {
        int edges=0,pulses=0;
        var labels=new HashSet<int>();
        Check(T.Start==NightKick.End+1 && !T.Is(T.Start-1) && !T.Is(T.End+1),"machine code space");
        for(int id=0;id<T.Count;id++) {
            int cursor=0,device=id/64,dept=id%4,hat=(id%64)/4;
            Check(T.Device(id)==device && T.Dept(id)==dept && T.Head(id)==hat &&
                T.Cap(id)==NightCatalog.Part[hat*14+9] && T.Power(id)==
                (device==4?4:2)+(NightWork.Department(hat)==dept?2:0),"wiring");
            for(int face=0;face<T.Outcomes;face++) {
                int start=cursor; cursor+=T.Weight(id,face);
                Check(start<cursor && T.Draw(id,start)==face && T.Draw(id,cursor-1)==face &&
                    decimal.Parse(T.Rate(id,face).TrimEnd('%'),CultureInfo.InvariantCulture)*10000000m==cursor-start,"fuse threshold");
                int code=T.Code(id,face);
                Check(T.Is(code) && NightCatalog.Label(code)==T.Outcome(id,face) && T.Rule(id,face).Length>0 &&
                    NightCatalog.Info(code)==T.Rule(id,face),"machine label");
                labels.Add(code);
                edges+=2;
                for(int lead=0;lead<4;lead++) for(int mate=0;mate<4;mate++) {
                    if(lead==mate) continue;
                    for(int input=-1;input<4;input++) for(int sign=device==0?1:-1;sign<=1;sign+=2)
                    foreach(int turn in new[]{1,2,11}) {
                        int raw=(device==4?4:2)*sign;
                        T.Apply(id,face,lead,mate,turn,input,raw,out int to,out int amount,out int charge);
                        Check(to>=-1 && to<=3 && amount!=0 && Math.Abs(amount)<=99 && Math.Abs(charge)<=99,"machine bounds");
                        int x=T.Power(id);
                        if(face==T.Stock) Check(to==input && raw==amount && charge==0,"factory pulse");
                        if(face==T.Cross) Check(to==input && amount==-sign*x && charge==0,"wires");
                        if(face==T.Warranty) Check(to==mate && amount==12 && charge==99,"warranty");
                        if(face>=T.Evict) Check(to==(face==T.Evict?-1:lead) && amount==-99 &&
                            charge==(face==T.Evict?99:-99),"recall");
                        if(face==T.Crew && dept==0) Check(to==-1 && amount==-(x+3),"wash");
                        if(face==T.Crew && dept==1) Check(to==mate && amount==x+3,"treatment");
                        if(face==T.Crew && dept==2) Check(to==input && amount==x*sign && charge==2,"concert");
                        if(face==T.Crew && dept==3) Check(to==-1 && amount==-x && charge==1,"delivery");
                        if(face==T.Hat && hat==6) Check(to==lead && amount==-x && charge==99,"lightning");
                        if(face==T.Machine && device==4) Check(to==lead && amount==-2*x && charge==99,"foil");
                        pulses++;
                    }
                }
            }
            Check(cursor==T.Faces && T.Weight(id,T.Stock)==500000000 && T.Weight(id,T.Warranty)==998 &&
                T.Weight(id,T.Evict)==1 && T.Weight(id,T.Fired)==1,"one billion draws");
        }
        Check(labels.Count==34,"all machine outputs");
        static void Rejected(Action perform) {
            try {perform();} catch(ArgumentOutOfRangeException) {return;}
            throw new Exception("invalid machine input");
        }
        Rejected(()=>T.Draw(-1,0)); Rejected(()=>T.Draw(320,0));
        Rejected(()=>T.Draw(0,-1)); Rejected(()=>T.Draw(0,T.Faces));
        Rejected(()=>T.Apply(0,0,0,0,1,0,2,out _,out _,out _));
        Rejected(()=>T.Apply(0,0,0,1,1,0,-2,out _,out _,out _));
        Rejected(()=>T.Apply(319,0,0,1,1,0,2,out _,out _,out _));
        Console.WriteLine($"TUNE TABLE {T.Count} pairs · {edges} boundaries · {pulses} pulses · {labels.Count} outputs");
    }

    static void TryBrokenTune(Frame s)
    {
        var n=s.Night;var notes=n.TuneLog;int k=notes.Length-1;
        var a=notes[k];
        void Reject(string why) {
            Check(!n.Valid(s),"altered repair "+why);
            notes[k]=a;
        }
        notes[k].Leg=1; Reject("early");
        notes[k].Id^=1; Reject("job");
        notes[k].Mate=a.Owner; Reject("solo");
        notes[k].Mate=s.Count; Reject("absent");
        notes[k].Result=8; Reject("outcome");
        notes[k].Power=0; Reject("fuse");
        notes[k].Input=7; Reject("socket");
        notes[k].First=-2; Reject("duet");
        notes[k].Sign=-a.Sign; Reject("sign");
        notes[k].Raw++; Reject("output");
        notes[k].Charge++; Reject("meter");
        notes[k].At++; Reject("late");
        notes[k].Left++; Reject("after");
        notes[k].Original=-5; Reject("destination");
        notes[k].To=4; Reject("recipient");
        notes[k].Aid=-1; Reject("recovery");
        n.TuneLog=notes.Append(a).ToArray();
        Check(!n.Valid(s),"second repair");
        n.TuneLog=Array.Empty<TuneNote>();
        Check(!n.Valid(s),"lost invoice");
        n.TuneLog=notes;
        n.Tunes=false; Check(!n.Valid(s),"old room repair"); n.Tunes=true;
        Check(n.Valid(s),"repair restored");
    }

    static void CheckTunes(int per)
    {
        Check(per>=1 && per<=100000,"sample size");
        TuneTables();
        int total=0,changed=0,wins=0,oldWins=0,moved=0,spent=0,ended=0;
        var found=new HashSet<int>();var faces=new int[T.Outcomes];
        for(int count=2;count<=4;count++) {
            var routes=new NightRoutes(581191);
            for(int j=0;j<per;j++) {
                var route=routes.Next();
                uint seed=Seed(581191+j);
                Match Play(bool on) => Match.ForNight(seed,Heroes(count),route,31).WithTurns(true,j%6,tunes:on,scratches:false);
                var m=Play(true); var old=Play(false); var same=j<10?Play(true):null;
                var s=m.State;var n=s.Night;
                if(j<3) {
                    Check(new Match.NightOdds(s).Trial(44).State.Night.Tunes &&
                        !new Match.NightOdds(old.State).Trial(44).State.Night.Tunes &&
                        !Match.ForNight(seed,Heroes(count),route,31).WithTurns(true,kicks:false).State.Night.Tunes,
                        "machine forecast version");
                }
                int mask=0,guard=24000;
                while(s.Phase!=Phase.Result && --guard>0) {
                    var first=s.Latest;
                    bool live=n.TuneRoll!=0;
                    if(live) {
                        Check(n.HasTune && n.Tuning(s) && first.Partner>=0 && first.From==s.Actor &&
                            s.Turn.Kind==Surprise.Normal && !GoldTicket.Applies(s.Turn) && !s.Healing && !s.Double &&
                            s.TargetAt-s.PhaseTicks==T.Windup && (mask&(1<<n.Leg))==0 && n.Valid(s),
                            $"sealed machine {seed} {n.Key} {s.Now}");
                        if(j<18) {
                            var copy=Wire.Decode<Frame>(Wire.Encode(s));
                            Check(copy.Night.Valid(copy) && copy.Night.Tuning(copy) && !copy.Night.TuneAt(n.Leg).Seen,"hidden repair");
                            copy.Healing=true;
                            Check(!copy.Night.Valid(copy),"leaked target");
                        }
                    }
                    m.NextNightBeat(); same?.NextNightBeat();
                    if(same!=null) {
                        var v=same.State;
                        Check(v.Now==s.Now && v.Team==s.Team && v.Enemy==s.Enemy &&
                            v.Night.TuneRoll==n.TuneRoll && v.Night.TuneLog.SequenceEqual(n.TuneLog),"reproducible repair");
                    }
                    var h=s.Latest;
                    Check(live==(h!=null && h.At==s.Now && T.Is(h.Source-1)),"single repair");
                    if(!live) continue;
                    var a=n.TuneAt(n.Leg);
                    Check(n.Boss && n.Leg>=3 && a.Seen && a.Matches(h) && a.Follows(first) &&
                        !n.HasTune && n.TuneRoll==0 && n.Valid(s),"repair receipt "+seed);
                    if(j<18) {
                        TryBrokenTune(s);
                        var clone=n.Snapshot(); clone.TuneLog[^1].Raw++;
                        Check(a.Equals(n.TuneAt(n.Leg)),"independent forecast");
                        var copy=Wire.Decode<Frame>(Wire.Encode(s));
                        Check(copy.Night.Valid(copy) && copy.Night.TuneLog.SequenceEqual(n.TuneLog),"joined after repair");
                    }
                    if(a.Original!=a.To) moved++;
                    if(a.Charge!=0) spent++;
                    if(s.Phase==Phase.Replay) ended++;
                    total++; faces[a.Result]++; found.Add(a.Id); mask|=1<<n.Leg;
                }
                while(old.State.Phase!=Phase.Result && --guard>0) old.NextNightBeat();
                var before=old.State;
                Check(guard>0 && n.Valid(s) && n.TuneLog.Length==NightCatalog.Bits(mask),"end repairs");
                Check(before.Night.Valid(before) && before.Night.Kicks && !before.Night.Tunes &&
                    before.Night.TuneLog.Length==0 && before.Night.TuneRoll==0,"0.57 room");
                if(mask==0) Check(s.Now==before.Now && s.Team==before.Team && s.Enemy==before.Enemy &&
                    n.Victories==before.Night.Victories && n.TriggerCount==before.Night.TriggerCount,"no repair unchanged");
                if(s.Won) wins++;
                if(before.Won) oldWins++;
                if(s.Won!=before.Won) changed++;
            }
        }
        if(per>=5000) Check(found.Count==320 && spent>0 && ended>0 && changed>0,"repair coverage");
        Console.WriteLine($"TUNE RUNS {per*3} · {total} repairs · {found.Count} sets · faces {string.Join('/',faces)} · redirected {moved} charge {spent} KO {ended} wins {oldWins}->{wins} changed {changed}");
    }
}

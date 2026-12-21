using System;
using Sillyeok;

internal static partial class NightChecks
{
    static void ReadoutChecks(int rounds)
    {
        int followed=0,skips=0,shared=0,mine=0,tech=0;
        int paths=0,loose=0,repeats=0,changes=0,ranges=0,internalGaps=0,ticketGaps=0;
        int rails=0,handoffs=0,flying=0,four=0,pairFrames=0;
        static int ActualPair(Frame frame,Impact h)
        {
            var job=frame.Night==null?default:frame.Night.TuneAt(frame.Night.Leg);
            return job.Matches(h)?job.Mate:h.Partner;
        }
        int chainsOpened=0,assistsShown=0,blockedClaims=0;
        void InspectOwner(Frame frame,TurnJournal book,TurnJournal late,TurnJournal gap)
        {
            Check(!book.OpenChain(frame,-2) && !book.OpenChain(frame,frame.Count) &&
                !book.OpenChain(frame,int.MaxValue),"reject unknown owner");
            int index=0;
            for(int j=0;j<=frame.Count;j++) {
                int seat=book.SeatAt(j),hits=frame.Turn.Hits[seat+1];
                Check(!late.OpenChain(frame,seat),"late join cannot invent an order");
                Check(book.OpenChain(frame,seat)==(hits>0),"known owner");
                if(hits==0) continue;
                bool complete=true;
                for(int k=0;k<hits;k++) if(gap[index+k]==null) complete=false;
                Check(gap.OpenChain(frame,seat)==complete,"missing link inside chain");
                if(!complete) blockedClaims++;
                Check(book.Pinned && !book.Shares && book.ChainFirst==index && book.ChainOwner==seat &&
                    book.ChainCount==hits && book.FocusSeat==-1 && book.ChainOnly,"bound chain");
                for(int k=0;k<hits;k++) {
                    Check(book.Selected==index+k && book.OwnerOf(frame,book.Selected)==seat &&
                        book.Move(1),"cycle inside starter's own strikes");
                    if(book[index+k].From!=seat) assistsShown++;
                }
                Check(book.Selected==index && !book.Select(index-1) && !book.Select(index+hits) &&
                    book.Selected==index && book.Move(-1) && book.Selected==index+hits-1,"links are bounded");
                Check(book.ClearFilter() && !book.ClearFilter() && !book.ChainOnly && book.ChainOwner==-2 &&
                    book.Selected==index+hits-1 && book.Move(1) && book.Selected==(index+hits)%book.Count,
                    "remove filter at the same moment");
                int witness=book[index].To>=0?book[index].To:book[index].From;
                if(witness>=0) Check(book.OpenChain(frame,seat) && book.Focus(witness) && book.FocusSeat==witness &&
                    !book.ChainOnly && book.Selected==index,"change from action to friend");
                book.ShowShares();
                Check(book.Shares && !book.ChainOnly && book.FocusSeat<0 && book.Selected==-1,"reset both filters");
                book.Pinned=gap.Pinned=false;
                chainsOpened++;
                index+=hits;
            }
            Check(index==book.Count && !book.ChainOnly && !book.Pinned,"restore list");
        }
        void CheckFriends(TurnJournal book,int seats,Frame frame)
        {
            var repair=frame.Night==null?default:frame.Night.TuneAt(frame.Night.Leg);
            int Mate(Impact h) => h==null?-1:repair.Matches(h)?repair.Mate:h.Partner;
            Check(book.PartnerAt(-1)==-1 && book.PartnerAt(book.Count)==-1,"unavailable partners");
            Check(!book.Follows(-1) && !book.Follows(0) && !book.Follows(book.Count),"index boundaries");
            for(int i=0;i<book.Count;i++) {
                var h=book[i];
                if(h==null) {
                    Check(!book.Follows(i) && !book.Follows(i+1) && !book.SameSender(i),"no hidden join");
                    continue;
                }
                int head=i,tail=i,team=0,enemy=0;
                while(head>0 && book[head-1]?.Root==h.Root && book[head].Order!=0) head--;
                while(tail+1<book.Count && book[tail+1]!=null && book[tail+1].Root==h.Root && book[tail+1].Order>0) tail++;
                for(int j=head;j<=tail;j++) {
                    var a=book[j];
                    team+=HitBeat.TeamDelta(frame,a);
                    if(a.To<0) enemy+=a.Delta;
                }
                var span=new TurnJournal.Sequence(book,frame,i);
                Check(span.First==head && span.Last==tail && span.Has(i) && !span.Has(head-1) &&
                    !span.Has(tail+1) && span.Team==team && span.Foe==enemy,"visible chain and HP");
                if(span.Owner>=-1) {
                    int slot=span.Owner+1;
                    Check(tail-head+1==frame.Turn.Hits[slot] && team==frame.Turn.Team[slot] &&
                        enemy==frame.Turn.Foe[slot],"complete chain credit");
                }
                bool same=i>head && h.From==book[i-1].From && Mate(h)==Mate(book[i-1]) &&
                    (h.From>=0 || book.StreetAt(i-1).By==book.StreetAt(i).By);
                Check(book.Follows(i)==(i>head) && book.SameSender(i)==same,"visible change of actor");
                if(i==head) { paths++; if(span.Owner< -1) loose++; }
                else if(same) repeats++;
                else changes++;
            }
            book.Pinned=false;
            Check(book.FocusSeat<0 && !book.Focus(-1) && !book.Focus(seats) && !book.Focus(int.MaxValue) &&
                !book.NextSeat(1,1) && !book.NextSeat(5,-1) && !book.NextSeat(seats,0) && !book.Pinned,
                "reject unknown player");
            var present=new bool[seats];
            int available=0,first=-1,last=-1;
            for(int seat=0;seat<seats;seat++) {
                var order=new int[book.Count];
                int count=0;
                for(int i=0;i<book.Count;i++) {
                    var h=book[i];
                    Check(book.PartnerAt(i)==Mate(h),"partner or technician in known frame");
                    if(h!=null && (h.From==seat || Mate(h)==seat || h.To==seat)) {
                        if(repair.Matches(h) && repair.Mate==seat && h.To!=seat) tech++;
                        if(h.From==seat && h.To==seat) mine++;
                        if(h.Partner==seat) shared++;
                        order[count++]=i;
                    } else skips++;
                    Check(book.SeatCount(seat,i)==count,"ordered contact tally");
                }
                Check(book.SeatCount(seat)==count && book.Focus(seat)==(count>0),"player tally");
                if(count==0) { Check(!book.Pinned && book.Selected==-1,"empty view did not open"); continue; }
                if(first<0) first=seat;
                last=seat; available++; present[seat]=true;
                Check(book.Selected==order[0] && book.FocusSeat==seat && book.Pinned,"first visible contact");
                for(int i=0;i<count;i++) {
                    Check(book.Selected==order[i] && book.Move(1),"chronological player review");
                    followed++;
                }
                for(int i=count-1;i>=0;i--)
                    Check(book.Move(-1) && book.Selected==order[i],"reverse player review");
                for(int i=0;i<book.Count;i++) {
                    var h=book[i];
                    if(h==null || h.From!=seat && h.To!=seat && Mate(h)!=seat) {
                        Check(!book.Select(i) && book.Selected==order[0],"foreign picture");
                    }
                }
                Check(book.Focus(seat) && book.FocusSeat<0 && book.Selected==order[0] && book.Pinned,
                    "show all, keep photo");
                book.Pinned=false;
            }
            Check(book.NextSeat(seats,1)==(available!=0) && book.FocusSeat==first,"first on record");
            if(available!=0) {
                Check(book.NextSeat(seats,-1)==(available>1) && book.FocusSeat==last,"previous skip missing player");
                for(int i=0;i<seats;i++) if(present[i]) {
                    int prior=book.Selected;
                    var h=book[prior];
                    Check(book.NextSeat(seats,1)==(available>1) && book.FocusSeat==i,"next on record");
                    if(h.From==i || h.To==i || h.Partner==i) Check(book.Selected==prior,"keep shared frame");
                }
                book.BackToList();
                Check(book.Pinned && book.FocusSeat<0 && book.Selected<0,"back to all contacts");
            }
            book.Pinned=false;
        }
        BanterChecks();
        int spoken=0,groups=0;
        int longTurns=0,most=0,details=0,reviewed=0,missing=0,resumed=0,holes=0;
        int frames=0,contacts=0,turns=0,early=0,chains=0,recaps=0,aid=0,crates=0;
        for(int size=2;size<=4;size++) {
            var route=new NightRoutes((uint)(size+1948));
            for(int run=0;run<rounds;run++) {
                var seed=Seed(10582+run*4+size);
                var match=run%4==0?new Match(seed,Heroes(size)).WithTurns(true,run%6):
                    Match.ForNight(seed,Heroes(size),route.Next(),31).WithTurns(true,run%6,
                        party:run%9==3,waiver:run%9==4);
                var s=match.State;
                var t=s.Turn;
                var journal=new TurnJournal();
                int promise=0;
                var joined=new TurnJournal();
                var interrupted=new TurnJournal();
                var trace=new System.Collections.Generic.List<Impact>(20);
                var before=new (int team,int foe)[20];
                var after=new (int team,int foe)[20];
                int team=0,foe=0,owner=-2,prior=-2;
                for(int tick=0;s.Phase!=Phase.Result;tick++) {
                    Check(tick<100000,"readout run did not finish");
                    journal.Observe(s);
                    if(s.Picking) {
                        if(t.Number!=1) {
                            var last=new TurnReadout(s,new HitBeat(s,s.Now));
                            last.Totals(out int a,out int b,out int count);
                            Check(!last.Preparing && last.Actor==-2 && last.Receiver==-2,"no combat marker on the next hand");
                            Check(last.Position==-1 && a==s.Team-team && b==s.Enemy-foe && count>=size+1,"complete previous turn");
                            Check(count==trace.Count && journal.Count==count && journal.Known==count && journal.Ticket>0,"every contact survives");
                            joined.Reset(); joined.Observe(s);
                            Check(joined.Count==count && joined.Known==Math.Min(12,count) && joined.Ticket==0,"late join keeps original count");
                            int first=count-joined.Known;
                            // A client saw exactly one hit, missed the whole
                            // middle and returned during the following hand.
                            interrupted.Observe(s);
                            Check(interrupted.Count==count && interrupted.Known==Math.Min(13,count) &&
                                interrupted.Ticket==journal.Ticket && interrupted.Ready(s),"middle loss retains first hit");
                            int next=Math.Max(1,first);
                            Check(interrupted.Move(1) && interrupted.Selected==0 &&
                                interrupted.Move(1) && interrupted.Selected==next &&
                                interrupted.Move(-1) && interrupted.Selected==0 &&
                                interrupted.Move(-1) && interrupted.Selected==count-1,"skip both ways around a gap");
                            Check(!journal.Pinned && journal.Selected==-1 && !joined.Select(-1) && !joined.Select(count) &&
                                !joined.Move(0) && !joined.Move(int.MinValue),"invalid contact commands");
                            Check(joined.Move(-1) && joined.Selected==count-1 && joined.Move(1) && joined.Selected==first,
                                "skip contacts outside the room window");
                            int cut=journal.ColumnBreak();
                            Check(cut<=10 && count-cut<=10 && (count<=10?cut==count:Math.Abs(count-2*cut)<=4),"balanced receipt");
                            if(count>12) longTurns++;
                            most=Math.Max(most,count);
                            for(int i=0;i<count;i++) {
                                Check(journal[i]==trace[i] && joined[i]==(i<count-12?null:trace[i]),"no invented early contacts");
                                void CheckHealth(TurnJournal book)
                                {
                                    var m=book.Health(i);
                                    Check((m.TeamBefore,m.FoeBefore)==before[i] && (m.TeamAfter,m.FoeAfter)==after[i],
                                        "recovered HP "+seed+"/"+t.Number+" #"+i+" "+(m.TeamBefore,m.FoeBefore)+" -> "+(m.TeamAfter,m.FoeAfter)+" wanted "+before[i]+" -> "+after[i]);
                                    reviewed++;
                                }
                                Check(journal.Move(1) && journal.Selected==i && journal.Pinned,"read whole chain");
                                CheckHealth(journal);
                                if(i>0 && i<first) {
                                    Check(interrupted[i]==null && !interrupted.Select(i),"hole became selectable");
                                    holes++;
                                } else {
                                    Check(interrupted.Select(i) && interrupted[i]==trace[i],"interrupted hit identity");
                                    CheckHealth(interrupted);
                                    resumed++;
                                }
                                if(i<first) {
                                    Check(!joined.Select(i) && joined.Selected==first,"cannot see a missing entry"); missing++;
                                } else {
                                    Check(joined.Select(i) && joined[i].At==journal[i].At,"known after joining");
                                    CheckHealth(joined);
                                }
                                details++;
                            }
                            Check(journal.Unison==promise && (journal.Reply!=null)==(promise>0),"group on complete turn");
                            Check(joined.Reply==null && interrupted.Unison==promise && (interrupted.Reply!=null)==(promise>0 && interrupted.Known==count),
                                "partial turns skip the group line");
                            if(promise>0) groups++;
                            void CheckGap(TurnJournal book)
                            {
                                Check(!book.Gap(s,-1,out _,out _) && !book.Gap(s,count,out _,out _),"gap bounds");
                                int absent=0;
                                for(int start=0;start<count;start++) {
                                    bool hole=book.Gap(s,start,out int end,out var hp);
                                    Check(hole==(book[start]==null && (start==0 || book[start-1]!=null)),"one gap per block");
                                    if(!hole) continue;
                                    Check(end>=start && end<count && end<book.ColumnBreak() && (end+1==count || book[end+1]!=null) &&
                                        (hp.TeamBefore,hp.FoeBefore)==before[start] &&
                                        (hp.TeamAfter,hp.FoeAfter)==after[end],"missing HP interval");
                                    for(int j=start;j<=end;j++) Check(book[j]==null,"missing photos only");
                                    absent+=end-start+1;
                                    ranges++;
                                    if(start>0) internalGaps++;
                                    if(t.TeamChange!=0 || t.FoeChange!=0) ticketGaps++;
                                }
                                Check(count-absent==book.Known,"all skipped contacts covered");
                            }
                            CheckGap(journal);
                            CheckGap(joined);
                            CheckGap(interrupted);
                            InspectOwner(s,journal,joined,interrupted);
                            CheckFriends(journal,size,s);
                            CheckFriends(joined,size,s);
                            CheckFriends(interrupted,size,s);
                            journal.Pinned=true;
                            journal.BackToList();
                            Check(journal.Selected==-1 && journal.Pinned && journal.Move(-1) && journal.Selected==count-1,
                                "back to the list, wrap to the last hit");
                            interrupted.Reset();
                            Check(interrupted.Selected<0 && !interrupted.Ready(s) && !interrupted.Pinned &&
                                interrupted.Known==0 && interrupted.Ticket==0,"clear on leaving room");
                            joined.Pinned=false;
                            Check(joined.Selected==-1 && !joined.Pinned,"unpin clears the review");
                            turns++;
                        }
                        trace.Clear();
                        team=s.Team; foe=s.Enemy;
                        owner=prior=-2;
                        promise=(t.Id+run)%3==0?0:5+(t.Id+run)%4;
                        for(int seat=0;seat<size;seat++) {
                            Check(match.Stamp(seat,t.Id,promise==0?5+seat:promise),"stamp");
                            Check(TurnBanter.Line(t,seat)==null && TurnBanter.Together(t)==0,"keep pending choices private");
                            spoken++;
                        }
                    }
                    int queued=t.Position;
                    if(s.Phase==Phase.Fight && t.Step==TurnStep.Acting && s.Streak==0)
                        owner=s.Cause==Technique.Overtime?-2:s.Actor;
                    var old=s.Latest;
                    if(!s.Picking) Check(!journal.Pinned && journal.FocusSeat<0 && journal.Selected==-1 && !journal.Move(1) && !journal.Select(0) && !journal.Focus(0),
                        "new hand cleared the old picture");
                    var hp=(s.Team,s.Enemy);
                    match.Tick();
                    if((s.Phase!=Phase.Fight && s.Phase!=Phase.Replay) ||
                        t.Step!=TurnStep.Acting && t.Step!=TurnStep.Landing) continue;
                    var hit=s.Latest;
                    if(hit!=null && hit!=old) {
                        prior=owner;
                        before[trace.Count]=hp;
                        after[trace.Count]=(s.Team,s.Enemy);
                        if(trace.Count==0) interrupted.Observe(s);
                        trace.Add(hit);
                        contacts++;
                        if(queued!=t.Position) early++;
                        if(hit.Order>0) chains++;
                        if(hit.Aid>0) aid++;
                        if(s.Night?.OnDuty==true && s.Night.Band.Matches(hit)) crates++;
                    }
                    var beat=new HitBeat(s,s.Now);
                    var line=new TurnReadout(s,beat);
                    var trail=new TurnChain(s,beat,line);
                    if(s.Phase==Phase.Fight && line.Position>=0 && hit?.Cause!=Technique.Overtime &&
                        t.Kind==Surprise.Normal && !GoldTicket.Applies(t)) {
                        int count=line.Hits(line.Owner);
                        bool switcher=false;
                        Check(trail.Count==count,"every settled strike on the rail");
                        for(int j=0;j<count;j++) {
                            var link=s.Hits[trail.First+j];
                            Check(link.At+HitBeat.Flight<=s.Now && link.Order==j &&
                                link==trace[trace.Count-(beat.Landed?0:1)-count+j],"only visible actors on the rail");
                            if(link.From!=line.Owner || ActualPair(s,link)>=0) switcher=true;
                        }
                        Check(trail.RunLength(s,-1)==0 && trail.RunLength(s,count)==0,"chain stays inside visible range");
                        int segment=0;
                        while(segment<count) {
                            int length=trail.RunLength(s,segment);
                            Check(length>=1 && segment+length<=count,"bounded repeated actors");
                            int origin=trail.First+segment;
                            var source=s.Hits[origin];
                            for(int k=1;k<=length && k+segment<count;k++) {
                                var next=s.Hits[origin+k];
                                bool same=source.From==next.From && ActualPair(s,source)==ActualPair(s,next);
                                if(source.From<0 && s.Night!=null && !s.Night.Boss)
                                    same&=s.Night.Pack.Trail[origin].By==s.Night.Pack.Trail[origin+k].By;
                                Check(same==(k<length),"consecutive actor grouping, preserve street twins");
                            }
                            segment+=length;
                        }
                        Check(trail.Shown==(count>1 || switcher) && trail.HandedOff==switcher,"owner and chain roles");
                        if(trail.Shown) {
                            rails++;
                            if(!beat.Landed) flying++;
                            if(switcher) handoffs++;
                            if(count==4) four++;
                        }
                    } else Check(!trail.Shown,"no chain over a special rule, overtime or replay");
                    if(hit!=null && hit.At>=t.At && (!beat.Landed || beat.Caption || beat.Recap)) {
                        if(line.Owner!=prior) throw new Exception($"owner {seed}/{tick} {line.Owner} expected {prior} pos {t.Position} age {beat.Age}");
                        if(beat.Hit.Cause!=Technique.Overtime) {
                            Check(!line.Preparing && line.Actor==beat.Hit.From && line.Partner==ActualPair(s,beat.Hit),"visible actor");
                            if(NightTune.Is(beat.Hit.Source-1)) {
                                var job=s.Night.TuneAt(s.Night.Leg);
                                Check(job.Matches(beat.Hit) && line.Active(job.Mate) && line.Active(job.Owner) &&
                                    beat.Hit.Partner<0,"both people lit, no extra action");
                                pairFrames++;
                            }
                            Check(line.Receiver==(beat.Landed?beat.Hit.To:-2),"receiver only after contact");
                        }
                        if(beat.Recap) recaps++;
                    }
                    if(hit?.Cause==Technique.Overtime) continue;
                    line.Totals(out int us,out int them,out int hits);
                    // Escorts leave alive on objective maps. The scene closes but
                    // their remaining life must never score as damage.
                    int escorts=0;
                    if(s.Night!=null && !s.Night.Boss && s.Enemy==0 && beat.Landed)
                        foreach(int life in s.Night.Pack.Life) escorts+=life;
                    Check((uint)beat.Enemy<=s.MaxEnemy && (uint)beat.Team<=s.MaxTeam,"health visible while in flight");
                    if(team+us!=beat.Team || foe+them!=beat.Enemy+escorts)
                        throw new Exception($"turn sums {seed}/{tick} {t.Id}/{t.Stub} {team}+{us} vs {beat.Team}, {foe}+{them} vs {beat.Enemy}");
                    if(hit!=null && hit.At>=t.At && line.Owner>=-1 && (!beat.Landed || beat.Recap))
                        Check(line.Hits(line.Owner)==beat.Hit.Order+(beat.Landed?1:0),"no future hits");
                    frames++;
                }
            }
        }
        Check(early>0 && turns>0 && recaps>0 && chains>0,"missing coverage");
        Check(resumed+holes==details && reviewed+missing-resumed==details*2,"late join count and review total");
        Check(followed>0 && skips>0 && shared>0 && mine>0,"reviewable roles");
        Check(groups>0 && groups<turns,"both group and individual replies");
        Check(chainsOpened>0 && assistsShown>0 && blockedClaims>0,"owner filter coverage");
        Console.WriteLine($"CHAIN_HISTORY_OK actions={chainsOpened} assists={assistsShown} incomplete={blockedClaims}");
        Check(rails>handoffs && handoffs>0 && flying>0 && four>0,"chain portrait coverage");
        Console.WriteLine($"CHAINS_OK frames={rails} changed={handoffs} flying={flying} four={four} repair={pairFrames}");
        Console.WriteLine($"SPOKEN_OK lines={spoken} groups={groups} turns={turns}");
        Check(paths>loose && loose>0 && repeats>0 && changes>0,"distinct and partial runs");
        Check(ranges>internalGaps && internalGaps>0,"full and partial joins checked");
        Console.WriteLine($"GAPS_OK total={ranges} middle={internalGaps} ticket={ticketGaps}");
        Console.WriteLine($"GROUPS_OK paths={paths} unassigned={loose} repeats={repeats} changes={changes}");
        Console.WriteLine($"FRIENDS_OK related={followed} skipped={skips} partner={shared} self={mine} technician={tech}");
        Console.WriteLine($"PICTURES_OK HP={reviewed} missing={missing} recovered={resumed} holes={holes} turns={turns}");
        Console.WriteLine($"READOUT_OK games={3*rounds} frames={frames} completeTurns={turns} contacts={contacts} earlyAdvances={early} chains={chains} rewind={recaps} prepaid={aid} band={crates} entries={details} over12={longTurns} max={most}");
    }
}

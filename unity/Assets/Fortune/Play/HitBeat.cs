using System;

namespace Sillyeok
{
    // A 2x report can first show damage after the normal pose hold.
    // Rebase that pose on its first visible frame only. Never rewind the
    // event, health, sound, input, or the room's presentation clock.
    internal struct RoomContact
    {
        int count,at;
        float first;
        Impact inFlight;
        int flightDraw,flightRound,flightTurn;
        // Even the shortest follow-up has ten ticks including the flight.
        internal const float CatchUp=8;

        // The room owns the result. Do not replay a past sound or put a
        // second hold on it when we open the arena again. A projectile still
        // in the air and an impact on this exact tick both remain live.
        internal static int AlreadyLanded(Frame frame)
        {
            var h=frame?.Latest;
            return h!=null && frame.Phase==Phase.Fight && frame.Now>h.At+HitBeat.Flight?h.At:-1;
        }
        // At double speed an old snapshot can run 4.5 ticks ahead while
        // waiting for a packet. Stop halfway into the next known flight.
        // A new packet always starts at its own tick or later.
        internal static float Ahead(Frame frame,float elapsed,float rate)
        {
            float ticks=elapsed*rate;
            if(ticks<=HitBeat.Flight || rate<=1 || frame.Phase!=Phase.Fight ||
                frame.Turn==null || !frame.Turn.Online || frame.Between) return ticks;
            int until=frame.TargetAt-frame.PhaseTicks;
            return until>0?Math.Min(ticks,until+HitBeat.Flight*.5f):ticks;
        }

        // A fresh report can be the first one to contain an entire strike.
        // Give it one frame of flight only if the previous view was already
        // preparing this exact attack. Never infer a hit from a future roll.
        internal static float FirstFlight(Frame before,Frame next,float shown,float seconds=0)
        {
            if(before?.Phase!=Phase.Fight || next?.Phase!=Phase.Fight ||
                before.Turn?.Online!=true || next.Turn?.Online!=true ||
                before.Between || next.Between || before.Turn.Id!=next.Turn.Id ||
                before.RoundKey!=next.RoundKey || (before.Night==null)!=(next.Night==null) ||
                next.Now-before.Now>8 || !(seconds>=0 && seconds<=.45f)) return 0;
            var h=next.Latest;
            if(h==null || h.Delta>=0 || h.Cause==Technique.Overtime || before.Now>=h.At ||
                before.Roll!=h.Root || before.Streak!=h.Order || before.Actor!=h.From ||
                before.Cause!=h.Cause || before.Partner!=h.Partner) return 0;
            // For the longer gaps insist on one new hit and the same
            // windup on the old screen. Don't splice across a lost chain,
            // a restart, or another pair that happened to hit for zero.
            if(next.Now-before.Now>6 || seconds>.25f) {
                int wind=before.TargetAt-before.PhaseTicks;
                if(before.Turn.Step!=TurnStep.Acting || before.Spotlight!=(h.Focus==1) ||
                    before.Double!=h.Double || wind<=0 || wind>h.At-before.Now ||
                    before.Verb!=h.Verb || before.PartnerVerb!=h.PartnerVerb ||
                    before.Count!=next.Count) return 0;
                int length=next.Hits.Count;
                if(before.Latest==null) {
                    if(length!=1) return 0;
                } else {
                    if(length<2) return 0;
                    var prior=next.Hits[length-2];
                    if(prior.At!=before.Latest.At || prior.Root!=before.Latest.Root ||
                        prior.Order!=before.Latest.Order || prior.From!=before.Latest.From ||
                        prior.To!=before.Latest.To || prior.Delta!=before.Latest.Delta) return 0;
                }
            }
            float contact=h.At+HitBeat.Flight;
            if(next.Now<contact || next.Now>contact+1 || shown>=contact) return 0;
            float tick=Math.Max(shown,contact-1);
            var visible=new HitBeat(next,tick);
            return visible.Team==before.Team && visible.Enemy==before.Enemy &&
                visible.Charge==before.Charge?tick:0;
        }

        // A slow draw can jump from a visible projectile to a six-tick-old
        // landing at 2x. Only finish the flight the player actually saw on
        // the preceding draw. A rejoin or a newer hit has no such receipt.
        bool SameFlight(Frame frame,Impact h,int draw) =>
            draw>0 && flightDraw==draw-1 && inFlight!=null &&
            frame.RoundKey==flightRound && frame.Turn.Id==flightTurn &&
            h.At==inFlight.At && h.Root==inFlight.Root && h.Order==inFlight.Order &&
            h.From==inFlight.From && h.To==inFlight.To && h.Partner==inFlight.Partner &&
            h.Delta==inFlight.Delta && h.Verb==inFlight.Verb && h.Cause==inFlight.Cause;

        internal float Delay(Frame frame,float now,float rate,int draw=-1)
        {
            var h=frame.Latest;
            if(frame.Phase!=Phase.Fight || frame.Turn==null || !frame.Turn.Online ||
                frame.Picking || h==null || h.Delta>=0 || h.Cause==Technique.Overtime) return 0;
            float age=now-h.At-HitBeat.Flight;
            if(age<0) {
                if(rate==2 && age>=-HitBeat.Flight && draw>=0 && !frame.Between) {
                    inFlight=h;
                    flightDraw=draw;
                    flightTurn=frame.Turn.Id;
                    flightRound=frame.RoundKey;
                }
                return 0;
            }
            if(age>=CatchUp) return 0;
            if(count!=frame.Hits.Count || at!=h.At) {
                count=frame.Hits.Count;
                at=h.At;
                // Double speed can advance five ticks in 125 ms. Use the
                // natural one-tick freeze for the tail of that window, so
                // recovery still needs at most four ticks of compensation.
                float window=rate==2?5:2.25f*rate;
                first=age>=.5f && age<=window?Math.Min(4,age):0;
                if(rate==2 && age>5 && age<=6 && !frame.Between && SameFlight(frame,h,draw))
                    first=age-1;
                inFlight=null;
            }
            if(first==0) return 0;
            // Repay the short, late hold linearly. Even at six ticks it has
            // no more than 3.5x recoil speed and ends before the next throw.
            if(first>4) return first*Math.Min(1,(CatchUp-age)/(CatchUp-first-1));
            float t=Math.Max(0,(age-first-1)/(CatchUp-first-1));
            return Math.Min(age,first*(1-t*t*(3-2*t)));
        }
    }

    // Hold the first damage pose in real time while a quick turn runs at
    // 1.5x or 2x. Repay the difference during recoil, before the next flight.
    // A speed change in the middle of the same hit must never rewind it.
    internal struct ContactPace
    {
        int count,at;
        float rate;

        internal float Delay(Frame frame,float now,float speed)
        {
            var h=frame.Latest;
            if(frame.Phase!=Phase.Fight || frame.Turn==null || frame.Picking ||
                h==null || h.Delta>=0 || h.Cause==Technique.Overtime) return 0;
            float age=now-h.At-HitBeat.Flight;
            if(age<0 || age>=RoomContact.CatchUp) return 0;
            if(count!=frame.Hits.Count || at!=h.At) {
                count=frame.Hits.Count;
                at=h.At;
                // Leave a late arrival to the room's own presentation clock.
                rate=age<=HitBeat.HeavyHold?speed:1;
            }
            if(rate<=1) return 0;
            float end=HitBeat.HeavyHold*rate;
            float extra=Math.Min(age/rate,HitBeat.HeavyHold)*(rate-1);
            float t=Math.Max(0,(age-end)/(RoomContact.CatchUp-end));
            return extra*(1-t*t*(3-2*t));
        }
    }

    // Read-only presentation in match ticks. A hit travels for two ticks before contact.
    // Only these poses hold. Input, RNG, the room clock and the player's menus never stop.
    internal readonly struct HitBeat
    {
        public const float Flight=2f;
        public const float LiveFinish=14f;
        const float ReplaySpan=18f,ReplayLead=4f;
        // Position the cursor four ticks after a chosen contact, with all later changes hidden.
        public static float Inspect(int index,int count) => (index+(ReplayLead+4)/ReplaySpan)/count;
        public readonly Impact Hit;
        public readonly int Start,Index,Team,Enemy,Charge,Prize;
        public readonly bool Recap,Finisher,Heavy;
        readonly int direct;
        public readonly float Age,ContactAge;
        public int VisibleCount => Index<0?0:Index+(Landed?1:0);

        // Quick matches have no shields: a zero on a normal primary
        // contact is a capped heal. Altered tickets and expedition
        // equipment can rewrite the draw, so never infer odds there.
        internal static bool UsesTeamTable(Frame frame)
        {
            var turn=frame.Turn;
            return frame.Night==null && frame.Phase==Phase.Fight && turn!=null && turn.Stub>0 &&
                (turn.Step==TurnStep.Acting || turn.Step==TurnStep.Landing) &&
                turn.Kind==Surprise.Normal && !GoldTicket.Applies(turn);
        }

        internal int ActionColumn(Frame frame)
        {
            if(!Caption || !UsesTeamTable(frame) || Hit.At<frame.Turn.At) return -1;
            return RoundReceipt.Column(Hit,Hit.Delta>=0);
        }

        // Age advances by one ReplaySpan per contact. The last chain, a
        // solo highlight and a shared screening use different wall clocks.
        public float UntilRecapHit(int totalHits,float durationTicks) =>
            Recap && Age<0 ? -Age*durationTicks/(ReplaySpan*(totalHits-Start)) : 0;

        // The machine contact is not another duet. Its original two people
        // stay visible while the repair travels without exposing its result.
        internal static int PartnerOf(Frame frame,Impact hit)
        {
            if(hit==null) return -1;
            var n=frame.Night;
            if(n!=null && NightTune.Is(hit.Source-1)) {
                var job=n.TuneAt(n.Leg);
                if(job.Matches(hit)) return job.Mate;
            }
            return hit.Partner;
        }

        public Impact LatestBy(Frame frame,int seat)
        {
            // The room keeps twelve impacts, the newest of which may still be in
            // flight. Limit both sides of contact to the same eleven public hits.
            if((uint)seat>=frame.Count) return null;
            int first=Math.Max(0,VisibleCount-11);
            for(int i=VisibleCount-1;i>=first;i--) {
                var h=frame.Hits[i];
                if(h.From==seat || PartnerOf(frame,h)==seat) return h;
            }
            return null;
        }

        public bool Damaging => Hit!=null && Hit.Delta<0;
        // A basic self-hit is resolved by the turn, not by a trap, item or timeout.
        internal bool RivalBackfire => Damaging && Hit.From<0 && Hit.To<0 &&
            Hit.Cause==Technique.Basic && Hit.Order==0 && Hit.Source==0;
        public bool Landed => Age>=0 && Hit!=null;
        internal bool LateContact => Age>5 && Age<=6 && ContactAge<=1 && Damaging && !Recap;
        public const int CaptionTicks=13;
        public bool Caption => Landed && Age<CaptionTicks;
        internal const float HeavyHold=1.8f;
        public float Freeze => !Damaging?0:Finisher?2.4f:Heavy?HeavyHold:1f;
        public float Motion => Age<0 ? Age : Math.Max(0,ContactAge-Freeze);
        public float FlightProgress {
            get {
                float t=Math.Max(0,Math.Min(1,1+Age/Flight));
                return Damaging?t*t*(1.38f-.38f*t):Ease(t);
            }
        }
        public float Thrust => FlightProgress*(1-Ease(Motion/6.1f));
        // Both live and rewound finishers reach the floor before their cut.
        // The short second flight uses the same gravity with less rebound speed.
        public const float ToFloor=5.6f,Restitution=.36f;
        public bool Lifted => Prize>=0 && Landed && Hit.To<0 && Prize==direct;
        public bool Thrown => Finisher && Damaging && Landed && !Lifted;
        public float FloorAge => Motion-ToFloor;
        public float Air {
            get {
                if(!Thrown) return 0;
                float t=Motion/ToFloor;
                if(t<1) return 4*t*(1-t);
                float u=Math.Min(1,(t-1)/Restitution);
                return 4*u*(1-u)*Restitution*Restitution;
            }
        }
        public float Slide {
            get {
                if(!Thrown) return 0;
                // Lose horizontal speed to the sand at each contact.
                if(FloorAge<0) return .78f*Motion/ToFloor;
                float second=FloorAge/(ToFloor*Restitution);
                if(second<1) return .78f+.16f*second;
                float drag=Math.Min(1,(second-1)*1.2f);
                return .94f+.06f*drag*(2-drag);
            }
        }
        public float Slam => !Thrown || FloorAge<0?0:1-Ease(FloorAge/2.2f);
        // Attackers and recipients take the same short pause. Other actors,
        // timers and the network continue to advance at the regular rate.
        public float PoseTick(float tick)
        {
            if(!Damaging || !Landed) return tick;
            if(Thrown) return Hit.At+Flight;
            float pin=Freeze+(Heavy?1.25f:.75f);
            float held=Math.Min(Age,pin+(Age-ContactAge));
            return tick-held*(1-Ease((ContactAge-pin)/4.8f));
        }

        // A following attack replaces this pose at launch, two ticks before
        // its impact. Preserve the freeze, the whole leap and the peak shove.
        // Brake the slide earlier only for the two shortest live intervals.
        public readonly float RecoilEnd;
        public bool QuickReturn => Heavy && RecoilEnd<8.2f;
        static float RecoveryTime(Frame frame,Impact hit)
        {
            if(frame.Phase!=Phase.Fight || frame.Between || frame.Turn==null || frame.Now<hit.At)
                return 8.2f;
            int steps=frame.TargetAt-frame.PhaseTicks;
            if(steps<=0) return 8.2f;
            int gap=frame.Now-hit.At+steps;
            // Match.Tick skips the odd offsets of a 22-tick slowdown.
            // Counting those ticks keeps the deadline fixed between snapshots.
            int slow=frame.Now-frame.SlowAt;
            if((uint)slow<22) gap+=Math.Min((22-slow)/2,steps-(slow&1));
            return gap==10?6.2f:gap==11?7.2f:8.2f;
        }

        // Horizontal impulse, ballistic lift and heel contact run on
        // different curves. There is no sliding up the recoil on the way down.
        float KnockAt(float t)
        {
            float peak=Heavy?2.25f:1.65f;
            if(t<peak) {
                float v=1-t/peak;
                return 1-v*v*v;
            }
            return 1-Ease((t-peak)/(RecoilEnd-peak));
        }
        public float Knock => Damaging && Landed?KnockAt(Motion):0;
        public bool Braking => Damaging && Landed && !Finisher && Motion>=Footfall && Motion<RecoilEnd;
        public float BrakeLife => (Motion-Footfall)/(RecoilEnd-Footfall);
        public float Drag => Braking?KnockAt(Footfall)-Knock:0;
        public float Footfall => Heavy?4.85f:3.6f;
        public float RecoilLift {
            get {
                if(!Damaging || !Landed || Thrown || Lifted) return 0;
                float t=Math.Min(1,Motion/Footfall);
                return 4*t*(1-t);
            }
        }
        public float Settle {
            get {
                if(!Damaging || !Landed || Thrown || Lifted) return 0;
                if(Motion>=RecoilEnd) return 0;
                float t=Math.Max(0,Math.Min(1,(Motion-Footfall)/Math.Min(2.1f,RecoilEnd-Footfall)));
                return 4*t*(1-t);
            }
        }

        public float ContactPush => Damaging && Landed?1-Ease(Motion/1.35f):0;
        public float Shock => !Damaging || Age<0 ? 0 : 1-Ease(ContactAge/(Finisher?6:Heavy?5:3.5f));
        public float Power => Finisher?1.35f:!Damaging?.68f:
            Heavy?1+Math.Min(.15f,Math.Max(0,-Hit.Delta-4)*.018f):.56f+Math.Min(4,-Hit.Delta)*.057f;
        // A single push and a small reverse impulse instead of a continuous
        // vibration. The offset is evaluated from presentation time, never dt.
        public float Kick => Shock*(1-1.38f*Ease(ContactAge/1.32f)+.52f*Ease((ContactAge-1.32f)/1.58f));
        public float BarTrail => Damaging?MeterTrail(-1):0;
        public float HealingTrail => Hit!=null && Hit.Delta>0?MeterTrail(1):0;

        // A hit can spend prepaid aid or change the armband bonus at the
        // same time. Advance the bar by the net change on the public frame.
        public int MeterChange(Frame frame,bool enemy)
        {
            if(!Caption) return 0;
            return enemy?(Hit.To<0?Hit.Delta:0):TeamDelta(frame,Hit);
        }

        public float MeterTrail(int delta) => !Landed || delta==0?0:
            delta<0?1-Ease((Motion-1.5f)/6):1-Ease((Age-2)/6);
        public bool Receipt => Landed && Age<14 && Hit.Delta!=0;
        public bool Burst => Landed && Damaging && Heavy && (Finisher || Hit.Double || Hit.Order>=2 || Hit.Partner>=0);
        static float Ease(float t)
        {
            t=Math.Max(0,Math.Min(1,t));
            return t*t*(3-2*t);
        }

        internal static int TeamDelta(Frame frame,Impact hit)
        {
            int change=hit.Aid+(hit.To<0?0:hit.Delta);
            if(frame.Night?.OnDuty==true && frame.Turn.Level!=NightBand.Stroll &&
                !NightBand.Guards(frame.Turn.Level) && frame.Night.Band.Matches(hit))
                change+=frame.Night.Band.Change;
            return change;
        }

        static bool Hard(Impact h,int players,bool finish=false) =>
            h!=null && h.Delta<0 && (finish || h.Double || h.Order>=2 ||
            h.Cause==Technique.Duet || h.Cause==Technique.Echo || h.Cause==Technique.Bite ||
            -h.Delta>=(h.From<0?2*players:4));

        // A previous hand can be older than the live room's twelve retained
        // impacts. Read HP, charge and motion from the same journal position.
        internal HitBeat(TurnJournal journal,int index,int players,float age)
        {
            Hit=journal[index];
            Index=index;
            Start=index-Hit.Order;
            Age=ContactAge=age;
            Recap=true;
            Finisher=false;
            Prize=direct=-1;
            Heavy=Hard(Hit,players);
            RecoilEnd=Heavy?8.2f:6.9f;
            var hp=journal.Health(index);
            Team=age>=0?hp.TeamAfter:hp.TeamBefore;
            Enemy=age>=0?hp.FoeAfter:hp.FoeBefore;
            Charge=age>=0?journal.ChargeAfter(index):Hit.ChargeBefore;
        }

        public HitBeat(Frame frame,float now,float delay=0)
        {
            Team=frame.Team;
            Enemy=frame.Enemy;
            Charge=frame.Charge;
            bool final=frame.Phase==Phase.Replay;
            int last=frame.Hits.Count-1;
            Index=Start=last;
            if(final && last>=0)
                while(Start>0 && frame.Hits[Start-1].Root==frame.Latest.Root) Start--;
            // Show the live finishing blow before cutting back to the start of the last chain.
            Recap=final && (frame.Night==null || frame.Night.Boss) && last>=0 && now-frame.Since>=LiveFinish;
            if(Recap) {
                int count=last+1-Start;
                float play=(now-frame.Since-LiveFinish)*count/(Frame.ReplayTicks-LiveFinish);
                play=Math.Min(count-.0001f,play);
                int step=(int)play;
                Index=Start+step;
                Age=(play-step)*ReplaySpan-ReplayLead;
            } else {
                // Gathering stops the match clock. An instant second choice
                // must not put the previous hit over the new spinner, even if
                // its caption would have had two more ticks left to live.
                var turn=frame.Turn;
                bool next=turn!=null && frame.Phase==Phase.Fight &&
                    (turn.Picking || turn.Step==TurnStep.Spinning || turn.Step==TurnStep.Showing);
                Age=last<0 || (next && frame.Latest.At<turn.At)?999:now-frame.Latest.At-Flight;
            }
            Hit=Index<0?null:frame.Hits[Index];
            ContactAge=delay>0 && Age>=0 && !final && Hit!=null && Hit.Delta<0?Math.Max(0,Age-delay):Age;
            Finisher=final && last>=0 && Index==last && (frame.Enemy==0 || frame.Team==0);
            // The crane holds a specific enemy. A splash can win the toy
            // while the direct victim still gets the normal finishing throw.
            var n=frame.Night;
            // Clearing an objective sends the entire pack offscreen. Until
            // the contact lands it is still here, even on a winning heal.
            if(Finisher && Age<0 && n!=null && !n.Boss && Enemy==0) Enemy=n.Pack.Total;
            Prize=Finisher && Age>=0 && n!=null && n.Goal==StreetGoal.Claw && n.SignScore==4?
                n.PrizeAt(Hit.At):-1;
            direct=Prize<0?-1:n.Pack.Trail[Index].To;
            Heavy=Hard(Hit,frame.Count,Finisher);
            RecoilEnd=Heavy?RecoveryTime(frame,Hit):6.9f;
            // Keep both gauges and their numbers on the visible hit, including between chain links.
            for(int i=last;i>=0 && (i>Index || (i==Index && Age<0));i--) {
                var later=frame.Hits[i];
                Charge=later.ChargeBefore;
                if(later.To<0) Enemy-=later.Delta;
                Team-=TeamDelta(frame,later);
            }
        }
    }
}

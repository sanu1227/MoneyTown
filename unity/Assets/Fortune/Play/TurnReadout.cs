namespace Sillyeok
{
    // Combat queues the next move on the tick the previous one is sent.
    // Keep the rail and the crew on the same visible chain as the health bars.
    internal readonly struct TurnReadout
    {
        readonly TurnState turn;
        readonly int hiddenSeat,hiddenHits,hiddenTeam,hiddenFoe;
        public readonly int Position,Actor,Partner,Receiver;
        public readonly bool Preparing;
        public bool Active(int seat) => turn!=null && seat>=0 && (seat==Actor || seat==Partner);
        public bool Hit(int seat) => turn!=null && seat==Receiver;
        public int Owner => Position<0?-2:turn.Order[Position];
        public int Team(int seat) => turn.Team[seat+1]-(seat==hiddenSeat?hiddenTeam:0);
        public int Foe(int seat) => turn.Foe[seat+1]-(seat==hiddenSeat?hiddenFoe:0);
        public int Hits(int seat) => turn.Hits[seat+1]-(seat==hiddenSeat?hiddenHits:0);

        public void Totals(out int team,out int foe,out int hits)
        {
            team=turn.TeamChange;
            foe=turn.FoeChange;
            hits=0;
            for(int i=-1;i<turn.Picks.Length;i++) {
                team+=Team(i); foe+=Foe(i); hits+=Hits(i);
            }
        }

        // The match switches to Replay at launch. The live projectile
        // still owns the next two ticks, with the recipient kept secret.
        internal static TurnReadout Live(Frame frame,HitBeat beat)
        {
            if(frame.Turn==null) return default;
            if(frame.Phase==Phase.Fight || beat.Finisher && !beat.Recap && (!beat.Landed || beat.Caption))
                return new TurnReadout(frame,beat);
            return default;
        }

        internal TurnReadout(Frame frame,HitBeat beat)
        {
            turn=frame.Turn;
            hiddenSeat=-2;
            hiddenHits=hiddenTeam=hiddenFoe=0;
            Position=turn.Position;
            Actor=Partner=Receiver=-2;
            Preparing=false;
            if(Position<0) return;
            bool overtime=frame.Cause==Technique.Overtime;
            var h=beat.Hit;
            // A new draw has no contact of its own yet. An instant finish or
            // overtime does not spend a seat, nor does it post a seat score.
            if(h==null || h.At<turn.At || h.Cause==Technique.Overtime ||
                (!beat.Recap && beat.Landed && !beat.Caption)) {
                if(overtime) Position=-1;
                else if(turn.Step==TurnStep.Acting) {
                    Preparing=true;
                    Actor=frame.Actor;
                    Partner=frame.Partner;
                }
                return;
            }
            if(h.Root<frame.Roll && !overtime) Position--;
            if(Position<0) return;

            // During a replay only the final chain can be rewound. During
            // normal play at most one impact is still in flight.
            Actor=h.From;
            Partner=HitBeat.PartnerOf(frame,h);
            if(beat.Landed) Receiver=h.To;
            hiddenSeat=turn.Order[Position];
            for(int i=beat.VisibleCount;i<frame.Hits.Count;i++) {
                var pending=frame.Hits[i];
                hiddenHits++;
                hiddenTeam+=HitBeat.TeamDelta(frame,pending);
                if(pending.To<0) hiddenFoe+=pending.Delta;
            }
        }
    }
}

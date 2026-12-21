namespace Sillyeok
{
    // The rail keeps the shuffled owner's yellow tile. The portraits are
    // the actors of just this chain, in contact order, never the receivers.
    internal readonly struct TurnChain
    {
        public readonly int First,Count;
        public readonly bool HandedOff;
        public bool Shown => Count>=2 || HandedOff;

        // Identical consecutive actors share a badge. Distinct twins share
        // artwork but not a street slot, so their attacks stay separate.
        public int RunLength(Frame frame,int offset)
        {
            if((uint)offset>=Count) return 0;
            int i=First+offset,run=1;
            var a=frame.Hits[i];
            int mate=HitBeat.PartnerOf(frame,a);
            bool rival=a.From<0 && frame.Night!=null && !frame.Night.Boss;
            while(offset+run<Count) {
                var b=frame.Hits[i+run];
                if(a.From!=b.From || mate!=HitBeat.PartnerOf(frame,b) ||
                    rival && frame.Night.Pack.Trail[i].By!=frame.Night.Pack.Trail[i+run].By) break;
                run++;
            }
            return run;
        }

        internal TurnChain(Frame frame,HitBeat beat,TurnReadout line)
        {
            First=Count=0;
            HandedOff=false;
            var t=frame.Turn;
            // A special ticket needs its original label and any live counters.
            if(t==null || frame.Phase!=Phase.Fight || line.Position<0 ||
                t.Step!=TurnStep.Acting && t.Step!=TurnStep.Landing ||
                t.Kind!=Surprise.Normal || GoldTicket.Applies(t) || beat.Recap) return;

            int owner=line.Owner,seen=line.Hits(owner),start=beat.VisibleCount-seen;
            if(seen<1 || seen>4 || start<0) return;
            var root=frame.Hits[start];
            // A rejoin may lack the opening link. Do not infer a chain from
            // the previous action or show a future link in the two-tick flight.
            bool changed=false;
            for(int j=0;j<seen;j++) {
                var h=frame.Hits[start+j];
                if(h.Root!=root.Root || h.Order!=j || h.Cause==Technique.Overtime) return;
                if(h.From!=owner || HitBeat.PartnerOf(frame,h)>=0) changed=true;
            }
            First=start;
            Count=seen;
            HandedOff=changed;
        }
    }
}

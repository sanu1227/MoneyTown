using System;

namespace Sillyeok
{
    // A hand may depend on an earlier attacker. Read only the contacts
    // already public to every seat, never the simulator's next target.
    internal readonly struct HandHistory
    {
        readonly Impact first,second,third;
        internal readonly int Known,Missing;
        internal Impact At(int index) => index==0?first:index==1?second:index==2?third:null;

        // Use the resolved draw, including the skill a recipe replaces.
        internal static int Depth(int code)
        {
            switch(code) {
                case 68: return 3;
                case 232: return 2;
                case 57: case 59: case 187:
                case NightRecipe.Start+12: case NightRecipe.Start+13:
                case NightRecipe.Start+40: case NightRecipe.Start+41: return 1;
                default: return 0;
            }
        }

        internal HandHistory(Frame frame,int seat,int depth,HandRecall recall=null)
        {
            first=second=third=null;
            Known=Missing=0;
            if(depth<=0 || !frame.Picking || frame.Night==null || (uint)seat>=frame.Count) return;
            // A rejoin can retain the damage count after the corresponding
            // contacts have rolled out of the twelve-entry public window.
            int wanted=Math.Min(frame.Night.On(seat).Hits,Math.Min(depth,3));
            for(int i=frame.Hits.Count-1;Known<wanted;i--) {
                Impact hit;
                if(i>=0) {
                    hit=frame.Hits[i];
                    if(hit.To!=seat || hit.Delta>=0) continue;
                } else {
                    hit=recall?.At(frame,seat,Known);
                    if(hit==null) break;
                }
                if(Known==0) first=hit;
                else if(Known==1) second=hit;
                else third=hit;
                Known++;
            }
            Missing=wanted-Known;
        }
    }

    // The relay has a twelve-contact window for the whole room. Retain
    // at most three injuries per person across turns, within one fight.
    internal sealed class HandRecall
    {
        readonly Impact[] hits=new Impact[4*3];
        readonly int[] counts=new int[4];
        int round=-1,observedAt=-1;

        internal void Reset()
        {
            if(round<0) return;
            round=observedAt=-1;
            Array.Clear(hits,0,hits.Length);
            Array.Clear(counts,0,counts.Length);
        }

        internal void Observe(Frame frame)
        {
            if(frame.Night==null || frame.Turn==null || frame.Phase!=Phase.Fight) { Reset(); return; }
            if(round!=frame.RoundKey || frame.Now<observedAt) Reset();
            round=frame.RoundKey;
            observedAt=frame.Now;
            for(int seat=0;seat<frame.Count;seat++) {
                int total=frame.Night.On(seat).Hits;
                if(counts[seat]==total) continue;
                // Shift by the number actually taken, including contacts
                // we never saw during a gap. Leave their places empty.
                int added=total<counts[seat]?3:Math.Min(3,total-counts[seat]);
                counts[seat]=total;
                int start=3*seat;
                for(int i=2;i>=0;i--) hits[start+i]=i<added?null:hits[start+i-added];
                for(int i=frame.Hits.Count-1,j=0;i>=0 && j<added && j<total;i--) {
                    var hit=frame.Hits[i];
                    if(hit.To==seat && hit.Delta<0) hits[start+j++]=hit;
                }
            }
        }

        internal Impact At(Frame frame,int seat,int index) =>
            round==frame.RoundKey && observedAt<=frame.Now && counts[seat]==frame.Night.On(seat).Hits &&
            (uint)index<3?hits[3*seat+index]:null;
    }
}

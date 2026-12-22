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

        internal HandHistory(Frame frame,int seat,int depth)
        {
            first=second=third=null;
            Known=Missing=0;
            if(depth<=0 || !frame.Picking || frame.Night==null || (uint)seat>=frame.Count) return;
            // A rejoin can retain the damage count after the corresponding
            // contacts have rolled out of the twelve-entry public window.
            int wanted=Math.Min(frame.Night.On(seat).Hits,Math.Min(depth,3));
            for(int i=frame.Hits.Count-1;i>=0 && Known<wanted;i--) {
                var hit=frame.Hits[i];
                if(hit.To!=seat || hit.Delta>=0) continue;
                if(Known==0) first=hit;
                else if(Known==1) second=hit;
                else third=hit;
                Known++;
            }
            Missing=wanted-Known;
        }
    }
}

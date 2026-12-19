using System.Collections.Generic;

namespace Sillyeok
{
    // Read only public impacts. Bits 0..3 refer to the order in this chain,
    // even if the live history still contains the previous player's action.
    internal static class ChainNotes
    {
        public static int Sources(IReadOnlyList<Impact> hits,int index)
        {
            var h=hits[index];
            if(h.Order<=0 || index<h.Order || hits[index-h.Order].Root!=h.Root) return 0;
            if(h.Cue!=SealCue.None || Technique.IsExtra(h.Cause)) return 1;
            if(!Technique.IsSeal(h.Cause)) return 0;
            var last=hits[index-1];
            int sources=Reacts(h,last)?1<<last.Order:0;
            // Both beats can activate the same seal, even when that seal is
            // drawn only once. A turn at full health cannot activate a heal.
            if(h.Order>=2 && Technique.IsExtra(last.Cause)) {
                var first=hits[index-2];
                if(Reacts(h,first)) sources|=1<<first.Order;
            }
            return sources;
        }

        static bool Reacts(Impact seal,Impact hit)
        {
            int seat=seal.From;
            switch(seal.Cause) {
                case 0: case 1: return hit.To==seat && hit.Delta<0;
                case 2: case 3: return hit.To==seat && hit.Delta>0;
                case 4: return hit.From==seat && hit.To<0 && hit.Delta>0;
                case 5: return hit.From==seat && hit.To>=0 && hit.To!=seat && hit.Delta<0;
                default: return false;
            }
        }

        // During flight the actor and trigger are public, the destination and
        // amount are not. Don't read h.To or h.Delta to describe the cause.
        public static string Explain(Impact h,int sources)
        {
            if(sources==0) return null;
            string number=sources==1?"1타":sources==2?"2타":sources==4?"3타":"1·2타";
            string trigger;
            if(h.Cue==SealCue.Guest) trigger=" 첫 손님";
            else if(h.Cue==SealCue.Twin) trigger=" 쌍도장";
            else switch(h.Cause) {
                case 0: case 1: trigger="에 맞아서"; break;
                case 2: case 3: trigger="로 회복해서"; break;
                case 4: trigger="로 상대를 살려서"; break;
                case 5: trigger="로 친구를 때려서"; break;
                case Technique.Echo: return "1타  ›  더블 비트 · 2타";
                case Technique.Bloom: trigger=" 사탕 뺏기"; break;
                case Technique.Pouch: trigger=" 합동기"; break;
                case Technique.Payback: trigger=h.From<0?" 상대 회복":" 친구 오발"; break;
                default: return null;
            }
            return number+trigger+"  ›  "+Technique.Name(h.Cause);
        }
    }
}

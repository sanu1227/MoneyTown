using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        void Announce()
        {
            var s=game;
            string label=Technique.Name(s.Cause),detail;
            switch(s.Cause) {
                case Technique.Coin: detail="앞면은 우리, 뒷면은 엽전통!"; break;
                case Technique.Drum: detail="두 번째는 누가 맞을까?"; break;
                case Technique.Bite: detail="꽃값은 누가 낼까?"; break;
                case Technique.Duet: detail=Pair(s.Actor,s.Partner); break;
                case Technique.Opener: detail=s.Healing?"첫 회복이 세 배!":"첫 타가 세 배!"; break;
                case Technique.Overtime: detail="한쪽이 쓰러진다!"; break;
                default:
                    label=s.Double?"곱빼기 복권  ×2":NameOf(s.Actor)+"의 한 수";
                    detail=s.Double?(s.Healing?"이번엔 누굴 살릴까?":"누가 두 배로 맞을까?"):"결과는 잠시 후!";
                    break;
            }
            Broadcast(label,detail,true);
        }

        void ChargeMeter(HitBeat beat)
        {
            int n=game.Capacity;
            bool full=beat.Charge==n;
            string label=full?(game.Partner>=0?"합동 발동!":"합동 준비!"):chargeText.Show("합동기",beat.Charge,n,"  ");
            ui.Words(label,581,861,141,36,19,full?Sun:White);
            float w=332f/n;
            for(int i=0;i<n;i++) {
                float x=725+i*w;
                ui.Box(x,871,w-5,15,0x444569,6);
                if(i>=beat.Charge) continue;
                bool added=beat.Landed && i>=beat.Hit.ChargeBefore;
                float pop=feedback>0 && added?Hop(beat.Age/6):0;
                ui.Box(x,871-3*pop,w-5,15+6*pop,full?Sun:Aqua,6);
                ui.Box(x+5,872-3*pop,w-13,4,Milk,2,.6f);
            }
        }

        // Do not show the destination of an in-flight link, including on a freshly joined client.
        int VisibleChainEnd(HitBeat beat,float tick)
        {
            if(ShowingHistory || beat.Recap) return -1;
            int last=beat.Index-(beat.Landed?0:1);
            if(last<0) return -1;
            var h=game.Hits[last];
            bool building=game.Streak>0 && h.Root==game.Roll && game.Phase==Phase.Fight;
            return (building || h.Order>0) && tick-h.At<39 ? last:-1;
        }

        void ChainStrip(int last)
        {
            var hits=game.Hits;
            int start=last;
            while(start>0 && hits[start-1].Root==hits[last].Root) start--;
            var origin=hits[start];
            int count=last-start+1;
            string lead=origin.Partner>=0?Pair(origin.From,origin.Partner):NameOf(origin.From);
            float header=origin.Partner>=0?185:124;
            float cell=Mathf.Min(157,(684-header)/count);
            float x=800-(header+count*cell)*.5f;
            ui.Box(x-4,94,header+cell*count+8,43,Ink,11,.97f);
            ui.Box(x,97,header,36,Sun,8);
            ui.Words(lead,x+8,95,header-16,37,21,Ink);
            for(int i=start;i<=last;i++) {
                var h=hits[i];
                float left=x+header+(i-start)*cell;
                int tone=h.Delta<0?(h.To<0?Sun:0xff9380):0xa9ff86;
                ui.Words("›",left-3,93,25,39,26,Slate);
                ui.Words(NameOf(h.To)+" "+Roster.Change(h),left+17,95,cell-22,37,21,tone);
            }
        }
    }
}

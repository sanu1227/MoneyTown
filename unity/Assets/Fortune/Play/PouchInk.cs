using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        void DrawCapsule(Vector2 center,float scale,float turn=0)
        {
            ui.Prop(ParkProp.Capsule,center,79*scale,79*scale,turn);
        }

        void TossToken(Vector2 coin,float phase,float fade)
        {
            float w=9+10*Mathf.Abs(Mathf.Cos(phase));
            ui.Prop(ParkProp.Token,coin,w+6,26,7,fade);
        }

        void OpenCapsule(HitBeat beat,Vector2 point)
        {
            if(feedback==0 || beat.Motion>9) return;
            float t=Mathf.Clamp01(beat.Motion/9),fade=1-Smooth(t);
            // Both halves leave the contact point with opposite angular momentum.
            for(int sign=-1;sign<=1;sign+=2) {
                var half=point+new Vector2(sign*(27+87*t),124*t*t-(sign<0?154:69)*t);
                ui.Prop(sign<0?ParkProp.Lid:ParkProp.Cup,half,67,67,sign*(27+195*t),fade);
            }
            int count=feedback==1?3:6;
            for(int i=0;i<count;i++) {
                float a=i*(Mathf.PI*2/count)+.31f;
                float spread=45+(72+17*(i%3))*(1-(1-t)*(1-t));
                var coin=point+new Vector2(Mathf.Sin(a),Mathf.Cos(a)*.66f)*spread;
                coin.y+=95*t*t-72*t;
                TossToken(coin,a+t*7,fade);
            }
        }
    }
}

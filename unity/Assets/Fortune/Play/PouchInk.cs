using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        // A silk pocket tied in red, with a brass coin and two blue tassels.
        void DrawPouch(Vector2 center,float scale)
        {
            Vector2 Pt(float x,float y) => center+new Vector2(x,y)*scale;
            void Silk(float x,float y,float w,float h,int tint,float line=0) =>
                ui.Oval(center.x+x*scale,center.y+y*scale,w*scale,h*scale,tint,line*scale);
            for(int side=-1;side<=1;side+=2) {
                var end=Pt(side*27,19);
                ui.Stroke(Pt(0,-12),Pt(side*40,-23),end,9*scale,Ink);
                ui.Stroke(Pt(0,-12),Pt(side*40,-23),end,4*scale,Sun);
                Silk(side*28,23,14,24,Ink);
                Silk(side*28,23,9,19,0x1384ed);
                Silk(side*28,16,10,7,Sun);
                Silk(side*11,-22,27,24,Ink);
                Silk(side*11,-22,20,17,Chili);
            }
            Silk(0,-25,19,24,Ink);
            Silk(0,-24,11,17,0xff7780);
            Silk(0,7,57,52,Ink);
            Silk(0,7,49,45,0xa41442);
            Silk(-1,4,47,40,Chili);
            Silk(0,-14,42,11,Ink);
            Silk(0,-14,36,6,Sun);
            Silk(0,7,35,35,Ink);
            Silk(0,6,30,30,Sun);
            ui.Words("복",center.x-17*scale,center.y-12*scale,34*scale,34*scale,Mathf.RoundToInt(22*scale),Ink);
        }

        void TossCoin(Vector2 coin,float phase,float fade)
        {
            float w=9+10*Mathf.Abs(Mathf.Cos(phase));
            ui.Oval(coin.x,coin.y,w+6,26,Ink,0,fade);
            ui.Oval(coin.x,coin.y,w,20,Sun,0,fade);
            ui.Box(coin.x-w*.16f,coin.y-3,w*.32f,6,Ink,0,fade);
        }

        void ScatterCoins(HitBeat beat,Vector2 point)
        {
            if(feedback==0 || beat.Motion>9) return;
            float t=Mathf.Clamp01(beat.Motion/9),fade=1-Smooth(t);
            int count=feedback==1?4:9;
            for(int i=0;i<count;i++) {
                float a=i*(Mathf.PI*2/count)+.31f;
                float spread=45+(72+17*(i%3))*(1-(1-t)*(1-t));
                var coin=point+new Vector2(Mathf.Sin(a),Mathf.Cos(a)*.66f)*spread;
                coin.y+=95*t*t-72*t;
                TossCoin(coin,a+t*7,fade);
            }
        }
    }
}

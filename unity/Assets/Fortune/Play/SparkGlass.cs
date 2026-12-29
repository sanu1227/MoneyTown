using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    internal readonly partial struct SparkInk
    {
        // UV bands at 4, 8 and 12 select the lens, diffraction and bokeh
        // brushes. Ordinary vertex ink uses (0,0) and works without a shader.
        void Light(Vector2 p,Vector2 u,float width,float height,int rgb,float alpha,int brush=1)
        {
            if(!neon || alpha<.008f || width<.5f || height<.5f) return;
            if(pad.x>0) {
                float edge=Mathf.Max(Mathf.Abs(p.x-label.x)-pad.x,Mathf.Abs(p.y-label.y)-pad.y);
                alpha*=Ease((edge+7)/37);
                if(alpha<.008f) return;
            }
            var x=width*u;
            var y=height*Across(u);
            int i=mesh.currentVertCount;
            int k=brush*4;
            Point(p-x-y,rgb,alpha,new Vector2(k-1,-1));
            Point(p-x+y,rgb,alpha,new Vector2(k-1,1));
            Point(p+x-y,rgb,alpha,new Vector2(k+1,-1));
            Point(p+x+y,rgb,alpha,new Vector2(k+1,1));
            Link(i);
        }

        // A shallow second plane catches stray sparks between the cast and
        // the printed amount. The sharp impact star is still on top of it.
        internal void Glass(Vector2 p,Vector2 u,SparkColors hue,float age,float motion,
            float size,bool heavy,bool finish,bool heal)
        {
            if(!neon) return;
            float t=age/(finish?13.4f:heavy?11.5f:9.4f);
            if(t>=1) return;
            // The flash peaks immediately. Unlike the body it must decay
            // through the hold, so the victim's expression comes back.
            float flare=(1-Ease(motion/(heavy?3.6f:2.9f)))*(.36f+.47f*(1-Ease(age/1.65f)));
            if(!heal) flare*=.55f+.32f*(1-Ease(age/.91f));
            float lift=Out(t);
            float drift=1-Ease((t-.43f)/.57f);
            float r=size*(heavy?106:74)*(heal?.82f:1);
            if(flare>0) {
                var sweep=Unit(-.061f);
                var spark=p-u*(r*(heal?.12f:.23f));
                Light(spark,sweep,r*1.92f,r*1.11f,hue.Fire,flare*.55f);
                Light(spark,sweep,r*3.36f,r*.17f,hue.Core,flare*.76f);
                Light(spark,sweep,r*1.44f,r*.87f,hue.Core,flare*.66f,2);
                Light(spark,Turn(u,.72f),r*1.26f,r*.06f,White,flare*.6f);
            }
            int n=finish?84:heavy?43:23;
            for(int i=0;i<n;i++) {
                // Even distribution by golden angle, varied launch speeds,
                // gravity, and a focus pull over the same absolute interval.
                float energy=.43f+i*47%31*.032f;
                float fraction=(i*17%23)/22f;
                float phase=2.3999632f*i;
                var d=Turn(u,phase);
                if(heal) d.y=-Mathf.Abs(d.y);
                var velocity=d+u*(heal?0:.22f);
                float start=finish?123:72;
                float reach=energy*lift*(finish?518:heavy?332:223);
                float y=heal?-181*t:(finish?226:127)*t*t-79*t;
                var at=p+velocity*(start+reach)+Vector2.up*y;
                float intensity=(.48f+.52f*fraction)*drift;
                int tint=i%3==0?0xffab30:i%2==0?hue.Core:hue.Fire;
                float w=(1.6f+fraction*4.8f)*size;
                if(i%9==0) {
                    float bokeh=(5+w*2.47f)*(.77f+lift*.52f);
                    Light(at,d,bokeh,bokeh,tint,intensity*.61f,3);
                    Light(at,d,bokeh*2.5f,bokeh*2.5f,tint,intensity*.41f);
                } else {
                    var head=(velocity+Vector2.up*(t-.27f)*.48f).normalized;
                    float streak=(1.36f+6.7f*(1-lift))*w;
                    Light(at,head,streak,w*1.44f,tint,intensity);
                    Light(at,head,streak*.55f,w*.62f,White,intensity);
                    if(i%5==0) Light(at,Unit(.31f),6*w,5*w,tint,intensity*.93f,2);
                }
            }
        }
    }
}

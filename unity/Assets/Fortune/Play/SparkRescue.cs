using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    internal readonly partial struct SparkInk
    {
        // Candy rises in a pair of curved fountains. The established plus
        // on the recipient remains in front of this drawing.
        void Refill(Vector2 ground,Vector2 origin,float size,SparkColors hue,float age)
        {
            float t=age/12.4f;
            if(t>=1) return;
            float a=1-Ease((t-.47f)/.53f);
            float open=Out(t*1.57f);
            float h=Mathf.Clamp(ground.y-origin.y,105,219);
            float radius=(103+69*open)*size;
            var center=ground-Vector2.up*(h*.73f);
            Flare(center,radius*1.82f,h*1.86f,Night,a*.72f);
            Flare(center,radius*1.52f,h*1.66f,hue.Fire,a*.9f);
            Flare(ground,2.06f*radius,.56f*radius,hue.Core,a*.87f);
            Arc(ground,Vector2.right,radius,radius*.23f,0,Tau,14,hue.Edge,a,36,false);
            Arc(ground,Vector2.right,radius,radius*.23f,0,Tau,7,hue.Core,a,36,false);

            for(int i=-1;i<=1;i+=2) {
                var c=ground-Vector2.up*(h*.56f+83*open);
                float x=radius*.95f,y=h*.58f+94*open;
                NeonArc(c,Vector2.right,x,y,i>0?1.47f:1.67f,-i*(1.91f+.64f*open),
                    18-8*t,hue,a,22);
                Arc(c,Vector2.right,x*1.17f,y,i>0?1.22f:1.92f,-i*1.64f,6,White,a,16);
                for(int j=0;j<5;j++) {
                    float v=(j*.2f+t*.76f)%1;
                    float lift=(105+h)*v;
                    float bright=Mathf.Min(1,6*Mathf.Min(v,1-v))*a;
                    var at=ground+new Vector2((.59f+.14f*(j%3)+v*.37f)*radius*i,-lift);
                    float r=size*(j%2==0?21:11)*(1-.48f*v);
                    Beam(at,at+Vector2.up*(r*2.8f),r*.28f,r*.44f,hue.Core,hue.Fire,.72f*bright,0);
                    if(j%2==0) Heart(at,r,hue,bright);
                    else Shine(at,r*1.77f,.2f,hue.Core,bright);
                }
            }
            Flare(origin,124,107,White,a*.86f);
        }

        void Heart(Vector2 p,float r,SparkColors hue,float a)
        {
            Flare(p,r*2.4f,r*2.4f,hue.Core,a*.83f,10);
            for(int j=0;j<2;j++) {
                float s=r*(j==0?1.03f:.8f);
                int tint=j==0?Night:hue.Fire;
                var top=p-Vector2.up*(s*.32f);
                var point=p+Vector2.up*(s*1.04f);
                for(int i=-1;i<=1;i+=2) {
                    var v=new Vector2(s*i,0);
                    var side=p+v-Vector2.up*(s*.19f);
                    var a1=p+v*.58f-Vector2.up*(s*.89f);
                    Panel(top,a1,side,point,tint,a);
                    Panel(a1,p+v*.89f-Vector2.up*(s*.7f),side,top,tint,a);
                }
            }
            Blade(p+new Vector2(-.69f,-.27f)*r,p+new Vector2(-.27f,-.63f)*r,
                r*.16f,.49f,White,White,White,a);
        }

        void Shield(Vector2 p,Vector2 u,float size,float motion)
        {
            float t=motion/7.4f;
            if(t>=1) return;
            float a=1-Ease((t-.32f)/.68f);
            float r=(83+52*Out(t))*size;
            var hue=new SparkColors(0x1254cf,0x258eff,0x62fcff);
            Flare(p,1.97f*r,1.97f*r,hue.Fire,a*.69f);
            var c=p+u*(r*.47f);
            NeonArc(c,u,r*.61f,r*1.32f,1.65f,3,17,hue,a,24);
            for(int i=-3;i<=3;i++) {
                var d=Turn(-u,i*.39f);
                var at=p+d*(.58f+.68f*Out(t))*r;
                float s=(.22f-.14f*t)*r;
                Arc(at,d,s,s,0,Tau,6,hue.Fire,a,6,false);
                Arc(at,d,s,s,0,Tau,3,White,a,6,false);
                if(i%2==0) Shine(at,d.y*d.y*11+15,.43f,hue.Core,a);
            }
        }
    }
}

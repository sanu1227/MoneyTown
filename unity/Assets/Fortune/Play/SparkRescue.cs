using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    internal readonly partial struct SparkInk
    {
        // Candy rises in a pair of curved fountains. The established plus
        // on the recipient remains in front of this drawing.
        void Refill(Vector2 ground,Vector2 origin,float size,SparkColors hue,float age,bool rival)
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
            if(rival) {
                SugarSpin(center,ground,radius,t,hue,a);
                Flare(origin,124,107,White,a*.86f);
                return;
            }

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
                    float r=size*(j%2==0?29:11)*(1-.38f*v);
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

        // Two strips of spun sugar coiling around a peppermint. A wrapper
        // follows the coin tilt, while the stripes keep turning inside it.
        void Peppermint(Vector2 p,float r,float side,float t,SparkColors hue,float a)
        {
            var d=Unit(side*(.27f-.74f*t));
            var n=Across(d);
            for(int i=-1;i<=1;i+=2) {
                var knot=p+d*r*(.8f*i);
                var rim=p+d*r*(1.63f*i);
                Beam(knot,rim,r*.17f,r*.72f,Night,Night,a,a);
                Beam(knot,rim-d*r*(.12f*i),r*.09f,r*.54f,hue.Core,hue.Fire,a,a);
                for(int j=-1;j<=1;j+=2)
                    Beam(knot,rim+n*(j*r*.34f)-d*(i*r*.11f),1,3,White,hue.Core,a,a);
            }
            Disc(p,d,r*1.06f,r*1.06f,Night,a);
            Disc(p,d,r*.94f,r*.94f,0xfff1d2,a);
            for(int i=0;i<6;i++) {
                var axis=Unit(i*Tau/6+side*t*3.89f);
                for(int j=0;j<6;j++) {
                    float f=j/6f,next=(j+1)/6f;
                    var v=Turn(axis,f*1.1f);
                    var w=Turn(axis,next*1.1f);
                    Panel(p+v*r*f*.93f,p+w*r*next*.93f,p+Turn(w,.49f)*r*next*.93f,
                        p+Turn(v,.49f)*r*f*.93f,hue.Fire,a);
                }
            }
            Arc(p,d,r*.9f,r*.9f,.35f,2.67f,r*.14f,hue.Edge,a*.71f,14);
            Arc(p,d,r*.74f,r*.74f,3.32f,1.78f,r*.13f,White,a,12);
            Shine(p-d*r*.54f-n*r*.61f,r*.49f,.37f,hue.Core,a);
        }

        void SugarSpin(Vector2 center,Vector2 floor,float r,float t,SparkColors hue,float a)
        {
            float open=Out(t*1.54f);
            for(int i=-1;i<=1;i+=2) {
                var d=new Vector2(i,0);
                var from=floor-d*r*.37f;
                var at=center+d*(r*(1.15f+.14f*open))-Vector2.up*(r*(.16f+.38f*open));
                float s=r*(.37f-.16f*t)*(1+.12f*Mathf.Sin(t*12+i));
                at=Accent(at,s*1.35f,i);
                var bend=center+d*r*1.67f+Vector2.up*r*.79f;
                Ribbon(from,bend,at,r*(.31f-.16f*t),hue,a,t);
                Ribbon(floor,bend+d*r*.46f,at,r*.099f,hue,a,t*.74f);
                Light(at,d,s*2.96f,s*2.21f,hue.Fire,.81f*a);
                Peppermint(at,s,i,t,hue,a);
                Heart(at-d*r*.44f-Vector2.up*r*(.38f+.21f*t),s*.51f,hue,a);
            }
        }

        void Shield(Vector2 p,Vector2 u,float size,float motion)
        {
            // A curved bank of hexagons catches the incoming line. The
            // two outgoing glints peel off it only after a complete block.
            float t=motion/7.4f;
            if(t>=1) return;
            float a=1-Ease((t-.32f)/.68f);
            float open=Out(t);
            float r=(94+52*open)*size;
            var hue=SparkColors.Guard;
            Flare(p,1.97f*r,1.97f*r,hue.Fire,a*.69f);
            var c=p+u*(r*.37f);
            NeonArc(c,u,r*.77f,r*1.43f,1.68f,2.92f,19,hue,a,24);
            for(int i=-3;i<=3;i++) {
                var d=Turn(-u,i*(.28f+.12f*open));
                var at=c+d*(1.02f+.51f*open)*r;
                float s=(.225f-.083f*t)*r;
                for(int k=0;k<6;k++) {
                    var left=Turn(d,Tau*(k+.5f)/6);
                    var right=Turn(d,Tau*(k+1.5f)/6);
                    Beam(at,at+(left+right)*(.43f*s),0,s*.5f,hue.Edge,hue.Fire,.35f*a,.79f*a);
                }
                Arc(at,d,s,s,Tau/12,Tau,8,hue.Fire,a,6,false);
                Arc(at,d,s,s,Tau/12,Tau,4,White,a,6,false);
                if(i%2==0) Shine(at,d.y*d.y*11+15,.43f,hue.Core,a);
            }
            for(int i=-1;i<=1;i+=2) {
                var edge=Turn(-u,i*.92f);
                var tip=p+edge*r*(1.02f+open*1.06f);
                var bend=p-u*r*(.92f+open*.71f);
                Ribbon(p,bend,tip,r*(.24f-.17f*t),hue,a,.47f+.46f*open);
                Light(tip,edge,77,51,hue.Core,.86f*a);
                Dart(tip-edge*r*.53f,tip+edge*r*.44f,r*.091f,hue,a);
            }
        }
    }
}

using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    internal readonly partial struct SparkInk
    {
        // Tool space is relative to the drawn cel. A change of facing or
        // height moves both endpoints. The wrist stops on contact while
        // the flying pieces retain their velocity through the hold.
        internal void HandArc(Vector2 body,Vector2 tip,int hero,float size,float side,
            float motion,float age,bool follow)
        {
            float on=Ease((motion+.9f)/.85f);
            float a=on*(1-Ease((motion-1.7f)/2.4f));
            if(a<.01f) return;
            var hue=SparkColors.For(hero);
            var x=Vector2.right*side;
            var y=Vector2.up;
            float u=Out((motion+.9f)/4.55f);
            float speed=Out((age+.85f)/5.4f);
            var start=body-size*x*(.43f-.58f*u);
            float w=.25f*size*a;
            Flare(tip,.47f*size,.47f*size,hue.Fire,.61f*a,14);
            switch(hero) {
                case 0:
                    // The hammer leaves a thick crescent over the cap. On the
                    // downstroke the second edge catches up with the head.
                    start-=y*size*(.52f+.32f*u);
                    var crown=body+size*(x*(follow?1.13f:.68f)-y*(follow?.98f:1.28f));
                    Ribbon(start,crown,tip,w*1.22f,hue,a,.27f+.66f*speed);
                    Ribbon(start+x*size*.14f,crown-y*size*.14f,tip,w*.37f,hue,a,.54f+.4f*u);
                    for(int i=0;i<3;i++) {
                        var tail=tip-size*(x*(.53f-i*.13f)+y*(.28f+.15f*i))*(1-speed);
                        Dart(tail,tip+(x-y)*size*.09f,w*(.14f-.02f*i),hue,a*(1-speed));
                    }
                    break;
                case 1:
                    // Two tilted hoops on the tambourine, with free jingles
                    // rising off the rim. The second wave leaves a beat later.
                    for(int ring=0;ring<2;ring++) {
                        float v=Out((age+.65f-ring*.73f)/4.15f);
                        float r=size*(.17f+.44f*v);
                        var axis=Turn(x,side*(.29f-.9f*u));
                        var p=tip+x*(.24f*v*size);
                        NeonArc(p,axis,r*.57f,r,side*(speed*2+ring*2.5f),
                            side*4.9f,w*.19f,hue,a*(1-.44f*v),18);
                        for(int j=0;j<3;j++) {
                            var d=Unit(2.0944f*j+side*(speed*2+ring*2.5f));
                            Shine(p+axis*(d.x*r*.57f)+Across(axis)*(d.y*r),w*.38f,d.y,hue.Core,a);
                        }
                    }
                    break;
                case 2:
                    // Individual kernels grow as they approach the lens.
                    Ribbon(start-y*.38f*size,body-y*size*.89f,tip,w*.9f,hue,a,.23f+.71f*speed);
                    for(int i=0;i<8;i++) {
                        float t=Mathf.Clamp01((age+.63f-i*.119f)/5.2f);
                        float z=1/(1-t*.47f);
                        float lift=(1.1f+i%4*.19f)*t-1.66f*t*t;
                        float distance=(.48f+.087f*(i*5%7))*t;
                        var p=tip+size*z*(x*distance-y*lift);
                        float r=(.026f+i%3*.011f)*size*z;
                        var d=Turn(x,(i-3)*.87f+side*4*t);
                        float fade=a*(1-Ease((t-.6f)/.4f));
                        Blade(p-d*r,p+d*r,r,.47f,hue.Edge,hue.Core,White,fade);
                        Shine(p+d*r*.24f,r*.94f,t*3,White,fade);
                    }
                    break;
                default:
                    // A heel cut skims the deck on the way back. Split its
                    // wake into the short black and purple bars of the sole.
                    var low=body+y*size*(follow?.56f:.95f);
                    Ribbon(start+y*.31f*size,low+x*size*.52f,tip,w*1.5f,hue,a,.38f+.54f*u);
                    for(int i=0;i<6;i++) {
                        float t=i*.12f+.18f*u;
                        var toe=Vector2.LerpUnclamped(tip,low,t);
                        Dart(toe-x*size*(.18f+.42f*(1-t)),toe,w*.14f,hue,a*(1-t));
                    }
                    break;
            }
            Shine(tip,w*1.38f,side*(.32f+speed*1.06f),hue.Core,a);
        }
    }
}

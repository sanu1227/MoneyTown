using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    internal readonly partial struct SparkInk
    {
        // MaterialInk owns the close, solid pieces. This wider layer carries
        // their motion out into the light, behind every participant.
        void ScatterLight(MaterialHit material,Vector2 p,Vector2 u,float r,float t,SparkColors hue,float a)
        {
            float width=1-.59f*t;
            switch(material) {
                case MaterialHit.Felt:
                    // Little puffs of stuffing. The loose fibres drift slowly.
                    for(int i=0;i<8;i++) {
                        var v=Turn(u,i*Tau/8+t*.29f);
                        var c=p+v*(r*(1.05f+.069f*(i%4)))-Vector2.up*t*39;
                        float size=(17+4*(i%3))*width;
                        Light(c,v,size*3,size*3,hue.Fire,a);
                        Arc(c,v,size,size*.73f,t*1.2f,5.33f,size*.46f,hue.Core,a,12);
                        Arc(c,v,size,size*.73f,t*1.2f,3.14f,size*.23f,White,a,8);
                    }
                    break;
                case MaterialHit.Steel:
                    // Hot grinding sparks form a fan along the push.
                    for(int i=0;i<29;i++) {
                        var v=Turn(u,i*2.4f);
                        var d=(v+.54f*u).normalized;
                        float reach=r*(.99f+.073f*(i*7%10));
                        var end=p+d*reach+Vector2.up*(t*t*91);
                        float size=width*(3.2f+3*(i%4));
                        Light(end,d,size*7,size*3,hue.Fire,.9f*a);
                        Blade(end-d*size*9,end+d*size,size*.64f,.84f,hue.Edge,hue.Fire,White,a);
                        if(i%5==0) Shine(end,22*width,.32f,hue.Fire,a);
                    }
                    break;
                case MaterialHit.Water:
                    // The wave rolls sideways as the droplets fall.
                    for(int i=0;i<14;i++) {
                        var v=Turn(u,Tau*i/14);
                        float reach=r*(1+.072f*(i*7%5));
                        float size=width*(11+4*(i%3));
                        var d=(v+Vector2.up*t).normalized;
                        var c=p+v*reach+Vector2.up*(164*t*t-68*t);
                        Light(c,d,size*3.8f,size*2.96f,hue.Fire,a);
                        Disc(c,d,size*1.26f,size*.77f,hue.Edge,.83f*a);
                        Disc(c,d,size*1.18f,size*.57f,hue.Fire,.82f*a);
                        Arc(c,d,size,size*.51f,-1.71f,2.04f,5*width,White,a,9);
                    }
                    break;
                case MaterialHit.Ice:
                    // Six facets; each branches once. The glass has two
                    // different faces, lit along the spine, dark on the back.
                    for(int i=0;i<6;i++) {
                        var d=Turn(u,Tau*i/6+.11f);
                        var tip=p+d*r*(1.46f+.17f*(i%2));
                        var basePoint=p+d*(r*.72f);
                        var ridge=Vector2.LerpUnclamped(basePoint,tip,.46f);
                        float w=27*width;
                        Blade(basePoint,tip,w+4,.4f,Night,Night,Night,a);
                        Blade(basePoint,tip,w,.4f,hue.Edge,hue.Fire,hue.Core,a);
                        Blade(basePoint,tip,w*.38f,.46f,hue.Fire,White,hue.Fire,a);
                        Blade(ridge,ridge+Turn(d,.76f)*r*.31f,w*.42f,.49f,hue.Edge,hue.Fire,White,a);
                        Shine(tip,w*.96f,.3f,hue.Fire,a);
                    }
                    break;
                case MaterialHit.Electric:
                    for(int i=0;i<4;i++) {
                        var d=Turn(u,Tau*(i+.14f)/4);
                        Bolt(p,d,r*1.4f,width,hue,a);
                        Filament(p+d*r*.86f,Turn(d,-.94f),r*.55f,width,hue,a);
                    }
                    break;
                case MaterialHit.Fire:
                    for(int i=0;i<15;i++) {
                        var d=Turn(u,i*2.39996f);
                        var c=p+d*(r*(.97f+.08f*(i%4)))-Vector2.up*t*t*147;
                        var v=(d-Vector2.up*(.51f+.83f*t)).normalized;
                        float size=(12+7*(i%4))*width;
                        Light(c,v,size*5,size*3,hue.Edge,a);
                        Blade(c-v*size*2,c+v*size,size,.58f,hue.Edge,hue.Fire,hue.Edge,a);
                        Blade(c-v*size,c+v*size*.86f,.53f*size,.46f,hue.Fire,White,hue.Fire,a);
                    }
                    break;
                case MaterialHit.Ticket:
                    for(int i=0;i<12;i++) {
                        var d=Turn(u,(i+.5f)*Tau/12);
                        var c=p+d*r*(1.23f+.072f*(i%4))+Vector2.up*t*t*103;
                        var v=Turn(d,i*2.73f+t*5);
                        var edge=Across(v);
                        float w=10*width+.8f;
                        edge*=w*1.42f;
                        v*=w*(.46f+.54f*Mathf.Abs(Mathf.Sin(i*.71f+t*9)));
                        Panel(c-v-edge,c-v+edge,c+v+edge,c+v-edge,hue.Fire,a);
                        Beam(c-v-edge*.32f,c+v-edge*.32f,w*.16f,w*.16f,Night,Night,a,a);
                        Light(c,edge.normalized,w*4.9f,w*3,hue.Fire,a*.61f);
                    }
                    break;
                case MaterialHit.Wind:
                    var axis=Turn(u,t*.56f-.23f);
                    for(int i=-1;i<=1;i+=2) {
                        var c=p+axis*(r*.19f*i);
                        float start=t*2.8f+(i>0?.34f:3.48f);
                        NeonArc(c,axis,r*1.58f,r*.72f,start,3.3f,18*width,hue,a,29);
                        Arc(c,axis,r*1.69f,r*.81f,start,2.43f,8*width,White,a,22);
                    }
                    break;
            }
        }
    }
}

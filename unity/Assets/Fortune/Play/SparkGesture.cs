using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    internal readonly partial struct SparkInk
    {
        // Four big silhouettes first. Hang the character's own prop on
        // the moving edge instead of laying another full blast over it.
        void Gesture(Vector2 p,Vector2 ground,Vector2 u,float r,int verb,int hero,
            SparkColors hue,float t,float a)
        {
            float open=Out(t*1.3f);
            float side=u.x>=0?1:-1;
            float w=r*(1-.68f*t);
            var head=new Vector2(side,0);
            switch(verb) {
                case 5: {
                    // Wide lateral sweep. The contact is on the belly of the
                    // curve, and the ribbon opens out past the shoulder.
                    var v=new Vector2(-u.y,u.x)*side;
                    var end=Accent(p+u*r*(.93f+.43f*open)-v*(.34f+.38f*open)*r,w*.39f,side);
                    var start=p-u*r*1.41f-v*r*.17f;
                    var bend=p-u*r*.18f+v*r*(1.29f-.34f*open);
                    Ribbon(start,bend,end,w*.41f,hue,a,.42f+.54f*open,28);
                    Ribbon(start+v*r*.39f,bend+v*r*.22f,end-v*r*.17f,w*.14f,hue,a,.64f+.35f*open);
                    NeonArc(p,u,r*1.04f,r*.85f,-1.48f*side,2.19f*side,w*.08f,hue,a,24);
                    Ornament(end-u*w*.18f,u-v*.27f,w*.18f,hero,hue,open,a);
                    Ornament(p-u*r*.65f+v*r*.57f,-u,w*.13f,hero,hue,open,a);
                    break;
                }
                case 6: {
                    // The heels and the ascending strokes leave the very
                    // same pool of light. The top breaks apart into props.
                    var takeoff=Vector2.LerpUnclamped(p,ground,.52f)+Vector2.up*(r*.45f);
                    var top=p-Vector2.up*Mathf.Min(r*(1.02f+.48f*open),Mathf.Max(r*.41f,p.y-181-w*.24f));
                    for(int i=-1;i<=1;i+=2) {
                        var d=head*i;
                        float offset=i<0?.16f:0;
                        var tip=Accent(top+d*r*(.37f+offset+.64f*open)+Vector2.up*(r*offset),w*.245f,d.x);
                        var bend=p+d*r*(.92f+.25f*open)-Vector2.up*r*.27f;
                        Ribbon(takeoff-d*r*.26f,bend,tip,w*(i>0?.43f:.24f),hue,a,.4f+.55f*open);
                        Dart(takeoff+d*r*.31f,bend+d*r*.24f,w*.044f,hue,a);
                        Ornament(tip+Vector2.up*w*.19f,d*.42f-Vector2.up,w*.15f,hero,hue,open,a);
                    }
                    Arc(takeoff,Vector2.right,r*.96f,r*.177f,0,Tau,8,hue.Core,a,26,false);
                    Dart(p+Vector2.up*r*.49f,top-Vector2.up*w*.17f,w*.12f,hue,a);
                    break;
                }
                case 7: {
                    // A thin slipstream opens into a supersonic wedge.
                    var v=Across(u);
                    var nose=p+u*r*(1.42f+.35f*open);
                    for(int i=-1;i<=1;i+=2) {
                        var rail=v*i;
                        var tail=p-u*r*1.6f+rail*r*.62f;
                        Ribbon(tail,p+rail*r*.31f,nose,w*.21f,hue,a,.57f+.4f*open);
                        Dart(p-u*r*1.17f+rail*r*.76f,p+u*r*.83f+rail*r*.52f,w*.04f,hue,a);
                    }
                    for(int j=0;j<2;j++) {
                        var at=p+u*((.41f-j*.51f+.28f*open)*r);
                        NeonArc(at,u,r*.31f,r*(.81f+.13f*j),-1.89f,3.78f,(j==0?.12f:.041f)*w,hue,a);
                    }
                    Dart(p-u*r*.72f,nose+u*w*.32f,w*.093f,hue,a);
                    Light(nose,u,w*.8f,w*.15f,hue.Core,a);
                    // Keep both props on the leading edge, clear of the rings.
                    for(int i=-1;i<=1;i+=2)
                        Ornament(Accent(p+u*r*(i<0?.91f:1.13f)+v*i*r*.45f,w*.32f,side),u,w*.14f,hero,hue,open,a);
                    break;
                }
                case 8: {
                    // Drop in, then throw a fan of splinters off the floor.
                    var feet=Vector2.LerpUnclamped(p,ground,.72f)+Vector2.up*r*.14f;
                    var peak=p-Vector2.up*Mathf.Min(r*1.73f,Mathf.Max(211,p.y-75));
                    var stem=peak-head*r*.42f;
                    Ribbon(stem,p-head*r*.095f,feet,w*.51f,hue,a,.63f+.35f*open);
                    for(int i=-1;i<=1;i+=2) {
                        var d=head*i;
                        var at=p+d*r*.36f-head*r*.11f;
                        Dart(peak+d*r*.49f,at+Vector2.up*r*.41f,w*.06f,hue,a);
                        var edge=feet+d*r*(1.02f+.44f*open);
                        Ribbon(feet-d*r*.24f,edge+Vector2.up*r*.09f,
                            edge-Vector2.up*r*(.55f+open*.39f),w*.28f,hue,a,.47f+.5f*open);
                        Ornament(edge-Vector2.up*r*.36f,d-Vector2.up*.4f,w*.17f,hero,hue,open,a);
                        for(int j=0;j<3;j++) {
                            var exit=feet+d*r*(.46f+.48f*j)+Vector2.up*r*(j==2?-.19f:.44f-j*.28f);
                            Dart(feet,exit,w*(.092f-.018f*j),hue,a);
                        }
                    }
                    NeonArc(feet,Vector2.right,r*1.21f,r*.24f,0,Mathf.PI,w*.09f,hue,a);
                    break;
                }
            }
        }

        // The pull-in knows only the public prop, stance and selected move.
        // Far ends travel into the hand before the actual strike goes out.
        void Coil(Vector2 p,float size,float side,int verb,SparkColors hue,float t,float a)
        {
            float pull=Out(t),reach=size*(155-87*pull);
            float w=(21-10*pull)*size;
            var forward=new Vector2(side,0);
            var down=Vector2.up;
            for(int i=-1;i<=1;i+=2) {
                var edge=forward*i;
                Vector2 start,bend;
                switch(verb) {
                    case 5:
                        // Two strokes of the same broad, shallow arc.
                        start=p+edge*reach*1.21f-down*reach*.24f;
                        bend=p+edge*reach*.44f+down*reach*.78f;
                        break;
                    case 6:
                        start=p+(edge*.67f+down)*reach;
                        bend=p+edge*reach*.81f-down*reach*.21f;
                        break;
                    case 7:
                        start=p+(-forward*1.27f+down*(i*.46f))*reach;
                        bend=p+(-forward*.36f+down*(i*.19f))*reach;
                        break;
                    default:
                        start=p+(edge*.43f-down)*reach;
                        bend=p+edge*reach*.13f-down*reach*.21f;
                        break;
                }
                Ribbon(start,bend,p,w*1.5f,hue,.98f*a,.08f+.84f*t,13);
                var at=Vector2.LerpUnclamped(Vector2.LerpUnclamped(start,bend,pull),
                    Vector2.LerpUnclamped(bend,p,pull),pull);
                Shine(at,w*.95f,.28f+t,hue.Core,a*(1-t));
            }
        }

        void Ornament(Vector2 p,Vector2 d,float r,int hero,SparkColors hue,float t,float a)
        {
            var u=d.normalized;
            switch(hero) {
                case 0:
                    Bolt(p-u*r*3.49f,u,r*5.96f,r*.029f,hue,a);
                    Filament(p,Turn(u,.86f),r*2.25f,r*.025f,hue,a);
                    break;
                case 1:
                    Quavers(p,Unit(-.15f+.31f*t),r*.86f,hue,a);
                    break;
                case 2:
                    Kernel(p,Turn(u,3*t),r*1.19f,hue,a);
                    Kernel(p+Turn(u,1.74f)*r*(1.71f+t),Turn(u,-5*t),r*.67f,hue,a);
                    break;
                case 3:
                    NeonArc(p,u,r*1.41f,r*2.18f,-1.62f,3.12f,r*.6f,hue,a);
                    Shine(p+u*r*1.4f,r*.86f,.59f,hue.Core,a);
                    break;
            }
        }
    }
}

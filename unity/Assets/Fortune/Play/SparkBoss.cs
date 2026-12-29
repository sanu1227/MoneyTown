using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    internal readonly partial struct SparkInk
    {
        void Rival(Vector2 contact,Vector2 u,float size,int style,SparkColors hue,float t,float a)
        {
            var p=contact;
            float radius=254*size;
            float k=(146+108*t)/254;
            switch(style) {
                case 4:
                    radius=FitProp(ref p,radius,1.73f,1.53f,1.39f);
                    PayOut(p,u,radius*k,t,hue,a);
                    break;
                case 5:
                    radius=FitProp(ref p,radius,2.04f,1.37f,1.36f);
                    ScratchDeck(p,radius*k,t,a);
                    break;
                case 6:
                    radius=FitProp(ref p,radius,1.77f,1.61f,1.31f);
                    TigerRip(p,u,radius*k,t,hue,a);
                    break;
            }
        }

        // The same five-point punch as the tokens on the bin. The edge
        // becomes visible on a flip, including at the two edge-on moments.
        void Token(Vector2 p,Vector2 u,float r,float flip,SparkColors ink,float a)
        {
            var v=Across(u);
            float face=Mathf.Abs(Mathf.Cos(flip)),x=r*(.11f+.89f*face);
            var lip=u*(r*.19f*Mathf.Sin(flip));
            Disc(p-lip,u,x+r*.13f,r*1.1f,Night,a);
            Disc(p-lip,u,x,r,ink.Fire,a);
            Disc(p+lip,u,x+r*.09f,r*1.08f,Night,a);
            Disc(p+lip,u,x,r,0xfff79d,a);
            Disc(p+lip,u,x*.84f,r*.84f,0xfd8011,a);
            if(face>.25f) {
                var c=p+lip-v*r*.05f;
                for(int j=0;j<5;j++) {
                    var tip=Unit(j*Tau/5-1.57f);
                    var d=u*(x*tip.x)+v*(r*tip.y);
                    Beam(c-d*.24f,c+d*.74f,x*.312f,0,ink.Core,White,a,a);
                }
            }
            Shine(p+lip-u*x*.63f-v*r*.74f,r*(.54f+.23f*face),.3f,White,a);
        }

        void PayOut(Vector2 p,Vector2 u,float r,float t,SparkColors hue,float a)
        {
            float w=r*(1-.43f*t);
            for(int side=-1;side<=1;side+=2) {
                var d=u*side;
                NeonArc(p,d,r*1.3f,r*.85f,-2.28f+t,2.61f,w*.118f,hue,a,25);
                Arc(p,d,r*1.46f,r*.96f,-1.7f+t,1.58f,w*.035f,White,a,19);
            }
            // Launch in a fan with separate angular velocities. The ribbons
            // bend with the tokens; their free ends follow the same parabola.
            for(int j=0;j<7;j++) {
                float angle=.14f+Tau*j/7;
                var d=Turn(u,angle+.13f*t);
                float speed=j%3==0?1.5f:j%2==0?1.16f:1.36f;
                var velocity=new Vector2(d.x,d.y*.81f-.23f);
                var g=Vector2.up*(.52f*t*t*r);
                var tip=p+velocity*r*speed+g;
                var bend=p+velocity*r*speed*.68f+g*.18f;
                float s=w*(j%3==0?.254f:.18f);
                Ribbon(p+velocity*r*.21f,bend,tip,s*.81f,hue,a,.47f+.39f*t,13);
                Light(tip,d,s*3.5f,s*3.3f,hue.Core,.79f*a);
                Token(tip,Turn(d,.45f+1.3f*t),s,j*1.48f+t*(4+.43f*j),hue,a);
            }
        }

        // A spinning record with a needle that slips, skates back and catches.
        // The reflections go with the disc. Its outside meter stays on stage.
        void ScratchDeck(Vector2 p,float r,float t,float a)
        {
            var pink=new SparkColors(0x691658,0xff1488,0xffc952);
            var blue=SparkColors.For(1);
            var u=Unit(-.31f+t*.26f);
            var v=Across(u);
            float rx=r*1.29f,ry=r*.81f;
            float spin=t*5.8f+Mathf.Sin(t*8)*1.32f;
            Disc(p+v*r*.09f,u,rx*1.05f,ry*1.07f,pink.Edge,a);
            Disc(p,u,rx*1.04f,ry*1.07f,Night,.96f*a);
            Arc(p,u,rx,ry,0,Tau,9,pink.Fire,a,56,false);
            for(int i=0;i<5;i++) {
                float f=.51f+.084f*i;
                Arc(p,u,rx*f,ry*f,0,Tau,i%2==0?4:2,i%2==0?0x362177:0x9163ce,a,46,false);
            }
            for(int j=0;j<2;j++) {
                float start=spin+j*Mathf.PI;
                var hue=j==0?pink:blue;
                NeonArc(p,u,rx*.964f,ry*.964f,start,2.31f,.077f*r,hue,a,26);
                for(int k=0;k<3;k++) {
                    float f=.81f-k*.13f;
                    Arc(p,u,rx*f,ry*f,start+.46f-k*.08f,.48f,.16f*r,hue.Core,.49f*a,10);
                }
            }
            Disc(p,u,rx*.43f,ry*.43f,pink.Fire,a);
            Arc(p,u,rx*.39f,ry*.39f,0,Tau,6,pink.Core,a,25,false);
            Disc(p,u,rx*.16f,ry*.16f,Night,a);
            for(int i=0;i<32;i++) {
                float theta=i*Tau/32;
                var d=Unit(theta);
                var dir=u*(d.x*rx)+v*(d.y*ry);
                float height=.19f+.117f*Mathf.Sin(1.8f*i+7.3f*t)+.09f*Mathf.Sin(.81f*i-13*t);
                var ink=(i/8)%2==0?blue:pink;
                var b=p+dir*(1.13f+height);
                Beam(p+dir*1.075f,b,r*.051f,r*.038f,ink.Fire,ink.Core,a,a);
                Beam(b-dir*.025f,b,r*.041f,r*.041f,White,White,a,a);
            }
            float skip=.71f+.15f*Mathf.Sin(10*t);
            var pivot=p+u*r*1.47f-v*r*.79f;
            var arm=p+u*r*1.12f-v*r*.078f;
            var tip=p+u*r*skip+v*r*.18f;
            for(int i=0;i<2;i++) {
                float width=r*(i==0?.075f:.05f);
                int c=i==0?Night:White;
                Beam(pivot,arm,width,width,c,c,a,a);
                Beam(arm,tip,width,width,c,i==0?c:blue.Core,a,a);
                Disc(pivot,u,width*2.13f,width*2.13f,c,a);
            }
            Beam(arm,tip,r*.096f,r*.089f,pink.Fire,pink.Core,a,a);
            Light(tip,u,r*.76f,r*.51f,blue.Core,a);
            Shine(tip,r*.21f,-.3f,White,a);
        }

        // Three curved cuts split a strip of black ink. Small tufts roll
        // backwards off the torn edge instead of following the claw tips.
        void TigerRip(Vector2 p,Vector2 u,float r,float t,SparkColors hue,float a)
        {
            var d=new Vector2(u.x<0?-.81f:.81f,.58643f);
            var n=Across(d);
            for(int j=-1;j<=1;j++) {
                float f=Out(Mathf.Clamp01(t*1.38f-.12f*(j+1)));
                var mark=p+n*r*j*.395f;
                float reach=r*(j==0?1.59f:1.34f);
                var src=mark-d*reach*(1.09f-.42f*f)-n*r*.24f;
                var dst=mark+d*reach*(.54f+.62f*f)-n*r*.21f;
                var bend=mark+n*r*(.41f-.22f*f);
                float w=r*(.22f-.1f*t)*(j==0?1.29f:1);
                Ribbon(src,bend,dst,w*1.7f,hue,a,.38f+.59f*f);
                Ribbon(src-n*w*.34f,bend-n*w,dst,w*.39f,hue,a,.13f+.69f*f);
                Blade(src,bend+((dst-bend)*.62f),w*.3f,.61f,Night,Night,hue.Edge,.87f*a);
                Shine(dst,w*.75f,.71f,White,a);
                Light(dst,d,r*.76f,r*.48f,hue.Fire,a);
                for(int i=0;i<5;i++) {
                    float m=.14f+.156f*i;
                    var line=Vector2.LerpUnclamped(src,bend,m);
                    var edge=Vector2.LerpUnclamped(line,Vector2.LerpUnclamped(bend,dst,m),m);
                    var dir=n*((i%2==0?1:-1)*(.52f+.11f*i))-d*.58f;
                    Dart(edge+dir*w*.68f,edge+dir*r*(.29f+.04f*i+.26f*f),w*.12f,hue,.94f*a);
                    if(i%2==0 || j==0) continue;
                    var tuft=edge+dir*r*(.49f+.85f*f);
                    float size=w*(.3f+.18f*Mathf.Sin(i));
                    var fluff=Turn(n,i+f*3.7f);
                    for(int k=0;k<2;k++) {
                        float b=k==0?size*1.23f:size;
                        int c=k==0?Night:0xfff3c3;
                        Disc(tuft,fluff,b,b*.74f,c,a);
                        Disc(tuft+fluff*size*.71f,n,b*.61f,b*.53f,c,a);
                    }
                }
            }
        }
    }
}

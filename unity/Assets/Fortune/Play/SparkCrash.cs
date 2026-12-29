using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    internal readonly partial struct SparkInk
    {
        // Hard hits trade the common shard spray for one broken park prop.
        // Its clock starts on release of the hit pose, including on replay.
        void Crash(MaterialHit kind,Vector2 p,Vector2 u,float size,float t,SparkColors hue,float a)
        {
            float radius=FitProp(ref p,216*size,1.55f,1.26f,1.1f);
            float open=Out(t*1.48f),r=radius*(.77f+.23f*open),w=r*(1-.51f*t);
            float side=u.x<0?-1:1;
            var x=new Vector2(side,0);
            var y=Vector2.up; // Canvas down.
            switch(kind) {
                case MaterialHit.Felt:
                    // The two ends of a thread unravel at different speeds.
                    for(int i=-1;i<=1;i+=2) {
                        var d=x*i;
                        var c=p+d*r*(.49f+.54f*open)+y*r*(.23f*i-.46f*open+.78f*t*t);
                        var thread=c+d*r*.46f-y*r*.53f;
                        Ribbon(p-d*r*.8f,c+y*(1.67f*r*i),thread,w*.175f,hue,a,t,26);
                        NeonArc(thread-d*r*.13f,d,r*.16f,r*.14f,-.17f,5.1f,.062f*w,hue,a);
                        float b=r*(i>0?.47f:.36f);
                        Disc(c,x,b*1.09f,b*1.09f,Night,a);
                        Disc(c,x,b,b,hue.Fire,a);
                        Disc(c,x,b*.76f,b*.76f,hue.Edge,a);
                        Arc(c,x,b*.87f,b*.87f,3.38f,2.21f,b*.12f,White,a,14);
                        var v=Unit(i*(t*3+.61f))*b*.37f;
                        for(int j=-1;j<=1;j+=2) {
                            var seam=c+Across(v)*j;
                            Disc(seam-v,x,b*.18f,b*.18f,Night,a);
                            Disc(seam+v,x,b*.18f,b*.18f,Night,a);
                            Beam(seam-v,seam+v,b*.072f,b*.072f,White,0xffd2c5,a,a);
                        }
                    }
                    break;
                case MaterialHit.Steel:
                    // A cog shears in two. Teeth and rim share a pivot.
                    for(int i=-1;i<=1;i+=2) {
                        var d=Turn(x*i,.12f-open*.58f);
                        var c=p+x*i*r*(.06f+.39f*open)+y*(r*t*t*.57f);
                        for(int j=-3;j<=3;j++) {
                            var z=Turn(d,Tau*j/15);
                            Beam(c+z*r*.63f,c+z*r*.97f,r*.146f,r*.119f,Night,Night,a,a);
                            Beam(c+z*r*.66f,c+z*r*.94f,r*.116f,r*.085f,hue.Edge,White,a,a);
                            if((j&1)!=0) Dart(c+z*r*.95f,c+z*r*1.43f-u*r*.34f,w*.046f,hue,a);
                        }
                        Arc(c,d,.61f*r,.61f*r,-1.51f,3.02f,.41f*r,Night,a,32,false);
                        Arc(c,d,.61f*r,.61f*r,-1.48f,2.96f,.35f*r,hue.Edge,a,32,false);
                        Arc(c,d,.72f*r,.72f*r,-1.47f,2.94f,.065f*r,White,a,32,false);
                        NeonArc(c,d,.5f*r,.5f*r,-1.6f,3.2f,.123f*w,hue,a);
                        Shine(c+d*r*.68f,r*.25f,.71f+t,White,a);
                    }
                    break;
                case MaterialHit.Water:
                    for(int i=-1;i<=1;i+=2) {
                        var d=x*i;
                        var foot=p+y*r*(.63f-.14f*i);
                        var crest=p+d*r*(.64f+.29f*open)-y*r*(.34f+i*.18f-.51f*t*t);
                        Ribbon(foot-d*r*.83f,foot+d*(r*1.94f),crest+d*r*.41f,w*.47f,hue,a,open,26);
                        // Reverse the curl on the far side, so both break inwards.
                        NeonArc(crest,d,r*.45f,r*.48f,i*1.3f*side,-side*i*(4.16f+open),w*.172f,hue,a,28);
                        for(int j=0;j<4;j++) {
                            var foam=crest+Turn(d,-i*side*(1.78f+j*.23f+open*.63f))*(.43f*r);
                            Disc(foam,x,w*.134f,w*.14f,hue.Fire,a);
                            Disc(foam-y*w*.036f,x,w*.093f,w*.09f,White,a);
                            var drift=d*(.24f*j-.36f)-y*(.47f+.13f*(j%2));
                            var drop=crest+r*(drift*(1+.61f*open)+y*t*t*.5f);
                            float b=w*(.11f-.014f*j);
                            Disc(drop,d,b,b*1.27f,hue.Edge,a);
                            Disc(drop,d,b*.85f,b*1.07f,hue.Fire,a);
                            Disc(drop-d*b*.21f-y*b*.47f,d,b*.4f,b*.43f,White,a);
                        }
                    }
                    break;
                case MaterialHit.Ice:
                    // Faceted ridges grow from one seam. Uneven heights keep
                    // the middle of the wake clear of the falling character.
                    for(int i=-3;i<=3;i++) {
                        var root=p+x*r*(i*.28f)+y*r*.67f;
                        float reach=i==0?.65f:Mathf.Abs(i)==2?1.84f:1.29f;
                        var tip=root+x*r*(i*.19f)-y*r*reach*(.72f+.28f*open);
                        Dart(root,tip,r*.226f,hue,a);
                        var mid=Vector2.LerpUnclamped(root,tip,.49f);
                        Beam(root,mid,.5f,w*.063f,hue.Edge,White,a,a);
                        Shine(tip,.14f*w,t+.29f,White,a);
                    }
                    NeonArc(p+y*r*.58f,x,r*1.48f,r*.32f,0,Tau,.102f*w,hue,a,36);
                    break;
                case MaterialHit.Electric:
                    // Two sparking terminals. Their discharge follows the hit,
                    // changing shape continuously so it can be scrubbed backwards.
                    for(int i=-1;i<=1;i+=2) {
                        var d=x*i;
                        var end=p+(d*(.88f+.43f*open)-y*i*.46f)*r;
                        var v=(end-p).normalized;
                        for(int j=0;j<3;j++) {
                            var coil=end-v*r*(.31f-.13f*j);
                            NeonArc(coil,v,w*.087f,w*(.27f-.052f*j),0,Tau,.055f*w,hue,a,18);
                        }
                        Arc(end,d,r*.272f,r*.272f,t*4,Tau*.89f,r*.12f,hue.Edge,a,20);
                        Disc(end,d,r*.17f,r*.17f,Night,a);
                        Disc(end,d,r*.14f,r*.14f,hue.Edge,a);
                        Shine(end,r*.238f,t,hue.Fire,a);
                        Bolt(p,v,(end-p).magnitude,2.21f*w/216,hue,a);
                        var fork=Turn(v,side*(1.51f-.53f*open));
                        Filament(p+v*r*.44f,fork,r*.99f,w*.0061f,hue,a);
                        var spark=new SparkColors(0x4700c7,0xac5aff,hue.Fire);
                        Ribbon(end,p+y*r*i*1.96f,p-d*r*.79f,.24f*w,spark,a,t);
                    }
                    break;
                case MaterialHit.Fire:
                    // As the fire rises the lobes lean with the blow.
                    for(int j=0;j<3;j++) {
                        int i=j==0?-1:j==1?1:0;
                        var root=p+y*r*.82f+x*i*r*.55f;
                        var tip=p+x*r*(.26f+i*1.03f)-y*r*((i==0?.83f:.41f)+open*.42f);
                        Flame(root,tip,x,r*(i==0?.57f:.41f),t*6.1f+i,hue,a);
                    }
                    NeonArc(p+y*r*.5f,x,r*1.21f,r*.37f,.05f,side*3.05f,.135f*w,hue,a,24);
                    for(int j=0;j<9;j++) {
                        var c=p+x*r*(j-4)*.34f-y*r*(.48f*open+.28f*(j%3));
                        Blade(c+y*r*.25f,c-y*r*.21f,.038f*w,.39f,hue.Edge,White,hue.Fire,a);
                    }
                    break;
                case MaterialHit.Ticket:
                    // A single continuous roll. Two severed stubs are reserved
                    // for a real double on the front layer.
                    var roll=p-x*r*(.64f+.32f*open)+y*r*(.13f-.4f*open+.86f*t*t);
                    float spool=r*.482f;
                    var begin=roll-y*spool*.61f;
                    float length=r*(1.8f+.56f*open);
                    Vector2 Strip(float k) {
                        float lift=.56f*Mathf.Sin(k*6.6f-t*5.3f-.81f)*k+.42f*k;
                        return begin+x*length*k+y*r*lift;
                    }
                    var prev=begin;
                    for(int j=1;j<=28;j++) {
                        var next=Strip(j/28f);
                        for(int n=0;n<3;n++) {
                            int color=n==0?Night:n==1?hue.Edge:((j-1)/7)%2==0?hue.Fire:0xff9721;
                            var v=y*(r*(n==0?.297f:n==1?.258f:.232f));
                            Panel(prev-v,next-v,next+v,prev+v,color,a);
                        }
                        prev=next;
                    }
                    for(int j=0;j<4;j++) {
                        var seam=Strip((j+1)*.25f);
                        for(int l=-2;l<=2;l++) Disc(seam+y*r*(l*.102f),x,.038f*r,.031f*r,hue.Edge,a);
                        float mid=(j+.5f)*.25f;
                        var push=(Strip(mid+.025f)-Strip(mid-.025f))/length*20;
                        var center=Strip(mid);
                        for(int l=0;l<5;l++) {
                            var d=Unit(Tau*l/5-1.57f);
                            var b=(push*d.x+y*d.y)*r;
                            var span=(push*d.y-y*d.x)*r*.094f;
                            var line=center-b*.057f;
                            var tip=center+b*.19f;
                            Panel(line-span,line+span,tip,tip,hue.Edge,a);
                        }
                    }
                    Disc(roll,x,spool*1.11f,spool*1.11f,Night,a);
                    Disc(roll,x,spool,spool,hue.Fire,a);
                    Arc(roll,x,spool*.84f,spool*.84f,side*t*7,5.27f,r*.06f,hue.Edge,a,24,false);
                    Arc(roll,x,spool*.61f,spool*.61f,side*t*7-2,5.33f,r*.045f,hue.Edge,a,24,false);
                    Disc(roll,x,spool*.39f,spool*.39f,Night,a);
                    Shine(roll-(x+y)*r*.28f,w*.31f,.29f+t,White,a);
                    Shine(prev-y*r*.22f,w*.227f,t,hue.Core,a);
                    break;
                case MaterialHit.Wind:
                    // A funnel winds up from the feet. The lower turns spin
                    // faster and lean farther toward the incoming blow.
                    for(int i=0;i<4;i++) {
                        float span=r*(.51f+.3f*i);
                        var c=p+y*r*(.68f-i*.46f)-x*r*(.46f-i*.18f)*open;
                        var d=Turn(x,-.16f*side);
                        float angle=side*((6.6f-.7f*i)*t+.77f*i);
                        NeonArc(c,d,span,r*.26f,angle,5.13f,w*(.098f+.026f*i),hue,a,34);
                        var wind=c+d*span*Mathf.Cos(angle)+Across(d)*(r*.26f*Mathf.Sin(angle));
                        Shine(wind,w*.137f,angle,hue.Core,a);
                    }
                    break;
            }
        }

        // Four nested contours use the same travelling bend. The core
        // contracts faster, leaving a curling crimson tip over the gold.
        void Flame(Vector2 root,Vector2 tip,Vector2 x,float r,float wave,SparkColors hue,float a)
        {
            Light(Vector2.LerpUnclamped(root,tip,.46f),(tip-root).normalized,r*3.55f,r*2.45f,hue.Edge,a);
            for(int band=0;band<4;band++) {
                int rgb=band==0?Night:band==1?hue.Edge:band==2?hue.Fire:0xfffadb;
                float width=band==0?1.13f:band==1?1:band==2?.72f:.36f;
                for(int j=0;j<=16;j++) {
                    float v=j/16f;
                    float k=v*(band<2?1:band==2?.85f:.56f);
                    var c=Vector2.LerpUnclamped(root,tip,k);
                    float bend=.49f*Mathf.Sin(k*7.8f-wave)+.23f*Mathf.Sin(k*4-wave*.3f);
                    c+=x*r*(bend*4*k*(1-k)-.18f*k);
                    float span=r*width*4*v*(1-v)*(1.65f-1.48f*v);
                    int n=mesh.currentVertCount;
                    Point(c-x*span,rgb,a);
                    Point(c+x*span,rgb,a);
                    if(j>0) Link(n-2);
                }
            }
        }
    }
}

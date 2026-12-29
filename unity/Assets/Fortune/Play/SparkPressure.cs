using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    internal readonly partial struct SparkInk
    {
        // The inward and outward faces of a curved billow share a displacement
        // field. Adjacent stations stay welded even when a replay runs backwards.
        void PressureLip(Vector2 p,Vector2 major,float reach,float depth,float start,float sweep,
            float width,float roll,SparkColors hue,float alpha,int steps)
        {
            if(alpha<.008f || width<1) return;
            if(!neon) {
                NeonArc(p,major,reach,depth,start,sweep,width*.48f,hue,alpha,steps);
                return;
            }
            var minor=Across(major);
            var d=Unit(start);
            var step=Unit(sweep/steps);
            for(int j=0;j<=steps;j++) {
                float t=(float)j/steps;
                float weight=4*t*(1-t);
                // Perspective foreshortens the far side of the pressure cone.
                float z=1/(1+.12f*d.y);
                float bump=1+.032f*Mathf.Sin(roll*3+t*15)+.018f*Mathf.Sin(roll+t*27);
                var radius=major*(reach*d.x)+minor*(depth*d.y);
                var normal=(major*(depth*d.x)+minor*(reach*d.y)).normalized;
                var at=p+radius*(z*bump);
                var w=normal*(width*z*weight*(1.22f-.4f*t));
                var hot=alpha*Ease(weight*3);
                float uv=20+(t-.5f)*1.25f+roll*.14f;
                int k=mesh.currentVertCount;
                Point(at-w,hue.Fire,hot,new Vector2(uv,-1));
                Point(at+w,hue.Core,hot,new Vector2(uv,1));
                if(j!=0) Link(k-2);
                d=d*step.x+Across(d)*step.y;
            }
        }

        // Entry, breakaway and debris run from one sampled contact. No result
        // is painted until contact, and only the cast follows the held clock.
        void Backblast(Vector2 p,Vector2 feet,Vector2 axis,float age,float size,
            SparkColors hue,SparkColors partner,bool heavy,bool final,int gesture,int pair,int style)
        {
            float time=age/(final?9.4f:heavy?8.1f:5.7f);
            float fade=1-Ease((time-.23f)/.77f);
            if(fade<=0) return;
            float surge=Out(age/(heavy?5.2f:3.8f));
            float early=1-Ease(age/(heavy?4.4f:2.75f));
            float magnitude=(final?1.13f:heavy?1:.63f)*Mathf.Clamp(size,.82f,1.31f);
            float side=axis.x>=0?1:-1;
            // The blade follows momentum. The lower skirt is projected onto
            // the stage, regardless of the direction the target was facing.
            float pitch=gesture==6?-.37f:gesture==8?.33f:Mathf.Clamp(axis.y*.52f,-.43f,.43f);
            var u=new Vector2(side,pitch).normalized;
            var v=Across(u)*side;
            float reach=(343+254*surge)*magnitude;
            var at=p+u*((33+41*surge)*magnitude);
            if(!final) Flare(at,reach*1.54f,reach*.68f,Night,fade*(heavy?.87f:.58f),32);
            if(early>0 && gesture!=8)
                BreakLine(p,u,v,reach,hue,partner,surge,early*(final?.79f:1),heavy && gesture!=6);
            // First lip is already wide at impact. Let it drift past the
            // frame as the smaller ring clears the signature in the middle.
            float width=magnitude*(68-35*surge);
            switch(gesture) {
                case 5:
                    // A single long scythe over the head. Its tangent
                    // continues the attack, including when facing left.
                    float arc=side*(2.18f+1.54f*surge);
                    PressureLip(at,u,reach*1.1f,reach*.61f,arc,3.88f*side,
                        width*1.28f,1.62f*surge,hue,fade,58);
                    PressureLip(at,u,reach*1.23f,reach*.66f,arc+.59f*side,2.85f*side,
                        width*.38f,1.98f*surge,hue,fade*.84f,38);
                    return;
                case 6:
                    // Two wings climb up the sides of the falling notes.
                    for(int s=-1;s<=1;s+=2) {
                        var north=new Vector2(.41f*s,-1).normalized;
                        var wing=p+Vector2.right*(s*reach*.21f);
                        PressureLip(wing,north,reach*.97f,reach*.49f,.11f*s,2.84f*s,
                            width*1.21f,surge*2,hue,fade,40);
                        var high=wing+north*reach*.94f;
                        Dart(feet,high+Vector2.right*(s*reach*.39f),width*.34f,hue,early);
                        Ribbon(feet,wing+Vector2.right*s*reach*.64f,high,width*.91f,hue,fade,surge);
                    }
                    return;
                case 7:
                    // Bow waves travel along the dash in quick succession.
                    for(int i=0;i<3;i++) {
                        float roll=Out((age+.56f-i*.46f)/4.36f);
                        var head=p+u*(reach*(.28f+.48f*roll-i*.44f));
                        PressureLip(head,u,reach*.48f,reach*(.77f-.09f*i),-1.82f,3.64f,
                            width*(1.3f-.36f*i),roll*1.56f,hue,fade*(1-.17f*i),44);
                    }
                    return;
                case 8:
                    // An inverted fan and a broad crown on the floor.
                    for(int s=-1;s<=1;s+=2) {
                        var toward=Vector2.right*s;
                        for(int i=0;i<4;i++) {
                            var spike=toward*(.39f+.31f*i)-Vector2.up*(1.18f-.23f*i);
                            float r=reach*(1-.36f*surge);
                            Dart(feet+toward*reach*.13f,feet+spike*r,
                                width*(.91f-.14f*i),hue,fade);
                        }
                        PressureLip(feet,toward,reach*1.2f,reach*.35f,-1.54f*s,2.43f*s,
                            width*1.32f,1.21f*surge,hue,fade,40);
                    }
                    return;
            }
            // In a duet each player owns a half. The two crests pass one
            // another at opposite heights and the pair's emblem takes over.
            float yaw=side*(.68f*surge-.26f);
            float height=pair>=0?.47f:style==5?.33f:style==6?.68f:.53f;
            var front=pair>=0?Vector2.right:u;
            var split=v*(pair>=0?side*reach*(.24f-.42f*surge):0);
            PressureLip(at+split,front,reach,reach*height,yaw-1.83f*side,2.83f*side,
                width,1.85f*surge,hue,fade,48);
            PressureLip(at-split,front,reach*.96f,reach*height,yaw+1.23f*side,3.18f*side,
                width,2.27f*surge,partner,fade,48);
        }

        // Cracks spread out over the ground plane, lifting alternating
        // plates along their outer edges. The impact point stays exposed.
        void BreakFloor(Vector2 feet,float size,float age,float motion,
            SparkColors hot,SparkColors cold,float fade)
        {
            float travel=Out(age/4.9f);
            float lift=Out(age/1.85f)*(1-Ease(motion/3.4f));
            float span=(173+193*travel)*size;
            Flare(feet,span*1.29f,span*.28f,Night,.94f*fade,24);
            for(int i=0;i<15;i++) {
                var hue=(i&1)==0?hot:cold;
                var ray=Unit(.21f+i*Tau/15);
                var along=new Vector2(ray.x,ray.y*.238f);
                var across=new Vector2(-ray.y,ray.x*.238f);
                float r=span*(.82f+.053f*(i*3%7));
                var seam=feet+along*r*.39f;
                var hinge=feet+along*r*.83f;
                var tip=feet+along*r*1.49f;
                var rim=across*r;
                var ridge=hinge+rim*.079f;
                float a=fade*(ray.y<0?.86f:1);
                Beam(seam,ridge,12*size,6*size,Night,Night,a,a);
                Beam(ridge,tip,6*size,0,Night,Night,a,a);
                Beam(seam,ridge,5*size,2*size,hue.Core,hue.Fire,a,a);
                Beam(ridge,tip,2*size,0,hue.Fire,hue.Core,a,0);
                if(i%3==1) continue;
                var heel=hinge+rim*.31f;
                var edge=hinge+rim*.115f;
                var flank=seam+rim*.063f;
                var rise=Vector2.up*((16+8*(i%4))*lift*size);
                Panel(flank,edge,edge-rise,flank-rise*.33f,Night,a);
                Panel(flank-rise*.33f,edge-rise,heel,seam+rim*.144f,hue.Edge,a*.8f);
                Beam(flank-rise*.33f,edge-rise,1.1f,3.7f,hue.Fire,hue.Core,a,a);
            }
            // A flattened pressure ring passes over the lifting boards.
            float wake=fade*Ease(age/1.35f);
            PressureLip(feet,Vector2.right,span*1.43f,span*.31f,-.23f,3.28f,
                24*size,travel*1.7f,hot,wake,42);
            for(int i=0;i<24;i++) {
                float start=i%4*.31f;
                float t=(age-start)/(5.5f+(i*13%9)*.34f);
                if(t<=0 || t>=1) continue;
                var hue=(i&1)==0?hot:cold;
                float depth=(i*17%23)/22f-.5f;
                float z=1/(1-.49f*t*depth);
                float energy=.62f+(i*7%13)*.047f;
                float reach=(i%2==0?-1:1)*(132+362*t)*energy;
                float y=depth*(67+154*t)-4*t*(1-t)*(59+139*energy*energy);
                var chip=feet+new Vector2(reach,y)*(size*z);
                var dir=Unit(i*.83f+t*(5+i%7));
                float r=(6+i*7%15)*size*z;
                var x=dir*r;
                var v=Across(x)*(.32f+.44f*Mathf.Abs(Mathf.Sin(t*6+i)));
                float a=fade*(1-Ease((t-.6f)/.4f));
                Panel(chip-x-v,chip+x*.59f-v,chip+x+v,chip-x*.71f+v,Night,a);
                Panel(chip-x*.82f-v*.8f,chip+x*.52f-v*.8f,chip+x*.82f,chip-x*.34f+v*.5f,
                    hue.Edge,a);
                Beam(chip-x-v,chip+x*.61f-v,1.8f,1.1f,hue.Fire,hue.Core,a,a);
                if(i%3==0) Shine(chip+x,1.22f*r,t*2,hue.Core,a);
            }
        }

        // A single impact key with a dark ink undercut. The long spines
        // travel out through the rim, then taper off instead of blinking.
        void BreakLine(Vector2 p,Vector2 u,Vector2 v,float radius,SparkColors hot,SparkColors cold,
            float travel,float alpha,bool heavy)
        {
            float r=radius;
            float width=r*(.132f-.084f*travel);
            for(int s=-1;s<=1;s+=2) {
                var hue=s==1?hot:cold;
                var d=u*s;
                float length=s==1?1.64f:1.27f;
                var end=p+d*(r*length);
                var joint=p+d*r*.59f-v*(r*.07f*s);
                Blade(p-v*width,end,width*.72f,.41f,Night,Night,hue.Edge,alpha);
                Ribbon(p-d*r*.13f,joint,end,width*1.48f,hue,alpha,.34f+.5f*travel,24);
                Light(joint,u,r*.76f,width*1.69f,hue.Fire,.68f*alpha);
                if(!heavy) continue;
                for(int i=0;i<6;i++) {
                    float sign=i%2==0?1:-1;
                    float a=(.13f+(i/2)*.205f+travel*.18f)*sign;
                    var dir=d*(1-a*a*.49f)+v*a;
                    float reach=r*(1.27f-.089f*i+(i*7%4)*.09f);
                    var head=p+dir*reach;
                    var tail=p+dir*(r*(.17f+travel*.23f))+.42f*width*sign*v;
                    float w=width*(.31f-.024f*i);
                    Dart(tail,head,w,hue,alpha);
                    Beam(tail+v*w*1.36f,head+v*w*1.55f,2,.3f,hue.Core,White,alpha,.21f*alpha);
                }
            }
        }
    }
}

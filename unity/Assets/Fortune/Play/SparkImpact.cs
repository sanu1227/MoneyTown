using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    internal readonly partial struct SparkInk
    {
        // Time is in presentation ticks (20 per second). Color ignites on
        // contact, the silhouette holds with the pose, then the fragments fly.
        internal void Impact(Vector2 origin,Vector2 axis,Vector2 ground,Vector2 land,
            int style,int partner,int gesture,SparkColors hue,float age,float motion,float scale,
            float power,bool heavy,bool finish,bool loss,bool heal,bool guard)
        {
            if(heal) {
                Refill(ground,origin,scale,hue,age,style==8);
                return;
            }
            if(guard) {
                Shield(origin,axis,scale,motion);
                return;
            }

            float t=motion/(finish?10.8f:heavy?9.8f:8.4f);
            if(t>=1 && !finish) return;
            float fade=1-Ease((t-.39f)/.61f);
            float open=Out(t*1.41f);
            float light=(.7f+.3f*Out(age*1.4f))*(1-Ease((t-.14f)/.6f));
            float size=scale*(.61f+.55f*power);
            int pair=Duo.Find(style,partner);
            var alt=partner>=0?SparkColors.For(partner):hue;
            var center=Vector2.LerpUnclamped(origin,ground-new Vector2(0,82*scale),.29f);

            // A pressure front travels freely during hit-stop. The distinctive
            // attack drawings bloom a little later, as the bodies release.
            if(finish) Finale(center,land,hue,age,motion,loss,style,pair>=0?partner:-1);
            Backblast(origin,ground,axis,age,size,hue,alt,heavy,finish,gesture,pair,style);
            if(fade<=0) return;
            float spread=Out(motion/2.65f)*(heavy?pair>=0?.12f:.23f:.11f);
            size*=1+spread;
            float r=(146+108*open)*size;
            Flare(ground,2.1f*r,.47f*r,hue.Fire,.63f*fade);
            if(heavy || partner>=0) {
                Arc(ground,Vector2.right,r*1.45f,r*.29f,.08f,Tau,6*fade,hue.Core,.83f*fade,38,false);
                Arc(ground,Vector2.right,r*1.45f,r*.29f,1.5f+open*3.2f,3.6f,15*fade,White,fade,25);
            }
            // Dark separation first: the bright center reads against both
            // a sunlit street and the dark bumper-car floor.
            Flare(center,r*2.15f,r*1.82f,Night,.77f*fade,28);
            Flare(center,r*1.58f,r*1.56f,hue.Fire,.85f*light,24);
            if(heavy) {
                float floorSize=Mathf.Min(1.52f,size)*(gesture==8?1.23f:1);
                float groundFade=1-Ease((age-4.4f)/4.25f);
                if(groundFade>0) BreakFloor(ground,floorSize,age,motion,hue,alt,groundFade);
                if(finish && motion>=HitBeat.ToFloor) {
                    float fall=motion-HitBeat.ToFloor;
                    BreakFloor(land,1.12f,fall,fall,alt,hue,1-Ease(fall/5.35f));
                }
            }
            if(light>0) {
                float kick=(1+.17f*Out(t*4))*size;
                if(pair>=0) kick*=.47f;
                else if(gesture!=0) kick*=.6f;
                else if(style>=RivalImpact.First) kick*=.72f;
                else if(style>=4) kick*=.53f;
                else if(style==1 || style==3) kick*=.85f;
                Crown(center,axis,kick,hue,alt,heavy,light);
            }
            if(heavy && style>=RivalImpact.First) {
                Crash((MaterialHit)(style-RivalImpact.First),center,axis,size,t,hue,fade);
            } else {
                if(pair>=0) Duet(center,ground,pair,size,t,fade);
                else if(gesture!=0) Gesture(center,ground,axis,r,gesture,style,hue,t,fade);
                else if(style>=4 && style<=6) Rival(center,axis,size,style,hue,open,fade);
                else Signature(center,axis,r,style,hue,open,fade);
                Shards(center,axis,t,size,hue,alt,heavy,fade);
            }
            Flare(origin,r*.72f,r*.61f,hue.Core,.74f*light);
            Flare(origin,r*.39f,r*.37f,White,light);
            // The arrival is the last layer below the actors. Keep the lip
            // in front of the fading wheel, watch or other launch drawing.
            if(finish && motion>=HitBeat.ToFloor) {
                float fall=(motion-HitBeat.ToFloor)/5.1f;
                if(fall<1) {
                    float tilt=Mathf.Clamp(axis.x,-1,1);
                    CrashSurf(land,-1,fall,loss?Alarm:alt,-tilt);
                    CrashSurf(land,1,fall,loss?Alarm:hue,tilt);
                }
            }
        }

        void Crown(Vector2 p,Vector2 u,float size,SparkColors ink,SparkColors alt,bool heavy,float a)
        {
            // Alternate long spears with little foil teeth. Bias the two
            // longest rays towards the direction of recoil.
            int n=heavy?18:13;
            for(int i=0;i<n;i++) {
                var d=Turn(u,(i+.06f+.052f*(i*3%5))*Tau/n);
                var hue=i%2==0?ink:alt;
                float weight=i==0?1.24f:i%3==1?.63f:.8f+.048f*(i*3%7);
                float reach=(heavy?222:182)*size*weight;
                float w=size*(i%3==1?14:22);
                var b=p+d*reach;
                Blade(p-d*12,b+d*11,w+4,.38f,Night,Night,Night,a*.93f);
                Blade(p,b,w,.38f,hue.Core,hue.Fire,hue.Edge,a);
                Blade(p,p+d*reach*.86f,w*.64f,.35f,White,hue.Core,hue.Core,a);
                if(i%3!=1) Blade(p,p+d*reach*.69f,w*.31f,.44f,White,White,White,a);
            }
        }

        void Shards(Vector2 p,Vector2 u,float t,float size,SparkColors ink,SparkColors alt,bool heavy,float a)
        {
            int n=heavy?26:16;
            for(int i=0;i<n;i++) {
                var hue=i%2==0?ink:alt;
                float v=Mathf.Clamp01((t+.025f*(i%5))*1.1f);
                var d=Turn(u,(i+.14f*(7*i%5))*Tau/n);
                float reach=(94+158*Out(v)+9*(13*i%9))*size;
                var end=p+d*reach+new Vector2(0,(121*v-59)*v);
                float r=(8+3*(i%4))*size*(1-.47f*v);
                if(i%4==0) {
                    Shine(end,r*1.7f,1.41f+v*.56f,hue.Core,a);
                } else if(i%4==1) {
                    var x=Turn(d,(1.2f+v*6)*(i%3==1?1:-1))*r;
                    var y=Across(x)*.51f;
                    Panel(end-x-y,end+x-y,end+x+y,end-x+y,Night,a);
                    Panel(end-x*.87f-y*.8f,end+x*.86f-y*.8f,end+x*.86f+y*.8f,end-x*.87f+y*.8f,
                        i%3==2?hue.Core:hue.Fire,a);
                    Beam(end-x*.7f-y*.48f,end+x*.67f-y*.48f,1,1,White,White,a,a);
                } else {
                    var tail=end-d*(r*(6-3*v));
                    Blade(tail,end+d*3,r*.62f,.76f,hue.Edge,Night,Night,a);
                    Blade(tail,end,r*.45f,.76f,hue.Fire,hue.Core,White,a);
                }
            }
        }

        void Signature(Vector2 p,Vector2 u,float r,int style,SparkColors hue,float opened,float a)
        {
            if(style>=RivalImpact.First) {
                ScatterLight((MaterialHit)(style-RivalImpact.First),p,u,r,opened,hue,a);
                return;
            }
            float width=1-.63f*opened;
            switch(style) {
                case 0:
                    for(int i=0;i<4;i++) {
                        var strike=Turn(u,-.52f+i*1.57f+.23f*opened);
                        float reach=r*(i%2==0?1.6f:1.26f);
                        // Hot branches burn back into the thicker main fork.
                        if(opened<.91f)
                            Filament(p+strike*reach*.6f,Turn(strike,i%2==0?.72f:-.82f),
                                reach*.46f,width,hue,a*(1-Ease((opened-.27f)/.64f)));
                        Bolt(p,strike,reach,width,hue,a);
                    }
                    break;
                case 1:
                    Equalizer(p,u,r,opened,hue,a);
                    break;
                case 2:
                    // Caramel sparks leave a narrow plume. Each kernel pops
                    // at a slightly different radius before gravity takes over.
                    for(int i=0;i<6;i++) {
                        float s=Ease(.62f+opened*.92f-.19f*(i%3));
                        var d=Turn(u,i*Tau/6+.23f+opened*.18f);
                        var at=p+d*r*(i%2==0?1.19f:1.03f)*(.84f+.16f*s)+Vector2.up*(opened*opened*76);
                        var stem=Vector2.LerpUnclamped(p,at,.54f+.26f*opened)-Vector2.up*opened*37;
                        float w=r*(i%2==0?.162f:.126f)*(.69f+.31f*width)*(.74f+.36f*s);
                        Blade(stem,at,w*.35f,.89f,hue.Edge,hue.Fire,hue.Core,a);
                        Light(at,d,w*4.56f,w*3.1f,hue.Fire,.66f*a);
                        Kernel(at,Turn(d,opened*3.2f),w,hue,a);
                    }
                    break;
                case 3:
                    var tilt=Turn(u,.47f+opened*2.58f);
                    // A moving highlight races down each mirror edge.
                    for(int i=-1;i<=1;i+=2) {
                        var line=i==1?tilt:-tilt;
                        float rx=r*(i==1?1.31f:1.17f),ry=r*(i==1?.69f:.82f);
                        NeonArc(p,line,rx,ry,-.38f,i==1?3.96f:3.13f,(i==1?37:22)*width,hue,a,28);
                        Arc(p,line,rx+r*.13f,ry+r*.11f,.06f,2.67f,6*width,White,a,24);
                        float angle=.95f+1.48f*opened;
                        var blade=p+line*(rx*Mathf.Cos(angle))+Across(line)*(ry*Mathf.Sin(angle));
                        var edge=Turn(line,angle);
                        Light(blade,Across(edge),119*width,41*width,hue.Fire,a);
                        Shine(blade,32*width,.44f+opened,hue.Core,a);
                    }
                    break;
            }
        }

        void Filament(Vector2 p,Vector2 d,float size,float w,SparkColors hue,float a)
        {
            var v=Across(d);
            var start=p;
            for(int i=0;i<5;i++) {
                float step=(i+1)/5f;
                float kink=i==4?0:i%2==0?-.077f:.118f;
                var end=p+size*(d*step+v*kink);
                float width=(8.5f-6*step)*w;
                Beam(start,end,width*2,width*1.7f,hue.Fire,hue.Fire,a*.73f,a*.48f);
                Beam(start,end,width,width*.76f,hue.Core,White,a,a);
                start=end;
            }
            Light(start,d,31*w,22*w,hue.Core,a,2);
        }

        void Bolt(Vector2 p,Vector2 u,float r,float size,SparkColors hue,float a)
        {
            var v=Across(u)*r;
            var one=p+u*r*.63f-v*.125f;
            var two=p+u*r*.52f+v*.089f;
            var tip=p+u*r;
            for(int i=0;i<4;i++) {
                int color=i==0?Night:i==1?hue.Fire:i==2?hue.Core:White;
                float w=(i==0?18:i==1?14:i==2?9:3.6f)*size;
                var top=one+(one-two).normalized*w;
                var basePoint=two+(two-one).normalized*w;
                Beam(p+u*r*.22f,top,w*.5f,w*.76f,color,color,a,a);
                Beam(top,basePoint,w*.8f,w*.63f,color,color,a,a);
                Beam(basePoint,tip-u*(i*6*size),w*.88f,0,color,color,a,a);
            }
            Shine(tip-u*7,17*size,.47f,hue.Core,a);
        }

        void Equalizer(Vector2 p,Vector2 u,float r,float t,SparkColors hue,float a)
        {
            var spin=Turn(u,t*1.45f);
            Arc(p,spin,r*.92f,r*.92f,0,Tau,29,hue.Fire,.6f*a,44,false);
            Arc(p,spin,r*.92f,r*.92f,0,Tau,6,hue.Core,a,44,false);
            for(int i=0;i<40;i++) {
                var d=Turn(spin,i*Tau/40);
                float height=10+r*(.077f+.16f*Mathf.Cos(i*.73f+t*5)*Mathf.Cos(i*.73f+t*5));
                var root=p+d*(r*.98f);
                float w=r*.042f;
                Beam(root,root+d*height,w,w,hue.Fire,hue.Core,a,a);
                Beam(root+d*(height+5),root+d*(height+10),w,w,White,White,a,a);
            }
            // Upright beamed eighth notes: their orbit follows the wave,
            // but the stems only sway to the beat, even for a mirrored shot.
            for(int i=0;i<3;i++) {
                float beat=.5f+.5f*Mathf.Cos(t*9+i*2.31f);
                var at=p+Turn(spin,.34f+i*Tau/3)*r*(1.25f+.055f*beat);
                var across=Unit(-.21f+.38f*(beat-.5f));
                Quavers(at,across,r*(.091f+.021f*beat)*(1-t*.45f),hue,a);
            }
        }

        void Quavers(Vector2 p,Vector2 u,float r,SparkColors hue,float a)
        {
            var v=Across(u);
            var lean=Turn(u,-.29f);
            var slope=u*1.58f-v*.22f;
            var top=p+r*(u*.52f-v*1.48f);
            Light(p,u,5*r,4*r,hue.Fire,.62f*a);
            for(int k=0;k<2;k++) {
                int rgb=k==0?Night:Sun;
                float w=k==0?.41f:.22f;
                Beam(top-r*(slope+u*w),top+r*(slope+u*w),r*w*1.41f,r*w*1.41f,rgb,rgb,a,a);
                for(int i=-1;i<=1;i+=2) {
                    var head=p+r*(i*slope+v*1.11f);
                    var end=head+u*(r*.52f);
                    Beam(top+r*i*slope,end,r*w,r*w,rgb,rgb,a,a);
                    Disc(head,lean,r*(.61f+w),r*(.39f+w),rgb,a);
                }
            }
            Beam(top-r*(slope+v*.17f),top+r*(slope-v*.17f),r*.094f,r*.094f,White,White,a,a);
            Shine(top+r*slope,r*.93f,.21f,hue.Core,a);
        }

        void Disc(Vector2 p,Vector2 u,float rx,float ry,int rgb,float a)
        {
            const int n=14;
            var v=Across(u);
            var d=Vector2.right;
            var step=Unit(Tau/n);
            int first=mesh.currentVertCount;
            for(int i=0;i<n;i++) {
                Point(p+u*(rx*d.x)+v*(ry*d.y),rgb,a);
                if(i>=2) mesh.AddTriangle(first,first+i-1,first+i);
                d=d*step.x+Across(d)*step.y;
            }
        }

        // A tiny cloud with three lobes, a caramel seam and a spark on top.
        void Kernel(Vector2 p,Vector2 u,float r,SparkColors hue,float a)
        {
            var v=Across(u);
            Flare(p,r*2.6f,r*2.6f,hue.Fire,a,12);
            for(int j=0;j<3;j++) {
                int tint=j==0?Night:j==1?hue.Fire:0xfff5b0;
                float w=(j==0?.75f:j==1?.61f:.51f)*r;
                for(int i=0;i<3;i++) {
                    var c=p+Turn(u,i*Tau/3)*r*.47f;
                    Disc(c,u,w,w,tint,a);
                }
            }
            Blade(p-u*r*.49f,p+v*r*.43f,r*.31f,.42f,hue.Edge,hue.Fire,hue.Fire,a);
            Shine(p+u*r*.58f,r*.48f,.4f,White,a);
        }
    }
}

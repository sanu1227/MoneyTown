using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    internal readonly partial struct SparkInk
    {
        // Time is in presentation ticks (20 per second). Color ignites on
        // contact, the silhouette holds with the pose, then the fragments fly.
        internal void Impact(Vector2 origin,Vector2 axis,Vector2 ground,Vector2 land,
            int style,int partner,SparkColors hue,float age,float motion,float scale,
            float power,bool heavy,bool finish,bool loss,bool heal,bool guard)
        {
            if(heal) {
                Refill(ground,origin,scale,hue,age);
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
            var alt=partner>=0?SparkColors.For(partner):hue;
            var center=Vector2.LerpUnclamped(origin,ground-new Vector2(0,82*scale),.29f);

            if(finish) Finale(center,land,hue,age,motion,loss);
            if(fade<=0) return;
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
            if(light>0) {
                float kick=(1+.17f*Out(t*4))*size;
                Crown(center,axis,kick,hue,alt,heavy,light);
            }
            Signature(center,axis,r,style,hue,open,fade);
            if(partner>=0)
                Signature(center,-axis,r*.88f,partner,alt,open,.94f*fade);
            Shards(center,axis,t,size,hue,alt,heavy,fade);
            Flare(origin,r*.72f,r*.61f,hue.Core,.74f*light);
            Flare(origin,r*.39f,r*.37f,White,light);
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
            float width=1-.63f*opened;
            switch(style) {
                case 0:
                    for(int i=0;i<4;i++)
                        Bolt(p,Turn(u,-.57f+i*1.57f+.18f*opened),r*(i%2==0?1.63f:1.28f),width,hue,a);
                    break;
                case 1:
                    Equalizer(p,u,r,opened,hue,a);
                    break;
                case 2:
                    for(int i=0;i<6;i++) {
                        var d=Turn(u,i*Tau/6+.23f);
                        var at=p+d*r*(i%2==0?1.22f:.91f)+Vector2.up*(opened*opened*55);
                        Kernel(at,Turn(d,opened*3.2f),r*(i%2==0?.16f:.115f)*width,hue,a);
                    }
                    break;
                case 3:
                    var tilt=Turn(u,.52f+opened*2.3f);
                    NeonArc(p,tilt,r*1.31f,r*.66f,-.38f,3.96f,37*width,hue,a,27);
                    NeonArc(p,tilt,r*1.21f,r*.81f,3.5f,2.75f,22*width,hue,a);
                    Arc(p,tilt,r*1.49f,r*.76f,.06f,3.18f,8*width,White,a,22);
                    Shine(p+Across(tilt)*r*.66f,29*width,.44f,hue.Core,a);
                    break;
                default:
                    // Enemy blows break outwards from two opposite jaws.
                    for(int i=-1;i<=1;i+=2) {
                        var jaw=Turn(u*i,.13f);
                        NeonArc(p,jaw,r*.86f,r*1.02f,-1.59f,2.71f,18*width,hue,a);
                        if(style==RivalImpact.First+(int)MaterialHit.Electric || style==5)
                            Bolt(p,Turn(jaw,.66f),r*1.44f,width,hue,a);
                    }
                    break;
            }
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
            for(int i=0;i<3;i++) {
                var d=Turn(spin,.34f+i*Tau/3);
                var at=p+d*(r*1.16f);
                var stem=Unit(-1.31f+.18f*i);
                float s=r*.146f*(1-t*.43f);
                for(int j=0;j<2;j++) {
                    int tint=j==0?Night:Sun;
                    float w=j==0?1:.72f;
                    Blade(at-Vector2.right*s*w,at+Vector2.right*s*w,s*.75f*w,.5f,tint,tint,tint,a);
                    var side=at+Vector2.right*s*.58f;
                    var peak=side+stem*s*1.72f;
                    Beam(side,peak,s*.27f*w,s*.27f*w,tint,tint,a,a);
                    Beam(peak,peak+new Vector2(.93f,.73f)*s,s*.38f*w,s*.11f*w,tint,tint,a,a);
                }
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
                    int first=mesh.currentVertCount;
                    for(int k=0;k<9;k++) {
                        Point(c+Unit(k*Tau/9)*w,tint,a);
                        if(k>=2) mesh.AddTriangle(first,first+k-1,first+k);
                    }
                }
            }
            Blade(p-u*r*.49f,p+v*r*.43f,r*.31f,.42f,hue.Edge,hue.Fire,hue.Fire,a);
            Shine(p+u*r*.58f,r*.48f,.4f,White,a);
        }
    }
}

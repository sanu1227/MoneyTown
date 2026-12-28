using UnityEngine;
using UnityEngine.UI;
using static Sillyeok.Board;

namespace Sillyeok
{
    // All shapes use the same UI material as the comic. Coordinates are in
    // the arena's 1600 x 900 design space, y down. No textures or post FX.
    internal readonly partial struct SparkInk
    {
        readonly VertexHelper mesh;
        readonly bool neon;
        readonly Vector2 label,pad;
        const float Tau=2*Mathf.PI;
        const int Night=0x140e37;

        internal SparkInk(VertexHelper output,Rect letters,bool luminous)
        {
            mesh=output;
            neon=luminous;
            label=letters.center;
            pad=letters.size*.5f;
        }

        static Vector2 Unit(float angle) => new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
        static Vector2 Across(Vector2 u) => new Vector2(-u.y,u.x);
        static Vector2 Turn(Vector2 u,float angle) => u*Mathf.Cos(angle)+Across(u)*Mathf.Sin(angle);
        static float Ease(float t)
        {
            t=Mathf.Clamp01(t);
            return t*t*(3-2*t);
        }
        static float Out(float t)
        {
            t=1-Mathf.Clamp01(t);
            return 1-t*t;
        }

        void Point(Vector2 p,int rgb,float a,Vector2 brush=default)
        {
            // The existing signed amount moves with the victim. Drop the
            // brightness of nearby streaks without cutting a rectangle out.
            if(pad.x>0) {
                float d=Mathf.Max(Mathf.Abs(p.x-label.x)-pad.x,Mathf.Abs(p.y-label.y)-pad.y);
                if(d<37) a*=.15f+.85f*Ease((d+14)/51);
            }
            var tint=new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,
                (byte)(255*Mathf.Clamp01(a)+.5f));
            mesh.AddVert(new Vector3(p.x-800,450-p.y,0),tint,brush);
        }

        void Link(int i)
        {
            mesh.AddTriangle(i,i+1,i+2);
            mesh.AddTriangle(i+1,i+3,i+2);
        }

        void Panel(Vector2 a,Vector2 b,Vector2 c,Vector2 d,int rgb,float alpha)
        {
            int i=mesh.currentVertCount;
            Point(a,rgb,alpha);
            Point(b,rgb,alpha);
            Point(d,rgb,alpha);
            Point(c,rgb,alpha);
            Link(i);
        }

        void Beam(Vector2 tail,Vector2 tip,float w0,float w1,int c0,int c1,float a0,float a1)
        {
            var v=Across((tip-tail).normalized);
            int i=mesh.currentVertCount;
            Point(tail-v*w0,c0,a0);
            Point(tail+v*w0,c0,a0);
            Point(tip-v*w1,c1,a1);
            Point(tip+v*w1,c1,a1);
            Link(i);
        }

        void Flare(Vector2 center,float x,float y,int rgb,float alpha,int count=20)
        {
            if(alpha<.004f || x<1 || y<1) return;
            int root=mesh.currentVertCount;
            Point(center,rgb,alpha);
            var u=Vector2.right;
            var step=Unit(Tau/count);
            for(int i=0;i<count;i++) {
                Point(center+new Vector2(x*u.x,y*u.y),rgb,0);
                mesh.AddTriangle(root,root+1+i,root+1+(i+1)%count);
                u=u*step.x+Across(u)*step.y;
            }
        }

        // Chisel-cut diamond with the widest point partway down the stroke.
        void Blade(Vector2 a,Vector2 b,float half,float at,int tail,int waist,int tip,float alpha)
        {
            var n=Across((b-a).normalized)*half;
            var m=Vector2.LerpUnclamped(a,b,at);
            int i=mesh.currentVertCount;
            Point(a,tail,alpha);
            Point(m+n,waist,alpha);
            Point(m-n,waist,alpha);
            Point(b,tip,alpha);
            Link(i);
        }

        void Shine(Vector2 p,float r,float angle,int tint,float alpha)
        {
            var u=Unit(angle)*r;
            var v=Across(u)*.73f;
            Flare(p,1.6f*r,1.6f*r,tint,.74f*alpha,8);
            Light(p,Unit(angle),2.58f*r,2.21f*r,tint,.49f*alpha,2);
            Blade(p-u,p+u,r*.19f,.5f,tint,White,tint,alpha);
            Blade(p-v,p+v,r*.23f,.5f,tint,White,tint,alpha);
            Blade(p-u*.55f,p+u*.55f,r*.14f,.5f,White,White,White,alpha);
        }

        // Spin a tapered crescent in an ellipse. Two vertices per station
        // suffice even for the wide translucent glow underneath the ink.
        void Arc(Vector2 p,Vector2 u,float rx,float ry,float start,float sweep,
            float width,int rgb,float alpha,int steps,bool pointed=true)
        {
            if(width<.1f || alpha<.004f) return;
            var v=Across(u);
            var d=Unit(start);
            var step=Unit(sweep/steps);
            for(int j=0;j<=steps;j++) {
                float t=(float)j/steps;
                float w=width*(pointed?4*t*(1-t):1)*.5f;
                var at=p+u*(rx*d.x)+v*(ry*d.y);
                var side=(u*d.x+v*d.y)*w;
                int i=mesh.currentVertCount;
                Point(at-side,rgb,alpha);
                Point(at+side,rgb,alpha);
                if(j>0) Link(i-2);
                d=d*step.x+Across(d)*step.y;
            }
        }

        // The outer lip is bright, with a dark trim on the inside of the curl.
        void NeonArc(Vector2 p,Vector2 u,float rx,float ry,float start,float span,
            float width,SparkColors hue,float alpha,int steps=18)
        {
            Arc(p,u,rx,ry,start,span,width*3.7f,hue.Fire,.35f*alpha,steps);
            Arc(p,u,rx,ry,start,span,width+6,Night,alpha,steps);
            Arc(p,u,rx,ry,start,span,width,hue.Fire,alpha,steps);
            float offset=width*.16f;
            Arc(p,u,rx+offset,ry+offset,start,span,width*.62f,hue.Core,alpha,steps);
            Arc(p,u,rx+offset,ry+offset,start,span,width*.28f,White,alpha,steps);
        }

        // Inhale before the release. The gap in the two arcs remains on
        // the player's hand while the eight beads spiral into the weapon.
        internal void Gather(Vector2 p,Vector2 floor,float size,SparkColors hue,float t,float a)
        {
            var u=Unit(t*2.7f);
            float r=size*(111-69*Ease(t));
            Flare(floor,154*size,39*size,hue.Fire,a*.74f);
            Flare(p,1.65f*r,1.65f*r,Night,.63f*a);
            Flare(p,r*1.4f,r*1.4f,hue.Fire,a);
            for(int i=-1;i<=1;i+=2)
                NeonArc(p,i*u,r,r*.81f,.08f,2.11f,(8+3*t)*size,hue,.89f*a,14);
            for(int i=0;i<8;i++) {
                var v=Turn(u,i*Tau/8);
                var at=p+v*r*(1.66f-.81f*t-.16f*(i%3));
                var trace=at+Turn(v,-.36f)*(44*size);
                Blade(at-v*6,trace,4.7f*size,.17f,White,hue.Core,hue.Fire,a);
                if(i%2==0) Shine(at,14*size,t*.72f,hue.Core,a);
            }
            Light(p,Vector2.right,size*227,size*26,hue.Core,a);
            Shine(p,size*(37+38*t),.2f+t,hue.Core,a);
        }

        // Passing the actual trimmed Bézier preserves counter arrows, paired
        // attacks, high lobbed candy and the skip over the opponent's face.
        internal void Comet(Vector2 a,Vector2 bend,Vector2 b,SparkColors hue,float fade,
            float power,float time,bool flying)
        {
            float length=(b-a).magnitude;
            float body=Mathf.Min(1,length/170)*(.75f+.39f*power);
            float width=body*(29+21*fade);
            if(width*fade<1) return;
            // A colored fan with a clear line down its center for the weapon.
            const int count=18;
            for(int i=0;i<=count;i++) {
                float t=i/(float)count;
                var s=Vector2.LerpUnclamped(a,bend,t);
                var e=Vector2.LerpUnclamped(bend,b,t);
                var center=Vector2.LerpUnclamped(s,e,t);
                var n=Across((e-s).normalized);
                float bulge=t*(1-t)*4;
                float w=(.15f+.72f*bulge+.2f*t)*width;
                int j=mesh.currentVertCount;
                Point(center-n*w*1.64f,hue.Edge,0);
                Point(center-n*w*.53f,hue.Fire,fade*bulge*.85f);
                Point(center,hue.Core,fade*.96f);
                Point(center+n*w*.53f,hue.Fire,fade*bulge*.85f);
                Point(center+n*w*1.64f,hue.Edge,0);
                if(i==0) continue;
                for(int k=j-5;k<j-1;k++) {
                    mesh.AddTriangle(k,k+1,k+5);
                    mesh.AddTriangle(k+1,k+6,k+5);
                }
            }
            for(int i=0;i<10;i++) {
                float t=.1f+.08f*i+.05f*Ease((time+2)/4);
                var s=Vector2.LerpUnclamped(a,bend,t);
                var e=Vector2.LerpUnclamped(bend,b,t);
                var d=(e-s).normalized;
                var p=Vector2.LerpUnclamped(s,e,t)+Across(d)*((i%2==0?1:-1)*width*
                    (.31f+.12f*(7*i%5))*(.6f+1.6f*t*(1-t)));
                float r=body*(i%3==0?14:9);
                Light(p,d,r*5.8f,r*2.28f,hue.Fire,.65f*fade);
                if(i%3==1) Shine(p,r,1.2f,hue.Core,fade);
                else Blade(p-d*r*(3+i%4),p+d*r,r*.38f,.79f,hue.Edge,hue.Core,White,fade);
            }
            if(flying) {
                float r=91*body;
                Light(b,(b-bend).normalized,r*2,r*.64f,hue.Core,.94f*fade);
                Flare(b,r,r,hue.Fire,fade);
                Flare(b,r*.58f,r*.58f,hue.Core,fade);
                Shine(b,r*.41f,.4f,hue.Core,fade);
            }
        }
    }
}

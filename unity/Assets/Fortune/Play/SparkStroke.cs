using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    internal readonly partial struct SparkInk
    {
        // Frame the large scenery on the arena's 1600 x 900 canvas. The
        // impact flash, the cast, the force vector and the amount never move.
        // Compute once at full expansion so a growing prop cannot drift.
        static float FitProp(ref Vector2 p,float radius,float half,float above,float below)
        {
            const float near=30,far=1570,top=168,bottom=777,shift=114;
            float width=(Mathf.Min(p.x-near,far-p.x)+shift)/half;
            float height=Mathf.Min((p.y-top+shift)/above,(bottom-p.y+shift)/below);
            float r=Mathf.Min(radius,Mathf.Max(105,Mathf.Min(width,height)));
            // Leave a pixel of slack for rounded bounds at exact fit.
            r=Mathf.Min(r,(bottom-top-1)/(above+below));
            p.x=Mathf.Clamp(p.x,near+r*half,far-r*half);
            p.y=Mathf.Clamp(p.y,top+r*above,bottom-r*below);
            return r;
        }

        // Notes and kernels stay on the visible end of a stroke even when
        // a target is pressed against a corner or under the action ribbon.
        static Vector2 OnStage(Vector2 p,float margin)
        {
            p.x=Mathf.Clamp(p.x,30+margin,1570-margin);
            p.y=Mathf.Clamp(p.y,168+margin,777-margin);
            return p;
        }

        // The sign on the amount is more important than the ornament. Let
        // the tip slide around it in its original direction. Do not change
        // sides as the label crosses a note, or it would pop in the replay.
        Vector2 Accent(Vector2 point,float radius,float side)
        {
            var p=OnStage(point,radius);
            if(pad.x<=0) return p;
            float gap=Mathf.Abs(p.y-label.y)-pad.y;
            float dx=Mathf.Abs(p.x-label.x)-pad.x;
            float edge=radius+12;
            if(gap>=edge || dx>=edge) return p;
            float sign=side>=0?1:-1;
            float wanted=label.x+sign*(pad.x+edge);
            float push=Mathf.Min(radius*1.31f,Mathf.Abs(wanted-p.x));
            float room=1-Ease(Mathf.Max(gap,dx)/edge);
            p.x+=sign*push*room;
            return OnStage(p,radius);
        }

        // A ruled strip follows the curve at fixed distances in parameter
        // space. Both the pen grain and its travelling highlight follow UVs,
        // so stopping the replay also stops the ink. y grows down the frame.
        void Ribbon(Vector2 tail,Vector2 bend,Vector2 head,float width,
            SparkColors hue,float a,float shine,int steps=20)
        {
            if(width<1 || a<.009f) return;
            var previous=tail;
            for(int j=0;j<=steps;j++) {
                float t=j/(float)steps;
                var from=Vector2.LerpUnclamped(tail,bend,t);
                var to=Vector2.LerpUnclamped(bend,head,t);
                var p=Vector2.LerpUnclamped(from,to,t);
                var tangent=to-from;
                if(tangent.sqrMagnitude<.01f) tangent=head-tail;
                var side=Across(tangent.normalized);
                float w=width*(.23f+.77f*t)*4*t*(1-t);
                if(neon) {
                    int i=mesh.currentVertCount;
                    // Brush 4. Pad the printed edge with space for an aura.
                    float x=16+(t-shine)*.83f;
                    Point(p-side*w,hue.Fire,a,new Vector2(x,-1));
                    Point(p+side*w,hue.Core,a,new Vector2(x,1));
                    if(j>0) Link(i-2);
                } else if(j>0) {
                    Beam(previous,p,w*.58f,w*.58f,Night,Night,a,a);
                    Beam(previous,p,w*.46f,w*.46f,hue.Fire,hue.Core,a,a);
                    Beam(previous,p,w*.16f,w*.16f,White,White,a,a);
                }
                previous=p;
            }
        }

        void Dart(Vector2 a,Vector2 b,float half,SparkColors hue,float opacity)
        {
            var d=b-a;
            if(half<.3f || d.sqrMagnitude<1 || opacity<.01f) return;
            Blade(a,b,half+3,.68f,Night,Night,Night,opacity);
            Blade(a+d*.02f,b-d*.04f,half,.68f,hue.Edge,hue.Fire,hue.Core,opacity);
            Blade(a+d*.18f,b-d*.09f,half*.51f,.68f,hue.Core,White,White,opacity);
        }
    }
}

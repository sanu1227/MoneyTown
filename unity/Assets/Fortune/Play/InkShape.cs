using UnityEngine;
using UnityEngine.UI;

namespace Sillyeok
{
    // Slanted comic plates, rings, and triangular player pointers share one UI material.
    public sealed class InkShape : MaskableGraphic
    {
        int mode;
        float amount;
        Vector2 tip;
        Vector2 start,bend;
        public void Brush(Vector2 a,Vector2 b,Vector2 c,float width)
        {
            if(mode==5 && start==a && bend==b && tip==c && amount==width) return;
            mode=5;
            start=a;
            bend=b;
            tip=c;
            amount=width;
            SetVerticesDirty();
        }

        // One tapered quadratic stroke. Short straight ones double as comic ink splinters.
        void DrawBrush(VertexHelper mesh)
        {
            int segments=(bend-(start+tip)*.5f).sqrMagnitude<1?4:22;
            for(int i=0;i<=segments;i++) {
                float t=(float)i/segments;
                Vector2 a=Vector2.Lerp(start,bend,t),b=Vector2.Lerp(bend,tip,t);
                var p=Vector2.Lerp(a,b,t);
                var normal=new Vector2(a.y-b.y,b.x-a.x).normalized;
                var side=normal*(amount*.5f*(4*t*(1-t))*(.45f+t));
                mesh.AddVert(p+side,color,Vector2.zero);
                mesh.AddVert(p-side,color,Vector2.zero);
                if(i==0) continue;
                int v=i*2;
                mesh.AddTriangle(v-2,v-1,v);
                mesh.AddTriangle(v,v-1,v+1);
            }
        }
        public void Balloon(Vector2 point,bool shout)
        {
            int kind=shout?4:3;
            if(mode==kind && tip==point) return;
            mode=kind;
            tip=point;
            SetVerticesDirty();
        }

        // The word balloon and its tail share a single outline. The first ray aims at the speaker.
        void DrawBalloon(VertexHelper mesh,Rect r)
        {
            bool shout=mode==4;
            int n=shout?36:80;
            var fill=new Color32(255,254,248,255);
            var radius=r.size*.5f;
            float start=Mathf.Atan2(tip.y/radius.y,tip.x/radius.x);
            mesh.AddVert(Vector2.zero,fill,Vector2.zero);
            for(int i=0;i<n;i++) {
                float a=start+i*(2*Mathf.PI/n);
                var ray=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
                float k=1+.023f*Mathf.Sin(3*a)+.013f*Mathf.Cos(5*a);
                if(shout) k*=(i%2==0?1.04f:.815f)+.038f*Mathf.Sin(i*7);
                var edge=Vector2.Scale(radius,ray)*k;
                float line=shout?6:4.6f+1.1f*Mathf.Sin(5*a);
                var inner=edge-ray*line;
                if(i==0) {
                    inner=Vector2.Lerp(tip,edge,.32f);
                    edge=tip;
                }
                mesh.AddVert(inner,fill,Vector2.zero);
                mesh.AddVert(inner,color,Vector2.zero);
                mesh.AddVert(edge,color,Vector2.zero);
                int p=1+i*3,q=1+((i+1)%n)*3;
                mesh.AddTriangle(0,p,q);
                mesh.AddTriangle(p+1,p+2,q+1);
                mesh.AddTriangle(q+1,p+2,q+2);
            }
        }
        public void Set(int kind,float value)
        {
            if(kind==mode && value==amount) return;
            mode=kind;
            amount=value;
            SetVerticesDirty();
        }
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var r=rectTransform.rect;
            if(mode==5) {
                DrawBrush(mesh);
                return;
            }
            if(mode==3 || mode==4) {
                DrawBalloon(mesh,r);
                return;
            }
            if(mode==1) {
                const int segments=48;
                float rx=r.width/2,ry=r.height/2;
                float ix=amount>0 ? Mathf.Max(0,rx-amount) : 0;
                float iy=amount>0 ? Mathf.Max(0,ry-amount) : 0;
                for(int i=0;i<segments;i++) {
                    float angle=2*Mathf.PI*i/segments, x=Mathf.Cos(angle), y=Mathf.Sin(angle);
                    mesh.AddVert(r.center+new Vector2(rx*x,ry*y),color,Vector2.zero);
                    mesh.AddVert(r.center+new Vector2(ix*x,iy*y),color,Vector2.zero);
                    int a=i*2,b=(a+2)%(segments*2);
                    mesh.AddTriangle(a,a+1,b);
                    if(amount>0) mesh.AddTriangle(b,a+1,b+1);
                }
                return;
            }
            if(mode==2) {
                mesh.AddVert(new Vector2(r.xMin,r.yMax),color,Vector2.zero);
                mesh.AddVert(new Vector2(r.xMax,r.yMax),color,Vector2.zero);
                mesh.AddVert(new Vector2(r.center.x,r.yMin),color,Vector2.zero);
                mesh.AddTriangle(0,1,2);
                return;
            }
            float slant=Mathf.Clamp(amount,-r.width*.48f,r.width*.48f);
            float l=Mathf.Max(0,slant),m=Mathf.Max(0,-slant);
            mesh.AddVert(new Vector2(r.xMin+l,r.yMax),color,Vector2.zero);
            mesh.AddVert(new Vector2(r.xMax-m,r.yMax),color,Vector2.zero);
            mesh.AddVert(new Vector2(r.xMax-l,r.yMin),color,Vector2.zero);
            mesh.AddVert(new Vector2(r.xMin+m,r.yMin),color,Vector2.zero);
            mesh.AddTriangle(0,1,2);
            mesh.AddTriangle(0,2,3);
        }
    }
}

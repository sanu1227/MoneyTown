using UnityEngine;
using UnityEngine.UI;

namespace Sillyeok
{
    // Slanted comic plates, rings, and triangular player pointers share one UI material.
    public sealed class InkShape : MaskableGraphic
    {
        int mode;
        float amount;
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

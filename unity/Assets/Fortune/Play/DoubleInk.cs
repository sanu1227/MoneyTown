using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    internal readonly partial struct DuoArt
    {
        // All dimensions are in the same space as the ring. Both halves fit
        // inside one pooled mesh, beneath the cast and the actual HP label.
        internal const int SplitSize=720;

        void StubLayer(Vector2 center,Vector2 u,float scale,int color,float inset)
        {
            var v=new Vector2(-u.y,u.x);
            float w=38-inset,h=29-inset;
            var outer=center+w*scale*u;
            var seam=center-(w-8)*scale*u;
            // Alternating cuts along the ripped end, a V notch at the other.
            for(int i=0;i<6;i++) {
                float a=h*scale*(i-3)/3,b=h*scale*(i-2)/3;
                float tooth=(i&1)==0?0:9*scale;
                Quad(seam+v*a-u*tooth,outer+v*a-u*(i==3?8*scale:0),
                    outer+v*b-u*(i==2?8*scale:0),seam+v*b-u*(9*scale-tooth),color);
            }
        }

        void SplitStub(Vector2 center,Vector2 u,float scale,int hue)
        {
            var v=new Vector2(-u.y,u.x);
            StubLayer(center+Vector2.up*(4*scale),u,scale,Ink,0);
            StubLayer(center,u,scale,Ink,0);
            StubLayer(center,u,scale,Milk,3);
            StubLayer(center,u,scale,hue,6);
            var stamp=center-u*(5*scale);
            Disk(stamp,18*scale,Ink,2);
            Disk(stamp,15*scale,Sun,2);
            Emblem(stamp,12*scale,Ink);
            for(int j=-2;j<=2;j++) Box(center+(u*18+v*(j*9))*scale,u,1.8f*scale,2.4f*scale,Milk);
        }

        // edge.x identifies the half on the number's side. A positive edge.y
        // is the lower edge to fly under, a negative one the top to clear.
        internal void DoubleArt(Vector2 focus,Vector2 edge,int style,float t)
        {
            float exit=t*(2-t);
            float side=edge.x==0?-1:edge.x*Mathf.Sign(edge.y);
            float rise=focus.y<320?1:focus.y>546?-1:0;
            int tone=style<4?GroundInk[style]:Raspberry;
            for(int i=0;i<2;i++) {
                float sign=i==0?-1:1;
                // Turn away from a nearby edge so the outside half does not
                // stop against the frame. Gravity takes over after the split.
                float wall=1-Mathf.Clamp01(((sign<0?focus.x:1600-focus.x)-82)/220);
                bool near=sign==edge.x;
                float slope=(near?.66f:.42f)+wall*.52f;
                var axis=UnitTurn(Vector2.right*sign,side*slope);
                float travel=(i==0?135:149)+exit*(i==0?127:111);
                var center=axis*travel+Vector2.up*(70*t*t-58*t+rise*48);
                center.x=Mathf.Clamp(center.x,78-focus.x,1522-focus.x);
                if(near) center.y=edge.y>0?Mathf.Max(center.y,edge.y+67-focus.y):
                    Mathf.Min(center.y,-edge.y-67-focus.y);
                center.y=Mathf.Clamp(center.y,Mathf.Max(-285,226-focus.y),Mathf.Min(285,649-focus.y));
                var u=UnitTurn(axis,sign*(.18f+1.82f*exit));
                float size=(1+.1f*Mathf.Sin(t*9))*(1-.51f*t*t);
                var direction=center.normalized;
                var normal=new Vector2(-direction.y,direction.x);
                for(int a=-1;a<=1;a+=2) {
                    var end=center-normal*(a*21);
                    float length=(76+42*exit)*(1-.34f*t);
                    if(near) {
                        float room=Mathf.Abs(focus.y+end.y-Mathf.Abs(edge.y))-10;
                        length=Mathf.Min(length,Mathf.Max(0,room)/Mathf.Max(.01f,Mathf.Abs(direction.y)));
                    }
                    PaperRay(end,-direction,length,7*size,Ink);
                    PaperRay(end,-direction,length*.89f,4*size,a<0?Milk:Sun);
                }
                SplitStub(center,u,size,tone);
                Glint(center+normal*(39*size)+direction*(13*size),9*size);
            }
        }
    }
}

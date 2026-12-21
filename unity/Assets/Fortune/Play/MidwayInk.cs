using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.Mathf;

namespace Sillyeok
{
    // Two retained canvas meshes: the machinery and its cast shadows sit
    // behind the actors, the nearest rails and airborne debris in front.
    // Coordinates are the same 1600 x 900 as Board, measured from the top left.
    internal partial struct MidwayInk
    {
        const int K=0x171329, Cherry=0xf33e48, Gold=0xffcb35, Teal=0x13ccce,
            Peach=0xff9462, Sky=0x69efff, Cream=0xfff1cc, White=0xfffdf4, Navy=0x272857,
            Berry=0xa63cab, Pink=0xff68a6, Blue=0x367ae8, Green=0x9dec49, Brown=0x803b3b;
        const float Tau=2*PI;
        readonly VertexHelper mesh;
        readonly RideMotion scene;
        float X,Y,cos,sin,scale,dir;
        float trackScale,trackX,trackY;
        float Time => scene.Time;
        float Fire => scene.Pulse;
        float Kick => scene.Spring;
        float Jump => scene.Loose;
        float Oops => scene.Mistake;
        int Lamp => scene.Light;
        int Zone => scene.Zone;
        float Left => scene.Left;
        internal MidwayInk(VertexHelper target,RideMotion motion)
        {
            this=default;
            mesh=target;
            scene=motion;
            At(0,0);
        }

        void At(float x,float y,float size=1,float angle=0,float facing=1)
        {
            // Project the entire attraction as a unit, including its local
            // springs and detached parts. A zero scale means normal board space.
            if(trackScale>0) {
                x=trackX+(x-trackX)*trackScale;
                y=trackY+(y-trackY)*trackScale;
                size*=trackScale;
            }
            X=x-800; Y=450-y;
            scale=size; dir=facing;
            cos=Cos(angle*Deg2Rad)*size; sin=Sin(angle*Deg2Rad)*size;
        }
        Vector2 P(float x,float y) => new Vector2(X+x*cos*dir-y*sin,Y-x*sin*dir-y*cos);
        static Color32 Color(int ink,float alpha=1) =>
            new Color32((byte)(ink>>16),(byte)(ink>>8),(byte)ink,(byte)(255*Clamp01(alpha)));
        void V(Vector2 a,Color32 tone) => mesh.AddVert(a,tone,Vector2.zero);

        void T(float x1,float y1,float x2,float y2,float x3,float y3,int c,float a=1)
        {
            int k=mesh.currentVertCount;
            var tone=Color(c,a);
            V(P(x1,y1),tone); V(P(x2,y2),tone); V(P(x3,y3),tone);
            mesh.AddTriangle(k,k+1,k+2);
        }
        void Q(float x1,float y1,float x2,float y2,float x3,float y3,float x4,float y4,int c,float a=1)
        {
            var tone=Color(c,a);
            int k=mesh.currentVertCount;
            V(P(x1,y1),tone); V(P(x2,y2),tone); V(P(x3,y3),tone); V(P(x4,y4),tone);
            mesh.AddTriangle(k,k+1,k+2); mesh.AddTriangle(k,k+2,k+3);
        }
        void Box(float x,float y,float w,float h,int ink,float a=1) =>
            Q(x-w/2,y-h/2,x+w/2,y-h/2,x+w/2,y+h/2,x-w/2,y+h/2,ink,a);
        void L(float x1,float y1,float x2,float y2,float width,int c,float a=1)
        {
            float dx=x2-x1,dy=y2-y1,len=Sqrt(dx*dx+dy*dy);
            if(len<.01f) return;
            float nx=-dy*width*.5f/len,ny=dx*width*.5f/len;
            Q(x1+nx,y1+ny,x2+nx,y2+ny,x2-nx,y2-ny,x1-nx,y1-ny,c,a);
        }

        // Rounded plate, built once per part as a convex fan. The edge colour
        // belongs to the same texture-free UI material as the ticket punches.
        void Panel(float x,float y,float w,float h,float r,int ink,float a=1)
        {
            r=Min(r,Min(w,h)*.5f);
            if(r<.2f) { Box(x,y,w,h,ink,a); return; }
            int k=mesh.currentVertCount;
            var tone=Color(ink,a);
            V(P(x,y),tone);
            float left=x-w/2+r,right=x+w/2-r,top=y-h/2+r,bottom=y+h/2-r;
            for(int j=0;j<4;j++) {
                float cx=j==0 || j==3?right:left,cy=j<2?bottom:top;
                for(int i=0;i<4;i++) {
                    float theta=(3*j+i)*PI/6;
                    V(P(cx+r*Cos(theta),cy+r*Sin(theta)),tone);
                }
            }
            for(int i=1;i<=16;i++) mesh.AddTriangle(k,k+i,k+(i%16)+1);
        }
        void Tile(float x,float y,float w,float h,float r,int ink,float border=3)
        {
            Panel(x,y,w+2*border,h+2*border,r+border,K);
            Panel(x,y,w,h,r,ink);
        }
        void E(float x,float y,float rx,float ry,int ink,float a=1)
        {
            if(rx<=0 || ry<=0 || a<=0) return;
            int k=mesh.currentVertCount;
            int n=(rx+ry)*scale>50?28:16;
            var tone=Color(ink,a);
            for(int i=0;i<n;i++) {
                float theta=i*Tau/n;
                V(P(x+rx*Cos(theta),y+ry*Sin(theta)),tone);
            }
            for(int i=1;i<n-1;i++) mesh.AddTriangle(k,k+i,k+i+1);
        }
        void Dot(float x,float y,float r,int ink,float a=1) => E(x,y,r,r,ink,a);
        void Ball(float x,float y,float r,int ink,int dark,float edge=3)
        {
            Dot(x,y,r+edge,K); Dot(x,y,r,dark);
            E(x-r*.11f,y-r*.17f,r*.85f,r*.78f,ink);
            E(x-r*.36f,y-r*.51f,r*.26f,r*.135f,White,.96f);
            Dot(x+r*.61f,y+r*.23f,r*.079f,White);
        }
        void Arc(float x,float y,float rx,float ry,float start,float end,float w,int ink,float a=1)
        {
            if(a<=0 || w<=0) return;
            int n=Clamp(CeilToInt(Abs(end-start)*Max(rx,ry)/11),6,54);
            int k=mesh.currentVertCount;
            var tone=Color(ink,a);
            for(int i=0;i<=n;i++) {
                float t=Lerp(start,end,i/(float)n),dx=Cos(t),dy=Sin(t);
                V(P(x+rx*dx,y+ry*dy),tone);
                V(P(x+(rx-w)*dx,y+(ry-Min(w,ry))*dy),tone);
                if(i==0) continue;
                mesh.AddTriangle(k,k+1,k+2); mesh.AddTriangle(k+2,k+1,k+3);
                k+=2;
            }
        }
        void Glow(float x,float y,float rx,float ry,int ink,float alpha)
        {
            if(alpha<=0) return;
            int k=mesh.currentVertCount;
            var clear=Color(ink,0);
            V(P(x,y),Color(ink,alpha));
            for(int i=0;i<20;i++) {
                float angle=i*Tau/20;
                V(P(x+rx*Cos(angle),y+ry*Sin(angle)),clear);
            }
            for(int i=1;i<=20;i++) mesh.AddTriangle(k,k+i,k+(i%20)+1);
        }
        void Spark(float x,float y,float r,int ink,float a=1)
        {
            if(r<=.1f || a<=0) return;
            float d=r*.19f;
            Q(x,y-r,x+d,y,x,y+r,x-d,y,ink,a);
            Q(x-r*.76f,y,x,y-d,x+r*.76f,y,x,y+d,ink,a);
        }
        void Star(float x,float y,float radius,int ink,float phase=0)
        {
            int k=mesh.currentVertCount;
            var tone=Color(ink);
            V(P(x,y),tone);
            for(int i=0;i<10;i++) {
                float t=i*PI/5+phase,r=i%2==0?radius:.54f*radius;
                V(P(x+r*Sin(t),y-r*Cos(t)),tone);
            }
            for(int i=1;i<=10;i++) mesh.AddTriangle(k,k+i,k+(i%10)+1);
        }
        void Bulb(float x,float y,float r,int ink,bool lit)
        {
            if(lit) Glow(x,y,r*4,r*4,ink,.68f);
            Dot(x,y,r+2,K);
            Dot(x,y,r,lit?ink:Navy);
            E(x-r*.22f,y-r*.33f,r*.45f,r*.25f,White,lit?.98f:.54f);
        }
        void DrawWheel(float x,float y,float r,float speed=1)
        {
            Dot(x,y,r+2,K);
            Dot(x,y,r*.78f,Navy);
            Dot(x,y,r*.54f,K);
            Dot(x,y,r*.39f,Gold);
            float a=Time*speed*7f;
            for(int i=0;i<3;i++) Dot(x+r*.67f*Cos(a+i*Tau/3),y+r*.67f*Sin(a+i*Tau/3),r*.10f,Slate);
        }
        const int Slate=0x9cafe6;
    }
}

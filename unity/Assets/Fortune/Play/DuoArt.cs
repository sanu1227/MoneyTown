using UnityEngine;
using UnityEngine.UI;
using static Sillyeok.Board;

namespace Sillyeok
{
    // A cut-paper crest is a single UI mesh. Draw in a 160-square design space
    // so the same mark works on the cord, the scorebook and a printed page.
    internal readonly struct DuoArt
    {
        readonly VertexHelper mesh;
        readonly float scale;
        readonly byte opacity;
        const int Gold=0xffad13, Orange=0xee5c15, Raspberry=0xe10741, Grape=0x7922c2,
                  Blue=0x1a61c7, Sky=0x91edff, Petal=0xff3b8a;
        public DuoArt(VertexHelper output,float size,byte alpha)
        {
            mesh=output;
            scale=size/160;
            opacity=alpha;
        }

        public void Draw(int kind)
        {
            switch(kind) {
                case Duo.Mallet:
                    Gong(new Vector2(-5,-5),46);
                    Hammer();
                    break;
                case Duo.Powder:
                    Fan(false);
                    Hammer();
                    break;
                case Duo.Parcel:
                    Wings();
                    Package();
                    break;
                case Duo.Plum:
                    Fan(true);
                    Gong(new Vector2(0,12),34);
                    Flower(new Vector2(0,12),20);
                    break;
                case Duo.Dawn:
                    Wings();
                    Gong(new Vector2(0,4),38);
                    Glint(new Vector2(24,-21),20);
                    break;
                case Duo.Gale:
                    Wings();
                    Fan(false,.76f);
                    Flower(new Vector2(0,-5),14);
                    break;
            }
        }

        void Point(Vector2 p,int color)
        {
            var tint=new Color32((byte)(color>>16),(byte)(color>>8),(byte)color,opacity);
            mesh.AddVert(new Vector2(p.x,-p.y)*scale,tint,Vector2.zero);
        }

        void Quad(Vector2 a,Vector2 b,Vector2 c,Vector2 d,int tint)
        {
            int i=mesh.currentVertCount;
            Point(a,tint);
            Point(b,tint);
            Point(c,tint);
            Point(d,tint);
            mesh.AddTriangle(i,i+1,i+2);
            mesh.AddTriangle(i,i+2,i+3);
        }

        // All disks of a crest share the same unit circle.
        static readonly Vector2[] circle=Circle();
        static Vector2[] Circle()
        {
            var unit=new Vector2[28];
            for(int i=0;i<unit.Length;i++) {
                float a=2*Mathf.PI*i/unit.Length;
                unit[i]=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
            }
            return unit;
        }
        void Disk(Vector2 p,float r,int tint)
        {
            int n=mesh.currentVertCount;
            for(int i=0;i<circle.Length;i++) {
                Point(p+circle[i]*r,tint);
                if(i>=2) mesh.AddTriangle(n,n+i-1,n+i);
            }
        }

        void Box(Vector2 p,Vector2 u,float w,float h,int tint)
        {
            var x=w*u;
            var y=h*new Vector2(-u.y,u.x);
            Quad(p-x-y,p+x-y,p+x+y,p-x+y,tint);
        }

        void Gong(Vector2 p,float r)
        {
            Disk(p,r,Ink);
            Disk(p,r*.88f,Blue);
            Disk(p,r*.77f,Sky);
            Disk(p,r*.70f,Ink);
            Disk(p,r*.60f,Orange);
            Disk(p+new Vector2(0,-.06f*r),r*.52f,Sun);
            Disk(p,r*.28f,Ink);
            Disk(p,r*.19f,Gold);
            Disk(p+new Vector2(-.08f,-.09f)*r,r*.105f,White);
        }

        void Hammer()
        {
            Vector2 u=new Vector2(.80f,-.60f),v=new Vector2(.60f,.80f);
            var p=new Vector2(24,9);
            var h=p-45*u;
            Box(h,u,54,11,Ink);
            Box(h,u,49,6,Raspberry);
            Box(h-3*v,u,49,2,Sun);
            Box(p,v,37,25,Ink);
            Box(p,v,31,19,Orange);
            Box(p+4*u,v,31,11,Gold);
            Box(p+12*u,v,30,3,Milk);
            for(int side=-1;side<=1;side+=2) {
                Box(p+22*side*v,v,7,21,Ink);
                Box(p+22*side*v,v,4,19,Raspberry);
            }
            Glint(p+u*28+v*9,15);
        }

        void Wings()
        {
            // Separated tips make the crane recognizable at half resolution.
            for(int side=-1;side<=1;side+=2) {
                var root=new Vector2(side*14,17);
                for(int i=2;i>=0;i--) {
                    var tip=new Vector2(side*(78-i*6),-51+i*27);
                    var bend=new Vector2(side*(51-i*3),-22+i*18);
                    var heel=new Vector2(side*(67-i*8),-7+i*21);
                    Quad(root+Vector2.up*31,bend,tip,heel,Ink);
                    Quad(root+Vector2.down*14,root+Vector2.up*31,heel,heel+new Vector2(-side*13,12),Ink);
                    var edge=heel+new Vector2(-side*6,-4);
                    Quad(root+Vector2.up*25,bend+Vector2.down*6,tip+new Vector2(-side*8,15),edge,Milk);
                    Quad(root+Vector2.down*10,root+Vector2.up*19,edge,heel+new Vector2(-side*15,6),Grape);
                    Quad(root+Vector2.down*3,root+Vector2.up*19,edge,heel+new Vector2(-side*15,1),0xe3c5ff);
                }
            }
        }

        void Package()
        {
            var p=new Vector2(0,16);
            var u=new Vector2(.99f,-.14f);
            var v=new Vector2(.14f,.99f);
            Box(p,u,40,31,Ink);
            Box(p,u,34,25,0xb21337);
            Box(p-5*v,u,34,19,0xff3947);
            Box(p-20*v,u,44,13,Ink);
            Box(p-20*v,u,38,7,Gold);
            Box(p,u,10,26,Ink);
            Box(p,u,6,26,Sun);
            for(int side=-1;side<=1;side+=2) {
                var knot=p-40*v+side*u*15;
                Disk(knot,15,Ink);
                Disk(knot,9,Raspberry);
                Disk(knot+Vector2.up*3,4,Milk);
            }
            Disk(p-34*v,13,Ink);
            Disk(p-34*v,8,Sun);
            Glint(p+u*21,12);
        }

        void Glint(Vector2 p,float r)
        {
            Quad(p+Vector2.left*r,p+Vector2.up*r*.27f,p+Vector2.right*r,p+Vector2.down*r*.27f,White);
            Quad(p+Vector2.up*r,p+Vector2.right*r*.3f,p+Vector2.down*r,p+Vector2.left*r*.3f,White);
        }

        void Flower(Vector2 p,float r)
        {
            for(int edge=0;edge<=1;edge++) for(int i=0;i<5;i++) {
                var dir=circle[(int)(i*5.6f+21.5f)%circle.Length];
                Disk(p+dir*(r*.68f),r*(edge==0?.66f:.46f),edge==0?Ink:Petal);
            }
            Disk(p,.41f*r,Gold);
            Disk(p,.24f*r,Milk);
        }

        static Vector2 Spoke(int i) => circle[(i+16)%circle.Length];

        void Fan(bool blue,float factor=1)
        {
            var p=new Vector2(0,31*factor);
            float r=77*factor;
            for(int i=0;i<10;i++) {
                var a=Spoke(i)*r;
                var b=Spoke(i+1)*r;
                int fill=blue?(i%2==0?Aqua:Sky):(i%2==0?Sun:Milk);
                Quad(p,p+a,p+b,p,Ink);
                Quad(p+a*.11f,p+Vector2.Lerp(a,b,.08f)*.93f,
                     p+Vector2.Lerp(a,b,.92f)*.93f,p+b*.11f,fill);
                Quad(p+a*.78f,p+a*.92f,p+b*.92f,p+b*.78f,blue?Blue:Raspberry);
                Quad(p,p+a*.54f,p+b*.54f,p,Ink);
                var ray=(a+b)*.5f;
                var edge=new Vector2(-ray.y,ray.x)*.025f;
                Quad(p-edge,p+ray*.55f-edge,p+ray*.55f+edge,p+edge,Gold);
            }
            Disk(p,12*factor,Ink);
            Disk(p,6*factor,Gold);
        }
    }
}

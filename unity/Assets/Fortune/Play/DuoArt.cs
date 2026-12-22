using UnityEngine;
using UnityEngine.UI;
using static Sillyeok.Board;

namespace Sillyeok
{
    internal enum ParkProp
    {
        Token=Duo.Count, Capsule, Rebound, Refill, Kernel, Lid, Cup, Vinyl, GoldenTicket, StarCandy,
        // In the same order as Roster.Seals.
        Mirror, FirstAid, Lightning, Hearts, Gift, Apple, Count
    }

    // Single UI mesh for a pair of props or an airborne item. The ticket
    // colors, material and outlines need to hold up at 800x450 too.
    internal readonly partial struct DuoArt
    {
        readonly VertexHelper mesh;
        readonly Vector2 scale;
        readonly byte opacity;
        const int Gold=0xffad13, Orange=0xe06c0a, Raspberry=0xc90e38, Grape=0x7922c2,
                  Blue=0x1756cb, Sky=0x97ebff, Ruby=0xff2547;
        public DuoArt(VertexHelper output,Rect rect,byte alpha,float width=160,float height=160)
        {
            mesh=output;
            scale=new Vector2(rect.width/width,-rect.height/height);
            opacity=alpha;
        }

        public void Draw(int kind)
        {
            if(kind>=(int)ParkProp.Mirror && kind<(int)ParkProp.Count) {
                Stamp((ParkProp)kind);
                return;
            }
            switch(kind) {
                case Duo.MalletBeat:
                    Tambourine(new Vector2(-22,-13),51);
                    Hammer(new Vector2(33,13),.96f);
                    break;
                case Duo.PopSmash:
                    Popcorn(new Vector2(-21,-6),.96f);
                    Hammer(new Vector2(35,12),.96f);
                    break;
                case Duo.WhistleHammer:
                    Whistle(new Vector2(-38,-9));
                    Hammer(new Vector2(35,12),.93f);
                    break;
                case Duo.PopBeat:
                    Popcorn(new Vector2(-20,-6),.95f);
                    Tambourine(new Vector2(30,22),44);
                    break;
                case Duo.WhistleBeat:
                    Tambourine(new Vector2(21,19),53);
                    Whistle(new Vector2(-39,-14));
                    break;
                case Duo.PopWhistle:
                    Popcorn(new Vector2(20,15),.92f);
                    Whistle(new Vector2(-40,-13));
                    break;
                case (int)ParkProp.Token: Token(); break;
                case (int)ParkProp.Capsule: CapsuleTop(); CapsuleBase(); break;
                case (int)ParkProp.Rebound: Vinyl(Ruby); break;
                case (int)ParkProp.Refill: Vinyl(0x21e0a5); break;
                case (int)ParkProp.Kernel: Kernel(Vector2.zero,74); break;
                case (int)ParkProp.Lid: CapsuleTop(); break;
                case (int)ParkProp.Cup: CapsuleBase(); break;
                case (int)ParkProp.Vinyl: Vinyl(Sun); break;
                case (int)ParkProp.GoldenTicket: GoldenTicket(); break;
                case (int)ParkProp.StarCandy: StarCandy(); break;
            }
        }

        void Point(Vector2 p,int color)
        {
            var tint=new Color32((byte)(color>>16),(byte)(color>>8),(byte)color,opacity);
            mesh.AddVert(Vector2.Scale(p,scale),tint,Vector2.zero);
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

        static readonly Vector2[] circle=Directions(24);
        static readonly Vector2[] star=Directions(10);
        static Vector2[] Directions(int count)
        {
            var unit=new Vector2[count];
            for(int i=0;i<count;i++) {
                float a=2*Mathf.PI*i/count;
                unit[i]=new Vector2(Mathf.Sin(a),-Mathf.Cos(a));
            }
            return unit;
        }

        void Disk(Vector2 p,float r,int tint,int stride=1)
        {
            int n=mesh.currentVertCount;
            for(int i=0;i<circle.Length;i+=stride) {
                Point(p+circle[i]*r,tint);
                if(i>=2*stride) mesh.AddTriangle(n,mesh.currentVertCount-2,mesh.currentVertCount-1);
            }
        }

        void Box(Vector2 p,Vector2 u,float w,float h,int tint)
        {
            var x=w*u;
            var y=h*new Vector2(-u.y,u.x);
            Quad(p-x-y,p+x-y,p+x+y,p-x+y,tint);
        }

        void Emblem(Vector2 p,float r,int tint)
        {
            int root=mesh.currentVertCount;
            Point(p,tint);
            for(int i=0;i<10;i++) Point(p+star[i]*(i%2==0?r:r*.51f),tint);
            for(int i=0;i<10;i++) mesh.AddTriangle(root,root+1+i,root+1+(i+1)%10);
        }

        void Glint(Vector2 p,float r)
        {
            Quad(p+Vector2.left*r,p+Vector2.up*r*.27f,p+Vector2.right*r,p+Vector2.down*r*.27f,White);
            Quad(p+Vector2.up*r,p+Vector2.right*r*.3f,p+Vector2.down*r,p+Vector2.left*r*.3f,White);
        }

        void Token()
        {
            var p=Vector2.zero;
            Disk(p,78,Ink);
            Disk(p,69,Orange);
            p.y=-5;
            Disk(p,64,Sun);
            Disk(p,54,Orange);
            Disk(p,48,Gold);
            Emblem(p,46,Ink);
            Emblem(p,32,Sun);
            Glint(new Vector2(-36,-40),18);
        }

        void Tambourine(Vector2 p,float r)
        {
            for(int i=0;i<24;i+=4) {
                var at=p+circle[i]*(.82f*r);
                Disk(at,.24f*r,Ink,3);
                Disk(at,.15f*r,Sky,3);
            }
            Disk(p,r*.86f,Ink);
            Disk(p,r*.73f,Blue);
            Emblem(p,r*.65f,Ink);
            Emblem(p,r*.54f,Sun);
            Glint(p+r*new Vector2(-.39f,-.41f),.25f*r);
        }

        void Hammer(Vector2 p,float f)
        {
            var u=new Vector2(.80f,-.60f);
            var v=new Vector2(.60f,.80f);
            var h=p-(52*f)*u;
            Box(h,u,47*f,12*f,Ink);
            Box(h,u,42*f,6*f,Blue);
            Box(h-3*f*v,u,40*f,1.6f,Sky);
            var joint=p-13*f*v;
            var face=p+14*f*v;
            Disk(joint,34*f,Ink);
            Box(p,v,15*f,34*f,Ink);
            Disk(joint,27*f,Ruby);
            Box(p,v,15*f,27*f,Raspberry);
            Box(joint+19*f*u,v,17*f,4*f,Milk);
            Disk(face,33*f,Ink);
            Disk(face,26*f,Ruby);
            Emblem(face,23*f,Sun);
            Glint(p-33*f*v-14*f*u,13*f);
        }

        void Whistle(Vector2 p)
        {
            // The silver safety whistle sits above the second prop.
            var axis=new Vector2(.8f,-.6f);
            var up=new Vector2(-.6f,-.8f);
            var mouth=p+axis*32+up*11;
            Box(mouth,axis,30,16,Ink);
            Disk(p,36,Ink);
            Box(mouth,axis,25,9,Milk);
            Box(mouth-up*6,axis,25,3,0xb4a3fc);
            Disk(p,29,Milk);
            Disk(p,23,Grape);
            Disk(p,13,Ink);
            Disk(p,7,0xd4afff);
            Box(mouth-axis*8+up*5,axis,6,7,Ink);
            Glint(p+new Vector2(-14,-17),13);
            for(int i=-1;i<=1;i++) {
                var dir=new Vector2(.45f*i,-1).normalized;
                var ray=p+dir*(i==0?53:48);
                Box(ray,dir,12,6,Ink);
                Box(ray,dir,8,3,Sun);
            }
        }

        void Kernel(Vector2 p,float r,int stride=2)
        {
            for(int layer=0;layer<2;layer++) {
                float lobe=(layer==0?.55f:.41f)*r;
                int tint=layer==0?Ink:Milk;
                Disk(p+r*new Vector2(-.06f,-.41f),lobe,tint,stride);
                Disk(p+r*new Vector2(-.43f,.16f),lobe,tint,stride);
                Disk(p+r*new Vector2(.43f,.08f),lobe,tint,stride);
                Disk(p+r*new Vector2(.12f,.38f),lobe,tint,stride);
            }
            Disk(p+new Vector2(.09f,.23f)*r,.28f*r,Gold,3);
            Disk(p,.23f*r,Sun,3);
        }

        void Popcorn(Vector2 p,float f)
        {
            for(int i=-1;i<=1;i++)
                Kernel(p+new Vector2(i*25,-35+13*Mathf.Abs(i))*f,24*f);
            Vector2 L(float x,float y) => p+new Vector2(x,y)*f;
            Quad(L(-55,-16),L(55,-16),L(39,63),L(-39,63),Ink);
            Quad(L(-46,-8),L(46,-8),L(32,55),L(-32,55),Ruby);
            for(int side=-1;side<=1;side+=2)
                Quad(L(side*12,-8),L(side*30,-8),L(side*21,55),L(side*8,55),Milk);
            Box(L(0,-9),Vector2.right,57*f,10*f,Ink);
            Box(L(0,-9),Vector2.right,50*f,4*f,Sun);
        }

        void Half(Vector2 p,float r,bool upper,int tint)
        {
            int n=mesh.currentVertCount,start=upper?18:6;
            for(int i=0;i<=12;i++) {
                Point(p+circle[(start+i)%24]*r,tint);
                if(i>=2) mesh.AddTriangle(n,n+i-1,n+i);
            }
        }

        void CapsuleTop()
        {
            var p=Vector2.zero;
            Half(p,78,true,Ink);
            Half(p,68,true,0x168fec);
            Half(p,58,true,Sky);
            Emblem(new Vector2(4,-17),40,Ink);
            Emblem(new Vector2(4,-17),30,Sun);
            Disk(new Vector2(-32,-37),11,White,2);
        }

        void CapsuleBase()
        {
            var p=Vector2.zero;
            Half(p,78,false,Ink);
            Half(p,68,false,Raspberry);
            Half(p,56,false,Ruby);
            Box(p,Vector2.right,78,9,Ink);
            Box(p,Vector2.right,70,3,Milk);
            Disk(p,20,Ink,2);
            Disk(p,12,Gold,2);
            Glint(new Vector2(37,28),13);
        }

        void Vinyl(int band)
        {
            var p=Vector2.zero;
            Disk(p,78,Ink);
            Disk(p,70,band);
            Disk(p,63,Ink);
            Disk(p,53,0x4b4970);
            Disk(p,48,Ink);
            for(int i=0;i<24;i+=12)
                Quad(circle[i+2]*37,circle[i+3]*59,circle[i+5]*59,circle[i+4]*37,Milk);
            Disk(p,38,band);
            Disk(p,21,Ink);
            Disk(p,11,Milk);
            Glint(new Vector2(-41,-39),12);
        }
    }
}

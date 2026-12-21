using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    // Use the same ink as the pass shown before the fight. One pooled
    // drawing replaces the ordinary back splash. The front hit stays small.
    internal readonly partial struct DuoArt
    {
        internal const int FirstSeal=PartImpact.First+NightRecipe.End+1;

        void SealBurst(int seal,Vector2 u,float t)
        {
            float travel=t*(2-t),shrink=1-.63f*t;
            if(seal==0) { MirrorBreak(u,travel,shrink); return; }
            if(seal==2) { LiveWire(u,travel,shrink); return; }
            // The other four seals heal. Keep their silhouettes upright
            // even if the player has just tossed a gift over their shoulder.
            float lift=(1-travel)*37;
            for(int k=0;k<2;k++) {
                float side=k==0?-1:1;
                float x=side*(88+33*travel);
                var p=new Vector2(x,-102+lift+k*19);
                float size=(k==0?28:23)*shrink;
                switch(seal) {
                    case 1: AidPatch(p,size,side*(.37f-.55f*travel)); break;
                    case 3:
                        Heart(p,size+4,Ink);
                        Heart(p,size,k==0?Jam:0xff75af);
                        Glint(p-size*new Vector2(.47f,.31f),.34f*size);
                        break;
                    case 4: PrizeBow(p,size,side,travel); break;
                    case 5: SorryApple(p,size,side,travel); break;
                }
                var gleam=new Vector2(side*(118+15*travel),12-51*travel+k*33);
                Glint(gleam,17*shrink);
                float sweep=side*(1.6f-.37f*travel);
                InkArc(Vector2.zero,Vector2.right,96+travel*34,52+travel*23,
                    1.55f+sweep*.18f,sweep,9*shrink,StampInk[seal],12);
                InkArc(Vector2.zero,Vector2.right,96+travel*34,52+travel*23,
                    1.55f+sweep*.18f,sweep,4*shrink,Milk,12);
            }
        }

        void MirrorBreak(Vector2 u,float travel,float shrink)
        {
            float radius=78+travel*62;
            for(int i=0;i<2;i++) {
                float spin=.26f+travel*.57f+i*Mathf.PI;
                InkArc(Vector2.zero,u,radius,radius*.87f,spin,2.42f,12*shrink,Ink);
                InkArc(Vector2.zero,u,radius,radius*.87f,spin,2.42f,8*shrink,Electric);
                InkArc(Vector2.zero,u,radius,radius*.87f,spin,2.42f,3*shrink,White);
            }
            for(int i=0;i<7;i++) {
                var ray=UnitTurn(u,i*(Mathf.PI*2/7)-.21f);
                var across=new Vector2(-ray.y,ray.x);
                float r=(i%2==0?102:72)+travel*54;
                var p=ray*r;
                var longSide=UnitTurn(ray,(i%2==0?.42f:-.60f)*travel);
                var a=longSide*((i%2==0?40:31)*shrink);
                var b=new Vector2(-longSide.y,longSide.x)*(18*shrink);
                Quad(p-a,p-b,p+a,p+b*.59f,Ink);
                Quad(p-a*.76f,p-b*.73f,p+a*.85f,p+b*.41f,StampInk[0]);
                Triangle(p-b*.7f,p+a*.79f,p+b*.27f,Electric);
                Triangle(p-b*.69f,p-a*.67f,p-a*.2f,White);
                if(i%2==0) Glint(p+across*19,15*shrink);
            }
        }

        void LiveWire(Vector2 u,float travel,float shrink)
        {
            InkFlare(Vector2.zero,u,101*shrink,9,StampInk[2]);
            InkFlare(Vector2.zero,u,83*shrink,9,Sun);
            for(int i=0;i<5;i++) {
                var dir=UnitTurn(u,i*(Mathf.PI*2/5)-.44f+travel*.12f);
                var side=new Vector2(-dir.y,dir.x)*(i%2==0?1:-1);
                float radius=(i%2==0?152:124)+39*travel;
                var start=dir*(22+28*travel);
                var end=dir*radius+side*(i%2==0?25:-14);
                var middle=dir*(radius*.56f);
                for(int pass=0;pass<3;pass++) {
                    float width=(pass==0?19:pass==1?13:6)*shrink;
                    int pen=pass==0?Ink:pass==1?Sun:White;
                    var elbow=middle+side*22;
                    var turn=middle-side*18;
                    Quad(start,elbow+dir*width,elbow-dir*width,start-side*width,pen);
                    Quad(turn-dir*width,elbow-dir*width,elbow+dir*width,turn+dir*width,pen);
                    Triangle(turn-dir*width,turn+dir*width,end,pen);
                }
                if(i%2==0) Glint(end,16*shrink);
            }
        }

        void AidPatch(Vector2 p,float r,float angle)
        {
            var u=UnitTurn(Vector2.right,angle);
            var v=new Vector2(-u.y,u.x);
            for(int k=0;k<3;k++) {
                float w=r*(k==0?1.12f:k==1?1:.74f);
                int pen=k==0?Ink:k==1?Mint:StampInk[1];
                Box(p,u,w,w*.39f,pen);
                Box(p,v,w,w*.39f,pen);
            }
            Box(p,u,r*.52f,r*.11f,White);
            Box(p,v,r*.52f,r*.11f,White);
        }

        void PrizeBow(Vector2 p,float r,float side,float travel)
        {
            var x=UnitTurn(Vector2.right,side*(travel*.48f-.19f));
            var y=new Vector2(-x.y,x.x);
            var lid=p-y*(.64f+travel*.55f)*r;
            for(int sign=-1;sign<=1;sign+=2) {
                var loop=lid+(x*sign-y)*(.38f*r);
                Disk(loop,.47f*r,Ink,3);
                Disk(loop,.35f*r,Sun,3);
                Disk(loop,.16f*r,StampInk[4],3);
            }
            Box(p,x,r,r*.76f,Ink);
            Box(p,x,r*.85f,r*.64f,Grape);
            Box(p,x,r*.18f,r*.64f,Sun);
            Box(lid,x,r*1.14f,r*.34f,Ink);
            Box(lid,x,r,r*.19f,Gold);
            Emblem(p+side*x*r*1.4f,10,Sun);
        }

        void SorryApple(Vector2 p,float r,float side,float travel)
        {
            p.y-=100*travel*(1-travel);
            var x=UnitTurn(Vector2.right,side*(.6f*travel-.33f));
            var y=new Vector2(-x.y,x.x);
            Box(p-y*r*.85f,x*.36f+y*.94f,r*.1f,r*.58f,Ink);
            var leaf=p+(x*.46f-y*1.13f)*r;
            var up=(x*.47f-y*.29f)*r;
            var across=(x*.18f+y*.24f)*r;
            Quad(leaf-up,leaf+across,leaf+up,leaf-across,Ink);
            Quad(leaf-up*.75f,leaf+across*.79f,leaf+up*.78f,leaf-across*.75f,0x9afa48);
            for(int layer=0;layer<2;layer++) {
                float size=(layer==0?.74f:.63f)*r;
                int pen=layer==0?Ink:Ruby;
                Disk(p+x*(r*.34f),size,pen,2);
                Disk(p-x*(r*.34f),size,pen,2);
                Disk(p+y*(r*.25f),size,pen,2);
            }
            Disk(p-(x+y)*r*.38f,.20f*r,Milk,3);
        }
    }
}

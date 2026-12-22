using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    // Two pooled drawings per hit. The large silhouette and debris go behind
    // the cast. Only the small contact mark ever crosses a character.
    internal readonly partial struct DuoArt
    {
        const int Mint=0x4cffcf, Electric=0x41dfff, Jam=0xfb3069, Plum=0x6720c5;
        static readonly int[] GroundInk={0xe91d39,0x006ddd,0xf55216,0x9326ee,0xe75228,0x782fc9,0xca103e,0x009475,0xc92d6b};
        internal const int RivalCandy=0xff99bd;
        static readonly int[] PaperInk={0xffdf21,Electric,0xffcd37,0xf8a3ff,0xffdb44,0xb07eff,0xff690e,Mint,RivalCandy};

        static Vector2 UnitTurn(Vector2 u,float rad)
        {
            float c=Mathf.Cos(rad),s=Mathf.Sin(rad);
            return new Vector2(c*u.x-s*u.y,s*u.x+c*u.y);
        }

        // Tapered strip with an elliptical middle. No separate UI objects
        // for the individual dashes of a speed line or a wave.
        void InkArc(Vector2 origin,Vector2 u,float rx,float ry,float from,float sweep,float width,int pen,int divisions=14)
        {
            int start=mesh.currentVertCount;
            Vector2 v=new Vector2(-u.y,u.x);
            for(int i=0;i<=divisions;i++) {
                float t=(float)i/divisions,a=from+sweep*t;
                Vector2 x=u*Mathf.Cos(a),y=v*Mathf.Sin(a);
                float w=width*(.06f+3.76f*t*(1-t));
                var mid=origin+x*rx+y*ry;
                Point(mid+(x+y)*w,pen);
                Point(mid-(x+y)*w,pen);
                if(i==0) continue;
                int top=start+2*i;
                mesh.AddTriangle(top-2,top-1,top);
                mesh.AddTriangle(top-1,top+1,top);
            }
        }

        void PaperRay(Vector2 p,Vector2 u,float length,float width,int tint)
        {
            Vector2 cross=new Vector2(-u.y,u.x)*width;
            var neck=p+u*(length*.26f);
            Quad(p,neck-cross,p+u*length,neck+cross,tint);
        }

        // The contact flash uses one closed fan at each ink weight. Identical
        // vertices at all frame rates keep the panel still during hit stop.
        void InkFlare(Vector2 p,Vector2 u,float radius,int points,int pen)
        {
            int k=mesh.currentVertCount;
            Point(p,pen);
            int sides=2*points;
            for(int j=0;j<sides;j++) {
                float r=(j&1)!=0?.37f:j%6==0?1:j%4==0?.8f:.64f;
                Vector2 dir=UnitTurn(u,j*Mathf.PI/points);
                Point(p+radius*r*(dir+.13f*u),pen);
            }
            for(int j=0;j<sides;j++) mesh.AddTriangle(k,k+j+1,k+(j+1)%sides+1);
        }

        void ContactFlash(int style,Vector2 u,float t)
        {
            int hue=PaperInk[style];
            float r=1-t*t;
            Vector2 c=Vector2.zero;
            if(style>=7) {
                // Healing draws up and out, even when a rival stole it.
                float d=42*r;
                for(int i=0;i<3;i++) {
                    int color=i==0?Ink:i==1?White:hue;
                    float arm=d*(1-i*.13f),w=d*(.51f-i*.12f);
                    Box(c,Vector2.right,arm,w,color);
                    Box(c,Vector2.up,arm,w,color);
                }
                return;
            }
            float radius=(69+11*Mathf.Sin(t*Mathf.PI))*r;
            int points=style==3?6:style==2?9:8;
            InkFlare(c,u,radius,points,Ink);
            InkFlare(c,u,radius*.86f,points,GroundInk[style]);
            InkFlare(c,u,radius*.66f,points,hue);
            InkFlare(c,u,radius*.47f,points,White);
            if(style==0 || style==4) {
                Emblem(c,27*r,Ink);
                Emblem(c,21*r,Sun);
                Glint(c-Vector2.one*6*r,10*r);
            } else if(style==2) Kernel(c,24*r);
            else if(style==3 || style==6) {
                var slant=UnitTurn(u,.93f);
                PaperRay(c-slant*42*r,slant,109*r,12*r,White);
            } else Glint(c,43*r);
        }

        // The ink dots are printed on the far side of the impact, never
        // over an eye, number or floor marker.
        void OffsetInk(Vector2 u,float radius,int color)
        {
            Vector2 v=new Vector2(-u.y,u.x);
            for(int i=-3;i<=3;i++) for(int j=0;j<4;j++) {
                float size=6.9f-.82f*Mathf.Abs(i)-1.22f*j;
                if(size<1.8f) continue;
                var p=u*(radius+j*16-Mathf.Abs(i)*7)+v*(i*17+(j%2)*8);
                Disk(p,size,color,3);
            }
        }

        // The label rail and the printed slash share this centre line.
        static Vector2 CutAxis(Vector2 u,bool claws) => UnitTurn(u,claws?.76f:1.05f);
        static float CutReach(float travel) => 84+48*travel;
        static Vector2 CutStart(Vector2 u,Vector2 cut,float travel) =>
            u*(travel*42)-cut*(CutReach(travel)*1.11f);

        internal static Rect CutBounds(Vector2 center,Vector2 u,bool claws,float travel,float size)
        {
            var cut=CutAxis(u,claws);
            var start=center+CutStart(u,cut,travel)*size;
            var end=start+cut*(CutReach(travel)*size*1.72f*1.35f);
            float margin=(19*(1-.63f*travel)+5)*size;
            return Rect.MinMaxRect(Mathf.Min(start.x,end.x)-margin,Mathf.Min(start.y,end.y)-margin,
                Mathf.Max(start.x,end.x)+margin,Mathf.Max(start.y,end.y)+margin);
        }

        void WhistleKick(Vector2 u,Vector2 v,float t,bool claws)
        {
            int hue=claws?0xff5418:0xc770ff;
            float reach=CutReach(t);
            var cut=CutAxis(u,claws);
            var start=CutStart(u,cut,t);
            for(int j=-1;j<=1;j++) {
                var offset=u*(j*28)+v*(j*14)+start;
                float r=reach*(j==0?1.72f:1.27f);
                float w=(j==0?19:11)*(1-.63f*t);
                PaperRay(offset,cut,r*1.35f,w+5,Ink);
                PaperRay(offset+cut*4,cut,r*1.23f,w+1,hue);
                PaperRay(offset+cut*8,cut,r*1.12f,w*.6f,Milk);
            }
            if(claws) return;
            float a=-1.86f+t*.7f;
            for(int i=0;i<3;i++) {
                float width=i==0?17:i==1?12:6;
                InkArc(-u*12,u,reach*1.32f,reach*1.32f,a+2.62f,3.32f,width,i==0?Ink:i==1?Plum:Mint,21);
            }
        }

        void ChimeWave(Vector2 u,float t,bool record)
        {
            float phase=record?-2.3f:-2.52f;
            for(int j=0;j<3;j++) {
                float radius=48+j*33+t*49;
                float w=(11-j*2)*(1-.55f*t);
                var center=u*(record?0:-10-j*10);
                int color=record?0xda87ff:Electric;
                for(int i=0;i<3;i++)
                    InkArc(center,u,radius*(record?1:.83f),radius,phase,record?5.4f:5.04f,
                        w*(i==0?1.47f:i==1?1:.42f),i==0?Ink:i==1?color:White,18);
            }
            if(record) return;
            for(int j=0;j<3;j++) {
                var p=UnitTurn(u,(j-1)*1.38f+3.2f)*(140+t*39);
                float h=j==1?17:14;
                var stick=UnitTurn(Vector2.down,.19f);
                Box(p+stick*h,stick,h+2,4,Ink);
                Box(p+stick*h,stick,h,2,White);
                Disk(p,10,Ink,2); Disk(p,6,Mint,2);
                var tail=UnitTurn(Vector2.right,.47f);
                Box(p+stick*(h*2-2)+tail*6,tail,10,5,Ink);
                Box(p+stick*(h*2-2)+tail*6,tail,8,3,Mint);
            }
        }

        void KettleBurst(Vector2 u,float t)
        {
            // Pop a crown of kernels above and behind the struck figure.
            for(int i=0;i<7;i++) {
                Vector2 ray=UnitTurn(u,(i-3)*.85f);
                float speed=68+i%3*10;
                float arc=t*t*154-(i%2==0?103:151)*t;
                Vector2 p=ray*((i%2==0?116:82)+speed*t)+Vector2.up*arc;
                float r=(i%2==0?19:26)*(1-.43f*t);
                var q=p-ray*27;
                PaperRay(q-ray*34,ray,42,8,Ink);
                PaperRay(q-ray*29,ray,33,4,Sun);
                Kernel(p,r);
                var piece=UnitTurn(ray,t*5);
                var stripe=p+UnitTurn(ray,1.57f)*(r+7);
                Box(stripe,piece,9,5,Ink);
                Box(stripe,piece,7,3,i%2==0?Ruby:White);
            }
        }

        void StarPunch(Vector2 u,float t,bool coin)
        {
            for(int i=0;i<5;i++) {
                Vector2 ray=UnitTurn(u,(i-2)*.71f);
                float r=(i==2?24:i%2==0?19:13)*(1-.66f*t);
                Vector2 p=ray*(94+t*78)+Vector2.up*(98*t*t-89*t);
                if(coin) {
                    Disk(p,r,Ink,2);
                    Disk(p,r*.81f,Orange,2);
                    Disk(p+Vector2.up*2,r*.68f,Sun,2);
                    Emblem(p,r*.54f,Raspberry);
                } else {
                    Emblem(p,r*1.28f,Ink);
                    Emblem(p,r,Gold);
                    Emblem(p-Vector2.one*(r*.07f),r*.78f,Sun);
                }
                Glint(p+Vector2.one*(-r*.4f),r*.42f);
            }
        }

        // The twisted ends belong to the flying sweet. On contact they
        // peel away behind the receiver, tinted only after the HP changes.
        void CandyFoil(Vector2 p,Vector2 u,float size,int tint,int shade)
        {
            var v=new Vector2(-u.y,u.x);
            Vector2 At(float x,float y) => p+(x*u+y*v)*size;
            Quad(At(-5,-9),At(40,-26),At(40,26),At(-5,9),Ink);
            Quad(At(1,-6),At(36,-20),At(36,20),At(1,6),tint);
            Triangle(At(3,4),At(36,8),At(36,20),shade);
            Quad(At(8,-5),At(36,-16),At(36,-8),At(8,-1),Milk);
            Triangle(At(12,0),At(36,0),At(36,5),Ink);
            Box(p,u,7*size,12*size,Ink);
            Box(p,u,4*size,9*size,Gold);
        }

        void StarCandy()
        {
            CandyFoil(Vector2.left*35,Vector2.left,1,Sun,Orange);
            CandyFoil(Vector2.right*35,Vector2.right,1,Sun,Orange);
            var p=Vector2.zero;
            Disk(p,36,Ink);
            Disk(p,32,Milk);
            Disk(p,28,Raspberry);
            Disk(p-Vector2.up*3,24,Jam);
            Emblem(p,23,Milk);
            Emblem(p,15,Sun);
            Glint(p-new Vector2(16,17),9);
        }

        void SodaSpray(int style,float t)
        {
            bool bad=style==8;
            int hue=PaperInk[style];
            float spread=.42f+.58f*t,fall=1-t*.44f;
            for(int i=0;i<3;i++) {
                float r=55+35*i+27*t;
                InkArc(new Vector2(0,13-54*t),Vector2.right,r,r*.5f,-.13f,3.5f,7*fall,Ink);
                InkArc(new Vector2(0,13-54*t),Vector2.right,r,r*.5f,-.13f,3.5f,4*fall,i==1?White:hue);
            }
            for(int side=-1;side<=1;side+=2) {
                float lift=93*4*t*(1-t);
                var tail=new Vector2(side*(28+99*t),18-lift+26*t*t);
                var direction=UnitTurn(Vector2.right*side,side*(3.8f*t-.52f));
                CandyFoil(tail,direction,1.06f-.37f*t,hue,bad?Raspberry:0x009475);
            }
            for(int i=2;i<6;i++) {
                float x=(i%2==0?1:-1)*(60+(i/2)*25)*spread;
                float y=24+(i%3)*29+102*t;
                var p=new Vector2(x,-y+43);
                float d=fall*(i%2==0?13:10);
                Disk(p,d+3,Ink,2);
                Disk(p,d,hue,2);
                Disk(p-new Vector2(2,3),d*.39f,White,3);
                if(i%3==0) Glint(p+new Vector2(20,-11),16*fall);
                if(bad && i%3==1) {
                    var c=p-Vector2.up*23;
                    var slash=UnitTurn(Vector2.right,.72f);
                    Box(c,slash,13,5,Ink);
                    Box(c,slash,11,3,Jam);
                    Box(c,new Vector2(-slash.y,slash.x),13,4,Ink);
                    Box(c,new Vector2(-slash.y,slash.x),11,2,Jam);
                }
            }
        }

        // Shorten the points that would cross the face. Preserve the
        // opposite rays, and keep the inner and outer ink in the same order.
        void SpareFace(Vector2 edge)
        {
            if(edge==Vector2.zero) return;
            edge.y=-edge.y;
            Vector2 axis=edge/edge.sqrMagnitude;
            var vertex=default(UIVertex);
            for(int i=0;i<mesh.currentVertCount;i++) {
                mesh.PopulateUIVertex(ref vertex,i);
                float d=Vector2.Dot(axis,vertex.position);
                if(d<=.75f) continue;
                vertex.position*=(1-.25f/(1+4*(d-.75f)))/d;
                mesh.SetUIVertex(vertex,i);
            }
        }

        public void ContactArt(int style,Vector2 u,float t,bool front,Vector2 faceEdge=default,int verb=0)
        {
            if(style>=FirstSeal) { SealBurst(style-FirstSeal,u,t); return; }
            if(style>=PartImpact.First) { PartBurst(style-PartImpact.First,u,t); return; }
            if(style<4 && (uint)(verb-5)<4) {
                if(!front) GestureWake(verb,style,u,t);
                else {
                    GestureFlash(verb,style,u,t);
                    SpareFace(faceEdge);
                }
                return;
            }
            if(style>=RivalImpact.First || front) {
                if(style>=RivalImpact.First) RivalBurst(style-RivalImpact.First,u,t,front);
                else ContactFlash(style,u,t);
                if(front) SpareFace(faceEdge);
                return;
            }
            float travel=t*(2-t);
            if(style>=7) { SodaSpray(style,travel); return; }
            Vector2 v=new Vector2(-u.y,u.x);
            int hue=GroundInk[style],paper=PaperInk[style];
            OffsetInk(u,102+24*travel,hue);
            float r=1-t;
            // Broken lightning teeth show the hit direction. Stop short of
            // the points opposite the blow, where the attacker stands.
            for(int i=-4;i<=4;i++) {
                bool hammer=style==0 || style==4;
                if(!hammer && (i%2==0 || style==3 || style==6)) continue;
                float rad=i*.52f+.11f*Mathf.Sin((style+1)*i*7.3f);
                Vector2 ray=UnitTurn(u,rad);
                float length=hammer?(i%2==0?119:86)+(22-6*Mathf.Abs(i))*r:style==2?81:52;
                var root=ray*(19+49*travel);
                float w=(hammer?i%2==0?21:14:9)*r;
                PaperRay(root,ray,length*(1-.6f*t),w+3,Ink);
                PaperRay(root,ray,(length-10)*(1-.6f*t),w,i%2==0?hue:paper);
                if((i&1)==0) PaperRay(root,ray,(length-26)*(1-.6f*t),w*.52f,White);
            }
            switch(style) {
                case 0: case 4: StarPunch(u,t,style==4);break;
                case 1: case 5: ChimeWave(u,travel,style==5);break;
                case 2: KettleBurst(u,t);break;
                default: WhistleKick(u,v,travel,style==6);break;
            }
        }
    }
}

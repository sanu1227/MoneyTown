using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    // The four gestures share a contact point and the crew's ink colours.
    // Only the silhouette changes. All points use screen space, y down.
    internal readonly partial struct DuoArt
    {
        // Closed, clockwise cuts. A fan from the centre keeps every edge
        // sharp down to a 450p window and stays still throughout hit stop.
        static readonly Vector2[] JetCut={
            new Vector2(0,-78),new Vector2(12,-39),new Vector2(38,-60),new Vector2(26,-14),
            new Vector2(52,-23),new Vector2(27,15),new Vector2(38,34),new Vector2(11,29),
            new Vector2(0,57),new Vector2(-12,30),new Vector2(-44,34),new Vector2(-27,12),
            new Vector2(-53,-17),new Vector2(-25,-12),new Vector2(-33,-65),new Vector2(-10,-37)
        };
        static readonly Vector2[] DashCut={
            new Vector2(79,0),new Vector2(23,16),new Vector2(34,36),new Vector2(-12,27),
            new Vector2(-58,48),new Vector2(-34,15),new Vector2(-74,1),new Vector2(-31,-15),
            new Vector2(-59,-47),new Vector2(-10,-27),new Vector2(39,-36),new Vector2(24,-15)
        };
        static readonly Vector2[] PressCut={
            new Vector2(0,-26),new Vector2(28,-52),new Vector2(25,-20),new Vector2(68,-25),
            new Vector2(46,-5),new Vector2(78,3),new Vector2(35,15),new Vector2(55,37),
            new Vector2(14,24),new Vector2(0,59),new Vector2(-14,24),new Vector2(-55,37),
            new Vector2(-35,15),new Vector2(-78,3),new Vector2(-46,-5),new Vector2(-68,-25),
            new Vector2(-25,-20),new Vector2(-28,-52)
        };

        void TicketCut(Vector2[] path,Vector2 u,float width,int color)
        {
            Vector2 v=new Vector2(-u.y,u.x);
            int start=mesh.currentVertCount;
            Point(Vector2.zero,color);
            for(int i=0;i<path.Length;i++) {
                Vector2 p=path[i];
                Point((u*p.x+v*p.y)*width,color);
            }
            for(int i=0;i<path.Length;i++) mesh.AddTriangle(start,start+1+i,start+1+(i+1)%path.Length);
        }

        void GestureFlash(int verb,int style,Vector2 u,float t)
        {
            float r=1-t*t,travel=t*(2-t);
            int tint=GroundInk[style],paper=PaperInk[style];
            var path=verb==6?JetCut:verb==7?DashCut:PressCut;
            Vector2 aim=verb==7?u:Vector2.right;
            for(int i=0;i<4;i++) {
                float weight=i==0?1:i==1?.86f:i==2?.68f:.49f;
                int pen=i==0?Ink:i==1?tint:i==2?paper:White;
                if(verb==5) {
                    // A curved brush stroke wraps around the stamped centre.
                    var axis=UnitTurn(u,-.48f+.86f*travel);
                    InkArc(-axis*9*r,axis,67*r,61*r,-2.27f,4.17f,17*r*weight,pen,15);
                    InkFlare(Vector2.zero,axis,50*r*weight,5,pen);
                } else TicketCut(path,aim,r*weight,pen);
            }
            if(style==0) {
                Emblem(Vector2.zero,23*r,Ink);
                Emblem(Vector2.zero,17*r,Sun);
                Glint(-Vector2.one*5*r,7*r);
            } else if(style==2) Kernel(Vector2.zero,21*r);
            else if(style==3) PaperRay(-u*28*r,u,60*r,10*r,White);
            else Glint(Vector2.zero,29*r);
        }

        void GestureArc(Vector2 p,Vector2 u,float rx,float ry,float start,float sweep,float width,int ink,int paper)
        {
            InkArc(p,u,rx,ry,start,sweep,width,Ink,18);
            InkArc(p,u,rx,ry,start,sweep,width*.78f,ink,18);
            InkArc(p,u,rx,ry,start,sweep,width*.43f,paper,18);
            InkArc(p,u,rx,ry,start,sweep,width*.19f,White,18);
        }

        void GestureSpike(Vector2 from,Vector2 tip,float width,int tint,int paper)
        {
            Vector2 delta=tip-from;
            float length=delta.magnitude;
            if(length<5) return;
            Vector2 u=delta/length;
            PaperRay(from,u,length,width,Ink);
            PaperRay(from+delta*.04f,u,length*.90f,width*.79f,tint);
            PaperRay(from+delta*.08f,u,length*.76f,width*.44f,paper);
            PaperRay(from+delta*.12f,u,length*.55f,width*.23f,White);
        }

        void GestureWake(int verb,int style,Vector2 u,float t)
        {
            float v=t*(2-t),fade=1-.74f*t;
            int tint=GroundInk[style],paper=PaperInk[style];
            var cross=new Vector2(-u.y,u.x);
            if(verb==5) {
                float a=-2.73f+v*1.5f,d=91+29*v;
                GestureArc(-u*12,u,d*1.24f,d,a,4.84f-v,20*fade,tint,paper);
                GestureArc(u*12,u,d*1.38f,d*1.19f,a+.81f,2.8f,8*fade,tint,paper);
            } else if(verb==6) {
                // Launch from the heels. The narrow jets come to a point
                // above the silhouette, then drift out like a fountain.
                for(int j=-1;j<=1;j++) {
                    float h=j==0?160:116;
                    GestureSpike(new Vector2(24*j,61-26*v),
                        new Vector2((97+54*v)*j,-h-35*v),24*fade,tint,paper);
                }
                for(int side=-1;side<=1;side+=2)
                    GestureSpike(new Vector2(22*side,26),new Vector2((116+32*v)*side,-34-67*v),10*fade,tint,paper);
            } else if(verb==7) {
                for(int j=-1;j<=1;j++) {
                    var p=cross*(j*(47+29*v));
                    GestureSpike(p-u*(j==0?176:139)*(1-.64f*v),p+u*((j==0?163:106)+43*v),
                        (j==0?26:12)*fade,tint,paper);
                }
            } else {
                // A flattened shock ring and two sideways cracks. Keep the
                // space above the target open, unlike the jumping ticket.
                float w=133+44*v;
                for(int side=-1;side<=1;side+=2) {
                    GestureSpike(new Vector2(16*side,32),new Vector2((w+14)*side,-26-32*v),16*fade,tint,paper);
                    GestureSpike(new Vector2(23*side,32),new Vector2((w+30)*side,39+8*v),12*fade,tint,paper);
                    GestureSpike(new Vector2(47*side,44),new Vector2((w-11)*side,94+23*v),8*fade,tint,paper);
                }
                GestureArc(new Vector2(0,50+23*v),Vector2.right,w,34+11*v,-2.94f,5.88f,14*fade,tint,paper);
            }
            for(int i=0;i<4;i++) {
                float side=i%2==0?-1:1;
                Vector2 p;
                if(verb==5) p=UnitTurn(u,-1.8f+i*1.12f+.52f*v)*(129+30*v);
                else if(verb==6) p=new Vector2(side*(i<2?53+38*v:114+32*v),i<2?-111-49*v+64*t*t:-41-53*v+85*t*t);
                else if(verb==7) p=u*((i<2?87:-82)+66*v)+cross*(side*(i<2?76+16*v:72+22*v));
                else p=new Vector2(side*(i<2?82+54*v:123+65*v),(i<2?-50:8)-99*t+129*t*t);
                var axis=UnitTurn(Vector2.right,i*.7f+side*v);
                float size=(i<2?18:13)*fade;
                if(style==0) {
                    Emblem(p,1.26f*size,Ink);
                    Emblem(p,size,Sun);
                    Glint(p-Vector2.one*size*.3f,.42f*size);
                } else if(style==1) {
                    var stem=UnitTurn(Vector2.down,.23f+.45f*side*v);
                    Box(p+stem*size,stem,size,4,Ink);
                    Box(p+stem*size*1.8f+Vector2.right*size*.34f,Vector2.right,size*.51f,4,Ink);
                    Disk(p,size*.69f,Ink,2);
                    Disk(p,size*.45f,Mint,2);
                // Eight sides per lobe on the small pieces behind the cast.
                // The centre kernel still uses the original twelve.
                } else if(style==2) Kernel(p,size,3);
                else {
                    Box(p,axis,size,6,Ink);
                    Box(p,axis,size*.84f,3,i%2==0?Mint:paper);
                    Glint(p+axis*size*.92f,.52f*size);
                }
            }
        }
    }
}

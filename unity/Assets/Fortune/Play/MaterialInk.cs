using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    internal readonly partial struct DuoArt
    {
        // A readable silhouette travels first. Pieces break away behind the
        // victim, with only the small core printed over their body.
        void Rivet(Vector2 c,Vector2 u,float r,int fill,int spark)
        {
            var v=new Vector2(-u.y,u.x);
            Disk(c,r,Ink,4);
            Disk(c,r*.86f,fill,4);
            Disk(c-v*(.13f*r),r*.76f,spark,4);
            Disk(c,r*.42f,Ink,4);
            Disk(c+u*(.08f*r),r*.25f,fill,4);
            Glint(c-(u+v)*(.41f*r),.32f*r);
        }

        void DropInk(Vector2 c,Vector2 u,float r,int fill,int spark)
        {
            var v=new Vector2(-u.y,u.x);
            for(int j=0;j<3;j++) {
                int pen=j==0?Ink:j==1?fill:spark;
                float f=r*(1-.18f*j);
                var bulb=c+(j==2?.05f:.16f)*r*u;
                Disk(bulb,f,pen,2);
                Quad(bulb+v*f,bulb+u*f,bulb-v*f,c-u*2.1f*f,pen);
            }
            Disk(c+(u+v)*(.29f*r),.22f*r,White,3);
        }

        void Prism(Vector2 c,Vector2 u,float r,int fill,int spark)
        {
            var v=new Vector2(-u.y,u.x);
            for(int i=0;i<2;i++) {
                float w=r*(1-i*.24f);
                var tip=c+u*(w*1.5f);
                var end=c-u*(w*1.39f);
                Quad(tip,c+v*w*.68f,end,c-v*w*.68f,i==0?Ink:fill);
            }
            var a=c+u*r*1.14f;
            var b=c-u*r*1.06f;
            Quad(a,c+v*r*.51f,b,c-v*r*.12f,spark);
            Quad(a,c-v*r*.08f,b,c-v*r*.27f,Milk);
        }

        void Zig(Vector2 c,Vector2 u,float r,int fill,int spark)
        {
            Vector2 v=new Vector2(-u.y,u.x);
            for(int j=0;j<3;j++) {
                float f=r*(1-.18f*j);
                int pen=j==0?Ink:j==1?fill:spark;
                var near=c+(v*.37f+u*.17f)*f;
                var far=c-(v*.37f+u*.17f)*f;
                var left=c-(u*1.76f-v*.21f)*f;
                var right=c+(u*1.76f-v*.21f)*f;
                Quad(left,far,c+u*.56f*f,near+v*.4f*f,pen);
                Quad(right,near,c-u*.56f*f,far-v*.4f*f,pen);
            }
        }

        void MaterialPiece(MaterialHit material,Vector2 c,Vector2 u,float r)
        {
            if(r<1) return;
            Vector2 v=new Vector2(-u.y,u.x);
            int pen=RivalImpact.Paint[(int)material],shine=RivalImpact.Light[(int)material];
            switch(material) {
                case MaterialHit.Felt:
                    Disk(c,r,Ink,2);
                    Disk(c,r*.86f,shine,2);
                    Disk(c,r*.66f,pen,2);
                    for(int i=-1;i<=1;i+=2) for(int j=-1;j<=1;j+=2)
                        Disk(c+(u*i+v*j)*(.26f*r),r*.165f,Ink,3);
                    for(int i=-1;i<=1;i+=2)
                        Box(c,UnitTurn(u,.7854f*i),r*.38f,r*.061f,Milk);
                    break;
                case MaterialHit.Steel: Rivet(c,u,r,pen,shine); break;
                case MaterialHit.Water: DropInk(c,u,r*.72f,pen,shine); break;
                case MaterialHit.Ice: Prism(c,u,r,pen,shine); break;
                case MaterialHit.Electric: Zig(c,u,r,pen,shine); break;
                case MaterialHit.Fire:
                    InkFlare(c,u,r*1.52f,6,Ink);
                    InkFlare(c,u,r*1.26f,6,pen);
                    InkFlare(c,u,r*.86f,6,shine);
                    Disk(c,.25f*r,Milk,2);
                    break;
                case MaterialHit.Ticket: FlyTicket(c,u,r/45,shine,pen); break;
                case MaterialHit.Wind:
                    for(int i=-1;i<=1;i++) {
                        var root=c+(i*.46f*v-1.4f*u)*r;
                        var dir=UnitTurn(u,i*.13f);
                        PaperRay(root,dir,(i==0?3:2.24f)*r,r*.34f,Ink);
                        PaperRay(root+dir*.09f*r,dir,(i==0?2.71f:2.01f)*r,r*.21f,i==0?Milk:shine);
                    }
                    break;
            }
        }

        public void Missile(int material,Vector2 u,float travel)
        {
            var m=(MaterialHit)material;
            if(m==MaterialHit.Felt || m==MaterialHit.Steel || m==MaterialHit.Fire)
                u=UnitTurn(u,travel*4.7f);
            if(m==MaterialHit.Ticket) u=UnitTurn(u,travel*.82f-.42f);
            MaterialPiece(m,Vector2.zero,u,31);
        }

        void RivalBurst(int id,Vector2 u,float t,bool front)
        {
            var m=(MaterialHit)id;
            int pen=RivalImpact.Paint[id],shine=RivalImpact.Light[id];
            float travel=t*(2-t),life=1-t;
            if(front) {
                float radius=(m==MaterialHit.Fire?79:69)*(1-t*t);
                Vector2 c=Vector2.zero;
                int points=m==MaterialHit.Ice?6:m==MaterialHit.Felt?9:8;
                InkFlare(c,u,radius,points,Ink);
                InkFlare(c,u,radius*.87f,points,pen);
                InkFlare(c,u,radius*.7f,points,shine);
                InkFlare(c,u,radius*.48f,points,White);
                return;
            }
            // Offset the heavy outline in the direction of the strike.
            OffsetInk(u,93+14*travel,pen);
            switch(m) {
                case MaterialHit.Felt:
                    for(int j=0;j<7;j++) {
                        var p=UnitTurn(u,j*.898f)*(68+34*travel);
                        Disk(p,49*life,Ink,2);
                        Disk(p,44*life,shine,2);
                        Disk(p-u*12,31*life,Milk,2);
                    }
                    break;
                case MaterialHit.Water: case MaterialHit.Wind:
                    for(int i=0;i<3;i++) {
                        float r=62+i*25+travel*(35+12*i);
                        float a=i*2.1f+travel*(m==MaterialHit.Wind?2.3f:1);
                        float h=m==MaterialHit.Wind?r*.59f:r*.93f;
                        var root=i==0?-21*u:i==1?Vector2.zero:20*u;
                        InkArc(root,u,r,h,a,3.78f,life*18,Ink,21);
                        InkArc(root,u,r,h,a,3.7f,life*14,shine,21);
                        InkArc(root,u,r,h,a,3.2f,life*6,Milk,19);
                    }
                    break;
                case MaterialHit.Steel: case MaterialHit.Ice: case MaterialHit.Fire:
                    int count=m==MaterialHit.Steel?8:m==MaterialHit.Fire?14:6;
                    for(int i=0;i<count;i++) {
                        var n=UnitTurn(u,i*Mathf.PI*2/count+.09f);
                        var root=n*(22+travel*71);
                        float w=(m==MaterialHit.Fire?12:19)*life;
                        float length=(m==MaterialHit.Ice?165:106+(i%2)*34)*life;
                        PaperRay(root,n,length,w+4,Ink);
                        PaperRay(root+n*3,n,length*.94f,w,shine);
                        PaperRay(root+n*5,n,length*.7f,w*.39f,White);
                    }
                    break;
                case MaterialHit.Electric:
                    for(int i=0;i<6;i++) {
                        var n=UnitTurn(u,i*1.0472f);
                        Zig(n*(81+43*travel),n,life*44,pen,shine);
                    }
                    break;
                case MaterialHit.Ticket:
                    for(int j=0;j<12;j++) {
                        var n=UnitTurn(u,j*.5236f);
                        var root=n*(77+60*travel);
                        float radius=11*life;
                        Disk(root,radius+2,Ink,2);
                        Disk(root,radius,shine,2);
                    }
                    break;
            }
            // Keep a gap behind the source. Water falls under its own weight;
            // paper rolls, crystals and bolts keep their tips pointing out.
            int pieces=m==MaterialHit.Electric?3:5;
            for(int i=0;i<pieces;i++) {
                float a=(i-(pieces-1)*.5f)*(pieces==3?1.57f:1.14f);
                var dir=UnitTurn(u,a+.17f);
                float tumble=m==MaterialHit.Ticket?2.3f:m==MaterialHit.Felt?3.7f:0;
                float drop=m==MaterialHit.Water?49:m==MaterialHit.Steel?22:10;
                var c=dir*(72+travel*(83+i%2*22))+Vector2.up*(drop*t*t);
                float size=m==MaterialHit.Ticket?28:m==MaterialHit.Felt?23:19;
                MaterialPiece(m,c,UnitTurn(dir,tumble*travel*(i%2==0?1:-1)),size*(1-t*t));
            }
        }
    }
}

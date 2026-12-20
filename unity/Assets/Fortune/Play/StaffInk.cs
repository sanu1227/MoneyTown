using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    // Screen-printed staff passes. The faces use a single cached mesh so
    // holding still in the lobby doesn't animate hundreds of separate dots.
    internal readonly partial struct DuoArt
    {
        static readonly int[] BackInk={0xbc1235,0x1448ba,0xe36710,0x6722ab,0x2e3261};
        static readonly int[] MidInk={0xff4342,0x2586fb,0xffb51b,0xa752ed,0x454e80};
        static readonly int[] PrintLight={0xff9580,0x70d9ff,0xffed7d,0xef9dff,0x707fae};

        internal void StaffPhoto(int code)
        {
            int hero=code%4;
            bool empty=code>=4 && code<8,chosen=code>=8;
            int k=empty?4:hero;
            int deep=BackInk[k],pop=MidInk[k],shine=PrintLight[k];
            const float w=164,h=124;
            Vector2 tl=new Vector2(-w,-h),tr=new Vector2(w,-h),bl=new Vector2(-w,h),br=new Vector2(w,h);
            Point(tl,deep); Point(tr,pop); Point(br,deep); Point(bl,pop);
            mesh.AddTriangle(0,1,2);
            mesh.AddTriangle(0,2,3);
            Vector2 mid=new Vector2(0,15);
            // Alternating long and short wedges end on the edge of the photo.
            Vector2 Edge(Vector2 d) {
                float sx=w/Mathf.Max(.01f,Mathf.Abs(d.x));
                float sy=(d.y<0?h+15:h-15)/Mathf.Max(.01f,Mathf.Abs(d.y));
                return mid+Mathf.Min(sx,sy)*d;
            }
            for(int i=0;i<24;i+=2) {
                var a=Edge(circle[i]);
                var b=Edge(Vector2.Lerp(circle[i],circle[(i+1)%24],i%6==0?.98f:.6f));
                Quad(mid+(a-mid)*.15f,a,b,mid+(b-mid)*.29f,chosen && i%4==0?shine:pop);
            }
            // The printed shadow falls away from the silhouette.
            for(int side=-1;side<=1;side+=2)
                for(int row=0;row<9;row++) {
                    for(int col=0;col<6;col++) {
                        float r=4.4f-.35f*row-.56f*col;
                        if(r<1.15f) continue;
                        var pos=new Vector2(side*(155-13*col-6*(row%2)),side*(116-13*row));
                        Disk(pos,r,deep,4);
                    }
                }
            Disk(mid,99,pop);
            Disk(mid,91,shine);
            Disk(mid,86,pop);
            for(int i=-2;i<=2;i++) {
                int s=i%2==0?1:-1;
                float length=14+4*(2-Mathf.Abs(i));
                Box(new Vector2(s*(146-length),16+13*i),new Vector2(.99f,-.14f),length,2.3f,shine);
            }
            Box(new Vector2(0,119),Vector2.right,w,5,deep);
            if(chosen) {
                Glint(new Vector2(-114,68),24);
                Glint(new Vector2(114,-47),19);
            }
        }

        internal void StaffPin(int hero)
        {
            Disk(Vector2.zero,78,Ink);
            Disk(Vector2.zero,72,Milk);
            Disk(Vector2.zero,65,PrintLight[hero]);
            Disk(new Vector2(0,2),57,Milk);
            switch(hero) {
                case 0: Hammer(new Vector2(25,-14),.91f); break;
                case 1: Tambourine(Vector2.zero,58); break;
                case 2: Popcorn(new Vector2(0,-1),.96f); break;
                default: Whistle(new Vector2(-12,12)); break;
            }
        }
    }
}

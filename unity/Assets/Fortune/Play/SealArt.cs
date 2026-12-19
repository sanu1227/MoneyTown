using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    // Six rubber-stamp impressions on the player's ride pass. Each silhouette
    // has to survive a 16-pixel print next to a contact, without its colour.
    internal readonly partial struct DuoArt
    {
        static readonly int[] StampInk={0x154b9c,0x077758,0xae2440,0xc91d6a,0x512983,0x007388};

        void Stamp(ParkProp mark)
        {
            int ink=StampInk[(int)mark-(int)ParkProp.Mirror];
            Disk(Vector2.zero,79,Ink);
            Disk(Vector2.zero,73,Milk);
            Disk(Vector2.zero,65,ink);
            switch(mark) {
                case ParkProp.Mirror:
                    // A return arrow with a short hooked end.
                    Triangle(new Vector2(-53,-7),new Vector2(-8,-47),new Vector2(-8,33),Milk);
                    Box(new Vector2(10,-7),Vector2.right,25,13,Milk);
                    Box(new Vector2(26,15),Vector2.right,13,25,Milk);
                    break;
                case ParkProp.FirstAid:
                    Box(Vector2.zero,Vector2.right,44,16,Milk);
                    Box(Vector2.zero,Vector2.right,16,44,Milk);
                    break;
                case ParkProp.Lightning:
                    Quad(new Vector2(-7,-49),new Vector2(29,-49),new Vector2(2,11),new Vector2(-42,11),Sun);
                    Triangle(new Vector2(0,-9),new Vector2(42,-9),new Vector2(-23,52),Sun);
                    break;
                case ParkProp.Hearts:
                    Heart(new Vector2(-17,-15),33,Milk);
                    Heart(new Vector2(15,15),36,ink);
                    Heart(new Vector2(15,15),29,Milk);
                    break;
                case ParkProp.Gift:
                    Disk(new Vector2(-16,-31),16,Gold);
                    Disk(new Vector2(16,-31),16,Gold);
                    Box(new Vector2(0,14),Vector2.right,36,25,Milk);
                    Box(new Vector2(0,-12),Vector2.right,47,11,Sun);
                    Box(new Vector2(0,8),Vector2.right,9,31,Ruby);
                    break;
                case ParkProp.Apple:
                    // 뒤늦은 사과
                    Box(new Vector2(-3,-23),new Vector2(.29f,.957f),20,5,Milk);
                    Disk(new Vector2(19,-38),12,0xb4f26a);
                    Disk(new Vector2(11,-33),9,0xb4f26a);
                    for(int k=0;k<2;k++) {
                        int tint=k==0?Milk:Ruby;
                        Disk(new Vector2(-15,7),31-6*k,tint);
                        Disk(new Vector2(15,7),31-6*k,tint);
                        Disk(new Vector2(-11,23),23-6*k,tint);
                        Disk(new Vector2(11,23),23-6*k,tint);
                    }
                    Disk(new Vector2(-21,-3),7,Milk);
                    break;
            }
        }

        void Heart(Vector2 p,float r,int tint)
        {
            Disk(p+r*new Vector2(-.47f,-.29f),r*.53f,tint,2);
            Disk(p+r*new Vector2(.47f,-.29f),r*.53f,tint,2);
            Triangle(p+r*new Vector2(-.97f,-.06f),p+r*new Vector2(.97f,-.06f),p+r*new Vector2(0,1.06f),tint);
        }

        void Triangle(Vector2 a,Vector2 b,Vector2 c,int tint)
        {
            int i=mesh.currentVertCount;
            Point(a,tint);
            Point(b,tint);
            Point(c,tint);
            mesh.AddTriangle(i,i+1,i+2);
        }
    }
}

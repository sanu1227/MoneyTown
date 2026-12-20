using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    internal readonly partial struct DuoArt
    {
        internal static readonly int[] ChanceColors={Aqua,0xff8d83,0xb0f07d,0xffbf63};

        // Four silhouettes are shared by the midway, the expedition and
        // the short walk to a new street. Damage and recovery never swap hues.
        internal void ChanceIcon(int index)
        {
            int dye=ChanceColors[index];
            var p=Vector2.zero;
            if(index==0) {
                Disk(p,29,Ink);
                Disk(p,25,dye);
                Disk(p,18,Ink);
                Disk(p,12,dye);
                Disk(p,6,Ink);
                var diagonal=new Vector2(.71f,-.71f);
                Box(diagonal*18,diagonal,17,5,Ink);
                Box(diagonal*18,diagonal,17,2,White);
                Triangle(new Vector2(4,-4),new Vector2(7,-21),new Vector2(21,-7),White);
                Quad(new Vector2(19,-18),new Vector2(21,-31),new Vector2(31,-31),new Vector2(29,-23),Sun);
            } else if(index==1) {
                // A stunned mascot, with no reliance on a red / green contrast.
                Disk(p,29,Ink);
                Disk(p,25,dye);
                for(int s=-1;s<=1;s+=2) {
                    var eye=new Vector2(s*10,-4);
                    Box(eye,new Vector2(.71f,.71f),8,2.7f,Ink);
                    Box(eye,new Vector2(.71f,-.71f),8,2.7f,Ink);
                }
                Disk(new Vector2(0,13),6,Ink,2);
                Emblem(new Vector2(19,-20),15,Ink);
                Emblem(new Vector2(19,-20),11,Sun);
            } else {
                Heart(p,30,Ink);
                Heart(p,25,dye);
                if(index==2) {
                    Box(p,Vector2.right,12,4,Ink);
                    Box(p,Vector2.up,12,4,Ink);
                    Disk(new Vector2(-14,-12),4,White,2);
                } else {
                    for(int s=-1;s<=1;s+=2) {
                        Triangle(new Vector2(27*s,-29),new Vector2(25*s,-7),new Vector2(s*10,-15),Ink);
                        Triangle(new Vector2(24*s,-22),new Vector2(22*s,-13),new Vector2(s*16,-15),Chili);
                        Triangle(new Vector2(2*s,2),new Vector2(15*s,-10),new Vector2(s*12,1),Ink);
                    }
                    Box(new Vector2(0,9),Vector2.right,6,2.7f,Ink);
                }
            }
        }
    }
}

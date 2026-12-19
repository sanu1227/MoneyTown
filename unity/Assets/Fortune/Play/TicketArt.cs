using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    internal readonly partial struct DuoArt
    {
        internal const int PassWidth=760, PassHeight=88, Pitch=256;
        internal static readonly string[] StopNumbers={"01","02","03"};

        void GoldenTicket()
        {
            var right=Vector2.right;
            Box(Vector2.zero,right,78,46,Ink);
            Box(Vector2.zero,right,73,41,Gold);
            Box(Vector2.zero,right,67,35,Orange);
            Box(Vector2.zero,right,63,31,Sun);
            Quad(new Vector2(-26,-31),new Vector2(-1,-31),new Vector2(-21,31),new Vector2(-46,31),0xfff098);
            for(int sign=-1;sign<=1;sign+=2) {
                Disk(new Vector2(71*sign,0),7,Ink,2);
                for(int i=-2;i<=2;i++) Box(new Vector2(sign*47,11*i),right,1.8f,3,Orange);
            }
            Emblem(new Vector2(1,2),34,Ink);
            Emblem(Vector2.zero,27,Ruby);
            Glint(new Vector2(48,-31),17);
        }

        // One strip, three stations. A punched star marks an earlier stop,
        // a solid arrow points at the current one. Leave future tabs intact.
        internal void Pass(int stage,float press)
        {
            for(int i=0;i<3;i++) {
                bool here=i==stage, done=i<stage;
                int paper=here?Sun:done?Aqua:0x404070;
                var p=new Vector2((i-1)*Pitch,here?-3:1);
                Box(p+Vector2.up*4,Vector2.right,124,32,Ink);
                Box(p,Vector2.right,124,32,Ink);
                Box(p,Vector2.right,120,28,paper);
                Box(p+Vector2.left*89,Vector2.right,26,23,Ink);
                for(int k=-2;k<=2;k++) {
                    Box(p+new Vector2(-57,k*10),Vector2.right,1.6f,3.1f,Ink);
                }
                // Perforated edge matches the last ticket at the awards.
                for(int side=-1;side<=1;side+=2) {
                    Disk(p+new Vector2(side*118,0),6,Ink,2);
                    Disk(p+new Vector2(-57,side*29),5,Ink,2);
                }
                var corner=p+Vector2.right*86;
                if(here) {
                    Triangle(corner+new Vector2(-8,-13),corner+new Vector2(10,0),corner+new Vector2(-8,13),Ink);
                    Triangle(p+new Vector2(-15,26),p+new Vector2(15,26),p+new Vector2(0,42),Ink);
                    Triangle(p+new Vector2(-11,25),p+new Vector2(11,25),p+new Vector2(0,36),paper);
                } else if(done) {
                    float t=i==stage-1?press:1;
                    if(t<=0) continue;
                    float radius=17*Mathf.Min(1,t*2)+4*Mathf.Sin(t*Mathf.PI);
                    Emblem(corner+new Vector2(2,2),radius+1,Milk);
                    Emblem(corner,radius,Ink);
                }
            }
        }
    }
}

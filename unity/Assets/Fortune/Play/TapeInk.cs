using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    internal readonly partial struct DuoArt
    {
        // A curled end, striped safety backing and a cardboard centre. The cut
        // edge is still visible in the small stamp used on skill cards.
        internal void TapeRoll(int kind)
        {
            int color=kind==NightTape.Backwards?0xff9586:kind==NightTape.Jackpot?Sun:Aqua;
            int shade=kind==NightTape.Backwards?0xb32640:kind==NightTape.Jackpot?0xe67805:0x0087a1;
            Vector2 o=new Vector2(-8,0);
            Quad(new Vector2(-3,13),new Vector2(25,-10),new Vector2(31,12),new Vector2(-4,26),Ink);
            Quad(new Vector2(2,14),new Vector2(23,-6),new Vector2(28,10),new Vector2(-2,23),color);
            Box(new Vector2(20,6),new Vector2(.54f,.84f),6,2.3f,Ink);
            Quad(new Vector2(23,10),new Vector2(30,4),new Vector2(29,12),new Vector2(26,13),Ink);
            Disk(o+new Vector2(5,-4),24,Ink);
            Disk(o+new Vector2(5,-4),21,shade);
            for(int i=0;i<3;i++) {
                var edge=circle[1+i*2]*22;
                Box(o+edge+new Vector2(4,-3),new Vector2(.78f,-.63f),2.8f,1.7f,Ink);
            }
            o.y+=2;
            Disk(o,23,Ink);
            Disk(o,20,color);
            Disk(o,13.5f,Ink);
            Disk(o,11,Milk);
            Disk(o+new Vector2(1.3f,1.3f),8,Ink);
            Disk(o+new Vector2(2.9f,0),5,shade);
            for(int i=0;i<4;i++) {
                Vector2 a=circle[18+i], b=circle[19+i];
                Quad(o+a*19,o+b*19,o+b*16,o+a*16,White);
            }
            if(kind==NightTape.Jackpot) {
                Emblem(new Vector2(17,-17),14,Ink);
                Emblem(new Vector2(17,-17),9,Sun);
            } else if(kind==NightTape.Backwards) {
                Box(o,new Vector2(.8f,.6f),10,2.8f,White);
                Box(o,new Vector2(.6f,-.8f),10,2.8f,White);
            } else Glint(new Vector2(13,-16),7);
        }
    }
}

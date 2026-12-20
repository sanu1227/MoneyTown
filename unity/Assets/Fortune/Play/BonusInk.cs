using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    internal readonly partial struct DuoArt
    {
        // The two matching panels use the pair's colour. A contrasting
        // pull tab and a punched tag identify the odd department and slot.
        public void LuckyBag(int state)
        {
            int id=state/128,tag=NightBonus.Place(id);
            int face=PinColors[NightBonus.Pair(id)],pin=PinColors[NightBonus.Extra(id)];
            float open=(state%128)*.01f;
            var u=Vector2.right;
            var v=Vector2.up;
            // Rigid paper handles, with the back one slightly off centre.
            for(int i=0;i<2;i++) {
                var p=new Vector2(i==0?-1:-10,-30-open*8);
                Disk(p,36,Ink);
                Disk(p,31,i==0?face:Milk);
                Disk(p,25,Ink);
            }
            var left=new Vector2(-65,-35);
            var lip=new Vector2(30,-35);
            var top=new Vector2(54,-48-open*6);
            var corner=new Vector2(-42,-48-open*6);
            Quad(left,corner,top,lip,Ink);
            Quad(left+u*10,corner+u*2+v*4,top-u*4+v*4,lip-u*5,Milk);
            Quad(left+u*16,corner+u*3+v*7,top-u*12+v*7,lip-u*11,Indigo);
            Quad(lip,top,top+new Vector2(12,98+open*6),new Vector2(48,69),Ink);
            Quad(lip+u*4,top+new Vector2(-4,8),new Vector2(60,48),new Vector2(43,61),Orange);
            Quad(left,lip,new Vector2(48,69),new Vector2(-55,69),Ink);
            Quad(left+new Vector2(5,5),lip+new Vector2(-4,5),new Vector2(41,63),new Vector2(-50,63),face);
            Box(new Vector2(-17,3),u,31,4,Milk);
            Box(new Vector2(-14,34),u,34,4,Milk);
            // The receipt rises out of the bag at the moment of impact.
            if(open>.01f) {
                var p=new Vector2(-18,-35-17*open);
                Box(p,u,25,19*open,Ink);
                Box(p,u,21,16*open,White);
                for(int i=0;i<3;i++) Box(p+v*((i-1)*8*open),u,i==2?10:15,1.5f,Indigo);
                Glint(new Vector2(31,-48-open*8),7+open*7);
                Glint(new Vector2(-64,-26-open*25),5+open*6);
            }
            var mid=new Vector2(-12,18);
            Box(mid,u,44,23,Ink);
            Box(mid,u,41,20,Milk);
            // 2 + 1. Use lines so a flying bag is one mesh, even at 50 px.
            var two=mid-23*u;
            Box(two-12*v,u,11,3,Ink);
            Box(two+8*u-6*v,u,3,7,Ink);
            Box(two,u,11,3,Ink);
            Box(two-8*u+6*v,u,3,7,Ink);
            Box(two+12*v,u,11,3,Ink);
            Box(mid,u,8,3,Raspberry);
            Box(mid,u,3,8,Raspberry);
            var one=mid+21*u;
            Box(one,u,4,15,Ink);
            Box(one-u*5-12*v,u,5,3,Ink);
            Box(one+12*v,u,9,3,Ink);
            var pinPos=new Vector2(45,-17);
            Disk(pinPos,21,Ink);
            Disk(pinPos,17,pin);
            for(int i=0;i<=tag;i++) Disk(pinPos+u*(i*9-tag*4.5f),3.1f,Ink,2);
            Box(new Vector2(-32,51),u,9,3,Ink);
            Box(new Vector2(-10,51),u,9,3,Ink);
            Box(new Vector2(17,51),u,6,3,Ink);
        }
    }
}

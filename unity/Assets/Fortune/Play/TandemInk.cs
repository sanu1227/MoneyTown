using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    internal readonly partial struct DuoArt
    {
        // Two pins stay in reading order when the slate opens. They are
        // distinct by silhouette, including when the blue light is off.
        static readonly int[] PinColors={0xff9460,0x4cf1b1,Sun,0xcda4ff};

        void CrewPin(Vector2 p,int role)
        {
            var u=Vector2.right;
            Disk(p+Vector2.up*3,28,Ink);
            Disk(p,26,White);
            Disk(p,23,PinColors[role]);
            if(role==0) {
                // Rocket with fins and a trail.
                var arrow=new Vector2(.7071f,-.7071f);
                var v=new Vector2(-arrow.y,arrow.x);
                Box(p,arrow,10,7,Ink);
                Quad(p+arrow*9-v*7,p+arrow*19,p+arrow*9+v*7,p,Ink);
                Quad(p-arrow*3-v*7,p-arrow*11-v*13,p-arrow*11+v*13,p-arrow*3+v*7,Ink);
                Disk(p+arrow*4,3,Milk,3);
                Box(p-arrow*15,arrow,2,4,Ink);
            } else if(role==1) {
                Box(p,u,16,6,Ink);
                Box(p,u,6,16,Ink);
            } else if(role==2) {
                Emblem(p+Vector2.up,20,Ink);
            } else {
                Box(p,u,14,12,Ink);
                Box(p-Vector2.up*6,u,16,5,Ink);
                Box(p-Vector2.up*7,u,3,5,Milk);
                Box(p+new Vector2(5,6),u,5,2,Milk);
            }
        }

        public void Clapper(int state)
        {
            int id=state/128;
            var u=Vector2.right;
            var p=new Vector2(0,19);
            Box(p+Vector2.up*4,u,74,51,Ink);
            Box(p,u,74,51,White);
            Box(p,u,70,47,Ink);
            Box(p+Vector2.up*10,u,64,32,Indigo);
            CrewPin(new Vector2(-32,29),id/4);
            CrewPin(new Vector2(32,29),id%4);

            var pivot=new Vector2(-60,-22);
            float a=-(state%128)*.0028f;
            var d=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
            var v=new Vector2(-d.y,d.x);
            Box(pivot+10*Vector2.up+60*u,u,70,10,Ink);
            Box(pivot+60*d,d,74,14,Ink);
            Box(pivot+60*d,d,71,11,Milk);
            Box(pivot+60*d,d,68,8,Ink);
            for(int i=0;i<4;i++) {
                var b=pivot+(16+i*27)*u+14*Vector2.up;
                Quad(b-u*3-Vector2.up*6,b+u*12-Vector2.up*6,b+u*3+Vector2.up*6,b-u*12+Vector2.up*6,Milk);
                var c=pivot+(16+i*27)*d;
                Quad(c-13*d-7*v,c+3*d-7*v,c+13*d+7*v,c-3*d+7*v,Sun);
            }
            Disk(pivot,10,Ink);
            Disk(pivot,5,Gold);
            if(a<-.15f) Glint(new Vector2(67,-28),13);
        }
    }
}

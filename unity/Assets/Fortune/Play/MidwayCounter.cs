using static UnityEngine.Mathf;

namespace Sillyeok
{
    internal partial struct MidwayInk
    {
        void Parcel(float x,float y,float w,float h,int ink)
        {
            Tile(x,y,w,h,3,ink,4);
            float a=x-w/2,b=x+w/2,c=y-h/2;
            Box(x,c+6,w,12,Peach);
            Box(x,c+14,w,3,Brown);
            Box(x+6,y,11,h,Gold);
            Box(x+2,y,3,h,Cream);
            Box(a+13,y+7,16,16,White);
            for(int i=0;i<4;i++) Box(a+8+i*3,y+8,1,9,K);
            T(b-14,c+11,b-3,c+11,b-3,c+2,Cream);
        }
        void Steam(float x,float y)
        {
            for(int i=0;i<5;i++) {
                float p=Repeat(Time*.77f+i*.61f,1);
                float px=x+15*(i-2)+9*Sin(p*6+i);
                Glow(px,y-60*p,14+12*p,20+21*p,White,Sin(p*PI)*.54f);
                E(px,y-60*p,6+6*p,7+7*p,Cream,Sin(p*PI)*.68f);
            }
        }
        void Counter(float x,float y)
        {
            switch(Zone) {
                case 10:
                    At(x,y+13,1,0,Left);
                    Tile(0,6,136,63,6,Cherry,4);
                    Tile(0,-23,161,14,5,Gold);
                    for(int i=0;i<5;i++) {
                        float a=-50+i*25;
                        if(i%2==0) Box(a,8,12,45,Cream);
                        Q(a-10,-56,a+10,-56,a+7,-31,a-7,-31,Navy);
                        Q(a-7,-53,a+7,-53,a+4,-32,a-4,-32,Cream);
                        for(int j=0;j<3;j++) Ball(a+j*5-7+(i-2)*Jump*4,-57-(j%2)*6-3*Sin(Time*5+i)-Jump*(16+5*((i+j)%4)),6,Gold,Peach,1);
                    }
                    Tile(0,6,57,39,14,Teal);
                    Star(0,6,16,White,Time*.78f);
                    L(-68,-16,-110,-31,9,K);
                    DrawWheel(-44,39,20); DrawWheel(45,39,20);
                    break;
                case 11:
                    Cable(x,y-44,Gold);
                    At(x,y+8,1,-6*Sin(Time*2.4f)+24*Kick,Left);
                    Tile(0,-42,49,38,10,Brown,4);
                    Tile(0,-40,35,22,6,Cream);
                    Tile(0,0,132,82,15,0x238e93,5);
                    for(int i=-1;i<=1;i+=2) {
                        Tile(42*i,0,14,82,2,Peach);
                        Tile(42*i,8,16,18,3,Gold);
                        Dot(42*i,9,3,K);
                    }
                    Tile(2,-7,51,30,6,Cream);
                    Star(2,-7,13,Cherry);
                    E(-11,25,10,6,Pink);
                    Dot(17,23,8,Gold);
                    break;
                case 12:
                    float down=Clamp01(Pow(.5f+.5f*Sin(Time*3.6f),6)+Kick*1.2f);
                    At(x,y+25);
                    Tile(0,26,150,18,6,Navy);
                    Tile(6,11,127,12,2,Cream);
                    L(-39,11,22,11,4,Cherry);
                    L(31,11,53,11,4,Cherry);
                    At(x,y-28+down*44,1.08f,scene.Wind*6+Oops*21);
                    Tile(0,8,94,21,5,Gold,4);
                    Tile(0,-8,66,17,5,Brown);
                    Tile(0,-25,30,28,8,Cherry);
                    Ball(0,-42,22,Cherry,Brown);
                    if(down>.6f) {
                        Spark(65,13,23,Gold); Spark(-65,15,18,Cream);
                    }
                    break;
                case 13:
                    At(x,y,1,0,Left);
                    Tile(0,42,263,33,13,Navy,4);
                    for(int i=0;i<8;i++) DrawWheel(i*32-112,42,13);
                    L(-123,29,122,29,3,White);
                    Parcel(-75-Kick*13,-7-22*Jump,69,62,Peach);
                    Parcel(14,-18-Jump*10,91,83,0xd56b3d);
                    Parcel(97+Kick*17,3-32*Jump,53,44,Peach);
                    break;
                default:
                    At(x,y+14,1+Fire*.1f,4*Sin(Time*2));
                    E(0,35,91,20,K); E(0,33,86,17,Slate);
                    E(0,30,78,12,White);
                    Q(-72,-18,72,-18,42,32,-42,32,K);
                    Q(-66,-14,66,-14,40,27,-40,27,Cherry);
                    L(-52,8,51,8,8,Gold);
                    Star(0,11,14,White);
                    E(0,-19,73,19,K); E(0,-20,68,16,Cream); E(0,-18,59,12,Peach);
                    for(int i=0;i<5;i++) {
                        float q=i*16-32;
                        E(q+(i-2)*Jump*7,-22+4*Cos(Time*4+i)-Jump*(36-i*3),10,6,i%2==0?Green:White);
                    }
                    L(15,-19,71+14*Kick,-82+11*Kick,7,K); L(18,-19,78+13*Kick,-71+12*Kick,6,Brown);
                    Steam(0,-33);
                    break;
            }
        }
    }
}

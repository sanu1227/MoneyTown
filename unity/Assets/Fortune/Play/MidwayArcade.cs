using static UnityEngine.Mathf;

namespace Sillyeok
{
    internal partial struct MidwayInk
    {
        void Cable(float x,float y,int color)
        {
            At(0,0);
            float top=trackScale>0?-200:-20;
            L(x,top,x,y,13,K);
            L(x-1,top,x-1,y,7,color);
            L(x-2,top,x-2,y,2,White,.83f);
            for(int r=0;r<13;r++) {
                float a=y-15-r*23;
                if(a<0) break;
                L(x-3,a,x+3,a-5,4,K,.6f);
            }
        }

        void Token(float radius,float rotation)
        {
            float side=.24f+.76f*Abs(Cos(rotation));
            E(0,0,(radius+4)*side+3,radius+4,K);
            E(2,0,radius*side+1,radius,0xe06a24);
            E(-3*side,-1,radius*side,radius,Gold);
            Arc(-3*side,-1,radius*side*.86f,radius*.86f,0,Tau,3,Brown);
            Arc(-3*side,-1,radius*side*.94f,radius*.94f,3.26f,5.69f,3,White);
            if(side>.47f) {
                Star(-3*side,1,radius*.68f*side,Brown,.13f);
                Star(-4*side,-2,radius*.59f*side,White,.13f);
            }
        }

        void Claw(float opening)
        {
            for(int j=0;j<2;j++) {
                float s=j==0?-1:1;
                float x=s*(36+15*opening),tip=s*(14+39*opening);
                L(s*13,-17,x,8,19,K);
                L(x,8,tip,43,15,K);
                L(s*13,-17,x,8,11,Slate);
                L(x,8,tip,43,8,Cream);
                T(tip-s*5,33,tip+s*5,45,tip-s*13,37,K);
                L(s*18,-17,x,6,4,White);
                Ball(x,8,7,Gold,Peach,2);
            }
            Tile(0,-47,35,42,7,Teal,4);
            for(int i=0;i<3;i++) Box(0,-61+i*8,34,4,K);
            Tile(0,-23,66,38,13,Cherry,5);
            Box(0,-20,62,9,Gold);
            Tile(0,-25,34,22,9,Indigo,2);
            Bulb(0,-25,8,Lamp,true);
            E(-19,-35,10,3,Cream);
        }
        const int Indigo=0x39356b;
        void Teddy()
        {
            Ball(-22,-21,14,Peach,Brown);
            Ball(22,-21,14,Peach,Brown);
            E(0,21,19,24,K);
            E(0,21,16,22,Peach);
            E(0,24,13,16,Cream);
            Ball(-21,34,11,Peach,Brown);
            Ball(21,34,11,Peach,Brown);
            Ball(-20,14,10,Peach,Brown,2);
            Ball(20,14,10,Peach,Brown,2);
            E(0,-3,32,28,K); E(0,-4,29,25,Peach);
            for(int i=-1;i<=1;i+=2) {
                float x=12*i;
                if(Oops>.24f) {
                    L(x-4,-11,x+4,-3,3,K); L(x-4,-3,x+4,-11,3,K);
                } else {
                    Dot(x,-7,4,K); Dot(x-1,-8,1.6f,White);
                }
            }
            E(0,5,13,9,Cream); E(0,2,5,3,K);
            Arc(0,4,6,5,.1f,3,1.8f,K);
            T(-15,14,0,24,-15,34,Cherry);
            T(15,14,0,24,15,34,Cherry);
            Dot(0,24,4,Gold);
        }
        void Arcade(float x,float y)
        {
            switch(Zone) {
                case 0:
                    Cable(x,y-47,Slate);
                    At(x,y,1.1f+Fire*.13f,4*Sin(Time*1.8f));
                    Claw(.27f+.19f*Sin(Time*3)+Fire*.54f+.62f*Oops+.14f*Kick);
                    At(x+Kick*14,y+31+Fire*52+Jump*(24+29*Oops),.72f+Fire*.1f,10*Sin(Time*2)+Kick*38);
                    Token(34,Time*2.6f+2*Jump);
                    Spark(17,-21,10+5*Sin(Time*5),White);
                    break;
                case 1:
                    for(int i=-1;i<=1;i++) {
                        At(x+(68+19*Jump)*i,y-19+34*Abs(i)+11*Sin(Time*3.8f-1.4f*i)-Jump*(24-8*i),i==0?1.06f:.71f,18*i+41*Kick);
                        Glow(0,0,62,68,Gold,.43f);
                        Token(37,Time*3.4f+i*.72f+3*Kick);
                        Spark(-25,-26,12+5*Sin(Time*5+i),White);
                    }
                    break;
                case 2:
                    Cable(x,y-31,Gold);
                    At(x,y,1.1f+Fire*.23f,12*Sin(Time*1.4f)+Kick*30);
                    Teddy();
                    break;
                case 3:
                    Cable(x,y,Gold);
                    At(x,y+Cos(Time*3)*10-16*Jump,1,6*Sin(Time*3)-Kick*19,Left);
                    for(int leg=0;leg<2;leg++) {
                        int side=2*leg-1;
                        float stride=21*Sin(Time*5+PI*leg)+side*Jump*19;
                        L(25*side,11,44*side+stride,41,19,K);
                        L(25*side,11,44*side+stride,41,11,Cream);
                        Dot(44*side+stride,41,9,K);
                    }
                    T(-38,-6,-86,-28,-62,14,K);
                    T(-39,-5,-78,-22,-60,11,Cherry);
                    E(-6,1,46,26,K); E(-6,1,42,22,Cream);
                    Tile(-6,-3,43,30,8,Cherry,3);
                    Star(-6,-4,13,Gold);
                    L(23,4,41,-36,35,K);
                    L(23,4,41,-36,28,Cream);
                    T(37,-40,28,-70,56,-46,K);
                    T(38,-42,34,-61,50,-43,Pink);
                    E(47,-28,28,24,K); E(47,-29,24,20,Cream);
                    E(63,-20,21,14,K); E(63,-20,18,11,Peach);
                    Dot(45,-31,5,K); Dot(46,-32,2,White);
                    L(44,-47,59,-7,6,Cherry);
                    for(int i=0;i<5;i++) Ball(14+5*i,2-12*i,8,Gold,Peach,2);
                    break;
                default:
                    At(x,y+25);
                    E(0,59,55,9,K,.4f);
                    float jump=Abs(Sin(Time*3.4f));
                    Tile(0,48,108,15,6,Cherry);
                    for(int i=0;i<5;i++) Bulb((i-2)*20,47,4,Lamp,(i+(int)(Time*10))%3!=0);
                    At(x+Kick*29,y+24-jump*45-Jump*40,1+Fire*.15f,-32*Sin(Time*3f)+Kick*105);
                    Ball(0,0,37,Slate,Navy,5);
                    E(-6,-8,22,18,0x8fabe0);
                    Arc(-1,-1,31,31,3.65f,5.57f,6,White);
                    Arc(0,0,32,32,.27f,1.48f,4,Cherry);
                    Spark(-23,-29,17,White);
                    break;
            }
        }
    }
}

using static UnityEngine.Mathf;

namespace Sillyeok
{
    internal partial struct MidwayInk
    {
        void Glazing(float x,float y,float w,float h,int ink=Sky)
        {
            Tile(x,y,w,h,6,Blue,3);
            Panel(x,y-3,w-2,h-6,5,ink);
            Q(x-w*.34f,y+h*.32f,x-w*.06f,y+h*.32f,x+w*.34f,y-h*.43f,x+w*.09f,y-h*.43f,White,.85f);
        }
        void Windows(int count,float x,float y,float interval,int color)
        {
            for(int i=0;i<count;i++) {
                float dx=x+i*interval;
                Glazing(dx,y,interval-6,27,color);
                if(i%3!=0) {
                    Dot(dx+2,y-1,7,K);
                    E(dx+2,y+8,10,5,K);
                }
            }
        }
        void Departure(float x,float y)
        {
            switch(Zone) {
                case 25:
                    At(x,y,1.08f,0,Left);
                    E(0,55,133,10,K,.26f);
                    Tile(0,3,224,86,21,Gold,5);
                    Panel(-9,-37,183,11,5,Cream);
                    Windows(5,-89,-13,29,Sky);
                    Glazing(83,-12,46,37);
                    Tile(40,8,31,65,5,Navy);
                    Glazing(40,-7,21,27);
                    Box(-38,17,158,9,Cherry);
                    Box(-38,24,144,3,K);
                    Tile(101,36,27,14,5,Slate);
                    Bulb(100,16,8,Lamp,true); Bulb(-105,33,5,Cherry,true);
                    DrawWheel(-69,43,20); DrawWheel(73,43,20);
                    Box(84,-39,34,11,K); Box(84,-39,27,6,Lamp);
                    break;
                case 26:
                    At(x,y+8,1,3*Sin(Time*1.76f),Left);
                    Steam(-52,-75);
                    Tile(-53,-54,29,40,2,Cherry);
                    Box(-53,-70,34,6,Navy);
                    Tile(12,-28,127,38,8,Cream);
                    Windows(4,-31,-29,28,Teal);
                    Tile(4,-1,185,29,5,Cream);
                    for(int j=0;j<8;j++) Dot(-69+j*21,-4,6,Navy);
                    Q(-114,1,113,-11,85,36,-86,36,K);
                    Q(-106,5,105,-6,83,31,-84,31,Blue);
                    L(-95,17,94,8,7,Cream);
                    Ball(36,14,14,Cherry,Brown);
                    Dot(36,14,8,White); Dot(36,14,5,Navy);
                    Wake(122);
                    break;
                case 27:
                    At(x,y,1,0,Left);
                    E(-64,45,209,8,K,.29f);
                    for(int j=0;j<2;j++) {
                        int a=-j*177;
                        Q(a-93,31,a-93,-32,a+62,-32,a+99,31,K);
                        Q(a-87,29,a-87,-27,a+59,-27,a+91,29,Cream);
                        Windows(4,a-68,-5,33,Gold);
                        L(a-87,19,a+89,19,9,Cherry);
                        DrawWheel(a-57,34,11,1.6f); DrawWheel(a+54,34,11,1.6f);
                    }
                    Q(53,-19,63,-19,78,5,53,5,K);
                    Bulb(85,20,6,Lamp,true);
                    At(x,y,1,0,Left);
                    for(int i=0;i<6;i++) E(-273-8*i,-15+8*i,75+35*Sin(Time*4+i),2,Cream,.6f);
                    break;
                case 28:
                    float slope=-.099f*Left;
                    float rail=144+(x-800)*slope;
                    At(0,0);
                    L(-80,144-880*slope,1680,144+880*slope,8,K);
                    L(-80,141-880*slope,1680,141+880*slope,2,Cream);
                    At(x,rail,1,6*Sin(Time));
                    L(0,0,0,44,10,K); L(0,0,0,42,4,Gold);
                    DrawWheel(-12,-3,10); DrawWheel(12,-4,10);
                    Tile(0,87,127,94,30,Cherry,5);
                    Panel(0,78,125,47,8,Navy);
                    Windows(3,-40,78,39,Sky);
                    Tile(0,48,101,12,6,Gold);
                    Box(0,115,105,4,Cream);
                    Star(0,113,14,K); Star(0,113,11,Gold);
                    break;
                default:
                    At(x,y+9*scene.Wind,1.04f,-9+3*scene.Wind,Left);
                    for(int i=0;i<5;i++) E(-93-i*32,9+16*Sin(i*.5f+Time),18+i*7,6+i*3,White,.64f-i*.091f);
                    Q(-81,8,-115,-51,-81,-48,-42,0,K);
                    Q(-77,3,-107,-46,-84,-43,-48,1,Cherry);
                    T(-4,-8,-36,-54,40,-1,K);
                    E(0,3,103,29,K); E(0,1,99,25,Cream);
                    Arc(0,0,97,24,.18f,2.93f,7,Cherry);
                    Windows(3,-51,-3,24,Teal);
                    E(51,-8,24,15,K); E(51,-9,20,12,Blue);
                    E(56,-14,11,4,Sky);
                    Q(-10,6,-61,62,-30,62,42,11,K);
                    Q(-8,9,-51,58,-33,58,33,12,Gold);
                    L(-42,46,-20,47,7,Cherry);
                    Tile(88,0,27,29,10,Cherry);
                    E(107,0,11,63,Navy,.42f);
                    E(107,0,5,2+57*Abs(Cos(Time*19)),Cream,.85f);
                    Ball(108,1,10,Gold,Peach);
                    break;
            }
        }
    }
}

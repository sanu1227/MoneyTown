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
                    // A bump rocks the commuters. A teammate getting hit
                    // makes everyone in a window stare.
                    float shift=Kick*(i%2==0?4:-4);
                    Dot(dx+2+shift,y-1-3*Jump,7,K);
                    E(dx+2+shift*.6f,y+8-2*Jump,10,5,K);
                    if(Oops>.14f) {
                        Dot(dx+shift,y-2-3*Jump,2,White,Oops);
                        Dot(dx+5+shift,y-2-3*Jump,2,White,Oops);
                    }
                }
            }
        }
        float CabinRail(float x) => (scene.Arena?74:144)-(x-800)*(scene.Arena?.04f:.099f)*Left;
        float CabinSize(float x) => scene.Arena?
            Lerp(SmoothStep(.33f,.69f,InverseLerp(188,540,Abs(x-800))),1,RideFocus):1;

        void Departure(float x,float y)
        {
            switch(Zone) {
                case 25:
                    At(x-Left*12*Kick,y-3*Jump,1.08f,4*Kick,Left);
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
                    At(x,y+8+9*Kick,1,3*Sin(Time*1.76f)+8*Kick,Left);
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
                    float zoom=scene.Arena?1:1.26f;
                    At(x-Left*21*Kick,y,zoom,0,Left);
                    E(-78,45,196,8,K,.44f);
                    Tile(-86,6,58,47,5,0x413455,4);
                    for(int i=0;i<4;i++) L(-88+i*4,-15,-88+i*4,23,2,Slate,.77f);
                    for(int j=0;j<2;j++) {
                        int a=-j*188;
                        float rear=j==0?62:84;
                        Q(a-93,31,a-93,-32,a+rear,-32,a+92,31,K);
                        Q(a-87,29,a-87,-27,a+rear-3,-27,a+86,29,0xc8244f);
                        Q(a-87,19,a-87,-19,a+rear-2,-19,a+79,19,Cream);
                        L(a-82,-29,a+rear-3,-29,2,0xff775f);
                        Windows(4,a-68,-5,33,Gold);
                        L(a-87,19,a+84,19,7,0x881b48);
                        L(a-86,22,a+81,22,2,Gold);
                        L(a-37,10,a-37,28,2,0x952149);
                        L(a+30,10,a+30,28,2,0x952149);
                        Tile(a+51,1,20,42,4,Cherry,2);
                        Box(a+51,-6,12,16,K);
                        Box(a+51,-8,9,12,Sky);
                        L(a+44,16,a+58,16,2,Gold);
                        Tile(a-39,-36,67,10,3,Slate,2);
                        DrawWheel(a-57,34,11,1.6f); DrawWheel(a+54,34,11,1.6f);
                    }
                    Q(65,-16,72,-14,80,5,65,5,K);
                    Bulb(85,20,6,Lamp,true);
                    At(x-Left*21*Kick,y,zoom,0,Left);
                    for(int i=0;i<6;i++) E(-273-8*i,-15+8*i,75+35*Sin(Time*4+i),2,Cream,.6f);
                    break;
                case 28:
                    At(0,0);
                    L(-80,CabinRail(-80),1680,CabinRail(1680),8,K);
                    L(-80,CabinRail(-80)-3,1680,CabinRail(1680)-3,2,Cream);
                    At(x,CabinRail(x),CabinSize(x),6*Sin(Time)+19*Kick);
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
                    At(x,y+9*scene.Wind-23*Jump,1.04f,-9+3*scene.Wind-16*Kick,Left);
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

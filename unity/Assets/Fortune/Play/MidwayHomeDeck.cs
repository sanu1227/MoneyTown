using static UnityEngine.Mathf;

namespace Sillyeok
{
    internal partial struct MidwayInk
    {
        void HomeDeck()
        {
            switch(Zone) {
                case 25:
                    for(int d=-1;d<=1;d+=2) {
                        Tile(d*133,50,70,42,12,Navy);
                        Tile(d*133,58,49,12,6,DeckGrey);
                        Tile(d*188,-21,32,48,6,Lapis);
                        L(d*180,11,d*186,-29,6,K);
                        Tile(d*188,-33,26,27,6,Steel);
                    }
                    Tile(0,5,366,99,21,0xd59338);
                    Tile(0,-14,333,52,13,DeckBlue);
                    Box(0,-14,8,52,Navy);
                    Tile(0,36,380,29,10,0xe7a845);
                    Tile(0,39,147,36,5,K);
                    for(int i=-1;i<=1;i++) Box(0,39+i*9,124,4,Steel);
                    for(int d=-1;d<=1;d+=2) {
                        Tile(d*145,34,62,29,6,Lapis);
                        Bulb(d*135,34,9,LitEdge,true);
                        Bulb(d*155,34,6,Peach,Sin(Time*3)>0);
                        float x=d*135;
                        Q(x-7,35,x+7,35,x+62,80,x-24,80,LitEdge,.17f+.16f*scene.Flash);
                    }
                    break;
                case 26:
                    SurfaceFoam(0);
                    Slat(220,146,0,69,K); Slat(214,143,3,62,0x9c423e);
                    Slat(203,164,12,34,DeckBlue);
                    Slat(149,225,-51,64,K); Slat(146,216,-47,55,Cream);
                    Slat(136,189,-39,42,0xce8d5e);
                    for(int d=-1;d<=1;d+=2) {
                        for(int i=0;i<3;i++) {
                            float x=(i*37+47)*d;
                            Dot(x,32,14,K); Dot(x,32,11,Gold); Dot(x,32,8,Lapis);
                            Dot(x-3,29,3,Sky);
                        }
                        float at=d*173;
                        Tile(at,-31,12,70,4,Steel);
                        Tile(at,-58,28,27,7,DeckBlue);
                        Bulb(at,-58,10,d<0?0x8df9bb:Cherry,true);
                        Arc(at,11,26,23,0,Tau,14,K);
                        Arc(at,11,22,20,7*Press,7*Press+Tau,7,Navy);
                        Arc(at,11,22,20,-.84f+Press,.12f+Press,4,DeckGrey);
                    }
                    SurfaceFoam(1);
                    break;
                case 27:
                    for(int i=-5;i<=5;i++) {
                        float x=i*42+Repeat(14*Time,42)-21;
                        Tile(x,10,26,108,4,Leather);
                        Box(x-6,10,3,106,0xec966e);
                        Box(x+6,9,3,103,Brown);
                    }
                    for(int d=-1;d<=1;d+=2) {
                        Tile(0,d*33+12,473,14,3,DeckBlue);
                        Box(0,d*33+8,471,5,Steel);
                        float x=d*188;
                        Tile(x,-27,18,64,4,0xe5af5d);
                        Tile(x,-61,47,73,12,Navy);
                        for(int i=-1;i<=1;i+=2) Bulb(x,-61+i*16,10,
                            i<0?Cherry:0x5fe599,scene.LastQuarter==(i<0));
                        Tile(x,3,47,13,4,DeckGrey);
                    }
                    break;
                case 28:
                    for(int d=-1;d<=1;d+=2) {
                        for(int i=0;i<2;i++) {
                            float x=d*(164-54*i),to=d*(209+7*i);
                            L(x,9,to,-93,10,K); L(x,9,to,-93,4,Steel);
                        }
                        Ball(d*212,-92,16,Steel,DeckGrey);
                        Dot(d*212,-92,7,K);
                    }
                    Tile(0,8,378,96,29,0xbd4955);
                    Tile(0,-12,373,77,26,Cream);
                    for(int i=-2;i<=2;i++) {
                        Tile(i*68,-13,58,49,11,0x4481a9);
                        Q(i*68-19,0,i*68+4,-31,i*68+16,-31,i*68-7,0,Sky,.35f);
                    }
                    Tile(0,49,319,31,11,Brick);
                    for(int d=-1;d<=1;d+=2) {
                        Tile(d*146,42,52,13,5,Steel);
                        Bulb(d*142,42,6,LitEdge,true);
                    }
                    break;
                default:
                    Runway();
                    break;
            }
        }

        void Runway()
        {
            Slat(126,232,-68,148,K);
            Slat(123,223,-64,140,0x444864);
            Slat(109,201,-61,134,Steel);
            Slat(105,193,-61,134,0x494b6a);
            for(int j=0;j<3;j++) {
                float y=j*22+8;
                for(int d=-1;d<=1;d+=2)
                    Q(0,y,63*d,y+13,65*d,y+20,0,y+7,0xdfcd92);
            }
            for(int d=-1;d<=1;d+=2) {
                for(int j=0;j<4;j++) {
                    float x=d*(113+j*30), y=-54+j*42;
                    bool on=scene.Flash>.3f || (j+FloorToInt(Time*3))%4==0;
                    Tile(x,y,23,10,4,DeckBlue);
                    Bulb(x,y-7,5+j,on?LitEdge:Sky,on || scene.Strength==0);
                }
                float at=d*184,tilt=7*Sin(Time*2)+Press*17;
                Tile(at,-23,8,71,3,Steel);
                Bulb(at,-62,7,Cherry,true);
                for(int j=0;j<4;j++) {
                    float y=-50+tilt*j*.25f,h=13-j*2;
                    Q(at+j*14*d,y-h,at+j*14*d,y+h,
                        at+(j+1)*14*d,y+h-2+tilt*.25f,at+(j+1)*14*d,y-h+2+tilt*.25f,j%2==0?Brick:Cream);
                }
                Tile(at,14,28,11,3,Navy);
            }
        }
    }
}

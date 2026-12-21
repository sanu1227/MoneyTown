using static UnityEngine.Mathf;

namespace Sillyeok
{
    internal partial struct MidwayInk
    {
        void ShopDeck()
        {
            switch(Zone) {
                case 10:
                    Slat(154,182,-57,118,K); Slat(151,178,-54,112,Cream);
                    for(int j=-3;j<=3;j++) {
                        float a=42*j,b=50*j;
                        Q(a-11,-54,a+11,-54,b+13,58,b-13,58,0xd45144);
                    }
                    Tile(0,56,373,15,5,Cream);
                    Tile(0,-4,323,68,16,Brick);
                    Tile(0,-6,311,56,13,Peach,2);
                    for(int d=-1;d<=1;d+=2) {
                        for(int j=0;j<5;j++) {
                            float x=(162+j*11-j%2*22)*d;
                            float y=-42+15*j+7*Sin(j*4)-Press*(j+1)*3;
                            E(x,y,16,14,K);
                            Dot(x,y,12,0xde9451);
                            for(int i=0;i<3;i++) Dot(x+7*Cos(i*2),y+6*Sin(i*2)-4,8,i==0?Gold:Cream);
                            Dot(x-1,y-3,4,0xe8b062);
                        }
                    }
                    Tile(0,43,110,32,13,Gold);
                    for(int i=-1;i<=1;i++) Star(i*28,43,i==0?13:9,Brick,Time*.15f);
                    break;
                case 11:
                    for(int d=-1;d<=1;d+=2) {
                        Tile(124*d,56,53,30,7,Navy);
                        Tile(124*d,61,41,13,5,DeckGrey);
                        L(113*d,61,133*d,61,3,Steel);
                    }
                    Tile(0,4,375,102,21,Leather);
                    Tile(0,-9,375,86,18,0xdf9150);
                    Tile(0,-14,350,63,14,0xb96340,2);
                    for(int d=-1;d<=1;d+=2) {
                        Tile(d*112,4,32,104,6,Brown);
                        Box(d*112,1,22,97,Leather);
                        Latch(d*112,35,Gold);
                        L(d*187,19,d*205,29+12*Press,5,Navy);
                        float y=26+11*Press;
                        Tile(d*203,y,31,46,4,d>0?Sky:Cream);
                        Box(d*203,y+4,21,4,Leather); Dot(d*203,y-14,3,Navy);
                        Box(d*203,y+12,15,3,Leather);
                        for(int i=-1;i<=1;i+=2) Dot(d*162,i*27-5,5,Gold);
                    }
                    Tile(0,50,125,34,11,Brown);
                    Tile(0,49,89,14,5,Leather);
                    break;
                case 12:
                    Tile(0,16,393,102,13,DeckGrey);
                    Tile(0,-10,392,91,16,Steel);
                    Tile(0,-12,352,61,9,DeckBlue);
                    Tile(0,-11,327,49,5,Sea);
                    for(int d=-1;d<=1;d+=2) {
                        float x=d*154;
                        Panel(x,-6,58,71,4,Cream);
                        for(int i=-6;i<=6;i++)
                            Box(x+i*4,-13,i%3==0?3:1.75f,43+(i%2)*5,Navy);
                        Box(x,17,42,5,Leather);
                        float y=-8+23*Sin(Time*2+d*.1f);
                        Glow(x,y,58,14,Cherry,.48f);
                        Box(x,y,70,4,Cherry); Box(x,y,67,1.3f,Cream);
                    }
                    Tile(0,49,147,21,6,DeckBlue);
                    Q(-45,46,45,46,38,79,-52,79,Cream);
                    for(int i=0;i<4;i++) Box(-7-i*1.6f,52+i*7,60-i%2*21,2,DeckGrey);
                    for(int i=0;i<3;i++) Bulb(143+i*16,50,5,i==2?Teal:LitEdge,scene.Flash>0 || i==2);
                    break;
                case 13:
                    Tile(0,13,415,95,25,DeckGrey);
                    Tile(0,-5,418,86,18,Navy);
                    for(int j=-7;j<=7;j++) {
                        Tile(j*27,-5,23,76,6,DeckGrey,2);
                        Box(j*27+8*Sin(Time*4),-5,5,68,Steel);
                    }
                    for(int j=-6;j<=6;j++) {
                        Dot(j*29,49,9,K); Dot(j*29,49,6,Steel);
                        float u=Time*3;
                        L(j*29-4*Cos(u),49-4*Sin(u),j*29+4*Cos(u),49+4*Sin(u),3,DeckBlue);
                    }
                    for(int d=-1;d<=1;d+=2) {
                        float x=d*(158+27*Sin(Time*.69f)),y=-22-22*Abs(Press);
                        Tile(x,y,67,52,5,0xd1864c);
                        Q(x-34,y-25,x+34,y-25,x+43,y-39,x-23,y-39,K);
                        Q(x-29,y-27,x+31,y-27,x+39,y-37,x-21,y-37,0xebb26b);
                        Box(x,y-17,12,18,Cream);
                        L(x,y-25,x+9,y-36,11,Cream);
                        Box(x+13,y+11,29,17,White);
                        for(int i=0;i<5;i++) Box(x+4+4*i,y+11,i%2==0?2:1,11,K);
                    }
                    break;
                default:
                    // Porcelain ring and a pair of mismatched utensils.
                    Plinth(178,55,0x929ab8,0xeae6cb);
                    E(0,-2,161,47,0x437995); E(0,-2,154,44,Cream);
                    E(0,-2,129,36,0xc1b8ac);
                    E(0,2,126,32,0xe1dac4);
                    for(int d=-1;d<=1;d+=2) {
                        float x=d*197,tip=-25-16*Press;
                        L(x,tip,x+6*d,56,18,K);
                        L(x,tip,x+6*d,56,12,Steel);
                        L(x-1,tip,x+6*d-1,53,3,White);
                        if(d<0) {
                            Tile(x,tip,32,19,8,Steel);
                            for(int i=-1;i<=1;i++) {
                                L(x+i*12,tip-32,x+i*12,tip,8,K);
                                L(x+i*12,tip-30,x+i*12,tip,4,White);
                            }
                        } else {
                            E(x,tip-3,24,34,K); E(x,tip-3,20,30,Steel);
                            E(x+2,tip-5,15,26,DeckGrey);
                            E(x-5,tip-14,6,11,White);
                        }
                    }
                    break;
            }
        }
    }
}

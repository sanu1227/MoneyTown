using static UnityEngine.Mathf;

namespace Sillyeok
{
    internal partial struct MidwayInk
    {
        void PartyDeck()
        {
            switch(Zone) {
                case 20:
                    Plinth(199,49,0xb04258,0xdc8557);
                    E(0,-4,177,42,0xf8d38d);
                    for(int i=-6;i<=6;i++) {
                        float x=i*31,y=52*Cos(i*.18f);
                        T(x-19,y,x+19,y,x+7*Sin(Time*2+i*.4f)-16*Press,y+21,K);
                        T(x-14,y+1,x+14,y+1,x+6*Sin(Time*2+i*.4f)-12*Press,y+17,i%2==0?Gold:Cherry);
                        Dot(x,y,4,Cream);
                    }
                    for(int d=-1;d<=1;d+=2) {
                        float x=177*d,y=12*Press;
                        Tile(x,y-3,66,45,8,Brick);
                        for(int i=-1;i<=1;i++) {
                            L(x+20*i-10,y-19,x+20*i,y+16,4,Cream);
                            L(x+20*i+10,y-19,x+20*i,y+16,4,Cream);
                        }
                        E(x,y-21,37,14,K); E(x,y-22,33,11,Cream);
                        L(x,y-32,x+d*40,y-63,8,K);
                        L(x,y-32,x+d*40,y-63,4,0xe9b06d);
                        Ball(x,y-32,10,LitEdge,Leather);
                    }
                    break;
                case 21:
                    Slat(128,183,-47,107,K); Slat(125,178,-44,101,Plum);
                    Slat(114,155,-35,80,0x94639e);
                    Tile(0,53,371,16,4,0xe0a666);
                    for(int d=-1;d<=1;d+=2) {
                        for(int j=0;j<2;j++) {
                            float x=(168-j*24)*d,y=6+19*j;
                            float a=x+d*(17+14*j),b=y-79+13*j+10*Press;
                            L(x,y,a,b,38,K);
                            L(x,y,a,b,31,j==0?Brick:DeckBlue);
                            for(int k=0;k<3;k++) {
                                float t=k*.32f+.12f;
                                L(Lerp(x,a,t),Lerp(y,b,t),Lerp(x,a,t+.11f),Lerp(y,b,t+.11f),31,Gold);
                            }
                            E(a,b,21,10,K); E(a,b,18,7,Steel); E(a,b,11,5,K);
                            for(int k=0;k<3;k++) {
                                float life=Repeat(Time*.58f+k*.34f+j*.24f,1);
                                Spark(a+d*(k+1)*8*life,b-4-32*life,7*(1-life)+scene.Flash*5,LitEdge);
                            }
                        }
                        Tile(d*167,22,103,28,8,Navy);
                        Star(d*167,20,15,Gold,Time*.34f);
                    }
                    break;
                case 22:
                    Tile(0,10,347,93,8,Lapis);
                    Tile(0,-8,363,90,11,DeckGrey);
                    Tile(0,42,266,38,4,Navy);
                    for(int i=-6;i<=6;i++) {
                        float x=i*19,y=42+11*Sin(Time*3+i*.63f)*(1-Abs(i/7f));
                        Box(x,42,3,27,Steel);
                        Tile(x,y,14,7,1,i%3==0?Cherry:Cream,2);
                    }
                    for(int d=-1;d<=1;d+=2) {
                        float x=d*168;
                        Tile(x,4,58,51,7,DeckBlue);
                        Ball(x,4,18,Steel,DeckGrey);
                        L(x,-14,x,-75,11,K); L(x,-14,x,-75,5,Slate);
                        Bulb(x,-76,8,LitEdge,true);
                        for(int j=0;j<2;j++) {
                            float t=Repeat(Time*.67f+j*.5f,1);
                            float angle=d==1?0:PI,r=18+t*29;
                            Arc(x,-76,r,r,angle-.82f,angle+.82f,4,Sky,1-t);
                        }
                    }
                    break;
                case 23:
                    Tile(0,9,387,107,8,K);
                    Tile(0,-7,388,93,12,0x6a5590);
                    Tile(0,46,302,46,6,Navy);
                    for(int j=-9;j<=9;j++) {
                        int n=2+RoundToInt(1.6f*(1+Sin(j*.81f+Time*3.6f)));
                        for(int k=0;k<n;k++) Box(j*14,61-7*k,10,5,k==4?LitEdge:k==3?Pink:Teal);
                    }
                    for(int d=-1;d<=1;d+=2) {
                        float x=d*176;
                        Tile(x,-16,86,125,13,Navy);
                        Tile(x,-16,75,114,9,DeckBlue,2);
                        for(int j=0;j<2;j++) {
                            float y=j==0?-49:5,r=j==0?19:33;
                            Dot(x,y,r+3,K); Dot(x,y,r,Steel); Dot(x,y,r-4,K);
                            Dot(x,y,(r-9)*(.92f+.08f*Sin(Time*6)),DeckGrey);
                            Ball(x,y,r*(.32f+.15f*scene.Flash),j==0?Sky:Pink,Plum);
                            Arc(x,y,r,r,2.4f,4.7f,3,LitEdge,.63f);
                        }
                    }
                    break;
                default:
                    Plinth(186,51,Plum,0xe9ae6d);
                    E(0,-6,166,43,0xa85e6b);
                    for(int j=-5;j<=5;j++) {
                        float x=j*30,y=50*Cos(j*.18f);
                        for(int k=-1;k<=1;k+=2) {
                            L(x-15*k,y-5,x+7*k,y+18,6,K);
                            L(x-15*k,y-5,x+7*k,y+18,3,0xf9ce81);
                        }
                    }
                    for(int d=-1;d<=1;d+=2) {
                        for(int j=0;j<3;j++) {
                            float x=(176+j*22-18)*d+10*Sin(Time*1.46f+j);
                            float y=-61+19*Abs(j-1)+6*Cos(Time*2+j)+Press*14;
                            L(d*164,23,x,y+18,3,Navy);
                            T(x-8,y+31,x,y+18,x+8,y+31,K);
                            E(x,y,21,28,K);
                            E(x,y,18,25,j==0?Pink:j==1?Sky:Gold);
                            E(x-6,y-12,5,8,White,.85f);
                        }
                        Ball(d*164,22,10,Steel,DeckGrey);
                    }
                    break;
            }
        }
    }
}

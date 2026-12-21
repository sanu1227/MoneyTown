using static UnityEngine.Mathf;

namespace Sillyeok
{
    internal partial struct MidwayInk
    {
        void NightDeck()
        {
            switch(Zone) {
                case 15:
                    for(int i=0;i<8;i++) {
                        float a=i*Tau/8+PI/8,b=a+PI/4;
                        T(0,0,232*Cos(a),71*Sin(a)+6,232*Cos(b),71*Sin(b)+6,K);
                        T(0,0,228*Cos(a),66*Sin(a)+5,228*Cos(b),66*Sin(b)+5,i%2==0?DeckBlue:Plum);
                        T(0,0,222*Cos(a),62*Sin(a)-4,222*Cos(b),62*Sin(b)-4,i%2==0?0x649ac0:0x899bc8);
                    }
                    for(int d=-1;d<=1;d+=2) {
                        for(int j=0;j<3;j++) {
                            float x=d*(133+j*32), h=28+(j==1?58:29)-Press*12;
                            float y=j*9-11;
                            Q(x-21,y-h+10,x+13,y-h,x+18,y+16,x-13,y+25,K);
                            Q(x-17,y-h+13,x+10,y-h+5,x+14,y+13,x-10,y+20,Lapis);
                            Q(x-13,y-h+17,x+7,y-h+9,x+10,y+7,x-8,y+13,j==1?0xaa9cde:0x7acee0);
                            float v=y+10-h*(.51f+.16f*Sin(Time*2+j));
                            L(x-8,v+5,x+8,v-12,5,White,.71f);
                            if(j==1) Spark(x+9,y-h+9,6+5*Sin(Time*3+d),White);
                        }
                    }
                    break;
                case 16:
                    Slat(167,206,-54,104,K); Slat(164,199,-50,96,Plum);
                    for(int j=-2;j<=2;j++) {
                        float y=18*j-5, width=162+7*j;
                        Box(0,y,width*2,16,j%2==0?0x604664:0x533e61);
                        for(int i=-1;i<=1;i++) L(88*i+25*(j%2),y-8,88*i+25*(j%2),y+8,2,Navy);
                    }
                    Tile(0,49,416,22,6,0x412f50);
                    Tile(0,68,328,15,3,0x68465e);
                    for(int d=-1;d<=1;d+=2) {
                        float x=174*d;
                        Tile(x,8,29,63,4,Lapis);
                        Tile(x,31,48,12,4,DeckGrey);
                        Box(x-7,4,5,39,DeckGrey);
                        Tile(x,-45,46,53,4,0x42355e);
                        T(x-35,-66,x,-90,x+35,-66,K);
                        T(x-22,-70,x,-83,x+22,-70,DeckGrey);
                        int c=scene.LastQuarter?0xff9184:0x9bfdd9;
                        float k=.72f+.11f*Sin(Time*3+d)+scene.Flash*.26f;
                        Glow(x,-43,63,75,c,k*.45f);
                        Panel(x,-44,32,38,14,c,k);
                        Box(x,-44,4,38,Navy); Box(x,-44,32,4,Navy);
                    }
                    break;
                case 17:
                    Tile(0,1,365,108,8,Navy);
                    Tile(0,5,343,82,4,DeckBlue,2);
                    Tile(0,48,315,28,4,K);
                    for(int j=-3;j<=3;j++) {
                        float x=42*j;
                        Q(x-4,37,x+14,37,x+4,60,x-14,60,Cream);
                    }
                    for(int d=-1;d<=1;d+=2) {
                        float x=d*169,y=-9;
                        Ball(x,y,45,Steel,DeckGrey);
                        Dot(x,y,13,Navy); Dot(x,y,7,Gold);
                        for(int i=0;i<5;i++) {
                            float a=Tau*i/5+Time*.77f+.4f*Press;
                            Dot(x+29*Cos(a),y+29*Sin(a),9,K);
                        }
                        float u=x+7*d;
                        L(u,-4,u+35*d,49,13,K);
                        for(int j=0;j<5;j++) Box(u+d*8*j,12*j,6,6,Cream);
                    }
                    break;
                case 18:
                    Plinth(209,56,Leather,0xe6b869);
                    E(0,-3,194,51,Brown); E(0,-3,178,46,0xf5dfaf);
                    for(int i=0;i<24;i++) {
                        float a=Tau*i/24,u=Cos(a),v=Sin(a);
                        L(172*u,43*v-2,(i%2==0?144:158)*u,(i%2==0?35:39)*v-2,i%2==0?5:3,Leather);
                    }
                    for(int j=0;j<2;j++) {
                        float a=Time*(j==0?.14f:.92f)+j*2+.14f*Press;
                        float c=Cos(a),s=Sin(a);
                        float x=(j==0?110:168)*c,y=42*s-3;
                        L(-38*c,-13*s-3,x,y,9,K);
                        L(-38*c,-13*s-3,x,y,4,j==0?Brick:0x99602c);
                        Dot(x,y,6,K); Dot(x,y,4,LitEdge);
                    }
                    for(int d=-1;d<=1;d+=2) Ball(d*171,-17,13,LitEdge,Leather);
                    break;
                default:
                    Tile(0,10,358,104,14,DeckGrey);
                    Tile(0,-9,374,91,14,Steel);
                    Tile(0,-9,345,68,8,Sea);
                    for(int i=-6;i<=6;i++) Box(i*24,-9,2,66,0x91e6ef,.4f);
                    for(int i=-1;i<=1;i++) Box(0,i*16-9,341,2,0x91e6ef,.4f);
                    Tile(0,47,186,20,6,Navy);
                    for(int i=0;i<14;i++) Box(i*12-78,47,8,12,Sin(i*.38f-Time*3)>0?0x7fe89e:Sea);
                    for(int d=-1;d<=1;d+=2) {
                        float x=d*173, level=-10+4*Sin(Time*2+d)+15*Press;
                        Tile(x,-49,23,43,5,Steel);
                        Tile(x,-69,33,12,5,DeckGrey);
                        Q(x-14,-44,x+14,-44,x+50,26,x-50,26,K);
                        Q(x-9,-45,x+9,-45,x+43,22,x-43,22,Steel);
                        int c=d>0?0x29cdf4:0x96eb61;
                        float w=30+level*.5f;
                        Q(x-w,level,x+w,level,x+38,18,x-38,18,c);
                        E(x,level,w,6,White,.78f);
                        for(int j=0;j<3;j++) {
                            float u=Repeat(Time*.6f+j*.334f,1);
                            Dot(x+9*Sin(j*3+u),Lerp(16,level-22,u),3+u*2,White,1-u);
                        }
                        L(x-32,12,x-13,-31,4,White);
                    }
                    break;
            }
        }
    }
}

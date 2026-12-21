using static UnityEngine.Mathf;

namespace Sillyeok
{
    internal partial struct MidwayInk
    {
        void WaterDeck()
        {
            SurfaceFoam(0);
            switch(Zone) {
                case 5:
                    Plinth(212,62,0xc45446,Cream);
                    for(int j=0;j<8;j++) {
                        float a=(j+.25f)*Tau/8+.05f*Sin(Time);
                        Arc(0,-2,212,62,a,a+.42f,57,0xd4523c);
                        Arc(0,-2,204,58,a,a+.36f,5,White,.5f);
                    }
                    E(0,-4,150,42,K); E(0,-4,146,39,0x2693ba);
                    E(0,-2,137,34,0x50b8cc);
                    for(int d=-1;d<=1;d+=2) {
                        Arc(148*d,2,73,43,.13f,PI-.09f,8,K);
                        Arc(148*d,2,71,42,.13f,PI-.09f,4,0xe2b778);
                        E(183*d,1,10,7,K); E(183*d,1,7,4,Gold);
                    }
                    break;
                case 6:
                    for(int d=-1;d<=1;d+=2) {
                        for(int j=0;j<2;j++) {
                            float x=d*(172+j*32),y=-40+j*27;
                            Tile(x,y+26,21,53,4,Sea);
                            Box(x-5,y+27,4,40,Sky,.43f);
                            Tile(x,y,30,14,2,Steel);
                            E(x,y-6,13,4,K);
                            for(int i=0;i<3;i++) {
                                float life=Repeat(i*.33f+Time*.39f+j*.57f+d*.13f,1);
                                float dx=x+6*Sin(life*7),dy=y-7-life*(49-23*Press);
                                float r=4+(j+life)*3;
                                Arc(dx,dy,r,r,0,Tau,2,Sky,1-life);
                                Dot(dx-2,dy-2,2,White,1-life);
                            }
                        }
                    }
                    Plinth(197,54,0x294d63,0x5285a6);
                    E(0,-4,160,42,K); E(0,-4,156,40,0x325c72);
                    E(0,-4,144,37,0x42a5bb);
                    for(int j=0;j<12;j++) Ball(175*Cos(Tau*j/12),46*Sin(Tau*j/12)-2,6,Steel,DeckBlue,1.5f);
                    Tile(0,53,78,23,7,Navy);
                    for(int i=-2;i<=2;i++) Bulb(i*14,53,4,LitEdge,scene.LastQuarter || Sin(Time*2+i)>.05f);
                    break;
                case 7:
                    Raft();
                    break;
                case 8:
                    // The lower facets split the light, without adding floating
                    // shards in the damage text area.
                    for(int d=-1;d<=1;d+=2) {
                        T(d*202,6,d*161,-77-9*Press,d*137,1,K);
                        T(d*196,4,d*161,-66-9*Press,d*143,-1,0xa5e8ff);
                        T(d*191,3,d*161,-66-9*Press,d*169,-2,0x7b92dd);
                        T(d*173,0,d*206,-43,d*213,3,K);
                        T(d*177,0,d*204,-34,d*208,3,0xb5fcfc);
                        Q(0,-56,d*144,-40,d*227,12,0,30,Navy);
                        Q(0,30,d*227,12,d*157,69,0,78,Navy);
                        Q(0,-52,d*141,-36,d*219,13,0,42,0xa5d9ef);
                        Q(0,42,d*219,13,d*155,65,0,74,0x599dcf);
                        T(d*96,29,d*140,24,d*153,65,0x42699c);
                        T(d*98,33,d*110,66,d*52,36,0x93daf7);
                        T(d*44,36,d*17,69,d*5,37,0x5cb9cc);
                        L(0,42,d*213,14,4,White);
                        L(d*184,-6,d*131,-28,6,White,.73f);
                        Spark(d*162,-48,8+5*Sin(Time*2+d)+6*scene.Flash,White);
                    }
                    break;
                default:
                    Slat(140,230,-58,95,Navy); Slat(138,220,-53,86,Steel);
                    Slat(114,169,-46,81,Sea);
                    for(int d=-1;d<=1;d+=2) {
                        L(d*134,-52,d*192,37,19,K);
                        L(d*134,-52,d*192,37,12,0xd05242);
                        float x=200*d;
                        Tile(x,35,46,33,9,Peach);
                        E(x,38,16,12,K); E(x,37,11,7,DeckBlue);
                        L(x-8,37+6*Sin(Time*7),x+8,37-6*Sin(Time*7),4,Sky);
                        for(int i=0;i<3;i++) {
                            float s=Repeat(Time*.8f+i*.36f,1);
                            L(x+i*d*8-10,53+s*12,x+i*d*8-13,61+s*21,4,White,1-s);
                        }
                    }
                    Tile(0,42,327,29,7,Cream);
                    for(int j=-8;j<8;j++) Box(j*20+10,j%2==0?35:49,20,14,Navy);
                    break;
            }
            SurfaceFoam(1);
        }

        void SurfaceFoam(int front)
        {
            for(int d=-1;d<=1;d+=2) for(int j=0;j<4;j++) {
                float phase=Repeat(Time*.37f+d*.07f+j*.246f+front*.1f,1);
                float x=d*(front==0?224:101+37*j)+12*Sin(phase*7);
                float y=front==0?-20+phase*54:66+7*Sin(phase*Tau)-3*j;
                E(x,y,32*Sin(phase*PI),3,Sea,.43f);
                E(x-8,y-2,19*Sin(phase*PI),1.9f,White,.87f);
            }
        }

        void Raft()
        {
            for(int j=0;j<5;j++) {
                float y=j*24-44;
                int width=153+j*13;
                Tile(0,y+5,2*width,30,12,Brown);
                Tile(0,y,2*width,23,10,j%2==0?0xd89453:0xbf744b,2);
                L(26*j-125,y+1,26*j+70,y+1,2,Leather);
                L(-width+14,y-7,width-12,y-7,3,0xedbb74);
                for(int d=-1;d<=1;d+=2) {
                    E(d*(width-11),y,12,12,K); E(d*(width-11),y,9,9,0xd9a169);
                    E(d*(width-11),y,5,5,Leather);
                    for(int i=0;i<2;i++) {
                        float x=d*(105+i*11+j*9);
                        L(x-4*d,y-12,x+6*d,y+14,12,K);
                        L(x-4*d,y-12,x+6*d,y+14,8,0xeac77c);
                        L(x-5,y-1,x+5,y-6,2,Leather);
                    }
                }
            }
            for(int d=-1;d<=1;d+=2) {
                float x=d*181;
                Tile(x,-14,30,65,6,Leather);
                E(x,-47,19,9,K); E(x,-47,15,6,0xe1a16b); E(x,-47,8,3,Leather);
                for(int j=0;j<3;j++) {
                    L(x-20,-32+j*9,x+20,-26+j*9,13,K);
                    L(x-20,-32+j*9,x+20,-26+j*9,8,0xf0ca86);
                }
                for(int j=0;j<2;j++) {
                    float y=-27+7*j+Sin(Time+d)*2;
                    L(x+d*12,y,x+d*42,y+14,9,K);
                    L(x+d*12,y,x+d*42,y+14,4,0xe4c48b);
                }
            }
        }
    }
}

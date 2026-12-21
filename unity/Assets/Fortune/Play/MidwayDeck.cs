using static UnityEngine.Mathf;

namespace Sillyeok
{
    internal partial struct MidwayInk
    {
        // Fixed scenery under the performers. Keep a quiet patch 200 px wide
        // for the contact shadow. No part of this mesh is a target or a meter.
        const int DeckBlue=0x405583, DeckGrey=0x6977a4, Steel=0xb1bdd8, Brick=0xbc4245,
            Lapis=0x29436b, Plum=0x693868, Leather=0x9b5845, Sea=0x24758d;
        float Press => scene.Pressure;
        int LitEdge => scene.Flash>0?(scene.Repair?0x78ffd9:0xffdc7f):scene.LastQuarter?0xff7365:0xffdc82;
        float DeckScale => .94f-scene.Roll*.08f;
        float DeckTop => scene.DeckY+7*Press;

        internal void ShowDeck()
        {
            At(800,scene.DeckY,DeckScale);
            E(5,26,228,63,K,.21f);
            E(6,22,211,58,K,.17f);
            At(800,DeckTop,DeckScale);
            switch(scene.Area) {
                case 0: ArcadeDeck(); break;
                case 1: WaterDeck(); break;
                case 2: ShopDeck(); break;
                case 3: NightDeck(); break;
                case 4: PartyDeck(); break;
                default: HomeDeck(); break;
            }
            if(scene.Flash<=0) return;
            // Contacts send light along the ground instead of adding another
            // flash above the characters. Heals travel back into the platform.
            float a=scene.Flash, span=scene.Repair?145+78*a:236-75*a;
            Glow(0,6,232,75,LitEdge,.45f*a);
            for(int d=-1;d<=1;d+=2) {
                float t=d==1?0:PI;
                Arc(0,5,span,span*.29f,t-.77f,t+.72f,8,LitEdge,.88f*a);
                Spark(span*d,1,18*a,White);
            }
        }

        void Plinth(float r,float h,int side,int lid)
        {
            E(0,14,r+4,h+4,K);
            E(0,13,r,h,side);
            E(0,-2,r+4,h+4,K);
            E(0,-2,r,h,lid);
            Arc(0,-2,r-2,h-2,.18f,1.69f,3,Cream,.52f);
            Arc(0,-2,r-2,h-2,1.82f,2.75f,3,Cream,.52f);
        }

        void Slat(float back,float front,float y,float height,int ink)
        {
            Q(-back,y,back,y,front,y+height,-front,y+height,ink);
        }

        void Latch(float x,float y,int tone)
        {
            Tile(x,y,22,24,3,tone);
            Box(x,y-8,20,3,Cream,.79f);
            Tile(x,y+1,13,6,2,Brown,2);
            Box(x,y,11,2,Peach);
        }

        void ArcadeDeck()
        {
            switch(Zone) {
                case 0: // The giant winding roll in the prize dispenser.
                    Plinth(204,57,Brick,0xf0ac4f);
                    E(0,-4,186,49,Brick); E(0,-4,172,44,Cream); E(0,-4,153,38,0xd47057);
                    for(int d=-1;d<=1;d+=2) {
                        for(int i=0;i<4;i++) {
                            float a=(i+.3f)*.29f;
                            Bulb(d*190*Cos(a),52*Sin(a),4,LitEdge,scene.LastQuarter || Sin(Time*4-i)>.05f);
                        }
                        Star(d*129,0,13+5*scene.Flash,Cream,Time*.44f);
                    }
                    Tile(0,55,96,18,6,Navy);
                    float tail=80+3*Sin(Time*1.6f)-15*Press;
                    Q(-27,53,27,53,17,tail,-37,tail,0xc95043);
                    Q(-23,53,23,53,14,tail-3,-33,tail-3,Gold);
                    Star(-5,(53+tail)/2,9,Brick);
                    break;
                case 1:
                    Slat(144,208,-56,103,K);
                    Slat(140,203,-52,97,Plum);
                    Slat(128,176,-42,78,0x9d6191);
                    Tile(0,49,408,40,13,0xaf426a);
                    for(int j=-1;j<=1;j++) {
                        int x=j*59;
                        Tile(x,48,54,35,4,Cream);
                        Box(x,36,52,5,Leather,.32f);
                        Star(x,48,14,j==0?Cherry:0xba6934,Press*.4f*j);
                    }
                    for(int d=-1;d<=1;d+=2) {
                        for(int j=0;j<4;j++) Bulb(d*(107+24*j),50,6,LitEdge,scene.Flash>.2f || Sin(Time*4-j)>0);
                        L(d*166,13,d*194,-49+22*Press,13,K);
                        L(d*166,13,d*194,-49+22*Press,6,Steel);
                        Ball(d*194,-49+22*Press,16,Cherry,Brick);
                        Tile(d*166,13,38,17,5,Slate);
                    }
                    break;
                case 2: // Wind-up toy pedestal.
                    for(int j=0;j<14;j++) {
                        float angle=j*Tau/14+Time*.18f+Press*.13f;
                        float x=190*Cos(angle),y=55*Sin(angle);
                        Tile(x,y,44,23,4,DeckGrey);
                    }
                    Plinth(185,50,DeckBlue,0xbfccd9);
                    E(0,-2,158,42,DeckBlue); E(0,-2,146,37,0x859bc1);
                    for(int d=-1;d<=1;d+=2) {
                        L(d*162,7,d*186,-39,17,K); L(d*162,7,d*186,-39,9,0xdc994d);
                        for(int i=-1;i<=1;i+=2) {
                            float x=d*(188+i*16*Sin(Time*.96f+.4f));
                            Arc(x,-46,19,18,0,Tau,11,K);
                            Arc(x,-46,16,15,0,Tau,6,LitEdge);
                        }
                        Ball(166*d,6,11,Steel,DeckGrey);
                    }
                    break;
                case 3:
                    Plinth(211,49,Plum,0xe4a859);
                    E(0,-4,191,42,0xb55167);
                    for(int j=-6;j<=6;j++) {
                        float x=30*j,y=50*Cos(j*.18f);
                        E(x,y,19,17,K); E(x,y,16,14,j%2==0?Brick:Cream);
                        Dot(x,y+10,3,Gold);
                    }
                    for(int d=-1;d<=1;d+=2) {
                        Tile(166*d,-33,10,82,3,0xd89754);
                        for(int j=0;j<5;j++) L(d*161,j*15-69,d*171,j*15-63,5,Cream);
                        float fly=-58+6*Sin(Time*2+d)-14*Press;
                        T(166*d,-74,166*d,-40,d*229,fly,K);
                        T(170*d,-70,170*d,-45,d*220,fly,d==1?Pink:Sky);
                        Ball(166*d,-78,9,LitEdge,Leather);
                        E(d*166,9,20,7,K); E(d*166,8,16,5,Gold);
                    }
                    break;
                default: PinTable(); break;
            }
        }

        void PinTable()
        {
            Slat(155,229,-60,118,K);
            Slat(152,222,-55,108,0xc64559);
            Slat(138,196,-47,96,K);
            Slat(132,188,-42,86,0x38699b);
            Tile(0,57,442,20,6,Brick); Tile(0,57,108,12,4,Navy,2);
            for(int d=-1;d<=1;d+=2) {
                // Mushroom bumpers and hinged flippers.
                float cap=-33+15*Press;
                L(d*149,-9,d*149,cap,34,K);
                E(d*149,-8,36,15,K); E(d*149,-9,31,11,DeckGrey);
                for(int i=0;i<3;i++) {
                    float y=Lerp(-10,cap,i*.34f);
                    L(d*164,y+2,d*134,y-3,4,Steel);
                }
                E(d*149,cap,34,17,K); E(d*149,cap-2,31,13,scene.LastQuarter?Cherry:Gold);
                E(d*149,cap-4,19,9,Brick); E(d*149-5,cap-7,8,3,White);
                float y2=44-24*Press;
                L(d*142,25,d*65,y2,21,K);
                L(d*142,25,d*65,y2,14,Peach);
                Ball(d*142,25,12,LitEdge,Brick);
                Ball(d*65,y2,7,Peach,Brick);
            }
            Ball(153*Sin(Time*.8f),-35+7*Cos(Time*1.6f),12,White,DeckGrey);
            for(int j=-2;j<=2;j++) Bulb(18*j,57,4,LitEdge,Sin(Time*4+j)>0 || scene.Flash>0);
        }
    }
}

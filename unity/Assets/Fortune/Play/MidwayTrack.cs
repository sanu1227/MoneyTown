using static UnityEngine.Mathf;

namespace Sillyeok
{
    internal partial struct MidwayInk
    {
        // Road, dock and shelf heights are in the same coordinates as the
        // panorama. The games on the pier pass below the far buildings and
        // behind the rear row of actors, including during a draw.
        void FollowTrack(ref float x,ref float y)
        {
            if(scene.Arena) return;
            float along=scene.Step;
            switch(Zone) {
                case 4: // Spring and bumper share their platform.
                    y=310;
                    break;
                case 7:
                    x=Left>0?307:1293;
                    y=333;
                    BlockStand(x,402,187,0x784639);
                    break;
                case 9:
                    // Water is to the right of the boathouse, then between
                    // the two docks, then on the left of the grandstand.
                    float a=RaceAngle;
                    float centre=along==0?1137:along==1?817:376;
                    float width=along==0?312:along==1?369:258;
                    x=centre+width*Sin(a);
                    y=297+28*Cos(a)+2*Sin(Time*6.1f);
                    Regatta(centre,width);
                    break;
                case 10:
                    y=327;
                    GroundShadow(x,399,118);
                    break;
                case 12:
                    x=Left>0?329:1271;
                    y=319;
                    BlockStand(x,381,185,0x275969);
                    break;
                case 13:
                    y=276;
                    BeltRun(x);
                    break;
                case 14:
                    // Slide the tray down the serving counter, not the wall.
                    y=scene.Step==2?254:247;
                    BlockStand(x,316,220,0x585477);
                    break;
                case 17:
                    // Project inwards, from the balcony at the edge of frame.
                    x=Left>0?171:1429;
                    y=218+4*scene.Wind;
                    L(x-41,30,x-41,y+55,8,K);
                    L(x+42,30,x+42,y+55,8,K);
                    BlockStand(x,y+59,155,0x524774);
                    break;
                case 20:
                    y=327;
                    GroundShadow(x,393,133);
                    break;
                case 25:
                    y=319;
                    BusLane(x);
                    break;
                case 26:
                    y=322+2.5f*Sin(Time*2.2f);
                    Inlet(x);
                    break;
                case 27:
                    y=302;
                    RailBed(x);
                    break;
            }
        }
        float RaceAngle => Time*.59f+scene.Step*1.7f;

        void GroundShadow(float x,float feet,float w)
        {
            E(x,feet,w,12,K,.27f);
            E(x,feet+1,w*.65f,7,K,.35f);
            L(x-w*.95f,feet+6,x+w*.95f,feet+6,1.6f,Cream,.45f);
        }

        void BlockStand(float x,float y,float width,int ink)
        {
            GroundShadow(x,y+16,width*.65f);
            Tile(x,y+3,width,22,6,ink,3);
            L(x-width*.45f,y-5,x+width*.45f,y-5,3,Cream,.81f);
            for(int i=-1;i<=1;i+=2) Bulb(x+width*i*.42f,y+5,4,Lamp,Fire>0);
        }

        void Regatta(float x,float w)
        {
            // Tethered racing buoys set the scale of the bend. The hull at
            // the far side has a shorter wake and is slightly smaller.
            for(int i=-1;i<=1;i+=2) {
                float u=x+i*(w+67),v=345+Sin(Time*3.1f+i)*4;
                E(u,v+3,21,4,Navy,.53f);
                T(u-10,v,u+3,v-31,u+11,v,K);
                T(u-7,v-2,u+3,v-26,u+7,v-2,Cherry);
                L(u-4,v-10,u+6,v-10,4,Cream);
                Arc(u,v,19,5,.2f,3,2,White,.95f);
                Arc(u,v+4,24+3*Sin(Time*2+i),5,.8f,2.8f,2,Sky,.7f);
            }
            for(int i=0;i<15;i++) {
                float f=Repeat(Time*.15f+i*.618f,1);
                float u=x+(2*f-1)*w,v=310+36*Sin(i*42);
                E(u,v,9+7*Sin(i*16),1.4f,Cream,Sin(f*PI)*.71f);
            }
        }

        void BeltRun(float x)
        {
            // Mount the moving boxes at the height of the painted sorting line.
            Box(800,326,1680,25,K,.92f);
            Box(800,326,1680,18,0x586581);
            L(-46,316,1646,316,4,Gold);
            L(-46,336,1646,336,3,Navy);
            for(int i=0;i<38;i++) {
                float u=Repeat(x+45*i,1710)-55;
                L(u-3,332,u+3,320,5,Cream,.7f);
            }
            E(x,331,158,7,K,.44f);
        }

        void BusLane(float x)
        {
            Box(800,386,1680,35,0x272550,.5f);
            L(-44,370,1644,370,2,Cream,.78f);
            L(-44,402,1644,402,3,K,.76f);
            for(int i=0;i<18;i++) {
                float u=i*94+scene.Step*29;
                L(u-38,397,u+12,397,3,Gold,.81f);
            }
            GroundShadow(x,388,145);
            float head=x+112*Left;
            Q(head,340,head+194*Left,371,head+194*Left,398,head,349,Lamp,.16f);
            E(head+77*Left,384,102,5,Gold,.21f);
        }

        float Crest(float x,float offset)
        {
            float t=Time*.93f+offset;
            return 4.1f*Sin(x*.016f+t)+2.7f*Cos(x*.039f-t*1.84f)+1.4f*Sin(x*.101f+t*2.4f);
        }

        void Inlet(float x)
        {
            // The ferry crosses the channel in front of the moored ship.
            // Offset wave crests catch the orange sky in narrow broken strips.
            const float top=320;
            for(int i=0;i<84;i++) {
                float u=i*20-40,v=u+20;
                float h=top+Crest(u,0),j=top+Crest(v,0);
                float p=353+Crest(u,3),q=353+Crest(v,3);
                Q(u,h-4,v,j-4,v,383,u,383,K,.89f);
                Q(u,h,v,j,v,383,u,383,0x165373,.95f);
                Q(u,p,v,q,v,383,u,383,0x1e8b9d,.9f);
                Q(u,p-4,v,q-4,v,q,u,p,0x57c8d1,.45f);
                L(u,h,v,j,2,i%7<3?Sky:Teal,.7f);
            }
            float sun=scene.Step==0?74:scene.Step==1?694:1475;
            Glow(sun,352,233,45,Peach,.63f);
            for(int i=0;i<103;i++) {
                float t=Repeat(Time*(.16f+.017f*(i%3))+i*.617f,1);
                float p=Repeat(i*117-60*Left*t,1680)-40;
                float v=333+i*101%45+Sin(t*6+i)*3;
                float shine=Max(0,1-Abs(p-sun)/181);
                float w=(9+i%21)*Sin(t*PI);
                int c=shine>.18f?(i%3==0?Cream:Gold):i%4==1?Navy:i%7==0?White:Sky;
                Q(p-w,v,p+4,v-1,p+w,v+1,p-1,v+2,c,(.65f+.35f*shine)*Sin(t*PI));
            }
            E(x,361,139,10,Navy,.37f);
            // Damp edge of the quay and mooring cleats in the near corners.
            L(-42,382,1642,382,6,K);
            for(int i=0;i<16;i++) {
                float h=3+2*Sin(i+Time*3);
                L(i*106-46,378,i*106+21,378-h,2,Cream,.59f);
                L(i*106-46,387,i*106+44,387,4,i%2==0?Gold:Brown);
            }
        }

        void PierPosts()
        {
            for(int i=0;i<2;i++) {
                float x=i==0?52:1548;
                E(x,391,45,7,K,.55f);
                Tile(x,368,44,52,6,0x643c49,4);
                Box(x,361,35,9,Peach); Box(x,376,36,4,Brown);
                Tile(x,342,66,18,6,K);
                E(x,339,26,4,Slate);
                for(int k=0;k<3;k++) {
                    L(x-24,372+5*k,x+24,366+5*k,6,K);
                    L(x-24,371+5*k,x+24,365+5*k,3,Gold);
                }
            }
        }

        void RailBed(float x)
        {
            // Near track. Rails sit directly under the four pairs of wheels.
            Box(800,366,1720,31,0x17152f,.94f);
            for(int i=0;i<43;i++) {
                float u=i*40-35;
                L(u-5,375,u,360,12,0x70567b);
            }
            L(-55,359,1655,359,6,K);
            L(-55,357,1655,357,3,0xc4ddfa);
            L(-55,375,1655,375,4,Navy);
            L(-55,373,1655,373,2,Slate);
            float h=x+110*Left;
            Q(h,319,h+285*Left,340,h+279*Left,367,h,332,Gold,.20f);
            Q(h,325,h+231*Left,351,h+211*Left,356,h,328,Cream,.34f);
            E(h+124*Left,373,150,4,Gold,.33f);
            Glow(h,325,100,45,Lamp,.51f);
        }
    }
}

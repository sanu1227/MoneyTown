using static UnityEngine.Mathf;

namespace Sillyeok
{
    // Twelve little fairground enamel pins. The outer paper edge separates
    // them from both the dark ticket and the rich silhouettes of the rides.
    internal partial struct MidwayInk
    {
        // End-of-round tickets have the same perforated stock in print and
        // in flight. The delivery tears off the numbered counterfoil, never
        // the central sign. A timeout gets the square-holed coin instead.
        internal void Ruling(int verdict,float zoom,float phase,float tilt)
        {
            At(800,450,zoom,tilt);
            if(verdict==Moment.Timeout) {
                float face=phase<0?.11f+.89f*Abs(Cos(phase*PI)):1;
                E(0,5,80*face+6,84,K);
                E(0,0,78*face+5,80,White);
                E(0,0,78*face,79,K);
                E(0,0,71*face,72,0xed8222);
                E(0,-4,70*face,68,Gold);
                E(0,-4,58*face,57,K);
                E(0,-4,53*face,52,0xffdc53);
                Box(0,-4,53*face,53,K);
                Box(3*face,-2,37*face,37,Cream);
                if(face>.65f) {
                    Arc(0,-4,64*face,64,3.55f,4.6f,6,White);
                    Spark(53*face,-53,15,White);
                }
                return;
            }
            bool good=verdict==BlackTicket.Finish;
            bool known=BlackTicket.Ends(verdict);
            int accent=known?good?Gold:Cherry:Sky;
            // A saved clip without the original slip can prove only the
            // verdict. Leave its seal unmarked, without a coin or black stub.
            if(!known) {
                Dot(0,0,79,K); Dot(0,0,74,White);
                Dot(0,0,69,Navy); Dot(0,0,57,accent);
                Tile(0,0,86,14,6,White,6);
                return;
            }
            float tear=Clamp01(phase);
            float y=tear*(100*tear-73);
            float dx=tear*86;
            Panel(4,6,170,137,16,K);
            Tile(0,0,161,126,13,White,5);
            Panel(0,0,150,116,9,K);
            Panel(0,0,137,102,5,accent);
            Panel(0,0,128,93,3,Navy);
            for(int side=-1;side<=1;side+=2) {
                float u=side*(93+dx),v=y+side*tear*34;
                Tile(u,v,31,111,5,White,5);
                Panel(u,v,23,103,4,accent);
                for(int i=-2;i<=2;i++) Dot(u,v+i*18,5,K);
                for(int i=-2;i<=2;i++) T(side*89,i*24-10,side*89,i*24+10,side*74,i*24,K);
                if(tear>0 && tear<1) {
                    Spark(side*(91+dx*.64f),-62-38*tear,15*(1-tear),accent);
                    Spark(side*(81+dx*.42f),66+34*tear,12*(1-tear),White);
                }
            }
            if(good) {
                // A single, crooked approval check breaks through the border.
                for(int i=0;i<3;i++) {
                    int ink=i==0?K:i==1?White:Gold;
                    float w=44-10*i;
                    L(-48,-9,-15,27,w,ink);
                    Dot(-15,27,w*.5f,ink);
                    L(-15,27,54,-52,w,ink);
                }
                Spark(-39,-35,13,White);
                Spark(42,25,17,Gold);
            } else {
                for(int i=0;i<3;i++) {
                    int ink=i==0?K:i==1?White:Cherry;
                    for(int side=-1;side<=1;side+=2)
                        L(-45,-41*side,45,41*side,43-i*10,ink);
                }
            }
        }

        public void Foil(int ticket,float zoom,float clock)
        {
            int accent=BlackTicket.Is(ticket)?ticket>=209?0x87f5eb:ticket>=205?0xf5a6df:0xffce75:ticket<=4?Gold:ticket<=8?Cherry:0xcf77ff;
            float angle=Sin(clock*.32f);
            float bob=Sin(clock*.23f);
            At(804,458,zoom);
            Dot(0,0,93,K,.85f);
            At(800,450,zoom,-9+4*angle);
            Dot(0,0,95,K);
            Dot(0,0,91,White);
            Dot(0,0,84,K);
            Dot(0,0,81,accent);
            Dot(0,0,68,K);
            Dot(0,0,65,Navy);
            for(int i=0;i<18;i++) {
                float t=i*Tau/18+clock*.042f;
                Dot(74*Cos(t),74*Sin(t),3.5f,(i%3==0?K:White),.9f);
            }
            Arc(0,0,63,63,3.4f,4.86f,5,White,.32f);
            if(BlackTicket.Is(ticket)) {
                // An ominous punch clock. Its eyes follow the gears, the mouth
                // ejects a different punched timecard for each rare accident.
                float flap=5*bob;
                Tile(0,-5,91,83,14,accent,5);
                Tile(0,-15,79,48,10,Navy,3);
                bool smile=ticket==201 || ticket==206 || ticket==209 || ticket==211;
                for(int i=-1;i<=1;i+=2) {
                    if(smile) {
                        L(19*i-9,-12,19*i,-24,5,White);
                        L(19*i,-24,19*i+9,-12,5,White);
                    } else if(ticket==212 || ticket==203 || ticket==205) {
                        L(19*i-8,-24,19*i+8,-8,5,Cherry);
                        L(19*i-8,-8,19*i+8,-24,5,Cherry);
                    } else {
                        Dot(19*i,-17,12,White);
                        Dot(19*i+4*angle,-16,7,K);
                    }
                }
                Tile(0,20,69,7,3,K);
                Q(-25,19,25,19,30,46+flap,-31,46+flap,White);
                for(int i=0;i<4;i++) Dot(-17+i*11,30+flap*.3f,3.5f,
                    ((ticket-200)&(1<<i))!=0?Cherry:K);
                Tile(-4,-48,30,8,3,White,2);
                return;
            }
            switch(ticket) {
                case 1:
                    // The clamp snaps down on the exit stamp.
                    float h=-9*Abs(angle);
                    Tile(0,40,104,20,4,White,5);
                    Tile(0,38,84,9,2,Cherry,2);
                    Tile(0,h+8,83,20,6,Peach,5);
                    Tile(0,h-10,23,30,6,Gold,4);
                    Ball(0,h-34,24,Cherry,Berry,4);
                    L(-22,5+h,26,h+5,5,Cream);
                    Spark(49,17,15,Gold);
                    Spark(-57,22,10,Gold);
                    break;
                case 2:
                    Tile(0,1,109,74,9,Gold,6);
                    Tile(0,0,94,57,6,Cream,3);
                    for(int i=0;i<2;i++) {
                        float x=i==0?-16:16;
                        Arc(x,0,23,19,0,Tau,12,K);
                        Arc(x,0,20,16,0,Tau,7,Cherry);
                    }
                    Dot(-54,0,9,K); Dot(54,0,9,K);
                    Spark(37,-35,17+4*angle,White); Spark(-40,39,13,White);
                    break;
                case 3:
                    for(int j=0;j<5;j++) Dot(-6,5,55-12*j,j==0?K:j%2==0?Cherry:White);
                    float d=7+Max(0,angle)*5;
                    L(d-9,-d+9,54,-54,12,K);
                    L(d-9,-d+9,54,-54,5,Gold);
                    Q(25,-26,30,-48,55,-73,54,-50,K);
                    Q(28,-28,35,-47,51,-64,50,-48,Sky);
                    Q(25,-26,52,-30,76,-58,51,-54,K);
                    Q(36,-33,50,-36,65,-51,51,-51,Teal);
                    Spark(-5,5,13+3*angle,White);
                    break;
                case 4: case 8:
                    Crest(ticket==4?Sky:Cherry);
                    if(ticket==4) {
                        Box(0,0,61,24,K); Box(0,0,24,61,K);
                        Box(0,0,54,16,White); Box(0,0,16,54,White);
                        Spark(42,-35,13,White);
                    } else {
                        for(int row=0;row<3;row++) {
                            int n=row==2?2:3;
                            for(int j=0;j<n;j++)
                                Tile((j-(n-1)*.5f)*23,-19+row*20,20,17,2,j==1?Peach:Cream,1.8f);
                        }
                    }
                    break;
                case 5:
                    EnamelHeart();
                    Arc(15,-8,20,23,PI,Tau,12,K);
                    Arc(15,-8,17,20,PI,Tau,6,Cream);
                    Tile(15,15,56,49,6,Gold,5);
                    Box(15,1,45,5,Cream);
                    Dot(15,13,8,K); T(15,10,8,30,22,30,K);
                    break;
                case 6:
                    Tile(0,-39,32,26,3,Peach,5);
                    Tile(0,-24,50,16,5,Sky,4);
                    Ball(0,15,41,0x98e2ff,Blue,5);
                    E(0,21,35,30,Pink);
                    E(0,12,34,11,Cherry);
                    E(-16,6,9,5,White);
                    Box(0,22,30,9,White); Box(0,22,9,30,White);
                    for(int j=0;j<3;j++) Dot(30+8*j,-24-8*j+bob*(3+j),6-j,Sky);
                    break;
                case 7:
                    L(5,-20,21,-49,11,Peach);
                    L(20,-48,37,-53,9,Cream);
                    Tile(1,-27,25,19,4,Blue,5);
                    Dot(-5,16,45,K); Dot(-5,16,39,0x45426a); Dot(1,23,31,0x22213b);
                    E(-23,-5,12,6,White);
                    for(int i=0;i<2;i++) {
                        float x=-15+26*i;
                        L(x-7,7,x+7,19,5,MilkGold);
                        L(x+7,7,x-7,19,5,MilkGold);
                    }
                    Arc(-1,43,13,12,PI,2*PI,5,White);
                    Star(41,-51,24+angle*4,Cherry,clock*.12f);
                    Star(41,-51,16+angle*6,Gold,-clock*.09f);
                    Dot(41,-51,6,White);
                    break;
                case 9:
                    EnamelHeart();
                    for(int i=0;i<2;i++) {
                        float dir=i==0?1:-1;
                        float yy=i==0?-22:22;
                        float dx=dir*(4+angle*6);
                        L(-49*dir+dx,yy,36*dir+dx,yy,24,K);
                        T(26*dir+dx,yy-26,69*dir+dx,yy,26*dir+dx,yy+26,K);
                        L(-45*dir+dx,yy,38*dir+dx,yy,14,i==0?Sky:Gold);
                        T(33*dir+dx,yy-16,59*dir+dx,yy,33*dir+dx,yy+16,i==0?Sky:Gold);
                    }
                    break;
                case 10:
                    At(800,450,zoom,clock*6.5f);
                    Dot(0,0,59,K);
                    for(int i=0;i<2;i++) {
                        int hue=i==0?Sky:Cherry;
                        Arc(0,0,54,54,PI*i,PI*(i+1),6,hue);
                        Dot(0,(i==0?1:-1)*26,22,hue);
                        L(-14,(i==0?1:-1)*26,14,(i==0?1:-1)*26,8,K);
                        if(i==0) L(0,13,0,39,8,K);
                    }
                    break;
                case 11:
                    At(778,433,zoom,-14+8*bob);
                    Tile(0,0,60,60,9,Cream,5);
                    E(0,0,12,12,Cherry);
                    At(820,468,zoom,16-8*bob);
                    Tile(0,0,61,61,9,Gold,5);
                    for(int i=-1;i<=1;i++) for(int j=-1;j<=1;j++)
                        if(i!=0 || j!=0) Dot(17*i,17*j,5.5f,K);
                    break;
                case 12:
                    Star(0,0,66,K); Star(0,0,55,Gold);
                    Star(0,0,38,MilkGold);
                    E(-10,-4,5,10,K); E(10,-4,5,10,K);
                    Arc(0,5,11,10,0,PI,5,K);
                    T(-35,-46,-28,-69,-9,-51,K); T(-30,-48,-27,-61,-17,-50,Gold);
                    Spark(51,-31,17,White);
                    break;
            }
            At(800,450,zoom);
            Spark(68,-57,15+5*angle,White);
            Spark(-75,43,11+4*bob,White);
        }

        const int MilkGold=0xffed88;
        void EnamelHeart()
        {
            for(int layer=0;layer<2;layer++) {
                int ink=layer==0?K:Cherry;
                int r=layer==0?34:29;
                Dot(-23,-17,r,ink);
                Dot(23,-17,r,ink);
                float edge=r*1.58f;
                T(-edge,3,edge,3,0,edge+6,ink);
            }
            E(-28,-31,10,6,White,.9f);
        }

        void Crest(int color)
        {
            for(int i=0;i<2;i++) {
                float x=i==0?56:51,top=i==0?-55:-49;
                int ink=i==0?K:color;
                Q(0,top,x,top+16,x-9,20,0,x+5,ink);
                Q(0,top,-x,top+16,-x+9,20,0,x+5,ink);
            }
            Q(0,-47,48,-33,39,19,0,51,K,.18f);
            L(-41,-26,-36,9,4,White);
        }
    }
}

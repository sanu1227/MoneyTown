using static UnityEngine.Mathf;

namespace Sillyeok
{
    internal partial struct MidwayInk
    {
        void Wake(float width)
        {
            E(0,34,width,8,Blue,.32f);
            for(int i=0;i<10;i++) {
                float u=Repeat(i*.23f+Time*.91f,1);
                float h=6*(1-u)+3;
                float x=width*.27f-u*width*1.41f;
                E(x,33+3*Sin(i*3+Time),h*3.1f,h,Sky,Sin(PI*u));
                E(x+3,28+3*Sin(i*3+Time),h*2.7f,h*.68f,White,Sin(PI*u));
                Dot(-.61f*width-u*width*.53f,27-46*Sin(u*PI),4*(1-u),White);
            }
        }
        void Fish(float phase,int ink)
        {
            float tail=13+6*Sin(phase*7)+Kick*8;
            T(-11,-3,-49,-tail-6,-49,tail+6,K);
            T(-19,-2,-46,-tail,-46,tail,ink);
            T(-31,-14,-20,-33,10,-18,K);
            T(-26,-15,-19,-28,6,-16,ink);
            E(0,0,38,24,K);
            E(0,0,35,21,ink);
            Arc(-4,0,12,22,-PI*.49f,PI*.49f,10,Cream);
            E(19,-4,10,11,White);
            Dot(22-Oops*6,-3,6-Oops*3,K); Dot(23-Oops*6,-5,2-Oops,White);
            E(-13,4,10,7,K); E(-12,3,9,6,Gold);
            if(Oops>.24f) E(31,5,4,6,K);
            else Arc(29,3,7,6,.4f,2.8f,2,K);
            Dot(44,-6,4,Sky,.79f);
            Arc(49,-20,6,6,0,Tau,2,Cream,.84f);
        }
        void Sail(float x,float y)
        {
            float turn=scene.Arena?Left:Cos(RaceAngle);
            float facing=Sign(turn);
            float size=scene.Arena?1.12f:.76f+.105f*turn;
            E(x,y+size*37,109*size,8*size,0x232044,.42f);
            At(x,y-8*Jump,size+Fire*.076f,(-4-4*scene.Wind-11*Kick)*facing,facing*(.58f+.42f*Abs(turn)));
            Q(-101,5,115,-15,77,32,-78,32,K);
            Q(-94,9,106,-9,76,27,-76,27,Cherry);
            Q(-88,10,103,-8,83,7,-79,22,White);
            L(-42,6,-27,-29,9,K);
            Q(-30,-32,11,-34,45,-7,-44,4,K);
            Q(-26,-28,9,-30,34,-9,-38,-2,Sky);
            L(-5,-28,-10,-6,5,White);
            L(-26,-14,-66,-42,6,K);
            T(-67,-43,-61,-17,-103,-24,K);
            T(-69,-37,-65,-20,-95,-25,Gold);
            Tile(-92,6,23,39,5,Navy);
            Box(-92,0,21,6,Gold);
            Star(45,9,13,K); Star(45,9,10,Gold);
            Wake(105);
        }
        void Coast(float x,float y)
        {
            switch(Zone) {
                case 5:
                    At(x,y+16+Kick*10,1+Fire*.12f,7*scene.Wind+Kick*25,Left);
                    E(-2,13,63,25,K); E(-2,12,59,21,Gold);
                    E(-4,8,32,10,K); E(-4,8,28,7,Sky);
                    Q(22,7,13,-24,48,-26,52,19,K);
                    Q(25,7,17,-21,43,-21,48,18,Gold);
                    Ball(31,-33,27,Gold,Peach,4);
                    E(57,-26,21,10,K); E(57,-27,18,7,Peach);
                    Dot(39,-40,6+2*Oops,K); Dot(40,-42,2+2*Oops,White);
                    E(24,-24,8,4,Cherry);
                    Arc(1,11,35,15,.04f,2.4f,5,Cream);
                    Wake(72);
                    break;
                case 6:
                    At(x+Left*12*Jump,y-16*Jump,1.23f,Sin(Time*2)*8+Kick*24,Left);
                    Fish(Time,Peach);
                    for(int i=0;i<4;i++) {
                        At(x-Left*(89+i*45+10*Kick),y+(i%2==0?1:-1)*(17+21*Sin(Time*2+i)+29*Jump)+.16f*i,
                            .8f-i*.077f,5*Sin(Time*3+i),Left);
                        Fish(Time+i,i%2==0?Teal:Gold);
                    }
                    break;
                case 7:
                    At(x-Left*(25*Fire+21*Kick),y+25,1,-14+11*Fire-12*Kick,Left);
                    Tile(-3,20,96,31,8,Brown);
                    Tile(15,-14,113,38,17,Navy,5);
                    Box(13,-22,82,7,Slate);
                    Tile(70,-14,22,56,7,Gold,5);
                    E(78,-14,10,19,K);
                    DrawWheel(-29,34,23,.52f); DrawWheel(32,34,21,.52f);
                    L(-30,-25,-49,-58,7,K); L(-30,-27,-49,-56,3,Peach);
                    Star(-49,-56,12+5*Sin(Time*12),Gold,Time);
                    if(Fire>0) {
                        Ball(93+74*Fire,-14,13,Blue,Navy);
                        for(int i=0;i<7;i++) Dot(95+i*9,-14+19*Sin(Time*6+i),5*Fire,Sky);
                    }
                    break;
                case 8:
                    for(int i=-2;i<=2;i++) {
                        float a=Repeat(Time*.23f+.19f*(i+2),1);
                        At(x+(68+13*Jump)*i,y+118*a-56+Fire*40+Jump*(24-i*7),.70f+(i==0?.34f:0),10*Sin(Time+i*4)+i*8*Kick);
                        Q(-28,-20,-8,-48,23,-27,0,61,K);
                        Q(-24,-17,-8,-43,18,-24,0,52,Sky);
                        T(-21,-16,4,-21,0,47,White);
                        T(4,-21,19,-25,0,46,Blue);
                        T(-22,-18,-8,-42,4,-20,Cream);
                        Spark(-7,-6,12+7*Sin(Time*4+i),White);
                    }
                    break;
                default: Sail(x,y); break;
            }
        }
    }
}

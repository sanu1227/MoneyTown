using static UnityEngine.Mathf;

namespace Sillyeok
{
    internal partial struct MidwayInk
    {
        void Cog(float x,float y,float r,float a,int ink)
        {
            for(int i=0;i<10;i++) {
                float dx=Cos(a+i*Tau/10),dy=Sin(a+i*Tau/10);
                L(x+r*.68f*dx,y+r*.68f*dy,x+r*dx,y+r*dy,r*.39f,K);
                L(x+r*.68f*dx,y+r*.68f*dy,x+r*.93f*dx,y+r*.93f*dy,r*.24f,ink);
            }
            Dot(x,y,.88f*r,K);
            Dot(x,y,.79f*r,ink);
            Dot(x,y,.62f*r,Brown);
            Dot(x,y,.54f*r,K);
            for(int i=0;i<3;i++) {
                float dx=Cos(a+i*PI/3)*r*.58f,dy=Sin(a+i*PI/3)*r*.58f;
                L(x-dx,y-dy,x+dx,y+dy,.13f*r,ink);
            }
            Arc(x,y,r*.76f,r*.76f,3.52f,5.45f,3,White);
            Ball(x,y,r*.224f,Gold,Peach,2);
        }
        void Spool(float x,float y,float r)
        {
            Ball(x,y,r,Slate,0x56508c,3);
            for(int i=0;i<6;i++) {
                float a=Time*3+i*Tau/6;
                Dot(x+.59f*r*Cos(a),y+.59f*r*Sin(a),r*.214f,K);
            }
            Dot(x,y,r*.23f,K); Dot(x,y,r*.13f,White);
        }
        void Ghost(float wave)
        {
            E(0,-9,38,43,K);
            Q(-38,-10,38,-10,39,38,-39,38,K);
            for(int i=0;i<3;i++) Dot((i-1)*26,37+wave,13,K);
            E(0,-8,34,39,Cream);
            Q(-34,-9,34,-9,35,35,-35,35,Cream);
            for(int i=0;i<3;i++) Dot((i-1)*24,35+wave,11,Cream);
            Arc(0,-8,30,34,3.44f,4.86f,4,White);
            for(int i=-1;i<=1;i+=2) {
                float p=14*i;
                E(p,-10,6+6*Oops,12+2*Oops,K);
                if(Oops>0) E(p,-10,9*Oops,11*Oops,White);
                E(p-2*Oops,-10,4,6,K);
                Dot(p-2,-15,2,White);
            }
            E(-23,3,6,3,Pink); E(24,3,6,3,Pink);
            E(0,12+4*Oops,8+4*Oops,11+5*Oops,K); E(0,19+7*Oops,5+Oops,3,Cherry);
            E(-38,8+wave-24*Jump,10,7,K); E(-37,8+wave-24*Jump,8,5,White);
            E(38,8-wave-24*Jump,10,7,K); E(37,8-wave-24*Jump,8,5,White);
        }
        void Midnight(float x,float y)
        {
            float a=Time*1.4f;
            switch(Zone) {
                case 15:
                    Cable(x,y-38,Gold);
                    At(x,y,1,12*scene.Wind+23*Kick);
                    E(0,0,48,64,K); E(0,0,43,59,Gold);
                    E(0,0,36,52,K); E(0,0,33,48,Sky);
                    Q(-31,3,18,-39,25,-30,-27,23,White,.84f);
                    Q(-20,35,29,-14,32,-2,-13,42,White,.55f);
                    float shine=Sin(Time*2.2f);
                    Q(-24,-5,23,-22,245+320*shine,167,73+297*shine,194,Sky,.18f);
                    Spark(-23,12,16+8*shine,White);
                    Star(0,-58,17,K); Star(0,-58,13,Pink);
                    Ball(0,58,9,Cherry,Berry);
                    break;
                case 16:
                    for(int j=-1;j<=1;j++) {
                        float d=Sin(Time*2.43f+j*2f);
                        // The job stamp drops to y=198 on the right.
                        // Duck underneath it before lifting both hands.
                        float side=scene.Arena?0:SmoothStep(0,1,InverseLerp(896,1090,x));
                        float centre=Lerp(y+d*21-Jump*(18+8*j),264+d*9-Jump*(13+5*j),side);
                        At(x+(92+24*Jump)*j,centre,j==0?1.03f:.61f,d*13+Kick*24*j);
                        Glow(0,0,81,93,Sky,.58f);
                        Ghost(d*3);
                    }
                    break;
                case 17:
                    At(x,y+14,1+Fire*.12f,-4*scene.Wind-Kick*13,Left);
                    Q(76,-8,76,11,516,80+75*Sin(a),506,-126+99*Sin(a),Cream,.23f);
                    Q(76,-7,76,4,356,56+54*Sin(a),356,-60+67*Sin(a),White,.18f);
                    Tile(0,6,112,61,12,Navy,4);
                    Tile(0,9,77,44,5,Blue);
                    for(int j=0;j<4;j++) Box(-21+j*13,10,6,26,K);
                    Q(56,-6,78,-19,78,24,56,15,K);
                    Tile(77,1,13,42,4,Gold);
                    Bulb(81,1,9,Cream,true);
                    Spool(-31,-43,29); Spool(27,-44,28);
                    break;
                case 18:
                    At(x,y,1.04f);
                    a+=.61f*Kick;
                    Cog(-69,6,39,-a,Peach);
                    Cog(4,-13,49,.77f*a,Gold);
                    Cog(73,13,36,-a,Peach);
                    At(x+4,y-13,1,22*Sin(Time*2)+51*Kick);
                    L(0,0,0,74,12,K);
                    L(0,0,0,74,6,Gold);
                    Ball(0,76,15,Gold,Peach);
                    break;
                default:
                    At(x,y,1,4*scene.Wind);
                    Glow(0,0,132,105,Green,.38f);
                    Tile(0,0,84,99,17,K);
                    Panel(0,0,76,92,15,0x22583a);
                    Panel(0,13,69,62,14,0x80bf27);
                    for(int j=0;j<11;j++) {
                        float k=Repeat(j*.774f+Time*.5f,1);
                        Dot(-24+49*Repeat(.49f*j,1),29-48*k,3+j%4,Green,Sin(k*PI));
                    }
                    for(int i=-1;i<=1;i+=2) {
                        Tile(0,i*54,98,22,5,Indigo);
                        for(int j=0;j<6;j++) Bulb(-34+14*j,i*54,4,Lamp,j%2==(int)(Time*5)%2);
                        float lastX=43*i,lastY=-16;
                        for(int j=0;j<5;j++) {
                            float nextX=i*(61+19*j);
                            float nextY=(15+20*Jump)*Sin(j*7+Floor(Time*10))+.27f*j*j;
                            L(lastX,lastY,nextX,nextY,9,Berry,.91f);
                            L(lastX,lastY,nextX,nextY,3,White);
                            lastX=nextX; lastY=nextY;
                        }
                    }
                    Box(-26,0,4,81,White,.73f);
                    Star(0,2,18,0x16533c,Time);
                    break;
            }
        }
    }
}

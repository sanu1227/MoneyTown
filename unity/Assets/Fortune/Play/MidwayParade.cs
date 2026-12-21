using static UnityEngine.Mathf;

namespace Sillyeok
{
    internal partial struct MidwayInk
    {
        void Rocket(float x,float y,float pct,int ink)
        {
            if(pct<.28f) {
                float j=pct/.28f;
                float height=(1-j)*(1-j)*(scene.Arena?Lerp(98,192,RideFocus):192);
                E(x,y+height+24,3,29,Cream,.81f);
                Dot(x,y+height,5,White);
                Glow(x,y+height,31,42,Gold,.58f);
                return;
            }
            float life=(pct-.28f)/.72f;
            float reach=104*(1-(1-life)*(1-life)*(1-life));
            Glow(x,y,109,99,ink,.51f*(1-life));
            for(int i=0;i<17;i++) {
                float a=i*Tau/17;
                float dx=Sin(a)*reach,dy=Cos(a)*reach;
                float drop=life*life*48;
                float l=i%3==0?.58f:1;
                float px=x+l*dx,py=y+l*dy+drop;
                L(px-dx*.17f,py-dy*.17f-drop*.25f,px,py,4,i%3==0?Gold:ink,1-life);
                Dot(px,py,5*(1-life),Cream);
                if(i%4==0) Spark(px,py,9*(1-life),White);
            }
        }
        void Balloon(float x,float y,int ink,float r,float tail)
        {
            L(x,y+r,x*.51f,y+tail*.54f,4,K);
            L(x*.51f,y+tail*.54f,0,48,4,K);
            T(x,y+r*.72f,x-6,y+r+8,x+6,y+r+8,K);
            E(x,y,r+3,r*1.17f+3,K);
            E(x,y,r,r*1.17f,ink);
            Arc(x,y,r*.89f,r*1.04f,.23f,1.83f,r*.16f,Berry,.36f);
            E(x-r*.36f,y-r*.55f,r*.25f,r*.18f,White);
            Star(x+3,y+3,r*.45f,Cream);
        }
        void Parade(float x,float y)
        {
            switch(Zone) {
                case 20:
                    At(x,y+4,1.12f,0,Left);
                    DrawWheel(-48,33,21); DrawWheel(47,33,21);
                    Tile(0,7,158,45,11,Cherry,4);
                    for(int j=0;j<6;j++) Bulb(j*24-60,10,7,Lamp,(j+(int)(Time*5))%4!=0);
                    for(int i=-1;i<=1;i++) {
                        float height=-29-7*Sin(Time*5+i*2)-Jump*(22-8*i);
                        if(i==0) {
                            Star(0,height-27,45,K,.22f*scene.Wind);
                            Star(0,height-27,38,Gold,.22f*scene.Wind);
                            Star(0,height-27,22,Cherry,.22f*scene.Wind);
                        } else {
                            L(i*49,-6,i*73,height-34,6,K);
                            T(i*72,height-34,i*108,height-31,i*79,height-4,K);
                            T(i*77,height-32,i*101,height-28,i*81,height-10,Teal);
                        }
                    }
                    Tile(0,-12,168,11,5,Gold);
                    break;
                case 21:
                    At(x,y-12-Jump*24,1+Kick*.15f,12*Kick);
                    Rocket(0,-4,Repeat(Time*.61f,1),0xff76bf);
                    Rocket(-151,24,Repeat(Time*.61f+.26f,1),Sky);
                    Rocket(157,5,Repeat(Time*.61f+.65f,1),Gold);
                    break;
                case 22:
                    At(x+Kick*17,y+Jump*28,1+Fire*.09f,5*Sin(Time*2.7f)+26*Kick,Left);
                    for(int i=-1;i<=1;i+=2) {
                        L(7*i,3,74*i,-16,14,K);
                        L(8*i,2,75*i,-17,7,Cream);
                        Tile(76*i,-22,23,24,6,Cherry);
                        E(75*i,-41,54,7,K,.48f);
                        E(75*i,-42,47,4,Cream,.63f);
                        L(76*i-45*Sin(Time*24),-42,76*i+45*Sin(Time*24),-42,6,K);
                        Bulb(76*i,-40,6,Lamp,true);
                        L(23*i,6,39*i,39,7,K);
                    }
                    Tile(0,0,73,41,18,White);
                    Tile(0,3,49,23,9,Indigo,2);
                    Bulb(-12,2,6,Cherry,Sin(Time*4)>-.34f); Bulb(12,2,6,Teal,true);
                    Tile(0,32,46,32,5,Navy);
                    Ball(0,34,13,Sky,Blue);
                    Arc(0,36,35,36,.48f,2.65f,3,White,.78f);
                    break;
                case 23:
                    for(int i=-1;i<=1;i++) {
                        float q=x+i*124;
                        Cable(q,y-25,Slate);
                        At(q,y,1,32*Sin(Time*1.78f+i*1.67f)+Kick*(i*19+6));
                        int c=i==-1?Pink:i==0?Sky:Gold;
                        Q(-23,13,23,13,119,382,-119,382,c,.18f+Fire*.1f);
                        Q(-11,13,11,13,63,324,-63,324,White,.095f);
                        E(0,343,86,22,c,.23f);
                        Tile(0,-13,57,53,10,Indigo,5);
                        for(int j=0;j<3;j++) Box(0,-26+10*j,39,5,Slate);
                        Tile(0,11,67,16,4,K);
                        E(0,16,33,11,K);
                        E(0,18,29,8,c);
                        Glow(0,18,61,45,c,.92f);
                        E(0,18,21,5,White,.78f);
                    }
                    break;
                default:
                    At(x,y,1,6*scene.Wind+14*Kick);
                    Balloon(3,-35-7*scene.Wind-Jump*18,Teal,32,102+Jump*18);
                    Balloon(-51+8*Sin(Time*2)-Jump*13,-23,Cherry,28,79);
                    Balloon(48+6*Cos(Time*2)+Jump*15,-21,Pink,28,79);
                    Balloon(0,-6,Gold,29,57);
                    Parcel(0,62,54,37,Cherry);
                    break;
            }
        }
    }
}

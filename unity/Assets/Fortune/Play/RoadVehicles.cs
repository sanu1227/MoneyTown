using UnityEngine;
using static UnityEngine.Mathf;

namespace Sillyeok
{
    // One vehicle per location. Every prop is centred on its contact patch
    // and faces +x. Thus the same drawing also fits the cinema & report card.
    internal partial struct MidwayInk
    {
        void RoadVehicle(RoadMotion r)
        {
            var pos=r.Point;
            float x=pos.x,y=pos.y;
            var floor=StreetMap.Floor(Zone);
            bool flying=floor==StreetMap.Surface.Wind;
            float t=r.Time;
            if(!scene.Display) {
                At(x,y,r.Size,0,r.Facing);
                E(-2,-1,97,15,K,.32f);
                if(r.Mode>0) {
                    for(int i=0;i<7;i++) {
                        float v=Repeat(.137f*i+t*2,1),d=-80-v*162;
                        float h=-17-i%3*17;
                        L(d,h,d+20+i%3*10,h,3.2f,White,(1-v)*.8f);
                        if(r.Mode>1 && !flying) E(d+13,-10+5*Cos(i*3),v*21,v*13,Cream,(1-v)*.9f);
                    }
                }
                if(flying) y-=42+7*Sin(t*8);
                else if(r.Mode==2) y-=Abs(3*Sin(t*23));
            }
            At(x,y,r.Size,r.Lean,r.Facing);
            switch(floor) {
                case StreetMap.Surface.Spring: CartSpring(); break;
                case StreetMap.Surface.Drift: CartBoat(); break;
                case StreetMap.Surface.Ice: CartSled(); break;
                case StreetMap.Surface.Belt: CartTrain(); break;
                case StreetMap.Surface.Wind: CartFlight(); break;
                default: CartVendor(); break;
            }
            At(0,0);
        }

        void CartEyes(float x,float y,float r,bool frantic=false)
        {
            for(int i=-1;i<=1;i+=2) {
                float p=x+i*r;
                E(p,y,r+2,r*1.16f+2,K);
                E(p,y,r,r*1.16f,White);
                E(p+r*.4f,y+r*.21f,r*(frantic?.21f:.47f),r*(frantic?.31f:.68f),K);
                Dot(p+r*.33f,y-r*.16f,r*.17f,White);
                if(frantic) L(p,y-r*.86f,p+i*r*1.14f,y-r*1.66f,3,K);
                else L(p-i*r,y-r*.47f,p+i*r*1.23f,y-r*1.22f,4.6f,K);
            }
        }
        void CartLamp(float x,float y)
        {
            Tile(x,y+7,32,8,3,Navy);
            Tile(x,y-4,22,15,6,Cherry);
            Panel(x-4,y-7,6,7,3,Cream);
            Glow(x,y,31,26,Cherry,.3f+.22f*Sin(Time*10));
        }
        void CartBase(int color,int accent)
        {
            Tile(0,-26,155,32,7,color,5);
            Box(0,-38,150,5,Cream);
            for(int i=-2;i<=2;i++) {
                float x=i*25;
                Q(x-11,-31,x,-31,x+9,-19,x-2,-19,accent);
            }
            Tile(76,-22,21,15,3,Cream);
            Tile(-75,-20,23,10,4,Cherry);
            DrawWheel(-49,-16,16,2);
            DrawWheel(50,-16,16,2);
        }
        void CartVendor()
        {
            int color=Cherry,accent=Gold;
            switch(Zone) {
                case 0:
                    Parcel(-39,-58,48,52,Pink);
                    Parcel(21,-61,70,58,Teal);
                    for(int i=-1;i<=1;i+=2) {
                        E(21+i*19,-96,23,13,K);
                        E(21+i*19,-96,19,9,Cherry);
                        E(21+i*15,-94,9,3,Cream);
                    }
                    Ball(21,-91,11,Gold,Peach);
                    CartEyes(33,-62,12,true);
                    break;
                case 3:
                    Tile(-10,-65,13,83,4,Gold);
                    Ball(-10,-110,11,Cherry,Berry);
                    for(int j=0;j<2;j++) {
                        int c=j==0?K:Cream;
                        float d=j==0?4:0;
                        E(-21,-54,47+d,17+d,c);
                        L(7,-55,28,-85,21+d*2,c);
                        E(39,-85,27+d,16+d,c);
                    }
                    for(int i=0;i<3;i++) Ball(13-i*6,-92+i*12,8,Pink,Cherry,2);
                    T(26,-98,39,-127,41,-96,K);
                    T(30,-98,37,-114,38,-98,Gold);
                    Arc(-27,-67,24,17,0,PI,14,Blue);
                    Dot(37,-88,5,K); Dot(58,-83,2.6f,K);
                    L(47,-100,46,-70,4,Cherry);
                    color=Pink; break;
                case 6:
                    for(int i=-1;i<=1;i++) {
                        float x=40*i;
                        Tile(x,-99,11,17,3,Slate);
                        Tile(x,-110,26,8,4,Cherry);
                        Tile(x,-63,33,61,11,i==0?Cream:Sky,4);
                        Panel(x-8,-71,5,29,2,White);
                        Box(x,-55,33,12,Blue);
                    }
                    CartEyes(21,-71,12);
                    color=Teal; accent=Navy; break;
                case 10: case 17:
                    Tile(-5,-68,96,61,3,0x75ccd3);
                    if(Zone==17) {
                        for(int i=0;i<21;i++) {
                            float x=i%7*13-44,y=-52-13*(i/7)-Abs(Sin(i*4+Time*12))*8;
                            Dot(x,y,11,K); Dot(x,y,9,i%2==0?Cream:Gold);
                        }
                        Box(-5,-47,96,19,Cream);
                        for(int i=0;i<5;i++) Box(i*20-45,-47,9,19,Cherry);
                    } else {
                        Tile(-4,-65,73,29,14,Peach);
                        Panel(-4,-67,69,16,8,Cherry);
                        for(int i=0;i<6;i++) L(-33+i*10,i%2==0?-72:-62,-23+i*10,i%2==0?-62:-72,5,Gold);
                    }
                    for(int i=-1;i<=1;i+=2) Tile(-5+i*52,-64,8,60,3,Gold);
                    Tile(-5,-99,139,16,8,Cherry);
                    for(int i=0;i<7;i++) {
                        float x=-65+20*i;
                        Dot(x,-93,12,K); Dot(x,-93,9,i%2==0?Cherry:Cream);
                    }
                    CartLamp(19,-117);
                    break;
                case 11:
                    L(-10,-34,0,-95,10,K);
                    L(-10,-34,0,-95,5,Gold);
                    E(0,-85,75,24,K);
                    E(0,-85,70,20,Teal);
                    for(int i=-2;i<=2;i++) {
                        float x=i*28;
                        T(x-14,-84,0,-106,x+14,-84,i%2==0?Pink:Cream);
                        Dot(x,-84,16,K); Dot(x,-84,13,i%2==0?Pink:Cream);
                    }
                    CartEyes(13,-60,13,true);
                    color=Teal; accent=White; break;
                case 16:
                    for(int i=-1;i<=1;i+=2) {
                        Ball(i*48,-63,24,Berry,Navy); Ball(i*26,-78,22,Berry,Navy);
                    }
                    E(0,-64,35,41,K); E(0,-64,31,37,Cream);
                    E(9,-58,10,13,K); E(11,-51,6,4,Cherry);
                    CartEyes(6,-78,12,true);
                    color=Berry; break;
                case 20:
                    for(int i=-2;i<=2;i++) {
                        int c=i%2==0?Cherry:Gold;
                        L(i*26,-53,i*8,-35,7,K);
                        Ball(i*26,-73+4*Abs(i),25,c,c==Gold?Peach:Berry);
                    }
                    Star(1,-79,43,K); Star(1,-79,36,Gold);
                    CartEyes(6,-81,8);
                    break;
                default:
                    Tile(-2,-59,147,67,14,Gold,5);
                    for(int i=0;i<3;i++) Glazing(-50+i*48,-62,36,32);
                    CartLamp(31,-103);
                    color=Blue; accent=Cream; break;
            }
            CartBase(color,accent);
        }
        void CartSpring()
        {
            float push=8*Sin(Time*15);
            Tile(-58,-61,23,62,6,Gold,4);
            for(int i=0;i<6;i++) {
                float a=-46+i*(12+push/6),b=a+12+push/6;
                L(a,-51,(a+b)/2,-81,10,K);
                L((a+b)/2,-81,b,-51,10,K);
                L(a,-51,(a+b)/2,-81,4,White);
                L((a+b)/2,-81,b,-51,4,Slate);
            }
            float x=46+push;
            if(Zone==1) {
                Tile(x-20,-64,23,50,8,Cream,4);
                Tile(x+11,-68,51,60,18,Cherry,5);
                Tile(x,-53,26,24,11,Cherry,4);
                E(x+16,-86,13,4,White);
                Ball(-57,-70,18,Gold,Peach);
                Star(-57,-71,11,Cherry);
            } else if(Zone==2) {
                for(int j=0;j<2;j++) {
                    float a=x-8-j*24;
                    L(x-5,-83,a,-117,21,K);
                    L(x-5,-83,a,-117,15,Cream);
                    L(x-5,-83,a,-117,7,Pink);
                    Dot(a,-117,10,K); Dot(a,-117,7,Cream);
                }
                E(x,-68,38,32,K); E(x,-68,34,28,Cream);
                Dot(x+23,-58,5,Pink);
                CartEyes(x+8,-70,11,true);
            } else if(Zone==4) {
                Ball(x,-72,35,Sky,Blue,5);
                Star(x+3,-68,18,White,.3f);
                for(int i=0;i<3;i++) Bulb(-56,-84+17*i,7,Cherry,i==1);
            } else if(Zone==19) {
                Tile(x,-99,24,29,4,Sky);
                Tile(x,-113,35,8,3,Cream);
                E(x,-60,37,32,K); E(x,-60,33,28,Sky);
                E(x,-56,30,23,Green); E(x,-65,29,8,Cream);
                for(int i=0;i<4;i++) Dot(x-16+i*8,-54-10*Sin(i+Time*6),5-i*.45f,Teal);
                Dot(x-19,-72,5,White);
                CartEyes(-52,-69,10);
            } else {
                Q(x-24,-80,x+21,-107,x+21,-30,x-24,-52,K);
                Q(x-18,-76,x+21,-99,x+21,-37,x-18,-56,Berry);
                E(x+22,-69,20,42,K); E(x+22,-69,16,38,Pink);
                E(x+23,-69,13,30,Navy); E(x+23,-69,6,15,Cream);
                for(int j=0;j<2;j++) Arc(x+42,-69,14+j*14,26+j*10,-1.14f,1.14f,5,Gold);
                CartEyes(-54,-68,11);
            }
            CartBase(Zone==19?Teal:Blue,Gold);
        }

        void CartBoat()
        {
            for(int i=0;i<5;i++) {
                float u=Repeat(Time+i*.29f,1);
                E(-36-u*61,-9-21*Sin(u*PI),20-10*u,14-7*u,White);
                E(-36-u*61,-5-15*Sin(u*PI),20-10*u,12-6*u,Sky);
            }
            if(Zone==5) {
                E(-13,-38,61,30,K); E(-13,-38,56,26,Gold);
                E(28,-71,40,38,K); E(28,-71,35,33,Gold);
                Tile(68,-61,45,17,7,Peach,4);
                L(65,-61,85,-62,2.5f,K);
                CartEyes(41,-74,10,true);
                Tile(26,-103,54,12,6,Cream); Box(26,-103,11,12,Cherry); Box(26,-103,24,5,Cherry);
                Arc(-27,-51,29,13,.21f,3.45f,5,Peach);
            } else if(Zone==9 || Zone==26) {
                Tile(-23,-61,84,39,8,Zone==9?Cherry:White);
                if(Zone==26) {
                    Glazing(-41,-62,31,24); Glazing(-5,-62,31,24);
                    CartLamp(-33,-92);
                } else {
                    Q(7,-49,0,-94,30,-100,51,-46,K);
                    Q(9,-56,4,-89,28,-95,45,-51,Sky);
                    L(16,-87,33,-62,6,White);
                    CartEyes(-23,-60,11);
                }
            } else {
                Tile(-4,-67,8,86,2,Peach);
                Ball(-4,-112,7,Gold,Peach);
                Q(-63,-94,5,-100,5,-53,-54,-46,K);
                Dot(-24,-79,12,Cream); Dot(-28,-80,4,K); Dot(-19,-80,4,K);
                L(-38,-69,-11,-62,4,Cream); L(-38,-59,-11,-72,4,Cream);
                T(2,-103,52,-58,2,-53,K);
                T(7,-91,40,-61,7,-59,Cherry);
            }
            Q(-91,-47,100,-62,54,-8,-61,-8,K);
            Q(-82,-42,88,-55,52,-13,-58,-13,Zone==7?Brown:Blue);
            L(-79,-39,80,-49,6,Cream);
            for(int i=0;i<3;i++) Bulb(-28+i*29,-26-i*2,6,Gold,false);
            Arc(-52,-24,20,20,0,Tau,12,K);
            Arc(-52,-24,17,17,0,Tau,8,White);
            for(int i=0;i<4;i++) Arc(-52,-24,18,18,i*PI/2,i*PI/2+.78f,10,Cherry);
            E(-12,-7,84,7,Sky,.64f);
            E(51,-9,48,5,White);
        }

        void CartSled()
        {
            if(Zone==8) {
                for(int i=-1;i<=1;i++) {
                    float x=i*36;
                    T(x-32,-34,x+29,-34,x+12,-123+21*Abs(i),K);
                    T(x-25,-38,x+24,-38,x+11,-109+20*Abs(i),Sky);
                    T(x-6,-43,x+24,-38,x+11,-109+20*Abs(i),Blue);
                    T(x-17,-51,x-8,-51,x+9,-94+16*Abs(i),Cream);
                }
                CartEyes(13,-56,13,true);
            } else if(Zone==14) {
                for(int i=-2;i<=2;i++) Ball(i*21,-86+15*Abs(i),19,i==0?Cherry:Cream,i==0?Berry:Pink);
                Q(-67,-66,70,-66,36,-26,-33,-26,K);
                Q(-58,-62,60,-62,33,-31,-30,-31,Sky);
                CartEyes(5,-51,13);
            } else {
                E(0,-66,58,54,K); E(0,-66,53,49,Gold);
                E(0,-66,47,43,K); E(0,-66,43,39,Sky);
                Q(-34,-48,0,-101,19,-97,-21,-36,White,.87f);
                L(-5,-36,24,-88,6,White,.72f);
                CartEyes(10,-67,12,true);
                Spark(44,-101,20,White);
            }
            Tile(0,-32,142,13,6,Cherry);
            for(int i=-1;i<=1;i+=2) Tile(i*46,-20,10,14,2,Gold);
            for(int i=0;i<2;i++) {
                int c=i==0?K:Cream;
                float w=i==0?15:7;
                L(-78,-8,62,-8,w,c);
                Arc(60,-36,28+w/2,28+w/2,0,PI/2,w,c);
            }
        }

        void CartTrain()
        {
            Tile(-34,-68,81,59,8,Zone==13?Cherry:Teal,5);
            if(Zone==12 || Zone==13) {
                Parcel(-34,-68,80,60,Zone==12?Peach:Pink);
                if(Zone==12) {
                    L(-56,-79,-24,-79,6,K);
                    T(-65,-79,-48,-90,-48,-68,K);
                    L(-24,-82,-24,-63,6,K);
                } else {
                    for(int i=0;i<3;i++) L(-65+i*13,-72,-54+i*13,-88,7,Cream);
                    CartLamp(-48,-109);
                }
            } else if(Zone==18) {
                T(-91,-85,-36,-126,18,-85,K);
                T(-78,-90,-36,-119,3,-90,Cherry);
                E(-36,-65,25,25,K); E(-36,-65,21,21,Cream);
                L(-36,-65,-36,-82,4,K);
                L(-36,-65,-36+14*Sin(Time*8),-65-14*Cos(Time*8),4,Cherry);
            } else {
                for(int i=0;i<3;i++) Glazing(-60+i*26,-68,18,32);
                Tile(-35,-99,93,9,4,Navy);
            }
            Tile(41,-55,67,37,14,Blue,4);
            Tile(40,-82,21,22,5,Slate);
            Tile(40,-97,34,10,4,Gold);
            Bulb(78,-49,11,Cream,true);
            CartEyes(33,-57,10,true);
            CartBase(Cherry,Gold);
            DrawWheel(0,-18,19,2);
            float dx=9*Cos(Time*14),dy=9*Sin(Time*14);
            L(dx-49,dy-16,dx+50,dy-16,10,K);
            L(dx-49,dy-16,dx+50,dy-16,5,Cream);
        }

        void CartRotor(float x,float y,float radius)
        {
            L(x,y-2,x,y+20,10,K);
            float a=radius*(.3f+.7f*Abs(Cos(Time*21)));
            E(x,y,radius,9,Navy,.35f);
            Tile(x,y,2*a,7,3,Cream,3);
            Ball(x,y,7,Gold,Peach);
        }
        void CartFlight()
        {
            if(Zone==21) {
                for(int i=-1;i<=1;i+=2) {
                    L(0,-43,i*60,-70,13,K);
                    L(0,-43,i*60,-70,6,Cherry);
                    CartRotor(i*60,-86,37);
                    Tile(i*51,-34,25,47,6,Cherry);
                    Box(i*51,-33,25,11,Cream);
                    T(i*51,-81,i*51-21,-49,i*51+21,-49,K);
                    T(i*51,-72,i*51-13,-53,i*51+13,-53,Gold);
                    Spark(i*51,-6,9+4*Sin(Time*16),Peach);
                }
                Tile(0,-44,71,41,18,Blue,5);
                CartEyes(7,-48,12,true);
            } else if(Zone==22) {
                Q(-96,-70,-85,-74,11,-42,-16,-26,K);
                Q(-90,-68,-84,-69,-19,-47,-21,-34,Cherry);
                Ball(-85,-59,13,Cherry,Berry);
                CartRotor(16,-94,76);
                E(15,-51,62,36,K); E(15,-51,57,31,Gold);
                Glazing(45,-54,48,31);
                Ball(57,-25,12,Cherry,Berry);
                Star(-13,-52,19,Cherry);
                L(-9,-23,-16,-7,7,K); L(23,-23,28,-7,7,K);
                Tile(7,-7,86,6,3,Cream);
            } else if(Zone==29) {
                T(-97,-89,97,-67,-41,-7,K);
                T(-85,-84,85,-67,-37,-18,Cream);
                T(-66,-67,97,-67,-41,-7,K);
                T(-59,-65,80,-65,-40,-13,Sky);
                T(-37,-11,97,-67,6,-12,K);
                T(-16,-15,80,-61,5,-17,Blue);
                T(-51,-41,97,-67,2,-10,K);
                T(-43,-39,80,-62,2,-15,White);
                Star(4,-34,12,Cherry);
                CartEyes(-33,-74,12,true);
            } else {
                for(int i=-1;i<=1;i+=2) L(i*29,-53,i*17,-12,6,K);
                Tile(0,-20,63,27,7,Peach);
                Glazing(12,-20,21,14);
                if(Zone==24) {
                    T(-33,-66,-96,-104,-80,-45,K);
                    T(-38,-67,-90,-96,-77,-49,Cherry);
                    E(8,-76,76,40,K); E(8,-76,71,35,Gold);
                    E(8,-75,69,23,Cherry); E(8,-75,68,12,White);
                    CartEyes(47,-78,14);
                } else {
                    E(0,-80,55,48,K);
                    E(0,-80,50,43,Cherry);
                    E(0,-80,35,43,Gold);
                    E(0,-80,15,43,Pink);
                    for(int i=-3;i<4;i++) {
                        float p=i*19,h=-58+6*Abs(i);
                        E(p,h,24,19,K);
                        E(p,h-1,20,15,Cream);
                    }
                    CartEyes(2,-62,12,true);
                }
            }
        }
    }
}

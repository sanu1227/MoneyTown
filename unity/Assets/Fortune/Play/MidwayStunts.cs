using UnityEngine;
using static UnityEngine.Mathf;

namespace Sillyeok
{
    internal partial struct MidwayInk
    {
        // A prop has a back and a lip. Put the employee between them, keep
        // their eyes clear, and keep the moving shadow on the floor.
        void StuntProp(bool front)
        {
            var m=scene.Stunt;
            float t=m.Time, grip=m.Arc, a=t*Tau;
            float zoom=Clamp(m.Size/125,.78f,1.15f)*m.Scale;
            int trim=m.Accent;
            At(m.Feet.x,m.Ground);
            if(!front) {
                E(0,0,124*zoom,19*zoom,K,.22f);
                Glow(0,-5,114*zoom,21*zoom,Gold,.45f);
            }
            At(m.Feet.x,m.Feet.y,zoom,0,m.Face);
            if(!front) {
                Glow(0,-63,124,112,Gold,.34f);
                for(int i=0;i<9;i++) {
                    float q=a*.3f+i*Tau/9;
                    Spark(107*Cos(q),-57+96*Sin(q),5+7*Abs(Sin(a+i)),i%2==0?White:Gold,.84f);
                }
            }
            switch(scene.Area) {
                case 0: PrizeClaw(front,grip,trim); break;
                case 1: RiverRaft(front,a); break;
                case 2: ReturnPackage(front,a,trim); break;
                case 3: HauntFrame(front,a,trim); break;
                case 4: LaunchBarrel(front,a,trim); break;
                default: LastShuttle(front,a,trim); break;
            }
            At(0,0);
        }

        void PrizeClaw(bool front,float grip,int trim)
        {
            if(!front) {
                // Vertical chain and articulated links. The outer arms close
                // against the shoulders only after the cable has gone taut.
                int end=scene.Display?-168:-1756;
                L(0,end,0,-146,16,K); L(0,end,0,-147,8,White);
                for(int i=0;i<(scene.Display?1:32);i++) Box(0,-166-17*i,9,6,Navy);
                for(int hand=-1;hand<=1;hand+=2) {
                    float mid=hand*(94-24*grip),tip=hand*(111-66*grip);
                    L(0,-141,mid,-102,23,K); L(mid,-102,tip,-42,20,K);
                    L(0,-141,mid,-102,15,Gold); L(mid,-102,tip,-42,12,Peach);
                    L(0,-145,mid,-106,4,Cream);
                    Ball(mid,-103,12,Teal,Blue);
                }
                return;
            }
            for(int hand=-1;hand<=1;hand+=2) {
                float tip=hand*(111-66*grip);
                float hook=tip-hand*21;
                L(tip,-47,hook,-32,18,K); L(tip,-47,hook,-32,10,Gold);
                Dot(hook,-32,6,K);
            }
            Tile(0,-141,94,29,12,Cherry,4);
            Panel(0,-148,74,6,3,Peach);
            Ball(0,-141,22,Gold,Peach,4);
            Star(0,-141,15,K); Star(0,-141,10,trim);
            Bulb(-33,-141,6,White,true); Bulb(33,-141,6,White,true);
        }

        void RiverRaft(bool front,float a)
        {
            if(!front) {
                for(int j=0;j<17;j++) {
                    float u=Repeat(j*.114f+a*.36f,1);
                    float x=-57-u*(91+18*Sin(j)),y=8-Sin(u*PI)*(52+44*Cos(j));
                    float r=4+10*(1-u);
                    Dot(x,y,r+2,Blue);
                    Dot(x-1,y-2,r,Sky);
                    Dot(x-2,y-3,r*.55f,White);
                }
                E(-12,3,119,32,K); E(-12,2,114,29,Blue);
                E(-14,-6,109,24,Teal);
                E(-1,-13,88,33,K); E(-1,-16,81,27,Cherry);
                E(-1,-13,52,16,Navy);
                return;
            }
            Arc(0,-20,72,26,0,PI,35,K);
            Arc(0,-20,72,26,0,PI,27,Cherry);
            for(int j=0;j<3;j++) Arc(0,-20,72,26,.26f+j*1.04f,.76f+j*1.04f,27,Cream);
            Arc(0,-26,76,26,.17f,2.89f,4,White,.87f);
            for(int i=0;i<10;i++) {
                float u=Repeat(.33f*i+.31f*a,1);
                float x=100-220*u;
                E(x,21+8*Sin(a*3+i),11,6,White,.92f);
            }
            Ball(73,-24,24,Gold,Peach);
            E(84,-29,4,7,K); E(99,-17,14,7,K); E(99,-18,12,4,Cherry);
        }

        void ReturnPackage(bool front,float a,int trim)
        {
            if(!front) {
                Tile(0,14,196,30,12,Navy,4);
                for(int i=-3;i<=3;i++) {
                    float w=28*i;
                    Ball(w,14,10,Teal,Blue,2);
                    L(w,14,w+8*Cos(a*6),14+8*Sin(a*6),3,K);
                }
                Tile(0,-38,145,77,6,Peach,4);
                Tile(0,-62,140,34,5,Brown);
                Q(-72,-34,-108,-71,-128,-60,-75,-19,K);
                Q(-70,-36,-107,-66,-121,-59,-73,-23,Gold);
                Q(72,-34,108,-71,128,-60,75,-19,K);
                Q(70,-36,107,-66,121,-59,73,-23,Gold);
                return;
            }
            Tile(0,-14,144,43,4,0xe9994a,4);
            Box(-18,-14,27,42,Gold);
            Tile(24,-14,51,30,3,Cream,2);
            for(int j=0;j<9;j++) Box(6+4*j,-14,j%3==0?3:1,20,K);
            Star(-50,-15,18,K,.16f); Star(-50,-15,13,trim,.16f);
            for(int j=0;j<3;j++) {
                float x=-123+j*16-10*Cos(a*2);
                L(x-8,-16,x,-7,5,Gold); L(x,-7,x-8,2,5,Gold);
            }
        }

        void HauntFrame(bool front,float a,int trim)
        {
            if(!front) {
                E(0,-65,96,107,K); E(0,-66,90,102,Gold); E(0,-66,82,95,Berry);
                E(0,-66,77,90,Navy); E(0,-66,67,82,Blue,.45f);
                Q(-60,-68,9,-145,40,-129,-52,-41,Sky,.5f);
                Q(-33,-13,62,-111,61,-92,-25,-7,White,.59f);
                for(int i=0;i<16;i++) {
                    float q=i*PI/8;
                    Bulb(86*Cos(q),-66+98*Sin(q),4,i%2==0?Pink:White,true);
                }
                return;
            }
            Tile(0,10,122,24,9,0x6b3fc5,4);
            Star(0,9,21,K); Star(0,9,16,Gold);
            for(int i=-1;i<=1;i+=2) {
                float x=i*(94+10*Sin(a*2)),y=-58+21*Cos(a*2+i);
                E(x,y,24,30,K); E(x,y-1,21,26,White);
                T(x-22,y+7,x+i*7,y+3,x+i*25,y+33,K);
                T(x-19,y+5,x+i*9,y+3,x+i*20,y+25,White);
                E(x-6,y-6,3,7,K); E(x+6,y-6,3,7,K);
                E(x,y+6,5,6,trim);
            }
        }

        void LaunchBarrel(bool front,float a,int trim)
        {
            if(!front) {
                for(int i=-1;i<=1;i+=2) {
                    Ball(i*50,3,25,Gold,Peach,4);
                    Star(i*50,3,17,K,a); Star(i*50,3,12,White,a);
                }
                Q(-65,-46,63,-46,43,14,-43,14,K);
                Q(-59,-40,57,-40,40,10,-40,10,Cherry);
                E(0,-46,71,24,K); E(0,-46,66,19,Navy);
                for(int j=0;j<10;j++) {
                    float r=Repeat(j*.24f+a*.62f,1),sgn=j%2==0?1:-1;
                    float x=(48+86*r)*sgn,y=-47-r*(51+j*7);
                    L(x-17*sgn,y+18,x,y,4,j%2==0?Cherry:Gold,1-r*.84f);
                    Spark(x,y,12*(1-r),White);
                }
                return;
            }
            Q(-66,-35,65,-35,40,9,-40,9,K);
            Q(-60,-30,59,-30,38,5,-38,5,trim);
            Arc(0,-45,61,12,0,PI,25,K);
            Arc(0,-45,61,12,0,PI,17,Gold);
            Star(0,-16,25,K); Star(0,-16,20,Cream); Star(0,-16,12,Cherry);
            L(-48,-11,-81,-17,7,K);
            Spark(-82,-17,17+9*Abs(Cos(a*3)),Gold); Dot(-82,-17,5,White);
        }

        void LastShuttle(bool front,float a,int trim)
        {
            if(!front) {
                for(int j=0;j<3;j++) {
                    float t=Repeat(.27f*j+a*.35f,1);
                    E(-83-71*t,8-21*t,10+t*8,8+t*5,White,.79f*(1-t));
                    Box(-145-14*Cos(5*a+j),-32*j+3,64-9*j,4,j==1?White:Gold);
                }
                for(int i=-1;i<=1;i+=2) {
                    Ball(i*56,12,21,Navy,K,4);
                    Ball(i*56,12,12,White,Teal);
                    L(i*56,12,i*56+9*Cos(6*a),12+9*Sin(6*a),4,K);
                }
                Tile(-9,-27,169,68,13,Gold,4);
                Tile(-4,-96,171,90,10,Navy,4);
                Tile(-5,-137,193,23,9,Gold,4);
                Box(-5,-141,165,4,White);
                for(int i=-1;i<=1;i+=2) Tile(73*i,-82,17,91,4,Gold);
                return;
            }
            Tile(0,-16,200,45,10,Gold,4);
            Tile(0,-14,188,13,3,trim,2);
            Tile(87,-39,55,62,15,Gold,4);
            Tile(87,-51,38,24,7,Navy,3);
            Q(70,-42,80,-61,91,-61,78,-42,Sky,.9f);
            Bulb(103,-23,9,White,true);
            Bulb(-84,-18,7,Cherry,true);
            Star(0,-16,19,K); Star(0,-16,14,White);
        }
    }
}

using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    internal readonly partial struct DuoArt
    {
        // Each ball has a distinct outside contour or face. The pennant
        // behind it belongs to the jersey. Neither discloses the pending draw.
        static readonly int[] Shell={
            Ruby,0xff7abc,0xb7d0e6,0x63e084,Ruby,Sky,0xffed48,0xfd993d,
            Sun,0xbd89f9,Milk,0xa3f597,0xf7ffff,0x72dffc,Milk,0xffdbb1
        };
        static readonly int[] Shade={
            Raspberry,0xb82771,0x506384,0x158449,Raspberry,Blue,Gold,0xc9471a,
            Orange,Grape,0x8d91cf,0x0f8d81,0x9ddfff,Blue,0xe59942,0xe38944
        };
        void BallBase(Vector2 p,float r,int fill,int shadow)
        {
            Disk(p,r,Ink);
            Disk(p,.89f*r,shadow);
            Disk(p-r*new Vector2(.052f,.096f),.78f*r,fill);
        }
        void BallEyes(Vector2 p,float gap,float r)
        {
            for(int i=-1;i<=1;i+=2) {
                var q=p+i*gap*Vector2.right;
                Disk(q,r,Ink,2);
                Disk(q-r*new Vector2(.2f,.29f),r*.29f,White,3);
            }
        }
        void CourtTail(int coat)
        {
            Vector2 u=Vector2.right,v=Vector2.up;
            if(coat==0) {
                for(int i=-1;i<=1;i++) {
                    var q=-u*(i==0?75:63)+v*(31*i);
                    Quad(q,q+37*u-13*v,q+48*u,q+37*u+13*v,Ink);
                    Quad(q+9*u,q+32*u-7*v,q+44*u,q+32*u+7*v,Ruby);
                    Stripe(q+20*u,q+36*u,2,Sun);
                }
            } else if(coat==1) {
                for(int i=-1;i<=1;i+=2) {
                    var q=-47*u+30*i*v;
                    Disk(q,17,Ink,2);
                    Disk(q,12,0x44edbb,2);
                }
                Disk(-57*u,19,Ink,2);
                Disk(-57*u,14,0x44edbb,2);
                Box(-58*u,u,9,3,White);
                Box(-58*u,v,9,3,White);
            } else if(coat==2) {
                for(int i=-1;i<=1;i++) {
                    var q=-u*(i==0?58:43)+v*(32*i);
                    Emblem(q,21,Ink);
                    Emblem(q,14,i==0?Sun:0xff85ec);
                }
            } else {
                var q=-73*u;
                Quad(q,q+33*u-35*v,q+52*u,q+33*u+35*v,Ink);
                Quad(q+8*u,q+30*u-23*v,q+48*u,q+30*u+23*v,Gold);
                Box(q+45*u,u,19,21,Ink);
                Box(q+44*u,u,15,14,Gold);
                Box(q+23*u,u,6,3,Milk);
            }
        }

        // The moon catches the ball. The meteor was meant for the pitcher.
        // Both have a drawn face so they are readable even without motion.
        public void SkyBall(bool moon)
        {
            var u=Vector2.right; var v=Vector2.up;
            Vector2 p;
            if(moon) {
                p=new Vector2(-3,3);
                BallBase(p,66,0xfff287,Gold);
                for(int i=0;i<3;i++) {
                    var q=p+47*circle[1+i*7];
                    Disk(q,8,0xffb93d,2); Disk(q+2*v+u,6,0xffdb59,2);
                }
                Box(p-12*v,u,55,4,Ink);
                for(int i=-1;i<=1;i+=2) {
                    var q=p+25*i*u-9*v;
                    Disk(q,22,Ink); Disk(q,16,0x323055);
                    Stripe(q+9*u-9*v,q-6*u+7*v,3,Sky);
                    Stripe(q+10*u,q+3*u+7*v,2,White);
                    Disk(q+29*v+11*i*u,7,0xff8572,2);
                }
                Disk(p+14*v,20,Ink);
                Disk(p+15*v,14,Raspberry);
                Box(p+9*v,u,22,10,0xfff287);
                Stripe(p+18*v-17*u,p+18*v+17*u,3,Ink);
                Stripe(p+23*v-11*u,p+23*v+11*u,2,White);
                Glint(p+52*u-47*v,22); Glint(p-49*u+40*v,15);
                Emblem(p-41*u-54*v,13,Sun);
            } else {
                p=new Vector2(-9,20);
                for(int j=-1;j<=1;j++) {
                    var q=p+j*31*u;
                    var d=new Vector2(.46f+.22f*j,-1);
                    var tip=q+d*(j==0?96:j>0?69:82);
                    Quad(q-28*u,tip,tip+5*u,q+25*u,Ink);
                    Quad(q-20*u,tip+17*v-3*u,tip+17*v,q+19*u,Ruby);
                    Quad(q-14*u,tip+30*v-9*u,tip+34*v-5*u,q+12*u,Sun);
                }
                BallBase(p,55,0xff7f1c,Raspberry);
                Disk(p,44,Ink,2);
                Disk(p-2*v-2*u,39,0x673669,2);
                Disk(p-12*v-5*u,25,0x8b4373,2);
                Disk(p-27*u-13*v,7,Ink,2);
                Disk(p+15*u-24*v,6,Ink,2);
                for(int i=-1;i<=1;i+=2) {
                    Vector2 q=p+16*i*u;
                    Disk(q,13,Ink,2); Disk(q,9,Sun,2);
                    Disk(q-4*i*u,4,Ink,2);
                    Stripe(q-11*i*u-4*v,q+11*i*u-12*v,5,Ink);
                }
                Box(p+22*v,u,16,7,Ink); Box(p+22*v,u,11,3,Milk);
                Emblem(p+70*u-33*v,13,Sun); Emblem(p-51*u-57*v,12,Ruby);
            }
        }

        public void CourtBall(int id)
        {
            int kind=NightDodge.Ball(id);
            var p=Vector2.right*11;
            var u=Vector2.right; var v=Vector2.up;
            int fill=Shell[kind],shadow=Shade[kind];
            CourtTail(NightDodge.Coat(id));
            if(kind==1) {
                for(int j=-1;j<=1;j++) {
                    var q=p+29*j*u+v*(j==0?49:43);
                    Disk(q,17,Ink,2); Disk(q,12,fill,2); Disk(q+3*v,6,Milk,2);
                }
            }
            if(kind==7) for(int j=-1;j<=1;j+=2)
                BallBase(p+40*j*u-45*v,19,Ruby,shadow);
            if(kind==2 || kind==13) for(int j=0;j<24;j+=4) {
                var d=circle[j];
                Box(p+56*d,d,12,16,Ink);
                Box(p+53*d,d,9,11,shadow);
            }
            if(kind!=5) BallBase(p,59,fill,shadow);
            switch(kind) {
                case 0:
                    Stripe(p-44*v,p+22*u-62*v,6,Ink);
                    Stripe(p-44*v,p+22*u-62*v,2,Sun);
                    Emblem(p+24*u-58*v,20,Ink); Emblem(p+24*u-58*v,14,Sun);
                    Emblem(p,38,Ink); Emblem(p,28,Sun);
                    break;
                case 1:
                    BallEyes(p-7*v,18,9);
                    Disk(p+14*v,16,Ink); Disk(p+14*v,11,0xffb35a); Disk(p+15*v,6,Ink);
                    break;
                case 2:
                    Disk(p,37,Ink); Disk(p,30,Blue);
                    Emblem(p,24,Milk);
                    for(int i=0;i<24;i+=4) Disk(p+44*circle[i],4,Ink,3);
                    break;
                case 3:
                    Disk(p,44,Milk); Disk(p,38,Ruby);
                    for(int i=0;i<24;i+=4) {
                        var q=p+23*circle[i];
                        Box(q,circle[i],6,3.5f,Ink);
                    }
                    Disk(p,5,0xff9d77);
                    break;
                case 4:
                    Box(p+24*v,u,30,17,Ink); Box(p+24*v,u,24,11,Milk);
                    Box(p+24*v,u,11,4,Ruby);
                    for(int i=-1;i<=1;i++) {
                        var q=p+19*i*u-13*v;
                        Disk(q,18,Ink,2); Disk(q-2*v,13,0xff6d7a,2);
                    }
                    Bubble(p-23*u+2*v,14,Ruby);
                    break;
                case 5:
                    for(int i=-1;i<=1;i+=2) {
                        var q=p+i*new Vector2(20,16);
                        BallBase(q,39,i<0?Sky:0xff8cb3,i<0?Blue:Raspberry);
                        BallEyes(q,11,7);
                        Box(q+13*v,u,6,3,Ink);
                    }
                    break;
                case 6:
                    Quad(p-10*u-37*v,p+28*u-37*v,p-3*u+6*v,p-31*u+6*v,Ink);
                    Quad(p-18*u+42*v,p-2*u-7*v,p+31*u-7*v,p+15*u+11*v,Ink);
                    Quad(p-5*u-29*v,p+12*u-29*v,p-4*u,p-19*u,White);
                    break;
                case 7:
                    Disk(p,43,Ink); Disk(p,37,Milk);
                    for(int j=0;j<24;j+=6) Box(p+30*circle[j],circle[j],5,3,Ink);
                    Stripe(p-22*v,p,4,Ink); Stripe(p,p+19*u+10*v,4,Ink);
                    Disk(p,7,Ruby);
                    break;
                case 8:
                    Disk(p,42,Ink); Disk(p,36,Gold); Emblem(p,31,Ink); Emblem(p,21,Sun);
                    Glint(p+31*u+20*v,11);
                    break;
                case 9:
                    Disk(p,46,Ink);
                    for(int x=-2;x<=2;x++) for(int y=-2;y<=2;y++) {
                        if(x*x+y*y>5) continue;
                        Box(p+16*x*u+16*y*v,u,6,6,(x+y)%2==0?Sky:x<y?0xfa85ef:Milk);
                    }
                    Glint(p+19*u+14*v,19);
                    break;
                case 10:
                    Box(p,u,35,35,Ink); Box(p,u,29,29,Milk);
                    Disk(p,10,Ruby);
                    for(int i=-1;i<=1;i+=2) for(int j=-1;j<=1;j+=2)
                        Disk(p+18*i*u+18*j*v,6,Ink,2);
                    break;
                case 11:
                    for(int i=0;i<24;i+=8) {
                        var q=p+22*circle[i];
                        Disk(q,22,Ink); Disk(q,17,i==0?Sun:i==8?Sky:0xff80a1);
                        BallEyes(q,6,4);
                    }
                    break;
                case 12:
                    BallEyes(p-8*v,17,8);
                    Quad(p-7*u+v,p+19*u+7*v,p-7*u+14*v,p-10*u+8*v,Orange);
                    for(int i=-2;i<=2;i++) Disk(p+10*i*u+(30-2*i*i)*v,3.4f,Ink,3);
                    break;
                case 13:
                    Disk(p,41,Ink,4); Disk(p,33,0xa7d1ff,4);
                    Disk(p,23,Ink,4); Disk(p,15,Indigo,4);
                    Box(p+7*v,new Vector2(.7f,-.7f),10,2.6f,Sky);
                    break;
                case 14:
                    var hub=p-9*u-11*v;
                    for(int i=0;i<24;i+=8)
                        Quad(hub,p+50*circle[i],p+51*circle[i+2],p+50*circle[i+4],i==0?Ruby:i==8?Blue:Gold);
                    Disk(hub,13,Ink); Disk(hub,8,Milk);
                    break;
                case 15:
                    for(int i=-2;i<=2;i++) {
                        var q=p+i*14*u+(-42+i*i*4)*v;
                        Stripe(q,p+i*6*u-16*v,3,shadow);
                    }
                    BallEyes(p+5*v,16,6);
                    Box(p+18*v,u,6,3,Ink);
                    Disk(p-27*u+14*v,6,0xff8068,2);
                    Disk(p+27*u+14*v,6,0xff8068,2);
                    break;
            }
            Glint(p-32*u-30*v,12);
        }
    }
}

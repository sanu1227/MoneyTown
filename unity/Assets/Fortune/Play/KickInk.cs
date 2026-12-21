using UnityEngine;
using static Sillyeok.Board;
using V=UnityEngine.Vector2;

namespace Sillyeok
{
    internal readonly partial struct DuoArt
    {
        static readonly int[] ShoeFill={
            Ruby,0x3b87ea,0x96c2c8,Milk,0x2ddbbb,0x465181,Sun,0xff8941,
            0xf45f9a,0x4d407c,0xbc67ff,0x4d81f4,0xc2f4ff,0x7add1a,0xff80bf,0x334858
        };
        static readonly int[] ShoeShade={
            Raspberry,0x1e3c94,0x385868,0x9dcfc9,0x117980,0x251f48,0xff851d,0xbb3722,
            Raspberry,Ink,0x5635ac,0x17357a,0x3e81b7,0x29804b,0xa01b78,0x112237
        };
        static readonly int[] ShoePatch={Sun,0x60ffdf,0xff9feb,0xff9348};

        void Sew(V a,V b,float r,int tint)
        {
            var normal=(b-a).normalized;
            Box((a+b)*.5f,normal,(b-a).magnitude*.5f,r,tint);
            Disk(a,r,tint,4); Disk(b,r,tint,4);
        }

        // The heel tag traces the third trait. It stays the same on every
        // landing of this build, so a flying boot never spoils the reveal.
        void HeelTag(int dept,V p)
        {
            var x=V.right;var y=V.up;
            int patch=ShoePatch[dept];
            if(dept==0) {
                Quad(p-x*24-y*5,p+x*14-y*9,p+x*18+y*16,p-x*19+y*7,Ink);
                Quad(p-x*17-y*2,p+x*12-y*6,p+x*14+y*11,p-x*13+y*4,patch);
                Quad(p-x*15-y*21,p+x*18-y*8,p+x*15+y*13,p-x*7-y*5,Ink);
                Quad(p-x*9-y*15,p+x*13-y*6,p+x*11+y*6,p-x*4-y*5,patch);
            } else if(dept==1) {
                Disk(p,18,Ink,2); Disk(p,14,patch,2);
                Box(p,x,10,3,Ink); Box(p,x,3,10,Ink);
            } else if(dept==2) {
                Emblem(p,22,Ink); Emblem(p,15,patch);
            } else {
                Box(p,x,18,14,Ink); Box(p,x,14,10,patch);
                Sew(p-x*13-y*7,p+y*2,2,Ink); Sew(p+x*13-y*7,p+y*2,2,Ink);
            }
        }

        void BladeOrTread(int shoe)
        {
            var x=V.right;
            if(shoe==12) {
                for(int j=0;j<2;j++) {
                    Box(new V(-37+68*j,52),x,9,13,Ink);
                    Box(new V(-37+68*j,52),x,5,13,Sky);
                }
                Sew(new V(-62,64),new V(40,64),7,Ink);
                Sew(new V(40,64),new V(62,51),7,Ink);
                Sew(new V(-61,63),new V(39,63),3,White);
                Sew(new V(39,63),new V(62,50),3,White);
            } else if(shoe==13) {
                for(int i=0;i<4;i++) {
                    int l=47+(i*9)%19;
                    var a=new V(-47+i*28,38); var b=new V(a.x,l);
                    Sew(a,b,8,Ink); Sew(a,b,4,0xa1ef29);
                }
            } else if(shoe==2) {
                for(int i=0;i<3;i++) {
                    var a=new V(-45+i*39,46);
                    Box(a,x,14,13,Ink);
                    Box(a,x,9,8,Orange);
                    Box(a,new V(.975f,-.222f),11,3,Sun);
                    Box(a+V.up*10,x,15,4,Ink);
                }
            } else if(shoe==4 || shoe==6 || shoe==15) {
                for(int i=0;i<6;i++) {
                    var a=new V(-49+i*18,44);
                    Box(a,new V(.96f,.28f),7,8,Ink);
                    Box(a+V.up,new V(.96f,.28f),4,4,shoe==4?Aqua:Milk);
                }
            }
        }

        void ShoeUpper(int shoe)
        {
            int fill=ShoeFill[shoe],shade=ShoeShade[shoe];
            bool tall=shoe==1 || shoe==2 || shoe==6 || shoe==12 || shoe==13;
            bool open=shoe==7 || shoe==14;
            int top=open?4:tall?-50:shoe==3 || shoe==5 || shoe==15?-9:-29;
            var x=V.right;
            // Rounded tip, sole, heel and tongue are separately inked.
            Quad(new V(-62,5),new V(47,1),new V(63,42),new V(-62,48),Ink);
            Disk(new V(48,21),25,Ink);
            Box(new V(-54,39),x,9,9,Ink);
            Quad(new V(-55,12),new V(57,9),new V(61,36),new V(-56,42),Milk);
            Disk(new V(48,21),19,Milk);
            if(!open) {
                Quad(new V(-53,top),new V(-9,top-6),new V(22,27),new V(-61,31),Ink);
                Quad(new V(-48,top+6),new V(-13,top+1),new V(19,22),new V(-54,28),shade);
                Quad(new V(-49,top+7),new V(-14,top+2),new V(14,15),new V(-41,11),fill);
                var u=new V(.989f,-.148f);
                Box(new V(-34,top),u,27,9,Ink);
                Box(new V(-34,top),u,22,4,shoe==6?Orange:Milk);
            }
            Quad(new V(-59,open?6:top+11),new V(-9,open?-8:top+1),new V(56,7),new V(56,29),Ink);
            Quad(new V(-62,9),new V(52,4),new V(53,30),new V(-62,34),Ink);
            Disk(new V(49,15),16,Ink);
            Quad(new V(-54,open?11:top+15),new V(-10,open?-4:top+6),new V(47,10),new V(47,24),shade);
            Quad(new V(-56,9),new V(49,8),new V(49,24),new V(-56,28),shade);
            Disk(new V(49,15),10,shade);
            Quad(new V(-43,open?11:top+13),new V(-12,open?-3:top+5),new V(49,9),new V(38,17),fill);
            Quad(new V(-45,8),new V(46,10),new V(38,17),new V(-47,20),fill);
            if(open) {
                Disk(new V(17,3),27,Ink); Disk(new V(17,3),21,fill);
                Disk(new V(17,4),13,shade);
            } else if(shoe!=6 && shoe!=13) {
                for(int i=0;i<3;i++) {
                    var p=new V(-6+i*11,Mathf.Lerp(top+3,11,.06f+i*.17f));
                    var q=p+new V(-6,10);
                    Sew(p,q,5,Ink);
                    Sew(p,q,2.6f,Milk);
                }
            }
            for(int i=0;i<4;i++) Box(new V(-45+i*22,35-i),new V(1,-.04f),6,2,shade);
            Glint(new V(49,12),6);
        }

        public void Globe()
        {
            var p=V.zero;
            BallBase(p,70,0x18bdff,0x3554df);
            // Small continents bend round the edge. The tilt and trailing
            // clouds suggest a very surprised planet being lapped.
            const int grass=0x7be36e,deep=0x129b72;
            Quad(new V(-59,-17),new V(-43,-41),new V(-22,-45),new V(-25,-17),deep);
            Disk(new V(-38,-18),16,grass);
            Disk(new V(-28,-37),17,grass);
            Disk(new V(-12,-41),10,grass);
            Disk(new V(-47,-24),10,grass);
            Quad(new V(11,-35),new V(27,-48),new V(49,-31),new V(25,-12),grass);
            Disk(new V(42,-20),13,grass);
            Disk(new V(32,-10),11,deep);
            Disk(new V(27,-14),11,grass);
            Disk(new V(-34,33),15,deep);
            Disk(new V(-32,28),16,grass);
            Disk(new V(-24,41),12,grass);
            Disk(new V(30,39),9,grass);
            Disk(new V(45,28),6,grass);
            for(int s=-1;s<=1;s+=2) {
                var eye=new V(s*19,-2);
                Disk(eye,18,Ink); Disk(eye,13,White);
                Disk(eye+new V(5,-4),6,Ink,2);
                Sew(new V(s*12,-28),new V(s*27,-23),3,Ink);
            }
            Disk(new V(1,25),13,Ink);
            Disk(new V(1,29),6,Ruby);
            Sew(new V(6,48),new V(26,48),3,Milk);
            Sew(new V(-66,-4),new V(-41,-4),4,Milk);
            Sew(new V(45,14),new V(67,14),4,Milk);
            Glint(new V(-43,-50),12); Glint(new V(52,39),9);
        }

        public void KickBoot(int id)
        {
            int shoe=NightKick.Shoe(id),dept=NightKick.Dept(id);
            var x=V.right; var y=V.up;
            BladeOrTread(shoe);
            if(shoe==14) {
                Sew(new V(27,3),new V(42,-28),3,Ink);
                Disk(new V(43,-44),23,Ink); Disk(new V(43,-44),18,Ruby);
                Disk(new V(39,-48),12,0xff65ab); Glint(new V(36,-52),7);
            }
            if(shoe==1) {
                Sew(new V(-4,-38),new V(14,-51),6,Ink);
                for(int j=0;j<2;j++) {
                    var p=new V(14+j*18,-51-j*7);
                    Disk(p,14,Ink,2); Disk(p,10,Sun,2); Disk(p,5,Ink,2);
                }
            }
            if(shoe==0) {
                Sew(new V(33,3),new V(48,-36),5,Ink);
                Sew(new V(34,3),new V(48,-36),2,Sun);
                Emblem(new V(49,-40),23,Ink); Emblem(new V(49,-40),17,Sun); Glint(new V(49,-40),9);
            }
            if(shoe==11) {
                // Two heels already tied together.
                Sew(new V(-29,-14),new V(42,-31),10,Ink);
                Sew(new V(-29,-14),new V(42,-31),5,Milk);
                Disk(new V(34,-31),18,Ink); Disk(new V(34,-31),13,0x7cc4fb);
                Sew(new V(27,-28),new V(46,-38),3,White);
            }
            ShoeUpper(shoe);
            var mid=new V(-25,7);
            if(shoe==0 || shoe==2) {
                Emblem(mid,18,Ink);
                Emblem(mid,13,shoe==2?Ruby:Sun);
            } else if(shoe==1) {
                for(int j=0;j<24;j+=4) Box(mid+14*circle[j],circle[j],7,5,Sun);
                Disk(mid,14,Gold,2); Disk(mid,8,Ink,2);
                Box(mid,new V(.707f,.707f),6,2,Milk);
            } else if(shoe==3 || shoe==4 || shoe==15) {
                Disk(mid,17,Ink,2);Disk(mid,13,Milk,2);
                if(shoe==3) {
                    Box(mid,x,10,3.7f,Ruby);Box(mid,x,3.7f,10,Ruby);
                } else if(shoe==4) {
                    Disk(mid,10,0x19a7a9,2); Disk(mid-x*3-y*3,4,White,2);
                    Disk(mid+12*x-14*y,6,Ink,2); Disk(mid+12*x-14*y,3,Aqua,2);
                } else {
                    Disk(mid,8,Gold,2); Glint(mid,5);
                }
            } else if(shoe==5 || shoe==8) {
                var t=shoe==5?Aqua:Sun;
                for(int i=0;i<3;i++) {
                    var p=new V(-10-i*6,12-i*6);
                    var q=new V(-43-i*6,18-i*11);
                    Sew(p,q,6,Ink);Sew(p,q,3,t);
                }
                if(shoe==8) {
                    Sew(new V(-49,5),new V(-29,14),6,Milk);
                    Sew(new V(-49,5),new V(-33,-7),6,Milk);
                }
            } else if(shoe==6) {
                var p=new V(-21,-13);
                Quad(p+x*8-y*19,p-x*14+y*6,p-x*3+y*6,p+x*14-y*19,Ink);
                Quad(p-x*5+y*1,p+x*13+y*1,p-x*9+y*28,p-x*3+y*8,Ink);
            } else if(shoe==7) {
                Box(new V(17,2),x,18,14,Ink); Box(new V(17,-2),x,14,6,Aqua);
                for(int j=-1;j<=1;j+=2) Disk(new V(17+j*11,10),4,Sun,2);
            } else if(shoe==9) {
                var bow=new V(6,-16);
                for(int i=-1;i<=1;i+=2) {
                    var p=bow+17*i*x-6*y;
                    Disk(p,16,Ink,2); Disk(p,11,Ruby,2);
                    Box(p,x,6,2,0xff9cce);
                }
                Disk(bow,10,Ink,2); Disk(bow,6,Gold,2);
                Box(new V(-36,39),x,14,3,Sun);Box(new V(43,36),x,11,3,Sun);
            } else if(shoe==10) {
                for(int i=0;i<5;i++) {
                    var p=new V(-38+i*13,14-(i%2)*9);
                    Disk(p,8,Ink,2);Disk(p,5,i%2==0?Aqua:Sun,2);
                }
            } else if(shoe==11 || shoe==12) {
                for(int j=0;j<2;j++)
                    Sew(new V(-34+j*15,-4),new V(-18+j*15,17),4,shoe==11?Sun:Blue);
            } else if(shoe==13) {
                for(int j=0;j<3;j++) {
                    Box(new V(-29,-24+j*14),x,18,5,Ink);
                    Box(new V(-20,-24+j*14),x,6,3,Milk);
                }
            } else {
                Disk(new V(9,1),4,Ink,2);Disk(new V(24,1),4,Ink,2);
                Sew(new V(14,9),new V(19,9),2,Ink);
            }
            HeelTag(dept,new V(-53,-36));
        }

    }
}

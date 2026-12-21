using UnityEngine;
using static Sillyeok.Board;
using V=UnityEngine.Vector2;

namespace Sillyeok
{
    // All five machines share enamel edges, a coin-yellow button and a
    // thick contour. Keep their silhouettes recognizable at ticket size.
    internal readonly partial struct DuoArt
    {
        void PlateAt(float x,float y,float w,float h,int rim,int fill,float seam=4)
        {
            Box(new V(x,y),V.right,w,h,rim);
            Box(new V(x,y),V.right,w-seam,h-seam,fill);
        }
        void MachineFeet(float x,float y)
        {
            for(int d=-1;d<=1;d+=2) PlateAt(x*d,y,11,9,Ink,0x536487);
        }
        void LampAt(float x,float y,int fill)
        {
            var p=new V(x,y);
            Disk(p,10,Ink,2);Disk(p,6,fill,2);
            Disk(p+new V(-2,-2),2,Milk,4);
        }
        void ColaMachine()
        {
            MachineFeet(30,62);
            PlateAt(0,-2,53,66,Ink,Raspberry,6);
            Box(new V(-5,-8),V.right,42,54,Ruby);
            PlateAt(-8,-21,35,34,Ink,Sky);
            Box(new V(-9,-21),V.right,30,4,Ink);
            for(int i=0;i<6;i++) {
                V p=new V(-27+19*(i%3),-36+30*(i/3));
                int tint=i==0 || i==4?Sun:i==1 || i==5?Ruby:0x01aa97;
                Box(p,V.right,8,11,Ink);
                Box(p,V.right,5,8,tint);
                Box(p,V.right,5,2,Milk);
            }
            LampAt(36,-30,Sun);
            Box(new V(36,-5),V.right,4,10,Ink);
            PlateAt(-4,37,35,15,Ink,0x631535);
            Box(new V(-4,31),V.right,28,4,Indigo);
            Sew(new V(-41,-59),new V(-15,-59),2,Milk);
            Glint(new V(36,35),10);
        }
        void Duplicator()
        {
            MachineFeet(37,51);
            Quad(new V(-52,11),new V(-69,-52),new V(8,-68),new V(43,-6),Ink);
            Quad(new V(-48,6),new V(-62,-48),new V(5,-62),new V(33,-9),Milk);
            for(int k=0;k<3;k++) {
                var p=new V(-47+3*k,-36+10*k);
                Box(p+new V(15,-3),new V(.977f,-.21f),20-4*k,2,Indigo);
            }
            PlateAt(0,13,65,41,Ink,Blue,6);
            Box(new V(-5,3),V.right,54,25,0x50bff5);
            PlateAt(0,-19,60,10,Ink,Milk);
            PlateAt(-12,12,36,12,Ink,Indigo);
            LampAt(43,6,Sun);LampAt(43,29,0x55ffd5);
            Quad(new V(-39,11),new V(13,11),new V(31,65),new V(-33,65),Ink);
            Quad(new V(-34,14),new V(10,14),new V(24,60),new V(-29,60),White);
            Emblem(new V(-7,37),16,Raspberry); Emblem(new V(-7,37),9,Sun);
        }
        void ReturnsCrate()
        {
            Box(new V(0,16),V.right,61,51,Ink);
            Box(new V(0,16),V.right,55,45,0x814128);
            Box(new V(-7,14),V.right,48,45,0xe07a24);
            PlateAt(0,-32,69,19,Ink,Gold,6);
            Box(new V(0,-32),V.right,44,6,Ink);
            var x=V.right;
            Box(new V(-7,-50),x,32,17,Ink);
            Box(new V(-7,-50),x,27,12,Milk);
            Box(new V(-7,-50),x,5,12,0xd69a55);
            for(int k=0;k<2;k++) {
                int c=k==0?Ink:Milk; float r=k==0?10:5;
                Sew(new V(-16,9),new V(21,9),r,c);
                Sew(new V(21,9),new V(21,39),r,c);
                Sew(new V(21,39),new V(-1,39),r,c);
                Sew(new V(-24,9),new V(-9,-4),r,c);
                Sew(new V(-24,9),new V(-9,23),r,c);
            }
            Box(new V(43,47),x,4,7,Sun);
        }
        void DeskFan()
        {
            var p=new V(0,-15);
            PlateAt(0,43,17,21,Ink,0x69e3df);
            PlateAt(0,60,42,12,Ink,0x20b7ba,5);
            Box(new V(14,58),V.right,11,3,Sun);
            Disk(p,61,Ink);Disk(p,55,0x088495);Disk(p,49,Ink);
            Disk(p,44,0x224061);
            for(int i=0;i<3;i++) {
                float t=i*2.094395f+.31f;
                var u=new V(Mathf.Sin(t),-Mathf.Cos(t));var v=new V(u.y,-u.x);
                var end=p+26*u+3*v;
                Disk(end,16,Sky,2);
                Quad(p-u*5,p+u*22+v*18,p+u*29-v*11,p+v*3,0x51e8ca);
                Disk(end+v*5,7,Milk,2);
            }
            Disk(p,15,Ink,2);Disk(p,10,Gold,2);Disk(p+new V(-2,-3),4,Milk,3);
            for(int i=0;i<2;i++) {
                V q=new V((i==0?-1:1)*58,-17);
                Sew(q+new V(-1,18),q,3,White);
            }
        }
        void Microwave()
        {
            MachineFeet(47,46);
            PlateAt(0,0,75,46,Ink,Grape,6);
            Box(new V(-5,-6),V.right,64,34,0xaf72ff);
            PlateAt(-16,0,46,35,Ink,0x442452,5);
            Box(new V(-16,23),V.right,31,3,Sky);
            Disk(new V(-17,3),17,Orange,2);
            Disk(new V(-17,1),13,Sun,2);
            Emblem(new V(-17,-2),11,Milk);
            Sew(new V(-52,-6),new V(-35,-23),2,Milk);
            Sew(new V(-54,9),new V(-22,-23),2,Milk);
            LampAt(49,22,Sun); LampAt(49,0,0x55ffd5);
            PlateAt(49,-23,14,9,Ink,Raspberry,3);
            for(int i=-1;i<=1;i++) {
                V q=new V(17*i,-50);
                Sew(q,q+new V(5,-12),4,Ink);
                Sew(q+new V(5,-12),q+new V(1,-19),4,Ink);
                Sew(q,q+new V(5,-12),2,Milk);
                Sew(q+new V(5,-12),q+new V(1,-19),2,Milk);
            }
        }
        public void RepairUnit(int machine)
        {
            switch(machine) {
                case 0: ColaMachine(); break;
                case 1: Duplicator(); break;
                case 2: ReturnsCrate(); break;
                case 3: DeskFan(); break;
                case 4: Microwave(); break;
            }
        }
    }
}

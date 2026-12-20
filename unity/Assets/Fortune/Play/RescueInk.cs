using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    internal readonly partial struct DuoArt
    {
        // A stranded park duck in a striped lifebuoy. Use one mesh even when
        // the bill opens and the weapon department badge bounces into view.
        public void RescueRing(int state)
        {
            int id=state/128,dept=NightRescue.Dept(id);
            float pop=state%128*.01f;
            var u=Vector2.right;
            var v=Vector2.up;
            var tub=new Vector2(0,12);
            Disk(tub+4*v,68,Ink);
            Disk(tub,68,Ink);
            Disk(tub,63,Milk);
            Disk(tub,58,Ink);
            Disk(tub,55,Ruby);
            for(int i=0;i<4;i++) {
                var d=circle[i*6+3];
                var q=new Vector2(-d.y,d.x);
                Quad(tub+26*d-8*q,tub+51*d-18*q,tub+51*d+18*q,tub+26*d+8*q,Milk);
            }
            Disk(tub,36,Ink);
            Disk(tub,31,Blue);
            // Small tuft, black brows and a hinged orange bill.
            var p=tub-(5+pop*10)*v;
            Disk(p-36*v-11*u,14,Ink);
            Disk(p-40*v+6*u,15,Ink);
            Disk(p,42,Ink);
            Disk(p-36*v-11*u,9,Sun);
            Disk(p-40*v+6*u,10,Sun);
            Disk(p,37,Sun);
            for(int i=-1;i<=1;i+=2) {
                var eye=p+16*i*u-6*v;
                Disk(eye,8,Ink);
                Disk(eye-2*u-3*v,2.9f,White,2);
                Disk(eye+9*i*u+13*v,6,0xff8052);
                Box(eye-13*v,new Vector2(.91f,-i*(.2f+.19f*pop)),10,3,Ink);
            }
            var jaw=p+v*(21+pop*9);
            Disk(jaw,16,Ink);
            Disk(jaw,11,Raspberry);
            Disk(jaw+3*v,7,0xff728b);
            Box(p+v*(17+pop*4),u,16,6+pop*4,Ink);
            Box(p+v*12,u,23,8,Ink);
            Box(p+v*11,u,19,5,Gold);
            Box(p+v*14,u,18,2,Orange);
            Disk(p-6*u+10*v,2,Ink,2);
            Disk(p+6*u+10*v,2,Ink,2);
            CrewPin(new Vector2(48+3*pop,43+pop*5),dept);
            if(pop>.08f) {
                Glint(new Vector2(-49,-32-pop*13),7+9*pop);
                Glint(new Vector2(51,-31-pop*6),5+6*pop);
            }
        }
    }
}

using UnityEngine;

namespace Sillyeok
{
    internal readonly partial struct PierInk
    {
        // Positions on the title illustration. Follow the existing bulbs, and
        // keep the paper ticket, roller coaster and cabinet on separate beats.
        static readonly Vector2[] Cabinet={
            P(1036,102),P(1062,92),P(1089,82),P(1117,72),P(1145,61),P(1173,51),
            P(1201,40),P(1229,30),P(1258,19),P(1287,9),P(1316,0)
        };
        static readonly Vector2[] Coaster={
            P(664,255),P(671,238),P(682,219),P(698,201),P(715,190),
            P(733,182),P(751,183),P(767,187),P(782,197),P(795,212),
            P(806,231),P(812,249),P(817,270),P(823,292),P(831,318)
        };
        static readonly Vector2[] Gondolas={
            P(1544,166),P(1496,188),P(1469,221),P(1463,264),
            P(1464,309),P(1483,364),P(1541,391),P(1595,370)
        };

        // One slow pass per row. Smoothly reach zero at both ends, including
        // the seam of the eight-second loop. No global brightness change.
        static float Sweep(float seconds,float center,float radius,float loop)
        {
            float distance=Mathf.Abs(Mathf.Repeat(seconds-center+loop*.5f,loop)-loop*.5f);
            float t=Mathf.Max(0,1-distance/radius);
            return t*t*(3-2*t);
        }

        internal void Poster(float seconds,float scale)
        {
            if(scale<=0) return;
            for(int i=0;i<Cabinet.Length;i++) {
                float pass=scale*Sweep(seconds,.55f-.115f*(i-4),.42f,4);
                if(pass>.01f) {
                    Glow(Cabinet[i],34,0xff4594,pass*.66f);
                    Glow(Cabinet[i],19,0xfff7cc,pass);
                }
            }
            for(int i=0;i<Coaster.Length;i++) {
                float pass=scale*Sweep(seconds,.3f+i*.095f,.38f,4);
                if(pass>.01f) Glow(Coaster[i],25,i<4?0x3dfbff:0xff4992,pass);
            }
            for(int i=0;i<Gondolas.Length;i++) {
                float pass=scale*Sweep(seconds,1.8f+i*.44f,.81f,8);
                if(pass>.01f) {
                    Glow(Gondolas[i],31,0x40eaff,pass*.63f);
                    Glow(Gondolas[i],18,0xfffcd3,pass);
                }
            }
            Glimmer(P(1364,756),scale*Sweep(seconds,.84f,.65f,4),35,0xffc62f);
            Glimmer(P(950,103),scale*Sweep(seconds,2.12f,.57f,4),24,0x92faff);
            Glimmer(P(154,141),scale*Sweep(seconds,2.86f,.54f,8),26,0xffc62f);
            Glimmer(P(456,119),scale*Sweep(seconds,3.47f,.56f,8),22,0xffc62f);
            Glimmer(P(1537,278),scale*Sweep(seconds,5.5f,1.1f,8),27,0x62f9ff);
            Glimmer(P(1346,65),scale*Sweep(seconds,6.7f,.55f,8),23,0x92faff);
        }

        void Glimmer(Vector2 p,float pass,float radius,int tint)
        {
            if(pass<=.01f) return;
            Glow(p,radius*1.45f,tint,.54f*pass);
            var rays=Ink(0xffffed,pass);
            var x=new Vector2(1,.21f)*radius*(.25f+pass*.75f);
            var y=new Vector2(-x.y,x.x);
            Diamond(p,x,y*.13f,rays);
            Diamond(p,y*1.18f,x*.13f,rays);
        }
    }
}

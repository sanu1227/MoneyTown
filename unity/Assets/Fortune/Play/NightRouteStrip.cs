using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    internal enum RouteStamp { Ahead, Here, Ticket, Missed, Aboard, Stranded }

    internal readonly partial struct DuoArt
    {
        // 64 by 48 logical units, also readable at 32 by 24 pixels.
        internal void RouteSign(RouteStamp state)
        {
            var o=Vector2.zero;
            var u=Vector2.right;
            if(state==RouteStamp.Here) {
                for(int side=-1;side<=1;side+=2) {
                    Box(new Vector2(14*side,16),u,6,8,Ink);
                    Box(new Vector2(14*side,18),u,3,5,Slate);
                    Box(new Vector2(26*side,-3),u,6,9,Ink);
                    Box(new Vector2(27*side,-4),u,3,6,Sun);
                }
                Box(new Vector2(0,-1),u,24,21,Ink);
                Box(new Vector2(0,-1),u,21,18,Sun);
                Box(new Vector2(0,-4),u,18,10,Ink);
                Box(new Vector2(0,-4),u,15,7,0x246ad9);
                Box(new Vector2(0,-16),u,8,2,Ink);
                for(int s=-1;s<=1;s+=2) {
                    Triangle(new Vector2(2*s,0),new Vector2(12*s,-8),new Vector2(11*s,0),White);
                    Box(new Vector2(14*s,11),u,5,4,Ink);
                    Box(new Vector2(14*s,11),u,3,2,White);
                }
                Box(new Vector2(0,12),u,6,2,Ink);
            } else if(state==RouteStamp.Ticket) {
                var slope=new Vector2(.99f,-.14f);
                Box(o,slope,30,19,Ink);
                Box(o,slope,27,16,Aqua);
                for(int side=-1;side<=1;side+=2) Disk(slope*(27*side),5,Ink,3);
                Emblem(o,14,Ink);
            } else if(state==RouteStamp.Aboard) {
                Emblem(o,26,Ink);
                Emblem(o,22,Sun);
                Box(new Vector2(-5,2),new Vector2(.71f,.71f),6,3,Ink);
                Box(new Vector2(4,-1),new Vector2(.64f,-.77f),10,3,Ink);
            } else if(state==RouteStamp.Missed || state==RouteStamp.Stranded) {
                Disk(o,22,Ink,2);
                if(state==RouteStamp.Stranded) Box(o,u,24,16,Ink);
                Disk(o,18,0xff9586,2);
                Box(o,new Vector2(.71f,.71f),13,3.5f,Ink);
                Box(o,new Vector2(.71f,-.71f),13,3.5f,Ink);
            } else {
                Disk(o,18,Ink,2);
                Disk(o,14,Slate,2);
            }
        }
    }

    public sealed partial class FestivalGame
    {
        RouteStamp StampAt(int leg)
        {
            if(leg>Trip.Leg) return RouteStamp.Ahead;
            int won=RouteOutcome(4*leg+3);
            if(won<0) return RouteStamp.Here;
            if(leg==5) return won==1?RouteStamp.Aboard:RouteStamp.Stranded;
            return won==1?RouteStamp.Ticket:RouteStamp.Missed;
        }

        void RouteLine(float x,float y,float width)
        {
            // Register after the normal actions so Enter keeps its old default.
            bool hot=Area("nightRoute",x,y-5,width,81);
            float gap=(width-101)/6f;
            ui.Box(x+gap*.5f,y+18,gap*5,6,0x515281);
            if(Trip.Leg>0) ui.Box(x+gap*.5f,y+18,gap*Trip.Leg,6,Aqua);
            for(int i=0;i<6;i++) {
                float left=x+gap*i,center=left+gap*.5f;
                var stamp=StampAt(i);
                int ink=stamp==RouteStamp.Ahead?Slate:stamp==RouteStamp.Ticket?Aqua:
                    stamp==RouteStamp.Missed || stamp==RouteStamp.Stranded?Coral:Sun;
                ui.RouteSign(stamp,center,y+21);
                if(stamp==RouteStamp.Ahead) ui.Words((i+1).ToString(),center-14,y+5,28,30,18,Ink);
                string name=stamp==RouteStamp.Aboard?"탑승 성공":stamp==RouteStamp.Stranded?"놓침":
                    hot && stamp==RouteStamp.Ticket?"승차권 +1":hot && stamp==RouteStamp.Missed?"실패":
                    hot && stamp==RouteStamp.Here?Trip.Boss?"보스전":(Trip.Round+1)+"길":StationNames[i];
                ui.Words(name,left,y+43,gap,31,19,ink);
            }
            float tab=x+width-96;
            ui.Box(tab,y+5,94,60,hot?Sun:0x37386b,8);
            ui.Words("노선표 ›",tab+6,y+4,82,59,21,hot?Ink:White);
        }
    }
}

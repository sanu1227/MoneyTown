using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        void PassClip(float x,float y,int hero)
        {
            ui.Box(x-43,y-2,86,22,Ink,4);
            ui.Box(x-37,y+3,74,12,Indigo,3);
            ui.Box(x-24,y-15,48,30,Ink,4);
            ui.Box(x-19,y-12,38,23,Colors[hero],3);
            ui.Box(x-19,y-12,12,23,White,3,.3f);
            ui.Box(x-32,y-6,64,16,Ink,3);
            ui.Box(x-28,y-3,56,9,Slate,2);
            ui.Box(x-27,y-3,54,4,White,2);
        }

        void StaffPass(int hero)
        {
            float x=70+hero*370;
            bool mine=selected==hero;
            bool hot=Area("hero"+hero,x,278,346,436);
            float age=Clock-pickedAt;
            float settle=mine && feedback==2 && age>=0 && age<.34f?Hop(age/.34f):0;
            float y=(mine?273:hot?287:299)-settle*7;
            int paper=mine?Milk:0xe7ebf3;
            int edge=mine?Sun:hot?Aqua:Ink;
            ui.Box(x+6,y+10,346,413,Ink,9);
            ui.Box(x-2,y-3,350,419,Ink,9);
            ui.Box(x+2,y+1,342,411,edge,9);
            ui.Box(x+9,y+8,328,397,paper,7);
            ui.StaffPhoto(hero,x+9,y+8,328,248,mine);
            ui.Box(x+9,y+251,328,7,Ink);
            ui.Oval(x+171,y+245,223,26,Ink,0,.33f);
            for(int j=0;j<14;j++) ui.Box(x+23+22*j,y+267,12,3,Indigo,0,.33f);
            ui.Oval(x+6,y+268,22,22,Ink);
            ui.Oval(x+340,y+268,22,22,Ink);
            PassClip(x+173,y+5,hero);

            ui.Badge(x+7,y+17,73,48,Ink,10);
            ui.Words("0"+(hero+1),x+12,y+17,63,46,25,White);
            if(mine) {
                ui.Badge(x+237,y+12,114,47,Sun,11);
                ui.Words("내 직원증",x+243,y+13,102,43,20,Ink);
            }

            int pose=mine?CardPose(age,feedback):0;
            float lean=pose==4?-8:pose==5?12:0;
            float size=pose==0?211:pose==2?224:213;
            float lift=mine && feedback==2?2*Mathf.Sin(Clock*3.1f):0;
            ui.Crew(hero,pose,x+171+(hero>1?-lean:lean),y+250,size,hero>1,lift,0,White,1,mine?2:0,mine);
            ui.Words(Roster.Names[hero],x+31,y+276,170,64,46,Ink,TextAnchor.MiddleLeft);
            ui.Words(Roster.Jobs[hero],x+32,y+338,195,48,24,Indigo,TextAnchor.MiddleLeft);
            ui.StaffPin(hero,x+276,y+335,100,mine?-9-16*settle:5);
        }
    }
}

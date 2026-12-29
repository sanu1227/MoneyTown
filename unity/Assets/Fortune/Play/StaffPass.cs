using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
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
            ui.Badge(x+7,y+17,61,48,Ink,10);
            ui.Words((hero+1).ToString(),x+12,y+17,51,46,25,White);

            int pose=mine?CardPose(age,feedback):0;
            float lean=pose==4?-8:pose==5?12:0;
            float size=pose==0?211:pose==2?224:213;
            float lift=mine && feedback==2?2*Mathf.Sin(Clock*3.1f):0;
            ui.Crew(hero,pose,x+171+(hero>1?-lean:lean),y+250,size,hero>1,lift,0,White,1,mine?2:0,mine);
            ui.Words(Roster.Names[hero],x+14,y+271,318,66,46,Ink);
            ui.Words(Roster.Jobs[hero],x+14,y+337,318,48,25,Indigo);
        }
    }
}

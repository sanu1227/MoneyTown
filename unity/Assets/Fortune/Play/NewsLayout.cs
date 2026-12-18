using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    // This composition has no gameplay HUD. It only takes anonymised cut data.
    // The left engraving re-stages the contact. The right column is its score.
    internal static class NewsLayout
    {
        const int Stock=0xfff2ce,Red=0xd62332,Pulp=0xe1c99b;

        public static void Compose(Board b,Font hand,NewsCut[] reel,int focus)
        {
            var c=reel[focus];
            b.Begin();
            b.Box(0,0,1600,900,Stock);
            Picture(b,c);
            // Mask the full-screen speed lines at the four edges of the print.
            b.Box(0,0,1600,155,Stock);
            b.Box(0,0,29,900,Stock);
            b.Box(1099,0,501,900,Stock);
            b.Box(0,758,1600,142,Stock);

            b.Box(30,22,1540,5,Ink);
            b.Box(30,132,1540,8,Ink);
            b.Box(30,143,1540,2,Ink);
            b.Words("복 작 일 보",32,27,336,98,75,Ink,lettering:hand);
            b.Box(389,44,77,73,Red,3,1,5);
            b.Words("호외",392,45,69,70,31,White,lettering:hand,rotation:5);
            b.Words(c.Headline,497,30,813,94,51,Ink,TextAnchor.MiddleLeft);
            b.Box(1338,41,3,76,Ink);
            b.Words("실력겜",1350,30,217,51,36,Ink);
            b.Words(c.Count+"인  /  "+Roster.Rounds[c.Stage],1350,78,217,41,24,Red);
            Report(b,hand,c);
            Chain(b,reel,focus);
            b.End();
        }

        static void Picture(Board b,NewsCut c)
        {
            b.Box(29,155,1070,603,Ink);
            b.Art(c.Stage==0?"MarketGate":c.Stage==1?"DrumCourt":"Festival",-1,36,161,1056,591);
            bool solo=c.Self && c.Partner<0;
            bool pair=c.Partner>=0 && c.Partner!=c.Target && !c.Self;
            float x=solo?592:859;
            bool hurt=c.Delta<0;
            var pop=new Vector2(x-133,488);
            b.Rays(pop,.26f,.86f);
            if(c.Draw) {
                // Sudden death belongs to the draw, never to an attacking character.
                b.Oval(335,490,313,313,Ink);
                b.Oval(335,490,295,295,Sun);
                b.Oval(335,490,243,243,Ink,8);
                b.Box(280,435,110,110,Ink,0,1,13);
                b.Box(293,448,84,84,Stock,0,1,13);
            } else if(!solo) {
                int lead=c.Self?c.Partner:c.Source;
                if(pair) Actor(b,c,c.Partner,424,569,321,true,false);
                Actor(b,c,lead,pair?232:307,705,pair?367:449,true,false);
            }
            // A single figure for a self hit. A mistimed duet can still show the other partner.
            Actor(b,c,c.Target,x,706,solo?481:436,false,hurt);
            if(hurt) {
                var from=solo?new Vector2(765,402):new Vector2(432,510);
                var bend=solo?new Vector2(604,183):new Vector2(545,447);
                b.Stroke(from,bend,pop,28,Ink);
                b.Stroke(from,bend,pop,19,Sun);
                b.Stroke(from,bend,pop,8,White);
                if(pair) {
                    b.Stroke(new Vector2(538,393),new Vector2(637,399),pop,20,Ink);
                    b.Stroke(new Vector2(538,393),new Vector2(637,399),pop,12,Aqua);
                }
                b.Art("Broadcast",2,pop.x-107,pop.y-111,214,214,false,1,-13);
                b.Star(pop+new Vector2(31,-127),54,23,1);
                b.Star(pop+new Vector2(-94,86),42,-11,1);
            } else {
                float start=solo?213:419;
                for(int i=0;i<5;i++) {
                    float t=i*.25f;
                    float px=Mathf.Lerp(start,x-160,t),py=527-163*Mathf.Sin(t*3.03f)+t*54;
                    float w=61+10*i;
                    b.Art("Broadcast",1,px-w*.5f,py-w*.5f,w,w,false,1,i*24-21);
                    if(i==1 || i==3) {
                        b.Box(px-14,py-76,28,8,0x438414);
                        b.Box(px-4,py-86,8,28,0x438414);
                    }
                }
            }
            b.Badge(58,181,367,59,Sun);
            b.Words(c.CauseName,71,180,c.Partner<0?340:280,58,28,Ink);
            if(c.Partner>=0)
                b.Crest(new Vector2(394,211),116,Duo.Find(c.Source,c.Partner),-8);
            b.Oval(950,246,191,98,Ink);
            b.Words(c.Change,866,192,168,98,74,hurt?Sun:Aqua,rotation:-7);
        }

        static void Actor(Board b,NewsCut c,int who,float x,float y,float size,bool acting,bool hurt)
        {
            b.Oval(x,y,size*.76f,size*.139f,Ink,0,.28f);
            if(who<0) {
                string sprite=c.Stage==2?"Tiger":hurt?"RivalHit":"Rivals";
                int cell=c.Stage==2?(hurt?2:acting?1:3):2*c.Stage+(acting || hurt?1:0);
                b.Actor(sprite,cell,x,y,size,acting,3,hurt?-8:0);
            } else {
                int pose=hurt?3:acting?who:who==3?2:0;
                b.Oval(x,y,size*.84f,size*.14f,Colors[who],6);
                b.Actor(acting?"Finish":Roster.Art[who],pose,x,y,size,!acting,6,hurt?-11:0);
            }
        }

        static void Report(Board b,Font hand,NewsCut c)
        {
            b.Box(1120,155,450,56,Ink);
            b.Words(Roster.Streets[c.Stage]+"   /   "+Roster.Rules[c.Rule],1124,154,442,56,26,White);
            b.Words(c.Sender,1120,228,450,76,51,Ink);
            b.Box(1338,310,14,20,Red);
            b.Pointer(1345,350,48,24,Red);
            b.Words(c.Recipient,1120,354,450,71,51,Ink);
            b.Box(1127,440,436,3,Ink);
            b.Words(c.Target<0?"상대 체력":"팀 체력",1127,454,146,57,25,Ink);
            b.Words(c.Before+"  →  "+c.After,1275,450,288,66,44,c.Delta<0?Red:0x07695f);
            b.Box(1127,523,436,3,Ink);
            b.Balloon(1114,541,336,156,1453,675);
            b.Words(c.Comment,1130,554,294,122,31,Ink,lettering:hand,rotation:3);
            b.Art("Broadcast",0,1391,584,192,187);
            b.Words("현장 중계   까랑",1129,699,227,45,23,Ink);
        }

        static void Chain(Board b,NewsCut[] reel,int focus)
        {
            b.Box(29,773,1542,4,Ink);
            b.Box(29,870,1542,5,Ink);
            b.Words(reel.Length>1?reel.Length+"연쇄":"한 방",33,785,167,76,36,Ink);
            float slot=1357f/reel.Length;
            for(int i=0;i<reel.Length;i++) {
                var c=reel[i];
                float x=210+i*slot;
                b.Box(x,785,slot-9,76,i==focus?Ink:Pulp,11);
                b.Words(c.Number+"타",x+12,785,65,74,24,i==focus?Sun:Ink);
                if(reel.Length<=2) {
                    string line=c.Sender+"   →   "+c.Recipient+"   "+c.Change;
                    b.Words(line,x+89,784,slot-115,74,29,i==focus?White:Ink);
                } else {
                    b.Words(c.Sender,x+90,786,slot-124,34,22,i==focus?Aqua:Indigo,TextAnchor.MiddleLeft);
                    b.Words("→  "+c.Recipient+"   "+c.Change,x+89,816,slot-119,43,26,i==focus?White:Ink,TextAnchor.MiddleLeft);
                }
            }
        }
    }
}

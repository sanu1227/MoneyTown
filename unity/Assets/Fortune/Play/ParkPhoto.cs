using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    // The photographer only knows the cast and the award on the result sheet.
    // Never give the print job a room, nicknames, input history or a screen grab.
    internal readonly struct ParkPhoto
    {
        const int Paper=0xfff6e2,Blue=0x1a3072,Red=0xb43231;
        static readonly int[] Pen={0xb92e32,0x205abe,0xa65300,0x69389c};
        readonly int[] heroes;
        readonly bool won;
        readonly int star,prize,score;

        public ParkPhoto(Frame s)
        {
            heroes=new int[s.Count];
            for(int i=0;i<s.Count;i++) heroes[i]=s.Players[i].Hero;
            won=s.Won;
            star=s.Star;
            prize=s.Prize;
            score=s.Prize<0?0:s.Players[star].Stat(prize);
        }

        string Note()
        {
            string name=Roster.Names[heroes[star]];
            string call=name+((name[name.Length-1]-'가')%28==0?"야":"아");
            switch(prize) {
                case 0: return name+" 혼자 상대 체력을 "+score+" 깎았다.";
                case 1: return call+", 상대 체력은 왜 "+score+" 채워 줬어?";
                case 2: return call+", 우리 팀 체력 "+score+" 돌려줘.";
                case 3: return name+" 덕에 우리 팀 체력이 "+score+" 찼다.";
                case 4: return call+", 도장 "+score+"번 찍었으면 하나 공짜 아냐?";
                default: return won?"저 녀석, 집에 어떻게 데려가지?":"다음 여름엔 사탕 금지.";
            }
        }

        public void Compose(Board b,Font hand)
        {
            b.Begin();
            b.Box(0,0,1600,900,Paper);
            b.Art("PierSunset",-1,34,32,1532,862);
            b.Words("파도랜드",484,53,632,128,106,Blue,lettering:hand,rotation:3);
            b.Stroke(new Vector2(610,183),new Vector2(789,146),new Vector2(984,158),6,Blue);

            int count=heroes.Length;
            for(int i=0;i<count;i++) {
                int hero=heroes[i];
                float size=count==2?536:count==3?500:411;
                // The child's head just clears the rail. Let the taller crane
                // lean over the others. Each friend faces back into the photo.
                size+=hero==3?(count==2?21:45):hero==2?-43:0;
                float x=Center(i);
                bool flip=hero==3?x<800:x>800;
                b.Art(won?"GroupWin":"GroupLoss",hero,x-size*.5f,702-size*.951f,size,size,flip);
            }

            // Cover the straight cuts across the torsos with the paper margin.
            b.Box(0,700,1600,200,Paper);
            for(int i=0;i<count;i++) {
                int hero=heroes[i];
                float x=Center(i);
                b.Words(Roster.Names[hero],x-104,705,208,66,55,Pen[hero],lettering:hand,rotation:i%2==0?4:-3);
                if(i==star && prize>=0) b.Star(new Vector2(x-79,741),39,-13,1);
            }
            b.Words(Note(),282,778,1036,93,46,Blue,lettering:hand,rotation:1);
            Stamp(b,hand);
            b.Words("실력겜",1325,794,217,66,46,Red,lettering:hand,rotation:-5);
            b.End();
        }

        float Center(int i)
        {
            int n=heroes.Length;
            float spacing=n==2?509:n==3?456:368;
            return 800+(i-(n-1)*.5f)*spacing;
        }

        void Stamp(Board b,Font hand)
        {
            b.Oval(173,819,232,107,Red,6);
            b.Oval(173,819,215,92,Red,2);
            b.Words(won?"1,000장":"999장",62,775,222,81,50,Red,lettering:hand,rotation:6);
        }
    }
}

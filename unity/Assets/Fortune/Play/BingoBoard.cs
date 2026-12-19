using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        bool bingoOpen;
        int bestBingo,lastChime;
        float ribbonX;
        string bingoHint;
        bool HasCard => game?.Bingo!=null && game.Bingo.Length==Bingo.Count;
        static readonly string[] BingoLabels=LineLabels();
        static readonly string[] ExtraLines={"·  ·  ·","+1줄","+2줄","+3줄","+4줄"};
        static string[] LineLabels()
        {
            var titles=new string[9];
            for(int i=0;i<8;i++) titles[i]="사고 빙고  "+i+"줄";
            titles[8]="황금 빙고  8줄";
            return titles;
        }
        static string BingoTitle(int lines) => BingoLabels[lines];
        static int StampColor(BingoView view,int i) => view.InLine(i)?Sun:view.Has(i)?Aqua:0x383761;

        string Witness(BingoStamp stamp)
        {
            if(stamp.From<0) return Roster.Beasts[stamp.Stage];
            return stamp.Partner<0?NameOf(stamp.From):Pair(stamp.From,stamp.Partner);
        }

        string CardHint()
        {
            if(!HasCard) return null;
            if(game.Stage==0) return "사고 빙고    /    우리 팀이 겪은 일에 자동으로 표시돼. 전투 중 "+historyHint+"!";
            var view=new BingoView(game.Bingo);
            int best=-1,lines=0;
            for(int i=0;i<Bingo.Count;i++) {
                int kind=game.Bingo[i].Kind;
                if((kind==Bingo.Drums && game.Stage!=1) || (kind==Bingo.Flowers && game.Stage!=2)) continue;
                int more=view.Gain(i);
                if(more>lines) { best=i; lines=more; }
            }
            if(best<0) return BingoTitle(view.Total)+"    /    전투 중 "+historyHint+"!";
            return "사고 빙고    /    ‘"+Bingo.Names[game.Bingo[best].Kind]+"’ 나오면  +"+lines+"줄!";
        }

        void CheckMark(float x,float y,float size,int color)
        {
            var bend=new Vector2(x-size*.09f,y+size*.21f);
            ui.Line(new Vector2(x-size*.28f,y-size*.03f),bend,size*.12f,color);
            ui.Line(bend,new Vector2(x+size*.28f,y-size*.24f),size*.12f,color);
        }

        // The packet can arrive while the weapon is still in flight. Both the little
        // ticket and the expanded one use the same contact cutoff as the HP gauges.
        BingoView VisibleBingo(float tick) => new BingoView(game.Bingo,Mathf.FloorToInt(tick-HitBeat.Flight));

        bool FreeRibbon(float x)
        {
            Rect zone=new Rect(x-225,716,450,94);
            if(numberRect.Overlaps(zone)) return false;
            for(int i=0;i<game.Count;i++)
                if(nameplates[i].Overlaps(zone) || balloons[i].Overlaps(zone) ||
                   (spots[i].y>688 && Mathf.Abs(spots[i].x-x)<220+sizes[i]*.51f)) return false;
            return true;
        }

        float RibbonSpace()
        {
            for(int offset=0;offset<=540;offset+=18) {
                if(FreeRibbon(800-offset)) return 800-offset;
                if(offset>0 && FreeRibbon(800+offset)) return 800+offset;
            }
            return 0;
        }

        void BingoContact(float tick)
        {
            if(!HasCard || screenView!=null) return;
            var view=VisibleBingo(tick);
            if(view.LastAt<=0 || view.NewLines==0) return;
            float age=tick-view.LastAt-HitBeat.Flight;
            if(age<0 || age>=30) return;
            if(lastChime!=view.LastAt) {
                lastChime=view.LastAt;
                ribbonX=RibbonSpace();
                if(age<6) Tone(BingoCall,.78f,view.Total==8?1.25f:1);
            }
            // Pick a gap once. Retire the ribbon instead of chasing a moving player.
            if(ribbonX==0 || ShowingHistory || feedback==0) return;
            if(!FreeRibbon(ribbonX)) { ribbonX=0; return; }
            float fade=1-Smooth((age-23)/7);
            float lift=feedback==2?Hop((age+.25f)/7)*15:0;
            float y=(TurnFight?654:742)-lift+35*(1-fade);
            if(feedback==2) {
                for(int i=0;i<18;i++) {
                    float life=Mathf.Clamp01((age-i%3)/(19+i%9));
                    float x=ribbonX+(i%2==0?-1:1)*(147+(i*29%182+64)*life);
                    float py=788-(57+i*37%110)*Hop(life);
                    ui.Box(x,py,8+i%4,18,Colors[i%4],1,fade*(1-life*life),i*35+life*255);
                }
            }
            ui.Box(ribbonX-209,y+6,418,61,Ink,17,fade);
            ui.Box(ribbonX-212,y,418,60,Ink,17,fade);
            ui.Box(ribbonX-208,y+4,410,52,Sun,15,fade);
            string text=view.Total==8?"황금 빙고!   아홉 칸 완성":view.NewLines>1?
                "한 번에 "+view.NewLines+"줄!    빙고 "+view.Total+"줄":"빙고!    우리 팀 "+view.Total+"줄";
            ui.Words(text,ribbonX-200,y,392,57,31,Ink,opacity:fade);
        }

        void BingoMeter(float tick,string status,string mine)
        {
            var view=VisibleBingo(tick);
            float age=tick-view.LastAt-HitBeat.Flight;
            bool recent=view.LastAt>0 && age>=0 && age<36;
            int first=-1,added=0;
            for(int i=0;i<Bingo.Count;i++) {
                bool fresh=recent && view.Recent(i);
                if(fresh) {
                    if(first<0) first=i;
                    added++;
                }
                float x=1501+26*(i%3),y=819+25*(i/3);
                float pop=feedback>0 && fresh?4*Hop(age/7):0;
                ui.Box(x-pop,y-pop,22+2*pop,21+2*pop,StampColor(view,i),3);
                if(view.Has(i)) CheckMark(x+11,y+10,21+pop,Ink);
            }
            int color=Sun;
            if(first>=0 && !ShowingHistory) {
                var stamp=game.Bingo[first];
                if(view.NewLines>0) {
                    float grow=feedback>0?Hop(age/8):0;
                    ui.Box(1100-grow*8,820,383+grow*8,34,Sun,8);
                    color=Ink;
                    status=view.Total==8?"황금 빙고!  아홉 칸 전부 완성":
                        "빙고!   +"+view.NewLines+"줄    /    총 "+view.Total+"줄";
                } else status="빙고 도장    /    "+view.Total+"줄";
                mine=Witness(stamp)+"    ·    "+Bingo.Names[stamp.Kind];
                if(added>1) mine+=" 외 "+(added-1)+"칸";
            } else status=CardStatus(view.Total,status);
            ui.Words(status,1090,818,372,37,21,color,TextAnchor.MiddleRight);
            ui.Words(mine,1087,853,384,38,21,White,TextAnchor.MiddleRight);
        }

        void QuickCard()
        {
            var view=VisibleBingo(Present);
            ui.Box(547,351,476,421,Ink,9,.97f);
            ui.Words(BingoTitle(view.Total),573,359,268,46,27,Sun,TextAnchor.MiddleLeft);
            ui.Words("우리 팀 공동",833,364,155,37,20,Slate,TextAnchor.MiddleRight);
            for(int i=0;i<9;i++) {
                var cell=game.Bingo[i];
                float x=566+(i%3)*147,y=417+(i/3)*94;
                bool marked=view.Has(i);
                ui.Box(x,y,140,86,StampColor(view,i),5);
                ui.Words(Bingo.Names[cell.Kind],x+5,y+5,130,39,22,marked?Ink:White);
                if(marked) {
                    CheckMark(x+20,y+60,23,Ink);
                    ui.Words(cell.From<0?Roster.Beasts[cell.Stage]:NameOf(cell.From),x+34,y+41,99,38,19,Ink);
                } else {
                    int gain=view.Gain(i);
                    bool missed=cell.Kind==Bingo.Drums && game.Stage==2;
                    string label=missed?"마감":ExtraLines[gain];
                    ui.Words(label,x+5,y+42,130,36,19,!missed && gain>0?Sun:Slate);
                }
            }
            ui.Words("가로 · 세로 · 대각선 세 칸이 모이면 한 줄!",562,706,447,45,20,Milk);
        }

        void BingoResults()
        {
            var view=new BingoView(game.Bingo);
            ui.Art(Venue,-1,0,0,1600,900);
            ui.Box(0,0,1600,900,Ink,0,.88f);
            ui.Box(0,0,1600,10,Sun);
            ui.Badge(63,39,245,63,Sun);
            ui.Words("파도랜드   /   결산",62,40,243,58,23,Ink);
            ui.Words(BingoTitle(view.Total),332,21,708,90,54,White,TextAnchor.MiddleLeft,2);
            ui.Words(view.Total==8?"아홉 칸을 다 채웠다!":view.Total==0?"다음 판엔 한 줄 가자!":"노란 칸이 빙고를 완성했어!",
                989,38,532,68,28,Sun,TextAnchor.MiddleRight);
            string help=view.Marked==0?"가로, 세로, 대각선으로 세 칸을 잇자. 한 칸에는 처음 벌어진 일만 남아.":
                "찍힌 칸을 누르거나 숫자 1~9로 그 순간을 다시 봐. 한 칸에는 처음 생긴 일만 남아.";
            ui.Words(help,75,110,1450,50,25,Milk,TextAnchor.MiddleLeft);
            for(int i=0;i<9;i++) {
                var cell=game.Bingo[i];
                float x=65+(i%3)*494,y=182+(i/3)*190;
                bool marked=view.Has(i);
                int rim=StampColor(view,i);
                bool playable=marked && Bingo.Replay(game,i,out _)!=null;
                bool hot=playable && Area("stamp"+i,x,y,479,174);
                if(hot) ui.Box(x-5,y-5,489,184,White,13);
                ui.Box(x+3,y+7,479,174,Ink,12);
                ui.Box(x,y,479,174,rim,12);
                ui.Box(x+5,y+5,469,164,marked?Milk:Ink,11);
                if(marked) {
                    int tint=view.InLine(i)?0xbc252c:0x006b67;
                    ui.Oval(x+61,y+59,68,68,tint,4);
                    ui.Oval(x+61,y+59,56,56,tint,1.7f);
                    CheckMark(x+61,y+59,54,tint);
                    ui.Words(Roster.Rounds[cell.Stage],x+19,y+102,86,43,23,tint);
                } else {
                    ui.Oval(x+61,y+73,68,68,rim,3);
                    ui.Words((i+1).ToString(),x+24,y+37,74,71,29,Slate);
                }
                if(playable) {
                    ui.Box(x+347,y+20,109,39,hot?Chili:Ink,8);
                    ui.Words((i+1)+"   보기  ›",x+350,y+19,104,39,20,hot?White:Sun);
                }
                ui.Words(Bingo.Names[cell.Kind],x+112,y+13,playable?232:339,53,31,marked?Ink:White,TextAnchor.MiddleLeft);
                ui.Words(Bingo.Clues[cell.Kind],x+112,y+63,342,40,22,marked?Indigo:Slate,TextAnchor.MiddleLeft);
                if(marked) {
                    string target=cell.To<0?Roster.Beasts[cell.Stage]:NameOf(cell.To);
                    string amount=cell.Delta==0?"변화 없음":cell.Delta>0?"+"+cell.Delta:cell.Delta.ToString();
                    ui.Box(x+109,y+111,346,42,rim,7);
                    ui.Words(Witness(cell)+"   ›   "+target+"  "+amount,x+117,y+111,330,41,21,Ink);
                } else ui.Words("빈칸",x+112,y+108,329,40,21,Slate,TextAnchor.MiddleLeft);
            }
            if(!Invited) ui.Words("내 최고 기록   "+bestBingo+"줄     /     재경기에서는 새 판을 뽑아.",75,778,1120,70,25,Aqua,TextAnchor.MiddleLeft);
            Button("closeBingo","결산으로    Esc",1211,775,314,80,Sun,26);
            if(Invited) Invitation(true);
        }
    }
}

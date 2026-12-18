using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        void Home()
        {
            ui.Art("Poster",-1,0,0,1600,900);
            ui.Words("복작시장   /   장원전",42,419,355,50,26,Aqua,TextAnchor.MiddleLeft,2);
            MainEntry("solo","연습 경기","01",48,487,367,Sun);
            MainEntry("multi","친구랑 한판","02",38,581,344,White);
            MainEntry("book","선수 수첩","03",28,675,320,White);
            Button("mute",silent?"소리 켜기":"소리 끄기",26,807,145,52,Indigo,20);
            Button("pause","끝내기",180,807,114,52,Indigo,20);
        }
        void MainEntry(string id,string title,string index,float x,float y,float w,int color)
        {
            bool hot=Area(id,x,y,w,77);
            if(hot) {
                x+=9;
                ui.Box(x-5,y-5,w+10,91,Aqua,20);
            }
            ui.Badge(x,y,w,77,hot?Sun:color,20);
            ui.Box(x+11,y+4,68,69,Ink,18);
            ui.Words(index,x+11,y+1,60,73,23,hot?Sun:White);
            ui.Words(title,x+84,y,w-116,74,33,Ink,TextAnchor.MiddleLeft);
            ui.Words("›",x+w-52,y-3,35,70,40,Ink);
        }

        void Title(string tag,string title,string sub)
        {
            ui.Backdrop();
            ui.Box(0,0,1600,8,Aqua);
            ui.Badge(66,52,235,57,Sun);
            ui.Words(tag,76,50,212,58,25,Ink);
            ui.Words(title,74,115,1280,86,56,White,TextAnchor.MiddleLeft,2);
            ui.Words(sub,78,207,1420,48,24,Milk,TextAnchor.MiddleLeft);
        }

        void Draft()
        {
            Title(network?"온라인  /  2~4인":"연습 경기  /  4인","누구의 끈을 묶을까?",
                network?"희망 선수를 고르자. 먼저 온 친구와 겹치면 빈자리로 배정돼.":"한 명은 직접 조작하고 세 명은 자동 출전해. 네 명 모두 추첨 확률은 같아.");
            for(int i=0;i<4;i++) {
                float x=70+i*370;
                bool chosen=i==selected;
                bool hot=Area("hero"+i,x,295,346,416);
                float y=chosen?270:292;
                int c=Colors[i];
                ui.Box(x+5,y+9,346,415,Ink,13);
                ui.Box(x,y,346,415,chosen?Sun:hot?Aqua:Ink,13);
                ui.Box(x+7,y+7,332,401,chosen?Milk:0xdee5f1,13);
                ui.Box(x+8,y+8,330,251,c,13);
                ui.Box(x+11,y+10,325,241,White,12,.19f);
                ui.Box(x+10,y+23,85,41,Ink,10);
                ui.Words("0"+(i+1),x+16,y+20,65,44,21,White);
                if(chosen) {
                    ui.Box(x+220,y+8,119,45,Sun,10);
                    ui.Words("내 선수",x+224,y+8,108,43,22,Ink);
                }
                ui.Oval(x+172,y+257,240,35,Ink,0,.21f);
                ui.Actor(Roster.Art[i],chosen?2:0,x+169,y+269,251,i>1);
                ui.Words(Roster.Names[i],x+20,y+271,306,72,43,Ink);
                ui.Words(Roster.Jobs[i],x+20,y+344,306,45,24,Indigo);
            }
            ui.Words("“"+Roster.Intros[selected]+"”",75,727,908,90,29,White,TextAnchor.MiddleLeft);
            Button("start",network?"대기실로":"출전하기",1060,753,277,86,Sun,34);
            Button("back","뒤로",1350,753,178,86,White,27);
        }

        void Book()
        {
            Title("선수 수첩  /  끈 하나","이 복권, 뒤도 긁어 봤어?",Roster.Story[0]+"   "+Roster.Story[1]);
            ui.Box(72,290,682,435,Colors[book],44);
            ui.Box(89,308,645,400,Milk,39);
            ui.Oval(409,652,410,47,Ink,0,.15f);
            ui.Actor(Roster.Art[book],0,410,672,395);
            ui.Box(99,615,95,61,Ink,12);
            ui.Words((book+1)+" / 4",99,614,95,61,22);
            ui.Words(Roster.Names[book]+"   /   "+Roster.Jobs[book],793,281,745,75,38,Sun,TextAnchor.MiddleLeft);
            ui.Words(Roster.Bios[book],796,365,697,91,25,White,TextAnchor.UpperLeft,0,1,false);
            ui.Words("“"+Roster.Blunders[book]+"”",793,461,730,66,28,Aqua,TextAnchor.MiddleLeft);
            ui.Box(794,552,695,3,Slate);
            ui.Words("특기    /    "+Roster.Tricks[book],797,569,718,58,31,Sun,TextAnchor.MiddleLeft);
            ui.Words("이동 방향·대상·효과는 무작위야. 멈춰도 추첨은 계속돼.",797,637,729,52,23,Milk,TextAnchor.MiddleLeft);
            ui.Words(Roster.Story[2],538,751,688,90,22,White,TextAnchor.MiddleLeft);
            Button("bookPrev","이전 선수",87,766,205,67,White,24);
            Button("bookNext","다음 선수",308,766,205,67,Aqua,24);
            Button("back","돌아가기",1250,766,256,67,Sun,26);
        }

        void Overlay()
        {
            ui.Box(0,0,1600,900,Ink,0,.72f);
            ui.Badge(419,278,762,340,Milk,32);
            bool home=page==Page.Home;
            ui.Words(home?"오늘 장사는 여기까지?":network?"경기는 계속되는 중!":"잠시 쉬어 가자",458,317,684,85,44,Ink);
            ui.Words(home?"실력겜을 종료할까?":network?"나가면 내 자리의 추첨은 자동으로 이어져.":"연습 경기의 시간이 멈췄어.",457,410,681,45,24,Indigo);
            Button("pause",home?"취소":"계속",481,492,198,72,Sun,27);
            Button("mute",silent?"소리 켜기":"소리 끄기",700,492,200,72,White,24);
            Button(home?"quit":"exit",home?"게임 종료":"경기 나가기",920,492,204,72,Chili,24);
        }
    }
}

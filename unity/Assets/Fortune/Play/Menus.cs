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
            MainEntry("solo","연습 경기","01",50,478,368,Sun);
            MainEntry("multi","친구랑 한판","02",40,557,350,White);
            MainEntry("book","수첩과 딱지","03",30,636,332,White);
            MainEntry("shelf","명장면 보관함","F",20,715,314,Milk);
            Button("settings","F1  조작과 설정",25,807,170,52,Indigo,19);
            Button("pause","끝내기",204,807,100,52,Indigo,20);
        }
        void MainEntry(string id,string title,string index,float x,float y,float w,int color)
        {
            const float h=65;
            bool hot=Area(id,x,y,w,h);
            if(hot) {
                x+=9;
                ui.Box(x-5,y-5,w+10,h+13,Aqua,20);
            }
            ui.Badge(x,y,w,h,hot?Sun:color,20);
            ui.Box(x+11,y+4,60,h-8,Ink,18);
            ui.Words(index,x+11,y,53,h-2,22,hot?Sun:White);
            ui.Words(title,x+77,y,w-112,h-2,30,Ink,TextAnchor.MiddleLeft);
            ui.Words("›",x+w-48,y-3,35,h-2,38,Ink);
        }

        void Title(string tag,string title,string sub)
        {
            ui.Backdrop();
            ui.Box(0,0,1600,8,Aqua);
            ui.Badge(66,52,292,57,Sun);
            ui.Words(tag,81,50,262,58,25,Ink);
            ui.Words(title,74,115,1280,86,56,White,TextAnchor.MiddleLeft,2);
            ui.Words(sub,78,207,1420,48,24,Milk,TextAnchor.MiddleLeft);
        }

        void Draft()
        {
            Title("연습 경기  /  4인","누구의 끈을 묶을까?",
                "한 명은 직접 조작하고 세 명은 자동 출전해. 네 명 모두 추첨 확률은 같아.");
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
            ui.Words("“"+Roster.Intros[selected]+"”",75,729,936,60,29,White,TextAnchor.MiddleLeft);
            ui.Words("1~4   선수 선택      /      Enter   출전하기",83,792,926,49,22,Aqua,TextAnchor.MiddleLeft);
            Button("start","출전하기",1060,753,277,86,Sun,34);
            Button("back","뒤로",1350,753,178,86,White,27);
            Button("origin","출전 사연 보기",1261,55,260,62,Milk,24);
            Button("coach",GuideLabel,970,55,272,62,coaching?Aqua:Milk,23);
        }

        float openingAt;
        bool gongStruck;
        const float EnrollAt=1.25f,ConditionAt=2.05f;

        void Opening()
        {
            float time=Clock-openingAt;
            ui.Art("ShoeStall",-1,0,0,1600,900);
            const int charcoal=0x211b1a;
            ui.Balloon(56,89,326,181,264,342);
            ui.Words("세 걸음.\n딱 세 걸음.",77,94,284,165,47,charcoal,lettering:lettering,rotation:3);
            if(time>=.42f) {
                ui.Balloon(407,163,417,211,675,473);
                ui.Words("야, 장원전 나가면\n운동화 네 켤레 준대.",426,167,379,192,44,charcoal,lettering:lettering);
            }
            if(time>=EnrollAt) {
                if(!gongStruck) { gongStruck=true; Tone(3); }
                ui.Balloon(826,38,385,253,1051,402,true);
                ui.Words("저희\n네 명이요!",871,52,295,209,57,charcoal,lettering:lettering,rotation:6);
            }
            if(time>=ConditionAt) {
                ui.Balloon(1237,70,318,163,1292,261);
                ui.Words("이기면.\n호랑이한테.",1257,72,278,149,42,charcoal,lettering:lettering,rotation:-2);
            }
            Button("continue",afterStory==Page.Book?"수첩으로":"선수 선택   ›",1344,805,217,65,Sun,27);
        }

        static readonly string[] Neighbors={"엽전통","둥둥장군","범장원","까랑"};
        static readonly string[] Roles={"수선대 저금통 도깨비","풍물마당의 북","꽃씨름판 아홉 번 우승","처마 끝 방송국 해설자"};
        static readonly string[] Profiles={
            "수선비를 모으던 저금통이 일어나 장원전의 문지기가 됐다. 깡쇠에게 떡메를 물려준 스승이다.",
            "밤마다 혼자 울리다가 스스로 장단을 배운 북이다. 토끼 장단은 이 선수와 꼭 한 번 합주하고 싶어 한다.",
            "산에서 내려오는 길마다 홍시에게 곶감 값을 묻는다. 열 번째 우승 사진에는 모란을 달고 싶어 한다.",
            "장터 지붕에서 모든 경기를 생중계한다. 장단이 몰래 녹음하는 걸 알면서도 한 번 더 또박또박 외쳐 준다."
        };
        static readonly string[] Customs={
            "떨어진 동전은 바로 주워 넣는다. 용돈은 제자 몫까지.",
            "징과 북이 동시에 울리면 연습 때처럼 절부터 한다.",
            "상대가 피워 준 꽃 때문에 사진부터 찍고 싶다.",
            "누가 아군을 때려도 작전이었을 거라고 믿는다."
        };
        static readonly string[] Bonds={
            "엽전통 선생님 앞에서만큼은 실수했다고 말하기 싫다.",
            "까랑의 중계 멘트를 매일 징 박자에 맞춰 따라 한다.",
            "범장원이 곶감 값을 물을 때마다 장부를 꼭 쥔다.",
            "깡쇠가 사고를 치면 한숨부터 쉬고 가장 먼저 날아간다."
        };

        void Book()
        {
            Title(market?"선수 수첩  /  장터 사람들":"선수 수첩  /  끈 하나",
                market?"여기서 아는 얼굴을 만나네!":"이 복권, 뒤도 긁어 봤어?",
                market?"도깨비들이 몰래 승부를 바꾸던 날부터 모든 기술의 결과를 복권에 봉인했다. 가만히 있으면 옆 가게 상인이 대신 긁어 준다.":
                Roster.Story[0]+"   "+Roster.Story[1]);
            ui.Box(72,290,682,435,market?Sun:Colors[book],44);
            ui.Box(89,308,645,400,Milk,39);
            if(!market || book!=3) ui.Oval(409,652,410,47,Ink,0,.15f);
            if(!market) ui.Actor(Roster.Art[book],0,410,672,395,book==3);
            else if(book==3) ui.Art("Broadcast",0,204,299,402,394);
            else if(book==2) ui.Actor("Tiger",3,412,681,415,true);
            else ui.Actor("Rivals",book*2,411,663,376);
            ui.Box(99,615,95,61,Ink,12);
            ui.Words((book+1)+" / 4",99,614,95,61,22);
            string name=market?Neighbors[book]:Roster.Names[book];
            string job=market?Roles[book]:Roster.Jobs[book];
            string reply=!market?Roster.Blunders[book]:book==3?"상대를 끝까지 뛰게 만드는 체력 관리!":Roster.Taunts[book];
            ui.Words(name+"   /   "+job,793,281,745,75,38,Sun,TextAnchor.MiddleLeft);
            ui.Words(market?Profiles[book]:Roster.Bios[book],796,365,697,91,25,White,TextAnchor.UpperLeft,0,1,false);
            ui.Words("“"+reply+"”",793,461,730,66,28,Aqua,TextAnchor.MiddleLeft);
            ui.Box(794,552,695,3,Slate);
            string badge=market?(book==3?"생중계    /    처마 끝 방송석":Roster.Rounds[book]+"    /    "+Roster.Streets[book]):"특기    /    "+Roster.Tricks[book];
            ui.Words(badge,797,569,718,58,31,Sun,TextAnchor.MiddleLeft);
            ui.Words(market?Customs[book]:Bonds[book],797,637,729,52,23,Milk,TextAnchor.MiddleLeft);
            Button("bookPrev","이전 인물",87,766,205,67,White,24);
            Button("bookNext","다음 인물",308,766,205,67,Aqua,24);
            Button("market",market?"우리 선수들":"장터 사람들",535,766,251,67,Sun,24);
            Button("album",AlbumTitle,808,766,339,67,Milk,24);
            Button("shelf","F   명장면 보관함",898,55,303,62,Aqua,24);
            Button("origin","출전 사연 보기",1235,55,260,62,Milk,24);
            Button("back","돌아가기",1250,766,256,67,Sun,26);
        }

        string FeedbackText => feedback==0?"화면 흔들림 끔  ·  섬광 끔":feedback==1?
            "화면 흔들림 50%  ·  섬광 약하게":"화면 흔들림 100%  ·  섬광 기본";

        void Overlay()
        {
            ui.Box(0,0,1600,900,Ink,0,.79f);
            bool home=page==Page.Home;
            if(home && !showGuide) {
                ui.Badge(456,286,688,328,Milk,28);
                ui.Words("오늘 장사는 여기까지?",470,326,653,85,44,Ink);
                ui.Words("실력겜을 종료할까?",470,408,653,45,24,Indigo);
                Button("pause","취소",544,493,227,72,Sun,27);
                Button("quit","게임 종료",802,493,230,72,Chili,26);
                return;
            }
            ui.Box(93,83,1414,745,Ink,25);
            ui.Box(91,75,1414,745,Milk,25);
            ui.Box(97,81,1402,733,Ink,23);
            ui.Badge(157,121,238,58,Sun);
            ui.Words("조작과 설정",155,117,242,61,29,Ink);
            ui.Words(home?"방향은 뽑기, 체력은 다 같이!":network?"온라인 경기는 계속 진행 중이야.":"연습 경기를 잠시 멈췄어.",
                432,112,973,70,34,White,TextAnchor.MiddleLeft);
            ui.Box(152,211,1292,4,Indigo);
            ui.Words("조작",163,230,124,66,32,Aqua,TextAnchor.MiddleLeft);
            GuideRow(311,moveKey,"뽑힌 방향으로 이동");
            GuideRow(382,attackKey,"공격 시도");
            GuideRow(453,dodgeKey,"회피 시도");
            GuideRow(524,dashKey+"  /  "+slamKey,"파고들기  /  내려찍기");
            GuideRow(595,cheerKeys,"웃음 · 사과 · 칭찬 · 억울");
            GuideRow(666,historyHint,"확률, 사고 빙고, 도장과 최근 사건");
            ui.Box(744,251,4,384,Indigo);
            ui.Words("소리와 화면",805,230,346,66,32,Aqua,TextAnchor.MiddleLeft);
            // Default selection stays on the safe way out.
            Button("pause",home?"돌아가기":"경기 계속",799,674,home?618:298,76,Sun,29);
            if(!home) Button("exit",Hosting?ExitLabel:"경기 나가기",1117,674,300,76,Chili,26);
            Button("mute",silent?"M   소리 켜기":"M   모두 끄기",1194,234,228,57,silent?Sun:White,21);
            VolumeRow("music","배경 음악",musicLevel,315);
            VolumeRow("effects","효과음",effectsLevel,390);
            Button("feedback","V     "+FeedbackText,798,482,622,61,Milk,22);
            Button("screen",Screen.fullScreen?"F11    창 모드로":"F11    전체 화면으로",798,562,291,61,Milk,22);
            Button("recent",showHands?"왼쪽 아래   최근 행동":"왼쪽 아래   조작키",1101,562,319,61,showHands?Aqua:Milk,22);
            Button("keyEdit","키 바꾸기",274,234,179,57,Sun,23);
            Button("coach",GuideLabel,472,234,227,57,coaching?Aqua:Milk,22);
        }

        void GuideRow(int y,string key,string action)
        {
            ui.Box(160,y,189,54,Indigo,7);
            ui.Words(key,162,y-1,185,54,24,White);
            ui.Words(action,373,y-1,370,54,24,Milk,TextAnchor.MiddleLeft);
        }

        void VolumeRow(string id,string label,int value,int y)
        {
            ui.Words(label,802,y,137,53,23,White,TextAnchor.MiddleLeft);
            Button(id+"Down","-",949,y,71,55,White,31,value>0);
            for(int i=0;i<10;i++) ui.Box(1034+21*i,y+15,16,26,i<value?(silent?Slate:Aqua):Indigo,2);
            ui.Words((value*10)+"%",1246,y-1,86,57,21,silent?Slate:White);
            Button(id+"Up","+",1346,y,74,55,White,31,value<10);
        }
    }
}

using UnityEngine;
using static Sillyeok.Board;
using C=Sillyeok.NightCatalog;
using H=Sillyeok.NightHabit;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        static readonly string[] HabitLines={
            "퇴근 전에 하나 더.","아까 아팠지?","잘 봐, 이렇게!","치료비 보냈어.",
            "아직 화 안 풀렸어.","내가 붙여 줄게.","아, 범인 찾았다!","네가 책임져!",
            "턱이 또 있었네.","파스는 셀프야.","너도 밟아 봐.","합의금 받으세요.",
            "또 오셨네요?","오늘은 유료예요.","오늘부터 이쪽!","약 던집니다!",
            "평생 책임질게!","피가 안 통해?","여기 몇 호실이죠?","약 왔어요!",
            "한 입만 더.","나 하나만 먹었어!","손님도 드세요.","다 먹었지롱."
        };
        static readonly string[] HabitReplies={
            "너 혼자 해.","사과가 왜 아파?","난 아직 안 배웠어!","나 통장 없어.",
            "그게 첫날 일이야!","여기 테이프 떼 봐.","나도 좀 알려 줘.","내가 뭘 했는데?",
            "거기 평지야.","옷 위에 붙이지 마.","네가 먼저 가.","누가 입금했어?",
            "단골 쿠폰도 줘?","저번엔 공짜였잖아.","인수인계는?","뚜껑 안 닫았어!",
            "보증서에 왜 내 이름이?","이제 손 안 보여.","옆방이잖아!","복용법은요?",
            "접시도 먹겠다.","그게 몇 인분인데?","나도 손님 할래.","내 도시락인데?"
        };
        void CinemaHabit()
        {
            for(int i=0;i<6;i++) {
                float x=58+i*248;
                bool hot=Area("turnFilmArea"+i,x,145,232,173);
                int tone=i<3?0xffa881:Mint;
                int fg=hot || i==district?Ink:Milk;
                ui.Box(x,145,232,173,district==i?tone:hot?Milk:Indigo,9);
                ui.HabitPin(i,x+115,199,92,hot?-5:0);
                ui.Words(H.Impressions[i],x+8,245,215,40,24,fg);
                ui.Words(H.First[i],x+9,283,212,29,17,fg==Milk?tone:Indigo);
                if(i==district) ui.Box(x+108,308,19,19,tone,0,1,45);
            }
            ui.Words("첫 특성",88,334,223,50,23,Sun,Left);
            ui.Words("직업병",347,334,270,50,23,Sun,Left);
            ui.Words("첫인상에 남은 행동을 어떻게 바꿀까?",693,334,829,50,23,Milk,Left);
            for(int i=0;i<4;i++) {
                int item=4*district+i;
                float top=390+107*i;
                bool hot=Area("turnFilmPick"+(TurnSample.HabitStart+item),59,top,1474,94);
                int to=H.Aim(i,district%3==0?-1:district%3==1?2:0,0,4);
                int polarity=H.Sign(i,district<3?-1:1);
                string aim=to<0?"적":to==0?"나":to==2?"같은 동료":"옆 동료";
                ui.Box(58,top,1478,95,hot?Sun:Milk,9);
                ui.Box(75,top+9,232,77,DeptColor[i],8);
                ui.Words(NightWork.Dept[i],94,top+8,195,75,28,Ink);
                ui.Words(H.Names[item],344,top+4,335,85,34,Ink,Left);
                ui.Words(HabitBranches[i],696,top+12,357,69,25,Indigo,Left);
                ui.Words(aim+"   "+(polarity<0?"피해":"회복"),1063,top+5,215,81,26,
                    (to<0)==(polarity<0)?DeepSea:Berry);
                ui.Words("시연   ›",1303,top+7,183,78,24,Ink,Right);
            }
        }

        void HabitResult()
        {
            int who=sample.Employee;
            var k=Trip.Kits[who];
            var a=k.Habit;
            int code=H.Code(who,k),d=H.Department(k,6),factor=H.Multiplier(d,a.Ending);
            var h=sample.HabitHit;
            ui.Box(266,119,1067,115,Ink,10);
            ui.HabitPin(HabitArt(code),339,175,108,-6);
            ui.Words(H.Impressions[HabitArt(code)]+"    /    "+Shorten(NameOf(who),7),420,123,621,44,23,Aqua,Left);
            ui.Words(H.Label(code),420,163,612,63,39,White,Left);
            ui.Badge(986,148,319,57,Sun,9);
            ui.Words(HabitOdds(d,a.Ending),995,148,300,55,22,Ink);
            string first=HabitTarget(a.Target)+"    "+Plus(a.Delta);
            string[] title={"첫인상",HabitShort[H.Department(k,4)],H.Endings[a.Ending]+" 발동"};
            int normal=h.Raw/factor;
            string[] main={first,HabitTarget(HabitAim(who,k))+"    "+Plus(normal),StrikeTarget(h)+"    "+Plus(a.Change)};
            string[] sub={C.Zone[Trip.Zones[a.FirstKey/4]]+" "+a.FirstTurn+"턴",
                "기본 위력 "+Mathf.Abs(normal),"방어·초과 반영 전  "+Plus(h.Raw)};
            for(int i=0;i<3;i++) {
                float x=279+i*353;
                ui.Box(x,255,322,212,Indigo,8);
                ui.Words(title[i],x+19,263,278,55,23,Sun);
                ui.Words(main[i],x+19,322,279,73,34,i==2?ResultInk(h):White);
                ui.Words(sub[i],x+16,406,291,45,20,Milk);
                if(i!=2) ui.Words("›",x+322,296,31,124,37,Ink);
            }
            for(int i=0;i<3;i++) {
                float x=280+351*i;
                ItemIcon(k.Items[i+4],x+40,535,66);
                ui.Words("특성 "+(i+1)+"   /   "+HabitAxes[i],x+93,490,226,41,20,DeepSea,Left);
                ui.Words(C.Label(k.Items[i+4]),x+92,531,234,45,24,Ink,Left);
            }
            Dashes(289,590,1014,Ink);
            ui.Words("팀   "+sample.Team+" → "+game.Team+"        적   "+sample.Enemy+" → "+game.Enemy,
                303,604,500,68,24,Indigo,Left);
            Button("nightHabit","K   특성 조합",830,614,218,51,Sun,22);
            Button("turnCut","F5   주요 장면",1060,614,235,51,Aqua,22);
        }
    }
}

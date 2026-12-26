using System;
using UnityEngine;
using static Sillyeok.Board;
using C=Sillyeok.NightCatalog;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        const TextAnchor Left=TextAnchor.MiddleLeft, Right=TextAnchor.MiddleRight;
        const int Berry=0xc12550, DeepSea=0x095664, StampBlue=0x2943b1;
        internal static readonly int[] Tints={0xff6756,0x7de6fc,0xffbb56,0xfc6095,0xf65c4b,0xc197ff,0xffe457,0x9cebc2,
            0x74e9ab,0xfc94d4,0xffd739,0x65dcf0,0x90edff,0xff716d,0xeaa3ff,0xffad4a};
        static readonly string[] StationNames={"정문","물가","직원 구역","소등 점검","공연","퇴근길"};
        static string No(int number) => number.ToString("00");
        static string Plus(int v) => v>0?"+"+v:v.ToString();
        static string Arrival(int step) => (step/4+1)+"구간 "+(step%4==3?"보스전":"입장");
        static string Shorten(string text,int max=7) => text.Length>max?text.Substring(0,max-1)+"…":text;
        static string RuleName(int rule) => rule==MarketRule.Knot?"꼬인 끈":rule==MarketRule.Clinic?"사탕 두 배":"평소대로";
        void Paper(float x,float y,float w,float h,int color,float slope=12)
        {
            ui.Box(x+2,y+7,w,h,Ink,slope);
            ui.Box(x,y,w,h,Ink,slope);
            ui.Box(x+5,y+5,w-10,h-10,color,Mathf.Max(0,slope-1));
        }
        void Dashes(float x,float y,float width,int color,float alpha=.4f)
        {
            for(float d=0;d<width-8;d+=19) ui.Box(x+d,y,11,2,color,0,alpha);
        }
        void ItemIcon(int code,float cx,float cy,float size,bool dim=false,float angle=0)
        {
            if(code<0) return;
            float alpha=dim?.47f:1;
            int tint=dim?Slate:White;
            if(IsMachineCode(code)) ui.RepairUnit(NightTune.Is(code)?Trip.Machine:code-C.MachineBase,cx,cy,size,angle,alpha);
            else if(NightKick.Is(code)) ui.KickBoot(code-NightKick.Start,cx,cy,size,angle,alpha);
            else if(NightDodge.Is(code)) ui.CourtBall(code-NightDodge.Start,cx,cy,size,angle,alpha);
            else if(NightCharm.Is(code)) CharmPin(code-NightCharm.Start,cx,cy,size,angle,alpha);
            else if(NightFizz.Is(code)) ui.SodaCup(code-NightFizz.Start,cx,cy,size,0,angle,alpha);
            else if(NightRescue.Is(code)) ui.RescueRing(code-NightRescue.Start,cx,cy,size,0,angle,alpha);
            else if(NightBonus.Is(code)) ui.LuckyBag(code-NightBonus.Start,cx,cy,size,0,angle,alpha);
            else if(NightTransfer.Is(code)) ui.Tram(code-NightTransfer.Start+NightTransfer.Eject,cx,cy,size,angle,alpha);
            else if(code<C.SuitBase || NightRecipe.Is(code)) ui.Item(code,cx,cy,size,alpha,angle,tint);
            else if(code<C.MachineBase) {
                int head=(code-C.SuitBase)/2*14+9;
                bool three=(code-C.SuitBase)%2==1;
                ui.Item(head+1,cx-size*.13f,cy+size*.10f,size*.76f,alpha,angle-7,tint);
                ui.Item(head,cx+size*.19f,cy-size*.26f,size*.55f,alpha,angle+7,tint);
                if(three) ui.Item(head+2,cx+size*.24f,cy+size*.24f,size*.59f,alpha,angle+14,tint);
            }
        }
        void Departure()
        {
            int accent=waiverTour?0xffae74:specialShow?Aqua:Sun;
            DepartureArt(accent);

            // Put the two things a group needs to agree on, time and
            // difficulty, on the same ticket as the start buttons.
            Paper(44,38,706,homeExtras?814:727,Milk,14);
            ui.Box(62,53,673,63,Ink,6);
            ui.Prop(ParkProp.GoldenTicket,new Vector2(106,85),69,51,-13);
            string route=waiverTour?"약관 체험":specialShow?"특집 방송":"정규 원정";
            ui.Words("파도랜드   /   "+route,147,53,351,61,25,accent,Left);
            bool guest=waiverTour || specialShow;
            ui.Words(guest?"기록 · 보상 제외":"근무 "+Notes.Shifts+"칸",490,53,220,61,22,guest?Coral:Aqua,Right);
            ui.Words("막차 원정",91,116,382,108,79,Ink,Left);
            ui.Words(waiverTour?"여섯 보스가 약관을 한 장씩 내밀어.":specialShow?"첫길과 보스전, 총 12번의 방송 사고!":
                "여섯 구역을 지나 마지막 보스를 이기면 퇴근!",97,227,605,46,26,Berry,Left);
            ui.Words(waiverTour?"독박 반장을 뽑으면 적도 우리도 반장만 때려.":
                specialShow?"경품 대포는 반반이야. 적한테 77, 아니면 나한테 77.":
                "다 같이 체력 하나. 누굴 때릴지는 운에 맡겨.",97,277,609,48,24,Indigo,Left);
            Dashes(86,337,622,Ink);
            ui.Oval(56,337,32,32,Ink);
            ui.Oval(741,337,32,32,Ink);

            var timing=new ShiftSurvey(ChosenTour,4,shiftLevel);
            ui.Box(85,361,622,122,Ink,10);
            ui.Box(397,376,3,93,Indigo);
            ui.Words("막차 탈출률",116,369,258,38,22,Milk);
            ui.Words(SurveyChance(timing),114,398,259,75,48,accent);
            ui.Words("평균 시간",432,369,249,38,22,Milk);
            ui.Words(SurveyTime(timing.Seconds),426,399,253,73,43,accent);
            ui.Words("4인 1만 판   ·   모든 장치 개방   ·   기본 속도   ·   입력 대기 제외",
                89,486,613,44,20,Indigo);
            Button("nightInvite","친구랑 출발   2~4인",84,550,348,89,Sun,29);
            Button("nightSolo","혼자 원정",442,550,261,89,Aqua,30);
            if(homeExtras) {
                Button("nightPickRoad","일반전 연습",82,748,198,66,White,24);
                Button("nightTrial","보스 연습",292,748,195,66,White,24);
                Button("turnFilm","F2   한 턴 체험",499,748,201,66,White,22);
            }
            Button("homeMore",homeExtras?"접기   −":"연습 · 특집   +",82,657,247,67,Indigo,24);
            Button("nightJournal","근무 수첩",341,657,192,67,White,24);
            Button("nightLeave","뒤로",545,657,155,67,Indigo,24);
            ShiftButton(469,145,233,65);

            if(homeExtras) {
                BoardingTab("shiftRegular","정규 원정",781,222,!guest,Sun);
                BoardingTab("shiftBroadcast","F9   특집 방송",1011,258,specialShow,Aqua);
                BoardingTab("shiftWaiver","Y   약관 체험",1277,266,waiverTour,0xffae74);
            }
            if(!journal.Writable) {
                ui.Box(801,798,741,76,Ink,11);
                ui.Words(SaveWarning(),815,798,709,73,23,Sun);
            } else if(Notes.Stamps.Title>0) {
                ui.Badge(934,821,465,61,Ink);
                ui.Words("폐장조    /    "+NightStamps.Names[Notes.Stamps.Title-1],950,822,433,57,25,Sun);
            }
        }

        string SaveWarning() => journal.State==NightFile.Newer?"더 새 버전의 수첩이 있어. 이번 기록은 저장되지 않아.":
            journal.State==NightFile.Busy?"다른 창이 저장 중이야. 잠시 뒤 다시 열어 줘.":
            "수첩 두 사본을 읽을 수 없어. 기존 파일을 그대로 뒀어.";

        void SaveNotice()
        {
            ui.Box(194,774,1212,76,Ink,12);
            ui.Words(SaveWarning(),211,775,1178,72,25,Sun);
        }
        void NightTop(string sub,string label,int width=762)
        {
            ui.Box(0,0,1600,100,Ink);
            ui.Box(0,0,1600,7,Sun);
            ui.Badge(42,24,224,58,Sun);
            ui.Words(sub,51,24,201,55,24,Ink);
            ui.Words(label,291,16,width,70,36,White,Left);
        }
    }
}

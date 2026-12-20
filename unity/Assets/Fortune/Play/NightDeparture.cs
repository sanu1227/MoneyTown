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
        static readonly int[] Tints={0xff6756,0x7de6fc,0xffbb56,0xfc6095,0xf65c4b,0xc197ff,0xffe457,0x9cebc2,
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
            if(code<C.SuitBase) ui.Item(code,cx,cy,size,alpha,angle,tint);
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
            ui.Art("Daybreak",-1,0,0,1600,900);
            ui.Box(0,0,1600,900,0x502348,0,.16f);
            ui.Box(0,0,1600,10,Sun);
            float spring=feedback==0?0:Mathf.Sin(Clock*3.1f);
            ui.Oval(1164,604,589,73,Ink,0,.23f);
            ui.Art("Coach",-1,820,122+6*spring,694,520,false,1,-2+spring);
            ui.Crew(3,1,1399,807,207,true);
            ui.Crew(1,2,1257,832,217,true);
            ui.Crew(2,5,1064,806,191,false);
            ui.Crew(0,1,876,833,222,false);
            ui.Balloon(774,110,315,102,1002,270,true);
            ui.Words(waiverTour?"여기 사인요!":specialShow?"방송 나가요!":"손님, 표는요?",791,116,282,83,43,Ink,lettering:lettering,rotation:3);
            Paper(54,56,690,788,Milk,25);
            ui.Box(79,78,640,71,Ink,15);
            ui.Words(waiverTour?"약관 체험   /   근무 기록 제외":specialShow?"특집 방송   /   근무 기록 제외":"파도랜드   /   막차 승차권",112,79,450,68,27,Sun,Left);
            ui.Words("근무 "+Notes.Shifts+"칸",493,79,193,68,21,Aqua,Right);
            ui.Words("막차 원정",106,157,575,122,91,Ink,Left);
            ui.Words(waiverTour?"보스 6명   ·   깨알 약관 6장":specialShow?"방송 사고 6종씩   ·   일반전 6회, 보스전 6회":"2~4인 턴제 협동    ·    여섯 구역",112,285,573,52,26,Berry,Left);
            Dashes(101,352,592,Ink);
            ui.Words(waiverTour?"보스마다 약관 한 장에 서명해.":specialShow?"첫 길과 보스전 첫 턴에 방송이 켜져.":"세 길을 뚫고 구역 보스에게 가자.",108,371,577,58,29,Ink,Left);
            ui.Words(waiverTour?"적이 대신 퇴근할 수도, 우릴 해고할 수도 있어.\n한 번 뽑은 약관은 빼고 나머지 중에서 뽑아.":specialShow?"6종을 첫 길에서 한 번씩, 보스전에서 한 번씩!\n특집에서는 수첩에 기록이나 보상이 남지 않아.":"길마다 무리의 습격을 막거나 열쇠를 찾아.\n보스를 이겨 표를 모으면 막차를 잡기 쉬워져.",109,436,565,89,24,Indigo,Left);
            Button("nightInvite","친구랑 출발하기",104,552,331,77,Sun,29);
            Button("nightSolo","혼자 원정",443,552,229,77,Aqua,28);
            Button("nightPickRoad","일반전 연습",103,646,185,69,Indigo,23);
            Button("nightTrial","보스 연습",295,646,183,69,Indigo,23);
            Button("nightJournal","근무 수첩",486,646,183,69,White,23);
            Button("turnFilm","F2    사건 시연   ·   "+TurnSample.Total+"편",104,739,381,69,Sun,22);
            Button("nightLeave","뒤로",500,739,168,69,Indigo,24);
            ShiftButton(789,36,267,60);
            Button("shiftBroadcast",specialShow?"F9   방송 끄기":"F9   특집 방송",1074,36,222,60,specialShow?Sun:Indigo,22);
            Button("shiftWaiver",waiverTour?"Y   약관 끄기":"Y   약관 체험",1310,36,234,60,waiverTour?Sun:Milk,22);
            if(Notes.Stamps.Title>0) {
                ui.Badge(935,822,451,61,Ink);
                ui.Words("폐장조    /    "+NightStamps.Names[Notes.Stamps.Title-1],951,823,417,57,25,Sun);
            }
            if(!journal.Writable) SaveNotice();
        }

        void SaveNotice()
        {
            string text=journal.State==NightFile.Newer?"더 새 버전의 수첩이 있어. 이번 기록은 저장되지 않아.":
                journal.State==NightFile.Busy?"다른 창이 저장 중이야. 잠시 뒤 다시 열어 줘.":
                "수첩 두 사본을 읽을 수 없어. 기존 파일을 그대로 뒀어.";
            ui.Box(194,774,1212,76,Ink,12);
            ui.Words(text,211,775,1178,72,25,Sun);
        }
        void NightTop(string sub,string label)
        {
            ui.Box(0,0,1600,100,Ink);
            ui.Box(0,0,1600,7,Sun);
            ui.Badge(42,24,224,58,Sun);
            ui.Words(sub,51,24,201,55,24,Ink);
            ui.Words(label,291,16,762,70,36,White,Left);
        }

        void RouteLine(NightState n,float x,float y,float width)
        {
            float gap=width/6f;
            ui.Box(x+gap*.5f,y+13,width-gap,6,Slate);
            if(n.Leg>0) ui.Box(x+gap*.5f,y+13,gap*n.Leg,6,Aqua);
            for(int i=0;i<6;i++) {
                float left=x+gap*i,center=left+gap*.5f;
                int state=n.WinnerAt(4*i+3);
                int c=i==n.Leg?Sun:i>n.Leg?Slate:state>0?Aqua:0xff8591;
                ui.Oval(center,y+16,35,35,Ink);
                ui.Oval(center,y+16,28,28,c);
                ui.Words((i+1).ToString(),center-14,y+1,28,28,17,Ink);
                ui.Words(StationNames[i],left,y+33,gap,31,18,c);
            }
        }
    }
}

using System;
using UnityEngine;
using static Sillyeok.Board;
using C=Sillyeok.NightCatalog;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        const int PostCount=12;
        static readonly string[] PostSheets={"LastRide","GoldTicket","AfterShift"};
        static readonly string[] MailSubjects={"첫 택배","등에 붙은 쪽지","유니폼 교환","방송 사고","소파의 주인"};
        static readonly string[] PostLines={
            "첫차까지 세 시간. 보리가 매점 열쇠를 꺼냈다.\n“근데 우리, 방금 마감하지 않았어?”",
            "“내릴 때 깨워 줘.”\n다들 그렇게 말하고 잠들었다.",
            "시후의 야식이 먼저 하선했다.\n“야, 그거 세트야! 음료도 가져가!”",
            "“해나야, 저 관람차 몇 번째야?”\n“잠깐. 우리 어디서 내리지?”",
            "건우는 구름 위에서 소원을 빌었다.\n다시는 발이 땅에서 떨어지지 않게 해 달라고.",
            "“물 한 잔만 더 주실래요?”\n“시후야, 아직 이륙도 안 했어.”",
            "까랑이 표를 다섯 번 찍고 문을 열어 줬다.\n“나도 퇴근 좀 하자.”",
            "택배 뜯는 소리에 다들 달려왔다.\n“우리 중에 이거 시킨 사람?”",
            "“건우야, 등 뒤에도 얼굴이 있네?”\n“알아. 아까부터 이쪽만 보고들 웃더라.”",
            "보리는 호루라기를 한 번 불었다.\n시후는 팝콘을 한 통 팔았다.",
            "폐장 방송이 십 분째 안 나온다.\n스피커에서 코 고는 소리가 난다.",
            "겨우 구한 호랑이 베개는 소파를 다 차지했다.\n이제 다들 옆에 기대서 잔다."
        };
        static int MailGoal(int mail) => mail==4?72:NightBook.Deliveries[mail];
        static string PostName(int id) => id<7?NightBook.Endings[id]:MailSubjects[id-7];
        static string PostHint(int id) => id>=7?"누적 근무 "+MailGoal(id-7)+"칸":
            id==0?"막차 놓침":id==6?"승차권 5장 + 승리":C.Zone[24+id]+" 승리";
        bool PostOpen(int id) => id<7?(Notes.EndingMask&(1<<id))!=0:Notes.Shifts>=MailGoal(id-7);
        int LatestPost() {
            for(int i=PostCount-1;i>=0;i--) if(PostOpen(i)) return i;
            return 0;
        }
        void DrawPost(int id,float x,float y,float w,float h)
        {
            ui.Postcard(PostSheets[id/4],id%4,x,y,w,h);
        }
        void CatalogPosts()
        {
            int id=journalPage,opened=0;
            for(int i=0;i<PostCount;i++) if(PostOpen(i)) opened++;
            bool known=PostOpen(id);
            Paper(50,219,911,631,Milk,12);
            ui.Box(71,240,868,479,Ink);
            if(known) DrawPost(id,77,246,856,467);
            else {
                string place=id>=7?"Backstage":id==0?"Blackout":id==6?"Fireworks":NightGrounds[24+id];
                ui.Art(place,-1,77,246,856,467);
                ui.Box(77,246,856,467,Ink,0,.74f);
                if(id>=7) ui.Art("Broadcast",0,391,290,207,201);
                else ui.Rival(id==0?103:id==6?119:(24+id)*4+3,506,479,312,182);
                ui.Words(PostHint(id),112,503,781,80,36,Sun);
                ui.Words(id>=7?"보스전 한 번에 근무 한 칸. 패배해도 쌓여.":"마지막 전투를 마치면 여기에 한 장씩 남아.",113,595,781,63,23,White);
            }
            ui.Words(known?PostLines[id]:id>=7?"다음 편지를 받으려면 근무 "+(MailGoal(id-7)-Notes.Shifts)+"칸이 더 필요해.":"아직 못 본 퇴근길이야.",
                93,731,822,92,26,known?Ink:DeepSea);

            Paper(983,217,565,632,Indigo,12);
            ui.Words(known?PostName(id):"아직 못 받은 엽서",1027,240,348,60,31,Sun,Left);
            ui.Words(opened+" / "+PostCount,1371,239,136,61,24,Aqua,Right);
            ui.Words((id<7?"퇴근길":"휴게실")+"    /    "+PostHint(id),1028,302,468,43,22,White,Left);
            for(int i=0;i<PostCount;i++) {
                float x=1018+160*(i%3),y=367+93*(i/3);
                bool unlocked=PostOpen(i),hot=Area("nightPost"+i,x,y,149,84);
                ui.Box(x,y,149,84,id==i?Sun:hot?Aqua:Ink);
                if(unlocked) DrawPost(i,x+5,y+5,139,74);
                else {
                    ui.Box(x+5,y+5,139,74,0x293158);
                    ui.Words(i<7?"결말 "+(i+1):MailGoal(i-7)+"칸",x+6,y+5,137,72,21,id==i?Sun:Slate);
                }
            }
            Button("nightPrev","이전",1019,754,151,58,Milk,22);
            ui.Words(No(id+1)+" / 12",1174,754,182,56,24,White);
            Button("nightNext","다음",1354,754,151,58,Sun,22);
        }
    }
}

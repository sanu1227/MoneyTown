using UnityEngine;
using B=Sillyeok.NightBand;
using C=Sillyeok.NightCatalog;
using static Sillyeok.Board;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        bool bandGuide;
        bool BandKey() => Down(KeyCode.F4) && !Input.GetKey(KeyCode.LeftAlt) && !Input.GetKey(KeyCode.RightAlt);
        bool HasBands => OnNight && Trip.Armbands && game.Turn!=null;
        static readonly int[] BandColors={Sun,0xaff979,Aqua,0xffb14b,0xe0abff,0xff8b8a};
        static readonly string[] BandPairs={
            "배달 완료","옆집 배달","빈 배터리","급속 충전","대신 막기","3만 막음",
            "셀프 연장","동반 야근","택배 도착","체력 1","축하합니다","진짜 생일"
        };
        static readonly string[] BandLines={
            "오늘 간식 쏜다!","간식이 날아와!",
            "도시락 왔다!","벽을 뚫고?",
            "충전기 있어?","콘센트는 저쪽!",
            "급속으로 부탁해.","과충전 금지!",
            "이 친구 좀 봐요.","제 뒤에 숨었죠?",
            "이거 다 막아 줘.","셋까지만요.",
            "퇴근해도 되죠?","1 남으셨습니다.",
            "먼저 들어갈게.","같이 남자고.",
            "선물 왔어!","반품 돼요?",
            "몇 명 남았어?","체력이요? 하나.",
            "다들 엎드려!","꽃가루잖아!",
            "오늘 누구 생일?","살아났으니 내 생일!"
        };
        static readonly string[] BandEndings={
            "간식은 들고 뛰지 말랬지. 저쪽에서 던졌는데요?",
            "옆에 있던 당번이 넘어지면서 도시락이 배달됐다.",
            "꺼져 있던 합동기에 불이 들어왔다.",
            "합동기는 다 찼고 이제 콘센트만 뽑으면 된다.",
            "친구를 때렸더니 반장이 다 막아 줬다.",
            "딱 3까지 막아 주는 계약이었다.",
            "반장은 자기 퇴근부터 취소했다.",
            "퇴근 직전의 동료를 반장이 붙잡았다.",
            "포장지에 쓰인 ‘흔들지 마세요’를 너무 늦게 봤다.",
            "폭탄이 터졌다. 남은 체력은 딱 1.",
            "살았어? 응. 근데 머리에서 계속 꽃가루가 나와.",
            "256개 중 진짜 케이크는 딱 하나였다."
        };
        static int BandLine(int level,BandNote b)
        {
            if(level==B.Inferno) return b.Face==B.Cake?11:b.Face>B.Blast?10:b.Before+b.Change==1?9:8;
            if(level==B.Overnight) return b.Unit==b.To?6:7;
            if(level==B.Late) return b.Power==b.Change?4:5;
            if(level==B.Stroll) return b.Before==0?2:3;
            return b.Unit==b.To?0:1;
        }
        string BandSpeech(Outtake c,bool answer)
        {
            var note=Trip.Bands[c.Round/4];
            return BandLines[BandLine(c.Band,note)*2+(answer?1:0)];
        }
        static string BandRate(int level,int face)
        {
            if(level!=B.Inferno) return Shift.Names[level]+"   /   둘째 길";
            if(face==B.Cake) return "케이크   1 / 256";
            return face>B.Blast?"꽃가루   63 / 256":"폭탄   75%";
        }
        static string BandEffectText(int level,BandNote b)
        {
            if(!b.Used) return B.Rules[level];
            if(level==B.Late) return "피해 "+b.Power+" 중 "+b.Change+" 방어";
            if(level==B.Overnight) return "체력 "+b.Before+"에서 1로 버팀";
            if(level==B.Stroll) return "합동기 "+b.Before+" → "+(b.Before+b.Change);
            if(level==B.Inferno && b.Face>B.Blast && b.Face<B.Cake) return "꽃가루만 터졌다!";
            return "팀 체력 "+b.Before+" → "+(b.Before+b.Change);
        }

        void CinemaBands()
        {
            ui.Words("둘째 길의 완장   /   난이도별 한 턴",60,137,740,60,29,Sun,Left);
            ui.Words("보고 싶은 장면을 눌러 봐. 보통에서는 반장이 쉬어.",729,137,814,60,23,Milk,Right);
            for(int i=0;i<6;i++) {
                int level=TurnSample.BandLevel(i*2),color=BandColors[level];
                int face=i==5?B.Cake:0;
                float x=52+i%2*754,y=207+i/2*203;
                ui.Box(x+3,y+6,737,185,Ink,12);
                ui.Box(x,y,737,185,Milk,12);
                ui.Box(x+6,y+6,117,173,color,9);
                ui.Words(Shift.Names[level],x+9,y+10,110,45,24,Ink);
                BandItem(ui,new Vector2(x+64,y+111),86,level,face,1);
                string title=i==5?"꽃가루와 케이크":i==4?"시한폭탄":B.Jobs[level];
                ui.Words(title,x+144,y+9,310,53,31,Ink,Left);
                string line=i==5?"63개는 꽃가루, 하나는 완치.\n폭탄과 같은 모양의 상자야.":
                    i==4?"256개 중 192개가 폭탄.\n최대 체력의 25% 감소. 최소 1.":
                    i==3?"직격으로 쓰러질 적 하나가\n딱 한 번 체력 1로 버텨.":
                    i==2?"다른 적에게 가는 첫 직격을\n피해 3까지 막아.":
                    i==1?"쓰러지면 폐장조 합동기를\n최대 3칸 충전해.":"쓰러지면 온 팀이 간식 시간!\n최대 체력의 20% 회복.";
                ui.Words(line,x+144,y+64,317,100,21,Indigo,Left);
                for(int j=0;j<2;j++) {
                    int id=2*i+j,index=TurnSample.BandStart+id;
                    float a=x+474+126*j;
                    bool hot=Area("turnFilmPick"+index,a,y+10,120,163);
                    ui.Box(a,y+10,119,163,hot?Sun:Ink,7);
                    ui.Portrait(i!=4 || j==1,TurnSample.Performer(index),a+16,y+14,86,j==1);
                    ui.Words(C.Zone[TurnSample.Venue(index)],a+4,y+99,111,30,16,hot?Ink:color);
                    ui.Words(BandPairs[id],a+1,y+125,117,40,20,hot?Ink:White);
                }
            }
        }

        void BandResult()
        {
            var n=Trip; var b=n.Band;
            int level=game.Turn.Level,id=sample.Index-TurnSample.BandStart;
            int tint=BandColors[level];
            ui.Box(259,115,1080,108,Ink,10);
            ui.Words(Shift.Names[level]+"   /   "+C.Zone[n.Zone]+"   ·   둘째 길",290,125,712,42,23,tint,Left);
            ui.Words(B.Outcome(level,b.Face),291,163,745,50,35,White,Left);
            ui.Words(BandRate(level,b.Face),849,128,439,81,27,tint,Right);
            ui.Box(278,241,1042,211,Indigo,13);
            ui.Portrait(true,game.Players[b.By].Hero,308,254,164,false);
            ui.Words(NameOf(b.By),306,402,174,45,21,Milk,border:2);
            ui.Words("→",493,287,79,97,55,Sun);
            ui.Rival(n.UnitArt(b.Unit),688,399,191,152,false);
            ui.Words(StreetTarget(b.Unit),565,394,245,49,22,Milk,border:2);
            ui.Words("→",806,287,79,97,55,Sun);
            BandItem(ui,new Vector2(938,334),104,level,b.Face,1);
            ui.Words(BandEffectText(level,b),989,270,301,71,26,tint);
            string why=level==B.Inferno?"상자 "+b.Face+" / 256":B.Guards(level)?StreetTarget(b.To)+" 보호":
                b.To!=b.Unit?"옆에서 같이 맞음":"반장 퇴장";
            ui.Words(why,988,347,306,57,22,White);
            ui.Words(BandEndings[id],306,457,979,80,27,Ink);
            Dashes(301,543,991,Ink);
            ui.Words("턴 종료    /    팀 체력 "+game.Team+"     ·     적 "+game.Enemy+"     ·     합동기 "+game.Charge,
                308,568,702,83,24,Indigo,Left);
            Button("turnCut","F5   블랙박스",1039,575,256,66,Aqua,23);
        }

        void BandGuide()
        {
            int level=game.Turn.Level;
            int color=BandColors[level];
            var n=Trip;
            ui.NextGroup();
            ui.Box(0,0,1600,900,Ink,0,.96f);
            ui.Box(0,0,1600,8,color);
            ui.Badge(55,37,166,70,color,9);
            ui.Words(Shift.Names[level],58,37,157,66,34,Ink);
            ui.Words("둘째 길 완장",250,23,500,97,50,White,Left);
            ui.Words(Shift.Rules[level],716,41,410,58,28,color,Right);
            Button("turnBands","F4   기본표",1158,39,185,63,Aqua,22);
            Button("turnGuide","닫기",1360,39,181,63,Milk,22);
            ui.Words(B.Orders[level],67,123,1470,57,27,color,Left);
            ui.Words(level==B.Inferno?"폭탄은 최대 체력의 25% 감소. 최소 1은 남아. 꽃가루는 무사 통과, 케이크는 완치!":
                level==0?"소풍·산책은 보너스, 야근·철야는 적 보호, 지옥은 상자 추첨이야.":
                "처음 나온 적 중 하나가 완장을 차. 열쇠 사냥에서는 열쇠를 가진 두 마리 중 하나야.",
                68,180,1464,58,24,White,Left);
            for(int i=0;i<6;i++) {
                var b=level==0?default:n.Bands[i];
                bool current=i==n.Leg && n.OnDuty;
                bool future=i>n.Leg || i==n.Leg && n.Round==0;
                float x=59+749*(i%2),y=252+179*(i/2);
                ui.Box(x,y,728,163,current?color:Milk,12);
                ui.Box(x+7,y+7,133,149,Ink,9);
                if(b.Assigned) {
                    ui.Rival(NightState.StreetArt(4*n.Zones[i]+1,b.Unit),x+74,y+130,121,101,false);
                    BandItem(ui,new Vector2(x+122,y+122),52,level,b.Face,1);
                } else ui.Words(future?"?":"—",x+12,y+4,124,154,55,Slate);
                ui.Words((i+1)+"   "+(future?"다음 구역":C.Zone[n.Zones[i]]),x+167,y+7,355,50,25,Indigo,Left);
                string label=level==0?"보통":future?"대기":b.Used?"발동":current?"근무 중":b.Assigned?"퇴장":"건너뜀";
                ui.Badge(x+550,y+12,152,41,Ink,8);
                ui.Words(label,x+551,y+10,149,42,20,White);
                string title=b.Assigned?C.Stage[NightState.StreetArt(n.Zones[i]*4+1,b.Unit)]+"   /   "+B.Outcome(level,b.Face):level==0?"완장 없이 진행":future?"둘째 길에서 추첨":"첫 길에서 보스로 직행";
                ui.Words(title,x+166,y+57,539,47,26,Ink,Left);
                string result=b.Used?BandEffectText(level,b)+(level==B.Inferno?"    ·    "+b.Face+"번":""):
                    current?B.Rules[level]:b.Assigned?"발동 전에 교대가 끝났어.":"";
                ui.Words(result,x+166,y+103,534,47,21,Indigo,Left);
            }
            ui.Words("한 구역에서 한 번만. 밀려온 지원군은 완장을 물려받지 않아.",62,807,1140,60,23,Milk,Left);
            ui.Words(network?(game.Picking?"선택 "+game.Turn.Seconds+"초 남음":"온라인 진행 중"):"F2   닫기",1208,807,332,60,22,Aqua,Right);
        }
    }
}

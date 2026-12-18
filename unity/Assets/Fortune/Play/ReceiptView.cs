using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        bool receiptOpen;
        int receiptStage,receiptSeat;
        const int PrintRed=0xac2239,PrintGreen=0x006960;
        static readonly string[] DrawLabel={"상대 공격","아군 오발","아군 회복","상대 회복"};
        static readonly int[] DrawInk={0x2e4d99,PrintRed,PrintGreen,0x71358c};

        void ReceiptButtons()
        {
            if(!RoundReceipt.Available(game)) return;
            Button("readSlip","L   운빨 영수증",598,181,222,52,Aqua,22);
            float row=278f/game.Count;
            for(int i=0;i<game.Count;i++) {
                float y=250+i*row+(row-58)*.5f;
                bool hot=Area("slipWho"+(i+1),600,y,238,58,true);
                ui.Words("›",network && room.CanRegroup?810:798,y-3,36,60,36,hot?Sun:Aqua);
                if(hot) ui.Box(619,y+53,201,4,Sun);
            }
        }

        void SelectReceipt(int stage,int seat)
        {
            if(!RoundReceipt.Available(game) || stage<0 || stage>game.Stage || seat< -1 || seat>=game.Count) return;
            if(!receiptOpen) { focus=0; detailsOpen=false; }
            receiptOpen=true;
            receiptStage=stage;
            receiptSeat=seat;
            ClearChoices(options);
        }

        bool ReceiptKeys()
        {
            if(!RoundReceipt.Available(game) || film!=null || menu || albumOpen || bingoOpen || page!=Page.Game) return false;
            if(Down(KeyCode.L)) { Activate(receiptOpen?"closeSlip":"readSlip"); return true; }
            if(!receiptOpen) return false;
            if(Down(KeyCode.RightArrow) || Down(KeyCode.LeftArrow)) {
                int n=game.Stage+1;
                Activate("slipRound"+((receiptStage+(Down(KeyCode.RightArrow)?1:n-1))%n));
                return true;
            }
            if(detailsOpen) return false;
            for(int i=0;i<=game.Count;i++) if(Down((KeyCode)((int)KeyCode.Alpha0+i))) {
                Activate("slipWho"+i);
                return true;
            }
            return false;
        }

        void PrintActions(RoundReceipt slip)
        {
            var odds=ActionOdds.ForTeam(game.Starts[receiptStage].Rule);
            int total=slip.Rolls;
            ui.Words("뽑은 행동",485,235,153,51,25,Ink,TextAnchor.MiddleLeft);
            ui.Words("시작 확률",644,235,127,51,22,Indigo);
            ui.Words("실제 추첨",904,235,141,51,22,Indigo);
            ui.Box(484,292,553,3,Ink);
            for(int i=0;i<4;i++) {
                int faces=i==0?odds.Attack:i==1?odds.Misfire:i==2?odds.Heal:odds.Gift;
                int times=i==0?slip.Attacks:i==1?slip.Misfires:i==2?slip.Saves:slip.Gifts;
                float share=total==0?0:times/(float)total;
                float y=309+i*73;
                int shade=DrawInk[i];
                ui.Box(485,y+13,8,33,shade,1);
                ui.Words(DrawLabel[i],506,y+1,125,54,23,shade,TextAnchor.MiddleLeft);
                ui.Words(faces*10+"%",644,y+1,127,54,26,Indigo);
                ui.Box(785,y+18,130,22,0xd7d1c4);
                if(times>0) ui.Box(785,y+18,130*share,22,shade);
                // Keep a fixed printed mark at the advertised probability.
                float mark=785+130*faces/(float)ActionOdds.Faces;
                ui.Box(mark-3,y+10,6,38,Milk);
                ui.Box(mark-1.5f,y+10,3,38,Ink);
                int ink=times>0?shade:0x716d6b;
                ui.Words(times+"번",926,y-2,110,36,25,ink,TextAnchor.MiddleRight);
                string pct=total==0?"–":(100.0*times/total).ToString("0.#",System.Globalization.CultureInfo.InvariantCulture)+"%";
                ui.Words(pct,925,y+32,111,30,19,ink,TextAnchor.MiddleRight);
            }
            ui.Box(484,609,553,2,Indigo);
            ui.Words(total>0?"검은 선은 시작 확률, 색 막대는 나온 비율이야.":"이번 경기에는 추첨 차례가 없었어.",
                479,618,565,47,21,Indigo);
            ui.Words("총 "+total+"번    /    합동기 "+slip.Duets+"번    /    두 배 "+slip.Doubles+"번",
                474,661,575,54,25,Ink);
        }

        static string Given(int times,int value,bool heal)
        {
            if(times==0) return "–";
            return times+"번  "+(heal?"+":"-")+value;
        }

        void PrintTargets(RoundReceipt slip)
        {
            ui.Words("대상",1097,235,132,51,24,Ink,TextAnchor.MiddleLeft);
            ui.Words("피해",1230,235,128,51,23,PrintRed);
            ui.Words("회복",1370,235,128,51,23,PrintGreen);
            ui.Box(1095,292,405,3,Ink);
            float step=227f/game.Count;
            for(int i=0;i<=game.Count;i++) {
                bool rival=i==game.Count;
                float y=rival?550:313+step*i+(step-52)/2;
                if(rival) ui.Box(1095,543,405,2,Indigo);
                else ui.Box(1095,y+11,7,31,Colors[game.Players[i].Hero]);
                string name=rival?Roster.Beasts[receiptStage]:NameOf(i);
                ui.Words(name,1113,y,116,52,21,Ink,TextAnchor.MiddleLeft);
                ui.Words(Given(slip.Hits[i],slip.Damage[i],false),1230,y,128,52,21,slip.Hits[i]>0?PrintRed:0x716d6b);
                ui.Words(Given(slip.Heals[i],slip.Restored[i],true),1370,y,128,52,21,slip.Heals[i]>0?PrintGreen:0x716d6b);
            }
            ui.Box(1095,609,405,2,Indigo);
            ui.Words("횟수 옆은 실제 체력 변화야.",1091,618,414,47,21,Indigo);
            string note=slip.FullHealth>0?"체력이 가득 차서 +0   "+slip.FullHealth+"번":
                "오발과 회복에는 본인도 포함돼.";
            ui.Words(note,1094,661,408,54,22,Ink);
        }

        string SlipLine(RoundReceipt slip)
        {
            int top=-1;
            for(int i=0;i<game.Count;i++)
                if(slip.Hits[i]>0 && (top<0 || slip.Hits[i]>slip.Hits[top])) top=i;
            if(top>=0) return top==receiptSeat?"내 발등에 "+slip.Hits[top]+"번!":NameOf(top)+"한테 오발 "+slip.Hits[top]+"번!";
            if(slip.Gifts>0) return Roster.Beasts[receiptStage]+" 치료 "+slip.Gifts+"번!";
            if(slip.Rolls==0) return "벌써 끝났다고?";
            return slip.Saves>0?"우리 편 회복 "+slip.Saves+"번!":"전부 상대에게 적중!";
        }

        void ReceiptView()
        {
            var slip=RoundReceipt.Read(game,receiptStage,receiptSeat);
            if(slip==null) { receiptOpen=detailsOpen=false; Results(); return; }
            bool team=receiptSeat<0;
            ui.Art(Venue,-1,0,0,1600,900);
            ui.Box(0,0,1600,900,Ink,0,.86f);
            ui.Badge(64,27,308,75,Sun);
            ui.Words(detailsOpen?"까랑의 모의전":"운빨 영수증",60,24,312,75,detailsOpen?38:41,Ink);
            if(detailsOpen) Button("oddsMore","P   영수증",1279,32,255,65,Aqua,25);
            else Button("closeSlip","Esc   결산으로",1279,32,255,65,Milk,25);
            for(int stage=0;stage<3;stage++) {
                string title=Roster.Rounds[stage]+"   "+Roster.Beasts[stage];
                int x=405+282*stage;
                bool chosen=receiptStage==stage;
                Button("slipRound"+stage,title,x,32,259,65,chosen?Sun:Indigo,25,stage<=game.Stage);
                if(chosen) ui.Box(x+6,101,237,4,Sun);
            }
            if(detailsOpen) {
                OddsDetail(receiptStage,true);
                if(Invited) Invitation(true);
                else ui.Words("← →   경기 변경      /      P   영수증      /      L   결산으로",69,766,1435,61,26,White,TextAnchor.MiddleLeft);
                ui.Words("경기 전에 공개한 예측이야.   실제 횟수는 우리 팀 전체의 기본 행동과 합동기를 셌어.",
                    72,839,1456,48,22,Slate,TextAnchor.MiddleLeft);
                return;
            }
            float w=(1470-17*game.Count)/(float)(game.Count+1);
            for(int j=0;j<=game.Count;j++) {
                int seat=j-1;
                float x=65+j*(w+17);
                bool chosen=seat==receiptSeat;
                int shade=j==0?Aqua:Colors[game.Players[seat].Hero];
                string title=j==0?"우리 팀":(seat==me?"나  /  ":"")+NameOf(seat);
                Button("slipWho"+j,j+"    "+title,x,130,w,59,chosen?Sun:Milk,23);
                ui.Box(x+17,143,8,33,shade,2);
                if(chosen) ui.Box(x+8,194,w-23,5,Sun);
            }

            // Perforated paper with two dashed fold lines.
            ui.Box(71,224,1468,528,Ink);
            ui.Box(65,216,1468,522,Milk);
            for(int i=0;i<46;i++) {
                ui.Oval(80+i*32,215,14,13,Ink);
                ui.Oval(80+i*32,739,14,13,Ink);
            }
            for(int j=0;j<18;j++) {
                ui.Box(446,241+j*27,3,13,Indigo,0,.46f);
                ui.Box(1066,241+j*27,3,13,Indigo,0,.46f);
            }

            int rule=game.Starts[receiptStage].Rule;
            ui.Badge(100,244,311,57,Ink);
            ui.Words(Roster.Rounds[receiptStage]+"   /   "+Roster.Rules[rule],105,243,300,55,24,Sun);
            if(team) ui.Art("Broadcast",0,131,303,243,219);
            else {
                int hero=game.Players[receiptSeat].Hero;
                ui.Oval(252,508,198,23,Indigo,0,.16f);
                ui.Actor(Roster.Art[hero],slip.Misfires>0?3:2,249,514,199);
            }
            ui.Words(team?"우리 팀":NameOf(receiptSeat),88,527,333,64,36,Ink);
            ui.Box(95,597,311,7,team?Aqua:Colors[game.Players[receiptSeat].Hero],2);
            ui.Words(SlipLine(slip),91,611,334,57,26,PrintRed,lettering:lettering,rotation:-3);
            ui.Words(team?"합동기는 한 번씩만 집계":"합동기 도움   "+slip.Assists+"번",86,669,342,44,21,Indigo);
            PrintActions(slip);
            PrintTargets(slip);
            if(Invited) Invitation(true);
            else {
                ui.Words("← →  경기 변경     /     0  우리 팀     /     1~"+game.Count+"  선수 선택",
                    70,773,840,68,26,White,TextAnchor.MiddleLeft);
                Button("oddsMore","P   모의전",947,779,212,57,Sun,22);
            }
            ui.Words("기본 행동과 합동기만 셌어.   도장과 추가타로 바뀐 체력은 결산표에 더해져.",
                72,839,1456,48,22,Slate,TextAnchor.MiddleLeft);
            if(network) ui.Words(room.Seats[me].Ready?"재경기 준비 중":room.Seats[me].Lobby?"대기실 복귀 선택":"친구의 초대는 G로 수락",
                1178,770,350,75,22,Aqua,TextAnchor.MiddleRight);
        }
    }
}

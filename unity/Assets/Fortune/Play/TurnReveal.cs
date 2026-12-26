using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        static int BlackColor(int column) => column==0?0xffce75:column==1?0xf5a6df:0x87f5eb;
        static string BlackTitle(int column) => column==0?"대소동":column==1?"단체 사고":"폐장 특보";
        static string BlackOdds(int column) => column<2?"각 0.06%":"0.009% 이하";
        string TurnRates(TurnState t) => HasMasks && !Signing && !Scheduled?"사건 6%    탈 3%    손님 3%    장치 20%    검은 표 0.5%":HasVisitors && !Signing && !Scheduled?"기본 사건 6%    손님 3%    장치 20%    검은 표 0.5%    U 손님":HasClauses?ClauseRates():HasSignals?BroadcastRates():t.Gold?"희귀 6%    검은 표 0.5%    금박 0.00004%    장치 20%":t.Expanded?"희귀 6%    검은 표 0.5%    장치 20%    보통 73.5%":"대박 2%     쪽박 2%     기묘 2%     장치 20%     보통 74%";

        string BlackCaption(TurnState t)
        {
            switch(t.Stub) {
                case 201: return "법인 카드 한도 초과";
                case 202: return "상대 측에서 감사 인사 왔어.";
                case 203: return "누구든 재채기 금지.";
                case 204: return "영수증은 옆 사람한테.";
                case 205: return NameOf(t.Star)+"만 빼고 다 퇴근했어.";
                case 206: return NameOf(t.Star)+"한테 몰아줘. 내일도 나와야 돼.";
                case 207: return "한 대씩 주고받자고 한 게 누군데?";
                case 208: return "같은 민원이 네 번 접수됐습니다.";
                case 209: return "다 먹은 줄 알았지?";
                case 210: return "누가 저장 안 하고 껐어?";
                case 211: return "10만 분의 1   ·   팀장님이 먼저 집에 갔다!";
                default: return "10만 분의 1   ·   단톡방에서 내보내졌습니다.";
            }
        }

        void TurnNotice(float y)
        {
            if(game.Turn==null) return;
            if(Area("turnGuide",42,y,HasWork?959:1516,38)) ui.Box(37,y-3,HasWork?971:1526,44,Sun,6);
            ui.Box(40,y,1520,37,Ink,9,.97f);
            ui.Box(47,y+2,216,33,Sun,8);
            ui.Words("F2   턴 추첨표",57,y,196,36,19,Ink);
            ui.Words(TurnRates(game.Turn),273,y,HasWork?706:864,36,20,Milk);
            if(HasWork) {
                bool hot=Area("nightWork",1008,y,542,37);
                ui.Box(1009,y+1,539,35,hot?Aqua:Indigo,7);
                ui.Words("F6    "+Shift.Names[game.Turn.Level]+"    /    "+JobStatus(),1015,y,523,36,18,hot?Ink:Aqua);
            } else ui.Words(Shift.Names[game.Turn.Level]+"   ·   "+TurnTable.RideName(game),1131,y,399,36,19,Aqua,Right);
        }

        // The room already knows the outcome. Keep the visible counters,
        // names and seat tags on the same beat as the face of the ticket.
        const int GoldOpen=28, ProgrammeOpen=29;
        static int OpeningTick(Surprise kind) => kind==Surprise.Gold?GoldOpen:
            kind==Surprise.Signal || kind==Surprise.Clause?ProgrammeOpen:0;
        bool WaitingForFace => TurnFight && feedback!=0 && game.Turn.Step==TurnStep.Showing &&
            Present-game.Turn.At<OpeningTick(game.Turn.Kind);

        // Keep the actual stub hidden while spinning. Only the room ever picks it.
        // Keep the large pass and its shadow above this line even at the
        // peak of the opening bounce, including reduced or paused frames.
        const int TicketBottom=337;
        bool TicketPanel => TurnFight && game.Turn.Step==TurnStep.Showing &&
            (game.Turn.Kind==Surprise.Lucky || game.Turn.Kind==Surprise.Unlucky ||
             game.Turn.Kind==Surprise.Odd || game.Turn.Kind==Surprise.Black);

        static int TicketTint(TurnState t) => BlackTicket.Is(t.Stub)?
            BlackColor((t.Stub-BlackTicket.First)/4):DrawColors[(int)t.Kind];

        // Behind the reacting actors. Never shade names, health, order or hands.
        void TicketCurtain(TurnState t,float tick)
        {
            bool black=BlackTicket.Is(t.Stub);
            float age=Mathf.Max(0,tick-t.At);
            float fade=feedback==0?1:1-Smooth((age-TurnTable.Duration(t.Stub)+9)/8f);
            ui.Box(0,0,1600,731,Ink,0,fade*(black?.46f:.32f));
            if(feedback==0) return;
            bool live=feedback==2;
            if(live && age<9) ui.Rays(new Vector2(800,190),age/9,.54f*(1-age/9));
            float show=live?age:17;
            if(show>=(black?55:40) || fade<=0) return;
            ui.TicketBorder(t.Stub,show,TicketTint(t),fade*(live?1:.54f));
#if FESTIVAL_PROBE
            drawnTicket=t.Stub;
            printedAt=show;
#endif
        }

        void RevealStub(TurnState t)
        {
            float age=Mathf.Max(0,Present-t.At);
            if(t.Step==TurnStep.Spinning) { PunchedStub(t,age); return; }
            if(t.Kind==Surprise.Mask) { MaskScene(t,age); return; }
            if(t.Kind==Surprise.Visitor) { VisitorScene(t,age); return; }
            if(t.Kind==Surprise.Clause) { ClauseScene(t,age); return; }
            if(t.Kind==Surprise.Signal) { BroadcastScene(t,age); return; }
            if(t.Kind==Surprise.Gold) { GoldScene(t,age); return; }
            bool ride=t.Kind==Surprise.Ride;
            if(GoldTicket.Applies(t)) {
                ui.Badge(345,106,908,80,Ink);
                ui.Words("금박 유지   /   "+TurnTable.Name(game,t.Gilded),358,110,876,35,22,Sun);
                ui.Words(GoldTicket.Repeat[t.Gilded-GoldTicket.First],362,145,867,35,21,Milk);
                return;
            }
            if(t.Kind==Surprise.Normal) {
                string label=(t.Order[0]<0?Street?"적 무리":"상대":smallName[t.Order[0]])+" 먼저!";
                ui.Badge(637,92,326,58,Sun,14);
                ui.Words(label,660,93,280,52,28,Ink);
                return;
            }
            if(ride) {
                bool good=TurnTable.GoodRide(t.Stub);
                int hue=good?Mint:Coral;
                float y=(Street?132:87)+(feedback==0?0:11*(1-Smooth(age/5f)));
                ui.Badge(395,y,810,98,Ink,20);
                ui.Box(406,y+4,224,86,hue,17);
                ui.Words(TurnTable.RideName(game),418,y+6,194,43,25,Ink);
                ui.Words(t.Stub.ToString("000")+"   ·   10%",420,y+47,193,36,21,Ink);
                ui.Words(TurnTable.Rule(game,t.Stub),638,y+6,522,48,25,White);
                ui.Words(TurnChanges(t,good?"우리 쪽으로!":"상대 쪽으로!"),638,y+50,522,35,20,hue);
                return;
            }
            bool black=BlackTicket.Is(t.Stub);
            float close=feedback==0?0:Smooth((age-TurnTable.Duration(t.Stub)+9)/8f);
            float pop=feedback==0?0:Mathf.Exp(-age*.37f)*Mathf.Cos(age*.82f);
            float top=106+10*pop-14*close;
#if FESTIVAL_PROBE
            CheckThat(top+216<TicketBottom,"ticket bottom");
#endif
            int color=TicketTint(t);
            bool health=t.FoeChange!=0 || t.TeamChange!=0;
            bool both=t.TeamChange!=0 && t.FoeChange!=0;
            float x=health?166:356, width=health?1334:934;
            ui.Box(x+12,top+9,width,207,Ink,31);
            ui.Box(x,top,width,207,color,31);
            ui.Box(x+9,top+7,width-18,193,Ink,29);
            ui.Box(x+25,top+14,216,179,color,26);
            ui.Foil(t.Stub,x-33,top+104,1.08f+.21f*pop,feedback>0?age:0);
            ui.Words(TurnTable.Categories[(int)t.Kind],x+76,top+22,145,69,42,Ink);
            ui.Words(black?BlackTicket.Number(t.Stub):t.Stub.ToString("000")+" / 200",x+76,top+86,142,44,23,Ink);
            ui.Words(BlackTicket.Rate(t.Stub),x+71,top+121,139,62,black?30:35,Ink);
            for(int j=0;j<10;j++) ui.Box(x+253-j*2.6f,top+16+j*17,4,9,Milk,0,.75f);
            float body=health?573:630;
            ui.Words(TurnTable.Name(game,t.Stub),x+261,top+8,body,81,51,color);
            string rule=t.Stub==12?"우리 카드가 모두 "+NameOf(t.Star)+"에게 몰린다":TurnTable.Rule(game,t.Stub);
            ui.Words(rule,x+253,top+85,body,57,29,Milk);
            string hint=black?BlackCaption(t):t.PowerChange!=0?"합동기   "+(game.Charge-t.PowerChange)+"   ›   "+game.Charge:
                t.Stub==11?"위력 1과 8이 나올 확률은 각각 50%":
                t.Stub==1 && Street?"다음 무리에는 적용되지 않아":
                t.Stub==6?"회복 카드의 대상이 적으로 바뀜":
                t.Stub==9?"현재 전투 중인 적만 교환":
                t.Stub==1 || t.Stub==2 || t.Stub==5?"추첨 즉시 적용":"이번 턴에만 적용";
            ui.Words(hint,x+246,top+143,body,42,23,Aqua);
            if(!health) return;
            float right=x+856+(feedback==0?0:24*(1-Smooth((age-2)/7)));
            if(t.TeamChange!=0) ChangeTicket(true,right,top+(both?16:61),game.Team,t.TeamChange,age);
            if(t.FoeChange!=0) ChangeTicket(false,right,top+(both?108:61),game.Enemy,t.FoeChange,age);
        }

        void ChangeTicket(bool team,float x,float y,int current,int delta,float age)
        {
            int color=(delta>0)==team?Mint:Coral;
            ui.Badge(x,y,429,82,Milk,14);
            ui.Box(x+10,y+6,119,66,Ink,12);
            ui.Words(team?"팀 체력":"적 체력",x+16,y+6,105,65,23,Milk);
            ui.Words((current-delta).ToString(),x+134,y+3,88,67,31,Indigo);
            ui.Words("›",x+211,y-2,35,73,45,Ink);
            ui.Box(x+252,y+6,166,66,color,10);
            ui.Words(current.ToString(),x+251,y+4,91,65,39,Ink);
            ui.Words(Plus(delta),x+331,y+6,76,65,23,Ink);
            if(feedback>0) ui.Box(x+15,y+71,396*Smooth((age-3)/13),5,Ink,2);
        }

        string TurnChanges(TurnState t,string fallback)
        {
            string text="";
            if(t.FoeChange!=0) text+="적 체력 "+Plus(t.FoeChange)+"   ";
            if(t.TeamChange!=0) text+="팀 체력 "+Plus(t.TeamChange)+"   ";
            if(t.PowerChange!=0) text+="합동기 "+Plus(t.PowerChange);
            return text==""?fallback:text.TrimEnd();
        }

        static double SpecialShare(bool expanded,bool gold,bool signals,bool clauses,bool visitors,bool masks) =>
            masks?MaskTicket.SpecialRate:visitors?VisitorTicket.SpecialRate:clauses?ClauseTicket.SpecialRate:
            signals?SignalTicket.SpecialRate:gold?GoldTicket.SpecialRate:expanded?BlackTicket.SpecialRate:
            TurnTable.Rare/(double)TurnTable.Tickets;

        // This describes an independent, fixed number of draws. A real
        // game's length depends on its events; never call it a win forecast.
        static string RareChance(int draws,bool expanded=true,bool gold=false,bool signals=false,bool clauses=false,bool visitors=false,bool masks=false)
        {
            double per=SpecialShare(expanded,gold,signals,clauses,visitors,masks);
            double percent=100*(1-System.Math.Pow(1-per,draws));
            return percent>99.9?">99.9%":percent.ToString("0.#",System.Globalization.CultureInfo.InvariantCulture)+"%";
        }

        void GuideHeader()
        {
            var t=game.Turn;
            ui.NextGroup();
            ui.Box(0,0,1600,900,Ink,0,SoloGuide?1:.93f);
            ui.Box(0,0,1600,8,Sun);
            ui.Box(43,13,1516,865,Ink,15,.92f);
            bool brief=guidePage==GuidePage.Summary;
            Button("turnGuide","F2   닫기",1350,brief?32:20,184,brief?68:55,Milk,brief?26:23);
            if(!brief) {
                if(game.Phase==Phase.Result) ui.Words("턴 확률표",72,17,202,61,34,Sun,Left);
                else Button("turnSummary","‹  확률 요약",71,20,187,55,Sun,24);
            }
            int count=1+(t.Expanded?1:0)+(t.Gold?1:0)+(HasSignals?1:0)+(HasClauses?1:0)+(HasBands?1:0)+(HasVisitors?1:0)+(HasMasks?1:0);
            float pitch=brief?Mathf.Min(486,1456f/count):1053f/count;
            float left=brief?83:281,y=brief?740:20,h=brief?82:55;
            void Tab(GuidePage pageId,string id,string text,int accent)
            {
                bool current=pageId==guidePage;
                float w=pitch-9;
                bool hot=(!current || pageId!=GuidePage.Main) && Area(id,left,y,w,h);
                int paper=current?accent:hot?Milk:Indigo;
                ui.Box(left,y,w,h,paper,8);
                ui.Words(text,left+9,y-1,w-18,h-3,brief?26:23,current || hot?Ink:White);
                ui.Box(left+1,y+h-6,w-8,6,accent,2);
                if(current) {
                    float cx=left+w*.5f;
                    ui.Box(cx-6,68,12,12,accent,0,1,45);
                }
                left+=pitch;
            }
            Tab(GuidePage.Main,"turnBase",brief?"기본·장치":"기본표",Sun);
            if(t.Expanded) Tab(GuidePage.Black,"turnBlack","B   검은 표",0xd5b1ff);
            if(t.Gold) Tab(GuidePage.Gold,"turnGold","G   금박",0xffbe51);
            if(HasSignals) Tab(GuidePage.Signal,"turnSignals","F9   방송",Coral);
            if(HasClauses) Tab(GuidePage.Clause,"turnClauses","Y   약관",Aqua);
            if(HasBands) Tab(GuidePage.Band,"turnBands","F4   완장",BandColors[t.Level]);
            if(HasVisitors) Tab(GuidePage.Visitor,"turnVisitors","U   손님",VisitColor);
            if(HasMasks) Tab(GuidePage.Mask,"turnMasks","O   탈",MaskColor);

            if(!brief) GuideClock(false);
        }

        void TurnGuide()
        {
            GuideHeader();
            if(guidePage==GuidePage.Summary) { SummarySheet(); return; }
            if(guidePage==GuidePage.Mask && HasMasks) { MaskTable(false); return; }
            if(guidePage==GuidePage.Visitor && HasVisitors) { VisitorGuide(); return; }
            if(bandGuide && HasBands) { BandGuide(); return; }
            if(clauseGuide && HasClauses) { ClauseGuide(); return; }
            if(signalGuide && HasSignals) { BroadcastGuide(); return; }
            var t=game.Turn;
            bool ended=game.Phase==Phase.Result;
            string hint=goldGuide?"199번 금박 표 4종   ·   각각 1,000만 분의 1":
                blackGuide?"200번 검은 표   ·   아래는 매 턴의 실제 확률":
                HasClauses && Trip.Waiver?(Signing?"첫 턴에 약관 확정   /   Y 약관":"보스 첫 턴을 제외한 확률   /   Y 약관"):
                HasSignals && Trip.Party?(Scheduled?"첫 턴에 특집 확정   /   F9 방송":"특집을 제외한 턴의 확률   /   F9 방송"):
                ended?t.Draws+"장 중 특별한 표가 한 번 이상 나올 확률  "+RareChance(t.Draws,t.Expanded,t.Gold,HasSignals,HasClauses,HasVisitors,HasMasks):
                "매 턴 200장 중 한 장    ·    같은 번호도 또 나와";
            ui.Words(hint,80,86,1166,46,24,Milk,Left);
            if(goldGuide) GoldGallery(false);
            else for(int i=0;i<3;i++) {
                float x=74+488*i;
                int color=blackGuide?BlackColor(i):DrawColors[i+1];
                ui.Box(x,141,470,62,color,10);
                ui.Words(blackGuide?BlackTitle(i):TurnTable.Categories[i+1]+"   2%",x+20,140,229,61,29,Ink,Left);
                ui.Words(blackGuide?BlackOdds(i):"한 장당 0.5%",x+242,144,207,56,22,Ink,Right);
                for(int j=0;j<4;j++) {
                    int k=4*i+j+(blackGuide?BlackTicket.First:1);
                    float y=208+92*j;
                    ui.Box(x,y,470,88,Indigo,6);
                    int copies=0;
                    foreach(int card in t.Rare) if(card==k) copies++;
                    if(copies!=0) {
                        ui.Box(x+2,y+6,6,75,color,3);
                        ui.Box(x+364,y+8,91,31,color,5);
                        ui.Words(copies>1?copies+"장":"뽑음",x+364,y+7,91,31,17,Ink);
                    }
                    ui.Words(blackGuide?BlackTicket.Rate(k):k.ToString("000"),x+4,y+4,74,42,blackGuide?17:20,color);
                    ui.Words(TurnTable.Name(game,k),x+84,y+2,364,42,24,White,Left);
                    ui.Words(TurnTable.Rule(game,k),x+18,y+43,430,39,19,Milk,Left);
                }
            }
            ui.Box(74,588,1447,99,Milk,10);
            ui.Box(79,593,366,89,Aqua,9);
            ui.Words(TurnTable.RideName(game)+"   20%",95,595,333,47,25,Ink);
            ui.Words("구역 장치   ·   각 10%",95,637,333,38,19,Ink);
            ui.Words("013~032    "+TurnTable.RideRule(game,true),469,595,607,41,21,Ink,Left);
            ui.Words("033~052    "+TurnTable.RideRule(game,false),469,637,607,41,21,Ink,Left);
            ui.Box(1084,598,4,75,Indigo,0,.3f);
            ui.Words(HasMasks?"보통 67.4999534%":HasVisitors?"보통 70.4999534%":HasClauses?"보통 73.4999534%":HasSignals?"보통 73.499954%":t.Gold?"보통 73.49996%":t.Expanded?"053~199    보통 73.5%":"053~200    보통 74%",1103,588,393,47,23,Ink);
            ui.Words(HasMasks?"U 손님 3%     O 탈 대타 3%":HasVisitors?"U    손님 난입    3%":"추가 사건 없이 행동",1103,635,393,38,21,Indigo);
            ui.Words("이번 판   "+t.Draws+"턴     /     대박 "+t.Totals[1]+"   쪽박 "+t.Totals[2]+"   기묘 "+t.Totals[3]+"   장치 "+t.Totals[4]+(t.Expanded?"   검은 표 "+t.BlackCount:"")+(t.GoldCount>0?"   금박 "+t.GoldCount:"")+(t.SignalCount>0?"   방송 "+t.SignalCount:"")+(t.ClauseCount>0?"   약관 "+t.ClauseCount:"")+(HasVisitors?"   손님 "+t.VisitorCount:"")+(HasMasks?"   탈 "+t.MaskCount:""),
                79,697,1080,53,24,Sun,Left);
            ui.Words(t.SpecialCount>4?"뽑음 표시와 아래 기록은 최근 네 장":"기본 행동과 합동기에 카드 효과 적용",1160,699,356,49,19,Slate,Right);
            if(t.SpecialCount==0) {
                ui.Words("희귀 사건이 나오면 여기에 최근 네 장이 남아.   장비와 특성은 카드 효과 다음에 발동해.",80,752,1430,77,23,Milk,Left);
            } else for(int i=0;i<4 && t.Rare[i]!=0;i++) {
                float x=76+i*365;
                int card=t.Rare[i];
                ui.Box(x,752,350,83,Indigo,7);
                int where=t.Where[i];
                string label=OnNight?NightCatalog.Zone[Trip.Zones[where/4]]+"  "+(where%4==3?"보스":(where%4+1)+"길"):
                    Roster.Rounds[where];
                ui.Words(label+"  ·  "+t.When[i]+"턴",x+19,752,308,34,18,Slate,Left);
                string face=i==0 && WaitingForFace?"추첨 중":TurnTable.Number(card)+"   "+TurnTable.Name(game,card);
                ui.Words(face,x+19,782,308,47,24,DrawColors[(int)TurnTable.Kind(card)],Left);
            }
        }
    }
}

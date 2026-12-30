using System;
using UnityEngine;
using static Sillyeok.Board;
using C=Sillyeok.NightCatalog;
using H=Sillyeok.NightHighlight;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        void OpenParcels()
        {
            var n=Trip;
            int receiver=n.GiftFor(me);
            var mine=n.Kits[receiver];
            ui.Art(NightVenue(n),-1,0,0,1600,900);
            ui.Box(0,0,1600,900,Ink,0,.61f);
            bool simple=game.Turn!=null && !detailedBattle;
            bool sent=mine.Unwrapped>=0;
            int remaining=Mathf.Max(0,Mathf.CeilToInt(((sent?n.Replay:6*Frame.Rate)-game.Age)/(float)Frame.Rate));
            string next=sent?remaining+"초 뒤 마지막 구역으로":remaining+"초 후 자동 개봉";
            NightTop("다섯 번째 보스","친구 선물 개봉",686);
            ui.Words(next,1012,17,526,67,24,Sun,Right);
            ui.Words(NameOf(receiver)+(sent?"에게 보낸 선물":"에게 줄 선물"),54,120,845,77,37,White,Left,2);
            if(!sent) ui.Words(simple?"세 가지 중 하나    ·    각각 1/3 확률":"각각 1/3    ·    희망 표시는 확률에 영향 없어",
                908,127,629,60,23,Aqua,Right,2);
            for(int i=0;i<3;i++) {
                int code=mine.Gifts[i];
                bool winner=mine.Unwrapped==code,hope=mine.Wish==i+1;
                float x=50+i*506,y=216-(winner?12:0);
                Paper(x,y,483,325,winner?Sun:Milk);
                ui.Badge(x+26,y+25,139,43,hope?Berry:Ink);
                ui.Words(hope?"친구 희망":C.Family[code/14],x+33,y+25,125,41,20,White);
                if(winner) {
                    ui.Badge(x+324,y+23,130,47,Ink);
                    ui.Words("당첨!",x+328,y+24,118,44,23,Aqua);
                }
                float tilt=feedback==0 || sent?0:Mathf.Sin(game.Age*.37f+i)*6;
                bool ribbons=n.Ribbons && !simple;
                ItemIcon(code,x+241,y+(ribbons?86:99),ribbons?135:winner?165:142,sent && !winner,tilt);
                ui.Words(C.Label(code),x+29,y+(ribbons?169:184),425,52,29,Ink);
                if(simple) ui.Words(GiftHint(code),x+23,y+238,437,63,23,Indigo);
                else if(ribbons) {
                    ui.Words(C.Info(code),x+26,y+226,431,45,18,Indigo);
                    GiftRibbon(mine,code,x+25,y+274,433);
                } else ui.Words(C.Info(code),x+27,y+240,429,62,19,Indigo);
            }
            if(!sent) Button("nightOpen","Space    친구 선물 열기",530,576,537,76,Sun,29);
            else ui.Words(mine.Wish!=0 && mine.Gifts[mine.Wish-1]==mine.Unwrapped?"원하던 거 나왔다!":
                NameOf(receiver)+"에게 "+C.Label(mine.Unwrapped)+" 배달 완료!",206,561,1187,86,34,White,border:3);
            float step=1515f/game.Count;
            for(int i=0;i<game.Count;i++) {
                float x=49+i*step;
                var k=n.Kits[i];
                bool got=k.Unwrapped>=0;
                Paper(x,699,step-16,137,i==me?Aqua:Indigo);
                if(got) ItemIcon(k.Unwrapped,x+61,768,80);
                else ui.Words("?",x+19,718,84,99,55,i==me?Ink:Milk);
                ui.Words(Shorten(NameOf(k.Giver),5)+"  ›  "+(i==me?"나":Shorten(NameOf(i),5)),
                    x+116,716,step-157,43,21,i==me?Indigo:White,Left);
                ui.Words(got?C.Label(k.Unwrapped):"아직 포장 중",x+116,764,step-157,54,24,i==me?Ink:Sun,Left);
            }
        }

        static string LastBossResult(bool won) => won?"최종 보스전 승리":"최종 보스전 패배";
        string AdventureBadge() => "모험   ·   "+Shift.Names[game.Turn?.Level??0];

        // Earlier bosses award tickets. Only the final boss decides victory.
        void NightOutcome()
        {
            var n=Trip;
            bool win=game.Won;
            int paper=win?Sun:Coral;
            ui.Box(0,0,1600,106,Ink);
            ui.Box(0,0,1600,7,paper);
            ui.Badge(42,10,238,48,paper);
            ui.Words(AdventureBadge(),48,9,219,48,25,Ink);
#if FESTIVAL_PROBE
            nightEndLevel=ui.LastDropText;
#endif
            ui.Words(LastBossResult(win),300,7,253,55,32,White,Left);
#if FESTIVAL_PROBE
            nightOutcomeTitle=ui.LastDropText;
#endif
            string left=win?"팀 체력 "+game.Team:"보스 체력 "+game.Enemy;
            ui.Words(left+" 남음",555,8,194,54,22,win?Aqua:Coral,Right);
#if FESTIVAL_PROBE
            nightRemaining=ui.LastDropText;
#endif
            ui.Words(FinalBossLine(),42,60,708,41,22,Milk,Left);
#if FESTIVAL_PROBE
            nightLastHit=ui.LastDropText;
#endif
            if(n.Scored && nightPaid==n.Settled && HasNewRecords) ResultFindings();
            ui.Words("전체   "+n.Played+"전 "+C.Bits(n.Victories)+"승     ·     승차권 "+n.Tickets+"장",
                1100,20,439,66,24,Milk,Right);
#if FESTIVAL_PROBE
            nightTotal=ui.LastDropText;
#endif
        }

        bool EndPhoto(int end,bool escaped)
        {
            var s=game;
            var n=Trip;
            bool hot=!n.IsRehearsal && Area("nightPhoto",73,163,556,316);
            ui.Box(74,164,555,311,hot?Berry:Ink);
            if(nightPhoto || n.IsRehearsal) {
                if(n.IsStreetTrial) RoadPreview(n.Enemy,80,170,543,299,n.Goal);
                else {
                    ui.Art(NightVenue(n),-1,80,170,543,299);
                    ui.Rival(n.Enemy,356,399,367,222,false,1,escaped?-9:4);
                }
                for(int i=0;i<s.Count;i++) {
                    float step=506f/s.Count,x=98+step*(i+.5f);
                    float side=Math.Min(step*1.33f,208);
                    ui.Portrait(escaped,s.Players[i].Hero,x-side*.5f,481-side,side,i>=s.Count*.5f);
                }
            } else DrawPost(end,80,170,543,299);
            return hot;
        }

        void NightResult()
        {
#if FESTIVAL_PROBE
            resultToolCount=0;
#endif
            var s=game;
            var n=Trip;
            bool escaped=s.Won;
            int end=!escaped?0:n.Tickets==5?6:1+n.Zone%5;
            if(ShortResult && !(ShowPeaks && (uint)peakSeat<s.Count)) { ResultTicket(end,null); return; }
            if(n.IsStreetTrial) DrawRoad();
            else ui.Art(escaped?NightVenue(n):"Blackout",-1,0,0,1600,900);
            ui.Box(0,0,1600,900,Ink,0,.41f);
            if(ShowPeaks && (uint)peakSeat<s.Count) { PeakPair(); return; }
            // Match the quick game's first keyboard action. Findings and
            // optional breakdowns must not intercept Enter on arrival.
            NightEndButtons();
            if(!n.IsRehearsal) NightOutcome();
            else {
                if(n.IsStreetTrial) NightTop(PracticeName(n),C.Zone[n.Zone]+"   /   "+(escaped?n.Parade!=0?"행진 성공!":n.Booth!=0?"부스 통과!":n.Detour!=0?"샛길 통과!":"세 길 통과!":"체력 소진"));
                else NightTop("보스 연습",C.Stage[n.Enemy]+"   /   "+(escaped?"승리":"패배"));
                ui.Words(n.IsStreetTrial && !n.SingleStreet?"통과   "+n.Wins+" / 3   ·   연습은 기록에 남지 않습니다.":"연습은 기록에 남지 않습니다.",
                    839,14,690,70,24,Milk,Right);
            }
            Paper(51,142,602,587,Milk);
            bool hot=EndPhoto(end,escaped);
            if(n.IsStreetTrial) {
                for(int i=0;i<3;i++) {
                    int result=n.WinnerAt(n.Leg*4+i);
                    ui.Words((i+1)+"    "+C.StreetNames[(int)n.GoalAt(n.Leg,i)],103,482+68*i,285,62,26,Ink,Left);
                    ui.Words(n.SingleStreet && i<n.Round?"준비 완료":n.SingleStreet && i>n.Round?"연습 제외":result==1?"통과":result==0?"실패":"미도전",387,482+68*i,220,62,25,
                        result==1?DeepSea:result==0?Berry:Indigo,Right);
                }
            } else if(n.IsRehearsal) TrialFinish();
            else {
                if(!nightPhoto) {
                    ui.Badge(70,125,255,54,Ink,9);
                    ui.Words(NightBook.Endings[end],78,123,234,54,24,Milk);
#if FESTIVAL_PROBE
                    endCaption=ui.LastDropText;
#endif
                } else if(Notes.Stamps.Title>0) {
                    ui.Badge(87,176,238,47,Ink,7);
                    ui.Words(NightStamps.Names[Notes.Stamps.Title-1],94,178,224,42,21,Sun);
                }
                ui.Badge(467,421,151,43,hot?Sun:Ink,6);
                ui.Words(nightPhoto?"결말 보기":"단체사진 보기",470,420,144,42,18,hot?Ink:Milk);
                ui.Words(nightPhoto?C.Zone[n.Zone]+"   /   "+C.Stage[n.Enemy]:PostLines[end],84,481,536,70,22,Ink);
                Dashes(88,555,536,Ink);
                string worked=n.Waiver?"보스 규칙 "+C.Bits(n.Signed)+"개 적용":n.Party?"방송 사고 "+s.Turn.SignalCount+"회":nightPaid<n.Settled?"저장 확인 중":"누적 보스전 "+Notes.Shifts+"회   ·   최종 승리 "+Notes.Escaped+"회";
                ui.Words(worked,93,569,515,58,26,DeepSea);
                string news=n.Waiver || n.Party?"특수 규칙은 기록과 보상에서 제외됩니다.":nightPiece>=0?"새 장치  "+C.Machine[nightPiece]+"  ·  엽서 도착":
                    Notes.Shifts>=72?"금테 획득 완료":
                    "다음 엽서까지 보스전 "+(Notes.NextGoal-Notes.Shifts)+"회";
                bool earned=n.Scored && nightUnlock>=0;
                ui.Words(news,93,621,514,earned?44:70,23,Berry);
                if(earned) ui.Words("명찰 획득!   "+C.Badge[nightUnlock],93,662,514,41,21,DeepSea);
            }

            Paper(685,142,861,587,Indigo);
            if(n.IsRehearsal) ui.Words((n.IsStreetTrial?n.Parade!=0?"퍼레이드 기록    /    ":n.Booth!=0?"부스 기록    /    ":n.Detour!=0?"샛길 기록    /    ":"구역 기록    /    ":"보스전 기록    /    ")+C.Zone[n.Zone],731,172,753,66,31,Aqua,Left);
            ui.Words(ShowPeaks?"개인 기록":"팀 기록",723,257,185,62,26,Sun,Left);
            if(n.Carries) ResultLink("nightCarry","F10","인계품 "+n.OpenedCases+"/5",909,260,168,54,inset:true);
            for(int j=0;j<H.Columns;j++) {
                int col=PeakOrder[j];
                ui.Words(ScoreLabel(col),1086+j*105,263,103,52,21,H.Helps(col)?Aqua:Coral);
            }
            Dashes(722,328,786,Slate);
            float row=355f/s.Count,height=Mathf.Min(144,row-5);
            // Use the spare height for the crew, keeping all four score columns aligned.
            float air=(height-83)*.22f;
            for(int i=0;i<s.Count;i++) {
                float mid=340+(i+.5f)*row,top=mid-height*.5f;
                var p=s.Players[i];
                var k=n.Kits[i];
                bool peek=ShowPeaks && Area("nightPeak"+i,711,top-1,806,height+2);
                if(ShowPeaks) {
                    ui.Box(711,top,804,height,peek?Sun:Ink,8,peek?1:.59f);
                    ui.Box(713,top+7,40,height-14,peek?Ink:i==me?Sun:Slate,6);
                    ui.Words((i+1).ToString(),712,top,42,height,26,peek?White:Ink);
                }
                ItemIcon(k.Items[1],ShowPeaks?792:761,mid,60+air,false,-7);
                float start=ShowPeaks?833:802;
                var vote=network?room.Seats[i]:null;
                string choice=EndChoice(vote);
                float nameY=mid-36-air;
                string name=(i==me?"나 · ":"")+NameOf(i)+(ShowPeaks && choice==null?"   ›":"");
                ui.Words(name,start,nameY,(choice==null?1076:1001)-start,40,24+(int)(air*.24f),
                    peek?Ink:i==me?Sun:White,Left);
#if FESTIVAL_PROBE
                scoreNames[i]=ui.LastDropText;
#endif
                if(choice!=null) EndBadge(vote,choice,1009,nameY+1,peek);
                string detail=k.Form>=0?C.Form[k.Form]:C.Label(k.Items[1]);
                var bill=ReceiptFor(i);
                if(bill.Seen) detail+="    2+1 "+NightBonus.Result(bill.Id,bill.Result);
                else if(k.Suit>=0) detail+="   "+C.Suit[k.Suit]+" "+k.Pieces;
                else if(k.MixCount>0) detail+="   "+NightMix.Label(NightMix.Code(k))+" ×"+k.MixCount;
                ui.Words(detail,start,mid+3+air*.44f,1080-start,32,18+(int)(air*.25f),peek?Indigo:Slate,Left);
                for(int j=0;j<H.Columns;j++) {
                    int col=PeakOrder[j];
                    int value=p.Stat(col);
                    ui.Words(value.ToString(),1086+j*105,mid-28,103,55,28+(int)(air*.6f),peek?Ink:value==0?Slate:Milk);
#if FESTIVAL_PROBE
                    scores[i,j]=ui.LastDropText;
#endif
                }
            }
            ShiftFooter(false);
            if(!n.IsRehearsal) RouteLine(714,164,799);
        }

        void ShiftFooter(bool buttons=true)
        {
            var s=game;
            if(s.Turn!=null) {
                var t=s.Turn;
                float width=t.CutCount>0?970:1205;
                ui.Box(55,727,1490,53,Ink,8);
                if(!(ShowPeaks && (uint)peakSeat<s.Count))
                    Button("viewResult","/   간단히",68,729,158,49,Indigo,22);
                ui.Words("총 "+t.Draws+"턴      돌발 사건 "+t.SpecialCount+"회      구역 장치 "+t.Totals[4]+"회",
                    252,731,width-214,44,21,Milk,Left);
                ResultLink("turnGuide","F2","사건 도감",t.CutCount>0?1046:1282,729,242,49,from:238);
                if(t.CutCount>0) ResultLink("turnCut","F5","주요 장면",1299,729,231,49);
            }
            if(buttons) NightEndButtons();
            if(!journal.Writable) SaveNotice();
        }

        void NightEndButtons()
        {
            if(network) ResultVote(true);
            else Button("again",Trip.IsRehearsal?"다시 연습":"다시 플레이",908,783,340,71,Sun,27);
            string badge=ShowPeaks && peakSeat>=0?Shorten(NameOf(peakSeat),4)+" 장비":"장비";
            Button("nightSheet","Tab   "+badge,51,783,242,71,Milk,24);
            if(!network) {
                if(Trip.IsRehearsal) Button("nightReturn",Trip.IsStreetTrial?"구역 선택":"모험 메뉴",311,783,240,71,Aqua,24);
                else Button("nightReadBook","모험 기록",311,783,240,71,Aqua,24);
                Button("redraft","캐릭터 변경",605,783,289,71,Milk,24);
            }
            Button("exit",network?ExitLabel:"메인 메뉴",1262,783,285,71,White,24);
        }
    }
}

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
            NightTop("다섯 번째 보스","친구 선물 개봉");
            int remaining=Mathf.CeilToInt((6*Frame.Rate-game.Age)/(float)Frame.Rate);
            ui.Words(remaining>0?remaining+"초 후 자동 개봉":"잠시 후 마지막 구간으로!",1012,17,526,67,24,Sun,Right);
            ui.Words(NameOf(receiver)+"에게 줄 선물",54,120,963,77,37,White,Left,2);
            ui.Words("각각 1/3    ·    희망 표시는 확률에 영향 없어",908,127,629,60,23,Aqua,Right,2);
            for(int i=0;i<3;i++) {
                int code=mine.Gifts[i];
                bool winner=mine.Unwrapped==code,hope=mine.Wish==i+1;
                float x=50+i*506,y=216-(winner?12:0);
                bool rolled=mine.Unwrapped>=0;
                Paper(x,y,483,325,winner?Sun:Milk);
                ui.Badge(x+26,y+25,139,43,hope?Berry:Ink);
                ui.Words(hope?"친구 희망":C.Family[code/14],x+33,y+25,125,41,20,White);
                if(winner) {
                    ui.Badge(x+324,y+23,130,47,Ink);
                    ui.Words("당첨!",x+328,y+24,118,44,23,Aqua);
                }
                float tilt=feedback==0 || rolled?0:Mathf.Sin(game.Age*.37f+i)*6;
                ItemIcon(code,x+241,y+(n.Ribbons?86:99),n.Ribbons?135:winner?165:142,rolled && !winner,tilt);
                ui.Words(C.Label(code),x+29,y+(n.Ribbons?169:184),425,52,29,Ink);
                if(n.Ribbons) {
                    ui.Words(C.Info(code),x+26,y+226,431,45,18,Indigo);
                    GiftRibbon(mine,code,x+25,y+274,433);
                } else ui.Words(C.Info(code),x+27,y+240,429,62,19,Indigo);
            }
            if(mine.Unwrapped<0) Button("nightOpen","Space    친구 선물 열기",530,576,537,76,Sun,29);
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

        void NightResult()
        {
            var s=game;
            var n=Trip;
            bool escaped=s.Won;
            int end=!escaped?0:n.Tickets==5?6:1+n.Zone%5;
            if(n.IsStreetTrial) DrawRoad();
            else ui.Art(escaped?NightVenue(n):"Blackout",-1,0,0,1600,900);
            ui.Box(0,0,1600,900,Ink,0,.41f);
            if(ShowPeaks && (uint)peakSeat<s.Count) { PeakPair(); return; }
            bool found=n.Scored && nightPaid==n.Settled && HasNewRecords;
            if(n.IsStreetTrial) NightTop(PracticeName(n),C.Zone[n.Zone]+"   /   "+(escaped?n.Parade!=0?"행진 성공!":n.Booth!=0?"부스 통과!":n.Detour!=0?"샛길 통과!":"세 길 통과!":"체력 소진"));
            else if(n.IsRehearsal) NightTop("보스 연습",C.Stage[n.Enemy]+"   /   "+(escaped?"승리":"패배"));
            else NightTop(escaped?"막차 탑승 성공":"막차 놓침",NightBook.Endings[end],found?455:762);
            if(found) ResultFindings();
            ui.Words(n.IsStreetTrial?n.SingleStreet?n.Mission+" 한 경기   ·   근무 기록 제외":"통과   "+n.Wins+" / 3   ·   근무 기록 제외":n.IsRehearsal?"보스전 한 경기   ·   근무 기록 제외":
                n.Played+"전    "+C.Bits(n.Victories)+"승    /    승차권 "+n.Tickets+"장",
                found?1100:839,14,found?429:690,70,24,Milk,Right);
            Paper(51,142,602,587,Milk);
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
            if(n.IsStreetTrial) {
                for(int i=0;i<3;i++) {
                    int result=n.WinnerAt(n.Leg*4+i);
                    ui.Words((i+1)+"    "+C.StreetNames[(int)n.GoalAt(n.Leg,i)],103,482+68*i,285,62,26,Ink,Left);
                    ui.Words(n.SingleStreet && i<n.Round?"준비 완료":n.SingleStreet && i>n.Round?"연습 제외":result==1?"통과":result==0?"실패":"미도전",387,482+68*i,220,62,25,
                        result==1?DeepSea:result==0?Berry:Indigo,Right);
                }
            } else if(n.IsRehearsal) TrialFinish();
            else {
                if(nightPhoto && Notes.Stamps.Title>0) {
                    ui.Badge(87,176,238,47,Ink,7);
                    ui.Words(NightStamps.Names[Notes.Stamps.Title-1],94,178,224,42,21,Sun);
                }
                ui.Badge(467,421,151,43,hot?Sun:Ink,6);
                ui.Words(nightPhoto?"결말 보기":"단체사진 보기",470,420,144,42,18,hot?Ink:Milk);
                ui.Words(nightPhoto?C.Zone[n.Zone]+"   /   "+C.Stage[n.Enemy]:PostLines[end],84,481,536,70,22,Ink);
                Dashes(88,555,536,Ink);
                string worked=n.Waiver?"약관 체험   /   보스 "+C.Bits(n.Signed)+"명 서명":n.Party?"특집 방송   /   "+s.Turn.SignalCount+"건 송출":nightPaid<n.Settled?"저장 확인 중":"근무 "+Notes.Shifts+"칸  /  누적 퇴근 "+Notes.Escaped+"회";
                ui.Words(worked,93,569,515,58,26,DeepSea);
                string news=n.Waiver?"약관 체험은 수첩과 보상에서 제외돼.":n.Party?"특집은 수첩과 보상에서 제외돼.":nightPiece>=0?"새 장치  "+C.Machine[nightPiece]+"  ·  엽서 도착":
                    Notes.Shifts>=72?"금테 직원증 사용 중":
                    "다음 엽서까지 "+(Notes.NextGoal-Notes.Shifts)+"칸";
                bool earned=n.Scored && nightUnlock>=0;
                ui.Words(news,93,621,514,earned?44:70,23,Berry);
                if(earned) ui.Words("명찰 획득!   "+C.Badge[nightUnlock],93,662,514,41,21,DeepSea);
            }

            Paper(685,142,861,587,Indigo);
            if(n.IsRehearsal) ui.Words((n.IsStreetTrial?n.Parade!=0?"퍼레이드 기록    /    ":n.Booth!=0?"부스 기록    /    ":n.Detour!=0?"샛길 기록    /    ":"일반전 기록    /    ":"보스전 기록    /    ")+C.Zone[n.Zone],731,172,753,66,31,Aqua,Left);
            ui.Words(ShowPeaks?"직원별 명장면":"오늘의 폐장조",723,257,185,62,26,Sun,Left);
            if(n.Carries) Button("nightCarry","F10  인계품 "+n.OpenedCases+"/5",907,264,169,48,Milk,19);
            for(int j=0;j<H.Columns;j++) {
                int col=PeakOrder[j];
                ui.Words(PeakLabels[col],1086+j*105,263,103,52,21,H.Helps(col)?Aqua:Coral);
            }
            Dashes(722,328,786,Slate);
            float row=Math.Min(140,355f/s.Count);
            for(int i=0;i<s.Count;i++) {
                float y=348+i*row+(row-88)*.5f;
                var p=s.Players[i];
                var k=n.Kits[i];
                bool peek=ShowPeaks && Area("nightPeak"+i,711,y-7,806,86);
                if(ShowPeaks) {
                    ui.Box(711,y-6,804,83,peek?Sun:Ink,8,peek?1:.59f);
                    ui.Box(713,y+1,40,68,peek?Ink:i==me?Sun:Slate,6);
                    ui.Words((i+1).ToString(),712,y+1,42,65,24,peek?White:Ink);
                }
                ItemIcon(k.Items[1],ShowPeaks?792:761,y+35,60,false,-7);
                float start=ShowPeaks?833:802;
                var vote=network?room.Seats[i]:null;
                string choice=EndChoice(vote);
                ui.Words((i==me?"나 · ":"")+NameOf(i)+(ShowPeaks?"   ›":""),start,y-1,
                    (choice==null?1076:1001)-start,40,24,peek?Ink:i==me?Sun:White,Left);
                if(choice!=null) EndBadge(vote,choice,1009,y,peek);
                string detail=k.Form>=0?C.Form[k.Form]:C.Label(k.Items[1]);
                var bill=ReceiptFor(i);
                if(bill.Seen) detail+="    2+1 "+NightBonus.Result(bill.Id,bill.Result);
                else if(k.Suit>=0) detail+="   "+C.Suit[k.Suit]+" "+k.Pieces;
                else if(k.MixCount>0) detail+="   "+NightMix.Label(NightMix.Code(k))+" ×"+k.MixCount;
                ui.Words(detail,start,y+38,1080-start,31,18,peek?Indigo:Slate,Left);
                for(int j=0;j<H.Columns;j++) {
                    int col=PeakOrder[j];
                    ui.Words(p.Stat(col).ToString(),1086+j*105,y+6,103,55,28,peek?Ink:H.Helps(col)?Aqua:Coral);
                }
            }
            ShiftFooter();
            if(!n.IsRehearsal) RouteLine(714,164,799);
        }

        void ShiftFooter()
        {
            var s=game;
            if(s.Turn!=null) {
                var t=s.Turn;
                bool hit=Area("turnGuide",80,730,t.CutCount>0?1214:1440,46);
                ui.Box(80,731,1440,43,hit?Sun:Ink,8);
                ui.Words("총 "+t.Draws+"턴      돌발 사건 "+t.SpecialCount+"회      구역 장치 "+t.Totals[4]+"회",
                    109,732,952,41,21,hit?Ink:White,Left);
                ui.Words("F2   사건 상세",1072,732,t.CutCount>0?203:411,41,21,hit?Ink:Sun,Right);
                if(t.CutCount>0) Button("turnCut","F5   블랙박스",1300,729,220,44,Aqua,20);
            }
            NightEndButtons();
            if(!journal.Writable) SaveNotice();
        }

        void NightEndButtons()
        {
            string badge=ShowPeaks && peakSeat>=0?Shorten(NameOf(peakSeat),4)+" 직원증":"직원증";
            Button("nightSheet","Tab   "+badge,51,783,242,71,Milk,24);
            if(network) {
                var mine=room.Seats[me];
                int back=0,ready=0,online=0;
                foreach(var person in room.Seats) if(person.Online) {
                    online++;
                    if(person.Lobby) back++;
                    if(person.Ready) ready++;
                }
                if(room.CanRegroup) Button("regroup",(mine.Lobby?"대기실 취소":"대기실")+"   "+back+"/"+online,596,783,302,71,Aqua,23);
                Button("again",(mine.Ready?"재경기 취소":"한 번 더")+"   "+ready+"/"+online,920,783,320,71,Sun,25,online>1 || mine.Ready);
                string hint=room.ReturnSeconds>0?"친구 복귀 대기  "+room.ReturnSeconds+"초":
                    online<2?"대기실에서 친구 초대":ready>0 && back>0?"한쪽으로 모여 줘!":"모두 고르면 이동";
                ui.Words(hint,306,791,270,56,20,room.ReturnSeconds>0?Sun:White,border:2);
            } else {
                if(Trip.IsRehearsal) Button("nightReturn",Trip.IsStreetTrial?"다른 구역":"원정으로",311,783,240,71,Aqua,24);
                else Button("nightReadBook","수첩 보기",311,783,240,71,Aqua,24);
                Button("redraft","선수 바꾸기",605,783,289,71,Milk,24);
                Button("again",Trip.IsRehearsal?"새 빌드 뽑기":"다른 노선 한 번 더",908,783,340,71,Sun,25);
            }
            Button("exit",Hosting?ExitLabel:"처음으로",1262,783,285,71,White,24);
        }
    }
}

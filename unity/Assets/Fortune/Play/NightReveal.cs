using System;
using UnityEngine;
using static Sillyeok.Board;
using C=Sillyeok.NightCatalog;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        static int DropSlot(int key)
        {
            if(key==0) return 1;
            for(int i=0;i<C.Slots;i++) if(C.RewardAt(i)==key) return i;
            return -1;
        }
        string WinGuess(bool home=false)
        {
            if(prediction.Battles==0) return nightTask==null?"—":"…";
            return ForecastText(prediction,home);
        }

        static string ForecastText(Match.NightOdds.Result sample,bool home=false)
        {
            int wins=home?sample.Escapes:sample.Wins;
            int trials=home?sample.Trials:sample.Battles;
            if(trials==0) return "—";
            if(wins==trials) return "약 100%";
            if(wins==0) return "약 0%";
            int percent=home?sample.HomePercent:sample.WinPercent;
            return percent>=100?"99%+":percent<=0?"1% 미만":percent+"%";
        }
        static string FamilyOdds(int weight) => (weight*100f/70).ToString("0.##")+"%";
        string NextHand(NightKit k)
        {
            if(k.Ultimate(Trip.Boss)) return "첫 일반 행동  ·  궁극기";
            int cards=C.Bits(k.Hand);
            if(cards==1) return "다음 패  "+C.Label(k.CardCode(k.CanPlay(1)?1:k.CanPlay(2)?2:3,Trip.Recipes));
            return "남은 "+cards+"장  ·  각각 "+(cards==2?"50%":"1/3");
        }

        void NightReveal()
        {
            var n=Trip;
            if(!n.Boss && n.Round>0 && !nightMore && !comparing) { OnTheWay(); return; }
            if(!n.Boss) DrawRoad(true);
            else ui.Art(Venue,-1,0,0,1600,900);
            ui.Box(0,0,1600,900,Ink,0,.57f);
            string fight=n.Boss?n.Final?"마지막 보스":"구역 보스":n.Parade!=0?"첫길 퍼레이드":"일반전 "+(n.Round+1)+" / 3";
            NightTop(n.IsStreetTrial?PracticeName(n):n.IsRehearsal?"보스 연습":"막차 원정   "+(n.Leg+1)+" / 6",C.Zone[n.Zone]+"     ·     "+fight,579);
            if(n.IsStreetTrial) ui.Words(n.SingleStreet?n.Mission+(n.CanReroll?"   /   R로 빌드 뽑기":"   /   샛길 연습"):n.CanReroll?"동료 셋과 세 길 통과   /   R로 빌드 뽑기":"동료 셋과 세 길 통과   /   연습 중",900,17,635,65,24,Aqua,Right);
            else if(n.IsRehearsal) ui.Words("혼자 + 동료 셋   /   R로 새 빌드와 보스 뽑기",906,17,630,65,24,Aqua,Right);
            int color=n.Boss?Sun:Aqua;
            Paper(38,128,381,616,Milk,13);
            ui.Box(53,145,351,270,n.Boss?0xffab3c:0x84dfef,10);
            ui.Box(54,146,349,55,Ink,10);
            // Start is the primary keyboard action. Listing optional cards
            // must not take the focus on entering a new street.
            RevealFooter();
            if(!n.Boss) StreetLineup();
            else {
                ui.Words(C.Stage[n.Enemy],63,144,329,55,30,White);
                ui.Oval(229,389,192,24,Ink,0,.22f);
                ui.Rival(n.Enemy,228,394+(feedback==0?0:4*Mathf.Sin(Clock*3)),295,187);
                ui.Badge(203,379,196,52,Ink,10);
                ui.Words("체력   "+game.Enemy,215,377,167,51,24,color);
            }
            RivalCard();
            if(!n.Boss && HasTraffic) RoadForecast(true);
            else {
                Dashes(70,635,313,Ink);
                ui.Words(n.Final?"급출발  ·  상대 자해 확률  "+n.CrashChance+"%":
                n.HasScratch?"첫 할증에 두 명이 복권을 긁어":
                n.Boss?"야간 할증   ·   아군 한 명  −"+Shift.Incoming(game.Turn?.Level??0,n.Surcharge):    "두 배 · 합동기 명중 시 다른 적도 피해 1",65,651,326,58,21,n.Boss?Berry:DeepSea);
            }
            Paper(443,128,1114,236,Ink);
            ui.Box(720,153,3,181,Slate,0,.35f);
            if(OwnGear) {
                bool detail=Area("nightMore",452,138,260,214);
                if(detail) ui.Box(452,138,260,214,Indigo,8);
                ui.Box(464,153,40,39,detail?Sun:Milk,5);
                ui.Words("P",464,152,40,39,24,Ink);
                ui.Words(detail?"승률 자세히 보기  ›":"이번 경기 예상 승률",511,148,194,48,22,detail?Sun:Milk,Left);
            } else ui.Words("이번 경기 예상 승률",469,150,231,46,25,Milk);
            ui.Words(WinGuess(),470,194,230,90,61,Sun);
            ui.Words(n.Final?"급출발 아군 피해   "+Shift.Incoming(game.Turn?.Level??0,game.Count+1):
                n.SingleStreet?"실전 등장   "+PracticeChance(n)+"%":
                (n.IsStreetTrial?"세 길 통과   ":"최종 귀가   ")+WinGuess(true),466,289,239,43,23,Aqua);
            ui.Words(Signing || Scheduled?"둘째 턴부터 기본 행동":"기본 행동 확률",753,147,353,49,29,White,Left);
            if(Signing) Button("turnClauses","Y   "+(Unread==1?NextClause():"첫 턴 약관   ·   각 1/"+Unread),1131,150,375,46,Sun,20);
            else if(Scheduled) Button("turnSignals","F9   "+(RemainingShows==1?ShowOdds(1):"첫 턴 특집   ·   각 1/"+RemainingShows),1131,150,375,46,Sun,20);
            else ui.Words(RuleName(game.Rule),1175,147,332,48,24,Sun,Right);
            ChanceColumns(738,211,784,showChanges:nightMore);
            if(comparing) CompareFriends();
            else if(nightMore) RevealNotes();
            else if(n.GiftRound) GiftWishes();
            else if(n.Final) FinalBuilds();
            else if(OwnGear) FirstGear();
            else RevealCards();
            if(!n.IsRehearsal) RouteLine(890,15,682);
        }

        void RevealFooter()
        {
            var votes=Readers;
            int extra=votes.Used?Reading.Extra:0;
            int left=game.DrawTicks-game.Age+votes.Remaining;
            int sec=(left+Frame.Rate-1)/Frame.Rate;

            ui.Box(0,782,1600,120,Ink);
            ui.Box(0,782,Mathf.Max(2,1600f*(1-left/(float)(game.DrawTicks+extra))),7,studyOdds?Sun:Aqua);
            if(network) {
                bool ready=votes.Ready(me);
                Button("readReady",ReadingAction(votes),
                    1247,808,304,66,ready?Milk:Sun,24);
                Button("readMore",votes.Used?"8초 추가됨":"R   8초 더",1023,809,208,65,Indigo,23,!votes.Used);
            } else {
                Button("skip",OwnGear?"Space   전투 시작":"Space   바로 시작",1247,808,304,66,Sun,25);
                if(Trip.CanReroll) Button("nightRoll","R   다시 뽑기",1023,809,208,65,Indigo,23);
                else if(OwnGear) Button("readMore",studyOdds?"R   자동 시작 켜기":"R   멈추기",1023,809,208,65,Indigo,22);
                else Button("readMore",studyOdds?"R   재개":"R   멈춰 보기",1023,809,208,65,Indigo,23);
            }
            ui.Words("팀 체력   "+game.Team+" / "+game.MaxTeam,44,801,232,40,25,Aqua,Left);
            ui.Words(Trip.IsStreetTrial?Trip.SingleStreet?PracticeName(Trip):"통과   "+Trip.Wins+" / 3":"승차권   "+Trip.Tickets+" / 5",44,839,232,38,23,Sun,Left);
            if(Trip.IsRehearsal) Button("nightReturn","나가기",889,810,121,63,Indigo,21);
            else if(network) ReadingClock(sec,951);
            else if(OwnGear) {
                ui.Words(studyOdds?"시간 제한 없음":sec+"초 뒤 시작",749,810,263,63,25,studyOdds?Aqua:White);
#if FESTIVAL_PROBE
                firstKitClock=ui.LastDropText;
#endif
            }
            else ui.Words(studyOdds?"멈춤":sec+"초",889,810,124,63,30,studyOdds?Sun:White);
            if(OwnGear) {
                ui.Box(269,805,3,73,Indigo);
                ReadingLink("nightSheet","Tab   직원증",286,808,198,65);
                ReadingLink("turnGuide","F2   사건 확률",500,808,211,65);
                return;
            }
            ReadingButtons();
            if(nightMore || comparing) TurnNotice(744);
            else if(game.Turn!=null) {
                // Exact event odds remain one click away. Let the cards
                // breathe instead of repeating a long line of tiny percentages.
                ui.Box(0,744,1600,38,Ink,0,.94f);
                ReadingLink("turnGuide","F2   사건 확률  ›",38,745,225,36);
                if(HasWork) ReadingLink("nightWork","F6   "+JobStatus()+"  ›",988,745,560,36);
            }
        }
        const string SeeDrop="직원증 열기   ›";
        static string PieceType(int slot) => slot==7?"머리 장비":C.SlotName[slot];

        void DropDetail(int seat,NightKit k,int slot,float x,float y,float w)
        {
            int code=k.CardCode(slot,Trip.Recipes);
            bool menuCard=NightRecipe.Is(code);
            bool form=code>=C.FormBase;
            string effect=C.Info(code);
            bool full=effect.Length>44;
            ui.Box(x+8,y+65,w-16,222,Milk,5);
            ItemIcon(code,x+41,y+91,43,false,-5);
            ui.Words((menuCard && full?"비밀 · ":form && full?"변형 · ":"")+C.Label(code),x+68,y+65,w-101,49,22,Ink,Left);
            if(full) ui.Words("›",x+w-41,y+65,30,47,29,DeepSea);
            ui.Box(x+17,y+114,w-34,3,Tints[PartImpact.Family(code)]);
            ui.Words(effect,x+16,y+118,w-32,full?163:128,22,Indigo,Left);
#if FESTIVAL_PROBE
            activeDropText=ui.LastDropText;
#endif
            if(full) return;
            ui.Box(x+15,y+249,w-30,34,Ink,5);
            ui.Words(slot==7 || slot==8?DropNote(seat,k,slot):slot==3 && Trip.Transfers && NightTransfer.Paired(k)?(form?"변형과 환승 보기 ›":"환승 확률과 효과 보기 ›"):menuCard?"비밀 메뉴   /   자세히 ›":form?"첫 발동 변형   /   자세히 ›":HasTape && k.Form<0 && (slot==1 || slot==3)?"테이프 개조 확률 보기 ›":"직원증에서 자세히 ›",x+21,y+249,w-42,32,18,form?Sun:Aqua);
        }

        void RevealCards()
        {
            var n=Trip;
            int slot=DropSlot(n.Key);
#if FESTIVAL_PROBE
            activeDropText=null;
            System.Array.Clear(shownRates,0,shownRates.Length);
            System.Array.Clear(shownBonuses,0,shownBonuses.Length);
#endif
            string title=n.Key==0?"오늘의 첫 장비":slot>=0?
                (slot==11?"친구가 뽑아 준 유물":"새로 받은 "+PieceType(slot)):"다음에 나올 수 있는 기술";
            int ready=C.Bits(n.Responders());
            if(OpeningHand) {
                Button("nightTeamGear","V   내 장비",449,381,201,49,Indigo,22);
                ui.Words(title,668,377,243,59,27,White,Left,2);
            } else ui.Words(title,457,377,slot>=0 || ready>0?452:721,59,29,White,Left,2);
            if(ready>0) {
                Button("nightMix","F8   수습반 "+ready+"명 대기",915,384,262,46,Aqua,20);
            } else if(slot>=0) {
                ui.Box(915,386,262,42,Ink,7,.94f);
                ui.Words(slot==1?"무기당 "+DropRate(n.Kits[0],slot)+"   ·   올려서 확인":"카드에 마우스를 올려 봐",923,385,246,42,20,Sun);
            }
            ui.Words(C.Machine[n.Machine]+"   /   첫 합동기",1187,383,357,47,21,Aqua,Right,2);
            float cell=1114f/game.Count;
            for(int i=0;i<game.Count;i++) {
                int hero=game.Players[i].Hero;
                var k=n.Kits[i];
                float w=cell-12,x=444+cell*i;
                float f=feedback<=0?0:Mathf.Clamp01((10+2*i-game.Age)/10f);
                float y=441+6*f*f;
                bool hot=Area("nightSeat"+i,x,y,w,294);
                Paper(x,y,w,294,hot?Sun:i==me?0xfff5ce:Milk,7);
                ui.Box(x+7,y+7,w-14,57,Ink,6);
                ui.Box(x+10,y+11,8,47,Colors[hero],2);
                bool confirmed=network && Readers.Ready(i);
                ui.Words((i==me?"나  /  ":"")+NameOf(i),x+32,y+7,w-(confirmed?112:49),54,25,i==me?Sun:White,Left);
                int focusItem=slot>=0?k.Items[slot]:k.Items[k.CanPlay(1)?1:k.CanPlay(2)?2:3];
                if(hot && slot>=0) DropDetail(i,k,slot,x,y,w);
                else {
                    if(slot>=0) RewardArt(i,focusItem,slot,x,y,w,f);
                    else {
                        ui.Crew(hero,0,x+w*.32f,y+174,107,i%2==1);
                        ItemIcon(focusItem,x+w*.69f,y+124,91,false,f*10);
                    }
                    if(slot>=0) {
                        bool rare=UnlikelyDraw(k,slot);
                        int recipe=slot==3 && n.Recipes?NightRecipe.Id(k):-1;
                        bool patched=HasTape && k.Form<0 && (slot==1 || slot==3);
                        if(patched) ui.TapeIcon(0,x+w*.7f+31,y+150,46,1,9);
                        bool tram=slot==3 && n.Transfers && NightTransfer.Paired(k);
                        string status=tram?"환승   ·   무기가 마지막일 때":recipe>=0?"비밀 메뉴   "+NightRecipe.Names[recipe]:patched?"개조   "+NightTape.Names[NightTape.Recipe(k,slot==1?2:3)]:
                            k.Form>=0 && (k.FormSlot==slot || n.Key==0)?"변형   "+C.Form[k.Form]:
                            slot==9 && n.Rescues && k.Pieces==3?"3세트   ·   5구역부터 수습반":
                            slot==9 && n.Bonuses && NightBonus.Id(k)>=0?"2세트   ·   보스 사은품":
                            slot==9 && HasMix && k.Suit<0?"F8   "+GearLine(k):
                            k.Suit>=0 && slot>=7 && slot<=9?C.Suit[k.Suit]+"  "+k.Pieces+"세트":
                            slot==7 || slot==8?null:DropNote(i,k,slot);
                        if(HasWork && n.Boss && n.PunchesLeft>0 && status==SeeDrop) status=NightWork.Names[NightWork.Combo(k)]+"   "+NightWork.Rank(k)+"단계";
                        // Future combinations live on the inspected card and
                        // the odds sheet. Keep a current perk on its receipt.
                        bool perk=status!=null && status!=SeeDrop;
                        float lineY=y+(perk?219:238);
                        ui.Words(C.Part[focusItem],x+12,y+(perk?180:185),w-24,perk?44:50,perk?27:30,Ink);
                        if(rare) ui.Box(x+17,lineY,w-34,36,Ink,8);
                        ui.Words(DropLine(k,slot),x+21,lineY,w-42,perk?32:36,perk?19:22,rare?Sun:DeepSea);
#if FESTIVAL_PROBE
                        shownRates[i]=ui.LastDropText;
#endif
                        if(perk) {
                            ui.Box(x+11,y+253,w-22,31,Tints[focusItem/C.PerFamily],6,.18f);
                            ui.Words(status,x+12,y+252,w-24,31,18,Berry);
#if FESTIVAL_PROBE
                            shownBonuses[i]=ui.LastDropText;
#endif
                        }
                    } else {
                        ui.Words(NextHand(k),x+10,y+177,w-20,39,23,Ink);
                        int j=0,count=C.Bits(k.Hand);
                        for(int a=1;a<=3;a++) if(k.CanPlay(a)) {
                            float side=Mathf.Min(53,(w-18)/count);
                            ItemIcon(k.CardCode(a,n.Recipes),x+w*.5f+(j++-(count-1)*.5f)*side,y+248,side-5);
                        }
                    }
                }
                if(confirmed) {
                    ui.Box(x+w-73,y+13,59,44,Aqua,5);
                    ui.Words("확인",x+w-70,y+13,53,41,18,Ink);
                }
            }
        }

        void RevealNotes()
        {
            var n=Trip;
            var k=n.Kits[me];
            int per=game.Count+1;
            Paper(444,394,1111,346,Milk);
            ui.Words("표적은 매번 다시 뽑아",485,401,401,55,30,Ink,Left);
            ui.Words((n.Boss?"기술의 ‘한 명’은 우리 "+game.Count+"명과 상대 중 한 명. 각각 1/"+per+"이야.\n‘한쪽’은 아군 50%, 상대 50%. 아군이면 다시 "+game.Count+"명 중에 뽑아.":
                "‘한 명’은 팀원 각자와 적 무리가 1/"+per+"씩이야. ‘한쪽’은 아군과 적이 반반이야.\n적을 맞히면 나온 적 중 한 마리를 뽑아. 첫 타는 마리당 "+(ActionOdds.ForTeam(game.Rule).Attack*10f/n.Front).ToString("0.#")+"%야."),
                485,453,1018,77,23,Indigo,Left);
            string note=n.Final?"급출발  ·  아군 피해 "+Shift.Incoming(game.Turn?.Level??0,game.Count+1)+"  ·  상대 "+n.CrashChance+"%   /   아군 "+(100-n.CrashChance)+"%   ·   이후 야간 할증 "+Shift.Incoming(game.Turn?.Level??0,n.Surcharge):
                n.HasScratch?"첫 일반 할증은 복권으로 바뀌어. 별 두 개면 무기 효과가 발동해. 1%는 인쇄 사고!":
                game.Rule==MarketRule.Clinic?"사탕 두 배   ·   양쪽 첫 타의 회복량이 두 배야.":
                "기질 "+C.Family[k.Main]+" 50%    ·    보조 "+C.Family[k.Support]+" 30%    ·    다른 계열은 각각 약 1.43%";
            ui.Words(note,485,534,1015,49,24,Berry,Left);
            ui.Words("현재 장비와 체력으로 미리 돌려 본 결과야.",881,404,628,51,21,DeepSea,Right);
            ForecastPanel(false,470);
            ForecastPanel(true,998);
        }

        void ForecastPanel(bool home,float x)
        {
            int color=home?Aqua:Sun;
            ui.Box(x,594,513,123,Indigo,8);
            if(home && Trip.LastFight) {
                ui.Words(Trip.IsRehearsal?"연습 마지막 경기":"막차 탑승구",x+25,600,458,53,29,Aqua,Left);
                ui.Words(Trip.IsRehearsal?"이 경기를 마치면 연습이 끝나.":"이번 경기를 이기면 다 같이 퇴근해!",x+26,654,464,44,22,White,Left);
                return;
            }
            int total=home?prediction.Trials:prediction.Battles;
            int wins=home?prediction.Escapes:prediction.Wins;
            string title=home?Trip.IsStreetTrial?"세 길 통과":"최종 귀가":"이번 경기";
            string tally=total>0?total+"판 중 "+wins+(home?Trip.IsStreetTrial?"회 통과":"회 귀가":"승"):
                nightTask==null?"계산을 마치지 못했어.":"모의전 진행 중…";
            ui.Words(title,x+23,599,264,42,24,Milk,Left);
            ui.Words(tally,x+23,640,302,45,26,White,Left);
            ui.Words(WinGuess(home),x+312,605,177,75,42,color,Right);
            ui.Box(x+24,691,461,8,Milk,2,.25f);
            if(wins>0 && total>0) ui.Box(x+24,691,Mathf.Max(2,461f*wins/total),8,color,1);
        }

        void GiftWishes()
        {
            var n=Trip;
            var k=n.Kits[me];
            int forWhom=n.GiftFor(me);
            var other=n.Kits[forWhom];
            ui.Words(NameOf(k.Giver)+"에게 받고 싶은 선물 표시",454,369,731,70,28,White,Left,2);
            ui.Words("희망과 관계없이 각각 1/3",1168,375,373,56,23,Sun,Right,2);
            for(int i=0;i<3;i++) {
                int code=k.Gifts[i];
                float x=444+i*373;
                bool hot=Area("nightWish"+(i+1),x,451,358,215);
                Paper(x,451,358,215,k.Wish==i+1?Sun:hot?Aqua:Milk,9);
                ItemIcon(code,x+61,n.Ribbons?493:516,n.Ribbons?66:82);
                ui.Words((i+1)+"    "+(k.Wish==i+1?"내 희망":"유물"),x+117,n.Ribbons?456:468,203,33,20,Berry,Left);
                ui.Words(C.Part[code],x+117,n.Ribbons?483:502,215,50,25,Ink,Left);
                if(n.Ribbons) {
                    ui.Words(C.Effect[code],x+24,536,310,70,19,Indigo,TextAnchor.UpperLeft);
                    GiftRibbon(k,code,x+20,611,319);
                } else ui.Words(C.Effect[code],x+24,564,311,85,20,Indigo,TextAnchor.UpperLeft);
            }
            string hope=other.Wish==0?"아직 고민 중":C.Part[other.Gifts[other.Wish-1]];
            ui.Badge(453,686,1083,58,Ink,9);
            ui.Words("내가 뽑아 줄 차례    /    "+NameOf(forWhom)+"의 희망    "+hope,478,686,1026,54,23,Aqua);
        }
    }
}

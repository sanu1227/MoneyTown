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
#if FESTIVAL_PROBE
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
#endif
        string NextHand(NightKit k)
        {
            if(k.Ultimate(Trip.Boss)) return "첫 일반 행동  ·  궁극기";
            int cards=C.Bits(k.Hand);
            if(cards==1) return "다음 패  "+C.Label(k.CardCode(k.CanPlay(1)?1:k.CanPlay(2)?2:3,Trip.Recipes));
            return "남은 카드 "+cards+"장";
        }

        void NightReveal()
        {
            if(ShortPreview) { PreviewTicket(); return; }
            var n=Trip;
            if(!n.Boss && n.Round>0 && !nightMore && !comparing) { OnTheWay(); return; }
            if(!n.Boss) DrawRoad(true);
            else ui.Art(Venue,-1,0,0,1600,900);
            ui.Box(0,0,1600,900,Ink,0,.57f);
            string fight=n.Boss?n.Final?"마지막 보스":"구역 보스":n.Parade!=0?"첫길 퍼레이드":"일반전 "+(n.Round+1)+" / 3";
            if(CanFoldPreview) {
                ui.Box(0,0,1600,100,Ink);
                ui.Box(0,0,1600,7,Sun);
                string heading=n.IsRehearsal?n.IsStreetTrial?PracticeName(n):"보스 연습":(n.Leg+1)+"구역   "+C.Zone[n.Zone];
                ui.Words(heading,53,5,379,53,30,Sun,Left);
                ui.Words(n.IsRehearsal && n.CanReroll?"R   다시 뽑기":fight,54,54,375,41,22,Milk,Left);
            } else {
                NightTop(n.IsStreetTrial?PracticeName(n):n.IsRehearsal?"보스 연습":"모험   "+(n.Leg+1)+" / 6",C.Zone[n.Zone]+"     ·     "+fight,579);
                if(n.IsStreetTrial) ui.Words(n.SingleStreet?n.Mission:n.CanReroll?"R   장비 다시 뽑기":"일반 전투 3회",900,17,635,65,24,Aqua,Right);
                else if(n.IsRehearsal) ui.Words("R   장비와 보스 다시 뽑기",906,17,630,65,24,Aqua,Right);
            }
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
                ui.Words(n.Final?"승차권 "+n.Tickets+"장   ·   급출발에 사용":
                n.HasScratch?"첫 추가 공격 대신 두 명이 복권을 긁어요.":
                n.Boss?"추가 공격   ·   아군 한 명  −"+Shift.Incoming(game.Turn?.Level??0,n.Surcharge):    "두 배 · 합동기 명중 시 다른 적도 피해 1",65,651,326,58,21,n.Boss?Berry:DeepSea);
            }
            Paper(443,128,1114,236,Ink);
            ui.Box(720,153,3,181,Slate,0,.35f);
            int level=game.Turn?.Level??0;
            if(OwnGear) {
                bool detail=Area("nightMore",452,138,260,214);
                if(detail) ui.Box(452,138,260,214,Indigo,8);
                ui.Box(464,153,40,39,detail?Sun:Milk,5);
                ui.Words("P",464,152,40,39,24,Ink);
                ui.Words(detail?"규칙 보기  ›":"난이도",511,148,194,48,24,detail?Sun:Milk,Left);
            } else ui.Words("난이도",469,150,231,46,25,Milk);
            ui.Words(Shift.Names[level],470,194,230,90,49,Sun);
            ui.Words(Shift.Rules[level],466,289,239,43,23,Aqua);
            ui.Words("목표",758,145,274,56,26,Milk,Left);
            if(Signing) Button("turnClauses","Y   첫 턴 보스 규칙",1131,150,375,46,Sun,22);
            else if(Scheduled) Button("turnSignals","F9   첫 턴 방송 사고",1131,150,375,46,Sun,22);
            ui.Words(n.Boss?"보스 쓰러뜨리기":RoadGoal[(int)n.Goal],757,200,767,65,37,White,Left);
            ui.Words(BattleRule(),759,273,760,61,25,Aqua,Left);
            if(comparing) CompareFriends();
            else if(nightMore) RevealNotes();
            else if(n.GiftRound) GiftWishes();
            else if(n.Final) FinalBuilds();
            else if(OwnGear) FirstGear();
            else RevealCards();
            if(!n.IsRehearsal) RouteLine(CanFoldPreview?445:890,15,CanFoldPreview?634:682);
            if(CanFoldPreview) PreviewButtons(true);
        }

        void RevealFooter()
        {
            var votes=Readers;
            int left=game.DrawTicks-game.Age+votes.Remaining;
            int sec=(left+Frame.Rate-1)/Frame.Rate;

            int top=ReadingExtras?790:782;
            ui.Box(0,top,1600,900-top,Ink);
            ui.Box(0,top,1600*PreviewProgress(votes),7,studyOdds?Sun:Aqua);
            if(network) {
                bool ready=votes.Ready(me);
                Button("readReady",ReadingAction(votes),
                    1247,808,304,66,ready?Milk:Sun,24);
                Button("readMore",votes.Used?"8초 추가됨":"R   8초 더",1023,809,208,65,Indigo,23,!votes.Used);
            } else {
                Button("skip",StartLabel,1247,808,304,66,Sun,25);
                if(Trip.CanReroll) Button("nightRoll","R   다시 뽑기",1023,809,208,65,Indigo,23);
                else Button("readMore",TimerLabel,1023,809,208,65,Indigo,23);
            }
            ui.Words("팀 체력   "+game.Team+" / "+game.MaxTeam,44,801,232,40,25,Aqua,Left);
            ui.Words(Trip.IsStreetTrial?Trip.SingleStreet?PracticeName(Trip):"통과   "+Trip.Wins+" / 3":"승차권   "+Trip.Tickets+" / 5",44,839,232,38,23,Sun,Left);
            if(Trip.IsRehearsal) Button("nightReturn","나가기",889,810,121,63,Indigo,21);
            else if(network) ReadingClock(sec,951);
            else if(OwnGear) {
                ui.Words(studyOdds?"시작 대기":"자동 시작",749,810,263,63,25,studyOdds?Aqua:White);
#if FESTIVAL_PROBE
                firstKitClock=ui.LastDropText;
#endif
            }
            else if(!studyOdds) ui.Words("자동 시작",882,810,134,63,23,Aqua);
            ReadingButtons();
        }
        const string SeeDrop="장비 보기   ›";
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
            ui.Words(slot==7 || slot==8?DropNote(seat,k,slot):slot==3 && Trip.Transfers && NightTransfer.Paired(k)?(form?"변형과 환승 보기 ›":"환승 정보 ›"):menuCard?"비밀 메뉴   /   자세히 ›":form?"첫 발동 변형   /   자세히 ›":HasTape && k.Form<0 && (slot==1 || slot==3)?"테이프 개조 정보 ›":"장비 상세 ›",x+21,y+249,w-42,32,18,form?Sun:Aqua);
        }

        static readonly string[] TraitDrop={"첫 특성","두 번째 특성","세 번째 특성"};

        void RevealCards()
        {
            var n=Trip;
            int slot=DropSlot(n.Key);
#if FESTIVAL_PROBE
            activeDropText=null;
            System.Array.Clear(shownDrops,0,shownDrops.Length);
            System.Array.Clear(shownBonuses,0,shownBonuses.Length);
#endif
            string title=n.Key==0?"오늘의 첫 장비":slot>=0?
                (slot==11?"친구가 뽑아 준 유물":slot>=4 && slot<=6?"모두 "+TraitDrop[slot-4]+" 획득":"새 장비   ·   "+PieceType(slot)):"다음에 나올 수 있는 기술";
            int ready=C.Bits(n.Responders()),inspect=-1;
            if(OpeningHand) Button("nightTeamGear","V   내 장비",449,381,201,49,Indigo,22);
            if(ready>0) Button("nightMix","F8   수습반 "+ready+"명 대기",915,384,262,46,Aqua,20);
#if FESTIVAL_PROBE
            dropChain=dropOriginal=null;
#endif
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
                if(hot && slot>=0) {
                    inspect=i;
                    DropDetail(i,k,slot,x,y,w);
                }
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
                        shownDrops[i]=ui.LastDropText;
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
            DropHeading(inspect,slot,ready,title);
        }

        string BattleRule()
        {
            if(!OnNight) return Roster.RuleInfo[game.Rule];
            switch(game.Rule) {
                case MarketRule.Knot: return "평소보다 아군을 더 자주 맞힙니다.";
                case MarketRule.Clinic: return "양쪽 모두 첫 타의 회복량이 두 배가 됩니다.";
                default:
                    if(Trip.Boss) return Trip.Final?"승차권이 많으면 보스가 자기 기술에 맞기 쉬워요.":
                        "보스가 행동하면 아군 한 명이 추가로 공격받아요.";
                    return "팀 체력이 0이 되기 전에 목표를 달성하세요.";
            }
        }

        void RevealNotes()
        {
            var n=Trip;
            var k=n.Kits[me];
            Paper(444,394,1111,346,Milk);
            ui.Words("공격과 회복",485,403,1018,55,30,Ink,Left);
            ui.Words(n.Boss?"대상은 매번 다시 뽑습니다. 아군이 공격받거나 보스가 회복될 수도 있습니다.":
                "공격이 아군에게 향할 수도 있습니다. 적이 여럿이면 그중 한 마리를 무작위로 고릅니다.",
                485,458,1018,74,25,Indigo,Left);
            string note=n.Final?"급출발이 아군에게 향할 때 받는 피해    "+Shift.Incoming(game.Turn?.Level??0,game.Count+1):
                n.HasScratch?"첫 추가 공격 대신 복권을 긁어요. 별이 두 개면 무기 효과가 발동해요.":
                n.Boss?"야간 할증이 발동하면 아군 한 명이 피해를 받습니다.":
                "두 배 공격이나 합동기가 적중하면 다른 적도 피해를 1씩 받습니다.";
            ui.Words(note,485,528,1015,51,24,Berry,Left);
            GearSummary(470,"주력 계열",C.Family[k.Main],Aqua);
            GearSummary(998,"보조 계열",C.Family[k.Support],Sun);
        }

        void GearSummary(float x,string title,string family,int color)
        {
            ui.Box(x,594,513,123,Indigo,8);
            ui.Words(title,x+23,602,462,43,23,Milk,Left);
            ui.Words(family,x+23,645,462,59,34,color,Left);
        }

        void GiftWishes()
        {
            var n=Trip;
            var k=n.Kits[me];
            int forWhom=n.GiftFor(me);
            var other=n.Kits[forWhom];
            ui.Words(NameOf(k.Giver)+"에게 받고 싶은 선물 표시",454,369,731,70,28,White,Left,2);
            ui.Words("선물은 무작위로 정해집니다.",1168,375,373,56,23,Sun,Right,2);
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

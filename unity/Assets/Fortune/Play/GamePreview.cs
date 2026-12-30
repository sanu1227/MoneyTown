using UnityEngine;
using static Sillyeok.Board;
using C=Sillyeok.NightCatalog;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        // The briefing and the arena can be read independently. Opening
        // equipment for one match need not expand the next action tray.
        bool fullPreview;
        bool HasShortPreview => game?.Turn!=null && game.Phase==Phase.Draw && sample==null;
        bool CanFoldPreview => HasShortPreview && (OnNight ? !comparing && !nightMore && !teamGear :
            !detailsOpen && !(FirstPreview && allFirstStamps));
        bool ShortPreview => CanFoldPreview && !fullPreview;

        void ChangeForecastView()
        {
            if(!CanRead || TicketsCovered || !CanFoldPreview) return;
            fullPreview=!fullPreview;
            // Read the local ticket at leisure. Never pause the room's clock.
            if(fullPreview && !network && !FirstPreview) {
                studyOdds=true;
                carry=0;
            }
            readingFocus=null;
            focus=0;
            ClearChoices(options);
        }

        void PreviewTicket()
        {
            bool street=OnNight && !Trip.Boss;
            if(street) DrawRoad(true);
            else ui.Art(Venue,-1,0,0,1600,900);
            ui.Box(0,0,1600,900,Ink,0,.27f);

            bool trip=OnNight && !Trip.IsRehearsal;
            string stage=trip?(Trip.Leg+1)+"구역    ·    "+C.Zone[Trip.Zone]+"    ·    "+
                (street?"전투 "+(Trip.Round+1):Trip.Final?"최종 보스":"보스"):
                OnNight?Trip.Boss?"보스 연습":PracticeName(Trip):
                Roster.Rounds[game.Stage]+"    /    "+Roster.Streets[game.Stage];
            ui.Badge(47,30,trip?596:418,64,Ink);
            ui.Words(stage,72,29,trip?542:364,61,28,Milk,Left);

            PreviewFooter();
            PreviewButtons(false);
            if(OnNight && Trip.GiftRound) PreviewWishes();
            else PreviewOpponent(street);
            PreviewTeam();
        }

        void PreviewButtons(bool expanded)
        {
            Button("turnGuide","F2   전투 정보",1099,30,201,60,Indigo,23);
            if(CanFoldPreview) Button("viewDraw",expanded?"간단히":"자세히",1308,30,131,60,Indigo,23);
            Button("pause","메뉴",1447,30,108,60,Indigo,22);
        }

        void PreviewTeam()
        {
            int level=game.Turn.Level;
            Paper(55,162,780,544,Ink,15);
            ui.Words("난이도",102,189,145,78,30,Milk,Left);
            ui.Words(Shift.Names[level],232,182,328,91,45,Sun,Left);
            if(level!=0) ui.Words(Shift.Rules[level],562,195,218,68,25,Milk,Right);
            float gap=684f/game.Count;
            for(int i=0;i<game.Count;i++) {
                float x=102+(i+.5f)*gap;
                int hero=game.Players[i].Hero;
                ui.Oval(x,435,134,18,i==me?Sun:Indigo,0,.82f);
                ui.Crew(hero,i==me?2:0,x,441,i==me?166:149,hero==1 || hero==2);
            }
            ui.Words("팀 체력",101,467,140,57,29,Aqua,Left);
            ui.Box(246,488,344,20,Indigo,4);
            if(game.Team>0) ui.Box(246,488,344f*game.Team/game.MaxTeam,20,Aqua,4);
            ui.Words(game.Team+" / "+game.MaxTeam,596,465,188,61,32,White,Right);
            Dashes(92,551,708,Slate);

            if(OnNight) {
                int slot=DropSlot(Trip.Key);
                var kit=Trip.Kits[me];
                if(OpeningHand) {
                    for(int i=1;i<=2;i++) PreviewGear(kit.CardCode(i,Trip.Recipes),i);
                } else if(Trip.GiftRound) {
                    ui.Rival(Trip.Enemy,157,677,142,104);
                    ui.Words(C.Stage[Trip.Enemy],249,571,536,51,30,Sun,Left);
                    ui.Words("승리 보상  승차권 1장    ·    전투 후 선물 교환",250,624,538,48,24,Milk,Left);
                } else if(Trip.Final && !Trip.IsRehearsal) {
                    ui.Words("승차권 "+Trip.Tickets+"장",88,568,714,48,24,Aqua);
                    ui.Words("승차권이 많을수록 보스가 자기 기술에 맞기 쉽습니다.",87,614,715,58,31,Milk);
                } else if(slot>=0 && kit.Items[slot]>=0) {
                    int code=kit.CardCode(slot,Trip.Recipes);
                    PreviewDrop(code,slot);
                } else if(!Trip.IsRehearsal && !Trip.Boss) {
                    ui.Words("승리 시 보스전 시작 체력  +"+(game.Count*2),88,574,714,97,29,Milk);
                } else {
                    ui.Words("장비는 전투 중 자동으로 발동합니다.",88,574,714,97,29,Milk);
                }
            } else {
                int seal=game.Players[me].LastSeal;
                ui.Seal(seal,new Vector2(153,623),90,-6);
                string label=game.Stage==0?"도장    "+Roster.Seals[seal]:
                    "새 도장    "+Roster.Seals[seal]+"     ·     총 "+C.Bits(game.Players[me].Seals)+"개";
                ui.Words(label,221,579,539,45,25,Aqua,Left);
                ui.Words(Roster.EffectsFor(game.Rule)[seal],220,620,540,50,29,Milk,Left);
            }
        }

        // Borrow just the card under the pointer. The team, target and
        // start button don't move when a reader compares the two pieces.
        void PreviewGear(int code,int slot)
        {
            bool weapon=slot==1;
            float x=weapon?90:448;
            bool hot=Area(weapon?"nightGearWeapon":"nightGearSkill",x,566,345,125);
            if(hot) {
                var tip=GearTip.For(code);
                ui.Box(x,566,345,125,Sun,8);
                ItemIcon(code,x+30,591,38,false,0);
                ui.Words(C.Label(code),x+58,569,240,43,26,Ink,Left);
                if(tip.First==null) ui.Words(C.Info(code),x+17,612,311,72,20,Ink,Left);
                else {
                    ui.Words(tip.First,x+15,608,315,38,23,Ink,Left);
                    ui.Words(tip.Second,x+15,644,315,38,23,Ink,Left);
                }
            } else {
                ItemIcon(code,x+47,623,81,false,weapon?-7:7);
                ui.Words(weapon?"내 무기":"내 스킬",x+105,575,204,43,23,Aqua,Left);
                ui.Words(C.Label(code),x+105,610,225,62,29,Milk,Left);
            }
            ui.Words("›",x+295,567,39,46,29,hot?Ink:Aqua);
        }

        void PreviewDrop(int code,int slot)
        {
            bool hot=Area("nightSeat"+me,90,566,703,125);
            if(hot) ui.Box(90,566,703,125,Sun,8);
            if(hot) {
                // The longer upgrades have a second condition. Keep both
                // clauses on the same ticket, above the start controls.
                ItemIcon(code,120,590,38,false,0);
                ui.Words(C.Label(code),148,569,565,40,25,Ink,Left);
                ui.Words(C.Info(code),105,607,672,78,22,Ink,Left);
            } else {
                ItemIcon(code,153,623,89,false,-7);
                ui.Words("내 "+PieceType(slot),221,580,501,41,23,Aqua,Left);
                ui.Words(C.Label(code),220,615,531,55,32,Milk,Left);
            }
            ui.Words("›",731,569,44,44,30,hot?Ink:Aqua);
        }

        // The full conditions and ribbon combinations remain in GiftWishes.
        // A wish only needs a single line about each possible relic.
        static readonly string[] GiftHints={
            "첫 폭발 뒤 그 자리에 불씨 하나",
            "첫 소환물을 동료에게 전달",
            "동료가 처음 공격받을 때 방어막 2",
            "남은 회복을 한 명에게 최대 4 전달",
            "반격 표적은 다음 피해 1을 같이 받아",
            "직전 친구의 행동을 반대로 2만큼",
            "첫 스킬 후 두 명에게 전하 1씩",
            "첫 예약 뒤 같은 대상에 1 더 예약",
            "처음 회복시키면 나 또는 적이 최대 3 피해",
            "첫 합동기 뒤 추가타 2 또는 동료 회복 3",
            "첫 치료 대상에게 회복 4나 피해 4",
            "날 때린 첫 친구의 다음 행동을 반대로 2",
            "처음 깨진 서리를 상대에게 전달",
            "첫 자석 타격 뒤 원래 표적에 반대로 2",
            "첫 풍선이 터지면 한 명에게 두 개 더",
            "첫 양념을 한 명에게 더 뿌리기"
        };

        static string GiftHint(int part) => GiftHints[part/C.PerFamily];

        // A wish is optional. The same draw and three chances still apply
        // if the player goes straight to the fifth boss.
        void PreviewWishes()
        {
            var mine=Trip.Kits[me];
            int receiver=Trip.GiftFor(me);
            var friend=Trip.Kits[receiver];
            Paper(870,162,681,544,Ink,15);
            ui.Words(NameOf(mine.Giver)+"에게 받고 싶은 선물",902,167,614,61,32,Sun,Left);
            ui.Words("원하는 선물을 표시하세요. 실제 선물은 무작위입니다.",902,222,610,45,23,Milk,Left);
            for(int i=0;i<3;i++) {
                int part=mine.Gifts[i];
                float y=278+115*i;
                bool hot=Area("nightWish"+(i+1),895,y,624,106);
                bool wish=mine.Wish==i+1;
                ui.Box(895,y,624,106,wish?Sun:hot?Aqua:Milk,10);
                ItemIcon(part,953,y+53,77,false,wish?-9:0);
                ui.Words((i+1)+"    "+C.Part[part],1013,y+3,381,50,28,Ink,Left);
                ui.Words(GiftHint(part),1013,y+50,483,46,23,Indigo,Left);
                if(wish) {
                    ui.Badge(1398,y+8,103,40,Ink,6);
                    ui.Words("내 선택",1400,y+6,100,41,20,Sun);
                }
            }
            string hope=friend.Wish==0?"고르는 중":C.Part[friend.Gifts[friend.Wish-1]];
            ui.Words("내가 줄 선물    ·    "+NameOf(receiver)+"의 희망    "+hope,895,627,625,57,23,Aqua);
        }

        void PreviewOpponent(bool street)
        {
            float lift=feedback==0?0:5*Mathf.Sin(Clock*3);
            if(street) {
                int count=Trip.Front;
                float width=Mathf.Min(227,626f/count);
                for(int i=0;i<count;i++) {
                    float x=1198+(i-(count-1)*.5f)*width;
                    float y=512+(i%2)*28;
                    ui.Oval(x,y,width*.82f,32,Ink,0,.28f);
                    ui.Rival(Trip.UnitArt(i),x,y+lift,width*1.05f,width*1.22f,i%2!=0);
                    if((Trip.Marks&(1<<i))!=0) StreetKey(x,y-width-20,1);
                    else if(Trip.Goal==StreetGoal.Circuit)
                        Socket(new Vector2(x,y-width-17),(Trip.CircuitA&(1<<i))!=0,true,52);
                }
            } else {
                ui.Oval(1198,539,439,51,Ink,0,.28f);
                if(OnNight) ui.Rival(Trip.Enemy,1198,550+lift,589,371);
                else DrawBeast(1198,557,game.Stage==2?466:397,0,lift);
            }
            string title=street?Trip.Mission:OnNight?C.Stage[Trip.Enemy]:Roster.Beasts[game.Stage];
            ui.Badge(894,561,615,137,Ink,16);
            ui.Words(title,920,567,561,63,43,Sun);
            string goal=street?RoadGoal[(int)Trip.Goal]:"상대 체력을 0으로 만드세요.";
            if(!OnNight && game.Rule==MarketRule.Clinic)
                goal="이번 경기   ·   양쪽 회복량 2배";
            else if(OnNight && Trip.Boss && !Trip.IsRehearsal)
                goal=Trip.Final?"이 보스를 쓰러뜨리면 최종 승리":"이기면 승차권 1장  ·  져도 다음 구역으로";
            ui.Words(goal,917,631,566,52,27,White);
        }

        void PreviewFooter()
        {
            var votes=Readers;
            bool timed=network || (!studyOdds && !FirstPreview);
            int left=game.DrawTicks-game.Age+votes.Remaining;
            int seconds=Mathf.Max(0,(left+Frame.Rate-1)/Frame.Rate);
            ui.Box(0,773,1600,127,Ink,0,.97f);
            ui.Box(0,773,1600,6,Indigo);
            if(!FirstPreview && !(OnNight && Trip.CanReroll)) {
                ui.Box(0,773,1600*PreviewProgress(votes),6,studyOdds?Sun:Aqua);
                if(network) ui.Words(seconds+"초 뒤 시작",760,795,220,80,26,seconds<=3?Coral:Aqua);
            }
            if(network) {
                bool ready=votes.Ready(me);
                if(ready) ui.Words(ReadingGuide(votes),350,795,398,80,26,Milk);
                Button("readReady",ReadingAction(votes),1214,796,332,80,ready?Milk:Sun,27);
                Button("readMore",votes.Used?"8초 추가됨":"R  8초 더",991,801,205,70,Indigo,24,!votes.Used);
            } else {
                Button("skip",StartLabel,1214,796,332,80,Sun,30);
                if(OnNight && Trip.CanReroll)
                    Button("nightRoll","R   다시 뽑기",991,801,205,70,Indigo,23);
                else if(!FirstPreview)
                    Button("readMore",TimerLabel,978,801,218,70,Indigo,22);
            }
            if(OnNight && Trip.IsRehearsal) Button("nightReturn","나가기",579,801,159,70,Indigo,22);
            else if(!network && timed) ui.Words("자동 시작",764,798,196,76,25,Aqua);
            int previous=PreviousStop();
            if(previous>=0) PreviousButton(previous,51,801,network);
            else if(!network && (OpeningHand || !OnNight && game.Stage==0) && !(OnNight && Trip.IsRehearsal))
                ui.Words(OpeningHand?"무기와 스킬은 전투 중 자동으로 발동합니다.":SealReminder,70,798,timed?670:875,76,27,Milk,Left);
        }
    }
}

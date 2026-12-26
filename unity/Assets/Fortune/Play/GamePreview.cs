using UnityEngine;
using static Sillyeok.Board;
using C=Sillyeok.NightCatalog;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        // The forecast and the arena can be read independently. Opening
        // equipment for one match need not expand the next action tray.
        bool fullPreview;
        bool HasShortPreview => game?.Turn!=null && game.Phase==Phase.Draw &&
            sample==null && (!OnNight || !Trip.GiftRound);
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

            string stage=OnNight?Trip.IsRehearsal?Trip.Boss?"보스 연습":PracticeName(Trip):
                (Trip.Leg+1)+"구간    /    "+C.Zone[Trip.Zone]:
                Roster.Rounds[game.Stage]+"    /    "+Roster.Streets[game.Stage];
            ui.Badge(47,30,418,64,Ink);
            ui.Words(stage,72,29,364,61,28,Milk,Left);

            PreviewFooter();
            Button("turnGuide","F2  확률표",1139,30,161,60,Indigo,23);
            Button("viewDraw","자세히",1308,30,131,60,Indigo,23);
            Button("pause","메뉴",1447,30,108,60,Indigo,22);
            PreviewOpponent(street);
            PreviewChances();
        }

        void PreviewChances()
        {
            string percent=OnNight?WinGuess():estimate;
            Paper(55,162,780,544,Ink,15);
            ui.Badge(72,179,746,131,Sun,12);
            ui.Words("이번 경기 예상 승률",107,184,349,115,37,Ink,Left);
            ui.Words(percent,460,177,306,128,75,Ink,Right);
            bool special=OnNight && (Signing || Scheduled);
            ui.Words("기본 행동 확률",96,334,288,60,32,White,Left);
            if(special) ui.Words(Signing?"첫 턴은 약관, 둘째 턴부터 적용":"첫 턴은 방송, 둘째 턴부터 적용",391,337,398,55,23,Sun,Right);
            ChanceColumns(88,407,715,showChanges:false);
            Dashes(92,553,708,Indigo);

            if(OnNight) {
                int slot=DropSlot(Trip.Key);
                var kit=Trip.Kits[me];
                if(slot>=0 && kit.Items[slot]>=0) {
                    int code=kit.CardCode(slot,Trip.Recipes);
                    ItemIcon(code,153,623,89,false,-7);
                    ui.Words("내 "+PieceType(slot),221,580,501,41,23,Aqua,Left);
                    ui.Words(C.Label(code),220,615,531,55,32,Milk,Left);
                } else {
                    ui.Words("동작을 고르면 장비도 알아서 발동해",88,574,714,97,29,Milk);
                }
            } else {
                int seal=game.Players[me].LastSeal;
                ui.Seal(seal,new Vector2(153,623),90,-6);
                ui.Words("내 도장    "+Roster.Seals[seal],221,579,539,45,25,Aqua,Left);
                ui.Words(Roster.Effects[seal],220,620,540,50,29,Milk,Left);
            }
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
            ui.Words(street?RoadGoal[(int)Trip.Goal]:"상대 체력을 먼저 0으로 만들자!",917,631,566,52,27,White);
        }

        void PreviewFooter()
        {
            var votes=Readers;
            bool timed=network || (!studyOdds && !FirstPreview);
            int left=game.DrawTicks-game.Age+votes.Remaining;
            int seconds=Mathf.Max(0,(left+Frame.Rate-1)/Frame.Rate);
            ui.Box(0,773,1600,127,Ink,0,.97f);
            ui.Box(0,773,1600,6,Indigo);
            if(timed) {
                int duration=game.DrawTicks+(votes.Used?Reading.Extra:0);
                ui.Box(0,773,1600*Mathf.Clamp01(left/(float)duration),6,Aqua);
                ui.Words(seconds+"초 뒤 시작",760,795,220,80,26,seconds<=3?Coral:Aqua);
            }
            if(network) {
                Button("readReady",ReadingAction(votes),1214,796,332,80,votes.Ready(me)?Milk:Sun,27);
                Button("readMore",votes.Used?"8초 추가됨":"R  8초 더",991,801,205,70,Indigo,24,!votes.Used);
            } else {
                Button("skip","Space   전투 시작",1214,796,332,80,Sun,30);
                if(OnNight && Trip.CanReroll)
                    Button("nightRoll","R   다시 뽑기",991,801,205,70,Indigo,23);
                else if(!FirstPreview)
                    Button("readMore",studyOdds?"R  자동 시작":"R  멈추기",991,801,205,70,Indigo,23);
            }
            if(OnNight && Trip.IsRehearsal) Button("nightReturn","나가기",579,801,159,70,Indigo,22);
            else if(!timed) ui.Words("어떤 동작을 골라도 확률은 같아",358,798,550,76,26,Milk,Left);
            ui.Words("팀 체력    "+game.Team+" / "+game.MaxTeam,58,795,288,80,28,Aqua,Left);
        }
    }
}

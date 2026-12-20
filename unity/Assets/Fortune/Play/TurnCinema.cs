using System;
using UnityEngine;
using C=Sillyeok.NightCatalog;
using static Sillyeok.Board;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        TurnSample sample;
        enum Reel { Rare, Black, Gold, Signals, Clauses, Tape, Visitors, Rides, Stunts, Roads, Mix, Parcels, Bands, Habits }
        static readonly string[] ReelKeys={
            "turnFilmRare","turnFilmBlack","turnFilmGold","turnFilmSignals","turnFilmClauses","turnFilmTape","turnFilmVisitors",
            "turnFilmRides","turnFilmStunts","turnFilmRoads","turnFilmMix","turnFilmCases","turnFilmBands","turnFilmHabits"
        };
        static readonly string[] ReelNames={
            "기본 사건  12","B   검은 표  12","G   금박  4","F9   방송  12","Y   약관  12","T   개조  40","U   손님  24",
            "구역 장치  60","F7   탑승  24","H   출동  90","F8   짝짝이  64","F10   인계품  25","F4   완장  12","K   직업병  24"
        };
        Reel reel;
        bool fromHome,fromStamps;
        bool blackList => reel==Reel.Black;
        bool goldList => reel==Reel.Gold;
        bool rideList => reel==Reel.Rides;
        bool stuntList => reel==Reel.Stunts;
        bool clauseList => reel==Reel.Clauses;
        bool signalList => reel==Reel.Signals;
        bool mixList => reel==Reel.Mix;
        bool caseList => reel==Reel.Parcels;
        bool roadList => reel==Reel.Roads;
        bool tapeList => reel==Reel.Tape;
        bool habitList => reel==Reel.Habits;
        bool visitorList => reel==Reel.Visitors;
        int ReelPages => caseList?5:mixList || tapeList?4:rideList || stuntList || roadList || visitorList || habitList?6:1;
        static int FirstScene(Reel group)
        {
            switch(group) {
                case Reel.Rides: return TurnTable.Rare;
                case Reel.Black: return TurnSample.BlackStart;
                case Reel.Gold: return TurnSample.GoldStart;
                case Reel.Stunts: return TurnSample.Count;
                case Reel.Mix: return TurnSample.MixStart;
                case Reel.Bands: return TurnSample.BandStart;
                case Reel.Tape: return TurnSample.TapeStart;
                case Reel.Habits: return TurnSample.HabitStart;
                case Reel.Visitors: return TurnSample.VisitorStart;
                case Reel.Clauses: return TurnSample.ClauseStart;
                case Reel.Signals: return TurnSample.SignalStart;
                case Reel.Parcels: return TurnSample.CarryStart;
                case Reel.Roads: return TurnSample.RoadStart;
                default: return 0;
            }
        }
        static Reel ReelAt(int index) => index>=TurnSample.HabitStart?Reel.Habits:index>=TurnSample.VisitorStart?Reel.Visitors:index>=TurnSample.TapeStart?Reel.Tape:
            index>=TurnSample.BandStart?Reel.Bands:index>=TurnSample.ClauseStart?Reel.Clauses:index>=TurnSample.RoadStart?Reel.Roads:index>=TurnSample.CarryStart?Reel.Parcels:index>=TurnSample.SignalStart?Reel.Signals:index>=TurnSample.MixStart?Reel.Mix:index>=TurnSample.Count?Reel.Stunts:
            index>=TurnSample.GoldStart?Reel.Gold:index>=TurnSample.BlackStart?Reel.Black:index>=TurnTable.Rare?Reel.Rides:Reel.Rare;
        int SceneFocus(int index)
        {
            int offset=index-FirstScene(reel);
            return visitorList || habitList?6+offset%4:tapeList?4+offset%10:roadList?6+offset%15:caseList?5+offset%5:mixList?4+offset%16:stuntList?6+offset%4:rideList?6+offset%10:offset;
        }
        int district;
        bool SampleFinished => sample!=null && sample.Ended;

        void PlaySample(int index)
        {
            if((uint)index>=TurnSample.Total || network && page==Page.Game) return;
            var next=new TurnSample(index,selected);
            ClearOdds();
            me=selected; nightMode=true; network=false;
            carry=0; local=next.Round; game=next.State;
            displayAt=Clock; lastPhase=lastShot=-1;
            reel=ReelAt(index);
            district=habitList?(index-TurnSample.HabitStart)/4:visitorList?(index-TurnSample.VisitorStart)/4:tapeList?(index-TurnSample.TapeStart)/10:caseList?(index-TurnSample.CarryStart)/5:mixList?(index-TurnSample.MixStart)/16:Trip.Zone/5;
            Go(Page.Game);
            sample=next;
        }

        void CinemaAction(string id)
        {
            if(menu || ReadingNight || turnGuide) return;
            if(id=="turnFilm" && (page==Page.Home || page==Page.NightHome)) {
                fromStamps=false; fromHome=page==Page.Home;
                reel=Reel.Rare; district=0;
                Go(Page.Cinema);
            } else if(sample!=null) {
                if(id=="turnFilmList") {
                    int previous=sample.Index;
                    game=null; local=null;
                    if(fromStamps) {
                        fromStamps=false;
                        Go(Page.Journal); journalTab=6;
                        if(signalList || clauseList) { OpenStamps(clauseList?8:7); return; }
                        if(mixList) {
                            int idInBook=previous-TurnSample.MixStart;
                            OpenStamps(6); stampLeg=idInBook/16; journalItem=idInBook%16;
                            return;
                        }
                        OpenStamps(goldList?5:3);
                        journalItem=previous-(goldList?TurnSample.GoldStart:TurnSample.BlackStart); return;
                    }
                    Go(Page.Cinema);
                    focus=SceneFocus(previous);
                } else if(SampleFinished && id=="turnFilmAgain") PlaySample(sample.Index);
                else if(SampleFinished && id=="turnFilmNext") {
                    int next=sample.Index+1;
                    PlaySample(next==TurnSample.Total || ReelAt(next)!=reel?FirstScene(reel):next);
                } else return;
            } else if(page==Page.Cinema) {
                if(id=="turnFilmBack") Go(fromHome?Page.Home:Page.NightHome);
                else if(Array.IndexOf(ReelKeys,id)>=0) {
                    var next=(Reel)Array.IndexOf(ReelKeys,id);
                    if(next==Reel.Habits || habitList || next==Reel.Visitors || visitorList || next==Reel.Tape || tapeList || next==Reel.Mix || mixList || next==Reel.Parcels || caseList) district=0;
                    reel=next; focus=0;
                    ClearChoices(options);
                } else if(id.StartsWith("turnFilmArea",StringComparison.Ordinal) &&
                    int.TryParse(id.Substring(12),out int area) && (uint)area<ReelPages) {
                    district=area; focus=area; ClearChoices(options);
                } else if(id.StartsWith("turnFilmPick",StringComparison.Ordinal) &&
                    int.TryParse(id.Substring(12),out int at) && (uint)at<TurnSample.Total)
                    PlaySample(at);
                else return;
            } else return;
            Tone(0);
        }

        bool CinemaKeys(Vector2 pos)
        {
            if(menu || ReadingNight || turnGuide || albumOpen || film!=null) return false;
            if((page==Page.Home || page==Page.NightHome) && Down(KeyCode.F2)) {
                Activate("turnFilm"); return true;
            }
            if(page!=Page.Cinema && sample==null) return false;
            if(Down(KeyCode.Escape) || Down(KeyCode.JoystickButton1)) {
                Activate(sample==null?"turnFilmBack":"turnFilmList");
                return true;
            }
            if(page==Page.Cinema) {
                if(Down(KeyCode.B)) Activate("turnFilmBlack");
                else if(Down(KeyCode.G)) Activate("turnFilmGold");
                else if(Down(KeyCode.H)) Activate("turnFilmRoads");
                else if(Down(KeyCode.Y)) Activate("turnFilmClauses");
                else if(Down(KeyCode.T)) Activate("turnFilmTape");
                else if(Down(KeyCode.U)) Activate("turnFilmVisitors");
                else if(Down(KeyCode.K)) Activate("turnFilmHabits");
                else if(BandKey()) Activate("turnFilmBands");
                else if(Down(KeyCode.F7)) Activate("turnFilmStunts");
                else if(Down(KeyCode.F8)) Activate("turnFilmMix");
                else if(Down(KeyCode.F9)) Activate("turnFilmSignals");
                else if(Down(KeyCode.F10)) Activate("turnFilmCases");
                else if(Down(KeyCode.F2)) Activate(ReelKeys[((int)reel+1)%ReelKeys.Length]);
                else if(ReelPages>1 && (Down(KeyCode.PageDown) || Down(KeyCode.PageUp)))
                    Activate("turnFilmArea"+(district+(Down(KeyCode.PageDown)?1:ReelPages-1))%ReelPages);
                else Navigate(pos,false);
                return true;
            }
            if(!SampleFinished) return false;
            if(sample.Habit && Down(KeyCode.K)) Activate("nightHabit");
            else if(sample.Parcel && Down(KeyCode.F10)) Activate("nightCarry");
            else if(sample.Mix && Down(KeyCode.F8)) Activate("nightMix");
            else if(Down(KeyCode.Space)) Activate("turnFilmAgain");
            else if(Down(KeyCode.N)) Activate("turnFilmNext");
            else Navigate(pos,false);
            return true;
        }

        void TurnCinema()
        {
            ui.Art("Cinema",-1,0,0,1600,900);
            ui.Box(0,0,1600,900,Ink,0,.55f);
            ui.Box(0,0,1600,132,Ink);
            ui.Box(0,0,1600,7,Sun);
            ui.Words("사건 시연",44,15,234,77,49,Sun,Left);
            ui.Words("실제 "+TurnSample.Total+"편   ·   기록 제외",
                46,80,238,44,19,Milk,Left);
            if(habitList) CinemaHabit();
            else if(visitorList) { VisitorCards(district,146,true); VisitorCases(district,315,true); }
            else if(tapeList) CinemaTape();
            else if(reel==Reel.Bands) CinemaBands();
            else if(roadList) CinemaRoads();
            else if(caseList) CinemaCases();
            else if(signalList || clauseList) InsertCards(clauseList,true,false);
            else if(mixList) CinemaMix();
            else if(stuntList) CinemaStunts();
            else if(goldList) GoldGallery(true);
            else if(rideList) CinemaRides();
            else CinemaRarities();
            for(int i=0;i<ReelNames.Length;i++) {
                int pitch=158,column=i<7?i:i-7;
                Button(ReelKeys[i],ReelNames[i],283+column*pitch,i<7?15:71,pitch-9,49,
                    (int)reel==i?Sun:Indigo,20);
            }
            Button("turnFilmBack","Esc  뒤로",1410,37,140,64,Milk,21);
            ui.Box(0,829,1600,71,Ink);
            ui.Words(habitList?"첫인상을 고르고 특성 한 줄을 눌러 봐. 뒤에 붙은 두 특성이 위력과 폭주 확률을 정해.":visitorList?"원정 매 턴 3%   ·   손님을 고르고 그 아래 네 결말 중 하나를 누르면 돼.":tapeList?"개조 한 번에 나올 확률이야. 연습에서는 누른 결과가 나온 실제 한 턴을 재생해.":reel==Reel.Bands?"둘째 길에서 완장을 찾아봐. 같은 자리의 지원군은 완장을 물려받지 않아.":clauseList?"원정에서 Y를 누르면 보스 여섯 명이 서로 다른 약관에 서명해. 체험 원정은 수첩에 남지 않아.":roadList?"길마다 보통 턴의 첫 적 기본기에 출동해. 경고한 상대가 바뀔 수도 있어.":caseList?"보낸 직원의 기질은 주소, 받은 직원의 보조 계열은 내용물. F10으로 두 사람의 조합을 열어 봐.":signalList?"방송 사고를 직접 겪으려면 막차 원정에서 F9로 특집을 켜 봐. 첫 길과 보스전마다 한 번씩 나와.":mixList?"머리로 표적, 작업복으로 효과, 신발로 위력이 정해져. 칸을 누르면 실제 한 턴을 재생해.":stuntList?"첫 적 퇴장 뒤 보통 표로 움직이는 첫 직원이 타. 확률은 탑승한 순간 기준이야.":goldList?"199번 5만 장 중 단 4장    /    금박은 이 경기의 남은 보통 턴에도 적용돼.":blackList?"200번 안에 12가지 사건이 들어 있어. 적힌 확률은 한 턴에 바로 뽑을 확률이야.":rideList?"양쪽 효과가 각각 10%로 발동해.":"실전에서는 매 턴 200장 중 한 장을 뽑아. 같은 사건이 연달아 나올 수도 있어.",
                54,835,1088,56,23,Milk,Left);
            string hint=habitList?"첫인상":visitorList?"손님":tapeList?"무기 부서":caseList?"출발지":mixList?"머리 장비":"구역";
            ui.Words(ReelPages>1?"PgUp / PgDn    "+hint+" 이동":"F2    다음 목록",1132,835,414,56,23,Aqua,Right);
        }

        void CinemaRarities()
        {
            for(int i=0;i<3;i++) {
                float x=54+501*i;
                int color=blackList?BlackColor(i):DrawColors[i+1];
                ui.Badge(x,162,486,76,color,14);
                ui.Words(blackList?BlackTitle(i):TurnTable.Categories[i+1]+"    2%",x+28,163,223,69,34,Ink,Left);
                ui.Words(blackList?BlackOdds(i):"각 0.5%",x+253,164,203,68,25,Ink,Right);
                for(int j=0;j<4;j++) {
                    int k=i*4+j;
                    float y=257+139*j;
                    int code=blackList?BlackTicket.First+k:k+1;
                    bool hot=Area("turnFilmPick"+(blackList?TurnSample.BlackStart+k:k),x,y,484,124);
                    if(hot) {
                        y-=4;
                        ui.Box(x-5,y-4,494,133,Aqua,9);
                    }
                    Paper(x,y,484,124,hot?White:Milk,8);
                    ui.Box(x+10,y+10,76,104,color,6);
                    ui.Oval(x+90,y+3,15,16,Ink);
                    ui.Oval(x+90,y+121,15,16,Ink);
                    for(int b=0;b<7;b++) ui.Box(x+89,y+16+b*14,2,8,Ink,0,.6f);
                    ui.Words(BlackTicket.Number(code),x+9,y+9,75,49,blackList?19:24,Ink);
                    ui.Words(blackList?BlackTicket.Rate(code):"보기",x+9,y+57,75,49,blackList?17:21,Ink);
                    ui.Words(blackList?BlackTicket.Names[k]:TurnTable.Names[k+1],x+108,y+12,345,52,33,Ink,Left);
                    ui.Words(blackList?BlackTicket.Rules[k]:TurnTable.Rules[k+1],x+106,y+63,353,45,20,Indigo,Left);
                }
            }
        }

        void CinemaRides()
        {
            for(int i=0;i<6;i++) Button("turnFilmArea"+i,(i+1)+"   "+StationNames[i],
                53+251*i,164,234,63,i==district?Sun:Indigo,23);
            for(int i=0;i<5;i++) {
                int z=district*5+i,at=TurnTable.Rare+z*2;
                float x=51+i*302;
                Paper(x,259,286,425,Milk,3);
                ui.Panorama(Roads[z],.5f,x+11,270,264,148);
                ui.Words(C.Zone[z],x+10,431,266,38,21,DeepSea);
                ui.Words(TurnTable.Rides[z],x+10,467,266,51,32,Ink);
                Dashes(x+19,529,247,Ink);
                Button("turnFilmPick"+at,"우리 편   10%",x+20,546,246,54,Mint,22);
                Button("turnFilmPick"+(at+1),"상대 편   10%",x+20,610,246,54,Coral,22);
            }
            ui.Box(53,718,1492,87,Ink,12);
            ui.Words("우리 편",79,727,140,65,24,Mint);
            ui.Words(TurnTable.RideRules[district*2],220,727,560,65,23,White,Left);
            ui.Words("상대 편",808,727,140,65,24,Coral);
            ui.Words(TurnTable.RideRules[district*2+1],950,727,566,65,23,White,Left);
        }

        void CinemaStunts()
        {
            for(int i=0;i<6;i++) Button("turnFilmArea"+i,(i+1)+"   "+NightStunt.Props[i],
                53+251*i,162,234,63,i==district?Sun:Indigo,24);
            Paper(55,253,482,452,Milk,12);
            ui.Box(71,269,450,61,Ink,7);
            ui.Words(NightStunt.Props[district],76,269,439,57,30,Sun);
            int hero=(district+Mathf.Clamp(focus-6,0,3))%4;
            StuntDisplay(hero,district,296,603,1.24f);
            ui.Words("탑승자    "+Roster.Names[hero],80,629,428,54,25,Indigo);
            for(int i=0;i<4;i++) {
                int id=district*4+i,seat=(i+district)%4;
                float x=561+499*(i%2),y=253+236*(i/2);
                bool hot=Area("turnFilmPick"+(TurnSample.Count+id),x,y,483,216);
                if(hot) ui.Box(x-6,y-6,495,228,Aqua,16);
                Paper(x,y,483,216,hot?White:Milk,8);
                bool good=NightStunt.To[id]==NightStunt.Opponent?NightStunt.Force[id]<0:NightStunt.Force[id]>0;
                ui.Box(x+12,y+11,459,62,Ink,7);
                ui.Words(NightStunt.Names[id],x+33,y+11,275,61,28,White,Left);
                ui.Words(NightStunt.Rate(id),x+295,y+11,151,61,28,Sun,Right);
                ui.Words(Roster.Names[seat]+"    “"+NightStunt.Lines[id]+"”",x+24,y+78,435,57,26,Ink,Left);
                ui.Box(x+15,y+144,453,55,good?Mint:Coral,7);
                ui.Words(NightStunt.Effect(id),x+31,y+143,310,56,24,Ink,Left);
                ui.Words("시연  ›",x+331,y+143,112,56,23,Ink,Right);
            }
            ui.Box(53,728,1492,77,Ink,12);
            ui.Words("기구 효과",83,728,225,73,24,Aqua,Left);
            ui.Words(NightStunt.Extras[district],316,728,1198,73,25,White,Left);
        }

        void SampleResult()
        {
            var t=game.Turn;
            NightArena();
            ClearChoices(pending);
            ui.NextGroup();
            ui.Box(0,0,1600,900,Ink,0,.59f);
            Paper(242,97,1116,706,Milk,15);
            if(sample.Habit) { HabitResult(); SampleButtons(); return; }
            if(sample.Visitor) { VisitorResult(t); SampleButtons(); return; }
            if(sample.Tape) { TapeResultCard(); SampleButtons(); return; }
            if(sample.Band) { BandResult(); SampleButtons(); return; }
            if(sample.Road) { RoadResult(); SampleButtons(); return; }
            if(sample.Parcel) { CaseResult(); SampleButtons(); return; }
            if(sample.Mix) { MixResult(); SampleButtons(); return; }
            var n=Trip;
            bool ride=sample.Stunt && n.Arrived;
            int color=ride?(n.StuntTo<0?n.StuntDelta<0:n.StuntDelta>0)?Mint:Coral:
                t.Kind==Surprise.Ride?TurnTable.GoodRide(t.Stub)?Mint:Coral:DrawColors[(int)t.Kind];
            ui.Box(262,117,1073,119,Ink,11);
            ui.Box(274,126,223,99,color,8);
            string token=ride?"탑승 시":t.Stub>TurnTable.Tickets?TurnTable.Number(t.Stub):t.Stub.ToString("000")+" / 200";
            ui.Words(token,283,128,200,44,22,Ink);
            ui.Words(ride?NightStunt.Rate(n.StuntId):t.Kind==Surprise.Ride?"10%":TurnTable.Rate(t.Stub),
                283,162,200,57,sample.Clause?24:sample.Signal?26:GoldTicket.Is(t.Stub)?28:36,Ink);
            ui.Words(ride?NightStunt.Props[n.Leg]+"    /    "+n.StuntTitle:TurnTable.Name(game,t.Stub),530,123,752,60,37,color,Left);
            string receipt=ride?NameOf(n.StuntBy)+"    →    "+(n.StuntTo<0?"적":NameOf(n.StuntTo))+
                "   "+Plus(n.StuntDelta)+"     ·     위력 "+n.StuntPower+"     /     "+NightStunt.Effect(n.StuntId):TurnTable.Rule(game,t.Stub);
            ui.Words(receipt,530,182,766,42,23,White,Left);
            ui.Words("한 턴 결산",312,261,238,49,29,Ink,Left);
            ui.Words("추첨 전",550,260,226,49,25,Indigo);
            ui.Words(ride?"탑승 직후":"사건 직후",787,260,226,49,25,Berry);
            ui.Words("턴 종료",1026,260,226,49,25,Indigo);
            SampleBar(326,"팀 체력",sample.Team,ride?n.StuntTeam-sample.Team:t.TeamChange,game.Team);
            SampleBar(406,"적 체력",sample.Enemy,ride?n.StuntEnemy-sample.Enemy:t.FoeChange,game.Enemy);
            SampleBar(486,"합동기",sample.Charge,ride?n.StuntCharge-sample.Charge:t.PowerChange,game.Charge);
            Dashes(300,578,995,Ink);
            ui.Words(sample.Clause?ClauseEnd[sample.Index-TurnSample.ClauseStart]:sample.Signal?BroadcastEnd[sample.Index-TurnSample.SignalStart]:C.Zone[Trip.Zone]+"   ·   "+t.Number+"턴     /     시연 결과는 저장되지 않아.",
                300,592,t.CutCount>0?742:995,63,24,Indigo);
            if(t.CutCount>0) Button("turnCut","F5   블랙박스",1058,594,237,58,Aqua,22);
            SampleButtons();
        }
        void SampleButtons()
        {
            Button("turnFilmNext","N    다음 시연",304,687,308,77,Sun,25);
            Button("turnFilmAgain","Space    한 번 더",631,687,341,77,Indigo,24);
            Button("turnFilmList",fromStamps?"Esc    도장판":"Esc    목록",990,687,304,77,White,25);
        }

        void SampleBar(float y,string field,int start,int delta,int end)
        {
            ui.Box(296,y,1000,72,Ink,7,.085f);
            ui.Words(field,315,y,233,70,26,Ink,Left);
            ui.Words(start.ToString(),550,y,226,70,32,Ink);
            ui.Words("›",764,y-3,34,70,33,Indigo);
            ui.Words((start+delta)+(delta==0?"":"   ("+Plus(delta)+")"),787,y,226,70,28,delta==0?Ink:Berry);
            ui.Words("›",1002,y-3,34,70,33,Indigo);
            ui.Words(end.ToString(),1026,y,226,70,32,Ink);
        }
    }
}

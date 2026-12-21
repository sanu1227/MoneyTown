using System;
using UnityEngine;
using C=Sillyeok.NightCatalog;
using static Sillyeok.Board;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        TurnSample sample;
        readonly SceneRack scenes=new SceneRack(RandomSeed());
        readonly int[] sections=new int[SceneRack.Groups.Length];
        readonly int[] reelArea=new int[Enum.GetValues(typeof(Reel)).Length];
        bool randomScreening;
        SceneRack.Entry CurrentReel => SceneRack.Get(reel);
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
        bool recipeList => reel==Reel.Recipes;
        bool maskList => reel==Reel.Masks;
        bool ribbonList => reel==Reel.Ribbons;
        bool transferList => reel==Reel.Transfers;
        bool bonusList => reel==Reel.Bonuses;
        bool rescueList => reel==Reel.Rescues;
        bool cupList => reel==Reel.Cups;
        bool drinkList => reel==Reel.Drinks || cupList;
        bool tuneList => reel==Reel.Tunes;
        bool kickList => reel==Reel.Kicks;
        bool dodgeList => reel==Reel.Dodges;
        bool charmList => reel==Reel.Charms;
        bool tandemList => reel==Reel.Tandems;
        bool visitorList => reel==Reel.Visitors;
        int ReelPages => CurrentReel.Pages;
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
            scenes.Open(index);
            reel=SceneRack.At(index);
            district=CurrentReel.Page(index);
            if(!fromStamps && !searching) RememberReel();
            Go(Page.Game);
            sample=next;
        }

        void CinemaAction(string id)
        {
            if(menu || ReadingNight || turnGuide) return;
            if(id=="turnFilm" && (page==Page.Home || page==Page.NightHome)) {
                fromStamps=false; fromHome=page==Page.Home;
                randomScreening=false;
                reel=Reel.Rare; district=0;
                Array.Clear(sections,0,sections.Length);
                Array.Clear(reelArea,0,reelArea.Length);
                Go(Page.Cinema);
            } else if(Finding) {
                if(!FindAction(id)) return;
            } else if(id=="turnFilmFind" && page==Page.Cinema) {
                OpenSearch();
            } else if(id=="turnFilmLuck" && page==Page.Cinema) {
                randomScreening=true;
                PlaySample(scenes.Draw());
            } else if(sample!=null) {
                if(id=="turnFilmList") {
                    randomScreening=false;
                    int previous=sample.Index;
                    game=null; local=null;
                    if(fromStamps) {
                        fromStamps=false;
                        Go(Page.Journal);
                        int tab=Array.IndexOf(DiscoveryLists,reel);
                        if(tab>=0) {
                            int offset=previous-CurrentReel.Start;
                            if(tuneList) {
                                int job=TurnSample.TuneId(offset);
                                OpenDiscoveries(tab,job/4);
                                repairDept=NightTune.Dept(job);
                                return;
                            }
                            OpenDiscoveries(tab,maskList?offset/MaskTicket.Fits:offset);
                            if(maskList) chosenFit=offset%MaskTicket.Fits;
                            return;
                        }
                        journalTab=6;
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
                    focus=searching?0:CurrentReel.Focus(previous);
                } else if(SampleFinished && id=="turnFilmAgain") PlaySample(sample.Index);
                else if(SampleFinished && id=="turnFilmNext") {
                    if(searching) {
                        if(finder.Count<=1) return;
                        finder.Move(1);
                        ChooseFilm();
                        Tone(0);
                        return;
                    }
                    int next=sample.Index+1;
                    // Comparison films have no permanent slot. Never visit them
                    // via the album, even if the player came from a random reel.
                    int tab=fromStamps?Array.IndexOf(DiscoveryLists,reel):-1;
                    if(tab==CrewMemory.Tune) {
                        int job=TurnSample.TuneId(sample.Index-TurnSample.TuneStart);
                        PlaySample(TurnSample.TuneStart+TurnSample.TuneItem((job+1)%NightTune.Count));
                        Tone(0);
                        return;
                    }
                    int limit=tab<0 || maskList?CurrentReel.End:CurrentReel.Start+CollectibleCount(tab);
                    PlaySample(randomScreening && !fromStamps?scenes.Draw():next>=limit?CurrentReel.Start:next);
                } else return;
            } else if(page==Page.Cinema) {
                if(id=="turnFilmBack") Go(fromHome?Page.Home:Page.NightHome);
                else if(SceneRack.Lookup(id,out var next)) SwitchReel(next);
                else if(id.StartsWith("turnFilmGroup",StringComparison.Ordinal) &&
                    int.TryParse(id.Substring(13),out int group) && (uint)group<SceneRack.Groups.Length) {
                    SwitchReel(SceneRack.Groups[group][sections[group]]);
                } else if(maskList && id.StartsWith("turnFilmRegion",StringComparison.Ordinal) &&
                    int.TryParse(id.Substring(14),out int place) && (uint)place<MaskTicket.Groups) {
                    district=place*MaskTicket.PerGroup+district%MaskTicket.PerGroup;
                    RememberReel(); focus=place; ClearChoices(options);
                } else if(tuneList && id.StartsWith("turnFilmBench",StringComparison.Ordinal) &&
                    int.TryParse(id.Substring(13),out int bench) && (uint)bench<ServiceShelf.Length) {
                    ServiceSection(bench);
                } else if(id.StartsWith("turnFilmArea",StringComparison.Ordinal) &&
                    int.TryParse(id.Substring(12),out int area) && (uint)area<ReelPages) {
                    district=area; RememberReel();
                    focus=tuneList?ServiceShelf.Length+area-ShelfStart(ShelfOf(area)):
                        maskList?MaskTicket.Groups+area%MaskTicket.PerGroup:area;
                    ClearChoices(options);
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
            if(Finding) { FindKeys(pos); return true; }
            if(Down(KeyCode.Escape) || Down(KeyCode.JoystickButton1)) {
                Activate(sample==null?"turnFilmBack":"turnFilmList");
                return true;
            }
            if(page==Page.Cinema) {
                if(Down(KeyCode.Slash) || Down(KeyCode.KeypadDivide) ||
                    Down(KeyCode.F) && (Held(KeyCode.LeftControl) || Held(KeyCode.RightControl))) {
                    Activate("turnFilmFind");
                    return true;
                }
                if(SectionKey(Down)) return true;
                if(Down(KeyCode.R)) Activate("turnFilmLuck");
                else if(Down(KeyCode.B)) Activate("turnFilmBlack");
                else if(Down(KeyCode.G)) Activate("turnFilmGold");
                else if(Down(KeyCode.H)) Activate("turnFilmRoads");
                else if(Down(KeyCode.Y)) Activate("turnFilmClauses");
                else if(Down(KeyCode.T)) Activate("turnFilmTape");
                else if(Down(KeyCode.U)) Activate("turnFilmVisitors");
                else if(Down(KeyCode.O)) Activate("turnFilmMasks");
                else if(Down(KeyCode.K)) Activate("turnFilmHabits");
                else if(Down(KeyCode.L)) Activate("turnFilmRecipes");
                else if(Down(KeyCode.P)) Activate("turnFilmRibbons");
                else if(Down(KeyCode.V)) Activate("turnFilmTransfers");
                else if(Down(KeyCode.D)) Activate("turnFilmBonuses");
                else if(Down(KeyCode.I)) Activate("turnFilmDrinks");
                else if(Down(KeyCode.C)) Activate("turnFilmCups");
                else if(Down(KeyCode.Q)) Activate("turnFilmCharms");
                else if(tuneList && (Down(KeyCode.LeftBracket) || Down(KeyCode.RightBracket)))
                    Activate("turnFilmBench"+((ShelfOf(district)+(Down(KeyCode.LeftBracket)?4:1))%5));
                else if(Down(KeyCode.F)) Activate("turnFilmTunes");
                else if(Down(KeyCode.E)) Activate("turnFilmKicks");
                else if(Down(KeyCode.Z)) Activate("turnFilmDodges");
                else if(Down(KeyCode.X)) Activate("turnFilmRescues");
                else if(Down(KeyCode.J)) Activate("turnFilmTandems");
                else if(BandKey()) Activate("turnFilmBands");
                else if(Down(KeyCode.F7)) Activate("turnFilmStunts");
                else if(Down(KeyCode.F8)) Activate("turnFilmMix");
                else if(Down(KeyCode.F9)) Activate("turnFilmSignals");
                else if(Down(KeyCode.F10)) Activate("turnFilmCases");
                else if(Down(KeyCode.F2)) Activate(SceneRack.Get(CurrentReel.Next).Id);
                else if(ReelPages>1 && (Down(KeyCode.PageDown) || Down(KeyCode.PageUp)))
                    Activate("turnFilmArea"+(district+(Down(KeyCode.PageDown)?1:ReelPages-1))%ReelPages);
                else Navigate(pos,false);
                return true;
            }
            if(!SampleFinished) return false;
            if(sample.Tandem && Down(KeyCode.F6)) Activate("nightWork");
            else if(sample.Habit && Down(KeyCode.K)) Activate("nightHabit");
            else if(sample.Parcel && Down(KeyCode.F10)) Activate("nightCarry");
            else if((sample.Mix || sample.Bonus || sample.Rescue || sample.Drink || sample.Charm || sample.Dodge || sample.Kick || sample.Tune) && Down(KeyCode.F8)) Activate("nightMix");
            else if(Down(KeyCode.Space)) Activate("turnFilmAgain");
            else if(Down(KeyCode.N) && (!searching || finder.Count>1)) Activate("turnFilmNext");
            else Navigate(pos,false);
            return true;
        }

        void TurnCinema()
        {
            ui.Art("Cinema",-1,0,0,1600,900);
            ui.Box(0,0,1600,900,Ink,0,.55f);
            ui.Box(0,0,1600,132,Ink);
            ui.Box(0,0,1600,7,Sun);
            if(Finding) { DrawFinder(); return; }
#if FESTIVAL_PROBE
            if(shoeGallery) { ShowShoes(); return; }
#endif
            if(tuneList) CinemaTunes();
            else if(kickList) CinemaKick();
            else if(dodgeList) CinemaDodge();
            else if(charmList) CinemaCharms();
            else if(drinkList) CinemaDrinks();
            else if(rescueList) CinemaRescues();
            else if(bonusList) CinemaBonuses();
            else if(tandemList) CinemaTandems();
            else if(transferList) CinemaTransfers();
            else if(ribbonList) CinemaRibbons();
            else if(maskList) MaskTable(true);
            else if(recipeList) CinemaRecipes();
            else if(habitList) CinemaHabit();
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
            ReelBar();
            ui.Box(0,829,1600,71,Ink);
            if((uint)focus<pending.Count && pending[focus].Id=="turnFilmFind") {
                ui.Words("이름, 구역, 효과, 초성으로 찾아봐.     예)  적 회복     ·     ㅂㅅㅋㄹ     ·     200-K",54,835,1088,56,24,Milk,Left);
                ui.Words("/  또는  Ctrl + F    검색",1132,835,414,56,23,Aqua,Right);
                return;
            }
            if((uint)focus<pending.Count && pending[focus].Id=="turnFilmLuck") {
                ui.Words(scenes.Remaining==0?"전부 열어 봤어. 다음 한 편부터 다시 섞을게.":
                    "이번에 남은 시연   "+scenes.Remaining+" / "+TurnSample.Total+"편     ·     이미 연 장면은 빼고 뽑아.",
                    54,835,1088,56,24,Milk,Left);
                ui.Words("재생 후    N    한 편 더 뽑기",1132,835,414,56,23,Aqua,Right);
                return;
            }
            ui.Words(tuneList?"모자 주인 × 수리 담당    ·    같은 부서면 개조 위력 +2    /    확률은 수리 한 번 기준이야.":kickList?"5·6구간 일반전에서 단독 기본기로 적을 쓰러뜨리면 신발이 날아가.    ·    숫자는 착지 전 기본 효과야.":dodgeList?"스킬 2가 공을, 받은 친구의 작업복이 구질을 정해.     ·     같은 부서면 받아치기 80%, 다른 부서면 60%":charmList?"보스전에서 할증을 맞으면 지난 보스 키링이 울려. 표시한 확률은 키링 한 번 기준이야.":cupList?"같은 맛도 컵에 따라 효과가 달라져. 한 줄에 맛 하나, 왼쪽부터 로켓 컵 · 보온병 · 뒤집개 컵 · 배달 컵.":drinkList?"회복이 전부 넘치고 다음 타격이 비면 리필!   ·   기질로 맛, 첫 스킬로 컵이 정해져. X는 넘친 만큼, 최대 8.":rescueList?"친구의 사고를 수습하러 온 3세트 직원. 확률은 출동한 뒤 기준이야. X는 실제 변화량으로 최대 6.":bonusList?"2+1 한 번을 열었을 때의 확률이야.   /   한 부위만 다른 옷을 입고 4~6구역 보스에게 도전해.":tandemList?"즉석 콤비 한 번의 확률이야.    /    2구간부터 일반전에서 구간당 최대 한 번    ·    F6으로 내역 보기":transferList?"환승이 떴을 때의 확률이야.   ·   전투마다 한 사람 한 번   ·   친구의 카드를 써도 친구 손에는 그대로 남아.":ribbonList?"보통 · 장치 표에서 발동    /    정상 95%    반대 4.98%    유급 휴가 · 주말 출근 각각 0.01%":maskList?"원정 매 턴 3%   ·   다음 직원은 대타 바로 뒤에 행동할 친구야. 장비와 소품이 표적을 바꿀 수 있어.":recipeList?"스킬 두 장이 같은 계열이면 비밀 메뉴가 열려. 특별 주문에서 정반대의 결과를 비교해 봐.":habitList?"첫인상을 고르고 특성 한 줄을 눌러 봐. 뒤에 붙은 두 특성이 위력과 폭주 확률을 정해.":visitorList?"원정 매 턴 3%   ·   손님을 고르고 그 아래 네 결말 중 하나를 누르면 돼.":tapeList?"개조 한 번에 나올 확률이야. 연습에서는 누른 결과가 나온 실제 한 턴을 재생해.":reel==Reel.Bands?"둘째 길에서 완장을 찾아봐. 같은 자리의 지원군은 완장을 물려받지 않아.":clauseList?"원정에서 Y를 누르면 보스 여섯 명이 서로 다른 약관에 서명해. 체험 원정은 수첩에 남지 않아.":roadList?"길마다 보통 턴의 첫 적 기본기에 출동해. 경고한 상대가 바뀔 수도 있어.":caseList?"보낸 직원의 기질은 주소, 받은 직원의 보조 계열은 내용물. F10으로 두 사람의 조합을 열어 봐.":signalList?"방송 사고를 직접 겪으려면 막차 원정에서 F9로 특집을 켜 봐. 첫 길과 보스전마다 한 번씩 나와.":mixList?"머리로 표적, 작업복으로 효과, 신발로 위력이 정해져. 칸을 누르면 실제 한 턴을 재생해.":stuntList?"첫 적 퇴장 뒤 보통 표로 움직이는 첫 직원이 타. 확률은 탑승한 순간 기준이야.":goldList?"199번 5만 장 중 단 4장    /    금박은 이 경기의 남은 보통 턴에도 적용돼.":blackList?"200번 안에 12가지 사건이 들어 있어. 적힌 확률은 한 턴에 바로 뽑을 확률이야.":rideList?"양쪽 효과가 각각 10%로 발동해.":"실전에서는 매 턴 200장 중 한 장을 뽑아. 같은 사건이 연달아 나올 수도 있어.",
                54,835,1088,56,23,Milk,Left);
            string hint=tuneList?"수리 조합":kickList?"신발":dodgeList?"공 종류":charmList?"키링":drinkList?"리필 종류":rescueList?"수습 장면":bonusList?"진열대":tandemList?"배역":ribbonList?"궁극기":maskList?"탈":recipeList?"계열":habitList?"첫인상":visitorList?"손님":tapeList?"무기 부서":caseList?"출발지":mixList?"머리 장비":"구역";
            ui.Words(tuneList?"[ ] 결과    ·    PgUp / PgDn 모자":ReelPages>1?"PgUp / PgDn    "+hint+" 이동":"F2    다음 목록",1132,835,414,56,23,Aqua,Right);
#if FESTIVAL_PROBE
            if(maskSheet!=0) CostumeProof();
#endif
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
            // End the reel on the venue. A finishing blow would otherwise
            // rewind the health bars behind a card showing the final HP.
            if(Street) DrawRoad();
            else ui.Art(Venue,-1,-24,-13.5f,1648,927);
            ClearChoices(pending);
            ui.NextGroup();
            ui.Box(0,0,1600,900,Ink,0,.58f);
            var shelf=CurrentReel;
            ui.Badge(243,22,1114,58,Ink,10);
            ui.Words(shelf.Title+"     "+(sample.Index-shelf.Start+1)+" / "+shelf.Count,270,23,500,54,24,Sun,Left);
            string where=C.Zone[Trip.Zone]+(Trip.Boss?"   ·   "+C.Stage[Trip.Enemy]:"")+"     /     "+t.Number+"턴";
            ui.Words(where,757,23,572,54,23,Milk,Right);
            Paper(242,97,1116,706,Milk,15);
            if(sample.Tune) { TuneResult(); SampleButtons(); return; }
            if(sample.Kick) { KickResult(); SampleButtons(); return; }
            if(sample.Dodge) { DodgeResult(); SampleButtons(); return; }
            if(sample.Charm) { CharmResult(); SampleButtons(); return; }
            if(sample.Drink) { DrinkResult(); SampleButtons(); return; }
            if(sample.Rescue) { RescueResult(); SampleButtons(); return; }
            if(sample.Bonus) { BonusResult(); SampleButtons(); return; }
            if(sample.Tandem) { TandemResult(); SampleButtons(); return; }
            if(sample.Transfer) { TransferResult(); SampleButtons(); return; }
            if(sample.Ribbon) { RibbonResult(); SampleButtons(); return; }
            if(sample.Mask) { MaskResult(t); SampleButtons(); return; }
            if(sample.Menu) { RecipeResult(); SampleButtons(); return; }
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
            if(searching && finder.Count==1) {
                ui.Badge(304,687,308,77,Ink,12);
                ui.Words("검색 결과 한 편",315,687,288,75,23,Milk);
            } else Button("turnFilmNext",searching?"N    다음 검색 결과":randomScreening && !fromStamps?"N    한 편 더 뽑기":"N    다음 시연",304,687,308,77,Sun,25);
            Button("turnFilmAgain","Space    한 번 더",631,687,341,77,Indigo,24);
            Button("turnFilmList",fromStamps?(Array.IndexOf(DiscoveryLists,reel)>=0?"Esc    사고첩":"Esc    도장판"):searching?"Esc    검색 결과":"Esc    목록",990,687,304,77,White,25);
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

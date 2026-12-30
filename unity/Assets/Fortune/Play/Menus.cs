using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        void Home()
        {
            ui.Art("Poster",-1,0,0,1600,900);
            ui.TitleLights(Clock,feedback);
            MainEntry("solo","솔로 플레이","1",59,438);
            MainEntry("multi","멀티 플레이","2",24,559);
            TutorialEntry();
            if(homeExtras) {
                ui.Box(284,672,930,97,Ink,13,.95f);
                Button("book","3   캐릭터 도감",311,690,208,60,Indigo,22);
                Button("shelf","F   저장한 장면",531,690,211,60,Indigo,22);
                Button("turnFilm","F2   사건 도감",754,690,208,60,Indigo,22);
                Button("nightHome","N   모험 · 연습",974,690,211,60,Indigo,22);
            }
            ui.Box(-16,791,535,85,Ink,13,.92f);
            Button("homeMore",homeExtras?"접기":"더 보기",19,803,162,60,Indigo,23);
            Button("settings","F1    설정",193,803,155,60,Indigo,23);
            Button("pause","종료",360,803,132,60,Indigo,23);
        }

        bool homeExtras;
        bool FirstShift => coaching && !readStory && Notes.Shifts==0;
        bool RehearsalDraft => bossTrial || trialZone>=0;

        void ToggleHomeExtras()
        {
            if((page!=Page.Home && page!=Page.NightHome && page!=Page.Draft) || menu || shiftOpen) return;
            homeExtras=!homeExtras;
            // First folded action occupies the fold button's previous index.
            focus=page==Page.Draft?(RehearsalDraft?6:8):page==Page.Home?3:2;
            ClearChoices(options);
        }

        void MainEntry(string id,string title,string key,float x,float y)
        {
            const float w=338,h=94;
            bool hot=Area(id,x,y,w,h);
            if(hot) ui.Box(x-6,y-5,w+12,h+11,Aqua,16);
            ui.Badge(x,y,w,h,hot?Sun:Milk,16);
            ui.Box(x+9,y+6,61,h-12,Ink,13);
            ui.Words(key,x+10,y,56,h-3,29,hot?Sun:White);
            if(id=="multi" && hot && !homeExtras && !menu) {
                ui.Words(title,x+73,y+2,w-89,52,35,Ink);
                ui.Words("Ctrl+V   방 코드 붙여넣기",x+72,y+50,w-85,34,20,Indigo);
            } else ui.Words(title,x+73,y-1,w-89,h-3,39,Ink);
        }

        void Title(string tag,string title,string sub)
        {
            ui.Backdrop();
            ui.Box(0,0,1600,8,Aqua);
            ui.Badge(66,52,292,57,Sun);
            ui.Words(tag,81,50,262,58,25,Ink);
            ui.Words(title,74,115,1280,86,56,White,TextAnchor.MiddleLeft,2);
            ui.Words(sub,78,207,1420,48,24,Milk,TextAnchor.MiddleLeft);
        }

        float pickedAt=-1;

        void PickCrew(int hero)
        {
            if(selected!=hero) pickedAt=Clock;
            selected=hero;
        }

        static int CardPose(float age,int effects)
        {
            if(effects<2 || age<0 || age>=.30f) return 2;
            return age<.14f?4:5;
        }

        static Rect ModeBounds(bool adventure) => new Rect(adventure?1342:1145,119,184,68);

        void ModeTab(bool adventure)
        {
            var tab=ModeBounds(adventure);
            float x=tab.x,y=tab.y,w=tab.width,h=tab.height;
            bool selectedMode=nightMode==adventure;
            bool hot=Area(selectedMode?"draftCurrent":"nightSwitch",x,y,w,h);
            if(hot) ui.Box(x-5,y-5,w+10,h+10,Sun,11);
            ui.Box(x,y,w,h,selectedMode?Aqua:Indigo,9);
            ui.Words(adventure?"모험":"일반전",x+10,y,w-20,h-2,29,selectedMode?Ink:White);
        }

        void Draft()
        {
            // Only committing the tab changes the next game. Hover and focus
            // share the same one-line preview, including unscored variants.
            bool modes=!focusMouse && (uint)focus<options.Count && IsDraftTab(options[focus].Id);
            bool preview=!RehearsalDraft && (focusMouse?ModeBounds(!nightMode).Contains(previousMouse):
                modes && options[focus].Id=="nightSwitch");
            bool adventure=preview?!nightMode:nightMode;
            string summary=trialParade>0?ParadeName(trialParade)+"  ·  퍼레이드 연습":
                trialBooth>0?BoothName(trialBooth)+"  ·  첫 전투 이후부터 시작":
                trialSign>0?SignName(trialSign)+"  ·  세 번째 전투부터 시작":
                trialZone>=0?NightCatalog.Zone[trialZone]+"  ·  일반 전투 3회":
                bossTrial?"마지막 보스와 대결":
                !adventure?"3연승하면 우승  ·  남은 팀 체력으로 다음 라운드 진행":waiverTour?"보스 규칙":specialShow?"방송 사고":"6개 구역 · 마지막 보스 처치";
            if(preview) summary=(adventure?"모험":"일반전")+"    ·    "+summary;
            bool unscored=RehearsalDraft || adventure && (specialShow || waiverTour);
            Title(RehearsalDraft?(bossTrial?"보스 연습":"구역 연습"):"솔로 플레이","캐릭터 선택",
                summary+(unscored?"    ·    기록·보상 없음":"    ·    난이도 랜덤"));
            for(int hero=0;hero<4;hero++) StaffPass(hero);
            ui.Box(0,739,1600,161,Ink,0,.96f);
            ui.Box(0,739,1600,5,Colors[selected]);
            ui.Words(modes?"← →   모드 선택       Enter   확정":
                RehearsalDraft?"← →   캐릭터 선택":"← →   캐릭터 선택       ↑   모드 선택",79,777,795,80,27,Milk,Left);
            bool direct=focus==selected || focus==pending.Count;
            Button("start",direct?"Enter   게임 시작":"게임 시작",1005,774,332,86,Sun,31);
            Button("back",homeExtras?"뒤로":"Esc  뒤로",1350,774,178,86,Milk,26);
            if(!RehearsalDraft) {
                ModeTab(nightMode);
                ModeTab(!nightMode);
            }
            if(homeExtras) {
                Button("coach",GuideLabel,448,46,272,60,Indigo,22);
                if(!RehearsalDraft) {
                    Button("origin","오프닝 다시 보기",735,46,255,60,Indigo,23);
                    if(nightMode) ShiftButton(1005,46,264,60);
                }
            }
            Button("homeMore",homeExtras?"Esc   접기":"더 보기",1300,46,223,60,Indigo,24);
        }

        float openingAt;
        bool candyChime;
        const float EnrollAt=1.9f,ConditionAt=2.95f;

        void Opening()
        {
            float time=Clock-openingAt;
            ui.Art("LastTicket",-1,0,0,1600,900);
            const int charcoal=0x211b1a;
            ui.Balloon(56,89,326,181,245,378);
            ui.Words("저 호랑이,\n천 장 맞지?",77,94,284,165,47,charcoal,lettering:lettering,rotation:3);
            if(time>=.78f) {
                ui.Balloon(407,163,417,211,649,459);
                ui.Words("999장.\n한 장 어디 갔지?",426,167,379,192,44,charcoal,lettering:lettering);
            }
            if(time>=EnrollAt) {
                if(!candyChime) { candyChime=true; Tone(3); }
                ui.Balloon(826,38,385,253,1000,370,true);
                ui.Words("한 판 더\n뛰면 되지!",871,52,295,209,57,charcoal,lettering:lettering,rotation:6);
            }
            if(time>=ConditionAt) {
                ui.Balloon(1237,79,304,148,1343,337);
                ui.Words("맛있냐?",1250,78,278,145,50,charcoal,lettering:lettering,rotation:-2);
            }
            Button("continue",afterStory==Page.Book?"도감으로":"Enter   캐릭터 선택",1290,805,271,65,Sun,26);
        }

        static readonly string[] Neighbors={Roster.Beasts[0],Roster.Beasts[1],Roster.Beasts[2],"까랑"};
        static readonly string[] Roles={"매표소 토큰 교환기","범퍼카장 디제이","1,000장짜리 경품","폐장 방송 담당"};
        static readonly string[] Profiles={
            "매표소 셔터가 내려가면 슬금슬금 걸어 나온다. 꿀꺽통을 거꾸로 들면 여름 내내 넣은 토큰 소리가 난다.",
            "범퍼카 한 대에 스피커를 여섯 개 달았다. 한 번 들이받고 나면 꼭 박자에 맞춰 한 번 더 들이받는다.",
            "폐장조가 자기를 베개로 쓸 거라는 얘기를 들었다. 바다 보이는 뽑기 기계에서 나갈 생각은 없다.",
            "폐장 안내를 하다 마이크를 켜 놓고 판을 벌였다. 누가 친구한테 한 방 먹이면 꼭 다시 틀어 준다."
        };
        static readonly string[] Customs={
            "앞면은 아군, 뒷면은 꿀꺽통이 맞습니다.",
            "두 번 공격합니다. 대상은 매번 달라질 수 있습니다.",
            "결정타가 아니면 반대편이 피해만큼 회복합니다.",
            "제일 좋아하는 장면은 결승에서 터진 자폭."
        };
        static readonly string[] Bonds={
            "보리가 표를 세는 동안 옆에서 자꾸 다른 숫자를 부른다.",
            "사탕 껍질은 들킬까 봐 건우 주머니에 넣었다.",
            "해나가 매점에 오면 표부터 앞치마에 챙긴다.",
            "건우가 코를 골면 귓가에 호루라기를 분다."
        };

        void Book()
        {
            Title("캐릭터 도감",
                market?"파도랜드":"폐장조",
                market?"까랑이 제안한 마지막 게임. 세 판 이기면 표 한 장을 준대. 문제는 경품이 직접 뛴다는 거야.":
                Roster.Story[0]+"   "+Roster.Story[1]);
            ui.Box(72,290,682,435,market?Sun:Colors[book],44);
            ui.Box(89,308,645,400,Milk,39);
            if(!market || book!=3) ui.Oval(409,652,410,47,Ink,0,.15f);
            if(!market) ui.Crew(book,0,410,672,395);
            else if(book==3) ui.Art("Broadcast",0,204,299,402,394);
            else if(book==2) ui.Actor("Plush",3,412,681,415,true);
            else ui.Actor("Rivals",book*2,411,663,376);
            ui.Box(99,615,95,61,Ink,12);
            ui.Words((book+1)+" / 4",99,614,95,61,22);
            string name=market?Neighbors[book]:Roster.Names[book];
            string job=market?Roles[book]:Roster.Jobs[book];
            string reply=!market?Roster.Blunders[book]:book==3?"방금 거, 한 번 더 볼까요?":Roster.Taunts[book];
            ui.Words(name+"   /   "+job,793,281,745,75,38,Sun,TextAnchor.MiddleLeft);
            ui.Words(market?Profiles[book]:Roster.Bios[book],796,365,697,91,25,White,TextAnchor.UpperLeft,0,1,false);
            ui.Words("“"+reply+"”",793,461,730,66,28,Aqua,TextAnchor.MiddleLeft);
            ui.Box(794,552,695,3,Slate);
            string badge=market?(book==3?"생중계    /    관람차 꼭대기":Roster.Rounds[book]+"    /    "+Roster.Streets[book]):"특기    /    "+Roster.Tricks[book];
            ui.Words(badge,797,569,718,58,31,Sun,TextAnchor.MiddleLeft);
            ui.Words(market?Customs[book]:"버릇    /    "+Bonds[book],797,637,729,52,23,Milk,TextAnchor.MiddleLeft);
            Button("bookPrev","이전 인물",87,766,205,67,White,24);
            Button("bookNext","다음 인물",308,766,205,67,Milk,24);
            Button("market",market?"폐장조":"파도랜드",535,766,251,67,Milk,24);
            Button("album",AlbumTitle,808,766,339,67,Milk,24);
            Button("shelf","F   저장한 장면",898,55,303,62,Milk,24);
            Button("origin","오프닝 다시 보기",1235,55,260,62,Milk,24);
            Button("back","뒤로",1250,766,256,67,Milk,26);
        }

        bool fixedCamera;
        bool CameraMoves => feedback>0 && !fixedCamera;
        string CameraKey => ProfileKey("fixed-camera");
        void ReadCamera() => fixedCamera=PlayerPrefs.GetInt(CameraKey,0)==1;
        void SetCamera(bool locked)
        {
            fixedCamera=locked;
            PlayerPrefs.SetInt(CameraKey,locked?1:0);
        }
        string FeedbackText => feedback==0?"화면 흔들림 끔  ·  섬광 끔":
            fixedCamera?(feedback==1?"카메라 고정  ·  화면 효과 약하게":"카메라 고정  ·  화면 효과 화려하게"):
            feedback==1?"화면 흔들림 약하게  ·  섬광 약하게":"화면 효과 화려하게  ·  흔들림 켬";

        bool leavingRun;
        bool CanRetire => menu && (network
            ? page==Page.Game && room!=null && game!=null
            : OnNight && !Trip.IsRehearsal && game.Phase!=Phase.Result && sample==null);

        void SetFeedback(int value)
        {
            feedback=value;
            PlayerPrefs.SetInt("festival.feedback",feedback);
            if(!menu && !Tutoring) Say(FeedbackText);
        }

        void RetirePrompt()
        {
            ui.Badge(313,232,974,448,Ink,36);
            ui.Badge(314,221,969,440,Milk,36);
            if(ShowMenuClock) {
                ui.Box(376,248,651,66,Indigo,11);
                MenuClock(396,250);
            } else {
                ui.Box(376,262,217,52,Indigo,11);
                string tag=network?(Hosting?"인터넷 방장":"친구와 함께"):"모험   "+(Trip.Leg+1)+" / 6";
                ui.Words(tag,380,263,207,48,25,White);
            }
            string title=!network?"모험을 종료할까요?":Hosting?"방을 닫을까요?":"방에서 나갈까요?";
            string message=!network?"종료하면 이 모험을 이어서 할 수 없습니다.":
                Hosting?"모든 참가자가 나가고 방 코드가 만료됩니다.":"나가면 이 경기로 돌아올 수 없습니다.";
            ui.Words(title,376,324,777,90,49,Ink,Left);
            ui.Words(message,376,414,822,56,30,Indigo,Left);
#if FESTIVAL_PROBE
            leaveMessage=ui.LastDropText;
#endif
            ui.Portrait(false,game.Players[me].Hero,1044,258,150,false);
            Button("pause",game.Phase==Phase.Result?"Esc    결과로":"Esc    계속하기",412,526,411,86,Sun,31);
            Button("retireRun",!network?"모험 종료":Hosting?"방 닫기":"방 나가기",876,526,302,86,Chili,28);
        }

        void SettingKey(int x,int y,string key,string action)
        {
            ui.Box(x,y,124,55,Indigo,8);
            ui.Words(key,x+6,y-1,112,54,25,White);
            ui.Words(action,x+142,y-1,126,54,25,Milk,Left);
        }

        void TurnControlsGuide()
        {
            SettingKey(157,312,TurnKey(0),"휘두르기");
            SettingKey(449,312,dodgeKey,"점프");
            SettingKey(157,382,dashKey,"돌진");
            SettingKey(449,382,slamKey,"내려찍기");
            ui.Words(FreeArrows?"← →  미리 보기      Enter  선택":"마우스 클릭 또는 단축키로 선택",160,446,553,52,24,Aqua,Left);
            ui.Box(160,503,550,3,Indigo);
            SettingKey(157,521,"F2","전투 정보");
            SettingKey(449,521,"F3","자동 선택");
            GuideRow(589,moveKey,"결과를 볼 때 무작위 이동");
            GuideRow(656,cheerKeys,"웃음 · 사과 · 칭찬 · 억울");
            GuideRow(723,historyHint,OnNight?"장비와 전투 기록":"도장과 전투 기록");
        }

        void EffectOption(string id,string title,float x,float y,float width,bool selected)
        {
            bool hot=Area(id,x,y,width,56);
            if(hot) ui.Box(x-4,y-4,width+8,64,Aqua,9);
            ui.Box(x,y,width,56,selected?Aqua:hot?Milk:Indigo,7);
            ui.Words(title,x+4,y-2,width-8,55,23,hot||selected?Ink:White);
            if(selected) ui.Box(x+21,y+48,width-42,5,Ink,2);
        }

        void EffectButtons()
        {
            ui.Words("V   화면 효과",804,439,198,56,23,Milk,Left);
            EffectOption("fxFull","화려하게",1014,439,127,feedback==2);
            EffectOption("fxLow","약하게",1152,439,127,feedback==1);
            EffectOption("fxOff","끔",1290,439,127,feedback==0);
            ui.Words("전투 카메라",804,508,198,56,23,Milk,Left);
            EffectOption("camAuto","효과에 맞춤",1014,508,196,!fixedCamera);
            EffectOption("camFixed","고정",1221,508,196,fixedCamera);
        }


        bool ShowMenuClock => network && page==Page.Game && game?.Picking==true;

        void MenuClock(float x,float y)
        {
            string state=PanelClock(out bool due);
            var turn=game.Turn;
            int color=due?(turn.Seconds<=3?Coral:Sun):Aqua;
            ui.Words("온라인   ·   "+turn.Number+"턴",x,y,225,62,26,Milk,Left);
            ui.Words(state,x+232,y,391,62,30,color,Left);
#if FESTIVAL_PROBE
            menuClockText=ui.LastDropText;
            menuClockColor=color;
#endif
        }

        // Keep timers and the default resume action visible. F1 still
        // reaches the full controls and mixer in one press.
        bool PauseCard => menu && page==Page.Game && game?.Turn!=null &&
            !detailedBattle && !showGuide && !leavingRun && !keyEditor && sample==null;

        void PauseChoices()
        {
            Paper(423,198,754,524,Milk,25);
            ui.Box(433,208,734,504,Ink,24);
            if(ShowMenuClock) MenuClock(489,242);
            else ui.Words(PauseTitle,
                465,229,670,83,network?33:43,Milk);

            Button("pause",game.Phase==Phase.Result?"Esc    결과로 돌아가기":"Esc    경기 계속",490,334,620,86,Sun,33);
            if(TurnFight) {
                Button("turnAuto",automatic?"F3    자동 선택 끄기":"F3    자동 선택 켜기",
                    490,456,SpeedControl?347:620,70,automatic?Aqua:Indigo,26);
                if(SpeedControl) Button("turnPace","재생 속도    "+PaceLabel(soloSpeed)+"  ›",850,456,260,70,Indigo,25);
            }
            Dashes(489,570,620,Indigo);
            Button("settings","F1    조작과 설정",490,623,335,65,Milk,26);
            // Keep the entire exit target away from both confirmation choices.
            Button(PracticeMenu?"nightReturn":"exit",LeaveLabel,840,623,270,65,Indigo,25);
        }

        bool PracticeMenu => !network && OnNight && Trip.IsRehearsal;
        string PauseTitle => game?.Phase==Phase.Result?"경기 종료":network?"온라인 경기는 계속 진행됩니다":"일시 정지";
        string LeaveLabel => PracticeMenu?Trip.IsStreetTrial?"구역 선택":"모험 메뉴":
            network?ExitLabel:CanRetire?"모험 종료":"메인 메뉴";

        void Overlay()
        {
            ui.Box(0,0,1600,900,Ink,0,.79f);
            if(leavingRun && CanRetire) { RetirePrompt(); return; }
            if(PauseCard) { PauseChoices(); return; }
            bool home=page==Page.Home;
            if(home && !showGuide) {
                ui.Badge(456,286,688,328,Milk,28);
                ui.Words("게임을 종료할까요?",470,350,653,85,44,Ink);
                Button("pause","취소",544,493,227,72,Sun,27);
                Button("quit","게임 종료",802,493,230,72,Chili,26);
                return;
            }
            ui.Box(93,83,1414,745,Ink,25);
            ui.Box(91,75,1414,745,Milk,25);
            ui.Box(97,81,1402,733,Ink,23);
            ui.Badge(157,121,238,58,Sun);
            ui.Words("조작과 설정",155,117,242,61,29,Ink);
            bool cards=TurnControls;
            if(ShowMenuClock) MenuClock(426,116);
            else if(!home) ui.Words(PauseTitle,
                426,112,686,70,31,White,Left);
            ui.Box(152,211,1292,4,Indigo);
            ui.Words("조작",163,230,124,66,32,Aqua,TextAnchor.MiddleLeft);
            if(cards) TurnControlsGuide();
            else {
                GuideRow(311,moveKey,"뽑힌 방향으로 이동");
                GuideRow(382,attackKey,"공격 시도");
                GuideRow(453,dodgeKey,"회피 시도");
                GuideRow(524,dashKey+"  /  "+slamKey,"파고들기  /  내려찍기");
                GuideRow(595,cheerKeys,"웃음 · 사과 · 칭찬 · 억울");
                GuideRow(666,historyHint,OnNight?"장비와 전투 기록":"도장과 전투 기록");
            }
            ui.Box(744,251,4,506,Indigo);
            ui.Words("소리와 화면",805,230,346,66,32,Aqua,TextAnchor.MiddleLeft);
            // Default selection stays on the safe way out.
            Button("pause",home?"Esc    돌아가기":game?.Phase==Phase.Result?"Esc   결과로":"Esc   경기 계속",799,674,home?618:298,76,Sun,29);
            if(!home) Button(PracticeMenu?"nightReturn":"exit",LeaveLabel,1117,674,300,76,Chili,26);
            Button("mute",silent?"M   소리 켜기":"M   음소거",1194,234,228,57,silent?Sun:White,21);
            VolumeRow(0,"music","배경 음악",musicLevel);
            VolumeRow(1,"effects","효과음",effectsLevel);
            EffectButtons();
            ui.Words(cards?"선택 화면 표시":"왼쪽 아래",804,577,198,56,23,Milk,Left);
            EffectOption("trayResults",cards?"직전 결과":"최근 행동",1014,577,196,showHands);
            EffectOption("traySetup",!cards?"조작키":home?"특성·손패":OnNight?"손패":"특성",1221,577,196,!showHands);
            Button("screen",Screen.fullScreen?"F11    창 모드로":"F11    전체 화면으로",1132,120,291,60,Milk,22);
            Button("keyEdit","키 바꾸기",274,234,179,57,Sun,23);
            Button("coach",GuideLabel,472,234,227,57,coaching?Aqua:Milk,22);
        }

        void GuideRow(int y,string key,string action)
        {
            ui.Box(160,y,189,54,Indigo,7);
            ui.Words(key,162,y-1,185,54,24,White);
            ui.Words(action,373,y-1,370,54,24,Milk,TextAnchor.MiddleLeft);
        }

        // The entire row between the buttons accepts a press, including
        // the gaps between bars. Keyboard focus stays on minus and plus.
        int volumeDrag=-1;
        const int BarStep=21;
        static Rect VolumeTrack(int row) => new Rect(1022,305+67*row,222,55);
        bool MixerOpen => menu && !keyEditor && !leavingRun && options.Exists(o=>o.Id=="mute");

        bool StartVolume(Vector2 pos)
        {
            if(!MixerOpen) return false;
            for(int row=0;row<2;row++) {
                if(!VolumeTrack(row).Contains(pos)) continue;
                volumeDrag=row;
                DragVolume(pos,true);
                return true;
            }
            return false;
        }

        void DragVolume(Vector2 pos,bool held)
        {
            if(volumeDrag<0) return;
            if(!MixerOpen || !held) {
                if(volumeDrag==1 && MixerOpen) Tone(0);
                volumeDrag=-1;
                return;
            }
            float left=VolumeTrack(volumeDrag).x;
            int level=Mathf.Clamp(Mathf.FloorToInt((pos.x-left+10)/BarStep),0,10);
            if(level==(volumeDrag==0?musicLevel:effectsLevel)) return;
            if(volumeDrag==0) musicLevel=level;
            else effectsLevel=level;
            ApplyMix(false);
        }

        void VolumeRow(int row,string id,string label,int value)
        {
            var bar=VolumeTrack(row);
            bool hot=volumeDrag==row || (volumeDrag<0 && focusMouse && bar.Contains(previousMouse));
            float y=bar.y;
            ui.Words(label,802,y,137,53,23,White,Left);
            Button(id+"Down","-",949,y,71,55,White,31,value>0);
            for(int i=0;i<10;i++) {
                int tint=i<value?(silent?Slate:hot?Sun:Aqua):Indigo;
                ui.Box(bar.x+12+BarStep*i,y+(hot?10:15),16,hot?36:26,tint,2);
            }
            ui.Words((value*10)+"%",1246,y-1,86,57,22,silent?Slate:hot?Sun:White);
            Button(id+"Up","+",1346,y,74,55,White,31,value<10);
        }
    }
}

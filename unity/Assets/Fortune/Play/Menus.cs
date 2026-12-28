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
            // Keep the same three actions under the logo for every visit.
            // Only the initial keyboard focus changes for a new crew member.
            RefreshHomeTimes();
            MainEntry("nightHome","막차 원정","N","혼자 · 2~4인 협동",tourMinutes,63,407,392);
            MainEntry("solo","혼자 빠른 한판","1",FirstShift?"처음엔 여기!":"동료 셋과 출발",soloMinutes,43,502,370);
            MainEntry("multi","친구랑 빠른 한판","2","방 코드 · 2~4인",roomMinutes,23,597,350);

            // The same buttons stay under the cursor when the extra row opens.
            // Keep collection and demonstration shortcuts live while folded.
            if(homeExtras) {
                ui.Box(-16,696,809,87,Ink,13,.95f);
                Button("book","3    수첩",19,709,144,60,Indigo,23);
                Button("shelf","F    보관함",175,709,160,60,Indigo,23);
                Button("turnFilm","F2   사건 시연",347,709,181,60,Indigo,21);
                ShiftButton(540,709,228,60);
            }
            ui.Box(-16,791,535,85,Ink,13,.92f);
            Button("homeMore",homeExtras?"접기   −":"더 보기   +",19,803,162,60,Indigo,23);
            Button("settings","F1    설정",193,803,155,60,Indigo,23);
            Button("pause","끝내기",360,803,132,60,Indigo,23);
        }

        bool homeExtras;

        void ToggleHomeExtras()
        {
            if((page!=Page.Home && page!=Page.NightHome && page!=Page.Draft) || menu || shiftOpen) return;
            homeExtras=!homeExtras;
            // The fold button follows the same fixed controls as the first extra.
            // Keep the chosen employee when opening settings or closing them.
            focus=page==Page.Home?3:page==Page.Draft?6:2;
            ClearChoices(options);
        }

        bool FirstShift => coaching && !readStory && Notes.Shifts==0;

        int homeLevel=-1;
        SurveyRoute homeTour;
        string tourMinutes,soloMinutes,roomMinutes;

        // F4 uses base-speed samples. Solo always fills three companion seats.
        void RefreshHomeTimes()
        {
            if(shiftLevel==homeLevel && ChosenTour==homeTour) return;
            homeLevel=shiftLevel;
            homeTour=ChosenTour;
            tourMinutes=TravelRange(true);
            roomMinutes=TravelRange(false);
            int seconds=new ShiftSurvey(SurveyRoute.Quick,4,shiftLevel).Seconds;
            soloMinutes="약 "+((seconds+30)/60)+"분";
        }

        void MainEntry(string id,string title,string key,string line,string duration,float x,float y,float width)
        {
            const float h=81;
            bool hot=Area(id,x,y,width,h);
            if(hot) {
                x+=7;
                ui.Box(x-6,y-5,width+12,h+12,Aqua,16);
            }
            ui.Badge(x,y,width,h,hot?Sun:Milk,16);
            ui.Box(x+9,y+5,57,h-10,Ink,13);
            ui.Words(key,x+10,y,53,h-2,25,hot?Sun:White);
            if(id=="multi" && hot && !homeExtras && !menu && !shiftOpen) {
                ui.Badge(23,695,352,57,Ink,9);
                ui.Words("Ctrl+V   방 코드 붙이기",33,694,332,57,24,Aqua);
            }
            bool tour=id=="nightHome";
            ui.Words(title,x+78,y+2,tour?147:width-120,45,30,Ink,TextAnchor.MiddleLeft);
            if(tour) {
                string mode=homeTour==SurveyRoute.Contract?"약관 체험":homeTour==SurveyRoute.Broadcast?"특집 방송":"장비 모으기";
                ui.Words(mode,x+width-162,y+7,113,36,20,Indigo,Right);
#if FESTIVAL_PROBE
                homeTourName=ui.LastDropText;
#endif
            }
            float durationWidth=duration.IndexOf('~')>=0?(tour?98:77):59;
            float clock=x+width-47-durationWidth;
            bool accelerated=soloSpeed>0 && id!="multi";
            ui.Words(line,x+77,y+43,clock-x-(accelerated?104:95),33,20,Indigo,TextAnchor.MiddleLeft);
#if FESTIVAL_PROBE
            int entry=tour?0:id=="solo"?1:2;
            homeCaptions[entry]=ui.LastDropText;
#endif
            if(accelerated) ui.Words("1배",clock-22,y+43,33,33,18,Indigo);
            else SurveyClock(clock,y+60,.76f,Indigo);
            ui.Words(duration,clock+14,y+43,durationWidth,33,20,Indigo,Right);
#if FESTIVAL_PROBE
            homeDurations[entry]=ui.LastDropText;
#endif
            ui.Words("›",x+width-44,y-1,34,47,34,Ink);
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

        void Draft()
        {
            string mode=bossTrial?"보스 연습":!nightMode?"빠른 한판":WaiverOn?"약관 체험":ShowEnabled?"특집 방송":"막차 원정";
            Title(trialZone>=0?"일반전 연습  /  "+NightCatalog.Zone[trialZone]:mode+"   ·   "+Shift.Names[CurrentShift],"누구로 출근할까?",
                trialParade>0?ParadeName(trialParade)+"   /   첫길 퍼레이드 한 경기만 연습해. 수첩에 남지 않아.":
                trialBooth>0?BoothName(trialBooth)+"   /   첫길을 통과한 체력과 장비로 시작해. 연습은 수첩에 남지 않아.":
                trialSign>0?SignName(trialSign)+"   /   앞의 두 길을 통과한 체력과 장비로 시작해. 연습은 수첩에 남지 않아.":
                trialZone>=0?"이 구역에 맞춰 장비를 뽑고 세 길을 통과해. 연습은 근무 수첩에 남지 않아.":
                bossTrial?"동료 셋과 장비 12칸을 뽑고 마지막 보스에 도전해. 연습은 근무 수첩에 남지 않아.":
                nightMode?"한 명을 고르면 동료 셋이 따라와. 장비와 기술은 추첨이야.":
                "네 명이 체력을 같이 써. 누굴 골라도 행동 확률은 같아.");
            for(int hero=0;hero<4;hero++) StaffPass(hero);
            ui.Box(0,739,1600,161,Ink,0,.96f);
            ui.Box(0,739,1600,6,Colors[selected]);
            ui.Badge(70,781,664,72,Milk,13);
            ui.Box(80,786,16,62,Colors[selected],8);
            ui.Words(Roster.Intros[selected],111,777,600,80,40,Ink,lettering:lettering);
            ui.Words("← →   직원 선택",752,777,247,80,26,Aqua);
            string action=bossTrial || trialZone>=0?"빌드 뽑기":nightMode?"원정 출발":Roster.Names[selected]+"로 시작";
            // Don't advertise Enter for starting while it belongs to a
            // different option, including a hovered, unselected employee.
            bool direct=focus==selected || focus==pending.Count;
            Button("start",direct?"Enter   "+action:action,1020,774,317,86,Sun,31);
            Button("back",homeExtras?"뒤로":"Esc  뒤로",1350,774,178,86,Milk,26);
            if(homeExtras) {
                float x=nightMode?740:454;
                ShiftButton(x,51,250,62);
                Button("coach",GuideLabel,x+269,51,272,62,coaching?Aqua:Milk,23);
                if(!nightMode) Button("origin","사연 다시 보기",1014,51,267,62,Milk,24);
            }
            Button("homeMore",homeExtras?"Esc   접기":"더 보기   +",1300,51,223,62,Indigo,25);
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
            Button("continue",afterStory==Page.Book?"수첩으로":"Enter   직원 선택   ›",1290,805,271,65,Sun,26);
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
            "앞면이면 우리 쪽, 뒷면이면 자기 쪽으로 튄다.",
            "두 번째에 누가 맞을지는 첫 번째와 따로 뽑는다.",
            "사탕을 뺏기면 반대편 체력이 찬다.",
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
            Title(market?"수첩  /  파도랜드":"수첩  /  폐장조",
                market?"폐장하면 얘들이 나온다":"한 장은 누가 썼을까?",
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
            ui.Words(market?Customs[book]:Bonds[book],797,637,729,52,23,Milk,TextAnchor.MiddleLeft);
            Button("bookPrev","이전 인물",87,766,205,67,White,24);
            Button("bookNext","다음 인물",308,766,205,67,Aqua,24);
            Button("market",market?"폐장조":"파도랜드",535,766,251,67,Sun,24);
            Button("album",AlbumTitle,808,766,339,67,Milk,24);
            Button("shelf","F   명장면 보관함",898,55,303,62,Aqua,24);
            Button("origin","출전 사연 보기",1235,55,260,62,Milk,24);
            Button("back","돌아가기",1250,766,256,67,Sun,26);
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
            if(!menu) Say(FeedbackText);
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
                string tag=network?(Hosting?"인터넷 방장":"친구와 함께"):"막차 원정   "+(Trip.Leg+1)+" / 6";
                ui.Words(tag,380,263,207,48,25,White);
            }
            string title=!network?"여기서 원정을 끝낼까?":Hosting?"방을 닫을까?":"경기에서 나갈까?";
            string message=!network?"지금 나가면 이번 원정은 이어서 할 수 없어.":
                Hosting?"친구들도 모두 나가고 방 코드가 만료돼.":"지금 나가면 이 경기로 돌아올 수 없어.";
            ui.Words(title,376,324,777,90,49,Ink,Left);
            ui.Words(message,376,414,822,56,30,Indigo,Left);
#if FESTIVAL_PROBE
            leaveMessage=ui.LastDropText;
#endif
            ui.Portrait(false,game.Players[me].Hero,1044,258,150,false);
            Button("pause","Esc    계속하기",412,526,411,86,Sun,31);
            Button("retireRun",!network?"원정 끝내기":Hosting?"방 닫기":"경기 나가기",876,526,302,86,Chili,28);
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
            ui.Words(FreeArrows?"← →  미리 보기      Enter  선택":"동작을 클릭하거나 표시된 키를 눌러.",160,446,553,52,24,Aqua,Left);
            ui.Box(160,503,550,3,Indigo);
            SettingKey(157,521,"F2","확률표");
            SettingKey(449,521,"F3","자동 선택");
            GuideRow(589,moveKey,"결과를 볼 때 무작위 이동");
            GuideRow(656,cheerKeys,"웃음 · 사과 · 칭찬 · 억울");
            GuideRow(723,historyHint,OnNight?"직원증과 전투 기록":"특성과 전투 기록");
        }

        void EffectOption(string id,string title,float x,float y,float width,bool selected)
        {
            bool hot=Area(id,x,y,width,56);
            if(hot) ui.Box(x-4,y-4,width+8,64,Aqua,9);
            ui.Box(x,y,width,56,selected?Sun:hot?Milk:Indigo,7);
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
            else ui.Words(network?"온라인 경기는 계속 진행 중이야":game.Phase==Phase.Result?"경기 종료":"잠시 멈춤",
                465,229,670,83,network?33:43,Milk);

            Button("pause",game.Phase==Phase.Result?"Esc    결과로 돌아가기":"Esc    경기 계속",490,334,620,86,Sun,33);
            if(TurnFight) {
                Button("turnAuto",automatic?"F3    자동 선택 끄기":"F3    자동 선택 켜기",
                    490,456,SpeedControl?347:620,70,automatic?Aqua:Indigo,26);
                if(SpeedControl) Button("turnPace","재생 속도    "+PaceLabel(soloSpeed)+"  ›",850,456,260,70,Indigo,25);
            } else {
                string hint=game.Phase==Phase.Draw?"어떤 동작을 골라도 확률은 같아":"전체 기록에서 이번 경기를 돌아봐.";
                ui.Words(hint,488,451,624,64,27,Aqua);
            }
            Dashes(489,570,620,Indigo);
            Button("settings","F1    조작과 설정",490,623,335,65,Milk,26);
            // Keep the entire exit target away from both confirmation choices.
            Button("exit",LeaveLabel,840,623,270,65,Indigo,25);
        }

        string LeaveLabel => Hosting?"방 닫기":!network && CanRetire?"원정 나가기":"경기 나가기";

        void Overlay()
        {
            ui.Box(0,0,1600,900,Ink,0,.79f);
            if(leavingRun && CanRetire) { RetirePrompt(); return; }
            if(PauseCard) { PauseChoices(); return; }
            bool home=page==Page.Home;
            if(home && !showGuide) {
                ui.Badge(456,286,688,328,Milk,28);
                ui.Words("오늘은 여기까지?",470,326,653,85,44,Ink);
                ui.Words("실력겜을 종료할까?",470,408,653,45,24,Indigo);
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
            else ui.Words(home?"어떤 동작을 골라도 확률은 같아.":network?"온라인 경기는 계속 진행 중이야.":
                cards?"잠시 멈춤  ·  어떤 동작이든 확률은 같아.":"경기를 잠시 멈췄어.",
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
                GuideRow(666,historyHint,OnNight?"직원증과 전투 기록":"특성과 전투 기록");
            }
            ui.Box(744,251,4,506,Indigo);
            ui.Words("소리와 화면",805,230,346,66,32,Aqua,TextAnchor.MiddleLeft);
            // Default selection stays on the safe way out.
            Button("pause",home?"Esc    돌아가기":"Esc   경기 계속",799,674,home?618:298,76,Sun,29);
            if(!home) Button("exit",LeaveLabel,1117,674,300,76,Chili,26);
            Button("mute",silent?"M   소리 켜기":"M   모두 끄기",1194,234,228,57,silent?Sun:White,21);
            VolumeRow(0,"music","배경 음악",musicLevel);
            VolumeRow(1,"effects","효과음",effectsLevel);
            EffectButtons();
            ui.Words(cards?"동작 선택 중":"왼쪽 아래",804,577,198,56,23,Milk,Left);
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

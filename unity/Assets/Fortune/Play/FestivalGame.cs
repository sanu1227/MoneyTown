using System;
using System.Collections.Generic;
using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    public sealed partial class FestivalGame : MonoBehaviour
    {
        public Texture2D[] atlas;
        [HideInInspector] public Vector2Int[] visiblePixels;
        public Font lettering;
        enum Page { Home, Opening, Book, Draft, Connect, Waiting, Lobby, Game, Lost, Shelf, NightHome, Journal, Cinema }
        sealed class Choice
        {
            public string Id;
            public bool Active;
            public Rect Bounds;
        }
        readonly List<Choice> options=new List<Choice>();
        readonly List<Choice> pending=new List<Choice>();
        readonly Stack<Choice> spare=new Stack<Choice>();
        string ParkStoryKey => ProfileKey("after-hours");
        string CrewStoryKey => ProfileKey("closing-crew");
#if FESTIVAL_PROBE
        string LegacyStoryKey => ProfileKey("previous-opening");
#else
        const string LegacyStoryKey="festival.story";
#endif
        Page page,afterStory;
        Board ui;
        int selected,focus,book;
        bool menu,showGuide,silent,network,focusMouse,market,readStory,naming;
        string notice="",edit="";
        float noticeUntil,carry,lastInput=-10,displayAt;
        Vector2 previousMouse;
        int sentRun,lastPhase=-1,lastShot=-1,localVerb,feedback;
        PracticeRound local;
        Frame session,screenView;
        Frame game { get => screenView??session; set => session=value; }
        int me;
#if FESTIVAL_PROBE
        float Clock => walkFrozen?walkClock:tapTick>=0 ? tapTick/(float)Frame.Rate :
            movieFrame>=0 ? movieFrame/(float)MovieFps:Time.unscaledTime;
#else
        float Clock => Time.unscaledTime;
#endif
        int buffered;
        float pressedAt;
        // Allow a guest to animate through a full 100 ms report interval.
        float DisplayRate => network && room!=null?BattlePace.Rate(game,room.Pace):1;
        float ReportWindow => internet && me!=0 ? 2.25f : 1.5f;
        float Present {
            get {
                var s=game;
                if(s==null) return 0;
                if(Tutoring) return s.Now+carry*Frame.Rate;
                if(network && arrivalFlight>0 && screenView==null) return arrivalFlight;
                if(!network && PracticeRate>0) return s.Now+carry*Frame.Rate;
                float elapsed=Mathf.Clamp((Clock-displayAt)*Frame.Rate,0,ReportWindow);
                float rate=DisplayRate;
                return s.Now+(network && screenView==null?RoomContact.Ahead(s,elapsed,rate):elapsed*rate);
            }
        }
        int LiveTick => game!=null?game.Now:0;
        bool InFight => page==Page.Game && game!=null && game.Phase==Phase.Fight;


        void Start()
        {
            Application.targetFrameRate=60;
            Application.runInBackground=true;
            QualitySettings.vSyncCount=0;
            if(Application.isBatchMode) AudioListener.volume=0;
            ui=new Board(transform,this);
            previousMouse=ui.Pointer();
            feedback=Mathf.Clamp(PlayerPrefs.GetInt("festival.feedback",2),0,2);
            PrimeStrike();
            BuildSounds();

            Go(Page.Home);
            StartChecks();
            readStory=readStory || PlayerPrefs.GetInt(CrewStoryKey,0)==1;
            ReadAlbum();
            ReadNight();
            ReadCoach();
            ReadCamera();
            showHands=PlayerPrefs.GetInt(HandsKey,1)!=0;
            ReadControls();
            Debug.Log("SILLYEOK_READY art="+atlas.Length+" version="+Application.version);
        }
        void OnDestroy()
        {
#if FESTIVAL_PROBE
            CancelForecasts();
#endif
            ui?.Release(); DropNews(); link?.Dispose();
        }

        void Go(Page next)
        {
            // Looking up a discovery must not erase this completed solo run's
            // hit history. A new practice run has already replaced the frame.
            bool keepResult=journalCaller!=null && !network && game?.Phase==Phase.Result &&
                (next==Page.Journal || next==Page.Draft && trialZone>=0 || next==Page.Game && page==Page.Journal);
            if(!keepResult) journalCaller=null;
            if(next==Page.Home || next==Page.Draft && !keepResult) ClearOdds();
            DropNews();
            photoFile=printError=null;
            ClearScreening();
            // A ready prompt or a confirmation to close a room belongs to
            // that lobby / match only. A reconnect has its own status line.
            if(next==Page.Game || next==Page.Lobby) noticeUntil=closeUntil=copiedCodeUntil=0;
            if(next==Page.Lobby) shownReady=visibleRun=-1;
            if(searching && next!=Page.Game && next!=Page.Cinema) CloseSearch();
            page=next;
            homeExtras=false;
            shiftOpen=false;
            if(!keepResult) ClearTurns();
            LeaveNightPanel(next);
            receiptOpen=detailsOpen=endingOpen=false;
            readingFocus=slipCaller=null;
            studyOdds=allFirstStamps=false;
            film=null;
            review=null;
            filmCell=markedHit=-1;
            confirmingErase=false;
            swapPlay=null;
            shelfNoteUntil=0;
            bingoOpen=false;
            albumOpen=false;
            if(next==Page.Game) { fresh=0; ClearReactions(); }
            if(next==Page.Draft) pickedAt=-1;
            if(next==Page.Opening) {
                openingAt=Clock;
                candyChime=false;
            }
            focus=0;
            focusMouse=false;
            menu=leavingRun=false;
            pausedResultFocus=null;
            keyEditor=false;
            volumeDrag=-1;
            historyOpen=false;
            showGuide=false;
            inspecting=false;
            edit="";
            ClearChoices(options);
            lastInput=-10;
            localVerb=0;
            buffered=0;
            if(next==Page.Game) {
                arrivalFlight=0;
                roomContact=default;
                contactPace=default;
                returnedContact=armedSkid=-1;
                lastShot=lastHorn=lastBoarding=lastCase=lastBoot=lastSwing=lastCall=lastSpring=lastFall=lastBreak=numberAt=-1;
            }
        }

        void ClearChoices(List<Choice> list)
        {
            foreach(var c in list) spare.Push(c);
            list.Clear();
        }
        void Say(string text)
        {
            notice=text;
            noticeUntil=Clock+2.7f;
        }

        void Update()
        {
#if FESTIVAL_PROBE
            if(walkFrozen && !walkRunning) return;
            if(walkFrozen) walkClock+=Time.unscaledDeltaTime;
            if(profiling) BeginSample();
#endif
            ui.Begin();
            UpdateLink();
            UpdateScreening();
            Actions();
            bool activeName=page==Page.Connect && edit=="nick";
            naming=activeName;
            var inputMode=naming || Finding?IMECompositionMode.On:page==Page.Connect?IMECompositionMode.Off:IMECompositionMode.Auto;
            if(Input.imeCompositionMode!=inputMode) Input.imeCompositionMode=inputMode;
            if(Finding) Input.compositionCursorPos=new Vector2(Screen.width*.5f+(-465+25*finder.Query.Length)*ui.Scale,Screen.height*.5f-340*ui.Scale);
            else if(naming) Input.compositionCursorPos=new Vector2(Screen.width*.5f+271*ui.Scale,Screen.height*.5f-276*ui.Scale);
            if(page==Page.Game) {
                if(Tutoring) AdvanceTutorial(Time.unscaledDeltaTime);
                else { Advance(); AdvanceTurns(); }
                if(game!=null) {
                    turnJournal.Observe(game);
                    handRecall.Observe(game);
                }
            }
            Soundtrack();
            if(!KeepResults()) PaintPage();
#if FESTIVAL_PROBE
            if(profiling) EndSample();
#endif
        }

        // A solo odds sheet covers the whole canvas and holds the match.
        // Live rooms keep drawing underneath so their sound and clock continue.
        bool SoloGuide => turnGuide && !network && page==Page.Game &&
            (game.Phase==Phase.Draw || game.Phase==Phase.Fight);

        void PaintPage()
        {
#if FESTIVAL_PROBE
            // The full-screen solo guide skips the arena pass entirely.
            stampUnderFoot=-1;
#endif
            // A repaint can return the prize graphic to the shared pool.
            prizeTicket=null;
            workSubject=-1;
            if(ComicOpen) DrawComic();
            else if(albumOpen) Album();
            else switch(page) {
                case Page.Home: Home(); break;
                case Page.NightHome: Departure(); break;
                case Page.Cinema: TurnCinema(); break;
                case Page.Journal: DrawJournal(); break;
                case Page.Opening: Opening(); break;
                case Page.Book: Book(); break;
                case Page.Shelf: DrawShelf(); break;
                case Page.Draft: Draft(); break;
                case Page.Connect: Connect(); break;
                case Page.Waiting: case Page.Lost: Signal(); break;
                case Page.Lobby: Lobby(); break;
                case Page.Game: if(!SoloGuide) DrawMatch(); break;
            }
            if(shiftOpen) { ClearChoices(pending); ShiftSheet(); }
            if(turnGuide) {
                ClearChoices(pending);
                TurnGuide();
            }
            if(menu) {
                ClearChoices(pending);
                if(keyEditor) ControlSheet();
                else Overlay();
            }
            RoomStatus();
            if(Clock<noticeUntil && (page!=Page.Lobby || menu || shiftOpen)) {
                ui.Badge(420,800,760,62,Sun,15);
                ui.Words(notice,440,801,720,58,25,Ink);
            }
            if(readingFocus!=null) RestoreReadingFocus();
            if(focus>=pending.Count) focus=0;
            ClearChoices(options);
            options.AddRange(pending);
            pending.Clear();
            ui.End();
        }

        void Actions()
        {
            Vector2 pos=ui.Pointer();
#if FESTIVAL_PROBE
            // The hidden crowd probe supplies every move and result click.
            // A real Escape or gamepad press must not open a menu over it.
            if(kind=="crowd") return;
            if(ticketPointer.HasValue) pos=ticketPointer.Value;
#endif
            if((pos-previousMouse).sqrMagnitude>1) focusMouse=true;
            previousMouse=pos;
            if(volumeDrag>=0) DragVolume(pos,Input.GetMouseButton(0));
            if(leavingRun && CanRetire) {
                if(Down(KeyCode.Escape) || Down(KeyCode.F1) || Down(KeyCode.JoystickButton1)) Toggle();
                else Navigate(pos,false);
                return;
            }
            if(keyEditor) { EditControls(pos); return; }
            if(PauseCard && TurnFight && Down(KeyCode.F3)) { Activate("turnAuto"); return; }
            if(Input.GetKeyDown(KeyCode.F11)) ToggleScreen();
            if(Tutoring) {
                if(!TutorialKeys(Down) && Input.GetMouseButtonDown(0)) ClickOption(pos);
                return;
            }
            if(ShiftKeys(pos)) return;
            if(ShowingPrint) { NewsKeys(pos); return; }
            // On the release frame the retained choices still belong to the
            // record panel. Enter must never trigger its background pause.
            if(TurnFight && !OnNight && historyOpen && !keys.ToggleHistory && !Held(keys[FightKeys.History])) {
                historyOpen=false;
                ClearChoices(options);
            }
            if(TurnKeys(pos)) return;
            if(NightKeys(pos)) return;
            if(!OnNight && EndingKeys(pos)) return;
            if(ViewKeys(Down)) return;
            if(TitlePaste(Down,Held,()=>GUIUtility.systemCopyBuffer)) return;
            if(HomeNumber(Down)) return;
            if(Input.GetKeyDown(KeyCode.T) && !albumOpen && !bingoOpen && film==null &&
                (menu?(page==Page.Game || showGuide):(page==Page.Draft || InFight ||
                page==Page.Game && game!=null && game.Phase==Phase.Draw))) {
                Activate("coach");
                if(!menu && TurnFight && game.Picking) coachNoticeUntil=Clock+1.4f;
                return;
            }
            if(Input.GetKeyDown(KeyCode.F1) && !albumOpen && !bingoOpen && !receiptOpen && film==null && (page==Page.Home || page==Page.Game)) {
                Activate("settings");
                return;
            }
            if(CanRead && Input.GetKeyDown(KeyCode.Space)) { Activate(network?"readReady":"skip"); return; }
            if(!OnNight && CanInspect && Input.GetKeyDown(KeyCode.P)) { Activate("oddsMore"); return; }
            if(CanRead && Input.GetKeyDown(KeyCode.R)) { Activate("readMore"); return; }
            if(page==Page.Opening && (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Escape))) {
                Activate("continue");
                return;
            }
            if(Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.JoystickButton1)) {
                if(edit!="") { edit=""; return; }
                if(historyOpen && keys.ToggleHistory && InFight) { historyOpen=false; return; }
                if(page==Page.Lost && recovery.Queued) { CancelRecovery(); return; }
                if(albumOpen) { Activate("closeAlbum"); return; }
                if(bingoOpen) { Activate("closeBingo"); return; }
                if(detailsOpen && CanInspect) { Activate("oddsMore"); return; }
                if(receiptOpen && film==null) { Activate("closeSlip"); return; }
                if(confirmingErase) { Activate("keepFilm"); return; }
                if(swapPlay!=null) { Activate("cancelSwap"); return; }
                if(film!=null) { Activate(Watching?"exitShow":"return"); return; }
                if(page==Page.Shelf) { Activate("leaveShelf"); return; }
                if(homeExtras && !menu) { Activate("homeMore"); return; }
                if(page==Page.Game || page==Page.Home || menu) { Toggle(); return; }
                if(page==Page.Lobby || page==Page.Waiting || page==Page.Lost) RequestExit();
                else if(page==Page.Connect) ExitRoom();
                else Go(Page.Home);
                return;
            }
            bool typing=edit!="";
            if(!typing && CopyChord(Down,Held)) {
                Activate("copy");
                return;
            }
            if(!typing && page==Page.Connect && Input.GetKeyDown(KeyCode.V) &&
                (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl))) {
                OnlineAction("paste");
                return;
            }
            if(!typing && page==Page.Connect && internet && !Held(KeyCode.LeftAlt) && !Held(KeyCode.RightAlt)) {
                bool ctrl=Held(KeyCode.LeftControl) || Held(KeyCode.RightControl);
                if(ctrl?Down(KeyCode.A) && SelectAllInvite():DirectInvite(Input.inputString)) return;
            }
            if(!OnNight && !menu && !albumOpen && film==null && page==Page.Game && game!=null && game.Phase==Phase.Result &&
               !receiptOpen && HasCard && Input.GetKeyDown(KeyCode.B)) { Activate(bingoOpen?"closeBingo":"bingo"); return; }
            if(!OnNight && ReceiptKeys()) return;
            if(!menu && !albumOpen && Watching) {
                for(int i=0;i<Roster.Cheers.Length;i++)
                    if(Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1+i))) { CheerFilm(i+1); return; }
            }
            if(!menu && !albumOpen && Input.GetKeyDown(KeyCode.F) && (page==Page.Home || page==Page.Book)) {
                Activate("shelf");
                return;
            }
            if(page==Page.Shelf && film==null) {
                if(Input.GetKeyDown(KeyCode.PageUp)) { FlipShelf(shelfPage-1); return; }
                if(Input.GetKeyDown(KeyCode.PageDown)) { FlipShelf(shelfPage+1); return; }
                for(int i=0;i<PerLeaf;i++) if(Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1+i))) {
                    PlaySaved(i);
                    return;
                }
            }
            if(swapPlay!=null) {
                if(Input.GetKeyDown(KeyCode.LeftArrow)) { SwapSelection(-1); return; }
                if(Input.GetKeyDown(KeyCode.RightArrow)) { SwapSelection(1); return; }
            }
            if(!menu && !albumOpen && !Watching && !confirmingErase && swapPlay==null && film!=null) {
                if(Input.GetKeyDown(KeyCode.C)) { Activate("newspaper"); return; }
                if(page==Page.Game && Input.GetKeyDown(KeyCode.F)) { Activate("storeFilm"); return; }
                if(page==Page.Shelf && Input.GetKeyDown(KeyCode.Delete)) { Activate("askErase"); return; }
                if(Input.GetKeyDown(KeyCode.R)) { Activate("repeat"); return; }
                if(Input.GetKeyDown(KeyCode.Space)) { Activate("hold"); return; }
                if(Input.GetKeyDown(KeyCode.LeftArrow)) { SeekFilm(FilmIndex-1); return; }
                if(Input.GetKeyDown(KeyCode.RightArrow)) { SeekFilm(FilmIndex+1); return; }
            }
            if(!OnNight && !menu && !albumOpen && !Watching && swapPlay==null && page==Page.Game && game!=null && game.Phase==Phase.Result) {
                if(Input.GetKeyDown(KeyCode.G)) {
                    if(Invited) AcceptFilm();
                    else OfferFilm();
                    return;
                }
                if(film==null && !receiptOpen && !bingoOpen &&
                    (Down(KeyCode.Alpha0) || Down(KeyCode.Keypad0) || Down(KeyCode.O))) {
                    Activate("lastPlay"); return;
                }
                bool squares=bingoOpen || filmCell>=0;
                int count=receiptOpen && film==null?0:squares?Bingo.Count:game.Moments.Count;
                for(int i=0;i<count;i++) if(Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1+i))) {
                    if(squares && Bingo.Replay(game,i,out _)==null) return;
                    Activate((squares?"stamp":"film")+i);
                    return;
                }
            }
            if(typing) Typing();
            else if(Input.GetKeyDown(KeyCode.M)) Activate("mute");
            else if(Input.GetKeyDown(KeyCode.V) && (page==Page.Game || menu)) Activate("feedback");
            if(!typing && StaffKeys(Down)) return;
            if(Navigate(pos,typing)) return;
            if(menu || !InFight) { buffered=0; historyOpen=false; return; }
            ReadFightControls(Down,Held);
        }

        static readonly string[] HomeNumbers={"solo","multi","book"};
        bool HomeNumber(Func<KeyCode,bool> down)
        {
            if(page!=Page.Home || menu || shiftOpen || albumOpen || film!=null || keyEditor) return false;
            if(down(KeyCode.T)) { Activate("tutorial"); return true; }
            for(int i=0;i<HomeNumbers.Length;i++) {
                if(!down(KeyCode.Alpha1+i) && !down(KeyCode.Keypad1+i)) continue;
                Activate(HomeNumbers[i]);
                return true;
            }
            return false;
        }

        // Both number rows work from the poster to the employee cards.
        // Only the solo draft previews a different employee on arrow input.
        // A lobby choice can ask a friend to swap and stays explicit.
        bool StaffKeys(Func<KeyCode,bool> down)
        {
            if(menu || shiftOpen || (page!=Page.Draft && page!=Page.Lobby)) return false;
            int hero=-1;
            for(int i=0;i<4;i++) {
                if(!down(KeyCode.Alpha1+i) && !down(KeyCode.Keypad1+i)) continue;
                hero=i; break;
            }
            if(hero<0) {
                if(page!=Page.Draft || focus>=options.Count) return false;
                if(DraftDirection(down)) return true;
                if(focus>=4) return false;
                int direction=down(KeyCode.LeftArrow)?-1:down(KeyCode.RightArrow)?1:0;
                if(direction==0) return false;
                hero=(selected+direction+4)%4;
            }
            if(page==Page.Draft) focusMouse=false;
            Activate((page==Page.Draft?"hero":"pick")+hero);
            return true;
        }

        static bool IsDraftTab(string id) => id=="draftCurrent" || id=="nightSwitch";

        // The employee row, mode switch and footer are separate rows.
        // Visiting another row must never change the selected employee.
        bool DraftDirection(Func<KeyCode,bool> down)
        {
            bool up=down(KeyCode.UpArrow),below=down(KeyCode.DownArrow);
            string id=options[focus].Id;
            string row="hero"+selected;
            string above=RehearsalDraft?"homeMore":"draftCurrent";
            string target=null;
            if(IsDraftTab(id) && (down(KeyCode.LeftArrow) || down(KeyCode.RightArrow)))
                target=down(KeyCode.RightArrow)==nightMode?"draftCurrent":"nightSwitch";
            else if(!up && !below && !down(KeyCode.Tab)) return false;
            else if(focus<4) target=up?above:"start";
            else if(id=="start" || id=="back") {
                if(up) target=row;
                else if(below) target="homeMore";
            } else if(IsDraftTab(id) && (up || below)) target=up?"homeMore":row;
            else if(id=="homeMore" && !up) target=below && !RehearsalDraft?above:row;
            if(target==null) return false;
            int index=options.FindIndex(o=>o.Active && o.Id==target);
            if(index<0) return false;
            focusMouse=false;
            focus=index;
            Tone(0);
            return true;
        }

        void MoveChoice(int step)
        {
            focusMouse=false;
            for(int i=0;i<options.Count;i++) {
                focus=(focus+step+options.Count)%options.Count;
                if(options[focus].Active) break;
            }
            if(page==Page.Draft && !shiftOpen && !menu && focus<4 && options[focus].Id=="hero"+focus) focus=selected;
            Tone(0);
        }

        // During a turn Enter belongs to the tickets. It should never open
        // a background guide or autoplay button as the last pick is revealed.
        bool ChoosingOption => menu || !InFight || tutorial==TutorialStep.Summary || turnGuide || ShowingHistory ||
            OnNight && ReadingNight || SampleFinished || ComicOpen;

        bool Navigate(Vector2 pos,bool typing)
        {
            if(!typing && options.Count>0) {
                int step=0;
                bool choosing=ChoosingOption;
                if(choosing && (Input.GetKeyDown(KeyCode.Tab)||Input.GetKeyDown(KeyCode.RightArrow)||Input.GetKeyDown(KeyCode.DownArrow))) step=1;
                if(choosing && (Input.GetKeyDown(KeyCode.LeftArrow)||Input.GetKeyDown(KeyCode.UpArrow))) step=-1;
                if(step!=0) MoveChoice(step);
                if((choosing || !TurnFight) && focus<options.Count &&
                    (Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.KeypadEnter)||Input.GetKeyDown(KeyCode.JoystickButton0))) {
                    var o=options[focus];
                    if(o.Active) { Confirm(o.Id); return true; }
                }
            }
            return Input.GetMouseButtonDown(0) && ClickOption(pos);
        }

        bool ClickOption(Vector2 pos)
        {
            edit="";
            if(StartVolume(pos)) return true;
            for(int i=options.Count-1;i>=0;i--) if(options[i].Bounds.Contains(pos)) {
                if(options[i].Active) {
                    string id=options[i].Id;
                    Activate(id);
                    if(id=="code" && page==Page.Connect && internet) InviteClick(pos.x);
                }
                return true;
            }
            // Targets are drawn after the vote. Clicking a target or empty
            // floor must not submit the gesture bound to the left button.
            if(!TurnFight || menu) return false;
            if(game.Picking) {
                int owner=keys.Owner(KeyCode.Mouse0);
                if(owner>=FightKeys.Attack && owner<=FightKeys.Slam || owner==FightKeys.ExtraAttack) return true;
                return pos.x<0 || pos.x>=1600 || pos.y<200 || pos.y>=590;
            }
            return pos.x<0 || pos.x>=1600 || pos.y<143 || pos.y>=732;
        }

        void CombatInput(int press,int held)
        {
            if(TurnFight && (game.Between || press>=5)) {
                buffered=0;
                if(press>=5 && game.Picking && !ReadingNight) StampTurn(press);
                return;
            }
            // One tap survives recovery, even if the player releases a movement key.
            // A step must neither replace a deliberate gesture nor refresh its lifetime.
            if(Clock-pressedAt>.42f) buffered=0;
            if(press!=0 && Match.PreferGesture(buffered,press)==press) {
                buffered=press;
                pressedAt=Clock;
            }
            if(buffered!=0) {
                if(TryPlay(buffered)) buffered=0;
            } else if(held!=0) TryPlay(held);
        }

        bool TryPlay(int value)
        {
            if(TurnFight && value>=5) return StampTurn(value);
            if(!InFight || game.Between || menu || Clock-lastInput<Frame.MoveTicks/(float)Frame.Rate) return false;
            if(network) _=link.Command("press",value);
            else if(!local.Press(value)) return false;
            lastInput=Clock;
            localVerb=value;
            if(IsSwing(value)) SwingSound(game.Players[me].Hero,value,PanAt(game.Players[me].X));
            else Tone(1);
            return true;
        }

        void Advance()
        {
            if(!network && !menu && !turnGuide && !ComicOpen && !studyOdds && !nightSheet && local!=null) {
                float budget=Mathf.Min(.25f,Time.unscaledDeltaTime)*PracticeRate;
                int speed=sample==null?soloSpeed:0;
                while(budget>0 && TurnPace.Next(ref budget,ref carry,TurnPace.Rate(game,speed))) {
                    if(SampleFinished || (game.Age>=Reading.Settled && FirstPreview)) { carry=0; break; }
                    local.Tick();
                }
            }
            if(game==null) return;
            if(game.Night!=null) { UpdateNight(); return; }
            int phase=(int)game.Phase;
            if(phase!=lastPhase || game.Stage!=oddsStage) {
                focus=0;
                buffered=0;
                lastPhase=phase;
                if(!receiptOpen) detailsOpen=false;
                if(oddsStage!=game.Stage) StartRound();
                if(game.Phase==Phase.Draw) { fullPreview=detailedBattle; Tone(3); }
                if(game.Phase==Phase.Fight) Tone(4);
                if(game.Phase==Phase.Result) { fullResult=detailedBattle; awardedAt=Clock; Collect(); Tone(game.Won?6:7); }
            }
#if FESTIVAL_PROBE
            UpdateOdds();
#endif
        }

        // Kept separate from the match seed and Unity's visual random stream.
        readonly System.Random difficultyRandom=new System.Random();
        int DrawDifficulty()
        {
#if FESTIVAL_PROBE
            if(probeDifficulty!=null) return probeDifficulty();
#endif
            return difficultyRandom.Next(Shift.Count);
        }
#if FESTIVAL_PROBE
        System.Func<int> probeDifficulty;
#endif

        void Practice(uint seed=0,bool detours=true,bool reroll=false)
        {
            network=false;
            me=selected;
            carry=0;
            uint start=seed!=0?seed:RandomSeed();
            bool turns=true;
#if FESTIVAL_PROBE
            // Older fixed-time quick match reels exercise the supported legacy
            // room rhythm. The turns and expedition probes run the shipping path.
            if(!nightMode && !string.IsNullOrEmpty(kind) && kind!="turns" && !recordingTurns && !marathonTurns) turns=false;
            if(marathonTurns) start=seed=turnRunSeed;
#endif
            // R changes the training loadout (and practice boss) within the
            // current setup. A new run from the result screen gets a new roll.
            if(seed==0 && turns && !reroll) shiftLevel=DrawDifficulty();
            var next=!nightMode?new PracticeRound(start,me,turns:turns,level:shiftLevel):trialZone>=0?
                trialParade>0?PracticeRound.ParadeTrial(start,me,trialZone,trialParade,Notes.Shelf,shiftLevel):
                trialBooth>0?PracticeRound.BoothTrial(start,me,trialZone,trialBooth,Notes.Shelf,shiftLevel):
                trialSign>0?PracticeRound.DetourTrial(start,me,trialZone,trialSign,Notes.Shelf,shiftLevel):
                PracticeRound.RegularStreet(start,me,trialZone,Notes.Shelf,shiftLevel):bossTrial?
                PracticeRound.BossTrial(start,me,trialRoutes.Next(),Notes.Shelf,turns,shiftLevel,fullRules:turns):
                new PracticeRound(start,me,nightRoutes.Next(),Notes.Shelf,turns,shiftLevel,turns && specialShow,waiver:turns && waiverTour,detours:detours);
            if(next==null) { Say(trialBooth>0?"첫길을 넘지 못했어. 한 번 더 뽑아 봐.":"앞의 두 길을 넘지 못했어. 한 번 더 뽑아 봐."); return; }
            ClearOdds();
            local=next;
            game=local.State;
            lastPhase=lastShot=-1;
            displayAt=Clock;
            Go(Page.Game);
            if(OnNight && Trip.CanReroll) studyOdds=true;
        }

        void Confirm(string id)
        {
            Activate(page==Page.Draft && id=="hero"+selected?"start":id);
        }

        bool CanSkip => CanRead && !network && local!=null;
        void SkipReveal()
        {
            if(!CanSkip) return;
            studyOdds=false;
            // Step through the ordinary draw. Stop before the first fighting tick.
            int remaining=game.DrawTicks-game.Age;
            for(int i=0;i<remaining;i++) local.Tick();
            carry=0;
            ClearChoices(options);
        }

        static void ToggleScreen()
        {
            Screen.fullScreenMode=Screen.fullScreen?FullScreenMode.Windowed:FullScreenMode.FullScreenWindow;
        }

        int beforeSettings;

        string pausedResultFocus;
        void Toggle(bool guide=false)
        {
            buffered=0;
            keyEditor=false;
            historyOpen=false;
            // A second press belongs to the screen where it was requested.
            // Opening settings must disarm any outstanding lobby/result exit.
            if(Clock<closeUntil) noticeUntil=0;
            closeUntil=0;
            if(guide && PauseCard) {
                showGuide=true;
                focus=0;
                ClearChoices(options);
                return;
            }
            if(!menu) {
                beforeSettings=focus;
                pausedResultFocus=page==Page.Game && game?.Phase==Phase.Result && (uint)focus<options.Count?
                    options[focus].Id:null;
            }
            menu=!menu;
            volumeDrag=-1;
            leavingRun=false;
            showGuide=menu && guide;
            if(!menu) PlayerPrefs.Save();
            focus=!menu && page==Page.Home?beforeSettings:0;
            if(!menu && pausedResultFocus!=null) {
                ReturnToResult(pausedResultFocus);
                pausedResultFocus=null;
            } else ClearChoices(options);
        }

        void Activate(string id)
        {
            if(Tutoring) { TutorialAction(id); return; }
            if(id=="mute" || id=="effectsUp" || id=="effectsDown" || id=="musicUp" || id=="musicDown") {
                AdjustAudio(id);
                return;
            }
            if(id.StartsWith("shift",StringComparison.Ordinal)) { ShiftAction(id); return; }
            if(id.StartsWith("turn",StringComparison.Ordinal)) { TurnAction(id); return; }
            Tone(0);
            if(id.StartsWith("night",StringComparison.Ordinal)) { NightAction(id); return; }
            if(ShowingPrint) { NewsAction(id); return; }
            if(id=="newspaper") { OpenNews(); return; }
            if(id.StartsWith("clap",StringComparison.Ordinal)) { CheerFilm(1+id[4]-'0'); return; }
            if(id=="offerShow") { OfferFilm(); return; }
            if(id=="joinShow") { AcceptFilm(); return; }
            if(id=="hideShow") { DeclineFilm(); return; }
            if(id=="exitShow") { LeaveFilm(); return; }
            if(Watching) return;
            if(id=="draftCurrent" && page==Page.Draft) { focus=selected; return; }
            if(id=="coach") { ToggleCoach(); return; }
            if(id=="trayResults" || id=="traySetup") { ShowResults(id=="trayResults"); return; }
            if(id.StartsWith("key",StringComparison.Ordinal)) { KeyAction(id); return; }
            if(id.StartsWith("hero",StringComparison.Ordinal)) { PickCrew(id[4]-'0'); focus=selected; return; }
            if(id.StartsWith("pick",StringComparison.Ordinal)) { ChooseHero(id[4]-'0'); return; }
            if(id=="lastPlay") { PlayFinish(); return; }
            if(id.StartsWith("film",StringComparison.Ordinal)) { PlayFilm(id[4]-'0'); return; }
            if(id.StartsWith("stamp",StringComparison.Ordinal)) { OpenStamp(id[5]-'0'); return; }
            if(id.StartsWith("beat",StringComparison.Ordinal)) { SeekFilm(id[4]-'0'); return; }
            if(id.StartsWith("slipWho",StringComparison.Ordinal)) {
                SelectReceipt(receiptOpen?receiptStage:game.Stage,id[7]-'1',id);
                return;
            }
            if(id.StartsWith("slipRound",StringComparison.Ordinal)) {
                SelectReceipt(id[9]-'0',receiptSeat);
                return;
            }
            if(id.StartsWith("saved",StringComparison.Ordinal)) { PlaySaved(id[5]-'0'); return; }
            switch(id) {
                case "multi": nightMode=false; RoomBrowser(true); break;
                case "tutorial": BeginTutorial(false); break;
                case "solo":
                    if(NeedsTutorial) BeginTutorial(true);
                    else EnterSolo();
                    break;
                case "origin": afterStory=page; Go(Page.Opening); break;
                case "continue":
                    if(!readStory) RememberCoach();
                    readStory=true;
                    PlayerPrefs.SetInt(CrewStoryKey,1);
                    Go(afterStory);
                    if(page==Page.Draft) focus=selected;
                    break;
                case "homeMore": ToggleHomeExtras(); break;
                case "book": book=selected; market=false; Go(Page.Book); break;
                case "shelf": BrowseShelf(); break;
                case "storeFilm": StoreFilm(); break;
                case "cancelSwap": AnswerSwap(false); break;
                case "confirmSwap": AnswerSwap(true); break;
                case "prevSwap": SwapSelection(-1); break;
                case "nextSwap": SwapSelection(1); break;
                case "askErase": AskErase(); break;
                case "keepFilm": AnswerErase(false); break;
                case "eraseFilm": AnswerErase(true); break;
                case "leaveShelf": Go(shelfOrigin); break;
                case "prevShelf": FlipShelf(shelfPage-1); break;
                case "nextShelf": FlipShelf(shelfPage+1); break;
                case "album": albumOpen=true; focus=0; ClearChoices(options); break;
                case "ending": ToggleEnding(true); break;
                case "photo": OpenPhoto(); break;
                case "closeEnding": ToggleEnding(false); break;
                case "bingo": bingoOpen=true; focus=0; ClearChoices(options); break;
                case "readSlip": SelectReceipt(game.Stage,me); break;
                case "viewDraw": ChangeForecastView(); break;
                case "oddsMore": ToggleDetails(); break;
                case "closeSlip": receiptOpen=detailsOpen=false; ReturnToResult(slipCaller); slipCaller=null; break;
                case "closeBingo": bingoOpen=false; ReturnToResult("bingo"); break;
                case "closeAlbum": albumOpen=false; fresh=0; ReturnToResult("album"); break;
                case "market": market=!market; book=market?0:selected; break;
                case "bookPrev": book=(book+3)%4;break;
                case "bookNext": book=(book+1)%4;break;
                case "start": Practice(); break;
                case "back":
                    if(page==Page.Connect) ExitRoom();
                    else Go(page==Page.Draft && trialZone>=0?Page.Journal:fromAdventureMenu?Page.NightHome:Page.Home);
                    break;
                case "settings": Toggle(true); break;
                case "screen": ToggleScreen(); break;
                case "skip": SkipReveal(); break;
                case "readMore": ReadLonger(); break;
                case "readReady": AcknowledgeOdds(); break;
                case "feedback": SetFeedback((feedback+2)%3); break;
                case "fxFull": SetFeedback(2); break;
                case "fxLow": SetFeedback(1); break;
                case "fxOff": SetFeedback(0); break;
                case "camAuto": SetCamera(false); break;
                case "camFixed": SetCamera(true); break;
                case "viewResult":
                    if(CanFoldResult) {
                        fullResult=!fullResult;
                        ReturnToResult("viewResult");
                    }
                    break;
                case "again": if(network) Ready(); else Practice(); break;
                case "repeat": StartFilm(film,filmCell,markedHit); break;
                case "hold": ToggleFilm(); break;
                case "return": CloseFilm(); break;
                case "redraft": game=null; local=null; Go(Page.Draft); focus=selected; break;
                case "exit":
                    if(!CanRetire) { RequestExit(); break; }
                    leavingRun=true;
                    focus=0;
                    focusMouse=false;
                    ClearChoices(options);
                    break;
                case "retireRun":
                    if(leavingRun && CanRetire) ExitRoom();
                    break;
                case "quit": Application.Quit(); break;
                case "pause": Toggle(); break;
                default: OnlineAction(id); break;
            }
        }

        bool Area(string id, float x,float y,float w,float h,bool active=true)
        {
            var choice=spare.Count==0 ? new Choice() : spare.Pop();
            choice.Bounds=new Rect(x,y,w,h);
            choice.Id=id;
            choice.Active=active;
            bool hover=active && (focusMouse?choice.Bounds.Contains(previousMouse):
                readingFocus!=null?id==readingFocus:focus==pending.Count);
            if(hover && focusMouse && !menu) focus=pending.Count;
            pending.Add(choice);
            return hover;
        }

        void Button(string id,string text,float x,float y,float w,float h,int color=White,int size=29,bool active=true)
        {
            bool hot=Area(id,x,y,w,h,active) && (focusMouse || !TurnFight || ChoosingOption);
            if(hot) {
                ui.Box(x-6,y-5,w+12,h+13,Aqua,14);
                y-=3;
            }
            ui.Badge(x,y,w,h,active?(hot?Sun:color):Indigo,13);
            ui.Words(text,x+12,y,w-24,h-2,size,!active?Slate:hot?Ink:color==Chili||color==Indigo?White:Ink);
        }
    }
}

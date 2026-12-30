using System;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using C=Sillyeok.NightCatalog;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        NightArchive journal;
        NightRoutes nightRoutes,trialRoutes;
        bool nightMode,nightSheet,nightMore,nightPhoto,bossTrial;
        int nightSeat,nightSlot,nightTab,nightKey=-1,nightPaid,nightPiece=-1,nightUnlock=-1;
        string nightId;
        float nightRetry;
        int journalTab,journalPage,journalItem;
        int trialZone=-1,streetInfo;
#if FESTIVAL_PROBE
        Task<Match.NightOdds.Result> nightTask;
        Match.NightOdds.Result prediction;
#endif
        bool OnNight => page==Page.Game && game?.Night!=null;
        NightState Trip => game.Night;
        NightBook Notes => journal.Book;
        bool ReadingNight => nightSheet || (InFight && historyOpen);
        static uint RandomSeed() => BitConverter.ToUInt32(Guid.NewGuid().ToByteArray(),0);

        void ReadNight()
        {
#if FESTIVAL_PROBE
            string directory=folder??Path.Combine(Application.persistentDataPath,"sandbox");
            if(Arg("night")=="yes" && folder!=null) directory=Path.Combine(folder,kind);
#else
            string directory=Application.persistentDataPath;
#endif
            journal=new NightArchive(directory);
            nightRoutes=new NightRoutes(RandomSeed());
            trialRoutes=new NightRoutes(RandomSeed());
        }
        void LeaveNightPanel(Page next)
        {
            readingFocus=sheetCaller=null;
            ForgetPreview();
            sheetDirectory=nightSheet=comparing=nightMore=false; streetInfo=0;
            if(next==Page.Home) nightMode=fromAdventureMenu=false;
            if(next==Page.NightHome) fromAdventureMenu=true;
            if(next!=Page.Game && next!=Page.Draft) { bossTrial=false; trialZone=-1; trialParade=trialBooth=trialSign=0; }
            if(next==Page.NightHome || next==Page.Home) paradeChoice=boothChoice=signChoice=0;
            if(next==Page.Game) { nightSeat=me; nightSlot=0; nightTab=0; }
            if(next==Page.NightHome || next==Page.Journal) journal?.Reload();
        }
        static readonly string[] NightGrounds={
            "Boardwalk","TokenArcade","PlushDepot","Carousel","Pinball",
            "Lagoon","GlassTunnel","PiratePier","IceCave","RaceBuoys",
            "SnackBar","Backstage","RefundDesk","SortingRoom","Canteen",
            "MirrorHall","HauntedInn","Cinema","ClockTower","Blackout",
            "Parade","Fireworks","Rooftop","Concert","BalloonFair",
            "Daybreak","Ferry","CircleLine","Gondola","Runway",
        };
        static string NightVenue(NightState n) => NightGrounds[n.Zone];

        void UpdateNight()
        {
            var n=Trip;
            if(nightId!=n.Id) {
                if(n.Scored) ClearDiscoveries();
                nightId=n.Id; nightKey=nightPiece=nightUnlock=-1; nightPaid=Notes.Paid(n.Id); nightRetry=0;
                nightPhoto=false; peakSeat=-1; printedPeaks=0;
                duetSheet=false; actLeg=-1;
                ResetStops();
                nightSeat=me; nightSlot=0; nightTab=0; sheetDirectory=false;
            }
            ObserveStops();
            if(nightKey!=n.Key) {
                ForgetPreview();
                nightKey=n.Key; lastHorn=lastBoarding=-1; caseView=-1;
#if FESTIVAL_PROBE
                SetChances(game.Rule);
                CancelForecasts();
                prediction=default;
#endif
                comparing=nightMore=false; streetInfo=0;
                readingFocus=sheetCaller=null;
                gearSeat=me; teamGear=false;
                // The first real trip may follow the short match, where the
                // three-step coach has already finished. A local reader can
                // start now or resume the ordinary timer. No network pause.
                studyOdds=n.CanReroll || (OpeningHand && !network && !automatic &&
                    sample==null && (Notes.Shifts==0 || TeachingTurn && turnTip==0));
#if FESTIVAL_PROBE
                if(game.Phase==Phase.Draw) {
                    // The worker receives a detached, already-public deal only.
                    var opening=new Match.NightOdds(game);
                    var token=ForecastToken;
                    nightTask=Task.Run(()=>opening.Simulate(token),token);
                }
#endif
                if(n.NewReward) nightSlot=DropSlot(n.Key);
            }
#if FESTIVAL_PROBE
            if(nightTask!=null && nightTask.IsCompleted) {
                if(nightTask.Status==TaskStatus.RanToCompletion) {
                    prediction=nightTask.Result;
                }
                else Debug.LogWarning("모험 모의전 계산 실패");
                nightTask=null;
            }
#endif
            if(lastPhase!=(int)game.Phase) {
                ClearChoices(options); focus=buffered=0;
                lastPhase=(int)game.Phase;
                if(!InFight) historyOpen=false;
                if(!nightSheet) sheetDirectory=false;
                if(game.Phase==Phase.Draw) { fullPreview=detailedBattle; Tone(3); }
                if(game.Phase==Phase.Fight) { Tone(4); studyOdds=comparing=nightMore=false; }
                if(game.Phase==Phase.Replay && n.GiftRound) nightSheet=false;
                if(game.Phase==Phase.Result) { fullResult=detailedBattle; awardedAt=Clock; nightSheet=false; Tone(game.Won?6:7); }
            }
#if FESTIVAL_PROBE
            // A film can jump into a later leg of a full recorded campaign.
            // Do not settle the skipped legs in the QA profile.
            if(recordingTurns && (kind=="clip" || kind=="turns")) return;
#endif
            if(n.Scored && n.Settled>nightPaid && Clock>=nightRetry) {
                bool ok=journal.Settle(game,me,out var before);
                if(ok || Notes.Paid(n.Id)>=n.Settled) {
                    nightPaid=n.Settled;
                    if(ok) {
                        int added=Notes.Shelf&~before.Shelf;
                        for(int i=1;i<5;i++) if((added&(1<<i))!=0) nightPiece=i;
                        if((Notes.Badges&~before.Badges)!=0) nightUnlock=n.Kits[me].Main;
                        TallyDiscoveries(before.Stamps);
                    }
                } else {
                    if(nightRetry==0) Say("모험 기록을 저장하지 못했습니다.");
                    nightRetry=Clock+3;
                }
            }
        }

        void NightSheet(bool show,string caller="nightSheet")
        {
            bool result=OnNight && game.Phase==Phase.Result;
            if(result && show && !nightSheet) sheetCaller=caller;
            if(CanRead && !focusMouse) {
                if(show && !nightSheet)
                    sheetCaller=(uint)focus<options.Count?options[focus].Id:null;
                if(!show && nightSheet) {
                    readingFocus=sheetCaller;
                    if(string.IsNullOrEmpty(readingFocus) || readingFocus=="skip" || readingFocus=="readReady")
                        readingFocus=comparing?"nightCompare":"nightSheet";
                }
            }
            tunePanel=false; tuneLeg=tuneMate=-1;
            kickPanel=show && ShoeStreet;
            kickLeg=-1;
            dodgePanel=show && CourtStreet;
            courtLeg=pitcherSeat=-1;
            charmPanel=show && HavePendants && Trip.Boss;
            charmLeg=charmPanel?Trip.Leg:-1;
            drinkPanel=show && !charmPanel && OnNight && Trip.Drinks && Trip.Leg<NightFizz.Legs;
            cupLeg=-1;
            sheetDirectory=false;
            ForgetPreview();
            nightSheet=show; billLeg=-1; stopKey=-1; duetSheet=false; actLeg=-1;
            baseSkillView=false;
            if(historyOpen && !keys.ToggleHistory) suppressHistory=true;
            historyOpen=false;
            if(show) { nightSeat=ShowPeaks && peakSeat>=0?peakSeat:me; nightTab=0; }
            buffered=focus=0;
            if(result && !show) {
                ReturnToResult(sheetCaller??"nightSheet");
                sheetCaller=null;
            } else ClearChoices(options);
        }
        void FlipJournal(int direction)
        {
            if(journalTab==7) { BrowseDiscovery(direction); return; }
            int total=journalTab==1?16:journalTab==2?6:journalTab==4?Math.Max(1,Notes.Wall.Length):journalTab==5?PostCount:journalTab==6?StampTabs.Length:1;
            if(journalTab==6) { OpenStamps((journalPage+direction+total)%total); return; }
            journalPage=(journalPage+direction+total)%total;
            streetInfo=0; journalItem=journalTab==2?AttractionColumn:0;
            ClearChoices(options); focus=0;
        }
        bool NightKeys(Vector2 pos)
        {
            if(menu) return false;
            bool back=Down(KeyCode.Escape) || Down(KeyCode.JoystickButton1);
            if(page==Page.Home && !albumOpen && film==null && Down(KeyCode.N)) { Activate("nightHome"); return true; }
            if(page==Page.Journal) {
                if(journalTab==2 && (Down(KeyCode.A) || back && paradeChoice!=0)) {
                    Activate("nightParades"); return true;
                }
                if(journalTab==2 && (Down(KeyCode.B) || back && boothChoice!=0)) {
                    Activate("nightBooths"); return true;
                }
                if(journalTab==2 && (Down(KeyCode.D) || back && signChoice!=0)) {
                    Activate("nightDetours"); return true;
                }
                if(back) { Activate("nightHome"); return true; }
                if(Down(KeyCode.PageDown) || Down(KeyCode.PageUp)) {
                    FlipJournal(Down(KeyCode.PageDown)?1:-1); return true;
                }
                if(journalTab==7 && journalPage==CrewMemory.Tune &&
                    (Down(KeyCode.LeftBracket) || Down(KeyCode.RightBracket))) {
                    DiscoveryAction("nightFindDept"+((repairDept+(Down(KeyCode.LeftBracket)?3:1))%4));
                    Tone(0); return true;
                }
                if(journalTab==7 && journalPage==CrewMemory.Charm &&
                    (Down(KeyCode.LeftBracket) || Down(KeyCode.RightBracket))) {
                    StepRing(Down(KeyCode.LeftBracket)?-1:1); return true;
                }
                if(journalTab==7 && Down(KeyCode.C)) {
                    DiscoveryAction("nightFindPrint"); return true;
                }
                if(journalTab==7 && discoveryGain>0 && Down(KeyCode.N)) {
                    DiscoveryAction("nightFindNext"); return true;
                }
                bool printPage=journalTab==6 && journalPage==4;
                for(int next=0;next<FindingKeys.Length;next++) {
                    // The map owns D, the staff pass owns P.
                    if(next==5 && printPage || next>=6 && journalTab!=7 || !Down(FindingKeys[next])) continue;
                    if(journalTab==7 && journalPage==next) BrowseDiscovery(1);
                    else OpenDiscoveries(next);
                    return true;
                }
                if(Down(KeyCode.Y)) { journalTab=6; OpenStamps(8); return true; }
                if(Down(KeyCode.F9)) { journalTab=6; OpenStamps(7); return true; }
                if(Down(KeyCode.F8)) {
                    if(journalTab!=6 || journalPage!=6) { journalTab=6; OpenStamps(6); }
                    else Activate("nightSealHead"+(stampLeg+1)%4);
                    return true;
                }
                if(journalTab==6 && journalPage==4 && Down(KeyCode.P)) { Activate("nightSealPrint"); return true; }
                for(int i=0;i<JournalTitles.Length;i++) if(Down((KeyCode)((int)KeyCode.Alpha1+i))) {
                    Activate("nightBook"+i); return true;
                }
            }
            if(page==Page.Draft && back) { Activate(homeExtras?"homeMore":"back"); return true; }
            if(!OnNight) return false;
            if(ReadSheetKeys(Down,Held)) return true;
            if(ReadingNight) { Navigate(pos,false); return true; }
            if(PeakKeys(Down)) return true;
            if(GearOnTicket && Down(KeyCode.Tab) && new GearReceipt(Trip,me).Active>0) {
                OpenReceipt(); return true;
            }
            if(!InFight && Down(KeyCode.Tab) || Down(KeyCode.I) && (!InFight || keys.Owner(KeyCode.I)<0)) {
                NightSheet(true); return true;
            }
            if(CanRead) {
                if(OpeningHand && !nightMore && !comparing && (Down(KeyCode.V) || teamGear && back)) {
                    Activate("nightTeamGear"); return true;
                }
                if(Trip.CanReroll && Down(KeyCode.R)) { Activate("nightRoll"); return true; }
                if(comparing && HaveTools && Trip.Boss && Down(KeyCode.F)) { Activate("nightTune"); return true; }
                if((Down(KeyCode.N) || comparing && back) && CurrentIncident!=Incident.None) { Activate("nightCompare"); return true; }
                if(Down(KeyCode.P) || (nightMore && back)) { Activate("nightMore"); return true; }
                if(Trip.GiftRound && !nightMore && !comparing) for(int i=1;i<=3;i++)
                    if(Down((KeyCode)((int)KeyCode.Alpha0+i))) { Activate("nightWish"+i); return true; }
            }
            if(Trip.GiftRound && Replay && Down(KeyCode.Space)) { if(CanOpenGift) Activate("nightOpen"); return true; }
            return false;
        }

        bool fromAdventureMenu;
        string journalCaller;

        void OpenResultJournal(string caller)
        {
            journalCaller=caller;
            journalTab=journalPage=journalItem=0;
            Go(Page.Journal);
        }

        void NightAction(string id)
        {
            if(PickSign(id)) return;
            if(id=="nightHome") {
                if(page==Page.Journal && journalCaller!=null) {
                    string caller=journalCaller;
                    Go(Page.Game);
                    journalCaller=null;
                    selected=me;
                    ReturnToResult(caller);
                } else {
                    nightMode=true;
                    Go(Page.NightHome);
                }
                return;
            }
            if(id=="nightLeave") { Go(Page.Home); return; }
            if(id.StartsWith("nightSpecies",StringComparison.Ordinal)) {
                if((page==Page.Journal && journalTab==2) || (OnNight && CanRead && Street))
                    streetInfo=id=="nightSpeciesNext"?(streetInfo+1)%3:id[id.Length-1]-'0';
                return;
            }
            if(id=="nightPickRoad" && page==Page.NightHome) {
                journalTab=2; journalItem=journalPage=paradeChoice=boothChoice=signChoice=0;
                Go(Page.Journal); return;
            }
            if(id=="nightPractice" && page==Page.Journal && journalTab==2) {
                network=false; nightMode=true; bossTrial=false;
                trialZone=5*journalPage+journalItem/4; trialSign=signChoice; trialBooth=boothChoice; trialParade=paradeChoice;
                Go(Page.Draft); focus=selected; return;
            }
            if(id=="nightSolo" || id=="nightTrial") {
                network=false; nightMode=true; bossTrial=id=="nightTrial"; trialZone=-1;
                Go(Page.Draft); focus=selected; return;
            }
            if(id=="nightInvite") { nightMode=true; RoomBrowser(true); return; }
            if(id=="nightSwitch" && (page==Page.Connect || page==Page.Draft && !RehearsalDraft)) {
                nightMode=!nightMode;
                edit="";
                focusMouse=homeExtras=false;
                if(page==Page.Draft) focus=selected;
                else readingFocus="open";
                ClearChoices(options);
                return;
            }
            if(id=="nightReturn" && !network && OnNight && Trip.IsRehearsal) {
                game=null; local=null; Go(trialZone>=0?Page.Journal:Page.NightHome); return;
            }
            if(id=="nightNewFinds" && !network && OnNight && game.Phase==Phase.Result &&
                Trip.Scored && nightPaid==Trip.Settled && HasNewRecords) {
                OpenResultJournal(id);
                if(discoveryGain>0) OpenDiscoveries(latestSection,latestEntry);
                else { journalTab=6; OpenStamps(4); journalItem=latestTitle; }
                return;
            }
            if(id=="nightReadBook" && !network && OnNight && game.Phase==Phase.Result) {
                if(nightPaid<Trip.Settled) { Say("기록을 저장하고 있습니다."); return; }
                OpenResultJournal(id); return;
            }
            if(id=="nightJournal") {
                journalTab=journalPage=journalItem=0; Go(Page.Journal); return;
            }
            if(id.StartsWith("nightBook",StringComparison.Ordinal)) {
                journalTab=int.Parse(id.Substring(9)); paradeChoice=boothChoice=signChoice=streetInfo=journalItem=focus=0;
                if(journalTab==7) { OpenDiscoveries(0); return; }
                if(journalTab==6) { OpenStamps(0); return; }
                journalPage=journalTab==5?LatestPost():0;
                ClearChoices(options); return;
            }
            if(page==Page.Journal && journalTab==7 && id.StartsWith("nightFind",StringComparison.Ordinal)) {
                DiscoveryAction(id); return;
            }
            if(page==Page.Journal && journalTab==6 && id.StartsWith("nightSeal",StringComparison.Ordinal)) {
                StampAction(id); return;
            }
            if(page==Page.Journal && id.StartsWith("nightPost",StringComparison.Ordinal)) {
                journalTab=5; journalPage=int.Parse(id.Substring(9)); streetInfo=journalItem=focus=0;
                ClearChoices(options); return;
            }
            if(id=="nightPrev" || id=="nightNext") { FlipJournal(id=="nightPrev"?-1:1); return; }
            if(page==Page.Journal && journalTab==2 && id.StartsWith("nightZone",StringComparison.Ordinal)) {
                streetInfo=0; journalItem=int.Parse(id.Substring(9))*4+AttractionColumn; return;
            }
            if(id.StartsWith("nightIndex",StringComparison.Ordinal)) {
                streetInfo=0; journalItem=int.Parse(id.Substring(10));
                if(journalTab==2 && journalItem%4!=AttractionColumn) paradeChoice=boothChoice=signChoice=0;
                if(journalTab==7 && journalPage==4) ChooseFit();
                if(journalTab==7 && journalPage==CrewMemory.Charm) inspectRing=-1;
                if(journalTab==7 && journalPage==CrewMemory.Tune) ShowRepairDepartment();
                return;
            }
            if(id=="nightWear") {
                if(!journal.SetPin(Notes.Pin==journalItem+1?0:journalItem+1)) Say("명찰을 저장하지 못했어.");
                return;
            }
            if(!OnNight) return;
            if(id==MoreGear) { ToggleOtherFamilies(); return; }
            if(id.StartsWith("nightFamily",StringComparison.Ordinal) && int.TryParse(id.Substring(11),out int pool)) {
                ViewFamily(pool);
                return;
            }
            if(id.StartsWith("nightPeek",StringComparison.Ordinal) && int.TryParse(id.Substring(9),out int prospect)) {
                KeepPossibility(prospect);
                return;
            }
            if(id=="nightPrevious") { OpenPrevious(); return; }
            if(id=="nightFired") { OpenReceipt(); return; }
            if(id=="nightTeamGear") { SwitchGear(); return; }
            if(id=="nightGearOdds") { InspectGear(0); return; }
            if(id=="nightGearWeapon" || id=="nightGearSkill") { InspectGear(id=="nightGearWeapon"?1:2); return; }
            if(id==DirectoryButton) { ToggleDirectory(); return; }
            if(id=="nightSheet" || id=="nightClose") { NightSheet(id=="nightSheet"); return; }
            if(id=="nightRoll" && !network && Trip.CanReroll && CanRead) {
                Practice(reroll:true); return;
            }
            if(id.StartsWith("nightPeak",StringComparison.Ordinal)) { PeakAction(id); return; }
            if(id=="nightPhoto") { nightPhoto=!nightPhoto; return; }
            if(id=="nightCarry" && HasCarry) {
                NightSheet(true,id); nightTab=7; caseView=-1; return;
            }
            if(ReadingNight && nightTab==7 && HasCarry && id.StartsWith("nightCase",StringComparison.Ordinal) &&
                int.TryParse(id.Substring(9),out int from) && (uint)from<5) {
                caseView=from; return;
            }
            if(TuneAction(id) || KickAction(id) || CourtAction(id) || CharmAction(id) || DrinkAction(id) || BillAction(id) || RescueAction(id)) return;
            if((id=="nightMix" || id=="nightClothes") && HasMix) {
                if(!nightSheet) {
                    // The F8 prompt on the reward screen refers to a waiting
                    // responder. The shoe tab would otherwise cover that panel.
                    bool rescue=id=="nightMix" && sample==null && !nightMore && CanRead && Trip.Responders()!=0;
                    NightSheet(true);
                    if(rescue) {
                        tunePanel=kickPanel=dodgePanel=charmPanel=drinkPanel=false;
                        nightSeat=RescueSeat(nightSeat);
                    } else {
                        nightSeat=PendantSeat(CupSeat(RescueSeat(nightSeat)));
                        CourtFocus(); KickFocus();
                    }
                }
                if(id=="nightClothes") tunePanel=kickPanel=dodgePanel=charmPanel=drinkPanel=false;
                if(sample!=null && (sample.Mix || sample.Bonus || sample.Rescue || sample.Drink || sample.Charm || sample.Dodge || sample.Kick || sample.Tune)) {
                    nightSeat=sample.Employee;
                    if(id=="nightMix") {
                        drinkPanel=Trip.Drinks && sample.Drink;
                        charmPanel=HavePendants && sample.Charm;
                        charmLeg=Trip.Leg;
                        dodgePanel=HaveCourt && sample.Dodge;
                        if(dodgePanel) CourtFocus();
                        kickPanel=HaveShoes && sample.Kick;
                        if(kickPanel) KickFocus();
                        tunePanel=HaveTools && sample.Tune;
                        if(tunePanel) {
                            tuneMate=TurnSample.TuneMate(sample.Index-TurnSample.TuneStart);
                            ReadRepair(OpenTune(Trip.Leg));
                        }
                    }
                }
                nightTab=6; return;
            }
            if(id=="nightHabit" && HasHabits) {
                if(!nightSheet) NightSheet(true);
                if(sample!=null && sample.Habit) nightSeat=sample.Employee;
                nightTab=9; return;
            }
            if(id=="nightTraffic" && HasTraffic) { NightSheet(true); nightTab=8; return; }
            if(id=="nightRide" && HasStunts) { NightSheet(true); nightTab=5; return; }
            if(id=="nightWork" && HasWork) { OpenWork(); return; }
            if(ActAction(id)) return;
            if(id=="nightRoute" && !Trip.IsRehearsal) {
                NightSheet(true); nightTab=1;
                if(game.Phase==Phase.Result) SelectStop(Trip.Key);
                return;
            }
            if(id.StartsWith("nightStop",StringComparison.Ordinal)) { StopAction(id); return; }
            if(id=="nightTram" && ReadingNight && nightSlot==3 && Trip.Transfers) {
                baseSkillView=!baseSkillView; return;
            }
            if(id=="nightProspects" && ReadingNight && nightTab==0 && !sheetDirectory) {
                JumpSheet(3,!focusMouse);
                return;
            }
            if(id=="nightChances") { NightSheet(true); nightTab=3; return; }
            if(id=="nightCompare") { ToggleCompare(); return; }
            if(id.StartsWith("nightPair",StringComparison.Ordinal)) { InspectComparison(id.Substring(9)); return; }
            if(id=="nightMore") {
                comparing=false;
                nightMore=!nightMore;
                ChangePreview(nightMore,"nightMore");
                return;
            }
            if(id.StartsWith("nightSeat",StringComparison.Ordinal)) {
                if(!ReadingNight) {
                    NightSheet(true);
                    int drop=DropSlot(Trip.Key);
                    if(game.Phase==Phase.Draw && drop>=0 && !Trip.GiftRound && !nightMore) nightSlot=drop;
                }
                SeatInSheet(int.Parse(id.Substring(9))); return;
            }
            if(id.StartsWith("nightTab",StringComparison.Ordinal)) {
                JumpSheet(int.Parse(id.Substring(8)),false); return;
            }
            if(id.StartsWith("nightSlot",StringComparison.Ordinal)) {
                nightSlot=int.Parse(id.Substring(9)); baseSkillView=false; return;
            }
            if(id.StartsWith("nightWish",StringComparison.Ordinal) && Trip.GiftRound) {
                int pick=int.Parse(id.Substring(9));
                if(Trip.Kits[me].Wish==pick) pick=0;
                if(network) _=link.Command("wish",pick,room.Run); else local.Wish(pick);
            }
            if(id=="nightOpen" && CanOpenGift) {
                if(network) _=link.Command("unwrap",0,room.Run); else local.OpenGift();
            }
        }

        // The last impact starts the replay before the parcels appear. A
        // late room update can arrive one frame before their first paint.
        bool ParcelScreen => OnNight && Trip.GiftRound && Replay && game.Age>=15;
        bool CanOpenGift => ParcelScreen && !menu && !turnGuide && !ReadingNight &&
            Trip.Kits[Trip.GiftFor(me)].Unwrapped<0 && options.Exists(c=>c.Active && c.Id=="nightOpen");

        void DrawNight()
        {
            if(ReadingNight) { InspectNight(); return; }
            if(SampleFinished) { SampleResult(); return; }
            if(game.Phase==Phase.Draw) { NightReveal(); return; }
            if(game.Phase==Phase.Result) { NightResult(); return; }
            if(ParcelScreen) { OpenParcels(); return; }
            NightArena();
        }
    }
}

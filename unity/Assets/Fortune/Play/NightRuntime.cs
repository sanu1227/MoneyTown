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
        Task<Match.NightOdds.Result> nightTask;
        Match.NightOdds.Result prediction;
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
            nightSheet=nightMore=false; streetInfo=0;
            if(next==Page.Home) nightMode=false;
            if(next!=Page.Game && next!=Page.Draft) { bossTrial=false; trialZone=-1; }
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
                if(n.Scored) discoveryGain=titleGain=0;
                nightId=n.Id; nightKey=nightPiece=nightUnlock=-1; nightPaid=Notes.Paid(n.Id); nightRetry=0;
                nightPhoto=false;
                nightSeat=me; nightSlot=0; nightTab=0;
            }
            if(nightKey!=n.Key) {
                nightKey=n.Key; lastHorn=lastBoarding=-1; caseView=-1;
                SetChances(game.Rule);
                nightTask=null; prediction=default; nightMore=false; streetInfo=0; studyOdds=n.CanReroll;
                if(game.Phase==Phase.Draw) {
                    // The worker receives a detached, already-public deal only.
                    var opening=new Match.NightOdds(game);
                    nightTask=Task.Run(()=>opening.Simulate());
                }
                if(n.NewReward) nightSlot=DropSlot(n.Key);
            }
            if(nightTask!=null && nightTask.IsCompleted) {
                if(nightTask.Status==TaskStatus.RanToCompletion) prediction=nightTask.Result;
                else Debug.LogWarning("원정 승률을 계산할 수 없어요.");
                nightTask=null;
            }
            if(lastPhase!=(int)game.Phase) {
                ClearChoices(options); focus=buffered=0;
                lastPhase=(int)game.Phase;
                if(!InFight) historyOpen=false;
                if(game.Phase==Phase.Draw) Tone(3);
                if(game.Phase==Phase.Fight) { Tone(4); studyOdds=nightMore=false; }
                if(game.Phase==Phase.Replay && n.GiftRound) nightSheet=false;
                if(game.Phase==Phase.Result) { awardedAt=Clock; nightSheet=false; Tone(game.Won?6:7); }
            }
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
                    if(nightRetry==0) Say("수첩에 기록하지 못했어. 저장 상태를 확인해 줘.");
                    nightRetry=Clock+3;
                }
            }
        }

        void NightSheet(bool show)
        {
            nightSheet=show;
            historyOpen=false;
            if(show) { nightSeat=me; nightTab=0; }
            buffered=focus=0;
            ClearChoices(options);
        }
        void FlipJournal(int direction)
        {
            if(journalTab==7) { BrowseDiscovery(direction); return; }
            int total=journalTab==1?16:journalTab==2?6:journalTab==4?Math.Max(1,Notes.Wall.Length):journalTab==5?PostCount:journalTab==6?StampTabs.Length:1;
            if(journalTab==6) { OpenStamps((journalPage+direction+total)%total); return; }
            journalPage=(journalPage+direction+total)%total;
            journalItem=streetInfo=0;
            ClearChoices(options); focus=0;
        }
        bool NightKeys(Vector2 pos)
        {
            if(menu) return false;
            bool back=Down(KeyCode.Escape) || Down(KeyCode.JoystickButton1);
            if(page==Page.Home && !albumOpen && film==null && Down(KeyCode.N)) { Activate("nightHome"); return true; }
            if(page==Page.Journal) {
                if(back) { Activate("nightHome"); return true; }
                if(Down(KeyCode.PageDown) || Down(KeyCode.PageUp)) {
                    FlipJournal(Down(KeyCode.PageDown)?1:-1); return true;
                }
                if(Down(KeyCode.T) || Down(KeyCode.U) || Down(KeyCode.K)) {
                    int next=Down(KeyCode.T)?0:Down(KeyCode.U)?1:2;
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
            if(nightMode && page==Page.Draft && back) { Activate("back"); return true; }
            if(!OnNight) return false;
            if(HasHabits && Down(KeyCode.K) && (nightSheet || !InFight || keys.Owner(KeyCode.K)<0)) {
                if(nightSheet && nightTab==9) NightSheet(false);
                else Activate("nightHabit");
                return true;
            }
            if(HasTraffic && Down(KeyCode.H) && (nightSheet || !InFight || keys.Owner(KeyCode.H)<0)) {
                if(nightSheet && nightTab==8) NightSheet(false);
                else Activate("nightTraffic");
                return true;
            }
            if(HasCarry && Down(KeyCode.F10)) {
                if(nightSheet && nightTab==7) NightSheet(false);
                else Activate("nightCarry");
                return true;
            }
            if(HasMix && Down(KeyCode.F8)) {
                if(nightSheet && nightTab==6) NightSheet(false);
                else Activate("nightMix");
                return true;
            }
            if(HasStunts && Down(KeyCode.F7)) {
                if(nightSheet && nightTab==5) NightSheet(false);
                else Activate("nightRide");
                return true;
            }
            if(HasWork && Down(KeyCode.F6)) {
                if(nightSheet && nightTab==4) NightSheet(false);
                else Activate("nightWork");
                return true;
            }
            if(nightSheet) {
                if(back || Down(KeyCode.I) || Down(KeyCode.Tab) || Down(keys[FightKeys.History])) {
                    NightSheet(false); return true;
                }
                for(int i=0;i<game.Count;i++) if(Down((KeyCode)((int)KeyCode.Alpha1+i))) {
                    nightSeat=i; if(nightTab<3) nightTab=0; return true;
                }
                if(Down(KeyCode.PageDown) || Down(KeyCode.PageUp)) {
                    int pages=SheetCount;
                    nightTab=(nightTab+(Down(KeyCode.PageDown)?1:pages-1))%pages;
                    return true;
                }
                Navigate(pos,false);
                return true;
            }
            if(!InFight && Down(KeyCode.Tab) || Down(KeyCode.I) && (!InFight || keys.Owner(KeyCode.I)<0)) {
                NightSheet(true); return true;
            }
            if(CanRead) {
                if(Trip.CanReroll && Down(KeyCode.R)) { Activate("nightRoll"); return true; }
                if(Down(KeyCode.P) || (nightMore && back)) { Activate("nightMore"); return true; }
                if(Trip.GiftRound) for(int i=1;i<=3;i++)
                    if(Down((KeyCode)((int)KeyCode.Alpha0+i))) { Activate("nightWish"+i); return true; }
            }
            if(Trip.GiftRound && Replay && Down(KeyCode.Space)) { Activate("nightOpen"); return true; }
            return false;
        }

        void NightAction(string id)
        {
            if(id=="nightHome") { nightMode=true; Go(Page.NightHome); return; }
            if(id=="nightLeave") { Go(Page.Home); return; }
            if(id.StartsWith("nightSpecies",StringComparison.Ordinal)) {
                if((page==Page.Journal && journalTab==2) || (OnNight && CanRead && Street))
                    streetInfo=id=="nightSpeciesNext"?(streetInfo+1)%3:id[id.Length-1]-'0';
                return;
            }
            if(id=="nightPickRoad" && page==Page.NightHome) {
                journalTab=2; journalItem=journalPage=0;
                Go(Page.Journal); return;
            }
            if(id=="nightPractice" && page==Page.Journal && journalTab==2) {
                network=false; nightMode=true; bossTrial=false;
                trialZone=5*journalPage+journalItem/4;
                Go(Page.Draft); focus=selected; return;
            }
            if(id=="nightSolo" || id=="nightTrial") {
                network=false; nightMode=true; bossTrial=id=="nightTrial"; trialZone=-1;
                Go(Page.Draft); focus=selected; return;
            }
            if(id=="nightInvite") { nightMode=true; RoomBrowser(true); return; }
            if(id=="nightSwitch") { nightMode=!nightMode; edit=""; return; }
            if(id=="nightReturn" && !network && OnNight && Trip.IsRehearsal) {
                game=null; local=null; Go(trialZone>=0?Page.Journal:Page.NightHome); return;
            }
            if(id=="nightNewFinds" && !network && OnNight && game.Phase==Phase.Result &&
                Trip.Scored && nightPaid==Trip.Settled && discoveryGain>0) {
                game=null; local=null; Go(Page.Journal);
                OpenDiscoveries(latestSection,latestEntry); return;
            }
            if(id=="nightReadBook" && !network && OnNight && game.Phase==Phase.Result) {
                if(nightPaid<Trip.Settled) { Say("아직 수첩을 저장하는 중이야."); return; }
                game=null; local=null; id="nightJournal";
            }
            if(id=="nightJournal") {
                journalTab=journalPage=journalItem=0; Go(Page.Journal); return;
            }
            if(id.StartsWith("nightBook",StringComparison.Ordinal)) {
                journalTab=int.Parse(id.Substring(9)); streetInfo=journalItem=focus=0;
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
                streetInfo=0; journalItem=int.Parse(id.Substring(9))*4; return;
            }
            if(id.StartsWith("nightIndex",StringComparison.Ordinal)) { streetInfo=0; journalItem=int.Parse(id.Substring(10)); return; }
            if(id=="nightWear") {
                if(!journal.SetPin(Notes.Pin==journalItem+1?0:journalItem+1)) Say("명찰을 저장하지 못했어.");
                return;
            }
            if(!OnNight) return;
            if(id=="nightSheet" || id=="nightClose") { NightSheet(id=="nightSheet"); return; }
            if(id=="nightRoll" && !network && Trip.CanReroll && CanRead) {
                Practice(); return;
            }
            if(id=="nightPhoto") { nightPhoto=!nightPhoto; return; }
            if(id=="nightCarry" && HasCarry) {
                NightSheet(true); nightTab=7; caseView=-1; return;
            }
            if(nightSheet && nightTab==7 && HasCarry && id.StartsWith("nightCase",StringComparison.Ordinal) &&
                int.TryParse(id.Substring(9),out int from) && (uint)from<5) {
                caseView=from; return;
            }
            if(id=="nightMix" && HasMix) {
                if(!nightSheet) NightSheet(true);
                if(sample!=null && sample.Mix) nightSeat=sample.Employee;
                nightTab=6; return;
            }
            if(id=="nightHabit" && HasHabits) {
                if(!nightSheet) NightSheet(true);
                if(sample!=null && sample.Habit) nightSeat=sample.Employee;
                nightTab=9; return;
            }
            if(id=="nightTraffic" && HasTraffic) { NightSheet(true); nightTab=8; return; }
            if(id=="nightRide" && HasStunts) { NightSheet(true); nightTab=5; return; }
            if(id=="nightWork" && HasWork) { NightSheet(true); nightTab=4; return; }
            if(id=="nightRoute" && !Trip.IsRehearsal) { NightSheet(true); nightTab=1; return; }
            if(id=="nightChances") { NightSheet(true); nightTab=3; return; }
            if(id=="nightMore") { nightMore=!nightMore; focus=0; return; }
            if(id.StartsWith("nightSeat",StringComparison.Ordinal)) {
                if(!ReadingNight) {
                    NightSheet(true);
                    int drop=DropSlot(Trip.Key);
                    if(game.Phase==Phase.Draw && drop>=0 && !Trip.GiftRound && !nightMore) nightSlot=drop;
                }
                nightSeat=int.Parse(id.Substring(9)); if(nightTab<3) nightTab=0; return;
            }
            if(id.StartsWith("nightTab",StringComparison.Ordinal)) {
                nightTab=int.Parse(id.Substring(8)); return;
            }
            if(id.StartsWith("nightSlot",StringComparison.Ordinal)) {
                nightSlot=int.Parse(id.Substring(9)); return;
            }
            if(id.StartsWith("nightWish",StringComparison.Ordinal) && Trip.GiftRound) {
                int pick=int.Parse(id.Substring(9));
                if(Trip.Kits[me].Wish==pick) pick=0;
                if(network) _=link.Command("wish",pick,room.Run); else local.Wish(pick);
            }
            if(id=="nightOpen" && Trip.GiftRound && Replay) {
                if(network) _=link.Command("unwrap",0,room.Run); else local.OpenGift();
            }
        }

        void DrawNight()
        {
            if(ReadingNight) { InspectNight(); return; }
            if(SampleFinished) { SampleResult(); return; }
            if(game.Phase==Phase.Draw) { NightReveal(); return; }
            if(game.Phase==Phase.Result) { NightResult(); return; }
            if(Replay && Trip.GiftRound && game.Age>=15) { OpenParcels(); return; }
            NightArena();
        }
    }
}

#if FESTIVAL_PROBE
using System;
using System.IO;
using System.Collections;
using UnityEngine;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        static int CountPassTitles()
        {
            var all=NightStamps.Blank();
            var d=all.Discoveries;
            for(int i=0;i<NightFindings.MenuPages;i++) {
                d.SelfMenus[i]=i==0?6:1;
                d.PeerMenus[i]=i==0?59:62;
            }
            int seen=0;
            for(int i=0;i<NightStamps.Titles;i++) {
                all.Title=i+1;
                int dish=PassMenu(all);
                if(i<24?dish==-1:i==24?dish==1:i==25?dish==0:i==26?dish==1:i==27?dish==0:
                    dish>=0 && dish/NightFindings.MenuPageSize==i-28) seen++;
            }
            return seen;
        }
        IEnumerator CheckStampUpgrade(string step)
        {
            PracticeRate=0;
            var end=new WaitForEndOfFrame();
            string path=Path.Combine(folder,NightArchive.Name);
            CheckThat(journal.Writable && Notes.Valid() && Notes.Pin==1,"read stamp book "+step);
            Select("nightHome"); yield return end;
            if(step=="upgrade") {
                string legacy=File.ReadAllText(path);
                CheckThat(Notes.Shifts==72 && Notes.Completed==12 && Notes.Escaped==9 && Notes.Stamps.AllTrips==0 &&
                    Notes.Wall.Length==8 && Notes.Badges==45133 && legacy.Contains("\"Version\":1"),"upgrade old save");
                Select("nightJournal"); yield return end;
                Select("nightBook6"); yield return end;
                Shot("pass-old");
                Select("nightSealPage4"); yield return end;
                Shot("pass-locked");
                CheckThat(!options.Exists(c=>c.Id=="nightSealWear" && c.Active),"locked title");
                Select("nightHome"); yield return end;
                var deck=new NightRoutes(14981);
                for(int i=0;i<Shift.Count;i++) {
                    int[] route=deck.Next();
                    bool found=false;
                    for(uint seed=5000;seed<5400;seed++) {
                        var match=Match.ForNight(seed,new[]{0,1,2,3},route,31).WithTurns(false,i);
                        var s=match.State;
                        while(s.Phase!=Phase.Result && s.Now<75000) match.NextNightBeat();
                        if(!s.Won || i==Shift.Count-1 && !Stamps.Unlocked(24) && (s.Night.PaidMenus&(1<<2))==0) continue;
                        CheckThat(journal.Settle(s,2) && !journal.Settle(s,2),"write "+i);
                        if(i==0) CheckThat(File.ReadAllText(path+".bak")==legacy,"untouched v1 backup");
                        found=true; break;
                    }
                    CheckThat(found,"winning fixture "+i);
                }
                CheckThat(File.ReadAllText(path+".v1.bak")==legacy,"original version retained");
                Select("nightJournal"); yield return end;
                Select("nightBook6"); yield return end;
                for(int i=0;i<6;i++) {
                    Select("nightIndex"+i); yield return end;
                    if(i==5) Shot("pass-shifts");
                }
                Select("nightNext"); yield return end;
                for(int i=0;i<6;i++) {
                    Select("nightSealLeg"+i); yield return end;
                    Select("nightIndex"+(10+i%5)); yield return end;
                    if(i==5) Shot("pass-jobs");
                }
                Select("nightSealGo"); yield return end;
                CheckThat(journalTab==2 && journalPage==5 && journalItem==13,"district link");
                Select("nightBook6"); yield return end;
                Select("nightSealPage2"); yield return end;
                for(int i=0;i<16;i++) { Select("nightIndex"+i); yield return end; }
                Shot("pass-combos");
                Select("nightNext"); yield return end;
                Select("nightIndex10"); yield return end;
                Shot("pass-black");
                Select("nightSealDemo"); yield return end;
                CheckThat(sample?.Index==TurnSample.BlackStart+10 && Trip.IsRehearsal,"from black index");
                Select(TurnButtons[0]);
                int limit=600;
                while(!SampleFinished && --limit>0) local.Tick();
                CheckThat(limit>0 && game.Turn.Stub==BlackTicket.Finish,"staff replay resolution");
                yield return end;
                Select("turnFilmList"); yield return end;
                CheckThat(page==Page.Journal && journalTab==6 && journalPage==3 &&
                    journalItem==10 && Notes.Shifts==108 && Stamps.AllTrips==6,"return to exact stamp");
                Select("nightSealPage5"); yield return end;
                Shot("pass-gold");
                Select("nightSealGold3"); yield return end;
                CheckThat(sample?.Index==TurnSample.GoldStart+3,"gold rehearsal from book");
                Activate("turnFilmList"); yield return end;
                CheckThat(journalPage==5 && journalItem==3 && Stamps.Gold==0,"no gold in rehearsals");
                Select("nightSealPage6"); yield return end;
                int before=Stamps.GearCount;
                CheckThat(before>0 && Stamps.MyGear>0 && Stamps.FriendsGear>0,"real party gear");
                for(int i=0;i<4;i++) {
                    Select("nightSealHead"+i); yield return end;
                    Select("nightIndex"+(i*4+3)); yield return end;
                    Shot("pass-gear"+i);
                }
                Select("nightSealPlayGear"); yield return end;
                CheckThat(sample.Mix && sample.Index==TurnSample.SignalStart-1,"from gear book");
                Select("turnSlam");
                limit=800;
                while(!SampleFinished && --limit>0) local.Tick();
                yield return end;
                Select("turnFilmList"); yield return end;
                CheckThat(journalPage==6 && stampLeg==3 && journalItem==15 && Stamps.GearCount==before &&
                    Notes.Shifts==108,"trial adds no gear");
                Select("nightSealPage7"); yield return end;
                Shot("pass-signals");
                Select("nightSealShow11"); yield return end;
                CheckThat(sample.Signal && sample.Index==TurnSample.CarryStart-1 && Trip.Boss,"from signal stamps");
                Select("turnHit"); limit=800;
                while(!SampleFinished && --limit>0) local.Tick();
                yield return end;
                CheckThat(SampleFinished && game.Team==0 && Stamps.Broadcasts==0,"sample doesn't count");
                Select("turnFilmList"); yield return end;
                CheckThat(journalPage==7 && Notes.Shifts==108,"back to broadcasts");
                Select("nightSealPage8"); yield return end;
                Shot("pass-fineprint");
                Select("nightSealShow7"); yield return end;
                CheckThat(sample.Clause && sample.Index==TurnSample.ClauseStart+7 && !Trip.Boss,"from clause stamps");
                Select("turnHop"); limit=800;
                while(!SampleFinished && --limit>0) local.Tick();
                yield return end;
                CheckThat(SampleFinished && game.Team==0 && Stamps.Clauses==0,"practice signature not saved");
                Select("turnFilmList"); yield return end;
                CheckThat(journalPage==8 && Notes.Shifts==108,"back to fine print");
                Select("nightSealPage4"); yield return end;
                for(int i=0;i<NightStamps.Titles;i++) {
                    if(i%12==0) { Select("nightSealJob"+i/12); yield return end; }
                    Select("nightIndex"+i); yield return end;
                }
                CheckThat(Stamps.Unlocked(20) && Stamps.Unlocked(24) && journalItem==35,"new title conditions");
                Select("nightIndex24"); yield return end;
                Select("nightSealWear"); yield return end;
                CheckThat(Stamps.Title==25 && Discoveries.MenuCount>0 && Discoveries.Ordered(PassMenu(Stamps),true),
                    "first personal menu and printed ingredients");
                Shot("pass-menu-title");
                CheckThat(CountPassTitles()==NightStamps.Titles,"all earned passes have matching ingredients");
                Select("nightSealPrint"); yield return end;
                CheckThat(stampFile!=null && File.Exists(Path.Combine(PrintDirectory,stampFile)),"menu card printed");
                Select("nightSealJob1"); yield return end;
                Select("nightIndex20"); yield return end;
                Select("nightSealWear"); yield return end;
                CheckThat(Stamps.Title==21,"first personal habit title");
                Shot("pass-habit");
                Select("nightBook7"); yield return end;
                int discoveries=Discoveries.Count,checkedItems=0;
                CheckThat(Discoveries.HabitCount>0 && Discoveries.GuestCount>0 && Discoveries.TapeCount>0,
                    "recorded all types "+discoveries);
                for(int kind=0;kind<DiscoveryTabs.Length;kind++) {
                    Select("nightFindTab"+kind); yield return end;
                    if(kind==3) {
                        CheckThat(Discoveries.Saw(3,journalItem),"first known dish");
                        Shot("pass-menu");
                    }
                    for(int i=0;i<CollectibleCount(kind);i++) {
                        if(i%DiscoveryPage.PerPage==0) {
                            Select("nightFindRow"+i/DiscoveryPage.PerPage); yield return end;
                        }
                        Select("nightIndex"+i); yield return end;
                        CheckThat(journalTab==7 && journalPage==kind && journalItem==i,"pick finding "+i);
                        if(kind==0) CheckThat(NightTape.Weight(TapeOf(i),TapeEnd(i))>0 &&
                            NightTape.Clip(TapeOf(i),TapeEnd(i))==i,"legal tape page");
                        checkedItems++;
                    }
                    Shot("pass-find"+kind);
                    int chosen=journalItem,scene=DiscoveryPage.Start+chosen;
                    Select("nightFindStart"); yield return end;
                    CheckThat(sample.Index==scene && Trip.IsRehearsal,"rehearse finding");
                    Select("turnHop"); limit=720;
                    while(!SampleFinished && --limit>0) local.Tick();
                    yield return end;
                    CheckThat(SampleFinished && Discoveries.Count==discoveries && !journal.Settle(game,me),"no practice credit");
                    Select("turnFilmList"); yield return end;
                    CheckThat(journalTab==7 && journalPage==kind && journalItem==chosen && Notes.Shifts==108,"return to exact discovery");
                    BrowseDiscovery(1); yield return end;
                    CheckThat(DiscoveryGroup==0,"next discovery wraps");
                }
                CheckThat(checkedItems==NightFindings.Total,"all finding buttons");
                Debug.Log("FESTIVAL_FIND_OK entries="+checkedItems+" stamps="+discoveries+" titles="+NightStamps.Titles);
                Select("nightFindTitle"); yield return end;
                CheckThat(journalPage==4 && journalItem==28,"menu title button");
                // Continue from the 48th recorded menu. The six comparison
                // scenes belong only to F2, so wrap to the first dish.
                OpenDiscoveries(3,47); yield return end;
                Select("nightFindStart"); yield return end;
                Select("turnHit"); limit=720;
                while(!SampleFinished && --limit>0) local.Tick();
                yield return end;
                Select("turnFilmNext"); yield return end;
                CheckThat(sample.Index==TurnSample.MenuStart,"menu book wraps without hidden entries");
                Select("turnFilmList"); yield return end;
                CheckThat(journalTab==7 && journalPage==3 && journalItem==0 && Discoveries.Count==discoveries,"wrapped menu book");
                Select("nightFindTab2"); yield return end;
                Select("nightFindTitle"); yield return end;
                CheckThat(journalPage==4 && journalItem==20,"habit title button");
                Select("nightIndex12"); yield return end;
                Select("nightSealWear"); yield return end;
                CheckThat(Stamps.Title==13,"equip mixed title");
                Shot("pass-shoes");
                Select("nightSealJob0"); yield return end;
                Select("nightIndex5"); yield return end;
                Select("nightSealWear"); yield return end;
                CheckThat(Stamps.Title==6 && Stamps.ClearedShifts==6 && Notes.Escaped==15,"wear");
                Shot("pass-title");
                for(int i=0;i<4;i++) {
                    Select("nightSealPrint"); yield return end;
                    string file=Path.Combine(PrintDirectory,stampFile);
                    var texture=new Texture2D(2,2);
                    CheckThat(texture.LoadImage(File.ReadAllBytes(file)) && texture.width==1600 && texture.height==900,"export pass");
                    Destroy(texture);
                    Select("nightSealHero"); yield return end;
                }
                Select("nightHome"); yield return end;
                Shot("pass-home");
            } else {
                CheckThat(Notes.Completed==18 && Notes.Escaped==15 && Stamps.ClearedShifts==6 &&
                    Notes.Shifts==108 && Stamps.AllTrips==6,"reload trip count");
                if(step=="legacy4") {
                    string old=File.ReadAllText(path);
                    CheckThat(Notes.Version==NightBook.Schema && old.Contains("\"Version\":4") &&
                        Stamps.Title==6 && Discoveries.Visitors==1065297 && Discoveries.Self==12 &&
                        Discoveries.PeerTape[2]==957 && Discoveries.MenuCount==0 && !journal.SetTitle(25) &&
                        File.ReadAllText(path)==old && journal.SetTitle(6) && File.ReadAllText(path+".v4.bak")==old,
                        "v4 original titles and findings, no automatic orders");
                } else if(step=="legacy3") {
                    string old=File.ReadAllText(path);
                    CheckThat(Notes.Version==NightBook.Schema && old.Contains("\"Version\":3") &&
                        Stamps.Title==6 && Stamps.GearCount>0 && Discoveries.Count==0 && !journal.SetTitle(17) &&
                        File.ReadAllText(path)==old && journal.SetTitle(6) && File.ReadAllText(path+".v3.bak")==old,
                        "v3 bytes retained and no guessed discoveries");
                } else if(step=="legacy2") {
                    string previous=File.ReadAllText(path);
                    CheckThat(Notes.Version==NightBook.Schema && Stamps.Title==6 && Stamps.GearCount==0 &&
                        previous.Contains("\"Version\":2") && journal.SetTitle(6) &&
                        File.ReadAllText(path+".v2.bak")==previous,"keep v2 player bytes");
                } else if(step=="reopen") {
                    CheckThat(Stamps.Title==6 && Stamps.GearCount>0 && Discoveries.MenuCount>0 && Stamps.Unlocked(24) && journal.State==NightFile.Ready && journal.SetPin(1),"persist title and encounters");
                    Shot("pass-reload");
                } else {
                    CheckThat(step=="recover" && journal.State==NightFile.Backup && Stamps.Title==6,"restore from backup");
                    CheckThat(journal.SetTitle(6) && journal.State==NightFile.Ready && !File.Exists(path+".tmp"),"repair");
                }
            }
            Debug.Log("FESTIVAL_PASS_OK "+step+" shifts="+Notes.Shifts+" trips="+Stamps.AllTrips+" title="+Stamps.Title);
        }
    }
}
#endif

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
                if(i<24 || i>=36?dish==-1:i==24?dish==1:i==25?dish==0:i==26?dish==1:i==27?dish==0:
                    dish>=0 && dish/NightFindings.MenuPageSize==i-28) seen++;
            }
            return seen;
        }
        void CheckRepeatFinds()
        {
            var previous=NightFindings.Blank();
            previous.Costumes[1]=1;
            previous.Ribbons=new RibbonMemory[NightRibbon.Count];
            previous.Ribbons[3]=new RibbonMemory { SeenBy=1,Outcomes=1 };
            var added=NightFindings.Blank();
            added.Costumes[1]=1; added.Costumes[2]=1;
            added.Ribbons=(RibbonMemory[])previous.Ribbons.Clone();
            added.Ribbons[3].Outcomes|=4;
            ClearDiscoveries();
            TrackEntries(previous,added);
            CheckThat(discoveryGain==2 && extraEndings==2 && newEntries==0 && newFits[0]==4 &&
                newDeliveries[3]==4 && recentFinds.Contains((4,0)) && recentFinds.Contains((5,3)),
                "new outcomes on old pages");
            TrackEntries(added,added);
            CheckThat(discoveryGain==2 && extraEndings==2 && newEntries==0,"repeat receipt ignored");
            var final=NightFindings.Blank();
            final.Costumes[1]=1; final.Costumes[0]=3; final.Costumes[2]=3;
            final.Ribbons=added.Ribbons;
            TrackEntries(added,final);
            CheckThat(discoveryGain==3 && extraEndings==4 && newEntries==1 && newFits[0]==5 &&
                newFits[1]==5 && latestSection==4,"unique pages regardless of extra endings");
            ClearDiscoveries();
            var a=NightFindings.Blank();
            var b=NightFindings.Blank();
            a.Tunes=new CrewMemory[CrewMemory.Slots(CrewMemory.Tune)];
            b.Tunes=new CrewMemory[CrewMemory.Slots(CrewMemory.Tune)];
            a.Tunes[1]=new CrewMemory { SeenBy=1,Outcomes=1,Weapons=4,Weapon=2 };
            b.Tunes[1]=new CrewMemory { SeenBy=1,Outcomes=1,Weapons=6,Weapon=2 };
            TrackEntries(a,b);
            CheckThat(otherWeapon && discoveryGain==1 && newEntries==0 && extraEndings==0 &&
                latestSection==CrewMemory.Tune && latestEntry==1 && newDepartments[1]==2,
                "same photo and result, another workshop");
            ClearDiscoveries();
            CheckThat(!HasNewRecords && !otherWeapon && newDepartments[1]==0 && newFits[0]==0 && newDeliveries[3]==0,"clear only temporary dots");
            var first=NightFindings.Blank();
            first.Rescues=new CrewMemory[NightRescue.Count/4];
            first.Rescues[0]=new CrewMemory { SeenBy=1,Outcomes=1,Weapons=1 };
            var another=NightFindings.Blank();
            another.Rescues=(CrewMemory[])first.Rescues.Clone();
            another.Rescues[0].Weapons=3;
            TrackEntries(first,another);
            CheckThat(newEntries==0 && extraEndings==0 && discoveryGain==1 && otherWeapon &&
                newWeapons[0]==2 && latestSection==8,"new weapon on existing card");
            var more=NightFindings.Blank();
            more.Rescues=(CrewMemory[])another.Rescues.Clone();
            more.Rescues[0].Outcomes|=8;
            TrackEntries(another,more);
            CheckThat(newEntries==0 && extraEndings==1 && discoveryGain==1 && newCrewEnds[2][0]==8,
                "another outcome on same page");
            ClearDiscoveries();
            CheckThat(!otherWeapon && newWeapons[0]==0 && newCrewEnds[2][0]==0,"clear crew marks");
            first.Charms=new CrewMemory[NightCharm.Count];
            first.Charms[24]=new CrewMemory { SeenBy=1,Outcomes=1,Weapons=2 };
            another.Charms=(CrewMemory[])first.Charms.Clone();
            another.Charms[24].Weapons|=32768;
            another.Rescues=first.Rescues;
            TrackEntries(first,another);
            CheckThat(discoveryGain==1 && otherWeapon && newClasps[24]==32768 && newEntries==0 && extraEndings==0 &&
                latestSection==10 && latestEntry==24,"first sight of a second clasp");
            ClearDiscoveries();
            CheckThat(newClasps[24]==0 && !otherWeapon,"clear clasp marks");
        }

        IEnumerator CheckStampUpgrade(string step)
        {
            PracticeRate=0;
            var end=new WaitForEndOfFrame();
            string path=Path.Combine(folder,NightArchive.Name);
            CheckThat(journal.Writable && Notes.Valid() && Notes.Pin==(step=="legacy5"?8:(step=="legacy6" || step=="legacy7" || step=="legacy8")?0:1),"read stamp book "+step);
            Select("nightHome"); yield return end;
            if(step=="upgrade") {
                CheckRepeatFinds();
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
                    for(uint seed=5000;seed<7600;seed++) {
                        var match=Match.ForNight(seed,new[]{0,1,2,3},route,31).WithTurns(false,i);
                        var s=match.State;
                        while(s.Phase!=Phase.Result && s.Now<75000) match.NextNightBeat();
                        if(!s.Won || i==Shift.Count-1 && !Stamps.Unlocked(24) && (s.Night.PaidMenus&(1<<2))==0) continue;
                        if(i==0 && !Array.Exists(s.Night.RescueLog,a=>a.Owner==2) ||
                            i==0 && !Array.Exists(s.Night.KickLog,a=>a.Owner==2) ||
                            i==4 && !Array.Exists(s.Night.TuneLog,a=>a.Owner==2 || a.Mate==2) ||
                            i==1 && !Array.Exists(s.Night.BonusLog,a=>a.Owner==2) ||
                            i==2 && !Array.Exists(s.Night.PairLog,a=>a.Lead==2 || a.Mate==2) ||
                            i==3 && !Array.Exists(s.Night.FizzLog,a=>a.Owner==2) ||
                            i==4 && !Array.Exists(s.Night.CharmLog,a=>a.Owner==2) ||
                            i==5 && !Array.Exists(s.Night.DodgeLog,a=>a.Owner==2 || a.Pitcher==2)) continue;
                        CheckThat(journal.Settle(s,2) && !journal.Settle(s,2),"write "+i);
                        if(i==0) CheckThat(File.ReadAllText(path+".bak")==legacy,"untouched v1 backup");
                        found=true; break;
                    }
                    CheckThat(found,"winning fixture "+i);
                }
                CheckThat(File.ReadAllText(path+".v1.bak")==legacy,"original version retained");
                TrackEntries(NightFindings.Blank(),Discoveries);
                CheckThat(newEntries==Discoveries.Count && extraEndings>0 && discoveryGain==newEntries,"first album progress");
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
                CheckThat(Stamps.Unlocked(20) && Stamps.Unlocked(24) && journalItem==NightStamps.Titles-1,"new title conditions");
                Shot("pass-awards");
                foreach(int index in new[]{36,42,48,52,56,60,64,68,72,78}) {
                    if(journalItem/12!=index/12) { Select("nightSealJob"+index/12); yield return end; }
                    CheckThat(Stamps.Unlocked(index),"fixture has a souvenir title "+index);
                    Select("nightIndex"+index); yield return end;
                    Select("nightSealWear"); yield return end;
                    CheckThat(Stamps.Title==index+1 && PassKeepsake(Stamps)>=0,"souvenir title "+index);
                    Shot("pass-award"+index);
                    Select("nightSealPrint"); yield return end;
                    CheckThat(stampFile!=null && File.Exists(Path.Combine(PrintDirectory,stampFile)),"souvenir pass "+index);
                }
                Select("nightSealJob2"); yield return end;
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
                    if(kind>=4) {
                        CheckThat(Discoveries.Saw(kind,journalItem),"first known souvenir");
                        Shot("pass-found"+kind);
                        int savedItem=journalItem,savedFit=chosenFit;
                        if(kind==CrewMemory.Tune) {
                            var photo=Discoveries.Crew(kind,savedItem);
                            Select("nightFindDept"+((photo.Weapon+1)%4)); yield return end;
                            CheckThat(photo.Weapon!=repairDept && photo.Equals(Discoveries.Crew(kind,savedItem)),
                                "preview another crew before printing");
                        }
                        CheckThat(CanPrintSouvenir && !ShowingPrint,"known print "+kind);
                        Select("nightFindPrint"); yield return end;
                        CheckThat(PrintingJournal && ShowingPrint && PrintedName==null && news.width==1600 && news.height==900,"preview "+kind);
                        Shot("pass-news"+kind);
                        Select("newsSave"); yield return end;
                        string name=PrintedName;
                        CheckThat(name!=null && name.StartsWith("파도랜드_사고첩_",StringComparison.Ordinal) &&
                            File.Exists(Path.Combine(PrintDirectory,name)),"saved "+kind);
                        Select("newsBack"); yield return end;
                        CheckThat(!ShowingPrint && journalTab==7 && journalPage==kind && journalItem==savedItem &&
                            chosenFit==savedFit && Discoveries.Count==discoveries,"print return "+kind);
                        Select("nightFindPrint"); yield return end;
                        CheckThat(PrintingJournal && PrintedName==name,"deduplicated "+kind);
                        WriteNews();
                        Select("newsBack"); yield return end;
                    }
                    for(int i=0;i<CollectibleCount(kind);i++) {
                        if(i%FindingsPerPage==0) {
                            Select("nightFindRow"+i/FindingsPerPage); yield return end;
                        }
                        Select("nightIndex"+i); yield return end;
                        CheckThat(journalTab==7 && journalPage==kind && journalItem==i,"pick finding "+i);
                        if(kind==CrewMemory.Refill) CheckThat(FindingScene==TurnSample.CupStart+i && SceneRack.At(FindingScene)==Reel.Cups,"exact cup "+i);
                        if(kind==CrewMemory.Charm) {
                            CheckThat(FindingScene==TurnSample.CharmStart+i && TurnSample.Pendant(i)==i && inspectRing==-1,"exact pendant "+i);
                            StepRing(-1);
                            CheckThat(inspectRing==NightCharm.Rings-1,"previous ring wraps");
                            float top=383+(i%5)*92;
                            for(int k=0;k<NightCharm.Rings;k++) {
                                StepRing(1);
                                CheckThat(inspectRing==k && PointedRing(new Vector2(433+31*k,top+56),top)==k,
                                    "inspect ring "+i+"/"+k);
                            }
                            CheckThat(PointedRing(new Vector2(914,top+56),top)==-1 && PointedRing(new Vector2(431,top+10),top)==-1,
                                "clasp hit region");
                            if(i==2) { yield return end; Shot("pass-ring"); }
                        }
                        if(kind==CrewMemory.Dodge) CheckThat(FindingScene==TurnSample.DodgeStart+i && TurnSample.CourtId(i)==i,"actual jersey "+i);
                        if(kind==CrewMemory.Kick)
                            CheckThat(FindingScene==TurnSample.KickStart+i && TurnSample.KickId(i)==i,"exact shoe "+i);
                        if(kind==CrewMemory.Tune) {
                            var previewRecord=Discoveries.Crew(kind,i);
                            for(int dept=0;dept<4;dept++) {
                                Select("nightFindDept"+dept); yield return end;
                                CheckThat(repairDept==dept && TurnSample.TuneId(FindingScene-TurnSample.TuneStart)==i*4+dept &&
                                    previewRecord.Equals(Discoveries.Crew(kind,i)),"repair slot "+i+"/"+dept);
                            }
                        }
                        if(kind!=4)
                            CheckThat(CanPrintSouvenir==(kind>=5 && Discoveries.Saw(kind,i)),"no unearned prints "+kind+" "+i);
                        if(kind==0) CheckThat(NightTape.Weight(TapeOf(i),TapeEnd(i))>0 &&
                            NightTape.Clip(TapeOf(i),TapeEnd(i))==i,"legal tape page");
                        if(kind==4) {
                            for(int fitId=0;fitId<MaskTicket.Fits;fitId++) {
                                Select("nightFindFit"+fitId); yield return end;
                                CheckThat(CanPrintSouvenir==Discoveries.HasFit(i,fitId),"only earned fittings");
                                CheckThat(chosenFit==fitId && FindingScene==TurnSample.MaskStart+i*MaskTicket.Fits+fitId,
                                    "choose a costume ending");
                            }
                        }
                        checkedItems++;
                    }
                    Shot("pass-find"+kind);
                    if(kind>=6) {
                        Select("nightFindTitle"); yield return end;
                        CheckThat(journalTab==6 && journalPage==4 && journalItem==(kind==CrewMemory.Tune?78:48+4*(kind-6)),"link to crew title");
                        OpenDiscoveries(kind,CollectibleCount(kind)-1); yield return end;
                    }
                    if(kind==CrewMemory.Tune) { Select("nightFindDept3"); yield return end; }
                    int chosen=journalItem,scene=FindingScene,fit=chosenFit;
                    Select("nightFindStart"); yield return end;
                    CheckThat(sample.Index==scene && Trip.IsRehearsal,"rehearse finding");
                    Select("turnHop"); limit=720;
                    while(!SampleFinished && --limit>0) local.Tick();
                    yield return end;
                    CheckThat(SampleFinished && Discoveries.Count==discoveries && !journal.Settle(game,me),"no practice credit");
                    Select("turnFilmList"); yield return end;
                    CheckThat(journalTab==7 && journalPage==kind && journalItem==chosen && (kind!=4 || chosenFit==fit) &&
                        (kind!=CrewMemory.Tune || repairDept==3) && Notes.Shifts==108,"return to exact discovery");
                    BrowseDiscovery(1); yield return end;
                    CheckThat(DiscoveryGroup==0,"next discovery wraps");
                    if(kind>=6) {
                        OpenDiscoveries(kind,chosen); yield return end;
                        if(kind==CrewMemory.Tune) { Select("nightFindDept3"); yield return end; }
                        Select("nightFindStart"); yield return end;
                        Select("turnHop"); limit=720;
                        while(!SampleFinished && --limit>0) local.Tick();
                        yield return end;
                        Select("turnFilmNext"); yield return end;
                        CheckThat(sample.Index==DiscoveryPage.Start,"bypass comparison films "+kind);
                        Select("turnFilmList"); yield return end;
                        CheckThat(journalTab==7 && journalPage==kind && journalItem==0 &&
                            Discoveries.Count==discoveries,"crew journal return from first act");
                    }
                }
                CheckThat(checkedItems==NightFindings.Total,"all finding buttons");
                Debug.Log("FESTIVAL_FIND_OK entries="+checkedItems+" stamps="+discoveries+" titles="+NightStamps.Titles);
                Select("nightFindTab5"); yield return end;
                Select("nightFindTitle"); yield return end;
                CheckThat(journalPage==4 && journalItem==42,"ribbon title button");
                OpenDiscoveries(4,8); yield return end;
                Select("nightFindTitle"); yield return end;
                CheckThat(journalPage==4 && journalItem==36,"costume title button");
                OpenDiscoveries(5,63); yield return end;
                Select("nightFindStart"); yield return end;
                Select("turnHit"); limit=720;
                while(!SampleFinished && --limit>0) local.Tick();
                yield return end;
                Select("turnFilmNext"); yield return end;
                CheckThat(sample.Index==TurnSample.RibbonStart,"ribbon journal ignores the four comparisons");
                Select("turnFilmList"); yield return end;
                CheckThat(journalTab==7 && journalPage==5 && journalItem==0 && Discoveries.Count==discoveries,"wrapped ribbon book");
                Select("nightFindTab3"); yield return end;
                OpenDiscoveries(3,0); yield return end;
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
                ClearDiscoveries();
            } else if(step=="legacy8") {
                string old=File.ReadAllText(path);
                CheckThat(Notes.Version==NightBook.Schema && old.Contains("\"Version\":8") && Notes.Shifts==300 &&
                    Notes.Completed==50 && Stamps.Title==72 && Discoveries.Count==356 && Discoveries.CrewTotal==66 &&
                    Discoveries.ExtraTotal==83 && Discoveries.LateTotal==0 && !journal.SetTitle(73) &&
                    !File.Exists(path+".v8.bak") && File.ReadAllText(path)==old && journal.SetTitle(0) && journal.SetTitle(72) &&
                    File.ReadAllText(path+".v8.bak")==old,"preserve v8");
                Select("nightJournal"); yield return end;
                Select("nightBook7"); yield return end;
                for(int i=CrewMemory.Kick;i<CrewMemory.Sections;i++) {
                    Select("nightFindTab"+i); yield return end;
                    CheckThat(!CanPrintSouvenir && !options.Exists(c=>c.Id=="nightFindPrint" && c.Active),
                        "no invented v8 discoveries "+i);
                    Shot("pass-legacy"+i);
                }
                Select("nightFindTab11"); yield return end;
                CheckThat(CanPrintSouvenir && Discoveries.CrewCount(11)>0,"v8 cards retained");
                Shot("pass-legacy-retained8");
            } else if(step=="legacy7") {
                string old=File.ReadAllText(path);
                CheckThat(Notes.Version==NightBook.Schema && old.Contains("\"Version\":7") && Notes.Shifts==300 &&
                    Notes.Completed==50 && Stamps.Title==60 && Discoveries.Count==276 && Discoveries.CrewTotal==69 &&
                    Discoveries.ExtraTotal==0 && !journal.SetTitle(61) && File.ReadAllText(path)==old &&
                    !File.Exists(path+".v7.bak") && journal.SetTitle(0) && journal.SetTitle(60) &&
                    File.ReadAllText(path+".v7.bak")==old,"preserve v7");
                Select("nightJournal"); yield return end;
                Select("nightBook7"); yield return end;
                for(int i=9;i<CrewMemory.Sections;i++) {
                    Select("nightFindTab"+i); yield return end;
                    CheckThat(!CanPrintSouvenir && !options.Exists(c=>c.Id=="nightFindPrint" && c.Active),
                        "no invented v7 discoveries "+i);
                    Shot("pass-legacy7-"+i);
                }
                Select("nightFindTab8"); yield return end;
                CheckThat(CanPrintSouvenir && Discoveries.CrewCount(8)==12,"v7 cards retained");
                Shot("pass-legacy-retained");
            } else if(step=="legacy6") {
                string old=File.ReadAllText(path);
                CheckThat(Notes.Version==NightBook.Schema && old.Contains("\"Version\":6") &&
                    Notes.Completed==40 && Notes.Shifts==240 && Stamps.Title==47 && Discoveries.Count==190 &&
                    Discoveries.CostumeCount==26 && Discoveries.RibbonCount==56 && Discoveries.CrewTotal==0 &&
                    !journal.SetTitle(49) && File.ReadAllText(path)==old && !File.Exists(path+".v6.bak") &&
                    journal.SetTitle(47) && journal.SetTitle(0) && File.ReadAllText(path+".v6.bak")==old,"preserve v6");
                Select("nightJournal"); yield return end;
                Select("nightBook7"); yield return end;
                for(int i=6;i<=8;i++) {
                    Select("nightFindTab"+i); yield return end;
                    CheckThat(!CanPrintSouvenir && !options.Exists(c=>c.Id=="nightFindPrint" && c.Active),"no fake legacy print "+i);
                    Shot("pass-legacy"+i);
                }
            } else if(step=="legacy5") {
                string old=File.ReadAllText(path);
                CheckThat(Notes.Version==NightBook.Schema && old.Contains("\"Version\":5") &&
                    Notes.Completed==12 && Notes.Escaped==10 && Notes.Shifts==72 &&
                    Stamps.Title==0 && Discoveries.Visitors==11744121 && Discoveries.SelfMenus[1]==33 &&
                    Discoveries.PeerMenus[7]==42 && Discoveries.MenuCount>0 && Discoveries.RibbonCount==0 &&
                    Discoveries.FitCount==0 && !journal.SetTitle(37) && File.ReadAllText(path)==old &&
                    journal.SetTitle(25) && File.ReadAllText(path+".v5.bak")==old,"preserve v5");
                Select("nightJournal"); yield return end;
                Select("nightBook7"); yield return end;
                Select("nightFindTab4"); yield return end;
                Shot("pass-legacy-mask");
                Select("nightFindTab5"); yield return end;
                Shot("pass-legacy-ribbon");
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

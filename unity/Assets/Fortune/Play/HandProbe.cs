#if FESTIVAL_PROBE
using System.Collections;
using UnityEngine;
using C=Sillyeok.NightCatalog;
using T=Sillyeok.NightTape;
using Text=UnityEngine.UI.Text;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        int shownHand=-1,shownMask;
        readonly int[] shownCards=new int[3];
        readonly Text[] handSources=new Text[3],handKinds=new Text[3],handTitles=new Text[3];
        readonly UnityEngine.UI.Text[] shownDetails=new UnityEngine.UI.Text[3];

        int shownTapeMask,handTapeRows;
        readonly Text[] handTapeTitle=new Text[4],handDrawRate=new Text[3];
        readonly Text[,] handTapeRates=new Text[4,3];
        Text handHint,lastHandCaption;
        int recordDepth;
        readonly Text[] recordLabels=new Text[3];

        void CheckHandRow(Text label,string text)
        {
            CheckThat(label && label.isActiveAndEnabled && label.text==text &&
                label.cachedTextGenerator.lineCount==1 && label.cachedTextGenerator.fontSizeUsedForBestFit>=17,
                "readable hand line "+text+" / "+(label?label.cachedTextGenerator.fontSizeUsedForBestFit:0));
        }

        int CheckHandChances(NightKit kit,int mask)
        {
            int cards=0,seen=0,columns=0;
            for(int slot=1;slot<=10;slot++) if((mask&(1<<slot))!=0) {
                CheckHandRow(handDrawRate[columns++],DrawRate(C.Bits(mask)));
                if(!Trip.Taped || kit.FormSlot>=0 || T.Entry(kit,Trip.Leg)!=0 || slot<2 || slot>3) continue;
                cards|=1<<slot;
                int recipe=T.Recipe(kit,slot);
                seen|=1<<recipe;
                if(slot==2 && (mask&8)!=0 && recipe==T.Recipe(kit,3)) continue;
                CheckHandRow(handTapeTitle[slot],T.Names[recipe]+"   ·   찰싹이면 "+TapeDirection(recipe));
                for(int result=0;result<=T.Jackpot;result++) {
                    int count=0;
                    for(int face=0;face<T.Faces;face++) if(T.Pick(recipe,face)==result) count++;
                    if(count==0) CheckThat(attachmentOdds[recipe,result]==null,"no impossible tape payout");
                    else CheckHandRow(handTapeRates[slot,result],T.Results[result]+" "+
                        (count*100m/T.Faces).ToString("0.##",System.Globalization.CultureInfo.InvariantCulture)+"%");
                }
            }
            CheckThat(shownTapeMask==cards && handTapeRows==C.Bits(seen) &&
                handHint.text.Contains("테이프")==(cards!=0),"one strip per eligible attachment");
            CheckHandRow(handHint,handHint.text);
            for(int i=0;i<recordLabels.Length;i++) {
                var row=recordLabels[i];
                if(i>=recordDepth) CheckThat(row==null,"no unrelated counter details");
                else if(i==0 || row!=null) {
                    CheckHandRow(row,row.text);
                    CheckThat(row.cachedTextGenerator.characterCountVisible>=row.text.Length,"counter fits "+row.text);
                }
            }
            return seen;
        }

        void CheckIngredientLabels(Text source,Text title)
        {
            var details=source.GetGenerationSettings(new Vector2(333,35));
            var heading=title.GetGenerationSettings(new Vector2(248,43));
            heading.fontSize=heading.resizeTextMaxSize=27;
            using var measure=new TextGenerator();
            int count=0,low=99;
            for(int team=0;team<C.Families;team++) {
                int start=team*C.PerFamily;
                for(int variant=1;variant<=5;variant++) {
                    int first=start+variant;
                    for(int pair=0;pair<=(variant<=2?1:0);pair++) {
                        int family=pair==0?team:C.Partners[team];
                        for(int part=3;part<=5;part++) {
                            int second=family*C.PerFamily+part;
                            if(first==second) continue;
                            int result=variant<=2?C.FormBase+team*2+pair:
                                NightRecipe.Start+NightRecipe.Pair(first,second);
                            string item=C.Label(result);
                            string origin=C.Label(first)+" + "+C.Label(second);
                            CheckThat(measure.Populate(item,heading) && measure.lineCount==1 &&
                                measure.characterCountVisible>=item.Length && measure.fontSizeUsedForBestFit>=21,
                                "special title "+item+" size="+measure.fontSizeUsedForBestFit);
                            CheckThat(measure.Populate(origin,details) && measure.lineCount==1 &&
                                measure.characterCountVisible>=origin.Length,"ingredient row "+origin);
                            low=Mathf.Min(low,measure.fontSizeUsedForBestFit);
                            count++;
                        }
                    }
                }
            }
            CheckThat(count==288 && low>=18,"combo sources "+count+" smallest="+low);
            Debug.Log("FESTIVAL_HAND_SOURCES_OK combinations="+count+" minimum="+low);
        }

        void CheckCardLabels(UnityEngine.UI.Text label)
        {
            var options=label.GetGenerationSettings(label.rectTransform.rect.size);
            var single=label.GetGenerationSettings(new Vector2(145,28));
            single.fontSize=single.resizeTextMaxSize=19;
            var strip=label.GetGenerationSettings(new Vector2(1230f/4-104,27));
            strip.fontSize=strip.resizeTextMaxSize=18;
            int low=99,count=0,smallest=99;
            using(var measure=new TextGenerator()) {
                for(int code=0;code<=NightRecipe.End;code++) {
                    if(code>=C.SuitBase && !NightRecipe.Is(code)) continue;
                    int part=code%14;
                    if(code<C.FormBase && (part==0 || part>5 && part!=12)) continue;
                    string line=C.Info(code);
                    CheckThat(measure.Populate(line,options) && measure.characterCountVisible>=line.Length,"clipped card "+code);
                    low=Mathf.Min(low,measure.fontSizeUsedForBestFit);
                    string name=C.Label(code);
                    CheckThat(measure.Populate(name,single) && measure.lineCount==1 && measure.characterCountVisible>=name.Length &&
                        measure.fontSizeUsedForBestFit>=16,"strip name "+code+" "+name+" at "+measure.fontSizeUsedForBestFit);
                    for(int size=1;size<=3;size++) {
                        string note=DrawNote(code,size);
                        CheckThat(measure.Populate(note,strip) && measure.lineCount==1 &&
                            measure.characterCountVisible>=note.Length && measure.fontSizeUsedForBestFit>=17,
                            "live draw "+note+" at "+measure.fontSizeUsedForBestFit);
                        smallest=Mathf.Min(smallest,measure.fontSizeUsedForBestFit);
                    }
                    count++;
                }
            }
            Debug.Log("FESTIVAL_HAND_TEXT_OK descriptions="+count+" minimum="+low);
            Debug.Log("FESTIVAL_DRAW_LABELS_OK combinations="+count*3+" min="+smallest);
            CheckThat(count==128+NightRecipe.Count && low>=17,"all possible hand cards "+count+"/"+low);
        }

        readonly UnityEngine.UI.Text[] gearOdds=new UnityEngine.UI.Text[C.Slots],gearNames=new UnityEngine.UI.Text[C.Slots];

        readonly UnityEngine.UI.Text[] gearBases=new UnityEngine.UI.Text[C.Slots];
        int shownForms,shownMenus;
        UnityEngine.UI.Text gearDescription;

        int gearLinks;
        UnityEngine.UI.Text gearLinkedNames;

        void CheckGearLinks(params int[] slots)
        {
            int expected=0;
            string names=null;
            foreach(int slot in slots) {
                CheckThat(Trip.Kits[nightSeat].Items[slot]>=0,"empty ingredient "+slot);
                expected|=1<<slot;
                names=names==null?C.SlotName[slot]:names+" + "+C.SlotName[slot];
            }
            CheckThat(gearLinks==expected,"gear links "+gearLinks+" expected "+expected+" at "+nightSlot);
            CheckThat(expected==0?gearLinkedNames==null:gearLinkedNames && gearLinkedNames.text==names &&
                gearLinkedNames.cachedTextGenerator.fontSizeUsedForBestFit>=18 &&
                gearLinkedNames.cachedTextGenerator.lineCount==1,"gear link names "+names);
        }

        void CheckGearGrid(NightKit kit)
        {
            int mask=kit.Cards(Trip.Boss),seen=0;
            CheckThat(ReadingNight && nightTab==0 && mask!=0 && (game.Picking || game.Phase==Phase.Draw),"gear draw window");
            foreach(int i in GearOrder) {
                CheckThat((seen&(1<<i))==0 && options.Exists(o=>o.Id=="nightSlot"+i && o.Active),"reachable gear "+i);
                seen|=1<<i;
                int code=kit.Items[i];
                int card=(mask&(1<<i))!=0?kit.CardCode(i,Trip.Recipes):code;
                var name=gearNames[i];
                CheckThat(code<0?name==null:name && name.text==C.Label(card) &&
                    name.cachedTextGenerator.fontSizeUsedForBestFit>=17,"gear name "+i+" / "+card);
                if(card!=code) {
                    CheckThat(gearBases[i] && gearBases[i].text=="기본  "+C.Label(code) &&
                        gearBases[i].cachedTextGenerator.fontSizeUsedForBestFit>=16,"original gear "+code);
                    if(NightRecipe.Is(card)) shownMenus++; else shownForms++;
                } else CheckThat(gearBases[i]==null,"stale gear after draw");
                var label=gearOdds[i];
                CheckThat((mask&(1<<i))==0?label==null:label && label.text==DrawRate(C.Bits(mask)) &&
                    label.cachedTextGenerator.fontSizeUsedForBestFit>=18,"gear rate "+i+" cards="+mask);
            }
            CheckThat(seen==(1<<C.Slots)-1,"twelve slots exactly once");
        }

        IEnumerator CheckLinkedSkill()
        {
            var end=new WaitForEndOfFrame();
            trialZone=16;
            bossTrial=false;
            for(uint seed=3816;seed<3944;seed++) {
                var candidate=PracticeRound.RegularStreet(seed,selected,trialZone,Notes.Shelf).State.Night;
                int who=System.Array.FindIndex(candidate.Kits,k=>k.FormSlot==3 && k.CanPlay(3) && NightTransfer.Paired(k));
                if(who<0) continue;
                Practice(seed); displayAt=Clock+135;
                yield return end;
                Select("skip"); yield return end;
                int at=game.Now;
                var kit=Trip.Kits[who];
                CheckThat(game.Picking && Trip.CanTransfer(who) && kit.CanPlay(3),"paired skill in hand");
                Select("nightSeat"+who); yield return end;
                gearDescription=null;
                Select("nightSlot3"); yield return end;
                CheckGearGrid(kit);
                CheckThat(gearDescription && gearDescription.text==C.FormEffect[kit.Form] && SkillFirst(kit),"shown skill comes first");
                CheckGearLinks(1,3);
                Shot("gear-both");
                Select("nightTram"); yield return end;
                CheckThat(!SkillFirst(kit) && Trip.CanTransfer(who),"still shows transfer odds");
                CheckGearLinks(1,2,3);
                Shot("gear-transfer");
                gearDescription=null;
                Select("nightTram"); yield return end;
                CheckThat(SkillFirst(kit) && gearDescription && gearDescription.text==C.FormEffect[kit.Form],"back to skill");
                CheckGearLinks(1,3);
                Select("nightSlot0"); yield return end;
                CheckGearLinks(1,3);
                Select("nightSlot11"); yield return end;
                CheckGearLinks();
                Select("nightClose"); yield return end;
                CheckThat(game.Now==at && game.Turn.Ready==0 && !ReadingNight,"transfer odds never pick");
                Debug.Log("FESTIVAL_LINKED_SKILL_OK seed="+seed+" seat="+who+" tier="+kit.Form);
                yield break;
            }
            CheckThat(false,"no linked skill sample");
        }

        IEnumerator CheckGearOutfits()
        {
            var end=new WaitForEndOfFrame();
            trialZone=24;
            bossTrial=false;
            bool pair=false,three=false,mixed=false,tape=false,traits=false;
            for(uint seed=1926;seed<2006;seed++) {
                Practice(seed); displayAt=Clock+135;
                yield return end;
                Select("skip"); yield return end;
                int now=game.Now;
                for(int seat=0;seat<game.Count;seat++) {
                    var k=Trip.Kits[seat];
                    bool ends=k.Pieces==2 && k.Items[8]/C.PerFamily!=k.Suit;
                    bool suit=k.Pieces==3;
                    bool mix=NightMix.Code(k)>=0;
                    bool outfit=(!pair && ends) || (!three && suit) || (!mixed && mix);
                    bool fix=!tape && k.Form<0;
                    bool habit=!traits && k.Habit.Known && k.Items[6]>=0;
                    if(!outfit && !fix && !habit) continue;
                    Select("nightSeat"+seat); yield return end;
                    if(outfit) {
                        Select("nightSlot7"); yield return end;
                        CheckGearGrid(k);
                        if(ends) {
                            CheckGearLinks(7,9);
                            Shot("gear-ends");
                            Select("nightSlot8"); yield return end;
                            CheckGearLinks(7,9);
                            Shot("gear-other");
                            pair=true;
                        } else {
                            CheckGearLinks(7,8,9);
                            Shot(suit?"gear-three":"gear-mixed");
                            three|=suit; mixed|=mix;
                        }
                    }
                    if(fix) {
                        Select("nightSlot2"); yield return end;
                        CheckGearLinks(1,2);
                        Shot("gear-tape");
                        tape=true;
                    }
                    if(habit) {
                        Select("nightSlot5"); yield return end;
                        CheckGearLinks(4,5,6);
                        Shot("gear-traits");
                        traits=true;
                    }
                    Select("nightClose"); yield return end;
                    CheckThat(game.Now==now && game.Turn.Ready==0 && !ReadingNight,"gear inspection changed play");
                    if(pair && three && mixed && tape && traits) {
                        Debug.Log("FESTIVAL_GEAR_LINKS_OK pair=1 three=1 mixed=1 tape=1 traits=1");
                        yield break;
                    }
                }
            }
            CheckThat(false,"gear coverage "+pair+"/"+three+"/"+mixed+"/"+tape+"/"+traits);
        }

        // Find coverage in real seeded hands. No kit or next draw is edited.
        IEnumerator CheckTapeHands()
        {
            var end=new WaitForEndOfFrame();
            trialZone=16; bossTrial=false;
            int seen=0,dual=0,joined=0;
            const int all=(1<<T.Count)-1;
            for(uint seed=520;seed<904 && seen!=all;seed++) {
                var night=PracticeRound.RegularStreet(seed,selected,trialZone,Notes.Shelf).State.Night;
                int seats=0;
                for(int i=0;i<night.Kits.Length;i++) {
                    var k=night.Kits[i];
                    if(!T.Available(k,night.Leg)) continue;
                    for(int slot=2;slot<=3;slot++) if(k.CanPlay(slot) &&
                        (seen&(1<<T.Recipe(k,slot)))==0) seats|=1<<i;
                }
                if(seats==0) continue;
                Practice(seed); displayAt=Clock+135;
                yield return end;
                Select("skip"); yield return end;
                int at=game.Now;
                for(int i=0;i<game.Count;i++) if((seats&(1<<i))!=0) {
                    focusMouse=false;
                    focus=options.FindIndex(c=>c.Id=="nightSeat"+i);
                    yield return end;
                    CheckThat(game.Picking && game.Now==at && game.Turn.Ready==0 && shownHand==i,
                        "attachment peek without a draw");
                    var k=Trip.Kits[i];
                    seen|=CheckHandChances(k,k.Cards(false));
                    if(shownTapeMask==12) {
                        if(handTapeRows==1) { if(joined++==0) Shot("palm-tapes"); }
                        else if(dual++==0) Shot("palm-split");
                    }
                }
            }
            Debug.Log("FESTIVAL_HAND_TAPE recipes="+C.Bits(seen)+" dual="+dual+" shared="+joined);
            CheckThat(seen==all && dual>0 && joined>0,"every attachment on a live hand "+seen+" / "+dual+" / "+joined);
        }

        // These ordinary practice rounds naturally deal both kinds of
        // counter, including a contact that ages out of the public window.
        IEnumerator CheckHandRecords()
        {
            var end=new WaitForEndOfFrame();
            trialZone=16; bossTrial=false; trialSign=0;
            int covered=0;
            foreach(uint seed in new uint[]{50,62,66,86,266}) {
                Practice(seed); displayAt=Clock+135;
                yield return end;
                Select("skip"); yield return end;
                int seat=seed==50?3:1;
                int last=seed==86?6:seed==62 || seed==66?3:2;
                int guard=7500;
                while(InFight && guard-->0) {
                    if(game.Picking && !game.Turn.Chosen(me)) {
                        int t=game.Turn.Number;
                        if(t==last || seed==50 && t==1) {
                            yield return end;
                            int now=game.Now,ready=game.Turn.Ready;
                            focusMouse=false;
                            focus=options.FindIndex(c=>c.Id=="nightSeat"+seat);
                            yield return end;
                            var kit=Trip.Kits[seat];
                            CheckThat(shownHand==seat && recordDepth==(seed==266 || seed==66?2:1) &&
                                game.Now==now && game.Turn.Ready==ready,"inspect counter before picking "+seed+"/"+t+" shown="+shownHand+" depth="+recordDepth);
                            CheckHandChances(kit,kit.Cards(false));
                            string name;
                            if(seed==266) {
                                CheckHandRow(recordLabels[0],"본인  -2");
                                CheckHandRow(recordLabels[1],"본인  -2");
                                name="double";
                            } else if(seed==66) {
                                CheckHandRow(recordLabels[0],smallName[0]+"  -2");
                                CheckHandRow(recordLabels[1],"적  -2");
                                name="pair";
                            } else if(seed==62) {
                                CheckHandRow(recordLabels[0],"적  -8");
                                name="enemy";
                            } else if(t==1) {
                                CheckHandRow(recordLabels[0],"아직 안 맞음");
                                name="empty";
                            } else if(t==2) {
                                CheckHandRow(recordLabels[0],smallName[1]+"  -8");
                                name="friend";
                            } else {
                                CheckThat(new HandHistory(game,seat,1).Missing==1,
                                    "the public list alone no longer includes this injury");
                                CheckHandRow(recordLabels[0],smallName[0]+"  -6");
                                Shot("palm-history-recalled");
                                handRecall.Reset(); // same public snapshot on a fresh connection
                                yield return end;
                                CheckHandRow(recordLabels[0],"이전 1건 미상");
                                CheckThat(game.Now==now && game.Turn.Ready==ready,"no draw on a fresh connection");
                                name="older";
                            }
                            Shot("palm-history-"+name);
                            covered++;
                        }
                        if(t>=last) break;
                    }
                    StepPractice(local);
                    turnJournal.Observe(game);
                    handRecall.Observe(game);
                }
            }
            CheckThat(covered==6,"six live counter hands "+covered);
            Debug.Log("FESTIVAL_HAND_HISTORY_OK empty=1 friend=1 double=1 enemy=1 older=1 pair=1 recalled=1");
        }

        IEnumerator CheckHands()
        {
            var end=new WaitForEndOfFrame();
            PracticeRate=0; automatic=false; showHands=true;
            Select("nightHome"); yield return end;
            Select("nightSolo"); yield return end;
            selected=2; shiftLevel=0; trialRoutes=new NightRoutes(17021);
            shownForms=shownMenus=0;
            int menuViews=0,grid=0,afterTape=0;
            int liveDraws=0,liveFriends=0,openers=0;
            int shapes=0,previews=0,labels=0,impacts=0,reviews=0,held=0;
            bool forms=false,opener=false,earlier=false,landing=false,two=false;
            for(int run=0;run<6;run++) {
                trialZone=run==5?-1:run*6;
                trialSign=0; bossTrial=run==5;
                Practice((uint)(81081+run*225)); displayAt=Clock+135;
                yield return end;
                Select("skip"); yield return end;
                CheckThat(game.Picking && OnNight,"card trial starts");
                while(InFight && game.Now<70000) {
                    if(game.Picking && !game.Turn.Chosen(me)) {
                        yield return end;
                        CheckThat(PreviewHandOpen && game.Turn.Ready==0,"preview gate");
                        CheckTurnStrip();
                        if(game.Turn.Number==1) Shot("seats-first"+run);
                        if(game.Turn.Number==2) {
                            int waiting=game.Now,choice=game.Turn.Ready;
                            Shot("seats-then"+run);
                            testHoldHands=true;
                            if(run==0) {
                                var original=new FightKeys();
                                original.CopyFrom(keys);
                                try {
                                    CheckThat(keys.Assign(FightKeys.Attack,KeyCode.LeftShift),"reserve Shift for attack");
                                    yield return end;
                                    CheckThat(!HoldingHands && !revealHands && game.Turn.Ready==choice,
                                        "bound Shift never opens preview");
                                    CheckTurnStrip();
                                } finally { keys.CopyFrom(original); }
                            }
                            yield return end;
                            CheckThat(revealHands && shownHand>=0 && game.Now==waiting && game.Turn.Ready==choice,
                                "peek all hands without picking");
                            CheckTurnStrip();
                            Shot("seats-glance"+run);
                            automatic=true;
                            pickingAt=Clock-3;
                            yield return end;
                            CheckThat(autoHeld && revealHands && !game.Turn.Chosen(me) && game.Turn.Ready==choice,
                                "held preview pauses an overdue automatic pick");
                            CheckTicketPrompt("자동 선택 멈춤","Shift 놓으면 계속","손패 보는 중");
                            if(run==0) Shot("hand-hold-auto");
                            testHoldHands=false;
                            yield return end;
                            CheckThat(!autoHeld && pickingAt>Clock-.15f && !game.Turn.Chosen(me),
                                "handoff after reading gives manual input the first chance");
                            CheckTicketPrompt("자동 선택 중","F3로 자동 끄기");
                            held++;
                            automatic=false;
                            CheckThat(!revealHands && game.Now==waiting && game.Turn.Ready==choice,"previous totals restored");
                            CheckTurnStrip();
                            testHoldHands=null;
                            showHands=false;
                            yield return end;
                            CheckTurnStrip();
                            Shot("seats-hand"+run);
                            showHands=true;
                            yield return end;
                        }
                        int now=game.Now;
                        int actors=game.Turn.Number==1?game.Count:2;
                        for(int j=0;j<actors;j++) {
                            int seat=(me+j)%game.Count;
                            focusMouse=false;
                            focus=options.FindIndex(c=>c.Id=="nightSeat"+seat);
                            CheckThat(focus>=0,"card focus");
                            yield return end;
                            var k=Trip.Kits[seat];
                            int mask=k.Cards(Trip.Boss),count=C.Bits(mask);
                            CheckThat(shownHand==seat && shownMask==mask && game.Now==now && game.Turn.Ready==0,
                                "peek keeps hand "+run+"/"+seat+"/"+shownHand+"/"+shownMask);
                            int col=0;
                            CheckHandChances(k,mask);
                            var last=LastCard(seat,new HitBeat(game,Present));
                            if(last!=null && last.Tape>0) {
                                CheckHandRow(lastHandCaption,"직전 개조   "+T.Names[T.Id(last.Tape)]);
                                CheckThat(shownTapeMask==0,"one tape per leg");
                                if(afterTape++==0) Shot("palm-taped");
                            }
                            bool form=false,dish=false;
                            for(int slot=1;slot<=10;slot++) if((mask&(1<<slot))!=0) {
                                int code=k.CardCode(slot,Trip.Recipes);
                                CheckThat(shownCards[col]==code && shownDetails[col].isActiveAndEnabled &&
                                    shownDetails[col].text==C.Info(code),"visible card "+code);
                                CheckHandRow(handTitles[col],C.Label(code));
                                if(code>=C.FormBase) {
                                    bool recipe=NightRecipe.Is(code);
                                    int source=recipe?k.Items[2]:k.Items[1];
                                    CheckHandRow(handKinds[col],recipe?"비밀 메뉴":C.SlotName[slot]+" 변형");
                                    CheckHandRow(handSources[col],C.Label(source)+" + "+C.Label(k.Items[slot]));
                                } else CheckHandRow(handSources[col],C.SlotName[slot]+"   /   "+C.Family[PartImpact.Family(code)]);
                                dish|=NightRecipe.Is(code);
                                form|=code>=C.FormBase && code<C.SuitBase;
                                col++;
                                labels++;
                            }
                            // The employee pass takes focus from the hand. Photograph
                            // each popup while its own labels are still on the canvas.
                            if((shapes&(1<<count))==0) {
                                if(count==3) {
                                    CheckCardLabels(shownDetails[0]);
                                    CheckIngredientLabels(handSources[0],handTitles[0]);
                                }
                                Shot("palm-"+count);
                                shapes|=1<<count;
                            }
                            if(!forms && form) Shot("palm-variant");
                            if(menuViews==0 && dish) Shot("palm-dish");
                            if(!opener && k.Ultimate(Trip.Boss)) { Shot("palm-opener"); opener=true; }
                            if(game.Turn.Number>1 && !earlier && last!=null && count>1 && last.Tape==0) {
                                Shot("palm-last"); earlier=true;
                            }
                            int type=k.Ultimate(Trip.Boss)?4:count;
                            if((grid&(1<<type))==0) {
                                Select("nightSeat"+seat); yield return end;
                                CheckGearGrid(k);
                                Select(type==4?"nightSlot10":"nightSlot1"); yield return end;
                                CheckGearGrid(k);
                                Shot("gear-hand"+type);
                                Select("nightClose"); yield return end;
                                CheckThat(game.Now==now && game.Turn.Ready==0 && !ReadingNight,"gear never picks");
                                grid|=1<<type;
                            }
                            if(!forms && form) {
                                forms=true;
                                Select("nightSeat"+seat); yield return end;
                                gearDescription=null;
                                Select("nightSlot"+k.FormSlot); yield return end;
                                CheckThat(gearDescription && gearDescription.text==C.FormEffect[k.Form],"form detail");
                                CheckGearGrid(k);
                                CheckGearLinks(1,k.FormSlot);
                                Shot("gear-form");
                                Select("nightClose"); yield return end;
                                CheckThat(game.Now==now && !ReadingNight,"form never picks");
                            }
                            if(menuViews==0 && dish) {
                                Select("nightSeat"+seat); yield return end;
                                Select("nightSlot3"); yield return end;
                                CheckThat(nightSeat==seat && nightSlot==3 && ReadingNight,"menu selected");
                                CheckGearGrid(k);
                                CheckGearLinks(2,3);
                                Shot("palm-menu");
                                Select("nightClose"); yield return end;
                                menuViews++;
                            }
                            previews++;
                        }
                        focus=0; focusMouse=false; yield return end;
                        CheckThat(PreviewSeat(true)==me && PreviewSeat(false)==-1,"shift hold and release");
                        if(!two && game.Turn.Number==1) {
                            Select("nightSeat1"); yield return end;
                            CheckThat(!PreviewHandOpen && nightSeat==1 && ReadingNight,"seat click opens same employee");
                            Select("nightSlot3"); yield return end;
                            CheckThat(nightSlot==3 && Trip.Kits[1].Items[3]<0,"potential pair");
                            CheckGearLinks();
                            Shot("palm-candidates");
                            Select("nightClose"); yield return end;
                            two=true;
                        }
                        if(game.Turn.Number>1 && reviews<2) {
                            Select("turnRecap"); yield return end;
                            CheckThat(turnJournal.Pinned && !PreviewHandOpen,"pinned turn priority");
                            testHoldHands=true;
                            yield return end;
                            CheckThat(!revealHands && shownHand<0 && turnJournal.Pinned,"pinned history above hold");
                            testHoldHands=null;
                            Shot("palm-recap"+reviews);
                            if(reviews==0) {
                                yield return CheckPictureNavigation("road");
                                Select("turnRecap"); yield return end;
                            } else {
                                Select("turnPhoto"); yield return end;
                                CheckThat(turnJournal.Selected>=0 && !PreviewHandOpen,"inspect before stamp");
                                var button=options.Find(c=>c.Id==TurnButtons[run%4]);
                                CheckThat(button!=null && ClickOption(button.Bounds.center),"mouse gesture below photo");
                                yield return end;
                                CheckThat(game.Turn.Picks[me]==5+run%4 && !StampTurn(7),"stamp below photo");
                            }
                            reviews++;
                        }
                        if(!game.Turn.Chosen(me)) CheckThat(StampTurn(5+(run%4)),"stamp after preview");
                    }
                    StepPractice(local);
                    turnJournal.Observe(game);
                    var h=game.Latest;
                    if(!InFight || h==null || h.At!=game.Now || h.Drawn==0) continue;
                    displayAt=Clock+135;
                    var flight=new HitBeat(game,Present);
                    CheckThat(!flight.Landed && LastCard(h.From,flight)!=h,"no card leak "+h.At);
                    int offered=TurnJournal.OriginalOffer(game,h);
                    int flag=1<<offered;
                    bool ultimate=h.Drawn-1==Trip.Kits[h.From].Items[10];
                    bool test=offered>0 && !Trip.Transferred(h) && (ultimate?openers==0:
                        (liveDraws&flag)==0 || liveFriends==0 && h.From!=me);
                    if(test) {
                        yield return end;
                        CheckThat(!seatCardNotes[h.From],"no odds before the visible hit");
                    }
                    for(int i=0;i<HitBeat.Flight && InFight;i++) StepPractice(local);
                    if(!InFight) continue;
                    var impact=new HitBeat(game,Present);
                    CheckThat(impact.Landed && LastCard(h.From,impact)==h,"announcement on impact");
                    if(test && !game.Picking && game.Phase==Phase.Fight) {
                        yield return end;
                        string cardName=C.Label(h.Drawn-1);
                        string expected=offered==3?"1/3":offered==2?"50%":"100%";
                        CheckStripLabel(seatCardNotes[h.From],"뽑음 "+cardName+" "+expected);
                        if(h.From!=me) liveFriends++;
                        if(ultimate) {
                            CheckThat(offered==1,"boss opener");
                            openers++;
                            Shot("palm-draw-ultimate");
                        } else {
                            if((liveDraws&flag)==0) Shot("palm-draw-"+offered);
                            liveDraws|=flag;
                        }
                    }
                    if(!landing || h.Drawn>C.FormBase && impacts<8) {
                        yield return end;
                        Shot("palm-impact"+impacts); landing=true;
                    }
                    impacts++;
                }
                CheckThat(Trip.Valid(game) && !PreviewHandOpen,"close on end");
            }
            CheckThat(held>0,"at least one hand held for reading");
            Debug.Log("FESTIVAL_HAND_AUTO_OK held="+held+" early=0");
            CheckThat(liveDraws==14 && openers>0 && liveFriends>0,"visible odds "+liveDraws+"/"+openers+"/"+liveFriends);
            Debug.Log("FESTIVAL_DRAW_SEAT_OK rates=3 friend=1 ultimate=1 early=0");
            CheckThat(afterTape>0,"last landed improvisation on a later hand");
            Debug.Log("FESTIVAL_HAND_TAPED previous="+afterTape);
            yield return CheckHandRecords();
            yield return CheckTapeHands();
            yield return CheckLinkedSkill();
            yield return CheckGearOutfits();
            CheckThat(grid==30,"gear hands "+grid);
            Debug.Log("FESTIVAL_GEAR_GRID_OK slots=12 hands=3 opener=1");
            CheckThat(menuViews>0 && shownMenus>0 && shownForms>0,"draw and inventory agree");
            Debug.Log("FESTIVAL_GEAR_CHOICES_OK forms="+shownForms+" recipes="+shownMenus);
            CheckThat(shapes==14 && forms && opener && earlier && landing && reviews>0 && impacts>=10,
                "hand fixtures "+shapes+"/"+forms+"/"+opener+"/"+earlier+"/"+impacts);
            CheckThat(stripRateMask==14 && stripChecks>0 && stripHands>0 && stripSides>0,
                "strip scenarios "+stripRateMask+"/"+stripHands+"/"+stripSides);
            Debug.Log("FESTIVAL_SEATS_OK rates="+stripRateMask+" seats="+stripChecks+" hands="+stripHands+" totals="+stripSides+" split="+stripBoth);
            Debug.Log("FESTIVAL_HANDS_OK shapes=3 form="+forms+" opener="+opener+" peeks="+previews+
                " labels="+labels+" impacts="+impacts+" recaps="+reviews);
        }
    }
}
#endif

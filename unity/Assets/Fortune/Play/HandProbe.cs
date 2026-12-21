#if FESTIVAL_PROBE
using System.Collections;
using UnityEngine;
using C=Sillyeok.NightCatalog;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        int shownHand=-1,shownMask;
        readonly int[] shownCards=new int[3];
        readonly UnityEngine.UI.Text[] shownDetails=new UnityEngine.UI.Text[3];

        void CheckCardLabels(UnityEngine.UI.Text label)
        {
            var options=label.GetGenerationSettings(label.rectTransform.rect.size);
            var single=label.GetGenerationSettings(new Vector2(145,28));
            single.fontSize=single.resizeTextMaxSize=19;
            int low=99,count=0;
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
                    count++;
                }
            }
            Debug.Log("FESTIVAL_HAND_TEXT_OK descriptions="+count+" minimum="+low);
            CheckThat(count==128+NightRecipe.Count && low>=17,"all possible hand cards "+count+"/"+low);
        }

        IEnumerator CheckHands()
        {
            var end=new WaitForEndOfFrame();
            PracticeRate=0; automatic=false; showHands=true;
            Select("nightHome"); yield return end;
            Select("nightSolo"); yield return end;
            selected=2; shiftLevel=0; trialRoutes=new NightRoutes(17021);
            int menuViews=0;
            int shapes=0,previews=0,labels=0,impacts=0,reviews=0;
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
                                    CheckThat(!revealHands && game.Turn.Ready==choice,"bound Shift never opens preview");
                                    CheckTurnStrip();
                                } finally { keys.CopyFrom(original); }
                            }
                            yield return end;
                            CheckThat(revealHands && shownHand>=0 && game.Now==waiting && game.Turn.Ready==choice,
                                "peek all hands without picking");
                            CheckTurnStrip();
                            Shot("seats-glance"+run);
                            testHoldHands=false;
                            yield return end;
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
                            bool form=false;
                            for(int slot=1;slot<=10;slot++) if((mask&(1<<slot))!=0) {
                                int code=k.CardCode(slot,Trip.Recipes);
                                CheckThat(shownCards[col]==code && shownDetails[col].text==C.Info(code),"visible card "+code);
                                form|=code>=C.FormBase && code<C.SuitBase;
                                col++;
                                labels++;
                            }
                            if((shapes&(1<<count))==0) {
                                if(count==3) CheckCardLabels(shownDetails[0]);
                                Shot("palm-"+count);
                                shapes|=1<<count;
                            }
                            if(!forms && form) { Shot("palm-variant"); forms=true; }
                            if(!opener && k.Ultimate(Trip.Boss)) { Shot("palm-opener"); opener=true; }
                            if(game.Turn.Number>1 && !earlier && LastCard(seat,new HitBeat(game,Present))!=null) {
                                Shot("palm-last"); earlier=true;
                            }
                            if(menuViews==0 && Trip.Recipes && NightRecipe.Id(k)>=0 && k.CanPlay(3) &&
                                (k.Used&NightRecipe.Flag)==0) {
                                Shot("palm-dish");
                                Select("nightSeat"+seat); yield return end;
                                Select("nightSlot3"); yield return end;
                                CheckThat(nightSeat==seat && nightSlot==3 && ReadingNight,"menu selected");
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
                    for(int i=0;i<HitBeat.Flight && InFight;i++) StepPractice(local);
                    if(!InFight) continue;
                    var impact=new HitBeat(game,Present);
                    CheckThat(impact.Landed && LastCard(h.From,impact)==h,"announcement on impact");
                    if(!landing || h.Drawn>C.FormBase && impacts<8) {
                        yield return end;
                        Shot("palm-impact"+impacts); landing=true;
                    }
                    impacts++;
                }
                CheckThat(Trip.Valid(game) && !PreviewHandOpen,"close on end");
            }
            CheckThat(menuViews>0,"see a menu in a real hand");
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

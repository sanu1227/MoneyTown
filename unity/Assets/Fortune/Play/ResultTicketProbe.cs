#if FESTIVAL_PROBE
using System.Collections;
using C=Sillyeok.NightCatalog;
using UnityEngine;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        uint FindQuickResult(bool win)
        {
            for(uint seed=1;seed<100;seed++) {
                var run=new PracticeRound(seed,selected,turns:true,level:shiftLevel);
                while(run.State.Phase!=Phase.Result && run.State.Now<11000) StepPractice(run);
                if(run.State.Won==win && Moment.Finish(run.State)!=null) return seed;
            }
            CheckThat(false,"natural finish "+win);
            return 1;
        }

        void CheckTripTicket()
        {
            var n=Trip;
            CheckThat(ShortResult && n.Final && !n.IsRehearsal &&
                game.Won==(game.Enemy==0),"show the outcome of the last boss");
            string badge="모험   ·   "+Shift.Names[game.Turn.Level];
            CheckNoForecasts();
            VisibleLines(badge);
            foreach(var t in GetComponentsInChildren<UnityEngine.UI.Text>()) {
                if(!t.isActiveAndEnabled || t.color.a<.5f || string.IsNullOrEmpty(t.text)) continue;
                var position=t.rectTransform.anchoredPosition;
                if(position.x<720 || Mathf.Abs(position.y+204) > 3) continue;
                CheckStripLabel(t,t.text);
                CheckThat(t.cachedTextGenerator.fontSizeUsedForBestFit>=(t.text==badge?24:20),
                    "compact verdict and award must stay legible "+t.text);
            }
            VisibleLines(game.Won?"최종 보스전 승리":"최종 보스전 패배");
            string final=FinalBossLine();
            VisibleLines(final);
            CheckThat(final.Contains(game.Won?"보스 체력 ":"팀 체력 ") && final.EndsWith(" → 0"),
                "final contact explains which meter emptied");
            VisibleLines("전체 "+n.Played+"전 "+C.Bits(n.Victories)+"승    ·    승차권 "+n.Tickets+"장");
            CheckResultBounds();
        }

        IEnumerator CheckTicketRoom()
        {
            var end=new WaitForEndOfFrame();
            network=true;
            room=new Report {Playing=true,CanRegroup=true,State=game,Seats=new Seat[game.Count],Self=me};
            for(int i=0;i<game.Count;i++)
                room.Seats[i]=new Seat {Name="파도랜드단골",Online=true,Hero=game.Players[i].Hero,
                    Lobby=i==me,Ready=i!=me};
            reportAt=Clock;
            renderedResult=null;
            yield return end;
            CheckResultBounds();
            SimpleTarget("again");
            SimpleTarget("regroup");
            CheckThat(ShortResult && options[0].Id=="again" && voteHint.text=="선택이 다릅니다\n내 선택  ·  대기실",
                "both votes on the summary");
            if(OnNight) {
                CheckTripTicket();
                CheckPeakLabels(out _,out _);
                SimpleTarget("nightFired");
            }
            Shot(OnNight?"endcard-room-night":"endcard-room");
            focus=options.FindIndex(o=>o.Id=="regroup");
            focusMouse=false;
            Toggle(true); yield return end;
            VisibleLines("경기 종료");
            VisibleLines("Esc   결과로");
            CheckThat(!RevealText("온라인 경기는 계속 진행됩니다"),"no ongoing match warning on results");
            Select("pause"); yield return end;
            CheckThat(!menu && options[focus].Id=="regroup","settings restores the selected vote");
            room.CanRegroup=false;
            renderedResult=null;
            yield return end;
            CheckThat(!options.Exists(o=>o.Id=="regroup") && voteHint.text=="선택해 주세요","legacy rematch");
            yield return CheckResultAlone();
            network=false;
            room=null;
            renderedResult=null;
            yield return end;
        }

        void CheckLastExchange(HitBeat beat,int scene,string expectedVerdict=null)
        {
            bool landed=beat.Landed;
            CheckThat(SimpleFinish && renderBeat.Finisher && renderBeat.Landed==landed &&
                renderBeat.Recap==beat.Recap && renderBeat.Team==beat.Team && renderBeat.Enemy==beat.Enemy,
                "last hit phase "+scene);
            CheckThat(!options.Exists(o=>o.Id=="turnDetails" || System.Array.IndexOf(TurnButtons,o.Id)>=0)
                && !StampTurn(5),"finish cannot pick a new ticket");
            CheckThat(SimpleTarget("pause").x==1476 && SimpleTarget("turnGuide").x==1182,"menu stays in place");
            if(OnNight) SimpleTarget("nightSheet");
            var pos=healthCaption.rectTransform.anchoredPosition;
            // Board places labels by their centre, in the 1600 x 900 canvas.
            CheckThat((pos-new Vector2(220,-46)).sqrMagnitude<1 &&
                healthCaption.text.EndsWith(beat.Team+" / "+game.MaxTeam),
                "fixed team gauge "+scene+" at "+pos+" text "+healthCaption.text);
            CheckStripLabel(healthCaption,healthCaption.text);
            if(!Street) VisibleLines(NameOf(-1)+"    "+beat.Enemy+" / "+game.MaxEnemy);
            bool recap=false,verdict=false;
            foreach(var label in GetComponentsInChildren<UnityEngine.UI.Text>()) {
                if(!label.isActiveAndEnabled || label.color.a<.5f || label.text.Length==0) continue;
                if(label.text.StartsWith("리플레이   ")) {
                    CheckStripLabel(label,label.text);
                    CheckThat(label.rectTransform.anchoredPosition.y> -150 &&
                        label.cachedTextGenerator.fontSizeUsedForBestFit>=25,"rewind appears beside the health gauge");
                    recap=true;
                } else if((label.rectTransform.anchoredPosition-new Vector2(800,-843)).sqrMagnitude<1) {
                    CheckStripLabel(label,expectedVerdict??label.text);
                    verdict=true;
                }
            }
            CheckThat(recap==beat.Recap && verdict==(landed && beat.Recap),"no result ahead of the replay "+scene);
        }

        Impact punchedNumber;
        float tornAt;

        // Check vertices, including both flying ends, against the narrowest
        // number reservation. The camera can lean in either direction.
        void CheckStubBounds()
        {
            float x=0,y=0;
            using(var mesh=new UnityEngine.UI.VertexHelper()) {
                var shape=new DuoArt(mesh,new Rect(0,0,136,76),255,136,76);
                var vertex=new UIVertex();
                for(int step=0;step<=64;step++) {
                    mesh.Clear();
                    shape.HitStub(Board.Sun,step/64f);
                    for(int i=0;i<mesh.currentVertCount;i++) {
                        mesh.PopulateUIVertex(ref vertex,i);
                        // Project each vertex at its most exposed rotation.
                        float dx=Mathf.Abs(vertex.position.x),dy=Mathf.Abs(vertex.position.y);
                        x=Mathf.Max(x,Extent(dx,dy));
                        y=Mathf.Max(y,Extent(dy,dx));
                    }
                }
            }
            CheckThat(x>50 && x<=68 && y>29 && y<=40,"punched ticket clipping "+x+" / "+y);
            Debug.Log("FESTIVAL_TICKET_BOUNDS_OK frames=65 tilt=9 width="+(2*x)+" height="+(2*y));

            float Extent(float a,float b)
            {
                float angle=Mathf.Min(9*Mathf.Deg2Rad,Mathf.Atan2(b,a));
                return a*Mathf.Cos(angle)+b*Mathf.Sin(angle);
            }
        }

        IEnumerator CheckImpactTicket()
        {
            CheckStubBounds();
            var end=new WaitForEndOfFrame();
            selected=2;
            feedback=2;
            Practice(188);
            displayAt=Clock+180;
            while(game.Phase==Phase.Draw && game.Now<300) local.Tick();
            CheckThat(StampTurn(5),"choose for the paper hit");
            int mask=0;
            for(int i=0;i<1200 && InFight && mask!=15;i++) {
                local.Tick();
                var h=game.Latest;
                if(h==null || !h.Double || h.From!=me || h.Delta!=-4 || h.To>=0) continue;
                int age=game.Now-h.At-(int)HitBeat.Flight;
                if(age!=-1 && age!=0 && age!=4 && age!=9) continue;
                yield return end;
                CheckThat(renderBeat.Hit==h && renderBeat.Heavy,"same heavy contact");
                if(age<0) {
                    CheckThat(punchedNumber==null && !renderBeat.Landed && shownFoeDelta==0,"no early punch");
                    mask|=1;
                } else if(age==0) {
                    CheckThat(punchedNumber==h && tornAt==0 && shownFoeDelta==h.Delta,
                        "punch with first HP change");
                    Shot("endcard-punch");
                    for(int setting=0;setting<2;setting++) {
                        feedback=setting;
                        yield return end;
                        CheckThat(punchedNumber==null && shownFoeDelta==h.Delta && headlineShown==h,
                            "unobscured result with effects reduced "+setting);
                    }
                    feedback=2;
                    mask|=2;
                } else if(age==4) {
                    CheckThat(punchedNumber==h && tornAt>0 && tornAt<1,"stubs separate after the hold");
                    Shot("endcard-tear");
                    mask|=4;
                } else {
                    CheckThat(punchedNumber==null,"tear clears before the next action");
                    mask|=8;
                }
            }
            CheckThat(mask==15,"punch coverage "+mask);
            Debug.Log("FESTIVAL_PUNCH_OK hit=1 tear=1 settings=3");
        }

        // The same actor can finish a match with their own seal, capsule
        // or bite. Use actual rolls and verify both views of the last hit.
        IEnumerator CheckSelfFinish()
        {
            var end=new WaitForEndOfFrame();
            selected=0;
            foreach(var item in new[]{
                (seed:19u,line:"보리 자폭  ·  팀 체력 4 → 0"),
                (seed:47u,line:"솜대장 자폭  ·  적 체력 5 → 0  ·  사탕 회복 없음"),
                (seed:59u,line:"건우 자폭  ·  팀 체력 1 → 0")
            }) {
                Practice(item.seed);
                displayAt=Clock+180;
                Impact checkedHit=null;
                while(game.Phase!=Phase.Result && game.Now<32000) {
                    StepPractice(local);
                    if(!Replay || game.Latest==null || game.Latest.From!=game.Latest.To ||
                        game.Latest.Cause==Technique.Basic || game.Now-game.Latest.At!=HitBeat.Flight) continue;
                    checkedHit=game.Latest;
                    yield return end;
                    string health=(checkedHit.To<0?"적 ":"팀 ")+(-checkedHit.Delta)+" → 0";
                    CheckThat(headlineShown==checkedHit && renderBeat.Landed && renderBeat.Finisher,
                        "live self-hit before repeat "+item.seed);
                    CheckStripLabel(hitText[3],health);
                    if(item.seed==19) Shot("endcard-self-hit");
                }
                CheckThat(checkedHit!=null && checkedHit==game.Latest,"self-hit reaches result "+item.seed);
                yield return end;
                CheckThat(ShortResult && game.Latest.From==game.Latest.To &&
                    game.Latest.Cause!=Technique.Basic,"non-basic self-hit "+item.seed);
                VisibleLines(item.line);
                CheckThat(EndedBeforeMyTurn()==(item.seed==59),"only an unused choice gets a notice "+item.seed);
                foreach(var field in GetComponentsInChildren<UnityEngine.UI.Text>())
                    CheckThat(item.seed==59 || !field.isActiveAndEnabled || field.text!=TurnSkipped,
                        "no skipped turn notice after acting");
                if(item.seed==59) {
                    VisibleLines(TurnSkipped);
                    Shot("endcard-unused");
                }
                if(item.seed==19) Shot("endcard-self");
                SimpleClick("viewResult");
                yield return end;
                CheckStripLabel(resultStrike,item.line);
                SimpleClick("viewResult");
                yield return end;
            }
            Debug.Log("FESTIVAL_ENDCARD_SELF_OK seals=1 rivals=1 capsules=1 views=2");
        }

        IEnumerator CheckLastBite()
        {
            var end=new WaitForEndOfFrame();
            foreach(uint seed in new[]{48u,9u}) {
                Practice(seed);
                displayAt=Clock+180;
                while(game.Phase!=Phase.Result && game.Now<32000) StepPractice(local);
                var h=game.Latest;
                bool win=seed==48;
                CheckThat(ShortResult && h!=null && h.Cause==Technique.Bite && game.Won==win &&
                    (win?h.Delta==-1 && game.Team==27 && game.Enemy==0:game.Team==0 && game.Enemy==30),
                    "lethal candy bite without a heal "+seed);
                yield return end;
                string line=win?"솜대장 자폭  ·  적 체력 1 → 0  ·  사탕 회복 없음":
                    "솜대장  →  보리   -3  ·  사탕 회복 없음";
                VisibleLines(line);
                CheckThat(EndedBeforeMyTurn() && game.Turn.Hits[me+1]==0,"not my turn yet "+seed);
                VisibleLines(TurnSkipped);
                Shot(win?"endcard-bite":"endcard-bite-loss");
                SimpleClick("viewResult");
                yield return end;
                CheckStripLabel(resultStrike,line);
                if(win) Shot("endcard-bite-full");
                SimpleClick("viewResult");
                yield return end;
            }
            Debug.Log("FESTIVAL_LAST_BITE_OK enemy=1 team=1 views=2");
        }

        void CheckPeakLabels(out int best,out int worst)
        {
            // Measure both sides from the finished expedition. A different
            // park or opening kit can change either value or the recipient.
            int Highest(bool helps)
            {
                int index=-1;
                NightHighlight found=default;
                for(int i=0;i<NightHighlight.Columns;i++) {
                    var h=Trip.Highlight(me,i);
                    if(!h.Seen || NightHighlight.Helps(i)!=helps) continue;
                    if(found.Seen && (h.Value<found.Value || h.Value==found.Value && h.At>=found.At)) continue;
                    index=i;
                    found=h;
                }
                CheckThat(found.Seen && found.Value>0,"recorded a peak on each side");
                return index;
            }
            best=Highest(true);
            worst=Highest(false);
            var help=Trip.Highlight(me,best);
            var hurt=Trip.Highlight(me,worst);
            string other="적 회복";
            if(worst==NightHighlight.Friendly) {
                // The room scenario deliberately gives all four the same nickname.
                string employee=Roster.Names[game.Players[hurt.To].Hero];
                if(network) employee=(hurt.To+1)+"P "+employee;
                other=hurt.To==me?"자신에게 피해":employee+"에게 피해";
            }
            VisibleLines("최대 한 방");
            VisibleLines("보기 ›");
            VisibleLines((best==NightHighlight.Damage?"적 피해 ":"팀 회복 ")+help.Value);
            VisibleLines(other+" "+hurt.Value);
        }

        IEnumerator CheckGearLink()
        {
            var end=new WaitForEndOfFrame();
            var r=new GearReceipt(Trip,me);
            int now=game.Now,paid=nightPaid;
            int[] hands=(int[])Trip.Kits[me].Items.Clone();
            CheckThat(GearOnTicket && r.Active>0 && r.Active<=r.Owned && r.Slot>=0,"confirmed run equipment");
            VisibleLines("내 장비    "+r.Active+" / "+r.Owned+"칸 발동");
            VisibleLines(C.Label(r.Item));
            var link=SimpleTarget("nightFired");
            CheckThat(link.yMin>575 && link.yMax<745,"gear under ticket, outside voting");
            CheckResultBounds();
            Shot("endcard-gear");
            SimpleClick("nightFired");
            yield return end;
            CheckThat(ReadingNight && nightSlot==r.Slot && nightSeat==me && nightTab==0 &&
                !options.Exists(o=>o.Active && o.Id=="again"),"open the same equipment, no vote");
            CheckStripLabel(gearNames[r.Slot],C.Label(hands[r.Slot]));
            Shot("endcard-gear-slot");
            SimpleClick("nightClose");
            yield return end;
            CheckThat(!ReadingNight && ShortResult && options[focus].Id=="nightFired" &&
                game.Now==now && nightPaid==paid && System.Array.TrueForAll(GearOrder,i=>hands[i]==Trip.Kits[me].Items[i]),
                "return to the same item without rematch, reroll or pay");
            Debug.Log("FESTIVAL_GEAR_RECEIPT_OK filled="+r.Owned+" slots="+r.Active+
                " slot="+r.Slot+" item="+r.Item+" column="+r.Column+" amount="+r.Amount);
        }

        IEnumerator CheckPeakLink()
        {
            var end=new WaitForEndOfFrame();
            string id="nightPeak"+me;
            yield return CheckGearLink();
            CheckPeakLabels(out int best,out int worst);
            var good=Trip.Highlight(me,best);
            var bad=Trip.Highlight(me,worst);
            var row=SimpleTarget(id);
            CheckThat(row.yMin>427 && row.yMax<575 && row.xMin>690 && row.xMax<1542,
                "personal record stays inside the result ticket");
            SimpleClick(id);
            yield return end;
            CheckThat(peakSeat==me && peakGood==best && peakBad==worst &&
                !CanFoldResult && !options.Exists(o=>o.Id=="viewResult"),"same personal photo, no inactive view switch");
            VisibleLines("Esc   결과로");
            Shot("endcard-my-peak");
            int friend=(me+1)%game.Count;
            SimpleClick("nightPeak"+friend);
            yield return end;
            CheckThat(peakSeat==friend && PeakKeys(k=>k==KeyCode.Escape),"close from a teammate");
            yield return end;
            CheckThat(ShortResult && peakSeat<0 && options[focus].Id==id,"back to my highlight, not rematch");
            Debug.Log("FESTIVAL_PERSONAL_PEAK_OK good="+best+"/"+good.Value+" bad="+worst+"/"+bad.Value+" return=1");
        }

        IEnumerator CheckResultTicket()
        {
            var end=new WaitForEndOfFrame();
            PracticeRate=0;
            ticketPointer=new Vector2(32,117);
            yield return CheckImpactTicket();
            yield return CheckSelfFinish();
            yield return CheckLastBite();
            selected=2;
            nightRoutes=new NightRoutes(3271);
            trialRoutes=new NightRoutes(17021);
            int played=0,liveCount=0,replayCount=0,flights=0;
            for(int scene=0;scene<5;scene++) {
                nightMode=scene>=2;
                trialZone=scene==3?5:-1;
                bossTrial=scene==4;
                Practice(scene<2?FindQuickResult(scene==0):(uint)(311+scene));
                yield return end;
                int settled=0;
                bool impact=false,replay=false,flight=false,rewind=false;
                while(game.Phase!=Phase.Result && game.Now<75000) {
                    StepPractice(local);
                    if(game.Phase==Phase.Replay && (scene!=1 || game.Team==0) &&
                        (scene!=2 || Trip.Boss) && !replay) {
                        var beat=new HitBeat(game,game.Now);
                        if(beat.Finisher && !beat.Landed && (beat.Recap?!rewind:!flight)) {
                            if(beat.Recap) rewind=true;
                            else flight=true;
                            displayAt=Clock+45;
                            yield return end;
                            CheckLastExchange(beat,scene);
                            flights++;
                            if(scene==1) Shot(beat.Recap?"endcard-rewind":"endcard-flight");
                        }
                        if(beat.Finisher && beat.Landed && (beat.Recap || !impact)) {
                            impact=true;
                            replay=beat.Recap;
                            displayAt=Clock+45;
                            yield return end;
                            CheckLastExchange(beat,scene);
                            if(replay) replayCount++;
                            else liveCount++;
                            Shot((replay?"endcard-finish":"endcard-impact")+scene);
                            Debug.Log("FESTIVAL_ENDCARD_CONTACT scene="+scene+" replay="+replay+" lines="+VisibleLines());
                        }
                    }
                    if(OnNight && Trip.Scored && Trip.Settled>settled) {
                        settled=Trip.Settled;
                        yield return end;
                    }
                }
                yield return end;
                int now=game.Now;
                bool hasLink=scene==2;
                CheckThat(ShortResult && !detailedBattle && options[0].Id=="again" &&
                    options.Count<=(hasLink?7:scene<2?6:5) && options.Exists(o=>o.Id=="nightPeak"+me)==hasLink &&
                    options.Exists(o=>o.Id=="nightFired")==hasLink,
                    "rematch first, optional tools folded "+scene);
                int shortLines=VisibleLines("/   전체 기록");
                CheckResultBounds();
                if(scene==2) CheckTripTicket();
                CheckNoForecasts();
                VisibleLines(scene>=3?"다시 연습":"다시 플레이");
                VisibleLines("메인 메뉴");
                if(scene>=3) VisibleLines(scene==3?"구역 연습":"보스 연습");
                Shot("endcard-short"+scene);
                if(scene<2) {
                    CheckThat(DescribeFinish(out var title,out var line,out _),"last hit for replay");
                    VisibleLines(title);
                    if(game.Won) VisibleLines("우승");
                    if(game.Prize>=0) {
                        VisibleLines(Roster.Awards[game.Prize]);
                        VisibleLines(Roster.Stats[game.Prize]+"   "+game.Players[game.Star].Stat(game.Prize));
                        CheckThat(!System.Array.Exists(GetComponentsInChildren<UnityEngine.UI.Text>(),t=>t.isActiveAndEnabled &&
                            t.text.Contains(AwardLines[game.Prize])),"save the quote for the full result");
                    }
                    VisibleLines(line);
                    VisibleLines(game.Won?"남은 팀 체력   "+game.Team:"남은 적 체력   "+game.Enemy);
                    VisibleLines("뒷이야기");
                    SimpleClick("ending"); yield return end;
                    CheckThat(endingOpen && !CanFoldResult,"read the epilogue from the short result");
                    Select("closeEnding"); yield return end;
                    CheckThat(!endingOpen && ShortResult && options[focus].Id=="ending","back to the same result");
                    VisibleLines("결정타 다시 보기");
                    VisibleLines("0");
                    SimpleClick("lastPlay");
                    yield return end;
                    CheckThat(PlayingFinish && !CanFoldResult,"finish replay owns input");
                    screenView=review;
                    try {
                        for(int i=0;i<Gestures.Length;i++)
                            CheckThat(FinishName(5+i)==Gestures[i],"replay uses the same card name "+i);
                    } finally { screenView=null; }
                    Activate("return");
                    yield return end;
                    CheckThat(film==null && ShortResult && options[focus].Id=="lastPlay","return to the ticket");
                    played++;
                } else if(!Trip.IsRehearsal) {
                    yield return CheckPeakLink();
                    SimpleClick("nightPhoto");
                    yield return end;
                    CheckThat(nightPhoto && ShortResult,"view group photo");
                    Shot("endcard-photo");
                    SimpleClick("nightPhoto");
                    yield return end;
                }
                SimpleClick("viewResult");
                yield return end;
                int rows=VisibleLines("/   간단히");
                VisibleLines("사건 도감");
                if(!OnNight) VisibleLines("총 "+game.Turn.Draws+"턴");
                CheckThat(fullResult && rows>shortLines && options[0].Id=="again","full stats reachable");
                SimpleTarget("turnGuide");
                SimpleTarget(OnNight?"nightSheet":"album");
                if(scene==1 || scene==2) Shot("endcard-full"+scene);
                SimpleClick("viewResult");
                yield return end;
                CheckThat(ShortResult && game.Now==now && !detailedBattle,"same result after expanding");
                if(scene==0 || scene==2) yield return CheckTicketRoom();
                Debug.Log("FESTIVAL_ENDCARD_LABELS scene="+scene+" simple="+shortLines+" full="+rows);
            }
            CheckThat(liveCount==5 && replayCount==4 && flights>0,"last exchange coverage");
            Debug.Log("FESTIVAL_ENDCARD_PHASES_OK live="+liveCount+" recap="+replayCount+" flights="+flights);
            SimpleClick("again");
            yield return end;
            CheckThat(ShortPreview && Trip.IsRehearsal && !fullResult,"fresh preview after rematch");
            ticketPointer=null;
            Debug.Log("FESTIVAL_ENDCARD_OK results=5 replays="+played+" rematch=1 votes=4");
        }
    }
}
#endif

#if FESTIVAL_PROBE
using System.Collections;
using UnityEngine;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        Vector2 backdropShift,actorShift;
        bool watchQuick;
        int quickFaces;
        void CheckQuickFaces()
        {
            ui.Begin();
            watchQuick=true;
            quickFaces=0;
            for(int stage=0;stage<3;stage++) {
                int face=4+NightCatalog.Stage.Length+stage;
                ChainHead(face,345+360*stage,440,44,Board.Sun);
                HitFace(face,345+360*stage,49,false,false,0);
            }
            ui.End();
            CheckThat(quickFaces==7,"all quick opponent portraits");
            Debug.Log("FESTIVAL_QUICK_FACES_OK rivals=3 directions=2");
        }

        UnityEngine.UI.Text chainLabel,chainOwner,myNumberTag,myOrderName;
        int myNumber,seenOrder,queueSeats,queueHeroes;
        // Inspect actual Unity text layout for a local ticket in every seat.
        // Each room here is an isolated view of a real opening draw.
        void CheckTicketNames()
        {
            int samples=0,full=0,smallest=21;
            var groups=new[]{
                new[]{"파도랜드단골","대관람차조종","팝콘만열통째","사탕먹고도망"},
                new[]{"야간근무대장","야간순찰대장","야간순찰반장","야간매점점장"},
                new[]{"나","상대","자기","밤근무"}
            };
            network=true;
            for(int count=2;count<=4;count++) {
                var heroes=new int[count];
                for(int i=0;i<count;i++) heroes[i]=i;
                var match=new Match((uint)(1413+count),heroes).WithTurns(true);
                game=match.State;
                while(game.Phase==Phase.Draw) match.Tick();
                CheckThat(game.Picking,"number test opening");
                room=new Report {Playing=true,State=game,Seats=new Seat[count]};
                visibleTurn=new TurnReadout(game,new HitBeat(game,game.Now));
                foreach(var names in groups) {
                    for(int i=0;i<count;i++) room.Seats[i]=new Seat {Name=names[i],Hero=i,Online=true};
                    ShortNames();
                    for(me=0;me<count;me++) {
                        room.Self=me;
                        myNumber=-1;
                        myOrderName=myNumberTag=null;
                        ui.Begin();
                        OrderLine(451,744,887,visibleTurn,false);
                        ui.End();
                        Canvas.ForceUpdateCanvases();
                        CheckMyNumber();
                        int others=((1<<count)-1)^(1<<me);
                        CheckThat(queueSeats==others && queueHeroes==others,"one portrait per other player");
                        CheckThat(myOrderName.text!="나" && myOrderName.text!="상대" && myOrderName.text!="자기","reserved order aliases");
                        if(names[me].Length==MaxNickname) {
                            CheckStripLabel(myOrderName,names[me]);
                            var label=myOrderName.rectTransform;
                            var tag=myNumberTag.rectTransform;
                            CheckThat(label.anchoredPosition.x+label.rect.width*.5f<=tag.anchoredPosition.x-tag.rect.width*.5f,
                                "local name before tag");
                            smallest=Mathf.Min(smallest,myOrderName.cachedTextGenerator.fontSizeUsedForBestFit);
                            full++;
                        }
                        samples++;
                    }
                }
                if(count==2) CheckSettingsClock(match);
            }
            CheckRoomExit();
            me=selected;
            CheckThat(samples==27,"all order widths");
            Debug.Log("FESTIVAL_TURN_NAMES_OK views="+samples);
            Debug.Log("FESTIVAL_ORDER_FACES_OK views="+samples);
            CheckThat(full==18 && smallest>=18,"full order names "+full+" font="+smallest);
            Debug.Log("FESTIVAL_ORDER_LONG_OK views="+full+" min="+smallest);
        }

        void CheckMyNumber()
        {
            var turn=game.Turn;
            CheckThat(myNumber>=0 && turn.Order[myNumber]==me,"local number follows the revealed order");
            if(visibleTurn.Owner==me && chainOwner!=null) {
                CheckStripLabel(myOrderName,"내 차례");
            } else if(turn.StandIn==me+1) {
                CheckStripLabel(myOrderName,"내가 대역");
            } else {
                CheckStripLabel(myNumberTag,"나");
                string label=myOrderName.text;
                CheckThat(label==NameOf(me) || label==smallName[me],"correct local name");
                CheckStripLabel(myOrderName,label);
            }
            seenOrder|=visibleTurn.Position==myNumber?2:visibleTurn.Position>myNumber?4:1;
        }
        readonly int[] chainActors=new int[4],chainPartners=new int[4];
        float chainRight;
        readonly UnityEngine.UI.Text[] chainRuns=new UnityEngine.UI.Text[4];
        int chainPunches,chainSamples;
        int chainIcons,railMerged;
        int chainStart,chainLength,railFrames,railSwitch,railMax,railPairs,railHidden;

        void CheckChainLine(bool flight)
        {
            var beat=new HitBeat(game,Present);
            var t=game.Turn;
            var line=visibleTurn;
            var trail=new TurnChain(game,beat,line);
            var limit=new TurnLimit(game,beat);
            bool open=trail.Shown && !limit.Drawing && !limit.Pending;
            if(!limit.Drawing) CheckMyNumber();
            CheckThat(open==(chainLength>0) && open==(chainOwner!=null) && open==(chainLabel!=null),
                "no chain over the ticket rule");
            if(!open) return;
            railFrames++;
            if(flight) railHidden++;
            CheckThat(trail.Count==chainLength && trail.First==chainStart &&
                chainLength==line.Hits(line.Owner) && chainStart+chainLength==game.Hits.Count-(flight?1:0),
                "chain length before contact");
            int owner=line.Owner;
            string name=owner>=0?smallName[owner]:Street?"적 무리":"상대";
            CheckStripLabel(chainOwner,owner==me?"내 차례":name+" 차례");
            CheckThat(chainRight<=436 && chainIcons>=1 && chainIcons<=chainLength,"chain stays before first seat");
            CheckStripLabel(chainLabel,chainIcons>1?chainLength+"연쇄":
                HitBeat.PartnerOf(game,game.Hits[chainStart])>=0?"합동":chainLength>1?"연속":"대신");
            bool pair=false;
            for(int i=0;i<chainLength;i++) {
                int index=chainStart+i;
                var h=game.Hits[index];
                int unit=Street?Trip.Pack.Trail[index].By:-1;
                int face=h.From>=0?game.Players[h.From].Hero:
                    Street?unit<0?-1:4+Trip.UnitArt(unit):OnNight?4+Trip.Enemy:4+NightCatalog.Stage.Length+game.Stage;
                int who=HitBeat.PartnerOf(game,h);
                int mate=who>=0?game.Players[who].Hero:-1;
                CheckThat(face==chainActors[i] && chainPartners[i]==mate && h.Order==i &&
                    h.At+HitBeat.Flight<=Present,"public chain actor "+i);
                pair|=mate>=0;
            }
            int expected=chainIcons==1 && !trail.HandedOff && owner>=0?chainLength:0;
            CheckThat(chainPunches==expected,"ticket follows landed contacts of one employee");
            for(int i=0;i<chainLength;i+=trail.RunLength(game,i)) {
                int run=trail.RunLength(game,i);
                if(run>1) CheckStripLabel(chainRuns[i],run+"타");
                else CheckThat(chainRuns[i]==null,"single contact has no multiplier");
            }
            if(!flight && expected>0 && (chainSamples&(1<<expected))==0) {
                chainSamples|=1<<expected;
                Shot("repeat-"+expected);
            }
            if(!flight && chainIcons<chainLength && railMerged++==0) Shot("links-merged");
            if(!flight && railMax<chainLength) { railMax=chainLength; Shot("links-"+railMax); }
            if(!flight && pair && railPairs++==0) Shot("links-pair");
            if(!flight && trail.HandedOff && !pair && railSwitch++==0) Shot("links-assist");
        }

        Impact headlineShown;
        readonly UnityEngine.UI.Text[] hitText=new UnityEngine.UI.Text[5];
        readonly string[] hitLabels=new string[5];
        int watchedFrom,watchedPartner,watchedTarget,watchedItem;
        void WatchHit(int index,string text)
        {
            hitText[index]=ui.LastDropText;
            hitLabels[index]=text;
        }

        void CheckFaces(Impact h)
        {
            int Expected(int seat,bool acting)
            {
                if(seat>=0) return game.Players[seat].Hero;
                if(!OnNight) return 4+NightCatalog.Stage.Length+game.Stage;
                if(!Street) return 4+Trip.Enemy;
                var trace=Trip.Pack.Trail[game.Hits.IndexOf(h)];
                int unit=acting?trace.By:trace.To;
                return unit<0?-1:4+Trip.UnitArt(unit);
            }
            CheckThat(watchedFrom==Expected(h.From,true) && watchedTarget==Expected(h.To,false) &&
                watchedPartner==ExpectedMate(h),"last contact faces, not queued action");
            for(int i=0;i<5;i++) if(i!=2 || hitText[i]!=null) CheckStripLabel(hitText[i],hitLabels[i]);
            if(h.Drawn>0) CheckThat(watchedItem<0,"the draw is not the cause");
            if(watchedItem>=0) CheckThat(watchedItem==h.Source-1 && h.Drawn==0 &&
                hitLabels[1]==NightCatalog.Label(watchedItem),"source name and icon");
        }

        int ExpectedMate(Impact h)
        {
            var job=OnNight?Trip.TuneAt(Trip.Leg):default;
            int who=job.Matches(h)?job.Mate:h.Partner;
            return who>=0?game.Players[who].Hero:-1;
        }

        void CheckFaceNames()
        {
            var field=hitText[3];
            var options=field.GetGenerationSettings(new Vector2(139,49));
            options.fontSize=options.resizeTextMaxSize=23;
            int low=99,labels=0;
            using(var measure=new TextGenerator()) {
                foreach(string word in NightCatalog.Stage) {
                    string line=word+"B";
                    CheckThat(measure.Populate(line,options) && measure.lineCount==1 &&
                        measure.characterCountVisible>=line.Length && measure.fontSizeUsedForBestFit>=17,
                        "rival name "+line+" at "+measure.fontSizeUsedForBestFit);
                    low=Mathf.Min(low,measure.fontSizeUsedForBestFit);
                    labels++;
                }
            }
            Debug.Log("FESTIVAL_NAMES_OK rivals="+labels+" minimum="+low);
        }

        readonly UnityEngine.UI.Text[] summaryCounts=new UnityEngine.UI.Text[3];
        UnityEngine.UI.Text summaryHealth,summaryNote,summaryClock,summaryScope;
        UnityEngine.UI.Text summaryObjective,summaryRule,summaryHint;
        int summaryIndex;

        UnityEngine.UI.Text menuClockText;
        int menuClockColor;
        UnityEngine.UI.Text leaveMessage;

        // Exercise the actual button bounds without opening or dropping a
        // live connection. Reuse the four-player opening from CheckTicketNames.
        void CheckRoomExit()
        {
            CheckThat(link==null && game.Picking,"offline copy of a room for exit tests");
            var previous=page;
            var session=room;
            bool wasInternet=internet;
            int before=game.Now,ready=game.Turn.Ready;
            void Draw() {
                menuClockText=leaveMessage=null;
                ui.Begin();
                PaintPage();
                Canvas.ForceUpdateCanvases();
                CheckMenuTargets();
                CheckStripLabel(menuClockText,"자동 선택까지  8초");
            }
            for(int test=0;test<3;test++) {
                bool host=test==0;
                internet=test!=2;
                network=true;
                room=session;
                game=room.State;
                me=room.Self=test==1?1:0;
                page=Page.Game;
                if(host) {
                    RequestExit();
                    CheckThat(Clock<closeUntil,"closing the host room needs confirmation");
                }
                Toggle();
                CheckThat(closeUntil==0 && !leavingRun,"clear old confirmation");
                Draw();
                var exit=options.Find(c=>c.Id=="exit").Bounds;
                CheckThat(ClickOption(exit.center),"first click on room exit");
                Draw();
                CheckThat(leavingRun && CanRetire && options.Count==2 && options[focus].Id=="pause" &&
                    !ClickOption(exit.center) && !StartVolume(VolumeTrack(1).center),"double click cannot leave room");
                CheckStripLabel(leaveMessage,host?"모든 참가자가 나가고 방 코드가 만료됩니다.":"나가면 이 경기로 돌아올 수 없습니다.");
                if(test<2) Shot(host?"settings-host-close":"settings-guest-leave");
                Confirm(options[focus].Id);
                Activate("retireRun");
                CheckThat(!menu && !leavingRun && room==session && game.Now==before &&
                    game.Turn.Ready==ready,"resume the same room on default confirm");
                Toggle();
                Draw();
                ClickOption(exit.center);
                Draw();
                MoveChoice(1);
                CheckThat(options[focus].Id=="retireRun","deliberate exit requires moving focus");
                Confirm(options[focus].Id);
                CheckThat(page==Page.Home && !menu && game==null && room==null && !network,"deliberate room exit");
            }
            internet=wasInternet;
            page=previous;
            Debug.Log("FESTIVAL_ROOM_EXIT_OK host=1 guest=1 lan=1 resume=3 confirm=3");
        }

        // Hold the outgoing command until the next redraw, as a remote
        // report would. The same Match below accepts the recorded stamp.
        sealed class PendingStamp : IRoomLink
        {
            public int Sent,Pick,Run,Turn;
            public bool ReadingOnly;
            public string Operation;
            public bool Closed { get; set; }
            public string Failure => null;
            public string Take(System.Func<string,string,bool> showEarlier=null) => null;
            public System.Threading.Tasks.Task Command(string op,int value=0,int run=0,int screen=0)
            {
                if(ReadingOnly ? !Reading.IsCommand(op) : op!="stamp")
                    throw new System.InvalidOperationException("unexpected room command "+op);
                Operation=op;
                Sent++; Pick=value; Run=run; Turn=screen;
                return System.Threading.Tasks.Task.CompletedTask;
            }
            public System.Threading.Tasks.Task Leave() => System.Threading.Tasks.Task.CompletedTask;
            public void Dispose() => Closed=true;
        }

        void CheckSettingsClock(Match match)
        {
            // Use a local two-seat match with the real room timer. Paint
            // synchronously so no live socket or second player is needed.
            var previous=page;
            bool wasAuto=automatic;
            int before=sentTurn;
            float last=sentAt;
            page=Page.Game; menu=true; automatic=false; sentTurn=-1;
            me=room.Self=1;
            var turn=game.Turn;
            void Draw(string state,int color,string shot=null) {
                menuClockText=null;
                ui.Begin();
                PaintPage();
                Canvas.ForceUpdateCanvases();
                if(state==null) CheckThat(menuClockText==null,"no stale menu timer");
                else {
                    CheckStripLabel(menuClockText,state);
                    CheckThat(menuClockColor==color && menuClockText.cachedTextGenerator.fontSizeUsedForBestFit>=25,
                        "visible menu clock "+state);
                }
                if(shot!=null) Shot(shot);
            }
            Draw("자동 선택까지  8초",Board.Sun);
            for(int i=0;i<Frame.Rate*5;i++) match.Tick();
            Draw("자동 선택까지  3초",Coral,"settings-clock");
            CheckMenuTargets();
            KeyAction("keyEdit");
            Draw("자동 선택까지  3초",Coral,"settings-keys");
            KeyAction(KeyIds[KeyOrder[0]]);
            for(int i=0;i<Frame.Rate;i++) match.Tick();
            Draw("자동 선택까지  2초",Coral,"settings-key-input");
            ListenForKey(pendingKeys[KeyOrder[1]]);
            CheckThat(contested!=KeyCode.None,"exercise replacement dialog");
            Draw("자동 선택까지  2초",Coral,"settings-key-swap");
            KeyAction("keyKeep");
            KeyAction("keyDiscard");
            CheckThat(!turn.Chosen(me) && turn.Seconds==2,"reading settings cannot select");
            CheckThat(link==null,"isolated automatic stamp");
            int lastRun=room.Run;
            room.Run=37;
            var post=new PendingStamp();
            link=post;
            int pick=5+(turn.Id+me)%4;
            pickingTurn=turn.Id;
            // Repeat the same opening with four overlays. Hold back the
            // acknowledgement until the settings page can show all states.
            for(int i=0;i<4;i++) {
                turnGuide=i==0; nightSheet=i==1; inspecting=i==2; menu=i==3;
                sentTurn=-1;
                automatic=false; pickingAt=Clock-1;
                AdvanceTurns();
                CheckThat(TicketsCovered && !StampTurn(5) && post.Sent==i,"no click through panel "+i);
                automatic=true; pickingAt=Clock-.4f;
                AdvanceTurns();
                CheckThat(!StampTurn(6) && post.Sent==i && !turn.Chosen(me),"manual chance before F3 "+i);
                if(menu) Draw("자동 선택 중   ·   2초",Board.Aqua,"settings-auto");
                post.Closed=true;
                pickingAt=Clock-.5f;
                AdvanceTurns();
                CheckThat(post.Sent==i,"no stamp after disconnect");
                post.Closed=false;
                AdvanceTurns();
                AdvanceTurns();
                CheckThat(post.Sent==i+1 && post.Run==room.Run && post.Turn==turn.Id && post.Pick==pick &&
                    !turn.Chosen(me) && Mailing(turn) && manualTipTurn<0,"single covered stamp "+i);
            }
            Draw("보내는 중   ·   2초",Board.Aqua,"settings-sent");
            CheckThat(match.Stamp(me,post.Turn,post.Pick),"room accepts the first stamp");
            sentAt=Clock-1;
            AdvanceTurns();
            CheckThat(post.Sent==4,"no repeat on acknowledgement");
            Draw("선택 완료   ·   2초",Board.Aqua,"settings-locked");
            link=null;
            room.Run=lastRun;
            CheckThat(match.Stamp(0,turn.Id,5),"second seat ready");
            match.Tick();
            CheckThat(!game.Picking && turn.Picks[me]==pick && turn.TimedOut==0,"F3 before timeout");
            Debug.Log("FESTIVAL_COVERED_AUTO_OK panels=4 early=0 manual=0 offline=0 duplicates=0 accepted=1");
            Draw(null,0);
            CheckComicClock(match);
            sentTurn=before; sentAt=last; automatic=wasAuto;
            page=previous; menu=false; focus=0;
            ClearChoices(options);
            Debug.Log("FESTIVAL_MENU_CLOCK_OK seconds=8,3,2 keys=3 auto=1 pending=1 locked=1 reveal=1");
        }

        UnityEngine.UI.Text comicClock,comicLead;
        void CheckComicClock(Match match)
        {
            // Keep the two actual hands from the settings check. Find their
            // first printable event and let the room count down normally.
            int guard=12000;
            while(--guard>0 && game.Phase!=Phase.Result && !(game.Picking && game.Turn.CutCount>0)) {
                if(game.Picking)
                    for(int seat=0;seat<game.Count;seat++) match.Stamp(seat,game.Turn.Id,6);
                match.Tick();
            }
            CheckThat(game.Picking && game.Turn.CutCount>0,"room has a comic before the next hand");
            var t=game.Turn;
            menu=automatic=false;
            sentTurn=-1;
            var post=new PendingStamp();
            float priorReport=reportAt;
            reportAt=Clock;
            link=post;
            AdvanceTurns();
            ComicAction("turnCut");
            CheckThat(ComicOpen && !StampTurn(8),"read the previous strip without a pick");
            comicAt=Clock-2;
            void Draw(string clock,string shot=null) {
                comicClock=null;
                ui.Begin();
                PaintPage();
                Canvas.ForceUpdateCanvases();
                CheckStripLabel(comicClock,clock+"    /    모두 고르면 닫혀");
                var c=comic[comicIndex];
                CheckThat(c.Mate==0 && c.From==1 && c.To==c.From,"paired hit on the opener");
                CheckStripLabel(comicLead,"2P 상대 + 1P 나   /   합동기 오발");
                CheckThat(CutName(c,1,true)==Roster.Names[1] && CutName(c,0,true)==Roster.Names[0],
                    "printed strip uses character names");
                CheckThat(comicClock.cachedTextGenerator.fontSizeUsedForBestFit>=20,"readable comic timer");
                if(shot!=null) Shot(shot);
            }
            Draw("자동 선택까지  8초");
            for(int i=0;i<6*Frame.Rate;i++) match.Tick();
            Draw("자동 선택까지  2초","comic-choose");
            automatic=true;
            Draw("자동 선택 중   ·   2초");
            pickingAt=Clock-1;
            AdvanceTurns();
            CheckThat(ComicOpen && post.Sent==1 && post.Turn==t.Id && !t.Chosen(me),"stamp during strip");
            Draw("보내는 중   ·   2초");
            CheckThat(match.Stamp(me,post.Turn,post.Pick),"comic stamp accepted");
            Draw("선택 완료   ·   2초","comic-wait");
            CheckThat(match.Stamp(0,t.Id,5),"other player ready");
            match.Tick();
            AdvanceTurns();
            CheckThat(!ComicOpen && !game.Picking && t.TimedOut==0 && post.Sent==1,
                "comic closes early once everyone picked");
            link=null;
            reportAt=priorReport;
            Debug.Log("FESTIVAL_COMIC_CLOCK_OK states=5 sent=1 timeout=0 early=1");
        }

        void CheckMenuTargets()
        {
            CheckThat(focus>=0 && focus<options.Count && options[0].Id=="pause","safe resume option");
            for(int i=0;i<options.Count;i++) {
                var b=options[i].Bounds;
                CheckThat(b.width>=52 && b.height>=52 && b.xMin>0 && b.xMax<1600 &&
                    b.yMin>0 && b.yMax<900,"menu bounds "+options[i].Id);
                for(int j=0;j<i;j++) CheckThat(!b.Overlaps(options[j].Bounds),"menu overlap "+options[i].Id);
            }
        }

        // Follow the actual primary-click path. Only an unclaimed floor
        // press falls through to the player's fight binding.
        void CheckArenaClicks()
        {
            var old=new FightKeys();
            old.CopyFrom(keys);
            automatic=nightMode=network=false;
            selected=me=2;
            var misses=new[]{
                new Vector2(-10,345), new Vector2(1600,367), new Vector2(500,-60), new Vector2(800,916),
                new Vector2(20,85),new Vector2(1177,44),new Vector2(1580,198),new Vector2(120,616),
                new Vector2(642,647),new Vector2(953,680),new Vector2(1264,620),new Vector2(1592,655),
                new Vector2(122,779),new Vector2(37,840)
            };
            void Click(Vector2 spot)
            {
                previousMouse=spot;
                if(!ClickOption(spot)) ReadFightControls(k=>k==KeyCode.Mouse0,k=>false);
            }
            for(int n=0;n<8;n++) {
                keys.Reset(false);
                int bound=n&3;
                CheckThat(keys.Assign(FightKeys.Attack+bound,KeyCode.Mouse0,true),"bind floor");
                ControlHints();
                local=new PracticeRound((uint)(6200+n),me,turns:true);
                game=local.State;
                Go(Page.Game);
                while(game.Phase==Phase.Draw) local.Tick();
                int inputs=game.Players[me].Inputs;
                ui.Begin(); PaintPage();
                foreach(var point in misses) Click(point);
                var t=game.Turn;
                CheckThat(game.Picking && !t.Chosen(me) && game.Players[me].Inputs==inputs,"empty UI never chooses");
                Click(new Vector2(14,506));
                Click(new Vector2(805,421));
                CheckThat(!t.Chosen(me) && game.Players[me].Inputs==inputs,"background and target never submit "+n);
                int want=n<4?(bound+1)%4:bound;
                Click(TicketBounds(want).center);
                Click(TicketBounds((want+1)%4).center);
                CheckThat(t.Picks[me]==5+want && game.Players[me].Inputs==inputs+1,"one chosen gesture "+n);
            }
            previousMouse=ui.Pointer();
            keys.CopyFrom(old);
            ControlHints();
            Debug.Log("FESTIVAL_ARENA_CLICKS_OK margins="+(8*misses.Length)+" cards=8 ignoredFloor=16");
        }

        void CheckVolumeDrag()
        {
            int music=musicLevel,effects=effectsLevel;
            bool quiet=silent;
            if(silent) AdjustAudio("mute");
            for(int row=0;row<2;row++) {
                var bar=VolumeTrack(row);
                foreach(var c in options) CheckThat(!bar.Overlaps(c.Bounds),"volume track "+c.Id);
                int other=row==0?effectsLevel:musicLevel;
                int Level() => row==0?musicLevel:effectsLevel;
                var press=bar.center;
                int before=voice;
                CheckThat(ClickOption(press) && Level()==5 && volumeDrag==row,"click at 50 percent");
                for(int i=0;i<=10;i++) {
                    DragVolume(new Vector2(bar.x+BarStep*i,press.y),true);
                    CheckThat(Level()==i && (row==0?effectsLevel:musicLevel)==other &&
                        PlayerPrefs.GetInt(row==0?"festival.music":"festival.effects")==i,"volume step "+row+"/"+i);
                }
                DragVolume(new Vector2(-100,press.y+90),true);
                CheckThat(Level()==0 && voice==before,"drag left and stay quiet");
                DragVolume(new Vector2(1660,press.y-90),true);
                CheckThat(Level()==10 && voice==before,"drag right and stay quiet");
                DragVolume(press,false);
                DragVolume(press,true);
                CheckThat(Level()==10 && volumeDrag<0 && voice==before+row,"one effects sample at release");
            }
            AdjustAudio("mute");
            int heard=voice;
            CheckThat(ClickOption(VolumeTrack(1).center),"edit while muted");
            DragVolume(default,false);
            CheckThat(silent && effectsLevel==5 && EffectVolume==0 && heard==voice,"muted drag stays muted");
            musicLevel=music; effectsLevel=effects; silent=quiet;
            ApplyMix(false);
            Debug.Log("FESTIVAL_MIX_DRAG_OK rows=2 levels=11 samples=1 muted=1");
        }

        IEnumerator CheckSoloMenu()
        {
            var end=new WaitForEndOfFrame();
            automatic=false; nightMode=true; bossTrial=false; trialZone=-1;
            Practice(77809);
            yield return end;
            while(game.Phase==Phase.Draw) local.Tick();
            yield return end;
            CheckThat(InFight && game.Picking && !Trip.IsRehearsal,"regular night first turn");
            int tick=game.Now,turn=game.Turn.Id;
            int shifts=Notes.Shifts,original=feedback;
            bool priorCamera=fixedCamera;
            var sessionBefore=game;
            CheckThat(!StartVolume(VolumeTrack(0).center),"no mixer on the field");
            Select("pause"); yield return end;
            CheckThat(CanRetire && !leavingRun && options[focus].Id=="pause","come back first");
            CheckMenuTargets();
            CheckVolumeDrag();
            bool results=showHands;
            Select("traySetup"); yield return end;
            CheckThat(!showHands && !turnJournal.Pinned && game.Now==tick,"inspect setup");
            Shot("settings-tray");
            Select("trayResults"); yield return end;
            CheckThat(showHands && game.Now==tick,"inspect last turn");
            ShowResults(results);
            foreach(string id in new[]{"fxOff","fxFull","fxLow"}) {
                var target=options.Find(c=>c.Id==id);
                int level=id=="fxOff"?0:id=="fxLow"?1:2;
                CheckThat(target!=null && ClickOption(target.Bounds.center),"direct effects hit");
                yield return end;
                CheckThat(feedback==level && game.Now==tick,"effect level and pause");
                Shot("settings-"+level);
            }
            Activate("feedback"); yield return end;
            CheckThat(feedback==0 && !CameraMoves,"keyboard effects");
            // F1: keep movement disabled while restoring full contact visuals.
            var lockButton=options.Find(c=>c.Id=="camFixed");
            CheckThat(ClickOption(lockButton.Bounds.center),"fixed camera target");
            fixedCamera=false;
            ReadCamera();
            Activate("feedback"); yield return end;
            CheckThat(fixedCamera && !CameraMoves && feedback==2 && game.Now==tick &&
                FeedbackText.Contains("카메라 고정"),"locked through effect changes");
            CheckMenuTargets();
            Shot("settings-fixed");
            Select("camAuto"); yield return end;
            fixedCamera=true;
            ReadCamera();
            CheckThat(!fixedCamera && CameraMoves && game.Now==tick,"restore camera");
            SetCamera(priorCamera);
            SetFeedback(original);
            Activate("retireRun");
            CheckThat(game==sessionBefore && menu,"no stale quit");
            var exit=options.Find(c=>c.Id=="exit").Bounds;
            Select("exit"); yield return end;
            CheckMenuTargets();
            CheckThat(leavingRun && options.Count==2 && options[focus].Id=="pause" &&
                !ClickOption(exit.center) && !StartVolume(VolumeTrack(1).center),"double click cannot leave");
            Shot("settings-retire");
            Confirm(options[focus].Id); yield return end;
            CheckThat(!menu && !leavingRun && game==sessionBefore && game.Now==tick && game.Picking &&
                turn==game.Turn.Id && !game.Turn.Chosen(me),"resume original hand");
            Select("pause"); yield return end;
            Select("exit"); yield return end;
            MoveChoice(1);
            CheckThat(options[focus].Id=="retireRun","explicit exit");
            Confirm(options[focus].Id); yield return end;
            CheckThat(page==Page.Home && !menu && game==null && !leavingRun && Notes.Shifts==shifts,
                "ended only this round");
            Debug.Log("FESTIVAL_SETTINGS_OK effects=3 cycle=1 stay=1 quit=1 shifts=0 camera=2");
        }

        IEnumerator CheckReadingPause(int scene)
        {
            var end=new WaitForEndOfFrame();
            int turn=game.Turn.Id,now=game.Now;
            bool prior=automatic;
            Select("turnGuide"); yield return end;
            CheckThat(turnGuide && SoloGuide && options[0].Id=="turnGuide","dedicated guide");
            automatic=true;
            pickingAt=Clock-3;
            yield return end;
            Select("turnGuide"); yield return end;
            CheckThat(!turnGuide && pickingAt>Clock-.15f && !game.Turn.Chosen(me) && game.Picking &&
                game.Now==now && options.Exists(c=>c.Id=="turnHit" && c.Active),"resume hand with auto grace");
            CheckTicketPrompt("자동 선택 중","F3로 자동 끄기");
            Shot("prompt-auto-"+scene);
            automatic=false;
            if(scene>0) {
                Select("nightSeat"+me); yield return end;
                CheckThat(ReadingNight && nightSheet,"opened gear");
                automatic=true;
                pickingAt=Clock-3;
                yield return end;
                Select("nightClose"); yield return end;
                CheckThat(!ReadingNight && pickingAt>Clock-.15f && !game.Turn.Chosen(me),"resume hand after gear");
                automatic=false;
            }
            Toggle(); yield return end;
            CheckThat(!CanRetire,"quick and test runs exit directly");
            automatic=true;
            pickingAt=Clock-3;
            yield return end;
            Select("pause"); yield return end;
            CheckThat(!menu && pickingAt>Clock-.15f && !game.Turn.Chosen(me) && game.Now==now &&
                game.Turn.Id==turn,"resume hand after settings");
            automatic=prior;
        }

        void CheckSummaryRules()
        {
            CheckThat(turnGuide && guidePage==GuidePage.Summary,"open F2 for this turn");
            var t=game.Turn;
            CheckStripLabel(summaryScope,"팀 체력");
            CheckStripLabel(summaryHealth,(WaitingForFace?game.Team-t.TeamChange:game.Team)+" / "+game.MaxTeam);
            CheckStripLabel(summaryObjective,Street?RoadGoal[(int)Trip.Goal]:OnNight?NightCatalog.Stage[Trip.Enemy]:
                Roster.Rounds[game.Stage]+"    ·    "+Roster.Beasts[game.Stage]);
            CheckStripLabel(summaryRule,OnNight?BattleRule():Roster.RuleInfo[game.Rule]);
            if(WaitingForFace || t.Draws==0) {
                CheckThat(System.Array.TrueForAll(summaryCounts,c=>c==null),"no blank stats or spoilers");
                CheckStripLabel(summaryHint,"동작을 고르면 공격이나 회복이 무작위로 정해집니다.");
            } else {
                CheckThat(summaryHint==null,"no repeated tutorial with a history");
                CheckStripLabel(summaryCounts[0],t.Totals[0]+"회");
                CheckStripLabel(summaryCounts[1],t.Totals[4]+"회");
                CheckStripLabel(summaryCounts[2],t.SpecialCount+"회");
            }
            foreach(var line in GetComponentsInChildren<UnityEngine.UI.Text>())
                CheckThat(!line.isActiveAndEnabled || (!line.text.Contains("승률") && !line.text.Contains("모의전") &&
                    !line.text.Contains("확률")),"no forecasts in F2 summary "+line.text);
        }

        IEnumerator CheckGuideTabs()
        {
            var end=new WaitForEndOfFrame();
            int tick=game.Now;
            Select("turnGuide"); yield return end;
            bool expedition=OnNight;
            int destinations=expedition?8:3;
            CheckThat(turnGuide && guidePage==GuidePage.Summary && options[0].Id=="turnGuide" &&
                options.Count==destinations+1,"compact guide with all supported destinations");
            CheckStripLabel(summaryClock,"일시 정지");
            CheckSummaryRules();
            CheckThat(summaryNote==null && summaryHint!=null,"first turn has a single instruction");
            CheckThat(System.Math.Abs(SpecialShare(false,false,false,false,false,false)-.06)<1e-9 &&
                System.Math.Abs(SpecialShare(true,false,false,false,false,false)-.065)<1e-9,"legacy rules");
            Shot(expedition?"summary-night":"summary-quick");
            Select("turnBase"); yield return end;
            CheckThat(turnGuide && guidePage==GuidePage.Main && options[0].Id=="turnGuide" &&
                options.Exists(c=>c.Id=="turnSummary" && c.Active),"main tab / close first");
            CheckThat(options.Count==destinations+1,"only supported guide tabs");
            Shot(expedition?"tabs":"tabs-quick");
            Select("turnSummary"); yield return end;
            CheckThat(guidePage==GuidePage.Summary && game.Now==tick,"resume summary at same tick");
            string[] links={"turnBlack","turnGold","turnSignals","turnClauses","turnBands","turnVisitors","turnMasks"};
            for(int i=0;i<(expedition?links.Length:2);i++) {
                Select(links[i]); yield return end;
                CheckThat(turnGuide && (int)guidePage==i+1 && options.Exists(c=>c.Id=="turnBase" && c.Active),"direct jump "+i);
                if(expedition) Shot("tabs-"+i);
                if(guidePage==GuidePage.Visitor) {
                    for(int guest=0;guest<VisitorTicket.Guests;guest++) {
                        Select("turnGuest"+guest); yield return end;
                        CheckThat(visitorPage==guest && game.Now==tick,"guest selection "+guest);
                        Shot("visit-guide"+guest);
                    }
                }
            }
            Select("turnBase"); yield return end;
            CheckThat(guidePage==GuidePage.Main && game.Now==tick,"one click back to basic, same tick");
            Select("turnGuide"); yield return end;
            CheckThat(!turnGuide && game.Now==tick,"close guide");
            Debug.Log("FESTIVAL_SUMMARY_OK night="+expedition+" emptyStats=0 destinations="+destinations);
        }

        int skidAt=-1;
        bool skidSparks;
        Vector2 skidOrigin;
        int candyInAir=-1,candyRecipient=-1;

        void CheckRivalMarks()
        {
            CheckThat(leftSignal.width>0 && rightSignal.width>0,"both signs at rival's feet");
            for(int i=0;i<game.Count;i++)
                CheckThat(!nameplates[i].Overlaps(leftSignal) && !nameplates[i].Overlaps(rightSignal),
                    "rival signs clear of employee "+i);
        }

        // Tick real attacks through lift, touchdown and recovery. Re-render
        // the same step at all three feedback levels to catch double audio.
        IEnumerator CheckClawLabels()
        {
            var end=new WaitForEndOfFrame();
            selected=shiftLevel=soloSpeed=0;
            nightMode=bossTrial=false;
            trialZone=-1;
            feedback=2;
            Practice(1912);
            displayAt=Clock+90;
            for(int i=0;i<3337;i++) StepPractice(local);
            int claws=0,flashes=0;
            for(int i=0;i<13;i++) {
                yield return end;
                if(i==3) {
                    var h=game.Latest;
                    CheckThat(h!=null && h.At==3203 && game.Now==h.At+HitBeat.Flight && h.To==1 && game.Team==1 &&
                        contactPrint.width>0 && slashPrint.width>0,"last claw and recovery target "+game.Now+" "+contactPrint+" "+slashPrint);
                    Shot("clear-name-contact");
                    for(int level=1;level>=0;level--) {
                        feedback=level;
                        yield return end;
                        CheckThat(contactPrint.width>0 && slashPrint.width==0,"no hidden claw reservation "+level);
                    }
                    feedback=2;
                    yield return end;
                }
                if(i==2 || i==5 || i==8 || i==12) Shot("clear-name-"+i);
                if(i>=3 && i<=8) CheckThat(nameplates[2].center.y<spots[2].y-sizes[2]*.46f,
                    "front rail name stays above the hop "+i);
                if(slashPrint.width>0) claws++;
                if(contactPrint.width>0) flashes++;
                for(int j=0;j<game.Count;j++) {
                    var tag=nameplates[j];
                    CheckThat(!tag.Overlaps(contactPrint) && !tag.Overlaps(slashPrint) &&
                        !tag.Overlaps(numberRect),"claw label "+j+" sample "+i);
                }
                StepPractice(local);
            }
            CheckThat(claws>flashes && flashes>0 && slashPrint.width==0 && contactPrint.width==0,
                "claw clears after flash "+claws+"/"+flashes);
            Debug.Log("FESTIVAL_CLAW_LABELS_OK cuts="+claws+" flashes="+flashes+" frames=13");
        }

        IEnumerator CheckSkids()
        {
            var end=new WaitForEndOfFrame();
            int seen=0;
            nightMode=bossTrial=false;
            trialZone=-1;
            feedback=2;
            for(uint seed=41;seed<125 && seen!=15;seed++) {
                selected=(int)(seed%4);
                Practice(seed);
                displayAt=Clock+90;
                int guard=20000;
                while(game.Phase!=Phase.Result && --guard>0 && seen!=15) {
                    StepPractice(local);
                    var h=game.Latest;
                    if(!InFight || game.Picking || h==null || h.At+2!=game.Now || h.To<0 ||
                        h.Cause==Technique.Overtime || game.TargetAt-game.PhaseTicks<11) continue;
                    var hit=new HitBeat(game,game.Now);
                    if(!hit.Heavy || hit.QuickReturn || hit.Finisher) continue;
                    int kind=game.Players[h.To].Hero;
                    if((seen&(1<<kind))!=0) continue;
                    int heard=cueCounts[SkidCue];
                    yield return end;
                    CheckThat(skidAt<0 && looseHero<0 && cueCounts[SkidCue]==heard,"no skid at impact "+kind);
                    for(int i=0;i<4;i++) StepPractice(local);
                    yield return end;
                    var body=cast[h.To];
                    var localPoint=looseOrigin-body.Ground+new Vector2(0,body.Lift);
                    CheckThat(body.Pose==3 && looseHero==kind && Vector2.Distance(
                        new PoseMap(body,kind).Pixel(localPoint),LoosePoints[kind])<.01f,"airborne prop "+kind);
                    Shot("loose-"+kind);
                    for(int level=1;level>=0;level--) {
                        feedback=level;
                        yield return end;
                        CheckThat(looseHero<0 && cueCounts[SkidCue]==heard,"quiet airborne prop "+kind);
                        if(kind==2 && level==0) Shot("loose-still");
                    }
                    feedback=2;
                    StepPractice(local); StepPractice(local);
                    yield return end;
                    CheckThat(skidAt<0 && cueCounts[SkidCue]==heard,"no airborne squeak "+kind);
                    StepPractice(local);
                    yield return end;
                    CheckThat(skidAt==h.At && looseHero<0 && skidSparks && cueCounts[SkidCue]==heard+1,
                        "one heavy shoe contact "+kind);
                    var plant=skidOrigin;
                    Shot("skid-"+kind);
                    for(int level=1;level>=0;level--) {
                        feedback=level;
                        yield return end;
                        CheckThat((level==1?skidAt==h.At && !skidSparks:skidAt<0) &&
                            cueCounts[SkidCue]==heard+1,"skid feedback "+level);
                        if(kind==1) Shot("skid-level"+level);
                    }
                    feedback=2;
                    StepPractice(local);
                    yield return end;
                    CheckThat(skidAt==h.At && Vector2.Distance(plant,skidOrigin)<10 &&
                        cueCounts[SkidCue]==heard+1,"stable footprint "+kind+" first="+plant+" second="+skidOrigin);
                    Shot("skid-grip"+kind);
                    for(int i=0;i<3;i++) StepPractice(local);
                    yield return end;
                    CheckThat(skidAt<0 && cueCounts[SkidCue]==heard+1,"clear skid before next hit "+kind);
                    seen|=1<<kind;
                }
                CheckThat(guard>0,"quick skid check terminates");
            }
            CheckThat(seen==15,"all four shoe landings "+seen);
            Debug.Log("FESTIVAL_SKID_OK crew=4 levels=3 early=0 repeats=0");
        }

        // Play actual quick matches. Never manufacture a healing roll or
        // advance the recipient separately from the rest of the cast.
        IEnumerator CheckCandy()
        {
            var end=new WaitForEndOfFrame();
            int seen=0,flights=0;
            const int all=(1<<10)-1;
            nightMode=bossTrial=false;
            trialZone=-1;
            feedback=2;
            for(uint seed=41;seed<125 && seen!=all;seed++) {
                selected=(int)(seed%4);
                Practice(seed);
                displayAt=Clock+90;
                int guard=20000;
                while(game.Phase!=Phase.Result && --guard>0 && seen!=all) {
                    StepPractice(local);
                    var h=game.Latest;
                    if(!InFight || game.Picking || h==null || h.At!=game.Now || h.Cause!=Technique.Basic ||
                        h.Partner>=0 || h.Delta<0 || (h.From<0 && h.To>=0)) continue;
                    bool full=h.Delta==0;
                    if(full && (ContactSignal(h)!=FloorSignal.Full || h.Double || h.Tape>0 ||
                        h.Combo>0 || h.Source>0 || h.Order>0 || ClauseHit(h) || HasRibbon(h))) continue;
                    int kind=full?(h.To>=0?6:h.From<0?9:8):h.To<0?(h.From<0?7:4):
                        h.From==h.To?5:game.Players[h.To].Hero;
                    if((seen&(1<<kind))!=0 || (kind<4 && h.To!=me)) continue;
                    int dry=cueCounts[FirstNeutralCue+NeutralIndex(FloorSignal.Full)];
                    int good=cueCounts[CareCue],bad=cueCounts[WrongMedicine];
                    StepPractice(local);
                    yield return end;
                    CheckThat(heartHop<0 && candyRecipient<0 && cueCounts[CareCue]==good && cueCounts[WrongMedicine]==bad &&
                        headlineShown==null,"no result before candy arrives "+kind);
                    if(candyInAir==h.At) {
                        CheckThat(kind<=4,"no flight for self or full health");
                        if(flights++==0) Shot("candy-flight");
                    }
                    StepPractice(local);
                    yield return end;
                    CheckThat(candyInAir<0 && cueCounts[CareCue]==good+(kind<4 || kind==5?1:0) &&
                        cueCounts[WrongMedicine]==bad+(kind==4 || kind==7?1:0),"one timed recovery cue "+kind);
                    bool rival=h.To<0;
                    CheckThat(ContactSignal(h)==(full?FloorSignal.Full:rival?FloorSignal.RivalRecover:FloorSignal.Recover),
                        "the floor matches the recovery target "+kind);
                    CheckThat(full?heartHop==0:heartHop<0,"only capped healing returns a heart "+kind);
                    if(rival || full) CheckThat(candyRecipient<0,"no ally celebrates "+kind);
                    if(rival) CheckRivalMarks();
                    if(full) {
                        CheckThat((rival?game.Enemy==game.MaxEnemy:game.Team==game.MaxTeam) &&
                            cueCounts[FirstNeutralCue+NeutralIndex(FloorSignal.Full)]==dry+1 &&
                            headlineShown==h,"full health at contact "+kind);
                        CheckStripLabel(hitText[1],rival?"상대 회복 시도":"팀 회복 시도");
                        CheckStripLabel(hitText[4],"체력 가득");
                        Shot(kind==6?"candy-full":kind==8?"candy-full-rival":"candy-full-self");
                    }
                    StepPractice(local); StepPractice(local);
                    yield return end;
                    if(kind<4 && candyRecipient!=h.To) continue; // Some rolls immediately send the party home.
                    if(kind<4) CheckThat(cast[h.To].Pose==PoseFrame.Cheer,"the employee reacts "+kind);
                    if(rival) CheckRivalMarks();
                    CheckThat(full?heartHop>.9f:heartHop<0,"heart springs out "+kind);
                    Shot("candy-"+kind);
                    int after=cueCounts[CareCue]+cueCounts[WrongMedicine];
                    for(int level=1;level>=0;level--) {
                        feedback=level;
                        yield return end;
                        CheckThat(cueCounts[CareCue]+cueCounts[WrongMedicine]==after &&
                            (level!=0 || candyRecipient<0) && (kind>=4 || level==0 || candyRecipient==h.To),
                            "no duplicate or disabled motion "+kind+"/"+level);
                        if(rival) CheckRivalMarks();
                        CheckThat(full?heartHop==0:heartHop<0,"keep the heart still in reduced modes "+kind);
                        if(kind==1) Shot("candy-level"+level);
                        if(kind==6 && level==0) Shot("candy-full-still");
                    }
                    feedback=2;
                    for(int i=0;i<4;i++) StepPractice(local);
                    yield return end;
                    CheckThat(candyRecipient<0,"return before next turn "+kind);
                    if(full) CheckThat(heartHop==0 && cueCounts[FirstNeutralCue+NeutralIndex(FloorSignal.Full)]==dry+1,
                        "heart returns once before next turn "+kind);
                    seen|=1<<kind;
                }
                CheckThat(guard>0,"quick healing check terminates");
            }
            CheckThat(seen==all && flights>0,"all ten healing cases "+seen+" flights="+flights);
            Debug.Log("FESTIVAL_CANDY_OK recipients=4 rival=1 rivalSelf=1 self=1 full=3 settings=3 flights="+flights);
        }

        void CheckGuardBases()
        {
            int cases=0;
            foreach(float height in new[]{82f,133f,218f,318f})
            foreach(float tilt in new[]{-11f,0f,8f})
            foreach(float extra in new[]{-9f,-2f,2f,9f}) {
                Vector2 Foot(float angle) {
                    var p=Quaternion.Euler(0,0,angle)*new Vector3(0,-height*.5f);
                    return new Vector2(p.x,-p.y);
                }
                var after=Board.BaseOffset(height,tilt,extra)+Foot(tilt+extra);
                CheckThat(Vector2.Distance(Foot(tilt),after)<.001f,"guard pivot "+height+"/"+tilt+"/"+extra);
                cases++;
            }
            CheckThat(cases==48,"guard base matrix");
        }

        IEnumerator CheckBumpers()
        {
            var end=new WaitForEndOfFrame();
            CheckGuardBases();
            int seen=0,guards=0;
            selected=2; shiftLevel=0; nightMode=true; bossTrial=false;
            // The machine drawn from the current shelf can change which
            // strikes survive to reach a shield. Sample actual practice runs.
            for(uint seed=100;seed<160 && seen!=255;seed++) {
                trialZone=(int)(seed%30);
                Practice(seed);
                if(!OnNight || Trip.Zone!=trialZone || game.Phase!=Phase.Draw) continue;
                displayAt=Clock+90;
                int guard=10000;
                while(game.Phase!=Phase.Result && guard-->0 && seen!=255) {
                    StepPractice(local);
                    var h=game.Latest;
                    if(!InFight || h==null || h.At!=game.Now || h.Blocked<1 ||
                        h.Delta>0 || h.From==h.To || h.Cause==Technique.Overtime || Cancelled(h)) continue;
                    int k=(h.Delta<0?1:0)+(h.To<0?2:0)+(h.Blocked>=2?4:0);
                    if((seen&(1<<k))!=0) continue;
                    int prior=cueCounts[FirstNeutralCue];
                    var strike=new HitBeat(game,h.At+HitBeat.Flight);
                    int cue=h.Delta<0?ImpactCue(strike):-1;
                    int cracks=cue<0?0:cueCounts[cue];
                    yield return end;
                    CheckThat(bumperAt<0 && Body(h.To).ResponseLean==0 &&
                        cueCounts[FirstNeutralCue]==prior,"no guard before impact");
                    StepPractice(local); StepPractice(local);
                    yield return end;
                    CheckThat(heartHop<0 && bumperAt==h.At && bumperBounce<0 && (bumperGap>0)==(h.Delta<0) &&
                        cueCounts[FirstNeutralCue]==prior+1 && (cue<0 || cueCounts[cue]==cracks+1),
                        "guard contact with correct damage sound "+k);
                    float press=Body(h.To).ResponseLean;
                    CheckThat(h.Delta<0?press==0:Mathf.Abs(press)>3 &&
                        (h.To<0 || Body(h.To).Pose==PoseFrame.Brace),"brace only on full block "+k+
                        " pose="+Body(h.To).Pose+" tilt="+press);
                    Shot("bumper"+k+"-touch");
                    // The damage hold delays the split. A full block has no hit stop.
                    int advance=h.Delta==0?2:4;
                    for(int i=0;i<advance;i++) StepPractice(local);
                    yield return end;
                    CheckThat(bumperAt==h.At && bumperBounce>0 && (h.Delta<0?bumperGap>5:bumperGap==0),
                        "guard rebound or split "+k);
                    float rebound=Body(h.To).ResponseLean;
                    CheckThat(h.Delta<0?rebound==0:press*rebound<0,"defender follows spring "+k+
                        " pose="+Body(h.To).Pose+" press="+press+" rebound="+rebound);
                    if(k==4) CheckThat(Body(h.To).Pose==1,"rebound carries into a running step");
                    Shot("bumper"+k);
                    for(int level=1;level>=0;level--) {
                        feedback=level;
                        yield return end;
                        float lean=Body(h.To).ResponseLean;
                        CheckThat(level==0 || h.Delta<0?lean==0:lean*rebound>0 &&
                            Mathf.Abs(lean)<Mathf.Abs(rebound)*.5f,"reduced guard motion "+k+"/"+level);
                        CheckThat(bumperAt==h.At && (level!=0 || bumperBounce==0) &&
                            (bumperGap>0)==(h.Delta<0) && cueCounts[FirstNeutralCue]==prior+1 &&
                            (cue<0 || cueCounts[cue]==cracks+1),"stable guard and a single sound "+k);
                    }
                    if(k==0 || k==5) Shot("bumper"+k+"-still");
                    feedback=2;
                    if(h.Delta==0) {
                        StepPractice(local); StepPractice(local);
                        yield return end;
                        CheckThat(Body(h.To).ResponseLean==0 && cueCounts[FirstNeutralCue]==prior+1,
                            "guard settled before next strike "+k);
                        if(k==0) Shot("bumper0-settled");
                        guards++;
                    }
                    seen|=1<<k;
                }
                CheckThat(guard>0,"guard rehearsal timed out");
            }
            CheckThat(seen==255,"guard cases "+seen);
            CheckThat(guards==4,"both teams and both shield sizes");
            Debug.Log("FESTIVAL_DEFLECT_OK guards="+guards+" pivots=48 splits=4 settings=3");
            Debug.Log("FESTIVAL_BUMPER_OK guards=4 splits=4 settings=3");
        }

        IEnumerator CheckTapeActions()
        {
            var end=new WaitForEndOfFrame();
            uint[] seeds={830664,830287,833115,831223,832242};
            int[] zones={3,6,4,2,1}, actors={3,3,3,1,1};
            int[] expected={-1,0,8,1,-16};
            int[] recipes={0,3,7,5,3};
            int[] outcomes={0,1,2,0,2};
            int checks=0,flips=0,cancelled=0,jackpot=0,emergency=0;
            for(int i=0;i<seeds.Length;i++) {
                trialZone=zones[i];
                nightMode=true;
                bossTrial=false;
                selected=2;
                shiftLevel=0;
                Practice(seeds[i]);
                displayAt=Clock+90;
                yield return end;
                CheckThat(HasTape && game.Phase==Phase.Draw,"tape entry");
                if(i==0 || i==2) {
                    for(int step=0;step<22;step++) StepPractice(local);
                    float limit=Clock+10;
                    do { yield return end; } while(prediction.Battles==0 && Clock<limit);
                    CheckThat(prediction.Battles>0,"tape forecast");
                    Shot("tape-open"+i);
                    Select("nightSeat"+actors[i]); yield return end;
                    CheckThat(nightSheet && nightSeat==actors[i] && nightSlot==1 &&
                        NightTape.Available(Trip.Kits[nightSeat],Trip.Leg),"tape on weapon");
                    Shot("tape-plan"+i);
                    Select("nightSlot2"); yield return end;
                    Shot("tape-skill"+i);
                    Select("nightClose"); yield return end;
                }
                int guard=16000;
                while(game.Phase!=Phase.Result && guard-->0) {
                    StepPractice(local);
                    var h=game.Latest;
                    if(h==null || h.Tape==0 || h.From!=actors[i] || NightTape.Id(h.Tape)!=recipes[i]) continue;
                    if(game.Now-h.At==0) {
                        yield return end;
                        CheckThat(headlineShown!=h,"tape hidden in flight");
                    }
                    if(game.Now-h.At!=4) continue;
                    yield return end;
                    CheckThat(headlineShown==h && TapeResult(h)==outcomes[i] && h.Delta==expected[i] &&
                        h.Raw+TapeChange(h)==h.Delta && (StrikeValue(h)=="상쇄!")== (h.Delta==0),"tape result "+i+" | "+h.Raw+" to "+h.Delta+" face "+TapeResult(h));
                    if(h.Raw*h.Delta<0) flips++;
                    if(Cancelled(h)) cancelled++;
                    if(TapeResult(h)==NightTape.Jackpot) jackpot++;
                    if(NightTape.Low(NightTape.Read(h.Tape))) emergency++;
                    CheckFaces(h);
                    Shot("tape-land"+i);
                    feedback=0;
                    yield return end;
                    CheckThat(headlineShown==h && visibleTurn.Hit(h.To),"tape reduced");
                    if(i==2) Shot("tape-still");
                    if(h.Delta==0) CheckThat(ContactSignal(h)==FloorSignal.Cancel,"separate tape cancellation");
                    feedback=2;
                    checks++;
                    break;
                }
                CheckThat(guard>0 && checks==i+1,"tape shot "+i);
            }
            CheckThat(flips==3 && cancelled==1 && jackpot==2 && emergency==1,"five contacts with different outcomes");
            Debug.Log("FESTIVAL_TAPE_OK contacts="+checks+" flip="+flips+" cancelled="+cancelled+
                " jackpot="+jackpot+" emergency="+emergency);
        }

        void CheckDirectoryIcons()
        {
            using var mesh=new UnityEngine.UI.VertexHelper();
            var vertex=new UIVertex();
            int misses=0;
            float maxX=0,maxY=0;
            for(int i=0;i<36;i++) {
                mesh.Clear();
                bool ride=i<6;
                var model=ride?StuntModel(0,i,800+RideOffset(i),450+RideBase,SmallRide):
                    DirectoryVehicle(i-6,800,450);
                var ink=new MidwayInk(mesh,model);
                ink.Draw(false);
                if(ride) ink.Draw(true);
                CheckThat(mesh.currentVertCount>0,"empty sheet icon "+i);
                float x=0,y=0;
                for(int j=0;j<mesh.currentVertCount;j++) {
                    mesh.PopulateUIVertex(ref vertex,j);
                    x=Mathf.Max(x,Mathf.Abs(vertex.position.x));
                    y=Mathf.Max(y,Mathf.Abs(vertex.position.y));
                }
                maxX=Mathf.Max(maxX,x);
                maxY=Mathf.Max(maxY,y);
                if(x>74 || y>66) {
                    Debug.Log("FESTIVAL_ICON_BOUNDS id="+i+" x="+x+" y="+y);
                    misses++;
                }
            }
            CheckThat(misses==0,"directory props fit inside 151x136 inset "+misses);
            Debug.Log("FESTIVAL_DIRECTORY_OK rides=6 roads=30 radius="+maxX+","+maxY);
        }

        IEnumerator CheckSheetSelection()
        {
            CheckDirectoryIcons();
            var end=new WaitForEndOfFrame();
            int first=game.Now,peer=(me+1)%game.Count;
            for(int count=4;count<=SheetPages.Length;count++) {
                int tab=0,seen=0;
                for(int j=0;j<count;j++) {
                    CheckThat((uint)tab<count && (seen&(1<<tab))==0,"reachable page "+tab);
                    seen|=1<<tab;
                    int next=ShiftTab(tab,count,1);
                    CheckThat(ShiftTab(next,count,-1)==tab,"page backwards");
                    tab=next;
                }
                CheckThat(tab==0 && seen==(1<<count)-1,"all tabs reachable "+count);
            }
            var timer=new TurnState { Picks=new int[4],Waited=Frame.Rate*6 };
            CheckThat(ChoiceClock(timer,peer,out bool due)=="자동 선택까지  2초" && due,"due");
            timer.Picks[peer]=6;
            CheckThat(ChoiceClock(timer,peer,out due)=="선택 완료   ·   2초" && !due,"picked");

            // Feed the binding reader the same key states as a held keyboard.
            // Don't synthesize operating system events or change saved bindings.
            bool toggle=keys.ToggleHistory;
            var binding=keys[FightKeys.History];
            bool Holding(KeyCode k) => k==binding;
            bool None(KeyCode k) => false;
            keys.ToggleHistory=false;
            ReadFightControls(Holding,Holding);
            CheckThat(ReadingNight && !nightSheet,"hold ID");
            CheckThat(ReadSheetKeys(k=>k==KeyCode.Alpha1+peer,Holding) && nightSeat==peer,"hold and inspect peer");
            CheckThat(ReadSheetKeys(k=>k==KeyCode.K,Holding) && nightTab==9 && nightSeat==peer,"keep seat when opening habit");
            CheckThat(ReadSheetKeys(k=>k==KeyCode.Keypad1+me,Holding) && nightTab==9 && nightSeat==me,"numpad seat");
            CheckThat(ReadSheetKeys(k=>k==KeyCode.PageDown,Holding) && nightTab==0,"wrap back to equipment");
            CheckThat(ReadSheetKeys(k=>k==KeyCode.F10,Holding) && nightTab==7,"read parcel");
            CheckThat(ReadSheetKeys(k=>k==KeyCode.Alpha1+peer,Holding) && nightTab==0 && nightSeat==peer,"back to inventory");
            CheckThat(ReadSheetKeys(k=>k==KeyCode.Escape,Holding) && !ReadingNight,"dismiss while held");
            ReadFightControls(None,Holding);
            CheckThat(!ReadingNight,"no bounce after escape");
            ReadFightControls(None,None);
            ReadFightControls(Holding,Holding);
            CheckThat(ReadingNight && ReadSheetKeys(None,None) && !ReadingNight,"release");
            keys.ToggleHistory=true;
            ReadFightControls(Holding,Holding);
            CheckThat(ReadingNight && !ReadSheetKeys(None,None) && ReadingNight && ReadSheetKeys(Holding,Holding) &&
                !ReadingNight,"toggle and toggle back");
            keys.ToggleHistory=toggle;
            NightSheet(true); yield return end;
            CheckThat(options[0].Id=="nightClose" && options[PrimarySheets+1].Id==DirectoryButton &&
                !options.Exists(o=>o.Id=="nightTab6"),"four first tabs and a single directory button");
            Select(DirectoryButton); yield return end;
            CheckThat(sheetDirectory && options.Count==SheetCount+2 && nightTab==0 &&
                !options.Exists(o=>o.Id.StartsWith("nightSlot") || o.Id.StartsWith("nightSeat")),"directory replaces equipment");
            for(int i=0;i<options.Count;i++) for(int j=i+1;j<options.Count;j++)
                CheckThat(!options[i].Bounds.Overlaps(options[j].Bounds),"separate directory targets "+i+" and "+j);
            Shot("desk-more");
            focus=PrimarySheets+2;
            CheckThat(ReadSheetKeys(k=>k==KeyCode.DownArrow,None) && options[focus].Id=="nightTab6" &&
                ReadSheetKeys(k=>k==KeyCode.UpArrow,None) && options[focus].Id=="nightTab4","directory rows");
            Select(DirectoryButton); yield return end;
            CheckThat(!sheetDirectory && nightTab==0 && options.Exists(o=>o.Id=="nightSeat"+me),"close directory");
            for(int i=0;i<SheetOrder.Length;i++) {
                int id=SheetOrder[i];
                if(id>=PrimarySheets) {
                    CheckThat(!options.Exists(o=>o.Id=="nightTab"+id),"no invisible shortcut "+id);
                    Select(DirectoryButton); yield return end;
                    CheckThat(sheetDirectory && options.Exists(o=>o.Id=="nightTab"+id),"entry "+id);
                }
                Select("nightTab"+id); yield return end;
                CheckThat(ReadingNight && !sheetDirectory && nightTab==id && options.Exists(o=>o.Id=="nightClose"),"inspect tab "+id);
                Shot("desk"+id);
            }
            Select(DirectoryButton); yield return end;
            CheckThat(ReadSheetKeys(k=>k==KeyCode.K,None) && nightTab==9 && !sheetDirectory && ReadingNight,
                "current page shortcut returns to its panel");
            yield return end;
            Select(DirectoryButton); yield return end;
            CheckThat(ReadSheetKeys(k=>k==KeyCode.Alpha1+peer,None) && nightSeat==peer && nightTab==0 && !sheetDirectory,
                "inspect coworker from directory");
            yield return end;
            Select(DirectoryButton); yield return end;
            Select("nightClose"); yield return end;
            CheckThat(!sheetDirectory,"directory closed with ID");
            CheckThat(!ReadingNight && game.Now==first && !game.Turn.Chosen(me),"examining never sends an attack");
            Debug.Log("FESTIVAL_SHEET_OK tabs=10 counts=7 hold=1 toggle=1 clock=2");
        }

        void VerifyStageLight(Impact h,bool landed)
        {
            int target=-1;
            int lead=h.From>=0?h.From:BossSlot;
            if(Street) {
                var contact=Trip.Pack.Trail[game.Hits.Count-1];
                if(h.From<0) lead=CueUnit(contact.By)?BossSlot+contact.By:-1;
                if(landed && h.To<0 && CueUnit(contact.To)) target=BossSlot+contact.To;
            } else if(landed && h.To<0) target=BossSlot;
            if(landed && h.To>=0) target=h.To;
            int mask=(lead<0?0:1<<lead)|(target<0?0:1<<target)|(h.Partner<0?0:1<<h.Partner);
            CheckThat(litSeats==mask && litReceiver==target,
                "visible stage at "+game.Now+" got "+litSeats+" / "+litReceiver+" expected "+mask+" / "+target);
        }

        void CheckNeutralCues()
        {
            for(int i=0;i<4;i++) {
                float[] pcm=ReadMono(tones[FirstNeutralCue+i]);
                float peak=0;
                double sum=0,energy=0;
                foreach(float x in pcm) { sum+=x; energy+=x*x; peak=Mathf.Max(peak,Mathf.Abs(x)); }
                float rms=Mathf.Sqrt((float)(energy/pcm.Length));
                CheckThat(peak>.1f && peak<.95f && rms>.015f && rms<.23f &&
                    Mathf.Abs((float)(sum/pcm.Length))<.004f && pcm[0]==0 && pcm[pcm.Length-1]==0,"neutral sound "+i);
                if(i!=NeutralIndex(FloorSignal.Full)) continue;
                float Peak(int from,int to) {
                    float loud=0;
                    for(int j=from*Hz/1000;j<to*Hz/1000;j++) loud=Mathf.Max(loud,Mathf.Abs(pcm[j]));
                    return loud;
                }
                CheckThat(Peak(0,25)>.15f && Peak(105,140)<.001f && Peak(145,175)>.13f &&
                    Peak(270,325)<.001f,"short double click on full health");
            }
        }

        // The second street inherits the real first street. New item effects
        // change which seeds reach a four-way splash with both keys still up.
        uint OverlapSeed(int level,uint first)
        {
            for(uint seed=first;seed<first+128;seed++) {
                var p=PracticeRound.RegularStreet(seed,selected,trialZone,Notes.Shelf,level);
                var s=p.State;
                var n=s.Night;
                while(s.Phase!=Phase.Result && n.Round<=1 && !n.Band.Used && s.Now<75000) {
                    if(s.Picking) p.Stamp(s.Turn.Id,5);
                    p.Tick();
                }
                var pack=n.Pack;
                if(s.Phase==Phase.Fight && n.Band.Used && n.Goal==StreetGoal.Keys &&
                    NightCatalog.Bits(pack.InPlay&n.Objective)==2 && pack.Trail.Count>0 &&
                    NightCatalog.Bits(pack.Trail[pack.Trail.Count-1].Spill)==3) return seed;
            }
            throw new System.InvalidOperationException("Missing two-key splash for level "+level);
        }

        int splashFans,splashStubs;
        readonly UnityEngine.UI.Text[] splashText=new UnityEngine.UI.Text[6];

        void CheckSplashArt()
        {
            using var mesh=new UnityEngine.UI.VertexHelper();
            var v=new UIVertex();
            for(int kind=0;kind<2;kind++) for(int i=0;i<=16;i++) {
                bool stub=kind==0;
                float w=stub?65:200,h=stub?52:200;
                mesh.Clear();
                var stamp=new DuoArt(mesh,new Rect(-w*.5f,-h*.5f,w,h),255,w,h);
                if(stub) stamp.SplashStub(i/16f);
                else stamp.SplashFan(i/16f);
                CheckThat(mesh.currentVertCount>0 && mesh.currentVertCount<128 && mesh.currentIndexCount%3==0,"splash mesh");
                for(int j=0;j<mesh.currentVertCount;j++) {
                    mesh.PopulateUIVertex(ref v,j);
                    var p=v.position;
                    CheckThat(stub?Mathf.Abs(p.x)<=w*.5f && Mathf.Abs(p.y)<=h*.5f:
                        p.sqrMagnitude<100*100,"splash art inside slot "+kind+" "+p);
                }
            }
        }

        Rect directPlate;
        UnityEngine.UI.Text directDigits,bandSpread;

        void CheckPrimaryLoss(int main)
        {
            CheckStripLabel(directDigits,Plus(main));
            CheckThat(directDigits.cachedTextGenerator.fontSizeUsedForBestFit>=42 &&
                directPlate.width>=75 && directPlate.height>=50 &&
                directPlate.xMin>=numberRect.xMin && directPlate.xMax<=numberRect.xMax &&
                directPlate.yMin>=numberRect.yMin && directPlate.yMax<=numberRect.yMax,
                "main splash loss in its reserved space");
        }

        IEnumerator CheckPaperSounds()
        {
            var end=new WaitForEndOfFrame();
            nightMode=true; bossTrial=false;
            selected=shiftLevel=0; feedback=2;
            var zones=new[]{0,2,8,0};
            var seeds=new uint[]{1,1,218,1};
            var times=new[]{304,348,2609,348};
            for(int row=0;row<times.Length;row++) {
                trialZone=zones[row];
                Practice(seeds[row]);
                displayAt=Clock+90;
                yield return end;
                int at=times[row],guard=at+30;
                while(game.Now<at && game.Phase!=Phase.Result && --guard>0) {
                    if(game.Picking) local.Stamp(game.Turn.Id,5);
                    local.Tick();
                }
                bool fall=row==3;
                var beat=new HitBeat(game,Present);
                var pack=Trip.Pack;
                CheckThat(game.Now==at && game.Latest.At==at &&
                    NightCatalog.Bits(pack.Trail[pack.Trail.Count-1].Spill)==(fall?1:row+1),
                    "paper punch setup "+row);
                int unit=FallenUnit(beat);
                CheckThat((unit>=0)==fall,"paper punch fall "+row);
                int exit=fall?FirstToyFloor+(int)RivalImpact.Agent(Trip.UnitArt(unit)):0;
                var before=(int[])cueCounts.Clone();
                for(int i=0;i<=5;i++) {
                    if(i>0) local.Tick();
                    directDigits=null;
                    yield return end;
                    if(i<HitBeat.Flight) CheckThat(directDigits==null,"early main loss");
                    else CheckPrimaryLoss(game.Latest.Delta+(fall?1:row+1));
                    for(int k=0;k<3;k++) {
                        int cue=FirstStubCue+k;
                        int delta=i>=HitBeat.Flight && k==row?1:0;
                        CheckThat(cueCounts[cue]==before[cue]+delta,"paper cue "+k+" row "+row+" tick "+i);
                    }
                }
                if(fall) CheckThat(lastBreak==2*at && cueCounts[exit]==before[exit]+1,"exit instead of a punch");
            }
            Debug.Log("FESTIVAL_STUB_CASES_OK counts=1,2,3 fall=1");
        }

        IEnumerator CheckManySigns()
        {
            var end=new WaitForEndOfFrame();
            int peak=0,frames=0,stubs=0,fans=0,flights=0,punches=0;
            int PaperSounds() => cueCounts[FirstStubCue]+cueCounts[FirstStubCue+1]+cueCounts[FirstStubCue+2];
            CheckSplashArt();
            guardSamples=0; maxGuardShift=0;
            var correction=new Vector2[3];
            float jump=0;
            // Two surviving keys, a uniform badge and its moving effect,
            // plus splash damage on all three secondary targets.
            nightMode=true;
            bossTrial=false;
            trialZone=16;
            selected=0;
            for(int level=3;level<=4;level++) {
                uint seed=0;
                for(int path=0;path<4;path++) {
                    shiftLevel=level;
                    seed=OverlapSeed(level,seed+1);
                    Debug.Log("FESTIVAL_OVERLAP level="+level+" seed="+seed);
                    Practice(seed);
                    displayAt=Clock+90;
                    yield return end;
                    while(game.Phase!=Phase.Result && Trip.Round<=1 && !Trip.Band.Used && game.Now<75000) {
                        if(game.Picking) local.Stamp(game.Turn.Id,5);
                        local.Tick();
                    }
                    CheckThat(Trip.Band.Used && Trip.Goal==StreetGoal.Keys &&
                        NightCatalog.Bits(Trip.Pack.Trail[Trip.Pack.Trail.Count-1].Spill)==3,"full key splash");
                    int beforePunch=PaperSounds();
                    int beforeThree=cueCounts[FirstStubCue+2];
                    for(int i=0;i<=12;i++) {
                        if(i>0) local.Tick();
                        foreach(int amount in new[]{0,1,2}) {
                            feedback=amount;
                            directDigits=bandSpread=null;
                            directPlate=default;
                            yield return end;
                            CheckStreetSigns(Trip.Key);
                            CheckGuardStamp();
                            if(i>=HitBeat.Flight) {
                                if(i>HitBeat.Flight) {
                                    float jumpAt=(guardCorrection-correction[amount]).magnitude;
                                    if(jumpAt>92) Debug.Log("FESTIVAL_GUARD_JUMP "+level+"/"+path+"/"+amount+" @"+i+" d="+jumpAt);
                                    jump=Mathf.Max(jump,jumpAt);
                                }
                                correction[amount]=guardCorrection;
                            }
                            if(i<HitBeat.Flight) {
                                CheckThat(splashFans==0 && splashStubs==0 && directDigits==null,"splash before contact");
                                CheckThat(PaperSounds()==beforePunch,"paper sound before contact");
                                flights++;
                            }
                            if(i==3) {
                                var pack=Trip.Pack;
                                var hit=pack.Trail[pack.Trail.Count-1];
                                var band=Trip.Band;
                                int mask=hit.Spill;
                                int direct=Mathf.Max(-band.Before,band.Change-band.Power);
                                CheckThat(band.Matches(game.Latest) && hit.To==band.To &&
                                    direct-3==game.Latest.Delta && hit.MainChange(game.Latest.Delta)==direct,
                                    "guard and three additional losses");
                                CheckStripLabel(bandSpread,"4마리   총 "+Plus(game.Latest.Delta));
                                CheckThat(bandSpread.cachedTextGenerator.fontSizeUsedForBestFit>=22,
                                    "readable spread beside the guard");
                                var beat=new HitBeat(game,Present);
                                int audible=beat.Finisher || FallenUnit(beat)>=0 || beat.Hit.Cause==Technique.Pouch?0:1;
                                CheckThat(PaperSounds()==beforePunch+audible && cueCounts[FirstStubCue+2]==beforeThree+audible,
                                    "one voice at contact across three settings "+level+"/"+path);
                                if(amount==2) punches+=audible;
                                CheckPrimaryLoss(direct);
                                CheckThat(splashStubs==mask && splashFans==(amount==2?mask:0),"splash recipients");
                                for(int j=0;j<pack.Count;j++) if((mask&(1<<j))!=0) {
                                    var value=splashText[j];
                                    CheckStripLabel(value,"−1");
                                    CheckThat(value.cachedTextGenerator.fontSizeUsedForBestFit>=31,"small splash value");
                                    stubs++;
                                    if(amount==2) fans++;
                                }
                                CheckThat(roadSignCount>=7 && keyCount==2,"keep all simultaneous signs");
                                if(amount==2 && path==0) Shot("signs"+level);
                            }
                            if(level==4 && path==0 && i==3 && amount<2) Shot("signs-low-"+amount);
                            if(amount==2 && path==0 && (i==7 || i==12)) Shot("signs-"+level+"-"+i);
                            if(amount==2 && level==4 && path==3 && i>=2 && i<=9) Shot("signs-self-"+i);
                            peak=Mathf.Max(peak,roadSignCount);
                            frames++;
                        }
                    }
                }
            }
            CheckThat(peak>=7,"previous sign buffer limit");
            CheckThat(stubs==72 && fans==24 && flights==48,"three-way splash");
            CheckThat(punches>0,"three audible chips");
            Debug.Log("FESTIVAL_DIRECT_PLATE_OK guards=24 others=16 early=56");
            Debug.Log("FESTIVAL_STUB_HITS_OK full="+punches+" other="+(8-punches)+" settings=3");
            CheckThat(guardSamples==264 && jump<96,"guard contact samples "+guardSamples+" jump "+jump);
            Debug.Log("FESTIVAL_GUARD_OK frames="+guardSamples+" maxShift="+maxGuardShift+" jump="+jump);
            Debug.Log("FESTIVAL_SPLASH_OK stubs="+stubs+" fans="+fans+" flights="+flights+" meshes=34");
            Debug.Log("FESTIVAL_SIGN_OK frames="+frames+" peak="+peak);
        }

        void CheckSplitMesh()
        {
            const int span=DuoArt.SplitSize;
            using var mesh=new UnityEngine.UI.VertexHelper();
            var vertex=new UIVertex();
            var art=new DuoArt(mesh,new Rect(-span/2,-span/2,span,span),255,span,span);
            int peak=0,frames=0;
            var spots=new[] {new Vector2(140,216),new Vector2(140,666),
                new Vector2(1460,216),new Vector2(1460,666),new Vector2(800,405)};
            foreach(var p in spots) for(int style=0;style<7;style++)
                for(int dir=-1;dir<=1;dir+=2) for(int t=0;t<24;t++) {
                    mesh.Clear();
                    bool below=p.y<=445;
                    float limit=below?p.y+46:p.y-96;
                    art.DoubleArt(p,new Vector2(dir,below?limit:-limit),style,t/24f);
                    CheckThat(mesh.currentVertCount>0 && mesh.currentIndexCount%3==0,"filled ticket");
                    for(int i=0;i<mesh.currentVertCount;i++) {
                        mesh.PopulateUIVertex(ref vertex,i);
                        Vector3 v=vertex.position;
                        if(v.x*dir>58 && !(below?p.y-v.y>limit:p.y-v.y<limit))
                            CheckThat(false,"ticket over the damage call "+p+" "+v);
                        if(!(Mathf.Abs(v.x)<span/2 && Mathf.Abs(v.y)<span/2 &&
                            p.x+v.x>0 && p.x+v.x<1600 && p.y-v.y>140 && p.y-v.y<735))
                            CheckThat(false,"ticket edge "+p+" "+t+" "+dir+" "+v);
                    }
                    peak=Mathf.Max(peak,mesh.currentVertCount);
                    frames++;
                }
            CheckThat(peak<700,"bounded split ticket");
            Debug.Log("FESTIVAL_SPLIT_MESH frames="+frames+" peak="+peak);
        }

        IEnumerator CheckEventPriority()
        {
            CheckThat(EventOverDouble(0,55,GoldTicket.Owner)==GoldTicket.Owner &&
                EventOverDouble(0,4,GoldTicket.Button)==0 && EventOverDouble(-1,55,GoldTicket.Button)==0,
                "gold only follows ordinary friendly cards");
            CheckThat(EventOverDouble(0,MaskTicket.First,0)==MaskTicket.First &&
                EventOverDouble(0,VisitorTicket.First,0)==VisitorTicket.First &&
                EventOverDouble(-1,ClauseTicket.First,0)==ClauseTicket.First &&
                EventOverDouble(-1,SignalTicket.First,0)==0 && EventOverDouble(0,SignalTicket.First,0)==SignalTicket.First &&
                EventOverDouble(0,201,0)==201 && EventOverDouble(0,208,0)==0,
                "scripted turns, unaffected rivals and a multiplying card");
            int mask=0,saved=feedback;
            var end=new WaitForEndOfFrame();
            feedback=2;
            // Start from real draws. Neither alter the slip nor force a double.
            foreach(uint seed in new uint[]{1,13,443,908,2854}) {
                var probe=new PracticeRound(seed,0,turns:true);
                var s=probe.State;
                int guard=1100;
                while(s.Stage==0 && s.Phase!=Phase.Result && s.Turn.Number<=2 && --guard>0) {
                    StepPractice(probe);
                    if(s.Phase!=Phase.Fight || s.TargetAt-s.PhaseTicks!=6) continue;
                    if(seed<=13) {
                        if(s.Double || !s.Spotlight || s.Cause!=Technique.Basic || (seed==1)!=(s.Actor>=0)) continue;
                        game=s;
                        CheckThat(SpotlightMove()=="기본 행동","regular spotlight "+seed);
                        mask|=seed==1?8:16;
                        break;
                    }
                    if(!s.Double || s.Actor<0) continue;
                    int id=s.Turn.Stub,bit=id==3?1:id==7?2:id==11?4:0;
                    if(bit==0 || (mask&bit)!=0) break;
                    local=probe; game=s;
                    Go(Page.Game);
                    displayAt=Clock+90;
                    turnJournal.Reset();
                    turnJournal.Observe(game);
                    yield return end;
                    var title=TurnTable.Names[id];
                    CheckThat(SpotlightMove()==title,"fixed-value preview "+id);
                    int before=cueCounts[SplitCue];
                    for(int i=0;i<8;i++) StepPractice(local);
                    var h=s.Latest;
                    if(!InFight || h==null || !h.Double || h.At+2!=s.Now || h.Delta>=0) break;
                    turnJournal.Observe(game);
                    yield return end;
                    CheckThat(!splitTicket && cueCounts[SplitCue]==before && headlineShown==h &&
                        hitLabels[1]==title && DetailMove(h)==title && PhotoMove(h)==title &&
                        PhotoNote(h,default,default)==TurnTable.Rule(game,id),"fixed-value headline and record "+id);
                    Shot("split-card"+id);
                    Debug.Log("FESTIVAL_DOUBLE_CARD stub="+id+" seed="+seed+" delta="+h.Delta);
                    mask|=bit;
                    break;
                }
            }
            feedback=saved;
            CheckThat(mask==31,"natural double and fixed cards "+mask);
            Debug.Log("FESTIVAL_CARD_SOURCE_OK overrides=3 boundaries=10 regular=2");
        }

        UnityEngine.UI.Text plungerOwner,plungerAction;
        float plungerTime;

        IEnumerator CheckPlunger()
        {
            const float w=DuoArt.PlungerWidth,h=DuoArt.PlungerHeight;
            int peak=0;
            using(var mesh=new UnityEngine.UI.VertexHelper()) {
                var vertex=new UIVertex();
                var art=new DuoArt(mesh,new Rect(-w/2,-h/2,w,h),255,w,h);
                for(int i=0;i<=200;i++) {
                    mesh.Clear();
                    art.Pinball(i*.01f);
                    peak=Mathf.Max(peak,mesh.currentVertCount);
                    CheckThat(mesh.currentVertCount>0 && mesh.currentIndexCount%3==0,"plunger triangles");
                    for(int j=0;j<mesh.currentVertCount;j++) {
                        mesh.PopulateUIVertex(ref vertex,j);
                        var p=vertex.position;
                        CheckThat(Mathf.Abs(p.x)<w/2 && Mathf.Abs(p.y)<h/2,"plunger outside result");
                    }
                }
            }
            CheckThat(peak<500 && DuoArt.PinballPhase(34,false)==0 && DuoArt.PinballPhase(23,true)==0 &&
                DuoArt.PinballPhase(6,true)==1 && DuoArt.PinballPhase(0,false)==2,"plunger timing");

            var end=new WaitForEndOfFrame();
            int saved=feedback,mask=0,quiet=0;
            selected=2;
            shiftLevel=0;
            feedback=2;
            for(int scene=0;scene<3;scene++) {
                nightMode=scene!=0; trialZone=scene==1?6:-1; bossTrial=scene==2;
                int need=scene==0?15:scene==1?16:32;
                for(uint seed=1;seed<=12 && (mask&need)!=need;seed++) {
                    Practice(seed);
                    displayAt=Clock+120;
                    int guard=15000;
                    while(game.Phase!=Phase.Result && --guard>0 && (mask&need)!=need) {
                        StepPractice(local);
                        if(!InFight || Replay || game.Turn.Step!=TurnStep.Acting || !game.Spotlight || game.Between ||
                            game.Streak!=0 || game.TargetAt-game.PhaseTicks!=6 || ClauseTicket.Is(game.Turn.Stub) ||
                            game.Cause!=Technique.Basic && game.Cause!=Technique.Duet) continue;
                        int flag=scene>0?need:game.Actor<0?8:game.Partner>=0?4:game.Double?2:1;
                        if((flag&mask)!=0) continue;
                        yield return end;
                        // A previous contact or an expedition hazard can still own the banner.
                        if(plungerOwner==null) continue;
                        int issuer=game.Actor;
                        string name=plungerOwner.text,action=plungerAction.text;
                        float last=-1;
                        for(int t=0;t<=8;t++) {
                            if(t>0) { StepPractice(local); yield return end; }
                            if(t==8) {
                                CheckThat(headlineShown==game.Latest && headlineShown.From==issuer &&
                                    plungerOwner==null && hitLabels[0]==name,"result replaces the spring "+flag);
                                if(flag==2) {
                                    CheckThat(crewSignals[issuer].width>0,"turn mark moves with the striker");
                                    for(int i=0;i<game.Count;i++)
                                        CheckThat(!nameplates[i].Overlaps(crewSignals[issuer]),"name on the striker's ring "+i);
                                    Shot("pinball-land");
                                }
                                break;
                            }
                            CheckThat(headlineShown==null && plungerTime>last && plungerTime<2 &&
                                visibleTurn.Receiver< -1,"no outcome on plunger "+flag+"/"+t);
                            CheckStripLabel(plungerOwner,name);
                            CheckStripLabel(plungerAction,action);
                            last=plungerTime;
                            if(t==2 && flag==2) Shot("pinball-pull");
                            if(t==7 && flag==2) Shot("pinball-fire");
                            if(t==4 && flag>=4) Shot("pinball-"+flag);
                            if(t!=1 && t!=6) continue;
                            for(int level=0;level<2;level++) {
                                feedback=level;
                                yield return end;
                                CheckThat(plungerOwner!=null && plungerOwner.text==name && plungerTime==.45f &&
                                    headlineShown==null,"stationary preview "+level);
                                quiet++;
                            }
                            feedback=2;
                        }
                        mask|=flag;
                    }
                }
            }
            feedback=saved;
            trialZone=-1;
            nightMode=bossTrial=false;
            CheckThat(mask==63 && quiet==24,"plunger coverage "+mask);
            Debug.Log("FESTIVAL_PINBALL_OK cases=6 quiet="+quiet+" mesh=201 peak="+peak);
        }

        IEnumerator CheckDoublePrint()
        {
            CheckSplitMesh();
            cueCounts??=new int[tones.Length];
            var end=new WaitForEndOfFrame();
            int saved=feedback,seen=0,reduced=0;
            nightMode=bossTrial=false;
            trialZone=-1;
            selected=shiftLevel=0;
            for(uint seed=1;seed<=64 && seen!=15;seed++) {
                Practice(seed);
                displayAt=Clock+90;
                int guard=20000;
                while(game.Phase!=Phase.Result && seen!=15 && guard-->0) {
                    StepPractice(local);
                    var h=game.Latest;
                    if(!InFight || h==null || h.At!=game.Now || !h.Double || h.Delta==0 ||
                        EventOverDouble(h.From,game.Turn.Stub,game.Turn.Gilded)!=0) continue;
                    int flag=h.Delta>0?8:h.From<0?4:h.To>=0?2:1;
                    if((seen&flag)!=0) continue;
                    string tag=flag==1?"hit":flag==2?"oops":flag==4?"rival":"heal";
                    feedback=2;
                    int tears=cueCounts[SplitCue];
                    for(int age=0;age<=12;age++) {
                        if(age>0) StepPractice(local);
                        if(game.Latest!=h || !InFight) break;
                        if(age!=0 && age!=2 && age!=3 && age!=6 && age!=8 && age!=12) continue;
                        yield return end;
                        bool show=flag!=8 && age>=2 && age<11;
                        CheckThat(splitTicket==show && !finalBorder,"two halves "+tag+" "+age);
                        int heard=tears+(age>=2 && flag!=8?1:0);
                        CheckThat(cueCounts[SplitCue]==heard,"one tear on contact "+tag+" "+age);
                        if(age!=3) Shot("split-"+tag+age);
                        if(age!=3) continue;
                        int team=game.Team,enemy=game.Enemy,now=game.Now;
                        for(int level=0;level<=1;level++) {
                            feedback=level;
                            yield return end;
                            CheckThat(!splitTicket && !finalBorder && cueCounts[SplitCue]==heard && game.Team==team &&
                                game.Enemy==enemy && game.Now==now,"quiet ticket "+level);
                            reduced++;
                        }
                        feedback=2;
                        seen|=flag;
                    }
                }
            }
            feedback=saved;
            CheckThat(seen==15 && reduced==8,"both targets, rival and healing "+seen);
            Debug.Log("FESTIVAL_DOUBLE_PRINT_OK damage=3 heal=1 reduced="+reduced);
        }

        IEnumerator CheckFinalPrint()
        {
            var end=new WaitForEndOfFrame();
            int seen=0,held=0;
            bool priorCamera=fixedCamera;
            fixedCamera=false;
            selected=0; shiftLevel=0;
            Practice(1);
            displayAt=Clock+90;
            int guard=17000;
            // The same team wins at the ticket booth and loses at the
            // bumper cars. Keep playing past the first victory.
            while(game.Phase!=Phase.Result && seen!=3 && --guard>0) {
                StepPractice(local);
                if(!Replay || game.Latest==null || game.Latest.At!=game.Now || game.Latest.Delta>=0) continue;
                int flag=game.Latest.To<0?1:2;
                if((seen&flag)!=0) continue;
                string tag=flag==1?"win":"loss";
                feedback=2;
                int begin=game.Latest.At;
                while(game.Now<begin+12) {
                    int age=game.Now-begin;
                    if(age==0 || age==3 || age==7 || age==10) {
                        yield return end;
                        CheckThat(finalBorder==(age==3 || age==7),"final border "+age);
                        if(age<=3) for(int i=0;i<game.Count;i++)
                            CheckThat(cast[i].Pose<PoseFrame.Cheer,"no result before impact");
                        Shot("print-"+tag+age);
                    }
                    if(age==3 || age==10) {
                        CheckThat(actorShift.sqrMagnitude>0,"moving impact or landing "+tag+age);
                        int time=game.Now,pose=cast[0].Pose;
                        fixedCamera=true;
                        yield return end;
                        CheckThat(actorShift==Vector2.zero && backdropShift==Vector2.zero &&
                            game.Now==time && cast[0].Pose==pose && finalBorder==(age==3),
                            "fixed camera keeps pose and burst "+tag+age);
                        if(age==10 && flag==1) CheckThat(shownLanding==game.Stage,"locked floor effect");
                        Shot("fixed-"+tag+age);
                        held++;
                        fixedCamera=false;
                    }
                    if(age==3) {
                        feedback=1; yield return end;
                        CheckThat(!finalBorder,"no bold border in light mode");
                        feedback=0; yield return end;
                        CheckThat(!finalBorder,"no bold border in still mode");
                        Shot("print-still-"+tag);
                        feedback=2;
                    }
                    if(age==11) {
                        for(int level=0;level<=2;level++) {
                            feedback=level;
                            yield return end;
                            CheckEndCast(flag==1,false);
                            Shot("end-"+tag+level);
                        }
                    }
                    local.Tick();
                }
                while(game.Now<begin+Frame.ReplayTicks-1) local.Tick();
                yield return end;
                CheckEndCast(flag==1,true);
                Shot("recap-"+tag);
                seen|=flag;
            }
            fixedCamera=priorCamera;
            CheckThat(seen==3 && held==4,"both final poses");
            Debug.Log("FESTIVAL_CAMERA_OK locked="+held+" bursts=2 slams=2");
            Debug.Log("FESTIVAL_CREW_END_OK live=6 recap=2");
            Debug.Log("FESTIVAL_FINAL_PRINT_OK wins=1 losses=1 reduced=4");
        }

        IEnumerator CheckScratchView()
        {
            var end=new WaitForEndOfFrame();
            int saved=feedback,visits=Notes.Shifts;
            uint[] seeds={3,1,4,8,79,1650};
            for(int i=0;i<seeds.Length;i++) {
                var seed=seeds[i];
                me=selected=0; nightMode=bossTrial=true;
                feedback=2; trialZone=(int)(seed%5); shiftLevel=0;
                ClearOdds();
                local=PracticeRound.ScratchTrial(seed,me,trialZone);
                game=local.State;
                lastPhase=lastShot=ticketShown=ticketClosed=-1;
                displayAt=Clock+90;
                Go(Page.Game);
                yield return end;
                int guard=3600;
                while(--guard>0) {
                    if(game.Picking) local.Stamp(game.Turn.Id,5+game.Turn.Id%4);
                    local.Tick(); displayAt=Clock+90;
                    turnJournal.Observe(game);
                    if(Trip.Scratching(game) && game.TargetAt-game.PhaseTicks==5) {
                        yield return end;
                        if(ticketClosed!=game.Latest.At) Shot("slip-missed"+i);
                        CheckThat(ticketClosed==game.Latest.At && ticketShown<0 && !Trip.Scratch.Seen &&
                            Trip.Valid(game),"no scratch preview result "+i);
                        if(i==0) Shot("slip-fold");
                    }
                    var a=Trip.Scratch;
                    if(!a.Seen) continue;
                    if(a.At==game.Now) {
                        yield return end;
                        CheckThat(ticketClosed>0 && ticketShown<0 && a.Result==i && Trip.Valid(game),"scratch in flight "+i);
                    }
                    if(game.Now-a.At!=5) continue;
                    yield return end;
                    if(ticketShown!=a.At) Shot("slip-hidden"+i);
                    CheckThat(ticketShown==a.At && DamageLabel(game.Latest)==NightScratch.Outcome(a.Id,i) &&
                        ImpactInfo(game.Latest).Contains(ScratchRate(a)),"scratch outcome "+i);
                    Shot("slip-land"+i);
                    ticketShown=-1; feedback=0; yield return end;
                    CheckThat(ticketShown==a.At,"still scratch "+i);
                    break;
                }
                CheckThat(guard>0,"scratch not seen "+i);
            }
            CheckThat(Notes.Shifts==visits,"scratch practice wrote a save");
            feedback=saved;
            Debug.Log("FESTIVAL_SCRATCH_OK sealed=6 revealed=6 reduced=6");
        }

        IEnumerator CheckActions()
        {
            var end=new WaitForEndOfFrame();
            PracticeRate=0;
            selected=2;
            trialRoutes=new NightRoutes(17021);
            int stamps=0,arrivals=0,visible=0,status=0,captured=0,planted=0;
            silent=false; effectsLevel=7; cueCounts=new int[tones.Length];
            chainSamples=0;
            railMerged=railFrames=railSwitch=railMax=railHidden=railPairs=0;
            CheckTicketNames();
            seenOrder=0;
            CheckQuickFaces();
            CheckNeutralCues();
            bool heal=false,misfire=false,duet=false,echo=false,gift=false,trigger=false;
            int lines=0,styles=0,parts=0;
            for(int scene=0;scene<3;scene++) {
                nightMode=scene!=0;
                trialZone=scene==1?6:-1;
                bossTrial=scene==2;
                feedback=2;
                Practice((uint)(188+scene*131));
                // Freeze interpolation as well as simulation while stepping through the two-tick flight.
                displayAt=Clock+90;
                yield return end;
                for(int step=0;step<300 && game.Phase==Phase.Draw;step++) {
                    StepPractice(local);
                    if(step!=30) continue;
                    float until=Clock+12;
                    do { yield return end; }
                    while((scene==0?openingWins<0:prediction.Battles==0) && Clock<until);
                    if(scene==0) CheckOdds();
                    else CheckExpeditionOdds();
                    Shot("forecast"+scene);
                    if(scene<2) yield return CheckGuideTabs();
                }
                yield return end;
                CheckThat(game.Picking && !visibleTurn.Preparing && visibleTurn.Position<0,"no target on hand");
                CheckThat(litSeats==0 && litReceiver<0,"no light before action");
                CheckMyNumber();
                Shot("pick"+scene);
                yield return CheckReadingPause(scene);
                if(scene==1) yield return CheckSheetSelection();
                yield return CheckTicketPose(scene);
                int observed=0,selectedAt=-1,firstCue=0;
                for(int tick=0;InFight && tick<5000 && observed<32;tick++) {
                    var old=game.Latest;
                    StepPractice(local);
                    if(!InFight) break;
                    var t=game.Turn;
                    if(t.Step==TurnStep.Acting && game.Latest==null && game.TargetAt-game.PhaseTicks==6) {
                        yield return end;
                        CheckThat(visibleTurn.Preparing && visibleTurn.Actor==game.Actor && visibleTurn.Receiver< -1,"first actor");
                        CheckThat(litReceiver==-1,"no light on a reserved target");
                        Shot("wind"+scene); stamps++;
                    }
                    if(game.Latest!=old && game.Latest!=null && game.Latest.Cause!=Technique.Overtime) {
                        yield return end;
                        VerifyStageLight(game.Latest,false);
                        CheckTurnStrip();
                        CheckChainLine(true);
                        if(observed==0) Shot("air"+scene);
                        CheckThat(headlineShown==null,"no headline in flight");
                        CheckThat(Present==game.Now && !visibleTurn.Preparing && visibleTurn.Receiver< -1 &&
                            visibleTurn.Actor==game.Latest.From,"hidden until contact scene="+scene+" frame="+game.Now+" render="+Present+
                            " shot="+game.Latest.At+" actual="+visibleTurn.Actor+"/"+visibleTurn.Receiver+" expected="+game.Latest.From+
                            " prep="+visibleTurn.Preparing+" phase="+t.Step+" rate="+PracticeRate);
                        arrivals++;
                    }
                    var h=game.Latest;
                    if(h!=null && game.Now-h.At==1 && observed<3 && h.Cause!=Technique.Overtime) {
                        yield return end;
                        VerifyStageLight(h,false);
                        Shot("throw"+scene+"-"+observed);
                    }
                    if(h!=null && h.Delta<0 && h.Cause!=Technique.Overtime && !t.Picking) {
                        int since=game.Now-h.At;
                        var now=new HitBeat(game,game.Now);
                        int band=(now.Heavy?1:0)+(h.To<0?2:0),mask=1<<band;
                        if(since==2 && (captured&mask)==0) {
                            selectedAt=h.At;
                            captured|=mask;
                            firstCue=cueCounts[ImpactCue(now)];
                            yield return end;
                            CheckThat(skidAt<0 && now.Landed && visibleTurn.Hit(h.To) &&
                                cueCounts[ImpactCue(now)]>firstCue,"weapon on contact "+band);
                            firstCue=cueCounts[ImpactCue(now)];
                            Shot("blow"+band+"-hit");
                        }
                        if(h.At==selectedAt && since==5) {
                            yield return end;
                            CheckThat(skidAt<0 && now.Knock>0 && now.RecoilLift>0 && visibleTurn.Hit(h.To) &&
                                firstCue==cueCounts[ImpactCue(now)],"one impact per contact "+band);
                            Shot("blow"+band+"-lift");
                        }
                        if(h.At==selectedAt && since==(now.Heavy?10:8)) {
                            yield return end;
                            CheckThat(now.RecoilLift<=.001f && now.Settle>0,"land before recovery "+band);
                            if(h.To>=0 || !Street || CueUnit(contactUnit))
                                CheckThat(now.Braking && skidAt==h.At && skidSparks==now.Heavy &&
                                    Vector2.Distance(skidOrigin,Body(h.To).Ground)<95,"skid at feet "+band);
                            if(h.To>=0) {
                                CheckThat(cast[h.To].Pose==PoseFrame.Brace,"landed in a crouch "+band);
                                CheckRecoveryCurve(h);
                            }
                            planted|=mask;
                            Shot("blow"+band+"-plant");
                        }
                    }
                    if(h==null || t.Picking || game.Now-h.At!=4 || h.Cause==Technique.Overtime) continue;
                    int healing=cueCounts[CareCue]+cueCounts[WrongMedicine];
                    int dry=h.Delta==0?FirstNeutralCue+NeutralIndex(ContactSignal(h)):-1;
                    int heard=dry<0?0:cueCounts[dry];
                    yield return end;
                    VerifyStageLight(h,true);
                    CheckTurnStrip();
                    CheckChainLine(false);
                    if(dry>=0) {
                        CheckThat(cueCounts[dry]==heard+1 && cueCounts[CareCue]+cueCounts[WrongMedicine]==healing,
                            "neutral effect without heal sound "+ContactSignal(h)+" at "+game.Now);
                        if(status<5) Shot("nochange"+status);
                        status++;
                    }
                    CheckThat(visibleTurn.Actor==h.From && (visibleTurn.Partner<0?-1:game.Players[visibleTurn.Partner].Hero)==ExpectedMate(h) &&
                        visibleTurn.Hit(h.To),"one visible contact");
                    if(headlineShown!=null) {
                        CheckThat(headlineShown==h,"source and result of this hit");
                        CheckFaces(h);
                        if(lines==0) CheckFaceNames();
                        if(watchedItem>=0 && h.Order>0 && parts++==0) Shot("part-hit");
                        if(!trigger && OnNight && StrikeValue(h)=="발동") {
                            CheckThat(ContactSignal(h)==FloorSignal.Trigger,"status trigger distinct from block");
                            Shot("trigger");
                            trigger=true;
                        }
                        int swing=h.To<0?-h.Delta:h.Delta;
                        CheckThat(ResultInk(h)==(swing>0?Board.Aqua:swing<0?Coral:Board.Slate),"color by team outcome");
                        lines++;
                        if(!gift && h.To<0 && h.Delta>0) { Shot("gift"); gift=true; }
                    } else CheckThat(scene>0,"all quick hits have headlines");
                    if(h.Delta!=0 && h.Partner<0) {
                        int style=h.Delta>0?h.To<0?8:7:Weapon(h.From);
                        if((styles&(1<<style))==0) {
                            styles|=1<<style;
                            Shot("ink"+style);
                        }
                    }
                    if(observed<3) Shot("impact"+scene+"-"+observed);
                    if(!heal && h.Delta>0) { Shot("heal"); heal=true; }
                    if(!misfire && h.From!=h.To && h.To>=0 && h.Blunder) { Shot("misfire"); misfire=true; }
                    if(!echo && h.Order>0 && h.From!=visibleTurn.Owner) { Shot("chain"); echo=true; }
                    if(!duet && h.Partner>=0) { Shot("assist"); duet=true; }
                    if(observed==0) {
                        feedback=0;
                        yield return end;
                        CheckThat(visibleTurn.Actor==h.From && visibleTurn.Hit(h.To),"stable in reduced motion");
                        if(headlineShown==h) CheckFaces(h);
                        Shot("stillFocus"+scene);
                        feedback=2;
                    }
                    observed++; visible++;
                }
            }
            CheckThat(stamps==3 && arrivals==visible && visible>=12 && echo && heal && misfire && duet && gift && trigger && lines>=32,"mix of actions "+stamps+" "+arrivals+"/"+visible+" "+echo+" "+heal+" "+misfire+" "+duet);
            CheckThat(parts>0,"ordinary build activation");
            Debug.Log("FESTIVAL_PART_HITS_OK follow="+parts);
            Debug.Log("FESTIVAL_RECOIL_OK hits="+captured+" landings="+planted);
            CheckThat(captured==15 && planted==15,"ally and opponent, heavy and light landing");
            watchQuick=false;
            CheckThat(chainSamples==((1<<2)|(1<<3)|(1<<4)),"two, three and four-hit tickets");
            Debug.Log("FESTIVAL_CHAIN_TICKETS_OK sizes=2,3,4");
            Debug.Log("FESTIVAL_CHAINS_OK total="+railFrames+" different="+railSwitch+" max="+railMax+
                " pairs="+railPairs+" flight="+railHidden+" merged="+railMerged);
            CheckThat(railFrames>0 && railMax==4 && railHidden>0 && railSwitch>0 && railMerged>0 && railPairs>0,"live chain coverage");
            yield return CheckDrawLabels();
            yield return CheckClawLabels();
            yield return CheckSkids();
            yield return CheckCandy();
            yield return CheckBumpers();
            yield return CheckTapeActions();
            CheckThat(status>0 && cueCounts[FirstNeutralCue+1]>0,"neutral and tape cues");
            Debug.Log("FESTIVAL_LIGHT_OK contacts="+visible+" neutral="+status+" cues=4");
            yield return CheckPaperSounds();
            yield return CheckManySigns();
            yield return CheckScratchView();
            yield return CheckTicketInk();
            // The three opening battles do not always include the record
            // player. Reach it by winning a normal quick match.
            nightMode=bossTrial=false; trialZone=-1; feedback=2;
            for(uint seed=1;seed<=20 && styles!=511;seed++) {
                Practice(seed);
                displayAt=Clock+90;
                int guard=20000;
                while(game.Phase!=Phase.Result && styles!=511 && guard-->0) {
                    StepPractice(local);
                    var h=game.Latest;
                    if(!InFight || h==null || h.Partner>=0 || h.Delta==0 || game.Now-h.At!=4) continue;
                    int style=h.Delta>0?h.To<0?8:7:Weapon(h.From);
                    if((styles&(1<<style))!=0) continue;
                    styles|=1<<style;
                    yield return end;
                    Shot("ink"+style);
                }
            }
            CheckThat(styles==511,"seven contact styles and two heals "+styles);
            Debug.Log("FESTIVAL_IMPRINTS_OK weapons=7 recovery=2");
            CheckThat(seenOrder==7,"local ticket before, during and after an action");
            Debug.Log("FESTIVAL_TURN_ORDER_OK waiting=1 active=1 done=1");
            yield return CheckRivalResponse();
            yield return CheckRivalHealing();
            yield return CheckRivalMisfires();
            yield return CheckCrewMotion();
            yield return CheckGestureContacts();
            yield return CheckTurnSteps();
            yield return CheckShortReturns();
            yield return CheckSealEffects();
            yield return CheckCrewReactions();
            yield return CheckDuetMiss();
            yield return CheckFinalPrint();
            yield return CheckDoublePrint();
            yield return CheckPlunger();
            yield return CheckEventPriority();
            cueCounts=null;
            yield return CheckMeters();
            yield return CheckTurnLesson();
            CheckArenaClicks();
            yield return CheckSoloMenu();
            Debug.Log("FESTIVAL_ACTIONS_OK scenes=3 windups="+stamps+" contacts="+visible+" reduced=3 lines="+lines+" gift="+gift+" trigger="+trigger);
        }
    }
}
#endif

using UnityEngine;
using static Sillyeok.Board;
using C=Sillyeok.NightCatalog;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        static readonly int[] DrawColors={Milk,Sun,0xff777c,0xdbadff,Aqua,0x88f9ec,0xffcb49,0xff95ac,0xaaff83,VisitColor,MaskColor};
        static readonly int[] StubPoses={2,1,4,5};
        static readonly int[] StubColors={0xffad73,0x69eadd,0xa9ceff,0xe6adff};
        const int Mint=0x81ffb4,Coral=0xff9586;

        // Keep the ground and the back row in place. The front row steps
        // inward while the ticket tray is raised and spreads back out on play.
        float Tray()
        {
            var t=game.Turn;
            if(t==null || !InFight) return 0;
            float raised=SimpleFight?.28f:1;
            if(t.Picking) return raised;
            float age=Present-t.At;
            if(feedback==0) return 0;
            if(t.Step==TurnStep.Landing) return raised*Smooth((age-6)/6);
            if(t.Step==TurnStep.Spinning) return raised*(1-Smooth(age/TurnTable.Spin));
            return 0;
        }
        static float LaneDepth(float height,float amount) => height-Mathf.Max(0,height-299)*(1-(.88f-.29f*amount));

        internal static float DeckAnchor(Frame s,float tray) =>
            s.Phase==Phase.Fight?LaneDepth(OpponentY,tray):OpponentY;

        // Use the assigned row before perspective and jump offsets.
        static bool InFrontRow(Fighter employee) => employee.Y>575;

        void MakeRoom()
        {
            float amount=Tray();
            for(int i=0;i<game.Count+(Street?Trip.Units:1);i++) {
                int slot=i<game.Count?i:BossSlot+i-game.Count;
                ref var f=ref cast[slot];
                f.Ground.y=LaneDepth(f.Ground.y,amount);
                f.Size*=1-.105f*amount;
                if(Street && amount>0 && i<game.Count) {
                    // Stagger the rows sideways as the card rail slides up.
                    // This preserves the perspective gap at smaller heights.
                    bool front=InFrontRow(game.Players[i]);
                    float sign=StreetMap.Reversed(Trip)?-1:1;
                    // Wave spawns bracket a gap centered on 759 or 841, not
                    // 800. Recenter the entire party so their spacing survives
                    // a full 33 px of enemy sway on the close flank.
                    float center=Trip.Goal==StreetGoal.Waves?(Trip.Zone%2==0?-51:31):0;
                    f.Ground.x+=amount*(center+sign*(front?41:-26));
                    if(!front) f.Ground.y+=15*amount;
                }
                // Keep the tray bob off planted shoes, including the first
                // part of a full rehearsal while the cards are leaving.
                bool planted=game.Picking || (feedback==2 && game.Turn.Step==TurnStep.Spinning);
                if(amount>.8f && feedback>0 && !menu && !turnGuide && (!planted || i>=game.Count)) {
                    float phase=Clock*3.9f+slot*1.76f;
                    f.Lift+=amount*(1+Mathf.Sin(phase))*2.2f;
                    f.Tilt+=amount*Mathf.Sin(phase*.9f)*2.4f;
                }
            }
        }

        // The central stub gets its own reaction beat. Pose offsets are
        // gone before the first strike. No role, target or damage is changed.
        void RespondToTicket(float tick)
        {
            var t=game.Turn;
            if(t.Step!=TurnStep.Showing || t.Stub>TurnTable.Rare && !BlackTicket.Is(t.Stub)) return;
            float age=tick-t.At;
            float open=feedback==0?1:Smooth(age/5)*(1-Smooth((age-TurnTable.Duration(t.Stub)+9)/8));
            for(int i=0;i<game.Count+(Street?Trip.Units:1);i++) {
                int slot=i<game.Count?i:BossSlot+i-game.Count;
                ref var person=ref cast[slot];
                bool boss=!Street && slot==BossSlot;
                if(boss) person.Size*=1-.17f*open;
                float room=331+person.Size+(slot<BossSlot?53:0);
                person.Ground.y+=Mathf.Max(0,room-person.Ground.y)*open;
            }
            if(feedback==0) return;
            float level=feedback==2?1:.35f;
            float pulse=Smooth(age/6)*(1-Smooth((age-TurnTable.Duration(t.Stub)+14)/11))*level;
            for(int i=0;i<game.Count;i++) {
                ref var f=ref cast[i];
                float bounce=Hop((age-4-i*2)/19);
                float side=f.Left?-1:1;
                switch(t.Stub) {
                    case 201: case 209: case 211:
                    case 1: case 2: case 3: case 4:
                        if(bounce>0 && feedback==2) f.Pose=2;
                        f.Lift+=46*bounce*level;
                        f.Tilt+=12*side*bounce*level;
                        break;
                    case 202: case 203: case 204: case 207: case 208: case 210: case 212:
                    case 5: case 6: case 7: case 8:
                        if(pulse>.5f) f.Pose=3;
                        f.Tilt-=side*pulse*(8+5*Mathf.Cos(age*1.2f+i));
                        f.Lift+=t.Stub==7?34*bounce*level:0;
                        if(t.Stub==5 || t.Stub==7) f.Tint=pulse>.42f?0xffbca3:White;
                        break;
                    case 9:
                        f.Lift+=pulse*(17+14*Mathf.Sin(age*.26f+i));
                        f.Tilt+=pulse*11*Mathf.Sin(age*.27f);
                        break;
                    case 10:
                        float flip=Smooth((age-5-i*1.4f)/23);
                        f.Lift+=level*Hop(flip)*55;
                        f.Tilt+=feedback==2?360*flip*side:9*side*Hop(flip);
                        break;
                    case 11:
                        f.Tilt+=13*pulse*Mathf.Cos(age*.67f+i);
                        f.Lift+=19*pulse*Mathf.Abs(Mathf.Sin(age*.32f+i));
                        break;
                    case 205: case 206: case 12:
                        if(i==t.Star) {
                            f.Lift+=pulse*50;
                            if(pulse>.41f) f.Pose=2;
                        } else {
                            f.Left=cast[t.Star].Ground.x<f.Ground.x;
                            f.Tilt+=pulse*(f.Left?-14:14);
                        }
                        break;
                }
            }
        }

        // The black box keeps earlier bouts, but the label and live punchline
        // refer only to the previous turn against the current opposition.
        static bool RecentCut(Frame s)
        {
            var t=s.Turn;
            return t.CutCount>0 && t.Cuts[0].Round==s.RoundKey && t.Cuts[0].Turn+1==t.Id;
        }

        enum PickNotice { None, Odds, Band, Delivery, Chorus, Replay }

        // The caption and F5 share a single target only when both refer to
        // this very cut. Older highlights and group comments stay separate.
        PickNotice NoticeForPick(bool details,bool recent)
        {
            if(details || turnGuide) return PickNotice.None;
            if(Signing || Scheduled) return PickNotice.Odds;
            if(HasBands && Trip.Standing) return PickNotice.Band;
            if(HasCarry && Trip.CanDeliver && game.Turn.Number==1) return PickNotice.Delivery;
            if(showHands && turnJournal.Reply!=null && turnJournal.Ready(game)) return PickNotice.Chorus;
            return recent && !game.Turn.Cuts[0].Auto && game.Turn.Cuts[0].Irony?PickNotice.Replay:PickNotice.None;
        }

        void ReplayPunchline(Outtake cut)
        {
            bool hot=Area("turnCut",413,144,774,50) && (focusMouse || ChoosingOption);
            ui.Box(413,144,774,50,hot?Sun:Ink,9,.98f);
            ui.Box(420,149,166,40,hot?Ink:Aqua,6);
            ui.Words("F5  다시 보기",424,147,157,43,21,hot?Milk:Ink);
            string speaker=cut.Speak<0?NameOf(cut.Speak):smallName[cut.Speak];
            string text=speaker+"  “"+Outtake.Boasts[cut.Verb-5]+"”   →   "+CutImpact(cut,false,true);
            ui.Words(text,594,146,580,45,21,hot?Ink:Milk);
#if FESTIVAL_PROBE
            replayCaption=ui.LastDropText;
#endif
        }

        // The same corner shows the rule at rest and its actual draw
        // only once the hit arrives. The action order stays in place.
        void QuickDrawLabel(int column)
        {
            SetChances(game.Rule);
            ui.Badge(25,82,314,54,Ink,9);
            ui.ChanceIcon(column,57,109,40);
            ui.Words(OddsLabels[column],82,84,138,49,25,Milk);
#if FESTIVAL_PROBE
            printedDraw=ui.LastDropText;
#endif
            ui.Box(226,89,99,40,OddsColors[column],6);
            ui.Words(OddsValues[column],230,86,91,43,27,Ink);
#if FESTIVAL_PROBE
            printedRate=ui.LastDropText;
#endif
        }

        bool pastLink;
        void TurnBattle(HitBeat beat,float wind)
        {
            var s=game;
            var t=s.Turn;
            var readout=visibleTurn;
#if FESTIVAL_PROBE
            ClearStripSamples();
            printedDraw=printedRate=null;
            printedHoles=-1;
#endif
            if(SimpleFight) {
                SimpleTurn(beat,wind);
                return;
            }
            bool expedition=OnNight, reviewing=PinnedReview;
            if(reviewing) ReviewCurtain();
            if(Street) StreetProgress();
            else {
                ui.Badge(21,18,374,59,Ink);
                string title=expedition?(Trip.IsRehearsal?"연습":(Trip.Leg+1)+"구간")+"   /   "+C.Zone[Trip.Zone]:
                    Roster.Rounds[s.Stage]+"   /   "+Roster.Streets[s.Stage];
                ui.Words(title,45,20,324,53,24,Milk,Left);
#if FESTIVAL_PROBE
                sightVenue=ui.LastDropText;
#endif
                int draw=beat.ActionColumn(s);
                if(draw>=0) QuickDrawLabel(draw);
                else {
                    ui.Badge(25,82,expedition?283:314,44,Ink,9);
                    string note=expedition?"보스   ·   승차권 "+TicketDisplay+"장":
                        Shift.Names[t.Level]+"   ·   "+Roster.Rules[s.Rule]+(s.Frenzy?" 발동":"");
                    ui.Words(note,43,82,expedition?249:278,43,21,Aqua,Left);
#if FESTIVAL_PROBE
                    sightObjective=ui.LastDropText;
#endif
                }
                NightBar(426,22,615,58,true,beat);
            }
            BattleViewButtons(false);
            if(t.Picking) {
                bool hasReceipt=t.Number>1 && showHands && !turnGuide;
                if(!hasReceipt) ResetPeek();
                bool details=hasReceipt && PeekTurn(t,readout);
                bool recent=RecentCut(s);
                var note=NoticeForPick(details,recent);
#if FESTIVAL_PROBE
                replayCaption=null;
#endif
                if(note==PickNotice.Replay) ReplayPunchline(t.Cuts[0]);
                else if(t.CutCount>0)
                    Button("turnCut",recent?"F5    방금 장면 다시 보기":"F5    다시 보기   "+t.CutCount,24,144,307,47,reviewing || !recent?Indigo:Aqua,20);
                if(reviewing)
                    Button("turnPhotoClose","Esc   닫기",1210,90,215,52,Indigo,22);
                if(details) ReviewPage(t);
                else if(note==PickNotice.Odds) {
                    bool hot=Area(Signing?"turnClauses":"turnSignals",403,147,792,46);
                    ui.Box(403,147,792,46,hot?Sun:Ink,10,.97f);
                    ui.Words(Signing?"첫 턴 약관   /   "+NextClause()+"     Y   약관":"특집 방송   /   "+ShowOdds(RemainingShows)+"     F9   편성표",420,146,760,45,21,hot?Ink:Sun);
                } else if(note==PickNotice.Band) {
                    BandHint();
                } else if(note==PickNotice.Delivery) {
                    CarryNotice();
                } else if(note==PickNotice.Chorus) {
                    var book=turnJournal;
                    ui.Box(403,147,792,46,Ink,10,.96f);
                    ui.Box(411,152,112,36,Aqua,7);
                    ui.Words(s.Count+"인 합창",416,151,102,36,20,Ink);
                    ui.Words("“"+Outtake.Boasts[book.Unison-5]+"”    →    "+book.Reply,
                        529,146,646,45,22,Sun);
#if FESTIVAL_PROBE
                    groupResult=ui.LastDropText;
#endif
                }
            }
            else ActionCallout(beat,wind,false);
            ui.NextGroup();
            if(!reviewing && HasWork) ShowWork(beat);
            if(!reviewing && HasStunts) BoardingNotice();
            revealHands=expedition && t.Picking && HoldingHands;
            if(t.Picking) TicketTray(t);
            receiptTip=oddsTip=logTip=false;
#if FESTIVAL_PROBE
            lessonFrame=-1;
            lessonText=pickQueueText=null;
#endif
            TurnRail(t,beat,readout);
            if(oddsTip) {
                // The underline has no hit region and never takes control
                // away from the four action cards or the chance button.
                ui.Box(1189,78,141,6,Sun,3);
                ui.Box(1195,84,125,3,Ink,1);
            }
            if(t.Step==TurnStep.Spinning || t.Step==TurnStep.Showing) RevealStub(t);
            ui.NextGroup();
            ui.Box(0,797,1600,103,Ink);
            ui.Box(0,797,1600,4,Milk);
            NightBar(13,812,338,42,false,beat);
            int gain=beat.Caption?ExtraCharge(beat.Hit,beat.Charge):0;
            bool pairing=TeamMeter(beat,gain);
            bool totals=t.Picking && t.Number>1 && !reviewing && showHands && !revealHands;
            // An interrupted turn can mix receipts and equipment. Label only
            // a complete row so a hand is never presented as a past result.
            for(int i=0;totals && i<s.Count;i++) totals=readout.Hits(i)>0;
#if FESTIVAL_PROBE
            pastLabel=null;
            introSeats=readySeats=0;
#endif
            pastLink=totals && CanReview;
            if(totals) {
                bool hot=pastLink && Area("turnPast",239,854,118,46) && focusMouse;
                ui.Box(243,853,107,40,hot?Sun:Indigo,6);
                ui.Words(pastLink?"지난 턴 ›":"지난 턴",246,853,99,40,21,hot?Ink:Milk);
#if FESTIVAL_PROBE
                pastLabel=ui.LastDropText;
#endif
            }
            else ChargeCount(beat,gain);
            hoveredHand=-1;
            resultTurn=t.Id;
            seatLinks=0;
            for(int i=0;i<s.Count;i++) TurnFriend(beat,readout,i,pairing && readout.Active(i));
#if FESTIVAL_PROBE
            ReadRoomMeter(beat,pairing);
#endif
            if(expedition && t.Picking) HandPopup(beat,revealHands);
        }

        void ActionCallout(HitBeat beat,float wind,bool simple)
        {
            if(OnNight) {
                var t=game.Turn;
                if(!CastIntro(beat,wind) && !BandBanner(beat) && !CarryBanner(beat) && !ScratchBanner(beat) && !TuneBanner(beat) && !KickBanner(beat) && !DodgeBanner(beat) && !CharmBanner(beat) && !DrinkBanner(beat) && !RescueBanner(beat) && !BonusBanner(beat) && !MixBanner(beat) && !HabitBanner(beat) && !RoadBanner(beat,wind) && (!Street || t.Kind==Surprise.Clause || !StreetBanner(beat))) NightCallout(beat,wind);
                if(simple) return;
                string condition=StatLine(Trip.On(-1));
                if(condition!="" && t.Step!=TurnStep.Showing) {
                    ui.Box(1203,91,372,38,Ink,9,.94f);
                    ui.Words(condition,1219,90,340,38,19,Aqua);
                }
            } else {
                QuickCallout(beat,wind);
                if(!simple) BingoContact(Present);
            }
        }

        void QuickCallout(HitBeat beat,float wind)
        {
            if(beat.Caption) { HitHeadline(beat); return; }
            if(ShowPlunger(beat,wind)) return;
            if(beat.Hit!=null && !beat.Landed || !game.Spotlight || wind<2 || game.Cause==Technique.Overtime) return;
            ui.Badge(445,90,710,56,Ink,10);
            string line=game.Partner>=0?Pair(game.Actor,game.Partner)+"    합동기!":
                NameOf(game.Actor)+"   "+SpotlightMove();
            ui.Words(line,465,91,670,50,23,Sun);
        }

        // A new player needs the action and the binding first. Keep the seat
        // order and move the single preview line next to their own portrait.
        bool IntroQuickPick(TurnState t) =>
            t.Picking && t.Number==1 && TeachingTurn && showHands && !OnNight;

        // Only the next order is known during selection. The color and face
        // match the fixed seats below. A shared costume needs explicit names.
        bool PortraitQueue(TurnState turn)
        {
            if(!turn.Picking || turn.StandIn!=0 || PinnedReview) return false;
            int shown=0;
            for(int i=0;i<game.Count;i++) {
                int flag=1<<game.Players[i].Hero;
                if((shown&flag)!=0) return false;
                shown|=flag;
            }
            return true;
        }

        // The local tag costs 32 units. Borrow those from the short
        // opponent slot so a six-character name still fits in a full room.
        float OrderSlot(float width,int seat)
        {
            int slots=game.Turn.Order.Length;
            float step=width/slots;
            if(slots!=5 || !network || (uint)me>=game.Count || turnName[me].Length<=4) return step;
            return step+(seat==me?32:seat<0?-32:0);
        }

        void WaitingOrder(float x,float y,float width)
        {
            int[] order=game.Turn.Order;
            for(int i=0;i<order.Length;i++) {
                int seat=order[i];
                bool mine=seat==me;
                float step=OrderSlot(width,seat);
                float center=x+step*.5f;
                if(i!=0) {
                    float gap=x;
                    ui.Line(new Vector2(gap-5,y+13),new Vector2(gap+4,y+21),4,Slate);
                    ui.Line(new Vector2(gap+4,y+21),new Vector2(gap-5,y+29),4,Slate);
                }
                x+=step;
                if(mine) {
                    float plate=Mathf.Min(step-20,220);
                    float left=center-plate*.5f;
                    ui.Box(left,y,plate,42,Indigo,8);
                    ui.Box(left+5,y+4,33,34,Sun,5);
                    ui.Words((i+1).ToString(),left+5,y+2,33,36,23,Ink);
                    ui.Box(left+plate-34,y+6,29,29,Sun,4);
                    ui.Words("나",left+plate-34,y+4,29,31,19,Ink);
#if FESTIVAL_PROBE
                    myNumberTag=ui.LastDropText;
#endif
                    string name=turnName[seat];
                    if(RoleName(name) || name.Length>MaxNickname) name=smallName[seat];
                    ui.Words(name,left+39,y+1,plate-75,38,21,Sun);
#if FESTIVAL_PROBE
                    myNumber=i;
                    myOrderName=ui.LastDropText;
#endif
                } else if(seat<0) {
                    ui.Words((i+1).ToString(),center-52,y+1,31,38,21,Coral);
                    ui.Words(Street?"적 무리":"상대",center-19,y+1,75,38,21,Coral);
                } else {
                    int hero=game.Players[seat].Hero;
                    ui.Words((i+1).ToString(),center-42,y+1,29,38,21,Slate);
                    ui.Oval(center+13,y+21,41,41,Colors[hero]);
                    ui.Portrait(true,hero,center-7,y+1,40,false);
#if FESTIVAL_PROBE
                    queueSeats|=1<<seat;
                    queueHeroes|=1<<hero;
#endif
                }
            }
        }

        void OrderLine(float x,float y,float width,TurnReadout readout,bool trace)
        {
            var t=game.Turn;
            bool quiet=t.Picking && readout.Position<0;
            ui.Box(x-7,y-3,width+14,49,Ink,10,.96f);
#if FESTIVAL_PROBE
            queueSeats=queueHeroes=0;
#endif
            if(quiet && PortraitQueue(t)) {
                WaitingOrder(x,y,width);
                return;
            }
            for(int i=0;i<t.Order.Length;i++) {
                int who=t.Order[i];
                bool live=i==readout.Position,done=i<readout.Position;
                float left=x,step=OrderSlot(width,who);
                x+=step;
                int accent=who<0?Coral:Colors[game.Players[who].Hero];
                if(!quiet || who==me) ui.Box(left+1,y+1,step-2,40,live?Sun:done?Ink:Indigo,9);
                if(done) {
                    ui.Line(new Vector2(left+12,y+20),new Vector2(left+20,y+28),4,Slate);
                    ui.Line(new Vector2(left+20,y+28),new Vector2(left+32,y+12),4,Slate);
                } else if(quiet && who!=me) {
                    ui.Words((i+1).ToString(),left+7,y+3,29,32,19,Slate);
                } else {
                    ui.Box(left+8,y+5,28,31,live?Ink:accent,5);
                    ui.Words((i+1).ToString(),left+7,y+3,29,32,19,live?Sun:White,border:live?0:1);
                }
                // Identify the local ticket by seat. A ride may shuffle the
                // order after the spin, and a chain can have several actors.
                bool mine=who>=0 && who==me, proxy=who>=0 && t.StandIn==who+1 && !WaitingForFace;
                bool tag=mine && !proxy && !(live && trace);
                float room=step-48-(tag?32:0);
                if(tag) {
                    int paper=done?Slate:live?Ink:Sun;
                    ui.Box(left+step-38,y+6,29,29,paper,4);
                    ui.Words("나",left+step-38,y+4,29,31,19,live?Sun:Ink);
#if FESTIVAL_PROBE
                    myNumberTag=ui.LastDropText;
#endif
                }
                string name=who<0?(Street?"적 무리":"상대"):turnName[who];
                if(who>=0 && (name.Length*21+(proxy?50:0)>room || RoleName(name)))
                    name=smallName[who];
                if(proxy) name=mine?"내가 대역":"대역 "+name;
                if(live && trace) name=mine?"내 차례":(who>=0?smallName[who]:name)+" 차례";
                ui.Words(name,left+37,y+1,room,38,21,live?Ink:done?Slate:mine?Sun:White);
#if FESTIVAL_PROBE
                if(mine) { myNumber=i; myOrderName=ui.LastDropText; }
                if(live && trace) chainOwner=ui.LastDropText;
#endif
            }
        }

        string TurnKey(int index)
        {
            if(index==0) return keys[FightKeys.Attack]==KeyCode.Mouse0?keys.Key(FightKeys.ExtraAttack):keys.Key(FightKeys.Attack);
            return keys.Key(FightKeys.Attack+index);
        }
        void TicketLabel(int index,float x,float y,bool selected,bool pale,bool sending)
        {
            string key=selected?sending?"내 선택":"확정":TurnKey(index);
            float width=Mathf.Clamp(30+key.Length*15,54,150);
            int ink=selected?Ink:pale?Slate:Indigo;
            ui.Box(x+201-width*.5f,y+12,width,38,pale?Ink:ink,6);
            ui.Words(key,x+206-width*.5f,y+11,width-10,38,24,selected?Sun:pale?Slate:White);
#if FESTIVAL_PROBE
            entryKeys[index]=ui.LastDropText;
#endif
            ui.Words(Gestures[index],x+121,y+51,161,58,32,ink);
#if FESTIVAL_PROBE
            entryActions[index]=ui.LastDropText;
            entryFlags|=1<<index;
#endif
        }

        string ReadyCount(TurnState t) => "준비  "+t.Ready+" / "+game.Count+"명";

        const string PickRule="효과와 대상은 추첨!";

        void TicketPrompt(TurnState t,bool wait,bool reviewing,bool sending)
        {
            bool reading=automatic && !network && !wait && revealHands;
            bool first=!reading && turnTip==0 && CanPoint(t) && t.Gilded==0;
            bool preview=!wait && !reviewing && raisedTurn==t.Id && (uint)raisedCard<4;
            bool browsing=preview && Browsing(t);
            // A solo replay pauses the automatic pick. An online room keeps
            // its own clock even while the local player is reading.
            bool auto=automatic && !wait && !reading && (network || !reviewing);
            bool explain=first || t.Number==1 && !wait && !auto && !reviewing && !preview && sample==null;
            string note=reading?"손패 보는 중":explain?PickRule:network || wait || auto?ReadyCount(t):
                reviewing?"지난 턴 보는 중":preview?PreviewTitles[raisedCard]:
                TeachingTurn?"클릭 또는 표시된 키":"내 차례 준비";
            string task=sending?"보내는 중…":wait?"선택 완료":reading?"자동 선택 멈춤":
                auto?"자동 선택 중":reviewing?"다음 동작 선택":
                browsing?"Enter로 확정":preview?"클릭으로 확정":"동작 하나 선택";
            ui.Box(0,594,318,138,first?Sun:Indigo,18);
            ui.Words(note,30,598,263,35,first?24:21,first?Ink:Aqua,Left);
#if FESTIVAL_PROBE
            trayNote=ui.LastDropText;
#endif
            ui.Words(task,29,628,266,49,32,first?Ink:White,Left);
#if FESTIVAL_PROBE
            trayTask=ui.LastDropText;
            pickPrompt=first?trayTask:null;
#endif
            if(network) {
                float left=(TurnTable.OnlineSeconds*Frame.Rate-t.Waited)/(float)(TurnTable.OnlineSeconds*Frame.Rate);
                ui.Box(32,678,241,7,first?Milk:Ink,2);
                string remaining=sending?"남은 시간   "+t.Seconds+"초":wait?"동료 대기   "+t.Seconds+"초":
                    auto?"F3 자동 끄기   ·   "+t.Seconds+"초":ChoiceClock(t,me,out _);
                bool urgent=t.Seconds<=3 && !wait && !auto;
                int timer=first?(urgent?0x911835:Ink):urgent?Coral:Aqua;
                ui.Box(32,678,241*left,7,timer,2);
                ui.Words(remaining,27,686,267,41,22,timer);
            } else {
                string help=wait?"모두 고르면 시작":reading?"Shift 놓으면 계속":
                    auto?"F3로 자동 끄기":reviewing && automatic?"자동 선택 잠시 멈춤":
                    browsing?"← →  동작 바꾸기":preview && FreeArrows?"← →  키보드로 보기":
                    first?"클릭 또는 표시된 키":sample!=null?"선택하면 시연 시작":FreeArrows && !reviewing?"← →  미리 보기":"시간 제한 없음";
                ui.Words(help,30,678,265,42,first?23:20,first?Ink:Slate,Left);
            }
#if FESTIVAL_PROBE
            trayClock=ui.LastDropText;
#endif
        }

        void TicketTray(TurnState t)
        {
            int mine=t.Picks[me];
            bool sending=mine==0 && Mailing(t),wait=mine!=0 || sending,reviewing=PinnedReview;
            // Only the local player sees this mark during a network round trip.
            // No ready badge or confirmation until the host announces the pick.
            int ticket=sending?postedCard:mine-5;
            bool simple=SimpleFight;
            float top=TrayTop;
            ui.Box(0,top,1600,simple?900-top:142,Ink,0,.96f);
            ui.Box(0,top,1600,4,reviewing?Indigo:Sun);
            if(simple) SimplePrompt(t,wait,sending);
            else TicketPrompt(t,wait,reviewing,sending);

            int hero=game.Players[me].Hero;
            bool portraitLine=IntroQuickPick(t);
#if FESTIVAL_PROBE
            entryFlags=0;
            entryQuote=stubQuote=null;
#endif
            for(int i=0;i<4;i++) {
                bool chosen=ticket==i;
                if(reviewing) { ReviewTicket(i,chosen,wait,sending); continue; }
                var rect=TicketBounds(i);
                float x=rect.x,y=rect.y+4;
                Area(TurnButtons[i],x,rect.y,rect.width,rect.height,!wait);
                bool hot=!wait && raisedTurn==t.Id && raisedCard==i;
                if(chosen || hot) y-=4;
                int fill=chosen?sending?Aqua:Sun:hot?White:wait?Indigo:Milk;
                bool quip=t.Expanded && (simple || !portraitLine) && (chosen || hot);
                bool pale=wait && !chosen;
                if(hot || chosen) ui.Box(x-4,y-5,306,132,chosen && !sending?Mint:Aqua,15);
                ui.Box(x,y,298,121,fill,14);
                ui.Box(x+10,y+6,94,109,pale?Indigo:StubColors[i],10);
                ui.Oval(x+112,y+1,21,21,Ink);
                ui.Oval(x+112,y+120,21,21,Ink);
                for(int j=0;j<7;j++) ui.Box(x+111,y+15+j*14,3,8,pale?Slate:Ink,0,.46f);
                ui.Crew(hero,StubPoses[i],x+59,y+(quip?93:109),quip?87:101,false,0,i==1?-14:0,White,pale?.47f:1);
                TicketLabel(i,x,y,chosen,pale,sending);
                // Keep the hand and last-turn totals visible. Only the ticket
                // under the local pointer gets a line, inside its own stub.
                if(quip) {
                    ui.Box(x+3,y+83,116,33,Ink,6);
                    ui.Words(Outtake.Boasts[i],x+5,y+82,112,34,20,chosen?Sun:Milk);
#if FESTIVAL_PROBE
                    stubQuote=ui.LastDropText;
#endif
                }
                if(chosen) PunchSeal(x+263,y+30,39,sentTurn==t.Id?(Clock-sentAt)*Frame.Rate:4);
            }
        }

        void TurnRail(TurnState t,HitBeat beat,TurnReadout readout)
        {
            int accent=t.Picking?Sun:DrawColors[(int)t.Kind];
            ui.Box(0,732,1600,65,Ink,0,.95f);
            ui.Box(0,732,1600,3,accent);
            var limit=new TurnLimit(game,beat);
            TurnNumber(t,limit);
            bool speedHover=PlaybackButtons();
#if FESTIVAL_PROBE
            chainLabel=chainOwner=myNumberTag=myOrderName=null;
            myNumber=-1;
            chainLength=0;
#endif
            if(limit.Drawing) {
                RulingRail(limit);
                return;
            }
            var trail=new TurnChain(game,beat,readout);
            bool showTrail=trail.Shown && !limit.Pending;
            bool sealedTicket=WaitingForFace;

            if(limit.Pending && beat.Landed) {
                ui.Words("승리 50%   패배 50%",137,740,299,49,22,Sun,Left);
            } else if(limit.Warning && t.Picking && t.Gilded==0) {
                ui.Words("고를 땐 전투 시간 정지",137,734,300,29,19,Milk,Left);
                ui.Words("시간 종료 시 승패 반반",137,760,300,30,19,Sun,Left);
            } else if(speedHover && t.Picking) {
                ui.Words("-  /  +     일반 행동 속도",137,740,299,49,21,Aqua,Left);
            } else if(t.Picking) {
                string cue=t.Gilded!=0?"금박 유지   ·   "+TurnTable.Name(game,t.Gilded):
                    sample!=null?"한 턴 시연   ·   저장 안 함":TurnTip(t);
                bool teaching=receiptTip || oddsTip || logTip;
                ui.Words(cue,137,740,299,49,22,teaching?Sun:Milk,Left);
#if FESTIVAL_PROBE
                pickQueueText=ui.LastDropText;
                if(teaching) lessonText=pickQueueText;
#endif
            } else if(t.Step==TurnStep.Spinning) {
                ui.Words("이번 턴 순서    →",137,740,299,49,22,Milk,Left);
            } else if(t.Kind==Surprise.Mask) {
                MaskRail(t);
            } else if(t.Kind==Surprise.Visitor) {
                VisitorRail(t);
            } else if(t.Kind==Surprise.Clause && !sealedTicket) {
                ui.Words(TurnTable.Name(game,t.Stub),143,734,300,29,19,accent,Left);
                ui.Words(beat.Hit!=null && !beat.Landed?"서류 전달 중…":ClauseLine(t),143,760,300,30,17,Milk,Left);
            } else if(t.Kind==Surprise.Signal && !sealedTicket) {
                ui.Words(SignalTicket.Names[t.Stub-SignalTicket.First],143,734,300,29,19,accent,Left);
                ui.Words(BroadcastLine(t,readout,beat),143,760,300,30,17,Milk,Left);
            } else if(showTrail) ChainRail(trail,beat);
            else if(!sealedTicket && t.Kind==Surprise.Normal && !GoldTicket.Applies(t)) {
                string label=readout.Position<0?"일반 턴":readout.Owner<0?(Street?"적 무리":"상대")+" 차례":
                    readout.Owner==me?"내 차례":smallName[readout.Owner]+" 차례";
                ui.Words(label,143,739,295,51,24,Milk,Left);
            } else {
                string result=sealedTicket?"추첨 중":GoldTicket.Applies(t)?TurnTable.Number(t.Gilded)+"   "+TurnTable.Name(game,t.Gilded):TurnTable.Number(t.Stub)+"    "+TurnTable.Name(game,t.Stub);
                ui.Words(result,143,739,301,51,23,accent,Left);
            }
            OrderLine(451,744,887,readout,showTrail);
        }

        bool PlaybackButtons()
        {
            if(network && room!=null && room.Pace>0) {
                Button("turnAuto",automatic?"F3 자동 켬":"F3 자동 끔",1350,740,131,48,automatic?Sun:Indigo,19);
                ui.Badge(1490,740,94,48,Indigo,9);
                ui.Words(PaceLabel(room.Pace),1496,739,82,47,21,DisplayRate>1?Aqua:Slate);
                return false;
            }
            if(!SpeedControl) {
                Button("turnAuto",automatic?"F3   자동 켬":"F3   자동 끔",1360,740,212,48,automatic?Sun:Indigo,20);
                return false;
            }
            Button("turnAuto",automatic?"F3 자동 켬":"F3 자동 끔",1350,740,131,48,automatic?Sun:Indigo,19);
            bool hover=Area("turnPace",1490,740,94,48);
            ui.Badge(1490,hover?737:740,94,48,hover?Sun:soloSpeed==0?Indigo:Aqua,9);
            ui.Words(PaceLabel(soloSpeed)+"  ›",1495,hover?736:739,83,47,21,!hover && soloSpeed==0?Milk:Ink);
            return hover;
        }
    }
}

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
            if(t.Picking) return 1;
            float age=Present-t.At;
            if(feedback==0) return 0;
            if(t.Step==TurnStep.Landing) return Smooth((age-6)/6);
            if(t.Step==TurnStep.Spinning) return 1-Smooth(age/TurnTable.Spin);
            return 0;
        }
        static float LaneDepth(float height,float amount) => height-Mathf.Max(0,height-299)*(1-(.88f-.29f*amount));

        internal static float DeckAnchor(Frame s,float tray) =>
            s.Phase==Phase.Fight?LaneDepth(OpponentY,tray):OpponentY;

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
                    bool front=game.Players[i].Y>575;
                    float sign=StreetMap.Reversed(Trip)?-1:1;
                    // Wave spawns bracket a gap centered on 759 or 841, not
                    // 800. Recenter the entire party so their spacing survives
                    // a full 33 px of enemy sway on the close flank.
                    float center=Trip.Goal==StreetGoal.Waves?(Trip.Zone%2==0?-51:31):0;
                    f.Ground.x+=amount*(center+sign*(front?41:-26));
                    if(!front) f.Ground.y+=15*amount;
                }
                if(amount>.8f && feedback>0 && !menu && !turnGuide) {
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

        void TurnBattle(HitBeat beat,float wind)
        {
            var s=game;
            var t=s.Turn;
            var readout=visibleTurn;
            ShortNames();
#if FESTIVAL_PROBE
            ClearStripSamples();
#endif
            bool expedition=OnNight, reviewing=PinnedReview;
            if(reviewing) ReviewCurtain();
            if(Street) StreetProgress();
            else {
                ui.Badge(21,18,374,59,Ink);
                string title=expedition?(Trip.IsRehearsal?"연습":(Trip.Leg+1)+"구간")+"   /   "+C.Zone[Trip.Zone]:RoundHeading();
                ui.Words(title,45,20,324,53,24,Milk,Left);
                ui.Badge(26,80,283,41,Ink,9);
                string note=expedition?"보스   ·   승차권 "+TicketDisplay+"장":Roster.Streets[s.Stage]+"   ·   "+Shift.Names[t.Level];
                ui.Words(note,45,81,249,38,19,Aqua,Left);
                NightBar(426,22,742,58,true,beat);
            }
            Button("turnGuide","F2  확률표",1182,19,156,56,Milk,20);
            if(expedition) Button("nightSheet","직원증",1344,19,126,56,Milk,20);
            else Button("turnRecord","기록",1344,19,126,56,Milk,20);
            if(sample!=null) Button("turnFilmList","목록",1476,19,106,56,Sun,20);
            else Button("pause","메뉴",1476,19,106,56,Milk,20);
            if(t.Picking) {
                bool details=PreviousTurn(t,readout);
                bool recent=RecentCut(s);
                if(t.CutCount>0)
                    Button("turnCut","F5    "+(recent?"방금  /  ":"")+"블랙박스  "+t.CutCount,24,144,307,47,reviewing?Indigo:Aqua,20);
                if(reviewing)
                    Button("turnPhotoClose","Esc   닫기",1210,90,215,52,Indigo,22);
                if(details && sharesPreview) ShareSheet(t);
                else if(details && turnJournal.Selected>=0) ContactPicture(t);
                else if(details) ContactSheet(t);
                else if((Signing || Scheduled) && !turnGuide) {
                    bool hot=Area(Signing?"turnClauses":"turnSignals",403,147,792,46);
                    ui.Box(403,147,792,46,hot?Sun:Ink,10,.97f);
                    ui.Words(Signing?"첫 턴 약관   /   "+NextClause()+"     Y   약관":"특집 방송   /   "+ShowOdds(RemainingShows)+"     F9   편성표",420,146,760,45,21,hot?Ink:Sun);
                } else if(HasBands && Trip.OnDuty && !turnGuide) {
                    BandHint();
                } else if(HasCarry && !turnGuide && Trip.CanDeliver && t.Number==1) {
                    CarryNotice();
                } else if(!turnGuide && showHands && turnJournal.Reply!=null && turnJournal.Ready(s)) {
                    var book=turnJournal;
                    ui.Box(403,147,792,46,Ink,10,.96f);
                    ui.Box(411,152,112,36,Aqua,7);
                    ui.Words(s.Count+"인 합창",416,151,102,36,20,Ink);
                    ui.Words("“"+Outtake.Boasts[book.Unison-5]+"”    →    "+book.Reply,
                        529,146,646,45,22,Sun);
#if FESTIVAL_PROBE
                    groupResult=ui.LastDropText;
#endif
                } else if(recent && t.Cuts[0].Irony && !turnGuide) {
                    var cut=t.Cuts[0];
                    ui.Box(403,147,792,46,Ink,10,.93f);
                    ui.Words(NameOf(cut.Speak)+"   “"+Outtake.Boasts[cut.Verb-5]+"”     →     "+
                        CutImpact(cut,false),421,146,758,45,21,Sun);
                } else if(coaching && sample==null && t.Id<=4 && !turnGuide) {
                    string tip=t.Id==1?"카드를 클릭하거나 카드에 적힌 키를 눌러.":
                        t.Id==2?"아래 초상화에 친구별로 지난 턴의 결과가 남아.":
                        t.Id==3?"궁금한 사건은 F2 확률표에서 찾아봐.":
                        "순서는 매 턴 바뀌어. 맨 왼쪽부터 한 명씩 행동해.";
                    ui.Box(423,147,752,47,Ink,9,.92f);
                    ui.Words(tip,440,147,718,45,21,Milk);
                }
            }
            else if(expedition) {
                if(!CastIntro(beat,wind) && !BandBanner(beat) && !CarryBanner(beat) && !ScratchBanner(beat) && !TuneBanner(beat) && !KickBanner(beat) && !DodgeBanner(beat) && !CharmBanner(beat) && !DrinkBanner(beat) && !RescueBanner(beat) && !BonusBanner(beat) && !MixBanner(beat) && !HabitBanner(beat) && !RoadBanner(beat,wind) && (!Street || t.Kind==Surprise.Clause || !StreetBanner(beat))) NightCallout(beat,wind);
                string condition=StatLine(Trip.On(-1));
                if(condition!="" && t.Step!=TurnStep.Showing) {
                    ui.Box(1203,91,372,38,Ink,9,.94f);
                    ui.Words(condition,1219,90,340,38,19,Aqua);
                }
            } else {
                QuickCallout(beat,wind);
                BingoContact(Present);
            }
            ui.NextGroup();
            if(!reviewing && HasWork) ShowWork(beat);
            if(!reviewing && HasStunts) BoardingNotice();
            if(t.Picking) TicketTray(t);
            TurnRail(t,beat,readout);
            if(t.Step==TurnStep.Spinning || t.Step==TurnStep.Showing) RevealStub(t);
            ui.NextGroup();
            ui.Box(0,797,1600,103,Ink);
            ui.Box(0,797,1600,4,Milk);
            NightBar(13,812,338,42,false,beat);
            ui.Words("합동기",26,855,82,38,19,Aqua,Left);
            for(int i=0;i<s.Capacity;i++) {
                float step=232f/s.Capacity;
                ui.Box(104+i*step,866,step-5,16,i<beat.Charge?Sun:Indigo,4);
            }
            hoveredHand=-1;
            revealHands=expedition && t.Picking && PreviewHandOpen && ShiftFree && HoldHands();
            for(int i=0;i<s.Count;i++) TurnFriend(beat,readout,i);
            if(expedition && t.Picking) HandPopup(beat,revealHands);
        }

        void QuickCallout(HitBeat beat,float wind)
        {
            if(beat.Caption) { HitHeadline(beat); return; }
            if(beat.Hit!=null && !beat.Landed || !game.Spotlight || wind<2 || game.Cause==Technique.Overtime) return;
            ui.Badge(445,90,710,56,Ink,10);
            string line=game.Partner>=0?Pair(game.Actor,game.Partner)+"    합동기!":
                NameOf(game.Actor)+"   "+(game.Double?"두 배!":Technique.Name(game.Cause));
            ui.Words(line,465,91,670,50,23,Sun);
        }

        bool PreviousTurn(TurnState t,TurnReadout readout)
        {
            if(t.Number>1 && showHands && !turnGuide) return PeekTurn(t,readout);
            if(!turnGuide && coaching && t.Id==1 && !Signing && !Scheduled) {
                ui.Box(411,88,778,46,Ink,10,.95f);
                ui.Words("모두 고르면 왼쪽부터 차례로 행동해",420,88,760,45,22,Aqua);
            }
            return false;
        }

        void OrderLine(float x,float y,float width,TurnReadout readout,bool trace)
        {
            var t=game.Turn;
            float step=width/t.Order.Length;
            ui.Box(x-7,y-3,width+14,49,Ink,10,.96f);
            for(int i=0;i<t.Order.Length;i++) {
                int who=t.Order[i];
                bool live=i==readout.Position,done=i<readout.Position;
                float left=x+i*step;
                int accent=who<0?Coral:Colors[game.Players[who].Hero];
                ui.Box(left+1,y+1,step-2,40,live?Sun:done?Ink:Indigo,9);
                if(done) {
                    ui.Line(new Vector2(left+12,y+20),new Vector2(left+20,y+28),4,Slate);
                    ui.Line(new Vector2(left+20,y+28),new Vector2(left+32,y+12),4,Slate);
                } else {
                    ui.Box(left+8,y+5,28,31,live?Ink:accent,5);
                    ui.Words((i+1).ToString(),left+7,y+3,29,32,19,live?Sun:White,border:live?0:1);
                }
                string name=who<0?(Street?"적 무리":"상대"):(t.StandIn==who+1?"대역  ":"")+NameOf(who);
                if(who>=0 && name.Length*18>step-48) name=(t.StandIn==who+1?"대역 ":"")+smallName[who];
                if(live && trace) name=(who>=0?smallName[who]:name)+" 차례";
                ui.Words(name,left+37,y+1,step-48,38,21,live?Ink:done?Slate:who==me?Sun:White);
#if FESTIVAL_PROBE
                if(live && trace) chainOwner=ui.LastDropText;
#endif
            }
        }

        string TurnKey(int index)
        {
            if(index==0) return keys[FightKeys.Attack]==KeyCode.Mouse0?keys.Key(FightKeys.ExtraAttack):keys.Key(FightKeys.Attack);
            return keys.Key(FightKeys.Attack+index);
        }
        void TicketTray(TurnState t)
        {
            int mine=t.Picks[me];
            bool wait=mine!=0 || Mailing(t), reviewing=PinnedReview;
            bool arrows=!reviewing && !wait && Browsing(t);
            ui.Box(0,590,1600,142,Ink,0,.96f);
            ui.Box(0,590,1600,4,reviewing?Indigo:Sun);
            ui.Box(0,594,318,138,Indigo,18);
            ui.Words("준비  "+t.Ready+" / "+game.Count+"명",30,598,253,33,21,Aqua,Left);
            ui.Words(wait?mine!=0?"선택 완료":"보내는 중…":reviewing?"다음 동작 선택":arrows?"Enter로 확정":"한 장 골라!",30,628,264,45,30,White,Left);
            if(network) {
                float left=(TurnTable.OnlineSeconds*Frame.Rate-t.Waited)/(float)(TurnTable.OnlineSeconds*Frame.Rate);
                ui.Box(32,678,241,7,Ink,2);
                ui.Box(32,678,241*left,7,t.Seconds<=3?Coral:Aqua,2);
                ui.Words(t.Seconds+"초 뒤 빈자리 자동 선택",27,686,267,41,20,Milk);
            } else ui.Words(reviewing && automatic?"자동 선택 잠시 멈춤":sample!=null?"선택하면 시연 시작":wait?"모두 고르면 시작":FreeArrows && !reviewing?"← → 미리보기  ·  무제한":"시간 제한 없음",30,678,265,42,19,Slate,Left);

            int hero=game.Players[me].Hero;
            for(int i=0;i<4;i++) {
                bool chosen=mine==5+i;
                if(reviewing) { ReviewTicket(i,chosen,wait); continue; }
                var rect=TicketBounds(i);
                float x=rect.x,y=605;
                Area(TurnButtons[i],x,rect.y,rect.width,rect.height,!wait);
                bool hot=!wait && raisedTurn==t.Id && raisedCard==i;
                if(chosen || hot) y-=4;
                int fill=chosen?Sun:hot?White:wait?Indigo:Milk,ink=wait && !chosen?Slate:Ink;
                bool pale=wait && !chosen;
                if(hot || chosen) ui.Box(x-4,y-5,306,132,chosen?Mint:Aqua,15);
                ui.Box(x,y,298,121,fill,14);
                ui.Box(x+10,y+6,94,109,pale?Indigo:StubColors[i],10);
                ui.Oval(x+112,y+1,21,21,Ink);
                ui.Oval(x+112,y+120,21,21,Ink);
                for(int j=0;j<7;j++) ui.Box(x+111,y+15+j*14,3,8,ink,0,.46f);
                ui.Crew(hero,StubPoses[i],x+59,y+109,101,false,0,i==1?-14:0,White,pale?.47f:1);
                if(chosen) PunchSeal(x+91,y+94,40,sentTurn==t.Id?(Clock-sentAt)*Frame.Rate:4);
                ui.Box(x+125,y+10,158,32,chosen || pale?Ink:Indigo,6);
                ui.Words((chosen?"확정":TurnKey(i))+"   "+Gestures[i],x+129,y+8,150,34,19,chosen?Sun:White);
                ui.Words(t.Expanded?"“"+Outtake.Boasts[i]+"”":Gestures[i],x+118,y+46,172,59,25,ink);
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
            chainLabel=chainOwner=null;
            chainLength=0;
#endif
            if(limit.Drawing) {
                RulingRail(limit);
                return;
            }
            var trail=new TurnChain(game,beat,readout);
            bool showTrail=trail.Shown && !limit.Pending;
            bool sealedTicket=t.Step==TurnStep.Spinning || ((t.Kind==Surprise.Signal || t.Kind==Surprise.Clause) && t.Step==TurnStep.Showing && feedback!=0 && Present-t.At<29);
            string result=sealedTicket?"추첨 중":GoldTicket.Applies(t)?TurnTable.Number(t.Gilded)+"   "+TurnTable.Name(game,t.Gilded):TurnTable.Number(t.Stub)+"    "+TurnTable.Name(game,t.Stub);
            if(limit.Pending && beat.Landed) {
                ui.Words("승리 50%   패배 50%",137,740,299,49,22,Sun,Left);
            } else if(limit.Warning && t.Picking && t.Gilded==0) {
                ui.Words("고를 땐 전투 시간 정지",137,734,300,29,19,Milk,Left);
                ui.Words("시간 종료 시 승패 반반",137,760,300,30,19,Sun,Left);
            } else if(speedHover && t.Picking) {
                ui.Words("평소 행동만 빠르게",137,740,299,49,21,Aqua,Left);
            } else if(t.Picking) {
                ui.Words(t.Gilded!=0?"금박 유지   ·   "+TurnTable.Name(game,t.Gilded):PinnedReview?"이번 턴 순서    →":sample!=null?"한 턴 시연   ·   저장 안 함":t.Expanded?"큰소리쳐도 확률은 같아":"동작만 달라. 확률은 같아",137,740,299,49,21,Milk,Left);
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
            else ui.Words(result,143,739,301,51,23,accent,Left);
            OrderLine(451,744,887,readout,showTrail);
        }

        bool PlaybackButtons()
        {
            if(network && room!=null && room.Pace>0) {
                Button("turnAuto",automatic?"F3 자동 켬":"F3 자동 끔",1350,740,131,48,automatic?Sun:Milk,19);
                ui.Badge(1490,740,94,48,Indigo,9);
                ui.Words(PaceLabel(room.Pace),1496,739,82,47,21,DisplayRate>1?Aqua:Slate);
                return false;
            }
            if(!SpeedControl) {
                Button("turnAuto",automatic?"F3   자동 켬":"F3   자동 끔",1360,740,212,48,automatic?Sun:Milk,20);
                return false;
            }
            Button("turnAuto",automatic?"F3 자동 켬":"F3 자동 끔",1350,740,131,48,automatic?Sun:Milk,19);
            bool hover=Area("turnPace",1490,740,94,48);
            ui.Badge(1490,hover?737:740,94,48,hover?Sun:soloSpeed==0?Milk:Aqua,9);
            ui.Words(PaceLabel(soloSpeed),1498,hover?736:739,77,47,21,Ink);
            return hover;
        }
    }
}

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

        void TurnBattle(HitBeat beat,float wind)
        {
            var s=game;
            var t=s.Turn;
            var readout=visibleTurn;
            bool expedition=OnNight;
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
                if(t.CutCount>0) {
                    var cut=t.Cuts[0];
                    Button("turnCut","F5    "+(cut.Turn+1==t.Id?"방금  /  ":"")+"블랙박스  "+t.CutCount,24,144,307,47,Aqua,20);
                }
                if(details && turnJournal.Selected>=0) ContactPicture(t);
                else if(details) ContactSheet(t);
                else if((Signing || Scheduled) && !turnGuide) {
                    bool hot=Area(Signing?"turnClauses":"turnSignals",403,147,792,46);
                    ui.Box(403,147,792,46,hot?Sun:Ink,10,.97f);
                    ui.Words(Signing?"첫 턴 약관   /   "+NextClause()+"     Y   약관":"특집 방송   /   "+ShowOdds(RemainingShows)+"     F9   편성표",420,146,760,45,21,hot?Ink:Sun);
                } else if(HasBands && Trip.OnDuty && !turnGuide) {
                    BandHint();
                } else if(HasCarry && !turnGuide && Trip.CanDeliver && t.Number==1) {
                    CarryNotice();
                } else if(t.CutCount>0 && t.Cuts[0].Turn+1==t.Id && t.Cuts[0].Irony && !turnGuide) {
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
                if(!CastIntro(beat,wind) && !BandBanner(beat) && !CarryBanner(beat) && !BonusBanner(beat) && !MixBanner(beat) && !HabitBanner(beat) && !RoadBanner(beat,wind) && (!Street || t.Kind==Surprise.Clause || !StreetBanner(beat))) NightCallout(beat,wind);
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
            if(HasWork) ShowWork(beat);
            if(HasStunts) BoardingNotice();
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
            for(int i=0;i<s.Count;i++) TurnFriend(beat,readout,i);
            if(expedition && t.Picking) HandPopup(beat,ShiftFree && Input.GetKey(KeyCode.LeftShift));
        }

        void QuickCallout(HitBeat beat,float wind)
        {
            if(beat.Caption) { HitHeadline(beat); return; }
            if(beat.Hit!=null && !beat.Landed || !game.Spotlight || wind<2) return;
            ui.Badge(445,90,710,56,Ink,10);
            string line=game.Cause==Technique.Overtime?"끝장 추첨!":
                game.Partner>=0?Pair(game.Actor,game.Partner)+"    합동기!":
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

        void OrderLine(float x,float y,float width,TurnReadout readout)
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
                ui.Box(left+8,y+5,27,31,done?Slate:accent,5);
                ui.Words((i+1).ToString(),left+7,y+3,29,32,18,White,border:1);
                string name=who<0?(Street?"적 무리":"상대"):(t.StandIn==who+1?"대역  ":"")+NameOf(who);
                ui.Words(name,left+37,y+1,step-48,38,20,live?Ink:done?Slate:who==me?Sun:White);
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
            bool wait=mine!=0 || (sentTurn==t.Id && Clock-sentAt<.75f);
            ui.Box(0,590,1600,142,Ink,0,.96f);
            ui.Box(0,590,1600,4,Sun);
            ui.Box(0,594,318,138,Indigo,18);
            ui.Words("준비  "+t.Ready+" / "+game.Count+"명",30,598,253,33,21,Aqua,Left);
            ui.Words(wait?mine!=0?"선택 완료":"보내는 중…":"한 장 골라!",30,628,264,45,30,White,Left);
            if(network) {
                float left=(TurnTable.OnlineSeconds*Frame.Rate-t.Waited)/(float)(TurnTable.OnlineSeconds*Frame.Rate);
                ui.Box(32,678,241,7,Ink,2);
                ui.Box(32,678,241*left,7,t.Seconds<=3?Coral:Aqua,2);
                ui.Words(t.Seconds+"초 뒤 빈자리 자동 선택",27,686,267,41,20,Milk);
            } else ui.Words(sample!=null?"선택하면 시연 시작":wait?"모두 고르면 시작":"시간 제한 없음",30,678,265,42,19,Slate,Left);

            int hero=game.Players[me].Hero;
            for(int i=0;i<4;i++) {
                float x=335+311*i,y=605;
                bool chosen=mine==5+i;
                bool hot=Area(TurnButtons[i],x,y-4,300,131,!wait);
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
            ui.Box(-9,738,129,55,Sun,10);
            ui.Words(t.Number+"턴",11,738,99,52,26,Ink);
            bool sealedTicket=t.Step==TurnStep.Spinning || ((t.Kind==Surprise.Signal || t.Kind==Surprise.Clause) && t.Step==TurnStep.Showing && feedback!=0 && Present-t.At<29);
            string result=sealedTicket?"추첨 중":GoldTicket.Applies(t)?TurnTable.Number(t.Gilded)+"   "+TurnTable.Name(game,t.Gilded):TurnTable.Number(t.Stub)+"    "+TurnTable.Name(game,t.Stub);
            if(PlaybackButtons() && t.Picking) {
                ui.Words("평소 행동만 빠르게",137,740,299,49,21,Aqua,Left);
            } else if(t.Picking) {
                ui.Words(t.Gilded!=0?"금박 유지   ·   "+TurnTable.Name(game,t.Gilded):sample!=null?"한 턴 시연   ·   저장 안 함":t.Expanded?"큰소리쳐도 확률은 같아":"동작만 달라. 확률은 같아",137,740,299,49,21,Milk,Left);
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
            } else ui.Words(result,143,739,301,51,23,accent,Left);
            OrderLine(451,744,887,readout);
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

        void TurnFriend(HitBeat beat,TurnReadout readout,int i)
        {
            var t=game.Turn;
            int hero=game.Players[i].Hero;
            int ally=readout.Team(i),foe=readout.Foe(i),count=readout.Hits(i);
            float step=1230f/game.Count,x=364+step*i;
            bool hot=OnNight && Area("nightSeat"+i,x,805,step-6,91);
            if(hot && t.Picking) hoveredHand=i;
            bool live=readout.Owner==i;
            bool assist=!live && readout.Position>=0 && beat.Caption && beat.Hit.At>=t.At &&
                (beat.Hit.From==i || beat.Hit.Partner==i);
            bool ready=t.Chosen(i);
            int accent=Colors[hero],paper=hot?Milk:live?Indigo:Ink;
            ui.Box(x,806,step-7,89,paper,6);
            ui.Box(x+4,811,7,77,accent,2);
            ui.Oval(x+52,851,66,66,live?Sun:assist?Aqua:accent);
            ui.Portrait(!live || ally>=0,hero,x+18,816,68,false);
            float body=step-113;
            string who=(t.Stub==ClauseTicket.Captain && t.Star==i && t.Step!=TurnStep.Showing?"반장  ":SignalTicket.Is(t.Stub) && t.Star==i && t.Step!=TurnStep.Showing?"마이크  ":t.StandIn==i+1?"대역  ":i==me?"나  ":"")+NameOf(i);
            string tag=assist?(beat.Hit.Partner==i?"합동기":"연쇄"):t.Picking?(ready?"확정":"고르는 중"):
                ((t.TimedOut&(1<<i))!=0?"자동  ":"")+Gestures[t.Picks[i]-5];
            ui.Words(who,x+94,808,body*.54f,37,21,hot?Ink:i==me?Sun:White,Left);
            ui.Words(tag,x+96+body*.54f,809,body*.46f,35,18,hot?Indigo:ready?Aqua:Slate,Right);
            string bodyText=count==0?(t.Picking?"":t.Expanded?"“"+Outtake.Boasts[t.Picks[i]-5]+"”":live?"공개 중":"순서 대기"):
                (foe!=0?"적 "+Plus(foe)+"   ":"")+(ally!=0?"팀 "+Plus(ally):"");
            if(count!=0 && bodyText=="") bodyText="변화 없음";
            if(count>1) bodyText+="  ·  "+count+"타";
            if(t.Picking && count!=0) bodyText=showHands?"직전  "+bodyText:"";
            string effect=OnNight?StatLine(Trip.On(i)):"";
            if(bodyText=="") bodyText=OnNight?t.Picking?PocketLine(Trip.Kits[i]):C.Family[Trip.Kits[i].Main]:
                Roster.Seals[game.Players[i].LastSeal];
            if(OnNight && !t.Picking && readout.Position>=0 && count>0) {
                var card=LastCard(i,beat);
                if(card!=null) {
                    HandPin(card,x,beat,live);
                    if(Trip.Transferred(card)) effect="환승   ·   "+NightTransfer.Names[Trip.Transfer(i).Result];
                    else if(effect=="" || live) effect=C.Label(card.Drawn-1)+(effect==""?"  발동":"   ·   "+effect);
                }
            }
            bool duet=false;
            if(OnNight && Trip.Tandems && !t.Picking && t.Step!=TurnStep.Showing) {
                var a=VisibleAct(Trip.Leg);
                if(a.Seen && a.Key==Trip.Key && a.At>=t.At && (a.Lead==i || a.Mate==i)) {
                    duet=true;
                    effect=(i==a.Lead?PairLabel(a):"짝꿍 "+NameOf(a.Lead))+"  ·  "+NightTandem.Outcomes[a.Result];
                }
            }
            if(OnNight && t.Picking && sample==null && effect=="" && i==me)
                effect=ShiftFree?"왼쪽 Shift   손패":"초상화에 올려 손패 보기";
            ui.Words(bodyText,x+94,842,body,30,19,hot?Ink:ally<0 || foe>0?Coral:Aqua,Left);
            if(effect!="" && (duet || hot || live || t.Picking)) ui.Words(effect,x+94,869,body,24,duet?17:15,hot?Indigo:duet?Sun:Slate,Left);
        }
    }
}

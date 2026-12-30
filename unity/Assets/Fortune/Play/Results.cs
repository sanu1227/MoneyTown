using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        Moment film;
        Frame renderedResult;
        Vector2 drawnPointer;
        bool drawnMouse,drawnCard;
        int drawnFocus;
        float drawnScale;

        // Unity retains the previous Canvas and its button rectangles. A room
        // report replaces the complete Frame, including ready/online changes.
        // Never retain a countdown, playback, notice or menu.
        bool KeepResults()
        {
            if(OnNight || page!=Page.Game || session?.Phase!=Phase.Result || turnGuide || ComicOpen || menu || albumOpen || film!=null ||
                Show!=null || Clock<noticeUntil || Clock<closeUntil || (endingOpen && Clock<endingAt+1.5f)) {
                renderedResult=null;
                return false;
            }
            bool keep=renderedResult==session && options.Count>0 && drawnFocus==focus &&
                drawnMouse==focusMouse && (!focusMouse || previousMouse==drawnPointer) &&
                drawnCard==bingoOpen && drawnScale==ui.Scale;
            renderedResult=session;
            drawnFocus=focus;
            drawnMouse=focusMouse;
            drawnPointer=previousMouse;
            drawnCard=bingoOpen;
            drawnScale=ui.Scale;
            // The ticket can move without rebuilding the scoreboard and all its labels.
            if(keep && prizeTicket) prizeTicket.Prize(PrizeTime);
            return keep;
        }
        Frame review;
        int filmCell=-1,markedHit=-1;
        float filmStart,pausedAt=-1;
        float FilmLength => film.Hits.Count==1?2.3f:film.Hits.Count*1.35f;
        float FilmProgress => Watching?GroupProgress:pausedAt>=0?pausedAt:Mathf.Clamp01((Clock-filmStart)/FilmLength);
        float FilmTick => review.Since+Mathf.Lerp(HitBeat.LiveFinish,Frame.ReplayTicks,FilmProgress);
        int FilmIndex => new HitBeat(review,FilmTick).Index;
        static readonly string[] AwardLines={
            "상대가 아직도 신발 자국을 세고 있대.",
            "환자분, 다음 경기도 예약해 드릴까요?",
            "우리끼리 싸운 점수도 쳐 주는 거지?",
            "줄 서세요. 하나씩 드릴게요.",
            "한 번만 더 찍으면 뭐 주나요?"
        };

        bool PlayingFinish => film!=null && filmCell==Screening.FinishCell;

        void PlayFinish()
        {
            if(page!=Page.Game || OnNight || Invited || bingoOpen || Watching || receiptOpen ||
                endingOpen || turnGuide || ComicOpen || film!=null) return;
            var scene=Moment.Finish(game);
            if(scene!=null) StartFilm(scene,Screening.FinishCell,scene.Hits.Count-1);
        }

        void PlayFilm(int stage)
        {
            if(game==null || game.Phase!=Phase.Result || stage<0 || stage>=game.Moments.Count) return;
            StartFilm(game.Moments[stage]);
        }

        void OpenStamp(int square)
        {
            if(!bingoOpen && filmCell<0) return;
            var scene=Bingo.Replay(game,square,out int hit);
            if(scene==null) return;
            StartFilm(scene,square,hit);
            SeekFilm(hit);
        }

        void StartFilm(Moment scene,int square=-1,int mark=-1)
        {
            // A shared screening covers a private picture temporarily.
            if(!Watching || !PrintingPhoto) DropNews();
            bingoOpen=false;
            filmCell=square;
            markedHit=mark;
            film=scene;
            swapPlay=null;
            review=film.View(page==Page.Shelf?shelf[shelfIndex].Cast():game.Players);
            shelfNoteUntil=0;
            filmStart=Clock;
            pausedAt=-1;
            focus=0;
            lastSwing=lastShot=lastFall=numberAt=-1;
            ClearChoices(options);
        }

        // Resolve by control ID on the next draw. Ready votes, invitations and
        // the number of played rounds can all change the ordering of buttons.
        void ReturnToResult(string control)
        {
            focus=0;
            if(page==Page.Game && game?.Phase==Phase.Result && control!=null) {
                focusMouse=false;
                readingFocus=control;
            }
            ClearChoices(options);
        }

        void CloseFilm()
        {
            int stage=film?.Stage??-1;
            bool finished=PlayingFinish;
            film=null;
            swapPlay=null;
            review=null;
            bingoOpen=filmCell>=0;
            shelfNoteUntil=0;
            focus=page==Page.Shelf?shelfIndex%PerLeaf:0;
            if(bingoOpen)
                for(int i=0;i<filmCell;i++) if(Bingo.Replay(game,i,out _)!=null) focus++;
            filmCell=markedHit=-1;
            if(!bingoOpen && page==Page.Game && stage>=0) ReturnToResult(finished?"lastPlay":"film"+stage);
            else ClearChoices(options);
        }

        void ToggleFilm()
        {
            if(FilmProgress>=1) { StartFilm(film,filmCell,markedHit); return; }
            if(pausedAt<0) pausedAt=FilmProgress;
            else {
                filmStart=Clock-pausedAt*FilmLength;
                pausedAt=-1;
            }
        }

        void SeekFilm(int index)
        {
            index=Mathf.Clamp(index,0,film.Hits.Count-1);
            var h=film.Hits[index];
            pausedAt=HitBeat.Inspect(index,film.Hits.Count);
            numberAt=-1;
            lastShot=h.At*2+1;
            lastFall=-1;
            lastSwing=(h.Root*8+h.Order)*2+1;
        }

        void PrivateControls(HitBeat beat)
        {
            Button("return",page==Page.Shelf?"목록   Esc":filmCell<0?"결과   Esc":"빙고   Esc",335,20,111,55,White,19);
            Button("hold",FilmProgress>=1?"Space  재생":pausedAt<0?"Space  정지":"Space  계속",
                1075,822,177,61,Sun,21);
            Button("repeat","R  처음",1260,822,133,61,Milk,21);
            Button("newspaper","C  신문",1402,822,159,61,Aqua,22);
            ui.Words(CauseAt(beat.Index),34,815,457,40,24,Aqua,TextAnchor.MiddleLeft);
            string guide=film.Hits.Count==1?(PlayingFinish?"마지막 한 방":"한 타짜리 명장면"):"←  →   한 타씩";
            if(page==Page.Shelf) guide+="     /     보관함 "+(shelfIndex+1)+"번";
            else if(filmCell>=0) guide+="     /     1~9   빙고 칸 선택";
            else if(session.Moments.Count>1) guide+="     /     1~"+session.Moments.Count+"   경기 선택";
            ui.Words(guide,34,852,457,37,20,Milk,TextAnchor.MiddleLeft);
        }

        void FilmControls(HitBeat beat)
        {
            if(Watching) SharedControls(beat);
            else PrivateControls(beat);
            // Each block is a time marker and a mouse target, even after playback stops.
            int count=film.Hits.Count;
            float width=StripWidth(count);
            float extra=FirstBonus(film.Hits[0],count);
            float cell=(width-extra)/count;
            float x=802-width*.5f;
            int sources=ChainNotes.Sources(film.Hits,beat.Index);
            for(int i=0;i<count;i++) {
                var hit=film.Hits[i];
                float w=cell+(i==0?extra:0);
                bool hot=!Watching && Area("beat"+i,x,95,w-3,54),current=i==beat.Index;
                bool revealed=i<beat.Index || current && beat.Landed;
                LinkCell(hit,x,w,current,(sources&(1<<i))!=0,hot,i==markedHit,revealed);
                x+=w;
            }
            if(!Watching) {
                ShelfFilmButton();
                FilmInvite();
            }
        }

        void DrawFilm()
        {
            if(ShowingPrint) { DrawNews(); return; }
            // The network updates the result normally. Only drawing uses a separate replay clock.
            float progress=FilmProgress;
            float at=FilmTick;
            screenView=review;
            try { Arena(at); }
            finally { screenView=null; }
            ui.Box(0,807,1600,6,Indigo);
            ui.Box(0,807,1600*progress,6,Sun);
            if(!Watching && (progress>=1 || pausedAt>=0)) {
                ui.Box(21,90,198,46,Ink,9,.95f);
                ui.Words(progress>=1?"재생 끝":"일시 정지",24,89,192,45,22,Sun);
            }
            if(swapPlay!=null) DrawSwap();
        }

        float awardedAt;
        const float IssueSeconds=.86f;
        InkShape prizeTicket;
        float PrizeTime => feedback>1?Mathf.Clamp01((Clock-awardedAt)/IssueSeconds):1;

        static readonly string[] WaitingLines={null,"첫 곡도 안 틀었는데…","오늘도 바다 보며 자야지."};
        static readonly string[] FilmKeys={"","1   명장면 보기","1~2   명장면 보기","1~3   명장면 보기"};

        void UnvisitedStop(int stage)
        {
            float x=64+stage*498;
            ui.Box(x+10,581,453,146,Ink,15,.52f);
            ui.Actor(stage==1?"Rivals":"Plush",stage==1?2:0,x+80,714,123,stage==2,opacity:.92f);
            ui.Words(Roster.Rounds[stage]+" 미진출   ·   "+Roster.Beasts[stage],x+139,585,318,47,22,Slate);
            ui.Balloon(x+150,638,301,74,x+125,660,false,Milk);
            ui.Words(WaitingLines[stage],x+164,640,273,68,25,Ink,lettering:lettering);
        }

        static string EndChoice(Seat vote) =>
            vote==null?null:!vote.Online?"비움":vote.Lobby?"대기실":vote.Ready?"재경기":null;

        void EndBadge(Seat vote,string choice,float x,float y,bool hot)
        {
            int paper=!vote.Online?Slate:vote.Lobby?Aqua:Sun;
            ui.Box(x,y,67,38,hot?Ink:paper,6);
            ui.Words(choice,x+1,y,64,38,19,hot?paper:Ink);
        }

        // The same votes apply to both scoreboards. Offline seats never
        // count towards unanimity or the last person left to choose.
        void ResultVote(bool night)
        {
            int again=0,lobby=0,online=0,last=-1;
            for(int i=0;i<room.Seats.Length;i++) {
                var p=room.Seats[i];
                if(!p.Online) continue;
                online++;
                if(p.Ready) again++;
                else if(room.CanRegroup && p.Lobby) lobby++;
                else last=i;
            }
            var mine=room.Seats[me];
            bool split=lobby>0 && again>0;
            int left=online-again-lobby;
            float y=night?783:775,h=night?71:80;
            bool alone=online<2;
            bool canAgain=!alone || mine.Ready || !room.CanRegroup;
            bool toLobby=alone && !room.CanRegroup && !mine.Ready && room.ReturnSeconds==0;
            // If the last friend leaves, Enter/A must still target an active choice.
            if(!canAgain && focus==pending.Count) focus++;
            string againLabel=toLobby?"대기실로":(mine.Ready?"재경기 취소":"재경기")+"   "+again+"/"+online;
            Button("again",againLabel,night?920:931,y,night?320:327,h,Sun,night?25:27,canAgain);
            if(room.CanRegroup)
                Button("regroup",(mine.Lobby?"대기실 취소":"대기실")+"   "+lobby+"/"+online,
                    night?596:608,y,night?302:301,h,Aqua,night?24:26);
            string hint=room.ReturnSeconds>0?"재접속 대기 중":
                alone?"대기실에서\n친구 초대 가능":
                split?"선택이 다릅니다\n"+(mine.Lobby?"내 선택  ·  대기실":mine.Ready?"내 선택  ·  재경기":"같은 항목을 선택하세요"):
                left==0?lobby>0?"대기실로 이동 중":"재경기 준비 완료":
                left==1?last==me?"선택해 주세요":WaitingName(last)+"\n선택 대기 중":
                again+lobby>0?left+"명 선택 대기 중":
                room.CanRegroup?"모두 같은 항목을\n선택하세요":"모두 준비하면 시작합니다";
            int x=night?304:373;
            ui.Words(hint,x,y,(room.CanRegroup?night?580:597:902)-x,h,22,
                split || room.ReturnSeconds>0?Sun:White,border:night?2:0);
#if FESTIVAL_PROBE
            voteHint=ui.LastDropText;
#endif
        }

        // Utility links share one quiet style. Reserve yellow for the
        // outcome, the featured score and the next game until focus moves.
        bool ResultLink(string id,string key,string label,float x,float y,float w,float h,float from=-1,bool inset=false)
        {
            // The expedition's whole turn tally still opens the incident list.
            float start=from<0?x:from;
            bool hot=Area(id,start,y,x+w-start,h);
            if(hot) ui.Box(x-4,y-4,w+8,h+8,Aqua,10);
            ui.Box(x,y,w,h,hot?Sun:inset?Ink:Indigo,9);
            ui.Box(x+12,y+7,52,h-14,hot?Ink:0x373773,6);
            // Die-cut sides stay visible on keyboard focus as well as mouseover.
            int cut=inset?Indigo:Ink;
            ui.Oval(x+2,y+h*.5f,14,14,cut);
            ui.Oval(x+w-2,y+h*.5f,14,14,cut);
            ui.Words(key,x+12,y,52,h-2,21,hot?Sun:Aqua);
            ui.Words(label,x+65,y,w-77,h-2,22,hot?Ink:White);
#if FESTIVAL_PROBE
            resultTools[resultToolCount++]=ui.LastDropText;
#endif
            return hot;
        }

        // Use the award card for the row being inspected. No extra prompt
        // over the shared replay invitation or the votes below the table.
        void ScoreCard(int winner,string trophy,int hover)
        {
            var s=game;
            int seat=hover>=0?hover:winner;
            int hero=s.Players[seat].Hero;
            var slip=hover>=0?RoundReceipt.Read(s,s.Stage,seat):null;
            bool trouble=slip!=null && (slip.Misfires>0 || slip.Gifts>0);
            bool happy=slip==null?s.Won:!trouble && slip.Rolls>0;
            ui.Box(58,176,481,380,Ink,18);
            ui.Box(58,168,477,378,Colors[hero],18);
            ui.Box(66,176,461,362,Milk,16);
            ui.Oval(309,377,214,34,Ink,0,.22f);
            ui.Crew(hero,happy?2:3,310,388,209);
            if(slip==null && s.Won) prizeTicket=ui.Prize(PrizeTime);
            // The crew sprite and its ticket must never cover the name tag.
            ui.NextGroup();
            ui.Badge(75,182,166,46,Ink);
            string badge=slip!=null?Roster.Rounds[s.Stage]+" 기록":
                ShortResult && s.Prize>=0?Roster.Awards[s.Prize]:"하이라이트";
            ui.Words(badge,79,181,157,44,20,Sun);
#if FESTIVAL_PROBE
            scoreRound=ui.LastDropText;
#endif
            ui.Words(NameOf(seat),98,385,394,54,31,Ink);
#if FESTIVAL_PROBE
            scorePerson=ui.LastDropText;
#endif
            if(ShortResult) {
                string stat=s.Prize<0?"기록 없음":Roster.Stats[s.Prize]+"   "+s.Players[seat].Stat(s.Prize);
                ui.Words(stat,93,442,403,72,30,Indigo);
                return;
            }
            if(slip==null) {
                ui.Words(trophy,93,438,403,43,24,Indigo);
                string quote=s.Prize<0?"가만히 있었는데요?":AwardLines[s.Prize];
                ui.Words("“"+quote+"”",80,480,428,43,23,Ink);
                return;
            }
            ui.Words("“"+SlipLine(slip,seat,s.Stage)+"”",76,432,436,44,27,trouble?PrintRed:PrintGreen);
#if FESTIVAL_PROBE
            scoreHint=ui.LastDropText;
#endif
            for(int x=87;x<502;x+=27) ui.Box(x,478,16,3,Indigo,0,.48f);
            ui.Oval(66,480,20,20,Ink);
            ui.Oval(527,480,20,20,Ink);
            ui.Words((focusMouse?"클릭":"Enter")+"   ·   전투 기록 보기",83,484,422,48,23,Indigo);
#if FESTIVAL_PROBE
            scoreGo=ui.LastDropText;
#endif
        }

        // A film preserves the most interesting chain in an arena. The
        // deciding blow can be somewhere else, even on a teammate.
        string DefeatReason()
        {
            var h=game.Latest;
            if(game.Won || game.Turn==null || h==null || h.Delta>=0 || h.To<0) return null;
            if(h.Cause==Technique.Overtime)
                return BlackTicket.Ends(game.Turn.Stub)?"즉시 탈락":"무작위 판정";
            if(!h.Blunder) return null;
            if(h.Partner>=0) return "합동기 오발";
            if(h.Cause==Technique.Pouch) return "랜덤 캡슐 폭발";
            if(Technique.IsSeal(h.Cause)) return Technique.Name(h.Cause)+" 발동";
            // The hit line already names the player who hit themselves.
            return h.From==h.To?null:"아군 오발";
        }

        bool DescribeFinish(out string title,out string line,out string rare)
        {
            var s=game;
            var h=s.Latest;
            bool known=s.Turn!=null && h!=null && h.Delta<0 && (h.To<0)==s.Won;
            title=s.Won?"우승":DefeatReason()??Roster.Rounds[s.Stage]+" 탈락";
            line=rare=null;
            if(known) {
                int stub=s.Turn.Stub;
                bool instant=BlackTicket.Ends(stub);
                if(BlackTicket.Is(stub) || GoldTicket.Is(stub) || stub>=1 && stub<=TurnTable.Rare)
                    rare=TurnTable.Name(s,stub);
                if(h.Cause==Technique.Overtime) {
                    // An instant ticket also resolves via overtime. No player
                    // or rival chose its target, so don't attribute a shot.
                    line=(instant?"특수 효과로":"시간 종료로")+(s.Won?" 상대 체력 0":" 팀 체력 0");
                } else {
                    string from=h.Partner>=0?Pair(h.From,h.Partner):NameOf(h.From);
                    string to=NameOf(h.To);
                    // Older relays accept names longer than the current six
                    // characters. Keep all three identities on a single line.
                    if(network && from.Length+to.Length>(h.Partner>=0?21:18)) {
                        from=Roster.Actor(h.From,s);
                        if(h.Partner>=0) from+=" + "+Roster.Actor(h.Partner,s);
                        to=Roster.Actor(h.To,s);
                    }
                    // The very last hit can be a solo attack turned back
                    // on its owner. Show the shared meter it emptied once.
                    if(h.From==h.To && h.Partner<0) {
                        int after=h.To<0?s.Enemy:s.Team;
                        int before=after-(h.To<0?h.Delta:HitBeat.TeamDelta(s,h));
                        line=from+" 자폭  ·  "+(h.To<0?"적":"팀")+" 체력 "+before+" → "+after;
                    } else line=from+"  →  "+to+"   "+Roster.Change(h);
                    // A lethal bite ends the match before the healing beat.
                    if(h.Cause==Technique.Bite) line+="  ·  사탕 회복 없음";
                }
            }
            return known;
        }

        string RoundBadge()
        {
            if(DefeatReason()!=null) return Roster.Rounds[game.Stage]+" 탈락";
            if(game.Turn==null) return "일반전";
            return "일반전   ·   "+Shift.Names[game.Turn.Level];
        }

        void QuickFinish()
        {
            var s=game;
            var h=s.Latest;
            bool known=DescribeFinish(out string title,out string line,out string rare);
            ui.Words(title,327,known?15:23,rare!=null?270:508,known?55:86,known?(rare!=null?36:39):49,White,TextAnchor.MiddleLeft,2);
#if FESTIVAL_PROBE
            resultTitle=ui.LastDropText;
            resultStrike=resultStub=null;
#endif
            if(line==null) return;
            int tint=s.Won?Aqua:Coral;
            bool hot=!Invited && Area("lastPlay",324,59,514,49);
            if(hot) ui.Box(324,62,514,48,Indigo,9);
            ui.Box(327,65,115,43,hot?Sun:tint,8);
            if(!Invited) {
                ui.Box(334,70,28,33,Ink,5);
                ui.Words("0",334,68,28,36,21,hot?Sun:tint);
            }
            string label=hot?"재생":h.Cause==Technique.Overtime?"판정":"결정타";
            ui.Words(label,Invited?327:362,65,Invited?115:76,42,21,Ink);
            ui.Words(line,453,65,385,45,25,hot?Sun:Milk,TextAnchor.MiddleLeft);
#if FESTIVAL_PROBE
            resultStrike=ui.LastDropText;
#endif
            if(rare==null) return;
            ui.Box(594,23,238,44,0x3c2f54,9);
            ui.Words(rare,600,21,226,48,22,Sun);
#if FESTIVAL_PROBE
            resultStub=ui.LastDropText;
#endif
        }

        void RoundResults(Moment focused)
        {
            if(Invited) return;
            string label="";
            if(focused!=null) {
                label=Roster.Rounds[focused.Stage]+"   ·   "+Roster.Rules[focused.Rule];
            } else {
                for(int i=0;i<=game.Stage;i++) {
                    if(i!=0) label+="   ·   ";
                    label+=Roster.Rounds[i]+(i<game.Stage || game.Won?" 승":" 패");
                }
            }
            ui.Words(label,443,104,398,50,22,focused!=null?Aqua:Sun);
#if FESTIVAL_PROBE
            resultRoundSummary=ui.LastDropText;
#endif
        }

        void Results()
        {
#if FESTIVAL_PROBE
            resultToolCount=0;
            scoreHint=null;
#endif
            var s=game;
            string trophy=s.Award(out int winner);
            if(ShortResult) { ResultTicket(winner,trophy); return; }
            bool regroup=network && room.CanRegroup;
            ui.Art(Venue,-1,0,0,1600,900);
            ui.Box(0,0,1600,900,Ink,0,.83f);
            ui.Box(0,0,1600,8,s.Won?Sun:Chili);
            ui.Badge(62,36,245,66,s.Won?Sun:Chili);
            ui.Words(RoundBadge(),67,35,231,63,28,s.Won?Ink:White);
            if(!Invited) {
                ui.Words(s.Won?"남은 팀 체력   "+s.Team:"남은 적 체력   "+s.Enemy,
                    72,110,361,47,24,Milk,TextAnchor.MiddleLeft);
                if(s.Turn==null) ui.Words("추첨 "+s.BasicCount+"번     /     최고 "+s.Best+"연쇄     /     남은 체력 "+s.Team,
                    851,103,459,52,24,Aqua,TextAnchor.MiddleRight);
            }
            if(s.Turn==null) ui.Art("Broadcast",0,1361,5,183,155);

            ui.Box(562,168,979,380,Ink,16,.97f);
            const int first=914,stride=119,column=111;
            bool receipts=RoundReceipt.Available(s);
            if(!receipts) ui.Words("플레이어",608,186,210,47,22,Slate,TextAnchor.MiddleLeft);
            for(int j=0;j<5;j++) {
                int col=j<4?PeakOrder[j]:4;
                ui.Words(col==4?Roster.Stats[col]:ScoreLabel(col),first+j*stride,186,column,47,22,
                    s.Prize==col?Sun:col==4?Slate:j<2?Aqua:Coral);
            }
            ui.Box(595,242,905,2,Indigo);

            if(network) ResultVote(false);
            else Button("again","다시 플레이",923,775,335,80,Sun,31);
            Button("exit",network?ExitLabel:"메인 메뉴",1276,775,243,80,Indigo,27);
            if(s.Turn!=null) Button("viewResult","/   간단히",1360,28,173,62,Indigo,24);
            Button("album",AlbumTitle,network?70:360,775,294,80,fresh!=0?Aqua:Indigo,25);
            if(!network) {
                Button("redraft","캐릭터 변경",70,775,269,80,Indigo,25);
                ui.Words(FilmKeys[s.Moments.Count],684,777,224,74,22,Slate,TextAnchor.MiddleLeft);
            }
            if(HasCard) {
                int lines=new BingoView(s.Bingo).Total;
                ResultLink("bingo","B",BingoTitle(lines),1102,28,229,62);
            }
            // Register this hit area after the rematch button.
            QuickFinish();
            Moment focused=null;
            for(int i=0;i<s.Moments.Count;i++) if(FilmCard(s.Moments[i],i)) focused=s.Moments[i];
            RoundResults(focused);
            for(int i=s.Stage+1;i<3;i++) UnvisitedStop(i);
            // Register the table after the next-game and replay controls.
            // Its highlight and the entire clickable row share one rectangle.
            int hover=receipts && ResultLink("readSlip","L","내 기록",591,181,292,52)?me:-1;
            float row=278f/s.Count;
            for(int i=0;i<s.Count;i++) {
                var p=s.Players[i];
                float y=250+i*row+(row-58)*.5f;
                bool hot=receipts && Area("slipWho"+(i+1),582,y,935,58);
                if(hot) hover=i;
                if(hot || i==winner) ui.Box(582,y,935,58,hot?Sun:Indigo,10);
                FriendPortrait(p.Hero,593,y+56,61,51,s.Won);
                var vote=regroup?room.Seats[i]:null;
                string choice=EndChoice(vote);
                ui.Words((me==i?"나 · ":"")+NameOf(i),665,y,choice==null?224:158,56,23,
                    hot?Ink:me==i?Sun:White,TextAnchor.MiddleLeft);
#if FESTIVAL_PROBE
                scoreNames[i]=ui.LastDropText;
#endif
                if(choice!=null) EndBadge(vote,choice,828,y+10,hot);
                for(int j=0;j<5;j++) {
                    int col=j<4?PeakOrder[j]:4;
                    int value=p.Stat(col),color=hot?Ink:value==0?Slate:Milk;
                    float x=first+j*stride;
                    if(s.Prize==col && i==winner) {
                        ui.Box(x+7,y+6,column-14,46,hot?Ink:Sun,10);
                        color=hot?Sun:Ink;
                    }
                    ui.Words(value.ToString(),x,y,column,55,25,color);
#if FESTIVAL_PROBE
                    scores[i,j]=ui.LastDropText;
#endif
                }
                if(receipts) ui.Words("›",1480,y-3,36,60,33,hot?Ink:Aqua);
            }
            ResultLink("ending","E","뒷이야기",850,28,239,62);
            // Keep rematch first in keyboard order, just as in classic rooms.
            if(s.Turn!=null && !Invited) {
                var t=s.Turn;
                bool recorded=t.CutCount>0;
                ui.Words("총 "+t.Draws+"턴",302,110,157,47,23,Aqua,TextAnchor.MiddleLeft);
                ResultLink("turnGuide","F2","사건 도감",850,99,recorded?239:481,57);
                if(recorded) ResultLink("turnCut","F5","주요 장면",1102,99,229,57);
            }
            ScoreCard(winner,trophy,hover);
            if(Invited) Invitation(false);
            else if(Show!=null && Show.Started) ui.Words(Show.Count+"명이 함께 보는 중",434,737,732,35,20,Milk,TextAnchor.MiddleCenter,2);
            else if(CanOffer) ui.Words(room.CanShareFinish?"결정타나 명장면을 열고 G로 초대":"명장면을 연 뒤 G로 친구 초대",434,737,732,35,20,White,TextAnchor.MiddleCenter,2);
        }

        bool FilmCard(Moment clip,int index)
        {
            float x=64+index*498;
            bool hot=Area("film"+index,x,579,478,151);
            float y=hot?573:579;
            var hit=clip.Headline;
            int shade=hit.From<0?Sun:Colors[game.Players[hit.From].Hero];
            ui.Box(x+3,y+7,478,152,Ink,15);
            ui.Box(x,y,478,152,hot?Aqua:0x484887,15);
            ui.Box(x+4,y+4,470,144,hot?Indigo:Ink,13);
            ui.Box(x+5,y+4,128,144,shade,13);
            if(hit.From<0) {
                string name=clip.Stage==2?"Plush":"Rivals";
                ui.Actor(name,clip.Stage==2?1:clip.Stage*2+1,x+69,y+133,124);
            } else ui.Crew(game.Players[hit.From].Hero,2,x+69,y+135,122);
            ui.Box(x+11,y+8,38,37,Ink,4);
            ui.Words((index+1).ToString(),x+12,y+6,36,38,22,Sun);
            string tag=clip.Hits.Count>1?clip.Hits.Count+"연쇄":hit.Double?"더블":hit.Partner>=0?"합동기":hit.Cause==Technique.Overtime?"판정":"한 방";
            ui.Words(Roster.Rounds[clip.Stage]+" 명장면   ·   "+tag,x+147,y+5,297,38,22,hot?Sun:Slate,TextAnchor.MiddleLeft);
            string subject=hit.From<0?Roster.Beasts[clip.Stage]:NameOf(hit.From);
            string target=hit.To<0?Roster.Beasts[clip.Stage]:NameOf(hit.To);
            string caption=Roster.Describe(hit,subject,target,hit.Partner<0?null:NameOf(hit.Partner),VerdictOf(hit)).Replace("! ","!\n").Replace("  ›  ","\n");
            ui.Words(caption,x+147,y+38,282,64,22,White,TextAnchor.MiddleLeft);
            bool won=clip.Stage<game.Stage || game.Won;
            ui.Words(won?"승리":"패배",x+147,y+103,283,38,22,won?Aqua:Coral,TextAnchor.MiddleLeft);
#if FESTIVAL_PROBE
            resultRound[clip.Stage]=ui.LastDropText;
#endif
            ui.Words("›",x+423,y+36,44,62,44,hot?Aqua:Slate);
            return hot;
        }
    }
}

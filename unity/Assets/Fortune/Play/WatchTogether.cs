using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        int watchingId,hiddenInvite,shownInvite,returnSquare,returnMark,returnFocus;
        bool returnCard;
        float returnTime,screenTime,nextOffer;
        Moment returnFilm;
        Screening Show => network && page==Page.Game && session?.Phase==Phase.Result?room?.Show:null;
        bool Watching => watchingId!=0;
        bool CanOffer {
            get {
                if(!network || room==null || page!=Page.Game || session?.Phase!=Phase.Result || Show!=null) return false;
                if(PlayingFinish && !room.CanShareFinish) return false;
                for(int i=0;i<room.Seats.Length;i++) if(i!=me && room.Seats[i].Online) return true;
                return false;
            }
        }
        bool Invited => Show!=null && !Watching && !Show.Started && hiddenInvite!=Show.Id;
        float GroupProgress => !Show.Started?0:Mathf.Clamp01((screenTime-Show.Start)/Show.Duration);

        void ClearScreening()
        {
            watchingId=shownInvite=hiddenInvite=0;
            returnFilm=null;
            screenTime=nextOffer=0;
        }

        void UpdateScreening()
        {
            var show=Show;
            if(Watching && (show==null || show.Id!=watchingId || !show.Contains(me)))
                RestoreView();
            if(show==null) { shownInvite=0; return; }
            if(!Watching && show.Contains(me) && show.Id!=hiddenInvite) {
                var scene=Screening.Resolve(session,show.Pick,out int cell,out int mark);
                if(scene==null || menu || albumOpen) {
                    hiddenInvite=show.Id;
                    _=link.Command("exitFilm",0,room.Run,show.Id);
                    return;
                }
                // Invited friends may have a paused film or an open card. Keep the
                // exact private cursor so accepting doesn't lose that place.
                returnFilm=film;
                returnTime=film==null?0:FilmProgress;
                returnSquare=filmCell;
                returnMark=markedHit;
                returnCard=bingoOpen;
                returnFocus=focus;
                screenTime=show.Age;
                if(show.Owner==me) nextOffer=Clock+(Screening.OfferGap-show.Age)/(float)Frame.Rate;
                watchingId=show.Id;
                StartFilm(scene,cell,mark);
            }
            if(Watching) {
                // Interpolate until the next relay packet, without letting two
                // nearby reports play the same impact sound twice.
                float elapsed=Mathf.Clamp((Clock-displayAt)*Frame.Rate,0,ReportWindow);
                screenTime=Mathf.Max(screenTime,show.Age+elapsed);
            }
        }

        void RestoreView()
        {
            watchingId=0;
            film=null;
            review=null;
            bingoOpen=returnCard;
            filmCell=markedHit=-1;
            if(returnFilm!=null) {
                StartFilm(returnFilm,returnSquare,returnMark);
                pausedAt=returnTime;
                var hit=film.Hits[FilmIndex];
                lastShot=hit.At*2+1;
                lastSwing=(hit.Root*8+hit.Order)*2+1;
            }
            returnFilm=null;
            focus=returnFocus;
            ClearChoices(options);
        }

        void OfferFilm()
        {
            if(!CanOffer || film==null || Watching || menu || albumOpen || Clock<nextOffer) return;
            int mark=filmCell==-1 || PlayingFinish && pausedAt>=0?FilmIndex:markedHit;
            int pick=Screening.Select(film.Stage,filmCell,mark);
            if(pick>0) _=link.Command("inviteFilm",pick,room.Run);
        }

        void AcceptFilm()
        {
            // A click belongs only to an invitation seen on the preceding frame.
            if(!Invited || shownInvite!=Show.Id || menu || albumOpen) return;
            _=link.Command("joinFilm",0,room.Run,Show.Id);
        }

        void DeclineFilm()
        {
            if(Invited && shownInvite==Show.Id) hiddenInvite=Show.Id;
        }

        void LeaveFilm()
        {
            if(!Watching) return;
            hiddenInvite=watchingId;
            _=link.Command("exitFilm",0,room.Run,watchingId);
            RestoreView();
        }

        void CheerFilm(int cue)
        {
            if(Watching && Show.Started && cue>=1 && cue<=Roster.Cheers.Length)
                _=link.Command("cheerFilm",cue,room.Run,watchingId);
        }

        string InviteCaption()
        {
            int beat;
            string label;
            if(Screening.IsFinish(Show.Pick)) {
                beat=(Show.Pick-1)%4;
                label=Roster.Rounds[session.Stage]+
                    (session.Latest.Cause==Technique.Overtime?" 최종 판정":" 결정타");
            } else {
                var scene=Screening.Resolve(session,Show.Pick,out int square,out beat);
                label=square>=0?Bingo.Names[session.Bingo[square].Kind]:Roster.Rounds[scene.Stage]+" 명장면";
            }
            return room.Seats[Show.Owner].Name+"의 초대   /   "+label+"   "+(beat+1)+"타";
        }

        int InviteSeconds()
        {
            int end=Show.Start<0?Screening.Wait:Show.Start;
            return Mathf.Max(1,Mathf.CeilToInt((end-Show.Age)/(float)Frame.Rate));
        }

        // The invitation uses the caption line, leaving the final cards and
        // rematch controls available to friends who don't want to join.
        void Invitation(bool board,bool comic=false)
        {
            shownInvite=Show.Id;
            // Keep the ticket and the smallest character visible at the lower left.
            float y=comic?811:board?782:105;
            float x=comic?268:59, join=comic?600:740;
            ui.Box(x,y,join+419-x,57,Ink,10,.98f);
            ui.Words(InviteCaption(),x+24,y,join-x-29,55,25,Sun,TextAnchor.MiddleLeft);
            Button("joinShow","G   같이 보기   "+InviteSeconds()+"초",join,y,269,53,Aqua,22);
            Button("hideShow","닫기",join+277,y,139,53,Milk,21);
        }

        void FilmInvite()
        {
            if(Invited) {
                shownInvite=Show.Id;
                string from=room.Seats[Show.Owner].Name;
                Button("joinShow","G   "+from+"의 초대    "+InviteSeconds()+"초",1149,98,305,51,Aqua,20);
                Button("hideShow","닫기",1462,98,112,51,White,19);
            } else if(CanOffer) {
                int left=Mathf.CeilToInt(nextOffer-Clock);
                Button("offerShow",left>0?left+"초 뒤 다시 초대":"G    이 장면에 친구 초대",1193,98,326,51,Aqua,21,left<=0);
            }
        }

        void Audience()
        {
            var s=Show;
            for(int i=0;i<session.Count;i++) {
                if(!s.Contains(i)) continue;
                var seat=room.Seats[i];
                float x=(i<2?22:1150)+(i%2)*212;
                int cue=s.Cheers[i];
                int color=Colors[seat.Hero];
                ui.Badge(x,96,206,50,cue==0?Ink:Milk,9);
                ui.Box(x+8,103,7,34,color,2);
                ui.Words((i==me?"나  ":"")+seat.Name+(cue==0?"":"  "+Roster.Cheers[cue-1]),
                    x+22,97,171,45,21,cue==0?(i==me?Sun:White):Ink);
            }
        }

        void SharedControls(HitBeat beat)
        {
            var s=Show;
            Button("exitShow","나가기  Esc",329,20,120,55,White,18);
            Audience();
            ui.Words("같이 보기   ·   "+s.Count+"명",34,813,442,41,25,Aqua,TextAnchor.MiddleLeft);
            ui.Words(s.Started?CauseAt(beat.Index):"다 보고 나면 다시 준비해 줘!",
                34,850,442,37,20,Milk,TextAnchor.MiddleLeft);
            for(int i=0;i<Roster.Cheers.Length;i++) {
                float x=1073+i*126;
                bool ready=s.Started && (s.Cheers[me]==0 || s.Age-s.Sent[me]>=Screening.CheerGap);
                Button("clap"+i,(i+1)+" "+Roster.Cheers[i],x,822,121,61,i%2==0?Sun:Milk,20,ready);
            }
            if(s.Started) {
                if(GroupProgress>=1) {
                    ui.Badge(644,165,312,52,Sun);
                    ui.Words("곧 이전 화면으로",650,164,300,50,24,Ink);
                }
                return;
            }
            // A short count-in is shown only to viewers who opted in.
            ui.Box(0,148,1600,658,Ink,0,.41f);
            ui.Badge(451,308,698,256,Ink,26);
            ui.Badge(484,274,632,67,Sun,17);
            ui.Words(InviteCaption(),505,272,584,66,27,Ink);
            int seconds=InviteSeconds();
            ui.Words(s.Start<0?"친구 기다리는 중":seconds+"초 뒤 시작",478,352,638,86,51,White);
            ui.Words(s.Start<0?seconds+"초 안에 친구가 들어오면 함께 봐.":s.Count+"명이 같은 장면을 봐.  1~4로 반응해 봐!",
                483,436,630,56,27,Aqua);
            ui.Words("Esc   나가기",494,491,612,55,21,Milk);
        }
    }
}

using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        bool studyOdds,allFirstStamps;
        string StartLabel => !FirstPreview && !studyOdds?"Space   바로 시작":"Space   전투 시작";
        string TimerLabel => studyOdds?"R   타이머 시작":"R   타이머 정지";

        float PreviewProgress(Reading votes)
        {
            int duration=game.DrawTicks+(votes.Used?Reading.Extra:0);
            int left=game.DrawTicks-game.Age+votes.Remaining;
            return Mathf.Clamp01(1-left/(float)duration);
        }
        bool CanRead => page==Page.Game && !menu && game?.Phase==Phase.Draw;
        Reading Readers => network && room!=null?room.Readers:default;

        // The first solo preview waits on the ordinary draw. No extra scene
        // or save flag: choosing a gesture advances the existing coach.
        bool FirstPreview => !network && !studyOdds && game?.Turn!=null && game.Night==null &&
            game.Phase==Phase.Draw && game.Stage==0 && turnTip==0 && TeachingTurn;

        void ReadLonger()
        {
            if(!CanRead) return;
            if(network) {
                if(!Readers.Used) _=link.Command(Reading.Extend,game.RoundKey,room.Run);
                return;
            }
            if(FirstPreview) {
                if(detailsOpen) return;
                allFirstStamps=!allFirstStamps;
            } else {
                studyOdds=!studyOdds;
                if(!studyOdds) return;
            }
            // Finish only the entrance animation. Even on the first rendered
            // frame, all four cards must be fully visible while studying them.
            while(game.Age<Reading.Settled) local.Tick();
            carry=0;
        }

        void AcknowledgeOdds()
        {
            if(!CanRead || !network) return;
            _=link.Command(Readers.Ready(me)?Reading.Undo:Reading.Done,game.RoundKey,room.Run);
        }

        void ReadingMarker(int seat,float x,float y,float w)
        {
            if(!network || game.Age<Reading.Settled) return;
            var votes=Readers;
            bool away=!room.Seats[seat].Online;
            bool ready=votes.Ready(seat);
            bool extra=votes.Reader==seat+1 && votes.Remaining>0;
            string text=away?"자리 비움":ready?"준비 완료":extra?"시간 연장":"확인 중";
            int color=away?Slate:ready?Aqua:extra?Sun:Milk;
            ui.Box(x+25,y+199,w-50,43,Ink,8,.96f);
            if(ready) CheckMark(x+w*.5f-69,y+220,26,Aqua);
            ui.Words(text,x+28+(ready?14:0),y+198,w-56,43,22,color);
        }

        string ReadingGuide(Reading votes)
        {
            int waiting=game.Count-votes.Count;
            if(waiting==0) return "모두 준비 완료!";
            if(!votes.Ready(me)) return waiting==1?"준비하면 바로 시작합니다.":"모두 준비하면 시작합니다.";
            if(waiting>1) return "동료 "+waiting+"명 기다리는 중";
            for(int i=0;i<game.Count;i++) if(!votes.Ready(i))
                return WaitingName(i)+(room.Seats[i].Online?" 확인 중":" 자리 비움");
            return "모두 준비 완료!";
        }

        string ReadingAction(Reading votes) =>
            "Space  "+(votes.Ready(me)?"준비 취소":"준비 완료")+"  "+votes.Count+"/"+game.Count;

        void ReadingClock(int seconds,float x)
        {
            ui.Words("자동 시작",x-65,805,130,34,20,Slate);
            ui.Words(seconds+"초",x-65,836,130,48,31,White);
        }

        const string SealReminder="도장 효과는 조건을 만족하면 자동으로 발동합니다.";

        void ReadingBar()
        {
            var votes=Readers;
            int left=game.DrawTicks-game.Age+votes.Remaining;
            ui.Box(0,794,1600,106,Ink,0,.96f);
            if(FirstPreview) {
                ui.Box(0,794,1600,6,Sun);
                ui.Words("팀 체력   "+game.Team+" / "+game.MaxTeam,52,808,264,76,28,Aqua,TextAnchor.MiddleLeft);
                if(detailsOpen) {
                    ui.Words("중복 도장은 한 번 더 뽑습니다.",314,804,638,42,24,Milk);
                    ui.Words(SealReminder,314,845,638,45,25,Aqua);
#if FESTIVAL_PROBE
                    sameSealText=ui.LastDropText;
#endif
                } else {
                    ui.Words(allFirstStamps?"도장은 조건을 만족하면 자동으로 발동합니다.":"대상과 효과는 무작위로 정해집니다.",
                        314,811,638,72,29,Milk);
                }
                Button("skip","Space   전투 시작",1241,814,306,69,Sun,26);
                if(!detailsOpen) Button("readMore",allFirstStamps?"R   내 도장":"R   모두 보기",963,815,253,67,Indigo,24);
                return;
            }
            ui.Box(0,794,1600*PreviewProgress(votes),7,studyOdds?Sun:Aqua);
            ui.Words("팀 체력  "+game.Team+" / "+game.MaxTeam,50,808,221,40,26,Aqua,TextAnchor.MiddleLeft);
            ui.Words(chargeText.Show("합동기",game.Charge,game.Capacity,"  "),50,849,221,37,22,Sun,TextAnchor.MiddleLeft);
            bool cardTip=bingoHint!=null && (studyOdds || detailsOpen);
            // The opponent card already explains the boss. Do not repeat
            // that rule or the adjacent start button when the timer stops.
            string guide=game.Stage==0?"모든 팀원이 체력을 공유합니다.":game.Stage==1?
                "합동기 게이지는 기본 행동으로 한 칸, 오발로 두 칸 찹니다.":null;
            if(studyOdds && detailsOpen && !network && game.Stage==0 && game.Turn!=null && game.Count==4)
                guide=SealReminder;
            if(network && (votes.Count>0 || votes.Used)) guide=ReadingGuide(votes);
            if(guide!=null) ui.Words(guide,268,cardTip?804:814,645,cardTip?43:68,24,Milk);
            if(cardTip) ui.Words(bingoHint,268,guide==null?814:845,645,guide==null?68:45,21,Aqua);
            int seconds=(left+Frame.Rate-1)/Frame.Rate;
            if(network) ReadingClock(seconds,979);
            else if(!studyOdds) ui.Words("자동 시작",920,813,119,68,22,Aqua);
            // Keep start first for keyboard navigation and the default Enter action.
            if(network) {
                bool ready=votes.Ready(me);
                Button("readReady",ReadingAction(votes),
                    1260,818,288,62,ready?Milk:Sun,23);
                Button("readMore",votes.Used?"8초 추가됨":"R   8초 더",1047,818,190,62,Indigo,23,!votes.Used);
            } else {
                Button("skip",StartLabel,1260,818,288,62,Sun,24);
                Button("readMore",TimerLabel,1047,818,190,62,Indigo,23);
            }
        }
    }
}

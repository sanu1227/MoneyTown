using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        bool studyOdds,allFirstStamps;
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
            string text=away?"자리 비움":ready?"다 봤어!":extra?"더 보는 중":"읽는 중";
            int color=away?Slate:ready?Aqua:extra?Sun:Milk;
            ui.Box(x+25,y+199,w-50,43,Ink,8,.96f);
            if(ready) CheckMark(x+w*.5f-69,y+220,26,Aqua);
            ui.Words(text,x+28+(ready?14:0),y+198,w-56,43,22,color);
        }

        string ReadingGuide(Reading votes)
        {
            int waiting=game.Count-votes.Count;
            if(waiting==0) return "모두 준비 완료!";
            if(!votes.Ready(me)) return waiting==1?"‘다 봤어’를 누르면 바로 출발해.":"다 읽으면 ‘다 봤어’를 눌러 줘.";
            if(waiting>1) return "동료 "+waiting+"명 기다리는 중";
            for(int i=0;i<game.Count;i++) if(!votes.Ready(i))
                return WaitingName(i)+(room.Seats[i].Online?" 확인 중":" 자리 비움");
            return "모두 준비 완료!";
        }

        string ReadingAction(Reading votes) =>
            "Space  "+(votes.Ready(me)?"준비 취소":"다 봤어")+"  "+votes.Count+"/"+game.Count;

        void ReadingClock(int seconds,float x)
        {
            ui.Words("자동 시작",x-65,805,130,34,20,Slate);
            ui.Words(seconds+"초",x-65,836,130,48,31,White);
        }

        // Once the first of six seals is fixed, each of the other three
        // solo seats must match both its first draw and its one retry.
        const string FourSeals="네 명 모두 같은 도장    1 / 46,656";

        void ReadingBar()
        {
            var votes=Readers;
            int duration=game.DrawTicks+(votes.Used?Reading.Extra:0);
            int left=game.DrawTicks-game.Age+votes.Remaining;
            float pct=Mathf.Clamp01(1-left/(float)duration);
            ui.Box(0,794,1600,106,Ink,0,.96f);
            if(FirstPreview) {
                ui.Box(0,794,1600,6,Sun);
                ui.Words("팀 체력   "+game.Team+" / "+game.MaxTeam,52,806,264,48,28,Aqua,TextAnchor.MiddleLeft);
                ui.Words("네 명이 같이 써",54,849,258,38,22,Milk,TextAnchor.MiddleLeft);
                if(detailsOpen) {
                    ui.Words("첫 도장이 겹치면 한 번 더 뽑아.",314,804,638,42,24,Milk);
                    ui.Words(FourSeals,314,845,638,45,25,Aqua);
#if FESTIVAL_PROBE
                    sameSealText=ui.LastDropText;
#endif
                } else {
                    ui.Words(allFirstStamps?"조건이 맞으면 도장이 저절로 터져.":"어떤 동작을 골라도 확률은 같아.",
                        314,811,638,72,29,Milk);
                }
                Button("skip","Space   전투 시작",1241,814,306,69,Sun,26);
                if(!detailsOpen) Button("readMore",allFirstStamps?"R   내 도장":"R   모두 보기",963,815,253,67,Indigo,24);
                return;
            }
            ui.Box(0,794,1600*pct,7,studyOdds?Sun:Aqua);
            ui.Words("팀 체력  "+game.Team+" / "+game.MaxTeam,50,808,221,40,26,Aqua,TextAnchor.MiddleLeft);
            ui.Words(chargeText.Show("합동기",game.Charge,game.Capacity,"  "),50,849,221,37,22,Sun,TextAnchor.MiddleLeft);
            bool cardTip=bingoHint!=null && (studyOdds || detailsOpen);
            string guide=game.Stage==0?"체력은 우리 팀 모두가 나눠 써.":game.Stage==1?
                "기본 행동은 한 칸, 오발은 두 칸. 가득 차면 합동기!":"솜대장이 뺏은 체력은 사탕으로 반대편에 가.";
            if(game.Stage==0 && game.Turn!=null) guide="어떤 표를 골라도 확률은 같아. 팀 체력은 하나야.";
            if(studyOdds) guide=detailsOpen && !network && game.Stage==0 && game.Turn!=null && game.Count==4?
                "중복은 한 번 더 추첨    ·    "+FourSeals:"다 읽었으면 Space로 시작해.";
            if(network && (votes.Count>0 || votes.Used)) guide=ReadingGuide(votes);
            ui.Words(guide,268,cardTip?804:814,657,cardTip?43:68,24,Milk);
            if(cardTip) ui.Words(bingoHint,268,845,657,45,21,Aqua);
            int seconds=(left+Frame.Rate-1)/Frame.Rate;
            if(network) ReadingClock(seconds,979);
            else ui.Words(studyOdds?"멈춤":seconds+"초",931,813,96,68,28,studyOdds?Sun:White);
            // Keep start first for keyboard navigation and the default Enter action.
            if(network) {
                bool ready=votes.Ready(me);
                Button("readReady",ReadingAction(votes),
                    1260,818,288,62,ready?Milk:Sun,23);
                Button("readMore",votes.Used?"8초 추가됨":"R   8초 더",1047,818,190,62,Indigo,23,!votes.Used);
            } else {
                Button("skip","Space   바로 시작",1260,818,288,62,Sun,24);
                Button("readMore",studyOdds?"R   재개":"R   멈춰 보기",1047,818,190,62,Indigo,23);
            }
        }
    }
}

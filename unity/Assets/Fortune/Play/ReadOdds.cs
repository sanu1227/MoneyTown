using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        bool studyOdds;
        bool CanRead => page==Page.Game && !menu && game?.Phase==Phase.Draw;
        Reading Readers => network && room!=null?room.Readers:default;

        void ReadLonger()
        {
            if(!CanRead) return;
            if(network) {
                if(!Readers.Used) _=link.Command(Reading.Extend,game.RoundKey,room.Run);
                return;
            }
            studyOdds=!studyOdds;
            if(!studyOdds) return;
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
            bool extra=votes.Reader==seat+1;
            string text=away?"자리 비움":ready?"다 봤어!":extra?"8초 더 볼게":"읽는 중";
            int color=away?Slate:ready?Aqua:extra?Sun:Milk;
            ui.Box(x+25,y+199,w-50,43,Ink,8,.96f);
            if(ready) CheckMark(x+w*.5f-69,y+220,26,Aqua);
            ui.Words(text,x+28+(ready?14:0),y+198,w-56,43,22,color);
        }

        void ReadingBar()
        {
            var votes=Readers;
            int duration=game.DrawTicks+(votes.Used?Reading.Extra:0);
            int left=game.DrawTicks-game.Age+votes.Remaining;
            float pct=Mathf.Clamp01(1-left/(float)duration);
            ui.Box(0,794,1600,106,Ink,0,.96f);
            ui.Box(0,794,1600*pct,7,studyOdds?Sun:Aqua);
            ui.Words("팀 체력  "+game.Team+" / "+game.MaxTeam,50,808,221,40,26,Aqua,TextAnchor.MiddleLeft);
            ui.Words(chargeText.Show("합동기",game.Charge,game.Capacity,"  "),50,849,221,37,22,Sun,TextAnchor.MiddleLeft);
            bool cardTip=bingoHint!=null && (studyOdds || detailsOpen);
            string guide=game.Stage==0?"체력은 우리 팀 모두가 나눠 써.":game.Stage==1?
                "기본 행동은 한 칸, 오발은 두 칸. 가득 차면 합동기!":"솜대장이 뺏은 체력은 사탕으로 반대편에 가.";
            if(game.Stage==0 && game.Turn!=null) guide="어떤 표를 골라도 확률은 같아. 팀 체력은 하나야.";
            if(studyOdds) guide="다 읽었으면 Space로 시작해.";
            if(network && (votes.Count>0 || votes.Used)) guide="모두 준비되면 바로 시작해. 시간이 다 돼도 출발!";
            ui.Words(guide,268,cardTip?804:814,657,cardTip?43:68,24,Milk);
            if(cardTip) ui.Words(bingoHint,268,845,657,45,21,Aqua);
            int seconds=(left+Frame.Rate-1)/Frame.Rate;
            ui.Words(studyOdds?"멈춤":seconds+"초",931,813,96,68,28,studyOdds?Sun:White);
            // Keep start first for keyboard navigation and the default Enter action.
            if(network) {
                bool ready=votes.Ready(me);
                Button("readReady","Space  "+(ready?"취소":"다 봤어")+"  "+votes.Count+"/"+game.Count,
                    1260,818,288,62,ready?Milk:Sun,23);
                Button("readMore",votes.Used?"8초 추가됨":"R   8초 더",1047,818,190,62,Indigo,23,!votes.Used);
            } else {
                Button("skip","Space   바로 시작",1260,818,288,62,Sun,24);
                Button("readMore",studyOdds?"R   재개":"R   멈춰 보기",1047,818,190,62,Indigo,23);
            }
        }
    }
}

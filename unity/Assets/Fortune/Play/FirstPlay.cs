using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    // The coach reads the same visible events as a spectator. In particular a
    // local key in the input buffer is not evidence that a gesture happened.
    public sealed partial class FestivalGame
    {
        const int Steps=8,EnabledFlag=1<<Steps,Finished=EnabledFlag-1;
        readonly string[] LessonKeys={"","","","","","","","추첨"};
        static readonly string[] LessonTips={
            "한 키를 눌러 달려 봐","공격을 시도해 봐","옆으로 훌쩍 피해 봐","파고들기를 해 봐",
            "힘껏 내려찍어 봐","친구에게 한마디!","길게 눌러 기록 확인","내 차례를 지켜봐"
        };
        static readonly string[] LessonHelp={
            "움직일 방향은 그때그때 뽑아.","동작은 바로, 적중은 추첨!","피하는 동작도 결과는 운이야.","내 차례에 이 동작이 나가.",
            "어디에 맞을지는 운에 맡겨.","웃음 · 사과 · 칭찬 · 억울","전투 기록과 빙고를 확인하세요.","가만히 있어도 추첨은 계속돼."
        };
        static readonly string[] LessonDone={
            "달리기 성공","공격 동작 성공","회피 동작 성공","파고들기 성공",
            "내려찍기 성공","말풍선을 보냈어","기록 확인 완료","내 추첨 결과"
        };
        bool coaching;
        int learned,lastLesson=-1;
        float lessonUntil,tabSince=-1;
        string receipt;
        string LessonKey => ProfileKey("hands");
        string GuideLabel => coaching?"T   조작 안내 끄기":"T   조작 안내 켜기";

        const int TurnTipCount=3;
        int turnTip,shownTipTurn=-1,manualTipTurn=-1,firstPickTurn=-1;
        float coachNoticeUntil;
        string PickPrompt => Clock<coachNoticeUntil?(coaching?"조작 안내 켬":"조작 안내 끔"):"동작 하나 선택";
        bool TeachingTurn => coaching && sample==null && !automatic && !PinnedReview;

        bool receiptTip,oddsTip,logTip;

        bool CanPoint(TurnState t) => t.Picking && TeachingTurn && !t.Chosen(me) && !Mailing(t) &&
            !menu && !ReadingNight && !turnGuide && !ComicOpen && !ShowingHistory;

        // Labels describe the net result of the whole seat, including
        // interceptions, duets and refunded hits. They do not assign blame.
        int tipAlly,tipEnemy;
        string previousTotal;
        TurnBalance previousReason;
        string ResultTip(int team,int foe)
        {
            // A late room update can fill the journal without changing either total.
            bool flat=team==0 && foe==0;
            var reason=flat?TurnBalance.Read(turnJournal,game,me,visibleTurn.Hits(me)):default;
            if(previousTotal!=null && team==tipAlly && foe==tipEnemy &&
                previousReason.Label==reason.Label && previousReason.First==reason.First) return previousTotal;
            tipAlly=team;
            tipEnemy=foe;
            previousReason=reason;
            if(flat) return previousTotal="내 차례   "+reason.Label+
                (reason.Paired?" "+reason.Lead+" "+reason.Tail+" = 0":"");
            // Match the enemy-first order in the highlighted portrait.
            if(team!=0 && foe!=0) return previousTotal="내 차례   적 "+Plus(foe)+" · 팀 "+Plus(team);
            return previousTotal="내 차례 합계   "+(team!=0?"팀 "+Plus(team):"적 "+Plus(foe));
        }

        string TurnTip(TurnState t)
        {
            if(!CanPoint(t)) return "이번 턴 순서    →";
            shownTipTurn=t.Id;
            // The first hint belongs to the four cards. Leave this strip
            // for the people in the queue and the shared ready count.
            if(turnTip==0) return network?ReadyCount(t):"왼쪽부터 차례로 행동해";
            if(turnTip==1) {
                // The portrait is deliberately showing a hand or a trait.
                // Point at the available shortcut without revealing totals.
                if(!showHands) {
                    logTip=true;
                    return OnNight?nightLogHint:quickLogHint;
                }
                if(t.Number<=1 || visibleTurn.Hits(me)<=0) return "왼쪽부터 차례로 행동해";
                if(revealHands) {
                    logTip=true;
                    return "Shift 놓으면 지난 턴";
                }
                receiptTip=true;
                return ResultTip(visibleTurn.Team(me),visibleTurn.Foe(me));
            }
            oddsTip=true;
            return "F2   전투 정보";
        }

        void CreditTurnTip(TurnState t)
        {
            // A mailed pick can time out. Count it only after the same choice
            // has been accepted. Bots, auto-play and demos never earn credit.
            if(manualTipTurn!=t.Id || !t.Chosen(me)) return;
            manualTipTurn=-1;
            if(!coaching || (t.TimedOut&(1<<me))!=0 || t.Picks[me]!=postedCard+5) return;
            if(turnTip==0) firstPickTurn=t.Id;
            if(++turnTip==TurnTipCount) ToggleCoach();
        }

        void ReadCoach()
        {
            // Returning visitors can watch the new story without resetting their coach.
            bool returning=readStory || PlayerPrefs.GetInt(ParkStoryKey,0)==1 || PlayerPrefs.GetInt(LegacyStoryKey,0)>0;
            int saved=PlayerPrefs.GetInt(LessonKey,returning?0:EnabledFlag);
            if((uint)saved>EnabledFlag+Finished) saved=0;
            learned=saved&Finished;
            coaching=learned!=Finished && (saved&EnabledFlag)!=0;
#if FESTIVAL_PROBE
            if(kind=="clip") coaching=false;
#endif
            turnTip=0;
            shownTipTurn=manualTipTurn=firstPickTurn=-1;
            lastLesson=-1;
            lessonUntil=tabSince=-1;
        }

        void RememberCoach()
        {
#if FESTIVAL_PROBE
            if(kind!="solo") return;
#endif
            PlayerPrefs.SetInt(LessonKey,learned|(coaching?EnabledFlag:0));
        }

        void ToggleCoach()
        {
            coaching=!coaching;
            if(coaching && learned==Finished) learned=0;
            turnTip=0;
            shownTipTurn=manualTipTurn=firstPickTurn=-1;
            lastLesson=-1;
            lessonUntil=tabSince=-1;
            RememberCoach();
        }

        void Learn(int step)
        {
            if(!coaching || (uint)step>=Steps || (learned&(1<<step))!=0) return;
            learned|=1<<step;
            lastLesson=step;
            lessonUntil=Clock+(learned==Finished?2.8f:step==7?1.8f:1.05f);
            RememberCoach();
            if(learned==Finished) Tone(3);
        }

        void LearnByPlaying(HitBeat beat)
        {
            if(!coaching || !InFight || menu || beat.Recap) {
                tabSince=-1;
                return;
            }
            if(learned==Finished) {
                if(Clock>=lessonUntil) ToggleCoach();
                return;
            }
            var p=game.Players[me];
            if(p.Inputs>0 && p.MoveAt>=0 && game.Now-p.MoveAt<=7 && p.Verb>0)
                Learn(p.Verb<=4?0:p.Verb-4);
            if(p.Cheer>0) Learn(5);
            if(ShowingHistory) {
                if(tabSince<0) tabSince=Clock;
                if(Clock-tabSince>=.32f) Learn(6);
            } else tabSince=-1;

            var h=beat.Hit;
            if((learned&(1<<7))==0 && beat.Landed && h!=null &&
                (h.From==me || h.Partner==me) && Technique.IsBasic(h.Cause)) {
                receipt=NameOf(h.To)+"  "+Roster.Change(h);
                Learn(7);
            }
        }

        // Fit in the existing left part of the footer. Nothing covers targets,
        // partner outcomes, the shared health bar or the board.
        void LessonStrip()
        {
            int step=-1;
            for(int i=0;i<Steps;i++) {
                if((learned&(1<<i))==0) { step=i; break; }
            }
            bool complete=learned==Finished;
            bool confirm=lastLesson>=0 && Clock<lessonUntil;
            if(confirm) step=lastLesson;
            bool success=confirm || complete;
            string key=complete?"완료":LessonKeys[step];
            string title=complete?"이제 손 풀렸지?":confirm?LessonDone[step]:
                step==6 && keys.ToggleHistory?"한 번 눌러 기록을 봐":LessonTips[step];
            string help=confirm && step==7?receipt:complete?"T 키로 다시 볼 수 있어.":LessonHelp[step];
            float keyWidth=key.Length>6?145:100;
            ui.Badge(25,824,keyWidth,51,success?Aqua:Sun,9);
            ui.Words(key,28,822,keyWidth-8,52,23,Ink);
            ui.Words(title,37+keyWidth,814,366-keyWidth,38,24,success?Aqua:White,TextAnchor.MiddleLeft);
            ui.Words(help,37+keyWidth,849,426-keyWidth,35,20,Milk,TextAnchor.MiddleLeft);
            ui.Words("T 닫기",398,817,72,34,19,Sun,TextAnchor.MiddleRight);
            ui.Box(25,877,keyWidth*Mathf.Clamp01((Clock-lastInput)/.35f),3,Aqua,1);
            for(int i=0;i<Steps;i++)
                ui.Box(25+i*56,886,51,6,(learned&(1<<i))!=0?Aqua:i==step?Sun:Indigo,2);
        }
    }
}

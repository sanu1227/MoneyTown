using UnityEngine;
using Q=Sillyeok.ClauseTicket;
using static Sillyeok.Board;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        bool ClauseHit(Impact h)
        {
            if(!HasClauses || !Q.Is(game.Turn.Stub) || h==null || h.Order!=0 || h.Cause==Technique.Overtime)
                return false;
            var t=game.Turn;
            return t.Step==TurnStep.Acting && h.At>=t.At || t.Step==TurnStep.Landing && h.At==t.At;
        }

        // Only the issuer may be visible during the wind-up. The recipient
        // becomes known when the room resolves protection and redirection.
        void RaiseStamp(float wind)
        {
            if(feedback==0 || !HasClauses || Replay || game.Streak!=0 || game.Turn.Step!=TurnStep.Acting ||
                !Q.Is(game.Turn.Stub) || wind>10 || wind<=0 || game.Cause==Technique.Overtime) return;
            int i=game.Turn.Stub-Q.First;
            var a=WindingUp(game.Actor).Chest;
            float up=Smooth((10-wind)/7);
            Vector2 p=new Vector2(a.x+(a.x>800?-81:81),Mathf.Max(237,a.y-24-87*up));
            float size=(game.Actor<0?114:81)*(.49f+.51f*up);
            RubberStamp(ui,p,size,ClauseHues[i]);
        }

        void FlyStamp(HitBeat beat,Vector2 from,Vector2 to)
        {
            float t=beat.FlightProgress,side=from.x>800?-1:1;
            bool copy=game.Turn.Stub==Q.Copy && beat.Hit.From>=0;
            int i=game.Turn.Stub-Q.First;
            var start=new Vector2(from.x+side*81,Mathf.Max(237,from.y-111));
            var end=to+new Vector2(0,-44);
            bool self=beat.Hit.From==beat.Hit.To;
            int leaves=feedback==1?0:copy?5:2;
            for(int j=leaves;j>=0;j--) {
                float k=Mathf.Clamp01(t-j*.094f);
                var p=Vector2.Lerp(start,end,k)+new Vector2(self?side*63:0,-(self?64:96))*Hop(k);
                float a=beat.Landed?1-Smooth(beat.Age/1.2f):1;
                if(j>0) {
                    if(k<=0) continue;
                    ui.Prop(copy?ParkProp.GoldenTicket:ClauseArt[i],p,45+j*2,43+j*2,31*j+177*k,.72f*a);
                } else RubberStamp(ui,p,(beat.Heavy?122:94)*(1+.19f*Hop(k)),ClauseHues[i],a);
            }
        }

        void StampBurst(HitBeat beat,Vector2 point)
        {
            if(feedback==0 || !ClauseHit(beat.Hit) || beat.Age<0 || beat.Age>14) return;
            var t=game.Turn;
            int i=t.Stub-Q.First,hue=ClauseHues[i];
            float age=beat.Age/14,flash=Smooth(age*4),fade=1-Smooth((age-.38f)/.62f);
            float force=beat.Heavy?1:.72f;
            int count=feedback==1?4:10;
            for(int j=0;j<count;j++) {
                float angle=j*2*Mathf.PI/count-.55f;
                var dir=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
                var paper=point+dir*(force*(58+94*flash+73*age))+Vector2.up*68*age*age;
                float r=force*((j%3==1?47:28)+8*flash);
                if(j%2==1 && feedback==2) {
                    ui.Prop(ClauseArt[i],paper,r,r,j*52+age*198,fade);
                } else {
                    ui.Line(paper-dir*12,paper+dir*26,10,Ink,fade);
                    ui.Line(paper-dir*10,paper+dir*24,6,j%3==0?Milk:hue,fade);
                }
            }
            if(feedback==1) return;
            string mark=t.Stub==Q.Copy?"사본":t.Stub==Q.Doctor?"진료":t.Stub==Q.Captain?"반장":
                t.Stub==Q.ClockOut?"퇴근":t.Stub==Q.Refund?"환급":"증거";
            if(t.Stub==Q.Report && beat.Hit.From>=0 && (beat.Hit.To<0 || beat.Hit.Delta>=0)) mark="무효";
            if(t.Stub==Q.Report && beat.Hit.From<0) mark=t.Proof!=0?"채택":"기각";
            // Offset the printed seal from the life total over the victim.
            float offset=beat.Hit.To<0 && !Street?191:115;
            var at=new Vector2(point.x+(point.x>800?-offset:offset),Mathf.Clamp(point.y+39,223,644));
            float size=force*(98+(1-flash)*54);
            ui.Oval(at.x,at.y,size,size,Milk,0,fade);
            Seal(ui,at,size,mark,-16,fade);
        }
        static string ClauseBoast(Outtake c)
        {
            switch(c.Stub) {
                case Q.ClockOut: return c.Speak<0?"퇴근 찍어 줄게.":"제 거 찍어 줘요.";
                case Q.Captain: return c.From==c.To?"내가 반장이다!":"반장님, 받아요!";
                case Q.Refund: return c.Speak<0?"환급 완료!":"얼마 들어왔지?";
                case Q.Doctor: return c.Speak<0?"진료 끝!":"조퇴할게요.";
                case Q.Copy: return "한 부만 더!";
                default: return c.Speak<0?"증거 있습니까?":c.From<0?"전 잘 때렸어요.":c.To<0?"적중했어!":"맞았어요!";
            }
        }
        static string ClauseReply(Outtake c)
        {
            if(c.Delta==0) return c.Waste?"한도 초과래.":"도장 안 찍혔어.";
            switch(c.Stub) {
                case Q.ClockOut: return c.To<0?"손님이 퇴근했어.":"내 이마에 왜!";
                case Q.Captain: return c.From==c.To?"셀프 결재네.":"반장 수당은요?";
                case Q.Refund: return c.To<0?"손님이 냈어!":"취소해 주세요.";
                case Q.Doctor: return c.To<0?"환자가 이쪽인데.":"이제 일하라고?";
                case Q.Copy: return c.To<0?"원본도 드려요?":"종이 뽑아! 빨리!";
                default: return c.To<0?"고발 성공!":"증거 인멸 완료.";
            }
        }
    }
}

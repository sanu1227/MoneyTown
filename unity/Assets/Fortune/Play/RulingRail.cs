using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        void TurnNumber(TurnState t,TurnLimit limit)
        {
            if(!limit.Warning) {
                ui.Box(-9,738,129,55,Sun,10);
                ui.Words(t.Number+"턴",11,738,99,52,26,Ink);
                return;
            }
            int color=limit.Seconds<=3?Coral:Sun;
            ui.Box(-9,738,129,54,color,10);
            ui.Words(t.Number+"턴",8,735,99,29,21,Ink);
            ui.Box(4,763,102,26,Ink,5);
            ui.Words(limit.Notice,7,761,97,29,18,color);
#if FESTIVAL_PROBE
            sampledWarning=ui.LastDropText;
#endif
        }

        // The order strip belongs to the employees until the last blow
        // connects. During the verdict neither an employee nor a boss acts.
        void RulingRail(TurnLimit limit)
        {
            bool coin=limit.Toss;
            int verdict=coin?Sun:limit.Award?Aqua:Coral;
            string name=coin?"끝장 추첨":TurnTable.Name(game,limit.Ticket);
            ui.Box(137,741,285,45,verdict,8);
            ui.Words(name,152,739,255,48,25,Ink);
#if FESTIVAL_PROBE
            sampledVerdict=ui.LastDropText;
#endif
            if(!coin) {
                ui.Box(448,741,886,45,Indigo,9);
                ui.Words(TurnTable.Number(limit.Ticket)+"   검은 표",461,739,309,48,22,Milk);
                ui.Box(777,748,3,30,verdict);
                ui.Words(limit.Award?"이번 경기 즉시 승리":"이번 경기 즉시 패배",820,737,474,52,26,verdict);
#if FESTIVAL_PROBE
                sampledCertain=ui.LastDropText;
#endif
                return;
            }
            ui.Box(448,742,408,43,Aqua,9);
            ui.Box(927,742,407,43,Coral,9);
            for(int i=0;i<2;i++) {
                int x=i==0?459:938;
                ui.Words(i==0?"승리   50%":"패배   50%",x,738,382,50,25,Ink);
#if FESTIVAL_PROBE
                sampledHalf[i]=ui.LastDropText;
#endif
            }
            // A symmetric edge-on spin never uses the hidden target.
            float wind=game.TargetAt-game.PhaseTicks-Mathf.Clamp01(Present-game.Now);
            float angle=feedback==2?wind*.46f:feedback==1?wind*.11f:0;
            float w=8+40*Mathf.Abs(Mathf.Cos(angle));
            const float cx=891,cy=763;
            ui.Oval(cx+2,cy+3,w,49,0xb86318);
            ui.Oval(cx,cy,w,49,Sun);
            ui.Oval(cx,cy,w*.76f,39,0xcf6b1c,2.5f);
            if(w>24) {
                float sx=w*.23f;
                var a=new Vector2(cx-sx,cy-4); var b=new Vector2(cx+sx,cy-4);
                var c=new Vector2(cx-sx,cy+4); var d=new Vector2(cx+sx,cy+4);
                ui.Line(a,b,4,Ink); ui.Line(c,d,4,Ink);
            }
        }
    }
}

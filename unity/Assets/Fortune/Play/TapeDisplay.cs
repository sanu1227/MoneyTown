using UnityEngine;
using static Sillyeok.Board;
using C=Sillyeok.NightCatalog;
using T=Sillyeok.NightTape;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        bool HasTape => OnNight && Trip.Taped;
        static int TapeResult(Impact h) => T.Outcome(T.Read(h.Tape));
        static int TapeChange(Impact h) => T.Change(h.Tape,h.Raw,h.Original);
        bool Cancelled(Impact h) => TurnBalance.TapeOff(h) || TurnBalance.RibbonOff(game?.Night,h);
        static int TapeColor(int result) => result==T.Backwards?Coral:result==T.Jackpot?Sun:Aqua;
        static string TapeNumbers(Impact h)
        {
            int add=TapeChange(h);
            return "기본 "+Plus(h.Raw)+"   개조 "+Plus(add);
        }

        void TapeHeadline(HitBeat beat)
        {
            var h=beat.Hit;
            int recipe=T.Id(h.Tape),result=TapeResult(h),color=TapeColor(result);
            if(SimpleFight) { bonusChance="테이프 "+T.Rate(recipe,result); return; }
            int adjusted=h.Raw+TapeChange(h);
            string label=adjusted==0?"= 0":(adjusted<0)!=(h.Raw<0)?
                adjusted<0?"피해로!":"회복으로!":T.Low(T.Read(h.Tape))?"비상!":h.Delta!=adjusted?"적용 전":"";
            float angle=feedback>0?Mathf.Max(0,1-beat.Age/4)*25:0;
            ui.Box(487,148,626,46,Ink,10);
            ui.Box(496,152,200,36,color,7);
            ui.TapeIcon(result,503,170,58,1,-angle);
            ui.Words(T.Results[result]+"  "+T.Rate(recipe,result),534,151,155,37,20,Ink);
            ui.Words(TapeNumbers(h),706,148,260,43,22,White);
            ui.Words(label==""?"= "+Plus(adjusted):label,971,148,122,43,23,color);
        }

        // Rows always use the real 16-face table. Reversed is relative to the
        // attachment, not to the target or the final health change.
        int TapePanel(NightKit k,int slot)
        {
            int mark=T.Entry(k,Trip.Leg);
            bool used=mark!=0;
            if(slot!=3 && slot!=2) slot=used?T.Slot(mark):2;
            int recipe=T.Recipe(k,slot),part=recipe%4;
            bool here=used && T.Slot(mark)==slot;
            int result=here?T.Outcome(mark):0;
            ui.TapeIcon(result,1034,626,59);
            ui.Words(T.Names[recipe],1070,602,272,46,27,Ink,Left);
            ui.Box(1334,607,175,37,used?Indigo:DeepSea,6);
            ui.Words(here?"이번 구간 사용":used?"다음 구간 대기":"테이프 대기",1342,606,159,38,18,White);
            ui.Words(T.Actions[recipe/4]+"   /   "+C.SlotName[slot]+"  "+T.Parts[part],1013,647,495,37,21,DeepSea,Left);
            int rows=T.Weight(recipe,T.Jackpot)>0?3:2;
            float cell=495f/rows;
            for(int i=0;i<rows;i++) {
                float x=1012+cell*i;
                bool landed=here && i==result;
                ui.Box(x,690,cell-7,71,Ink,5);
                ui.Box(x+4,694,cell-15,63,landed?TapeColor(i):Indigo,4);
                ui.Words(T.Results[i],x+5,692,cell-17,31,18,landed?Ink:TapeColor(i));
                ui.Words(T.Rate(recipe,i),x+6,721,cell-19,36,23,landed?Ink:White);
            }
            ui.Words(T.Powers[part],1015,763,489,34,19,Ink,Left);
            ui.Words(used?"다음 구간에서 다시 감아. 변형이 생기면 졸업!":"구역마다 보통 표에서 처음 쓴 스킬에 한 번",1015,797,489,34,19,Berry,Left);
            return slot;
        }
    }
}

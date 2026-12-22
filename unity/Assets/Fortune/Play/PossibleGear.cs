using System;
using UnityEngine;
using C=Sillyeok.NightCatalog;
using H=Sillyeok.NightHabit;
using static Sillyeok.Board;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        // A hypothetical award at the next stop, not the real bag. Copy
        // only visible parts and the public family weights. In particular
        // the current battle's "already used" flags must not carry over.
        readonly NightKit possibleKit=new NightKit();
        int pinnedGear=-1;

        void PreviewLink(NightKit k,int slot,int item,out string kind,out string title,out string effect)
        {
            var next=possibleKit;
            Array.Copy(k.Items,next.Items,C.Slots);
            next.Support=k.Support;
            next.Items[slot]=item;
            int family=item/C.PerFamily;
            kind=C.SlotName[slot]+"   ·   "+C.Family[family]+" 계열   ·   무작위 지급";
            if(slot==3) {
                int code=next.CardCode(slot,Trip.Recipes);
                bool swap=Trip.Transfers && NightTransfer.Paired(next);
                if(code!=item) {
                    bool menu=NightRecipe.Is(code);
                    kind=C.Label(next.Items[menu?2:1])+" + "+C.Label(item);
                    title=(menu?"비밀 메뉴":"변형 스킬")+"   ›   "+C.Label(code)+(swap?"  +  환승":"");
                    effect="매 경기 첫 발동   "+C.Info(code);
                } else {
                    title=swap?"두 스킬의 계열이 달라   /   환승":"스킬 한 장 추가";
                    effect=swap?"세 장 중 무기가 마지막에 나오고 전투가 이어지면, 추가 효과를 한 번 뽑아.":
                        "이제 무기 한 장, 스킬 두 장을 한 번씩 쓰고 다시 섞어.";
                }
                return;
            }
            if(slot>=4 && slot<=6 && HasHabits) {
                bool known=k.Habit.Known && Present>=k.Habit.FirstAt+HitBeat.Flight;
                next.Habit=known?k.Habit:default;
                int id=H.Code(nightSeat,next);
                int dept=H.Department(next,slot);
                string name=id>=0?H.Label(id):"첫 체력 변화 대기";
                title="직업병 "+HabitAxes[slot-4]+"   /   "+name;
                if(slot==4 && known) {
                    var note=k.Habit;
                    string action=H.Sign(dept,note.Delta)>0?"회복":"피해";
                    effect="첫 기록   "+HabitTarget(note.Target)+" "+Plus(note.Delta)+"    →    "+
                        HabitTarget(HabitAim(nightSeat,next))+" "+action+" "+H.Power(-1,0,note.Delta,false,0)+
                        "\n같은 표적에게 다시 행동할 때 구간당 최대 한 번.";
                } else if(slot==4) effect=HabitBranches[dept]+"   ·   첫 개인 행동으로 체력이 바뀌면 표적을 기억해.";
                else if(slot==5) effect="기본 위력 3 대신   "+H.Force[dept];
                else effect=HabitOdds(dept,H.Plain)+"    "+HabitOdds(dept,H.Flip)+"    "+HabitOdds(dept,H.Rush);
                return;
            }
            if(slot>=7 && slot<=9) {
                if(next.Pieces>=2) {
                    bool triple=next.Pieces==3;
                    int code=C.SuitBase+2*next.Suit+(triple?1:0);
                    string extra=Trip.Rescues && triple?"  +  수습반":
                        Trip.Bonuses && NightBonus.Id(next)>=0?"  +  사은품":"";
                    title=C.Label(code)+extra;
                    effect=C.Info(code);
                    return;
                }
                int mix=NightMix.Code(next);
                if(HasMix && mix>=0) {
                    title="짝짝이   /   "+NightMix.Label(mix);
                    effect=NightMix.Detail(mix);
                    return;
                }
                var outlook=new NightOutlook(next);
                title=slot==9?"세 부위가 모두 다른 계열":"남은 뽑기에서 2세트 이상   "+Pct(outlook.Pair,outlook.Denominator);
                effect=slot==7?"작업복이나 신발이 "+C.Family[family]+" 계열이면 "+C.Suit[family]+" 완성.":
                    slot==8?"신발이 "+C.Family[next.Items[7]/C.PerFamily]+" 또는 "+C.Family[family]+" 계열이면 세트 완성.":
                    "세트 효과 없이 각 장비의 효과가 적용돼.";
                return;
            }
            if(slot==10 && Trip.Ribbons) {
                title="마지막 보스전   /   선물 리본";
                effect=NightRibbon.Conditions[family]+" 리본 위력 +2.\n같은 계열 유물을 받으면 +1.";
                return;
            }
            var odds=new NightOutlook(next);
            title="남은 장비로 2세트 이상   "+Pct(odds.Pair,odds.Denominator);
            effect="머리, 작업복, 신발 중 두 부위의 계열이 같으면 세트 완성.";
        }

        int rareFamily=-1;
        const string MoreGear="nightPool";

        void ForgetPreview() { pinnedGear=rareFamily=-1; }

        // The extra families only change which public rows we show.
        void ToggleOtherFamilies()
        {
            if(!ReadingNight || nightTab!=3 || sheetDirectory) return;
            var k=Trip.Kits[nightSeat];
            int slot=new NightOutlook(k).Next;
            if(slot<3 || slot>10) return;
            if(rareFamily>=0) ForgetPreview();
            else {
                int family=0;
                while(family==k.Main || family==k.Support) family++;
                rareFamily=family;
                pinnedGear=-1;
            }
            focus=Mathf.Max(0,options.FindIndex(o=>o.Id==MoreGear));
            ClearChoices(options);
        }

        void ViewFamily(int family)
        {
            if(!ReadingNight || nightTab!=3 || sheetDirectory || rareFamily<0 || (uint)family>=C.Families) return;
            var k=Trip.Kits[nightSeat];
            if(k.Main==family || k.Support==family) return;
            rareFamily=family;
            pinnedGear=-1;
            if(!focusMouse) {
                // Jump over the other tabs when the player asks for the items.
                int next=options.FindIndex(o=>o.Id.StartsWith("nightPeek",StringComparison.Ordinal));
                if(next>=0) focus=next;
            }
            ClearChoices(options);
        }

        void CandidateFamilies(NightKit k)
        {
            bool more=rareFamily>=0;
            string common="기질 "+C.Family[k.Main]+" 50%   ·   보조 "+C.Family[k.Support]+" 30%";
            ui.Words(more?"다른 14계열   ·   각 1.43%":common,87,379,362,50,21,DeepSea,Left);
            Button(MoreGear,more?"‹   기질과 보조 보기":"나머지 20% 보기  ›",463,376,239,54,Indigo,21);
        }

        void FamilyStrip(NightKit k)
        {
            int j=0;
            for(int f=0;f<C.Families;f++) {
                if(f==k.Main || f==k.Support) continue;
                int x=87+j%7*89,y=527+j/7*67;
                bool active=f==rareFamily,hot=Area("nightFamily"+f,x,y,80,58);
                ui.Box(x,y,80,58,active?Sun:hot?Aqua:Indigo,6);
                ui.Words(C.Family[f],x+1,y-1,78,58,22,active||hot?Ink:Milk);
                if(active) ui.Box(x+13,y+50,54,4,Ink);
                j++;
            }
            Dashes(86,670,616,Ink);
        }

        void KeepPossibility(int item)
        {
            if(!ReadingNight || nightTab!=3 || sheetDirectory) return;
            var k=Trip.Kits[nightSeat];
            int slot=new NightOutlook(k).Next;
            if(slot<3 || slot>10 || !C.Fits(slot,item) || k.Has(item)) return;
            int family=item/C.PerFamily;
            if(rareFamily>=0?family!=rareFamily:family!=k.Main && family!=k.Support) return;
            pinnedGear=pinnedGear==item?-1:item;
        }

        int DrawCandidates(NightKit k,int slot)
        {
            int hover=-1,kept=-1;
            ui.Words(Arrival(C.RewardAt(slot))+"   /   "+C.SlotName[slot],88,458,345,54,26,Berry,Left);
            bool more=rareFamily>=0;
            if(more) FamilyStrip(k);
            for(int line=more?1:0;line<2;line++) {
                int family=more?rareFamily:line==0?k.Main:k.Support;
                int count=NightOutlook.Remaining(k,slot,family);
                float y=534+line*146;
                ui.Words(C.Family[family]+" 계열",91,y+8,144,45,22,Ink,Left);
                ui.Words((count>1?"각각 ":"")+Pct(k.Weight(family),NightOutlook.Tickets*count),91,y+55,152,43,21,StampBlue,Left);
                int j=0;
                for(int a=0;a<C.Variants(slot);a++) {
                    int item=C.PerFamily*family+C.Kind(slot)+a;
                    if(k.Has(item)) continue;
                    float x=246+143*j+++(3-count)*71;
                    bool hot=Area("nightPeek"+item,x,y-3,138,131),pin=item==pinnedGear;
                    if(hot) hover=item;
                    if(pin) kept=item;
                    if(hot || pin) ui.Box(x,y-3,138,131,hot?Sun:Aqua,9);
                    ItemIcon(item,x+69,y+39,76);
                    ui.Words(C.Label(item),x,y+82,138,40,18,Ink);
                }
            }
            string hint=hover>=0?hover==kept?"다시 누르면 해제":focusMouse?"클릭해 설명 고정":"Enter로 설명 고정":
                kept>=0?"고정한 장비 다시 누르기":focusMouse?"가리키면 조합 보기":"방향키로 조합 보기";
            ui.Words(hint,438,462,262,47,21,DeepSea,Right);
            return hover>=0?hover:kept;
        }

        void ShowPossibility(NightKit k,int slot,int item)
        {
            int weight=NightOutlook.DrawWeight(k,slot,item,out int total);
            PreviewLink(k,slot,item,out string kind,out string title,out string effect);
            ui.Words(kind,827,378,HasMix?446:665,51,22,White,Left);
#if FESTIVAL_PROBE
            peekKind=ui.LastDropText;
#endif
            ui.Box(822,463,679,180,Milk,10);
            ItemIcon(item,892,552,105);
            ui.Words(C.Label(item),969,474,315,55,30,Ink,Left);
#if FESTIVAL_PROBE
            peekName=ui.LastDropText;
#endif
            ui.Words("뽑힐 확률   "+Pct(weight,total),1278,481,199,46,21,Berry,Right);
#if FESTIVAL_PROBE
            peekRate=ui.LastDropText;
#endif
            ui.Words(C.Info(item),969,531,513,99,23,Indigo,Left);
#if FESTIVAL_PROBE
            peekRule=ui.LastDropText;
#endif
            ui.Words(title,831,659,664,58,27,Sun,Left);
#if FESTIVAL_PROBE
            peekPair=ui.LastDropText;
#endif
            ui.Words(effect,831,717,664,99,23,White,Left);
#if FESTIVAL_PROBE
            peekEffect=ui.LastDropText;
            peekItem=item;
#endif
        }
    }
}

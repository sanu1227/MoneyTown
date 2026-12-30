using UnityEngine;
using static Sillyeok.Board;
using C=Sillyeok.NightCatalog;
using H=Sillyeok.NightHabit;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        // This is a receipt for one draw. Opening a sheet later must not
        // recalculate it with variants that were picked up afterwards.
        static string DropRate(NightKit k,int slot)
        {
            int hits=NightOutlook.DrawWeight(k,slot,k.Items[slot],out int total);
            return slot==11 || slot<=1?hits+"/"+total:Pct(hits,total);
        }

        static bool UnlikelyDraw(NightKit k,int slot)
        {
            int hits=NightOutlook.DrawWeight(k,slot,k.Items[slot],out int total);
            return hits>0 && 50*hits<total;
        }

        void DrawBadge(NightKit k,int slot)
        {
            bool rare=UnlikelyDraw(k,slot);
            ui.Box(1266,312,239,43,rare?Sun:Ink,7);
            if(rare) ui.Star(new Vector2(1273,315),39,-11,1);
            ui.Words("획득 확률  "+DropRate(k,slot),1282,311,211,43,23,rare?Ink:Milk);
#if FESTIVAL_PROBE
            shownChance=ui.LastDropText;
#endif
        }

        string DropLine(NightKit k,int slot)
        {
            if(slot==1) return C.Part[k.Items[0]]+"  ·  "+C.Part[k.Items[2]];
            if(slot==11) return NameOf(k.Giver)+" 선물   ·   "+DropRate(k,slot);
            return C.Family[k.Items[slot]/C.PerFamily]+"   ·   당첨 "+DropRate(k,slot);
        }

        // Match the single line to the new part, not a permanent ability
        // that was already on the card at the previous stop.
        string DropNote(int seat,NightKit k,int slot)
        {
            if(slot==11 && Trip.Ribbons) {
                int tie=NightRibbon.Id(k);
                if(tie>=0) return "리본   "+NightRibbon.Names[tie];
            }
            if(slot==10) return "보스전 첫 일반 행동";
            if(slot==7 || slot==8) {
                if(slot==8 && k.Suit>=0) return "2세트 효과 보기   ›";
                var outlook=new NightOutlook(k);
                return "최종 2세트 이상   "+Pct(outlook.Pair,outlook.Denominator);
            }
            if(HasHabits && slot>=4 && slot<=6) {
                int reply=H.Code(seat,k);
                if(slot==4) return reply<0?"직업병   첫인상 대기":"직업병   "+H.Label(reply);
                int d=H.Department(k,slot);
                if(slot==5) return "직업병   "+HabitPowerRule[d];
                return "직업병   폭주 ×"+H.Multiplier(d,H.Rush)+"   "+H.Rate(d,H.Rush);
            }
            if(slot==3 && k.FormSlot==2) return "첫 스킬 변형 유지";
            return SeeDrop;
        }
        static readonly string[] HabitPowerRule={
            "구역 번호 + 1", "체력 따라 3 또는 7", "첫 수치 + 1 · 최대 8", "합동기 잔량 + 2"
        };

        // The draw receipt explains only the combination this card unlocked.
        // Use original, public item IDs, including the skill before it changes.
        string DropCombination(NightKit k,int slot,out int parts)
        {
            parts=0;
            if(slot==1 || slot==3) {
                int skill=slot==1?2:3;
                int menu=slot==3 && Trip.Recipes?NightRecipe.Id(k):-1;
                if(menu>=0) {
                    parts=(1<<2)|(1<<3);
                    return C.Family[k.Items[slot]/C.PerFamily]+" 스킬 두 장   ›   비밀 메뉴 "+NightRecipe.Names[menu];
                }
                if(slot==3 && Trip.Transfers && NightTransfer.Paired(k)) {
                    parts=(1<<1)|(1<<2)|(1<<3);
                    return (k.FormSlot==3?"변형 "+C.Form[k.Form]:"다른 계열 스킬 둘")+"   ·   무기가 마지막이면 환승";
                }
                if(k.FormSlot==skill) {
                    parts=(1<<1)|(1<<skill);
                    return "첫 발동에 변형   ›   "+C.Form[k.Form];
                }
                int tape=HasTape && k.Form<0?NightTape.Recipe(k,skill):-1;
                if(tape>=0) {
                    parts=(1<<1)|(1<<skill);
                    return "테이프 개조   ›   "+NightTape.Names[tape];
                }
            }
            if(slot==8 || slot==9) {
                int bonus=slot==9 && Trip.Bonuses?NightBonus.Id(k):-1;
                if(bonus>=0) {
                    parts=(1<<7)|(1<<8)|(1<<9);
                    int extra=k.Items[7+NightBonus.Place(bonus)];
                    return C.Family[k.Suit]+" 2세트 + "+C.Part[extra]+"   ›   보스 사은품";
                }
                if(k.Suit>=0 && k.Items[slot]/C.PerFamily==k.Suit) {
                    for(int i=7;i<=slot;i++) if(k.Items[i]>=0 && k.Items[i]/C.PerFamily==k.Suit) parts|=1<<i;
                    return C.Family[k.Suit]+" "+k.Pieces+"세트   ›   "+C.Suit[k.Suit];
                }
                if(slot==9 && HasMix && NightMix.Code(k)>=0) {
                    parts=(1<<7)|(1<<8)|(1<<9);
                    return "세 계열   ›   짝짝이 추가타";
                }
            }
            int ribbon=slot==11 && Trip.Ribbons?NightRibbon.Id(k):-1;
            if(ribbon>=0) {
                parts=(1<<10)|(1<<11);
                return "궁극기 + 유물   ›   리본 "+NightRibbon.Names[ribbon];
            }
            return null;
        }

        void DropHeading(int seat,int slot,int ready,string title)
        {
            var k=seat>=0?Trip.Kits[seat]:null;
            int parts=0;
            string pair=k!=null?DropCombination(k,slot,out parts):null;
            float x=OpeningHand?662:443;
            if(pair!=null) {
                float end=ready>0?904:1178;
                ui.Box(x,376,end-x,59,Ink,7,.96f);
                ui.Box(x+7,383,8,45,Colors[game.Players[seat].Hero]);
                x+=48;
                for(int i=1;i<C.Slots;i++) if((parts&(1<<i))!=0) {
                    ui.Oval(x,405,46,46,i==slot?Sun:Milk);
                    ItemIcon(k.Items[i],x,405,41);
                    if((parts>>(i+1))!=0) ui.Words("+",x+22,382,24,45,23,Milk);
                    x+=68;
                }
                ui.Words(pair,x-27,377,end-x+13,56,24,Sun,Left);
#if FESTIVAL_PROBE
                dropChain=ui.LastDropText;
#endif
            } else {
                ui.Words(title,x+12,377,OpeningHand?234:slot>=0 || ready>0?452:721,59,OpeningHand?27:29,White,Left,2);
                if(slot>=0 && ready==0 && k==null) {
                    ui.Box(915,386,262,42,Ink,7,.94f);
                    ui.Words(slot==1?"무기당 "+DropRate(Trip.Kits[0],slot)+"   ·   올려서 확인":"카드에 마우스를 올려 봐",923,385,246,42,20,Sun);
                }
            }
            if(k==null) ui.Words(C.Machine[Trip.Machine]+"   /   첫 합동기",1187,383,357,47,21,Aqua,Right,2);
            else {
                bool rare=UnlikelyDraw(k,slot);
                ui.Box(1189,376,356,59,rare?Sun:Ink,7,.96f);
                ui.Words(C.Part[k.Items[slot]]+"  ·  당첨 "+DropRate(k,slot),1201,376,333,57,23,rare?Ink:Milk);
#if FESTIVAL_PROBE
                dropOriginal=ui.LastDropText;
#endif
            }
#if FESTIVAL_PROBE
            dropParts=parts;
#endif
        }

        void RewardArt(int seat,int code,int slot,float x,float y,float w,float approach)
        {
            int hero=game.Players[seat].Hero;
            int family=code/C.PerFamily;
            float left=x+w*.29f,center=x+w*.7f,mid=y+122;
            float hop=feedback==0?0:Hop((game.Age-2*seat)/13f);
            // A two-colour printed ticket. The first and last vertical
            // margins survive the narrowest four-person card.
            ui.Box(x+11,y+66,w-22,111,Tints[family],5,.24f);
            ui.Box(x+15,y+66,w*.45f,111,Colors[hero],12,.25f);
            ui.Line(new Vector2(x+w*.455f,y+174),new Vector2(x+w*.545f,y+71),8,Milk);
            ui.Oval(left,y+165,87,15,Ink,0,.22f);
            bool rare=UnlikelyDraw(Trip.Kits[seat],slot);
            ui.Oval(center,mid,103,103,rare?Sun:White,0,.91f);
            ui.Oval(center,mid,101,101,Tints[family],4,.93f);
            ui.Crew(hero,slot==11?2:0,left,y+168,103,seat%2==1);
            ItemIcon(code,center,mid-4*hop,90+6*hop,false,8*approach-3*hop);
            if(rare) {
                ui.Star(new Vector2(center+39,mid-33),30+9*hop,-12+6*hop,1);
                ui.Star(new Vector2(center-43,mid+29),20+5*hop,14,1);
            }
            if(slot==11 && Trip.Ribbons) {
                int tie=NightRibbon.Id(Trip.Kits[seat]);
                if(tie>=0) Bow(tie,center+32,mid+26,49);
            }
        }
    }
}

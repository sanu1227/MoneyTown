using System;
using UnityEngine;
using static Sillyeok.Board;
using C=Sillyeok.NightCatalog;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        static string Pct(int chance,int total) => chance==total?"100%":chance==0?"0%":
            (chance*100d/total).ToString("0.##",System.Globalization.CultureInfo.InvariantCulture)+"%";
        static string BuildChance(int chance,int total) =>
            chance==total?"완성":chance==0?"무산":Pct(chance,total);

        void InspectOutlook()
        {
            InspectSeats();
            var k=Trip.Kits[nightSeat];
            var outlook=new NightOutlook(k);
            Paper(45,292,713,553,Milk);
            int slot=outlook.Next;
            bool done=slot<0 || slot==11 && k.Unwrapped>=0;
            ui.Words(NameOf(nightSeat)+(done?"의 마지막 선물":"의 남은 뽑기"),84,314,626,60,32,Ink,Left);
            string distribution=done?"유물 당첨!   ·   12칸을 모두 뽑았어.":
                slot==11?"유물은 세 후보 중 하나   ·   희망과 관계없이 각각 1/3":
                "기질 "+C.Family[k.Main]+" 50%   ·   보조 "+C.Family[k.Support]+" 30%   ·   나머지 각 1.43%";
            ui.Words(distribution,87,379,619,50,21,DeepSea,Left);
            Dashes(86,444,616,Ink);
            if(slot<0 || slot==11) InspectRelics(k);
            else {
                ui.Words(Arrival(C.RewardAt(slot))+"   /   다음은 "+C.SlotName[slot],88,458,615,54,26,Berry,Left);
                for(int line=0;line<2;line++) {
                    int family=line==0?k.Main:k.Support;
                    int count=NightOutlook.Remaining(k,slot,family);
                    float y=534+line*146;
                    ui.Words(C.Family[family]+" 계열",91,y+8,144,45,22,Ink,Left);
                    ui.Words((count>1?"각각 ":"")+Pct(k.Weight(family),NightOutlook.Tickets*count),91,y+55,152,43,21,StampBlue,Left);
                    int j=0;
                    for(int a=0;a<C.Variants(slot);a++) {
                        int item=14*family+C.Kind(slot)+a;
                        if(k.Has(item)) continue;
                        float x=246+143*j+++(3-count)*71;
                        ItemIcon(item,x+69,y+39,76);
                        ui.Words(C.Label(item),x,y+82,138,40,18,Ink);
                    }
                }
            }
            Paper(784,292,767,553,Indigo);
            bool fixedGear=k.Items[9]>=0;
            ui.Words(fixedGear?"완성된 조합":"원정이 끝날 때까지",825,314,653,60,32,Sun,Left);
            if(HasMix) {
                bool hasBonus=Trip.Bonuses && NightBonus.Id(k)>=0;
                bool rescue=Trip.Rescues && k.Pieces==3;
                string mix=hasBonus || rescue?GearLine(k):outlook.Mixed==0?"같은 계열 두 부위 이상":outlook.Mixed==outlook.Denominator?
                    GearLine(k):"짝짝이 조합 확률    "+Pct(outlook.Mixed,outlook.Denominator);
                ui.Words(mix,827,378,446,51,22,White,Left);
                Button("nightMix",tunePanel && HaveTools?"F8   야매 수리":kickPanel && HaveShoes?"F8   퇴근 슛":dodgePanel && HaveCourt?"F8   야간 피구":HavePendants && charmPanel?"F8   보스 키링":Trip.Drinks && drinkPanel?"F8   리필 컵":rescue?"F8   수습반":hasBonus?"F8   사은품":Trip.Bonuses?"F8   옷 조합":"F8   짝짝이",1293,373,202,56,Sun,20);
            } else ui.Words(fixedGear?"무기와 두 스킬, 세 부위 장비로 정해진 결과야.":
                "남은 부위를 모두 받았을 때의 조합 확률이야.",827,378,665,51,21,White,Left);
            Dashes(829,444,661,Slate);
            int main=k.Weapon,other=C.Partners[main];
            string form=k.Form>=0?C.Form[k.Form]+"   ·   "+C.Part[k.Items[k.FormSlot]]+"의 전투당 첫 발동":
                k.Items[3]<0?"두 번째 스킬이 "+C.Family[main]+" 또는 "+C.Family[other]+" 계열이면 완성":
                "무기와 궁합이 맞는 스킬이 안 나왔어.";
            string pair=k.Pieces>0?C.Suit[k.Suit]+"   ·   "+C.Two[k.Suit]:
                k.Items[9]>=0?"세 부위가 모두 다른 계열이야.":k.Items[8]>=0?
                "신발이 "+C.Family[k.Items[7]/14]+" 또는 "+C.Family[k.Items[8]/14]+" 계열이면 완성":
                "머리 · 작업복 · 신발 중 어느 두 부위든 계열이 같으면 완성";
            string trio=k.Pieces==3?C.Three[k.Suit]:outlook.Triple==0?"이미 계열이 다른 장비가 있어.":
                k.Pieces==2?C.Part[k.Suit*14+11]+"만 오면 완성":
                k.Items[7]>=0?"작업복과 신발이 모두 "+C.Family[k.Items[7]/14]+" 계열이면 완성":"세 부위가 전부 같은 계열이면 완성";
            OddsRow(466,"스킬 변형",form,outlook.Form,NightOutlook.Tickets);
            OddsRow(582,"2세트 이상",pair,outlook.Pair,outlook.Denominator);
            OddsRow(698,"3세트",trio,outlook.Triple,outlook.Denominator);
        }

        void OddsRow(float y,string label,string hint,int chance,int total)
        {
            ui.Words(label,827,y,300,51,26,Milk,Left);
            ui.Box(1094,y+17,209,17,Ink);
            if(chance>0) ui.Box(1094,y+17,Mathf.Max(3,209f*chance/total),17,chance==total?Sun:Aqua);
            ui.Words(BuildChance(chance,total),1324,y,174,52,28,chance==total?Sun:chance==0?Slate:Aqua,Right);
            ui.Words(hint,829,y+51,671,53,20,Slate,Left);
        }

        void InspectRelics(NightKit k)
        {
            bool known=k.Giver>=0;
            string note=known?NameOf(k.Giver)+"의 선물":"5구간 보스전에서 후보 셋 공개";
            ui.Words(note,88,458,615,54,26,Berry,Left);
            if(!known) {
                ui.Words("친구가 유물 상자를 열어 줘.\n내 기질, 친구 기질, 무작위 계열이 한 자리씩.\n기질이 겹치면 내 보조 계열이 대신 들어와.",
                    91,544,604,224,23,Indigo,Left);
                return;
            }
            for(int i=0;i<3;i++) {
                int code=k.Gifts[i];
                bool picked=k.Unwrapped==code;
                float x=85+205*i;
                if(picked) ui.Box(x,532,188,221,Sun,9);
                ItemIcon(code,x+94,601,99,k.Unwrapped>=0 && !picked);
                ui.Words(C.Label(code),x+6,660,176,46,21,Ink);
                if(Trip.Ribbons) {
                    int id=NightRibbon.Id(k.Items[10],code);
                    ui.Words((picked?"당첨":k.Unwrapped<0?"1/3":"")+"   "+NightRibbon.Color[id%4],x+3,700,180,46,21,Berry);
                } else ui.Words(picked?"당첨":k.Unwrapped<0?"1/3":"",x+2,700,184,47,22,Berry);
            }
            ui.Words(k.Unwrapped>=0?C.Label(k.Unwrapped)+"   ·   "+(k.Wish==0?"희망 표시 없음":
                k.Gifts[k.Wish-1]==k.Unwrapped?"희망한 선물이 왔어!":"희망과 다른 선물이 왔어."):
                "내 희망은 친구가 개봉하기 전에 볼 수 있어.",88,773,612,47,21,DeepSea,Left);
        }
    }
}

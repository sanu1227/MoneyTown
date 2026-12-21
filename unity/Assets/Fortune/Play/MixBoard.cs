using UnityEngine;
using static Sillyeok.Board;
using C=Sillyeok.NightCatalog;
using M=Sillyeok.NightMix;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        bool HasMix => HasStunts && Trip.MixedGear;
        static readonly string[] GearRoles={"표적","효과","위력"};
        string GearLine(NightKit k)
        {
            if(k.Suit>=0) return C.Suit[k.Suit]+" "+k.Pieces+"세트"+(HasMix && Trip.Bonuses && NightBonus.Id(k)>=0?" + 사은품":HasMix && Trip.Rescues && k.Pieces==3?" + 수습반":"");
            int code=M.Code(k);
            return HasMix?(code<0?"장비 수령 중":"짝짝이 · "+M.Label(code)):"세트 없음";
        }
        static string GearRule(int i,int dept) =>
            i==0?M.Targets[dept]:i==1?M.Coats[dept]:M.Soles[dept];
        string MixWho(int target) => target<0?(Street?"적 무리":NameOf(-1)):NameOf(target);
        string MixChange(int target,int value) => MixWho(target)+"  "+(value>0?"+":"")+value;
        static string MixOdds(int code,int change) =>
            change==0?M.Coats[M.Coat(code)]:M.Hurts(code,change)?"피해 75%  ·  회복 25%":"회복 75%  ·  피해 25%";
        static string MixRollNote(int code,NightKit k)
        {
            int shoe=M.Shoe(code);
            if(shoe==0) return k.MixFace>28?"불꽃 폭발! 12.5%":"기본 화력 87.5%";
            if(shoe==1) return "발동 직전 팀 체력 "+k.MixHP;
            if(shoe==2) return "직전 변화량을 복사";
            return k.MixFace>24?"반송! 25%":"정상 배송 75%";
        }
        void InspectMix()
        {
            InspectSeats();
            var k=Trip.Kits[nightSeat];
            int code=M.Code(k);
            bool bills=Trip.Bonuses && Trip.Key>=15;
            int rescue=Trip.Rescues?NightRescue.Id(k):-1;
            int bonus=Trip.Bonuses?NightBonus.Id(k):-1;
            Paper(46,291,662,551,Milk);
            if(HaveCourt) GearLinks("지급 장비");
            else {
                ui.Words("지급 장비",84,306,220,68,32,Ink,Left);
                if(HavePendants) Button("nightKeyring","Q   보스 키링",313,307,162,56,Aqua,20);
                if(Trip.Drinks) Button("nightDrinkSwitch","G   리필 컵",487,307,192,56,Sun,22);
                else ui.Words("머리   ×   작업복   ×   신발",379,311,293,62,21,Berry,Right);
            }
            for(int i=0;i<3;i++) {
                float y=bills?363+i*115:387+i*143;
                int id=k.Items[i+7],dept=id<0?-1:NightWork.Department(id/C.PerFamily);
                ui.Box(74,y,605,bills?111:124,Ink,8);
                ui.Box(84,y+(bills?6:9),106,bills?99:106,id<0?Indigo:DeptColor[dept],6);
                if(id<0) ui.Words("?",84,y+9,106,106,48,Slate);
                else ItemIcon(id,137,y+(bills?55:61),88,false,i==1?5:-6);
                ui.Words(C.SlotName[7+i],211,y+9,249,40,19,Slate,Left);
                ui.Words(id<0?Arrival(C.RewardAt(i+7))+" 지급":C.Label(id),210,y+43,245,62,25,Milk,Left);
                ui.Box(456,y+23,3,77,Indigo);
                string role=id<0?GearRoles[i]:C.Family[id/14]+"  ·  "+NightWork.Dept[dept];
                ui.Words(role,471,y+10,190,40,18,id<0?Slate:DeptColor[dept]);
                ui.Words(id<0?"미정":bonus>=0?(i==NightBonus.Place(bonus)?NightBonus.Extras[i]:"세트 구성품"):k.Suit>=0?(id/14==k.Suit?"세트 구성품":"개별 장비"):GearRule(i,dept),
                    471,y+42,190,67,21,White);
            }
            if(rescue>=0) RescueRow();
            else if(bills) BillRow();
            Paper(735,291,817,551,Indigo);
            if(rescue>=0) { RescuePanel(rescue); return; }
            if(bonus>=0) { BonusPanel(k,bonus); return; }
            if(code<0) { GearForecast(k); return; }

            int shoe=M.Shoe(code);
            bool used=k.MixFace>0;
            ui.Words("짝짝이   "+(code-M.Start+1).ToString("00")+" / 64",778,313,369,42,21,Aqua,Left);
            ui.Words("이번 원정   "+k.MixCount+"회 발동",1168,313,337,42,21,Milk,Right);
            ui.Words(M.Label(code),775,353,462,83,43,Sun,Left);
            ui.Box(1253,365,247,58,DeptColor[shoe],9);
            ui.Words(M.Soles[shoe],1262,365,228,55,24,Ink);
            ui.Words(M.Rule,778,437,718,52,23,Milk,Left);
            ui.Words(M.Targets[M.Head(code)]+"   /   "+MixOdds(code,k.MixChange),778,493,709,48,22,Aqua,Left);
            ui.Words(M.Boots[shoe],778,538,716,49,22,White,Left);
            Dashes(779,607,718,Slate);
            if(used) {
                ui.Words("이번 전투   /   "+MixRollNote(code,k),777,623,700,48,22,Sun,Left);
                GearReceipt(0,777,"무기",MixChange(k.MixAnchor,k.MixChange));
                GearReceipt(1,1024,"추첨",MixChange(k.MixOriginal,k.MixRaw));
                GearReceipt(2,1271,"적용",MixChange(k.MixTarget,k.MixDelta));
            } else {
                string state=Trip.Mixing(game) && Trip.MixBy==nightSeat?"추가타가 나가는 중!":
                    Replay || game.Phase==Phase.Result?"이번 전투에선 발동하지 않았어.":"발동 대기   /   "+C.Label(k.Items[1]);
                ui.Words(state,778,626,722,66,27,Sun,Left);
                ui.Words("무기로 체력을 바꿔야 해. 그 한 방으로 경기가 끝나면 추가타도 없어.\n피해와 회복을 뽑은 뒤 방어막이나 대신 맞기로 결과가 바뀔 수 있어.",
                    778,699,717,105,20,White,Left);
            }
        }
        void GearReceipt(int step,float x,string title,string value,float y=685)
        {
            ui.Box(x,y,225,114,step==2?Sun:Ink,9);
            ui.Words(title,x+9,y+4,207,41,19,step==2?Indigo:Aqua);
            ui.Words(value,x+10,y+42,205,56,23,step==2?Ink:White);
        }
        void GearForecast(NightKit k)
        {
            var o=new NightOutlook(k);
            bool set=k.Suit>=0,ready=k.Items[9]>=0;
            ui.Words(ready?"장비 조합 확정":"신발까지 받으면",782,312,689,67,31,Sun,Left);
            ui.Words("같은 계열이 겹치면 세트, 전부 다르면 짝짝이가 돼.",782,379,708,50,22,White,Left);
            void Row(int i,string name,int value,int color) {
                float y=446+i*61;
                ui.Words(name,783,y,231,49,23,Milk,Left);
                ui.Box(1024,y+14,305,21,Ink,4);
                if(value!=0) ui.Box(1024,y+14,Mathf.Max(3,305f*value/o.Denominator),21,color,4);
                ui.Words(Pct(value,o.Denominator),1340,y,149,50,26,value==0?Slate:color,Right);
            }
            Row(0,"짝짝이  64종",o.Mixed,Aqua);
            Row(1,Trip.Bonuses?"2세트  +  사은품":"딱 2세트",o.Pair-o.Triple,Sun);
            Row(2,Trip.Rescues?"3세트  +  수습반":"3세트",o.Triple,Coral);
            Dashes(782,643,710,Slate);
            ui.Words(set?GearLine(k):"짝짝이 조립법",782,662,711,51,25,Sun,Left);
            ui.Words(set?"2개   "+C.Two[k.Suit]+"\n3개   "+C.Three[k.Suit]:
                "머리로 표적을 정하고 작업복으로 피해와 회복을 뽑아.\n신발에 따라 위력이 바뀌거나 다른 편에 배달되기도 해.",
                782,715,714,101,21,Milk,Left);
        }
    }
}

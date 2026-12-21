using UnityEngine;
using static Sillyeok.Board;
using F=Sillyeok.NightFizz;
using C=Sillyeok.NightCatalog;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        bool drinkPanel;
        int cupLeg=-1;

        // The room sends the impact two animation ticks before the client
        // displays it. During that interval even the history stays sealed.
        FizzNote OpenDrink(int leg)
        {
            var a=Trip.DrinkAt(leg);
            return a.Seen && (a.Key!=Trip.Key || game.Phase==Phase.Result ||
                Present>=a.At+HitBeat.Flight)?a:default;
        }
        int CupSeat(int fallback)
        {
            if(!drinkPanel || !Trip.Drinks || Trip.Boss) return fallback;
            if(Trip.Pouring(game)) return game.Actor;
            var last=Trip.DrinkAt(Trip.Leg);
            return last.Seen && last.Key==Trip.Key && (game.Roll==last.Root || Replay)?last.Owner:fallback;
        }
        FizzNote DrinkFor(int seat)
        {
            if(cupLeg>=0) {
                var a=OpenDrink(cupLeg);
                if(a.Seen && a.Owner==seat) return a;
            }
            if(comparing && cupLeg<0) return default;
            for(int leg=F.Legs-1;leg>=0;leg--) {
                var a=OpenDrink(leg);
                if(a.Seen && a.Owner==seat) return a;
            }
            return default;
        }
        void SwitchCups()
        {
            tunePanel=kickPanel=dodgePanel=charmPanel=false;
            drinkPanel=!drinkPanel;
            cupLeg=billLeg=-1;
            JumpSheet(6);
        }
        bool DrinkAction(string id)
        {
            if(!ReadingNight || nightTab!=6 || !Trip.Drinks) return false;
            if(id=="nightDrinkSwitch") { SwitchCups(); return true; }
            if(!drinkPanel || !id.StartsWith("nightCup",System.StringComparison.Ordinal)) return false;
            if(int.TryParse(id.Substring(8),out int leg) && (uint)leg<F.Legs) {
                var a=OpenDrink(leg);
                if(a.Seen) { nightSeat=a.Owner; cupLeg=leg; }
            }
            return true;
        }

        string DrinkSlot(int leg)
        {
            if(Trip.IsStreetTrial && Trip.Leg!=leg) return "연습 밖";
            if(Trip.Leg<leg) return "도착 전";
            if(Trip.Leg>leg || Trip.Boss || game.Phase==Phase.Result) return "발동 없음";
            if(Trip.Pouring(game) || Trip.DrinkAt(leg).Seen) return "따르는 중";
            return "한 잔 남음";
        }

        void DrinkPanel()
        {
            InspectSeats();
            var kit=Trip.Kits[nightSeat];
            int id=F.Id(kit),cup=F.Cup(id);
            var seen=DrinkFor(nightSeat);
            Paper(46,291,662,551,Milk);
            if(HaveCourt) GearLinks("리필 컵");
            else {
                ui.Words("오늘의 리필 컵",80,306,229,60,28,Ink,Left);
                if(HavePendants) Button("nightKeyring","Q   보스 키링",313,307,162,56,Aqua,20);
                Button("nightDrinkSwitch","G   옷 조합",487,307,192,56,Sun,22);
            }
            ui.Badge(78,385,213,192,Ink,13);
            ui.Badge(84,391,201,180,Indigo,9);
            float fizz=feedback>0?Mathf.Max(0,Mathf.Sin(Clock*3)):0;
            ui.SodaCup(id,185,480,178,fizz,8-4*fizz);
            ui.Words("기질   "+C.Family[kit.Main],316,382,361,39,20,DeepSea,Left);
            ui.Words(F.Label(id),313,418,366,56,33,Ink,Left);
            ui.Words("스킬 1   "+C.Label(kit.Items[2])+"   ·   "+NightWork.Dept[cup],316,483,363,37,20,DeepSea,Left);
            ui.Words(F.Cups[cup],313,521,366,55,31,Berry,Left);
            Dashes(80,595,593,Indigo);
            ui.Words("우리 팀 리필 기록",80,607,327,48,24,Ink,Left);
            ui.Words("1·2구간 일반전에서 한 잔씩",394,610,281,43,19,DeepSea,Right);
            for(int leg=0;leg<F.Legs;leg++) {
                float x=78+305*leg;
                var a=OpenDrink(leg);
                bool hot=a.Seen && Area("nightCup"+leg,x,667,294,144);
                bool active=a.Seen && seen.Seen && a.At==seen.At;
                ui.Box(x,667,294,144,hot?Aqua:active?Sun:Ink,9);
                ui.Box(x+5,672,284,134,Indigo,5);
                ui.Words((leg+1)+"구간   "+(a.Seen?Shorten(NameOf(a.Owner),7):DrinkSlot(leg)),x+18,677,260,42,22,active?Sun:White,Left);
                if(a.Seen) {
                    ui.SodaCup(a.Id,x+50,755,77,active?1:0,7);
                    ui.Words(SodaName(a.Id,a.Result),x+94,715,183,42,23,SodaHue(a.Result),Left);
                    ui.Words(CallValue(a.To,a.Delta)+"   ›",x+94,752,182,42,22,Milk,Left);
                } else ui.Words(Trip.Leg==leg && Trip.Pouring(game)?"결과는 닿을 때 공개":C.Zone[Trip.Zones[leg]],x+19,725,257,71,20,Slate,Left);
            }

            Paper(735,291,817,551,Indigo);
            ui.Words(seen.Seen?(seen.Leg+1)+"구간   ·   "+seen.Turn+"턴":"리필이 뜨면",774,307,334,63,32,Sun,Left);
            ui.Words(seen.Seen?("넘친 회복 "+seen.Waste+"   ›   X = "+Mathf.Min(F.Limit,seen.Waste)):
                "X = 넘친 회복량   ·   최대 8",1080,311,430,55,22,Milk,Right);
            for(int i=0;i<F.Weights.Length;i++) {
                float y=382+i*62;
                bool hit=seen.Seen && seen.Result==i;
                int hue=SodaHue(i);
                ui.Box(768,y,749,57,hit?hue:Ink,7);
                ui.Words(i==F.Regular?"기본 맛":i==F.Lid?F.Lids[cup]:F.Names[i],787,y,143,55,22,hit?Ink:hue,Left);
                ui.Words(F.Rule(id,i),936,y,407,56,21,hit?Ink:Milk,Left);
                ui.Words(F.Rate(i),1340,y,157,55,23,hit?Ink:hue,Right);
            }
            if(seen.Seen) {
                string extra=seen.Blocked>0?"   방어 "+seen.Blocked:seen.Overflow>0?"   초과 "+seen.Overflow:
                    seen.Aid>0?"   먼저 회복 "+seen.Aid:seen.Spill>0?"   옆 "+seen.Spill+"명도 맞음":"";
                string target=seen.To<0?"적":Shorten(NameOf(seen.To),7);
                ui.Words("원래   "+CallValue(seen.Original,seen.Raw)+"     ›     "+target+"   "+Plus(seen.Delta)+extra,
                    777,706,729,54,26,White,Left);
                ui.Words("합동기   "+seen.Energy+" → "+(seen.Energy+seen.Gain)+"     "+Sip(seen),777,760,729,55,22,Aqua,Left);
            } else {
                ui.Words("보통 표로 혼자 회복을 걸었는데 한 점도 안 찼다면?",775,704,733,56,24,White,Left);
                ui.Words("일반전 첫 타가 전부 넘치고 추가타가 없으면 한 번 더 뽑아.",775,757,735,54,21,Slate,Left);
            }
        }
    }
}

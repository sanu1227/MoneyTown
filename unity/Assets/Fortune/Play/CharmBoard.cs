using UnityEngine;
using static Sillyeok.Board;
using Ch=Sillyeok.NightCharm;
using C=Sillyeok.NightCatalog;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        bool charmPanel;
        int charmLeg=-1;
        bool HavePendants => OnNight && Trip.Charms && Trip.Leg>=1;
        int PendantPage => Mathf.Clamp(charmLeg,1,Trip.Leg);
        CharmNote OpenCharmNote(int leg)
        {
            var a=Trip.CharmAt(leg);
            return a.Seen && (a.Key!=Trip.Key || game.Phase==Phase.Result ||
                Present>=a.At+HitBeat.Flight)?a:default;
        }
        int PendantSeat(int seat)
        {
            if(!charmPanel || !HavePendants) return seat;
            if(Trip.Jingling(game)) return game.Actor;
            var a=OpenCharmNote(Trip.Leg);
            return a.Seen?a.Owner:seat;
        }
        void SwitchPendants()
        {
            charmPanel=!charmPanel;
            tunePanel=kickPanel=dodgePanel=drinkPanel=false;
            charmLeg=Trip.Leg;
            nightSeat=PendantSeat(nightSeat);
            JumpSheet(6);
        }
        bool CharmAction(string id)
        {
            if(!ReadingNight || nightTab!=6 || !HavePendants) return false;
            if(id=="nightKeyring") { SwitchPendants(); return true; }
            if(!charmPanel || !id.StartsWith("nightPendant",System.StringComparison.Ordinal)) return false;
            if(int.TryParse(id.Substring(12),out int leg) && leg>=1 && leg<=Trip.Leg) {
                charmLeg=leg;
                var note=OpenCharmNote(leg);
                if(note.Seen) nightSeat=note.Owner;
            }
            return true;
        }
        string PendantDetails(CharmNote a)
        {
            string extra=a.Blocked>0?"    방어 "+a.Blocked:a.Overflow>0?"    초과 "+a.Overflow:
                a.Aid>0?"    선회복 +"+a.Aid:"";
            return "기본 "+CallValue(a.Original,a.Raw)+"   ›   "+(a.To<0?"적":"팀")+" 체력 "+
                (a.Left-a.Delta)+" → "+a.Left+extra;
        }
        void CharmPanel()
        {
            InspectSeats();
            int leg=PendantPage,zone=Trip.Zones[leg-1];
            var a=OpenCharmNote(leg);
            var kit=Trip.Kits[nightSeat];
            int ring=Ch.Ring(kit);
            bool won=PreviousWin(leg);
            Paper(46,291,662,551,Milk);
            if(HaveCourt) GearLinks(Ch.Title);
            else {
                ui.Words(Ch.Title,80,304,270,61,32,Ink,Left);
                Button("nightDrinkSwitch","G   리필 컵",338,307,158,56,Aqua,21);
                Button("nightKeyring","Q   옷 조합",507,307,172,56,Sun,21);
            }
            ui.Badge(78,382,202,190,Ink,10);
            ui.Badge(84,388,190,178,Indigo,7);
            CharmPin(zone,179,474,176,feedback==0?0:Mathf.Sin(Clock*3)*7);
            ui.Words("앞 구간   "+C.Stage[Ch.Art(zone)]+(won?"  승리":"  패배"),306,376,371,41,21,DeepSea,Left);
            ui.Words(Ch.Names[zone],304,415,373,55,34,Ink,Left);
            ui.Words(ring<0?"특성 대기":"첫 특성   "+C.Label(kit.Items[4]),306,484,371,38,21,DeepSea,Left);
            ui.Words(ring<0?"아직 미정":C.Family[ring]+"   ·   "+Ch.Engravings[ring],304,523,373,49,25,Berry,Left);
            ui.Box(79,590,598,52,Ink,7);
            ui.Words(Ch.Effects[zone],91,591,574,48,22,Sun);
            ui.Words("X = 실제 할증 피해, 최대 8     ·     각인은 정방향과 뒤집힘에 적용",77,649,602,46,20,Indigo);
            Dashes(80,697,593,Indigo);
            for(int i=1;i<=5;i++) {
                float x=78+(i-1)*121;
                bool known=i<=Trip.Leg;
                var row=known?OpenCharmNote(i):default;
                bool hot=known && Area("nightPendant"+i,x,713,113,99);
                ui.Badge(x,713,113,99,i==leg?Sun:hot?Aqua:known?Indigo:0xd6d9e7,7);
                if(known) CharmPin(Trip.Zones[i-1],x+56,743,61);
                ui.Words((i+1)+"구간"+(row.Seen?" ●":""),x+2,773,109,36,20,i==leg || hot || !known?Ink:Milk);
            }
            Paper(734,291,818,551,Indigo);
            ui.Words((leg+1)+"구간 보스전",772,305,414,60,31,Sun,Left);
            ui.Words("키링 1회당   ·   "+(won?"이전 보스 승리":"이전 보스 패배"),1149,312,356,50,21,Milk,Right);
            for(int i=0;i<Ch.Win.Length;i++) {
                float y=374+i*48;
                bool hit=a.Seen && a.Result==i;
                int hue=CharmHue(i);
                ui.Box(771,y,741,43,hit?hue:Ink,4);
                ui.Words(Ch.FacesText[i],786,y,123,42,21,hit?Ink:hue,Left);
                ui.Words(Ch.Rate(won,i),909,y,151,42,22,hit?Ink:hue,Right);
                string line=i==Ch.Giant?(won?"이전 보스가 적에게 피해 X×3":"이전 보스가 나에게 피해 X×3"):Ch.Rules[i];
                ui.Words(line,1090,y,406,42,20,hit?Ink:Milk,Left);
            }
            Dashes(774,677,733,Slate);
            if(a.Seen) {
                ui.Words(Shorten(NameOf(a.Owner),6)+"   할증 −"+a.Fee+"   ›   "+Ch.FacesText[a.Result]+"     "+CallValue(a.To,a.Delta),
                    776,688,729,61,28,Sun,Left);
                ui.Words(PendantDetails(a),776,751,729,49,22,White,Left);
            } else {
                string text=leg!=Trip.Leg || game.Phase==Phase.Result || Replay?"이 구간에선 울리지 않았어.":
                    Trip.Jingling(game)?"열리는 중   ·   "+Shorten(NameOf(game.Actor),6)+" 할증 −"+(-game.Latest.Delta):
                    "보통 턴에 할증을 맞은 사람의 키링이 울려.";
                ui.Words(text,776,687,723,58,27,Sun,Left);
                ui.Words("금박 제외   ·   살아남고 다음 타격이 비어야 해. 보스전마다 한 번.",776,750,735,48,21,White,Left);
            }
        }
    }
}

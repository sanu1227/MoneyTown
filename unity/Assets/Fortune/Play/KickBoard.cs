using UnityEngine;
using static Sillyeok.Board;
using B=Sillyeok.NightKick;
using C=Sillyeok.NightCatalog;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        bool kickPanel;
        int kickLeg=-1;
        bool HaveShoes => OnNight && Trip.Kicks && B.Available(Trip.Leg);
        bool ShoeStreet => HaveShoes && !Trip.Boss;
        KickNote OpenKickNote(int leg)
        {
            var a=Trip.KickAt(leg);
            return a.Seen && (a.Key!=Trip.Key || game.Phase==Phase.Result ||
                Present>=a.At+HitBeat.Flight)?a:default;
        }
        void KickFocus()
        {
            kickLeg=-1;
            if(!kickPanel || !HaveShoes) return;
            if(Trip.Flying(game)) { nightSeat=game.Actor; return; }
            var a=OpenKickNote(Trip.Leg);
            if(!a.Seen && Trip.Leg==5 && Trip.Boss) a=OpenKickNote(4);
            if(!a.Seen) return;
            kickLeg=a.Leg; nightSeat=a.Owner;
        }
        void SwitchShoes()
        {
            kickPanel=!kickPanel;
            tunePanel=dodgePanel=drinkPanel=charmPanel=false;
            KickFocus();
            JumpSheet(6);
        }
        bool KickAction(string id)
        {
            if(!ReadingNight || nightTab!=6 || !HaveShoes) return false;
            if(id=="nightShoe") { SwitchShoes(); return true; }
            if(!kickPanel) return false;
            if(id=="nightKick4" || id=="nightKick5") {
                int leg=id=="nightKick4"?4:5;
                var ticket=OpenKickNote(leg);
                if(ticket.Seen) { kickLeg=leg; nightSeat=ticket.Owner; }
                return true;
            }
            return false;
        }

        string ShoeState(int leg)
        {
            if(Trip.IsStreetTrial && Trip.Leg!=leg) return "연습 밖";
            if(Trip.Leg<leg) return "도착 전";
            if(Trip.Leg>leg || Trip.Boss || game.Phase==Phase.Result) return "발동 없음";
            return Trip.Flying(game) || Trip.KickAt(leg).Seen?"비행 중":"기회 남음";
        }
        void ShoeSheet()
        {
            InspectSeats();
            var k=Trip.Kits[nightSeat];
            int id=B.Id(k),department=B.Dept(id);
            KickNote a=kickLeg<0?default:OpenKickNote(kickLeg);
            if(a.Seen && a.Owner!=nightSeat) a=default;
            Paper(46,291,662,551,Milk);
            GearLinks(B.Title);
            ui.Badge(77,381,194,169,Ink,10);
            ui.Badge(82,386,184,159,Indigo,7);
            float bob=feedback>0?Mathf.Sin(Clock*4):0;
            ui.KickBoot(id,173,462+bob*5,167,-10+bob*6);
            ui.Words(B.Label(id),296,376,374,58,32,Ink,Left);
            ui.Words("특성 3     "+C.Label(k.Items[6]),298,441,374,43,21,DeepSea,Left);
            ui.Words(NightWork.Dept[department]+"    ·    "+B.Paths[department],298,484,374,51,25,Berry,Left);
            ui.Box(77,566,601,74,Ink,7);
            ui.Words("위력 X    "+B.PowerText[B.Shoe(id)],89,566,574,40,22,Sun);
            ui.Words("X는 1~8    ·    첫 타는 쓰러뜨린 적에게 들어간 피해",89,603,574,35,18,Milk);
            for(int leg=B.FirstLeg;leg<B.FirstLeg+B.Legs;leg++) {
                float x=77+306*(leg-B.FirstLeg);
                var b=OpenKickNote(leg);
                bool hot=b.Seen && Area("nightKick"+leg,x,656,295,155);
                bool active=b.Seen && a.Seen && b.Leg==a.Leg;
                ui.Box(x,656,295,155,hot?Aqua:active?Sun:Ink,8);
                ui.Box(x+5,661,285,145,Indigo,6);
                string summary=b.Seen?Shorten(NameOf(b.Owner),6):ShoeState(leg);
                ui.Words((leg+1)+"구간    ·    "+summary,x+8,662,278,45,20,active?Sun:White);
                if(!b.Seen) {
                    ui.Words(C.Zone[Trip.Zones[leg]],x+15,716,264,67,22,Slate);
                    continue;
                }
                ui.KickBoot(b.Id,x+57,750,95,-11);
                ui.Words(B.Distance[b.Result]+"   ›",x+110,711,166,43,24,KickTint(b.Result),Left);
                ui.Words(CallValue(b.To,b.Delta),x+110,755,166,39,21,Milk,Left);
            }
            Paper(734,291,818,551,Indigo);
            ui.Words(a.Seen?(a.Leg+1)+"구간   ·   "+a.Turn+"턴":"신발이 날아갈 때",771,304,404,54,29,Sun,Left);
            ui.Words(a.Seen?"첫 타 −"+a.Hit+"    ›    위력 "+B.Power(id,a.Turn,a.Fallen,a.Hit):
                NightWork.Dept[department]+" 착지 확률",1129,309,382,49,22,Aqua,Right);
            for(int i=0;i<B.Outcomes;i++) {
                float y=366+i*44;
                bool hit=a.Seen && a.Result==i;
                int hue=KickTint(i),color=hit?Ink:hue;
                ui.Box(770,y,743,39,hit?hue:Ink,4);
                ui.Words(B.Distance[i],783,y,91,39,19,color,Left);
                ui.Words(B.Outcome(id,i),871,y,142,39,20,hit?Ink:White,Left);
                ui.Words(B.Rate(id,i),1011,y,139,39,20,color,Right);
                ui.Words(B.Rule(id,i),1168,y,331,39,19,hit?Ink:Milk,Left);
            }
            Dashes(774,685,733,Slate);
            if(a.Seen) {
                ui.Words(a.Fallen+"번 적 퇴장   ›   "+KickName(a)+"     "+KickScore(a),776,690,728,48,24,Sun,Left);
                ui.Words(KickInfo(a),776,737,731,41,22,White,Left);
            } else {
                bool live=Trip.Flying(game) && game.Actor==nightSeat;
                ui.Words(live?"날아간다!   닿으면 결과 공개":"5·6구간 일반전에서 적을 단독 기본기로 쓰러뜨리면 발동",776,690,728,46,22,Sun,Left);
                ui.Words("구간당 한 번   ·   적이 남은 보통 턴만   ·   금박, 탑승, 추가타 제외",776,735,731,39,20,White,Left);
            }
            ui.Words("1~"+game.Count+"   직원 전환       ·       E   옷 조합",776,779,729,42,20,Slate,Left);
        }
    }
}

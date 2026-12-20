using UnityEngine;
using static Sillyeok.Board;
using C=Sillyeok.NightCatalog;
using B=Sillyeok.NightBonus;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        int billLeg=-1;

        // The combat state is confirmed before the flying bag lands on screen.
        // Even if F8 is pressed in those two ticks, do not spoil the draw.
        BonusNote OpenBill(int leg)
        {
            var a=Trip.BonusAt(leg);
            return a.Seen && (game.Phase==Phase.Result || leg!=Trip.Leg ||
                Present>=a.At+HitBeat.Flight)?a:default;
        }

        BonusNote ReceiptFor(int seat)
        {
            if(billLeg>=3) {
                var a=OpenBill(billLeg);
                if(a.Seen && a.Owner==seat) return a;
            }
            for(int i=5;i>=3;i--) {
                var a=OpenBill(i);
                if(a.Seen && a.Owner==seat) return a;
            }
            return default;
        }

        bool BillAction(string id)
        {
            if(!OnNight || !ReadingNight || nightTab!=6 || !Trip.Bonuses ||
                !id.StartsWith("nightBill",System.StringComparison.Ordinal)) return false;
            if(int.TryParse(id.Substring(9),out int leg) && leg>=3 && leg<=5) {
                var a=OpenBill(leg);
                if(a.Seen) { SeatInSheet(a.Owner); billLeg=leg; }
            }
            return true;
        }

        void BillRow()
        {
            var chosen=ReceiptFor(nightSeat);
            for(int leg=3;leg<=5;leg++) {
                var a=OpenBill(leg);
                float x=74+(leg-3)*205;
                bool hot=Area("nightBill"+leg,x,731,193,85,a.Seen);
                bool on=a.Seen && chosen.Seen && a.Leg==chosen.Leg;
                int hue=on || hot?Sun:Ink;
                ui.Box(x,731,193,85,hue,7);
                if(a.Seen) {
                    ui.LuckyBag(a.Id,x+29,773,57,on?1:0,4);
                    ui.Words((leg+1)+"구역    "+(a.Owner+1)+"P",x+57,735,129,36,20,on||hot?Ink:Aqua);
                    ui.Words(B.Result(a.Id,a.Result),x+54,771,132,39,20,on||hot?Indigo:White);
                } else {
                    bool passed=Trip.Key>leg*4+3 || Trip.Key==leg*4+3 && (Replay || game.Phase==Phase.Result);
                    ui.Words((leg+1)+"구역   "+(Trip.IsRehearsal && leg!=Trip.Leg?"연습 제외":passed?"미발동":"대기"),x+4,734,185,80,20,Slate);
                }
            }
        }

        void BonusPanel(NightKit k,int id)
        {
            var a=ReceiptFor(nightSeat);
            int odd=B.Place(id);
            int dept=B.Pair(id),part=B.Extra(id);
            ui.LuckyBag(id,818,377,124,a.Seen?1:0,7);
            ui.Words("2+1 사은품    "+(id+1).ToString("00")+" / 48",896,313,383,45,22,Aqua,Left);
            ui.Words(B.Label(id),895,349,373,75,38,Sun,Left);
            ui.Words(C.Suit[k.Suit]+"  2세트",1228,314,274,47,22,Milk,Right);
            ui.Words(C.Two[k.Suit],1232,358,270,59,20,White,Right);
            string plan=B.TargetNames[dept]+"   ·   "+B.Effects[part]+(part>=2?"  (최대 5)":"");
            ui.Words(plan,778,425,712,50,25,White,Left);
            void Rate(int result,int row,float x,float width,string label) {
                float y=489+row*54;
                int color=BonusHue(result);
                ui.Box(x,y,width,47,Ink,5);
                ui.Words(label,x+11,y+1,width-113,43,19,Milk,Left);
                ui.Words(B.Rate(result),x+width-110,y+1,98,43,20,color,Right);
            }
            Rate(B.Plain,0,777,343,"정상 배송");
            Rate(B.Exchange,0,1130,370,B.Places[odd]+"  ·  "+B.Changes[odd]);
            Rate(B.Wholesale,1,777,343,"도매가   ×10");
            Rate(B.Sellout,1,1130,370,"재고 정리   보스 -100");
            Rate(B.Refund,2,1130,370,"전액 환불   보스 +100");
            ui.Words("4~6구역 보스마다 팀 1회",777,598,343,44,20,Aqua,Left);
            Dashes(777,654,722,Slate);
            if(a.Seen) {
                ui.Words((a.Leg+1)+"구역  "+a.Turn+"턴    "+BonusRate(a),
                    777,656,719,47,22,BonusHue(a.Result),Left);
                GearReceipt(0,777,"무기",BillValue(a.Anchor,a.Change),705);
                GearReceipt(1,1024,"추첨",BillValue(a.Original,a.Raw),705);
                GearReceipt(2,1271,"적용",BillValue(a.To,a.Delta),705);
            } else {
                var paid=OpenBill(Trip.Leg);
                string hint=Trip.Wrapping(game) && game.Actor==nightSeat?"사은품을 열고 있어.":
                    paid.Seen?"이번 보스 사은품은 "+NameOf(paid.Owner)+"에게 갔어.":Trip.IsRehearsal?"이번 연습에서는 마지막 보스만 상대해.":
                    "조건을 먼저 채운 한 명이 사은품을 열어.";
                ui.Words(hint,778,662,722,48,24,Sun,Left);
                ui.Words("일반 표에서 무기로 체력을 바꾸고 전투가 계속되면 개봉해.\n합작·개조·환승·특별 표는 제외. 뽑힌 뒤에도 방어가 적용돼.",
                    778,708,717,104,21,Milk,Left);
            }
        }

        string BillValue(int target,int delta) =>
            (target<0?"보스":NameOf(target))+"  "+(delta>0?"+":"")+delta;
    }
}

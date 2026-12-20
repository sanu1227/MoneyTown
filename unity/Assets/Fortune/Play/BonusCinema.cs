using UnityEngine;
using static Sillyeok.Board;
using C=Sillyeok.NightCatalog;
using B=Sillyeok.NightBonus;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        void CinemaBonuses()
        {
            for(int i=0;i<7;i++) {
                string label=i==6?"교환과 대박":B.Places[i/2]+(i%2==0?"  1~8":"  9~16");
                Button("turnFilmArea"+i,label,56+214*i,151,201,62,i==district?Sun:Milk,23);
            }
            for(int i=0;i<8;i++) {
                int item=district*8+i,index=TurnSample.BonusStart+item;
                int id=TurnSample.BonusItem(item),result=TurnSample.BonusOutcome(item);
                float x=55+375*(i%4),y=233+296*(i/4);
                bool hot=Area("turnFilmPick"+index,x,y,357,278);
                int accent=BonusHue(result);
                Paper(x,y,357,278,hot?Sun:Milk,11);
                ui.Box(x+6,y+6,345,119,Ink,6);
                ui.Box(x+9,y+9,339,110,Indigo,5);
                int zone=TurnSample.Venue(index),who=TurnSample.Performer(index);
                ui.Portrait(true,who,x+10,y+12,106,false);
                ui.Box(x+109,y+25,122,69,Ink,5);
                ui.Words(Roster.Names[who],x+112,y+25,116,38,23,White);
                ui.Words(B.Places[B.Place(id)]+"만 달라",x+110,y+61,120,28,17,Aqua);
                float lift=hot && feedback>0?.5f+Mathf.Sin(Clock*8)*.5f:0;
                ui.LuckyBag(id,x+287,y+64,120+9*lift,lift,-9+lift*6);
                ui.Words(B.Label(id),x+19,y+130,316,50,29,Ink);
                ui.Words(B.TargetNames[B.Pair(id)]+"  ·  "+B.Effects[B.Extra(id)],x+15,y+174,326,38,21,Indigo);
                ui.Box(x+16,y+216,325,47,Ink,7);
                ui.Words(hot?C.Zone[zone]+"   ›":B.Result(id,result),x+28,y+216,176,47,20,hot?White:accent,Left);
                ui.Words(B.Rate(result),x+206,y+216,119,47,23,accent,Right);
            }
        }

        void BonusResult()
        {
            var a=Trip.BonusAt(Trip.Leg);
            if(!a.Seen) return;
            int who=a.Owner;
            ui.Box(246,99,1107,144,Ink,8);
            ui.LuckyBag(a.Id,347,159,148,1,-7);
            ui.Words(B.Label(a.Id),432,116,442,71,38,Sun,Left);
            ui.Words(BonusRate(a),837,126,449,59,28,BonusHue(a.Result),Right);
            ui.Words(NameOf(who)+"   "+BonusTalk(a),435,181,852,51,25,White,Left);
            var kit=Trip.Kits[who];
            for(int j=0;j<3;j++) {
                float x=294+344*j;
                int part=kit.Items[7+j];
                bool odd=j==B.Place(a.Id);
                ui.Box(x,258,318,121,odd?Sun:0xe0daf8,8);
                ItemIcon(part,x+57,321,90,false,j*9-9);
                ui.Words(C.Label(part),x+114,273,191,46,22,Ink,Left);
                ui.Words(odd?B.Extras[j]:"두 개 한 세트",x+114,319,191,43,20,Indigo,Left);
                string title=j==0?"무기":j==1?"추첨":"적용";
                string change=j==0?BillValue(a.Anchor,a.Change):j==1?BillValue(a.Original,a.Raw):BillValue(a.To,a.Delta);
                ui.Box(x,395,318,104,j==2?Ink:Indigo,9);
                ui.Words(title,x+8,400,302,36,20,j==2?Sun:Aqua);
                ui.Words(change,x+12,439,294,51,29,Milk);
            }
            string reason=a.To!=a.Original?"다른 쪽으로 이동   /   ":a.Blocked>0?"방어 발동   /   ":
                a.Overflow>0?"초과 회복 "+a.Overflow+"   /   ":a.Raw<0 && a.Left==0?"마지막 한 방   /   ":"";
            ui.Words(reason+(a.To<0?"보스":"팀")+" 체력    "+a.Prior+" → "+a.Left+
                (a.Aid>0?"    ·    직전 회복 +"+a.Aid:""),300,508,997,55,26,Berry);
            Dashes(299,571,998,Indigo);
            ui.Words("한 턴 합계      팀 "+sample.Team+" → "+game.Team+"      적 "+sample.Enemy+" → "+game.Enemy,
                301,590,722,66,24,Indigo,Left);
            Button("nightMix","F8   영수증",1054,591,244,63,Aqua,22);
        }
    }
}

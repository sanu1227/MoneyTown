using UnityEngine;
using static Sillyeok.Board;
using C=Sillyeok.NightCatalog;
using Bag=Sillyeok.NightCarry;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        void CinemaCases()
        {
            for(int i=0;i<5;i++) Button("turnFilmArea"+i,(i+1)+"   "+C.Section[i],
                58+299*i,154,287,65,district==i?ParcelPaint[i]:Indigo,23);
            int paint=ParcelPaint[district];
            ui.Box(54,236,1489,76,Ink,10);
            ui.Words("특급 개봉   /   12.5%",83,239,377,64,27,paint,Left);
            ui.Words(Bag.Burst[district]+"    ·    "+Bag.Bonus[district],452,238,1058,66,27,White,Right);
            for(int i=0;i<5;i++) {
                float x=59+299*i;
                int z=5*district+i,index=TurnSample.CarryStart+z,hero=TurnSample.Performer(index);
                bool hot=Area("turnFilmPick"+index,x,338,280,453);
                float y=hot?329:338;
                if(hot) ui.Box(x-6,y-5,292,467,Aqua,10);
                Paper(x,y,280,453,hot?White:Milk,8);
                ui.Box(x+11,y+10,258,63,Ink,6);
                ui.Words(C.Zone[z],x+21,y+11,239,58,23,paint);
                ui.Oval(x+140,y+166,168,168,paint);
                ui.Oval(x+140,y+233,178,30,Indigo,0,.25f);
                Trunk(ui,new Vector2(x+140,y+164),z,151,i%2==0?9:-7);
                ui.Words(Bag.Names[z],x+12,y+245,255,65,28,Ink);
                ui.Words("도착    "+C.Zone[TurnSample.Venue(index)],x+10,y+300,260,42,19,Indigo);
                ui.Box(x+13,y+354,254,82,hot?Sun:paint,8);
                ui.Portrait(true,hero,x+15,y+353,84,false);
                ui.Words(Roster.Names[hero]+"   개봉  ›",x+99,y+352,163,82,22,Ink);
            }
        }

        void CaseResult()
        {
            var n=Trip;
            var p=n.Incoming;
            int z=n.Origin,leg=n.Leg-1,kind=Bag.Kind(p.Face);
            int color=ParcelPaint[leg], one=p.Sender,two=p.Opener;
            int a=Bag.Aim(n.Kits[one]),b=Bag.Effect(n.Kits[two]);
            ui.Box(262,117,1074,123,Ink,10);
            Trunk(ui,new Vector2(341,178),z,112,-8);
            ui.Words(Bag.Names[z]+"    /    "+Bag.Stamp(z,p.Face),422,119,705,68,35,color,Left);
            ui.Words(C.Zone[z]+"   →   "+C.Zone[n.Zone],424,179,718,49,23,White,Left);
            ui.Words(Bag.Rates[kind],1064,129,232,76,33,Aqua,Right);
            for(int i=0;i<2;i++) {
                int seat=i==0?one:two;
                float x=295+i*517;
                ui.Box(x,259,490,114,DeptColor[i==0?a:b],7);
                ui.Portrait(!p.Trouble || i==0,game.Players[seat].Hero,x+6,262,111,false);
                ui.Words((i==0?"보낸 직원    ":"받은 직원    ")+EmployeeName(seat),x+127,259,345,51,22,Indigo,Left);
                ui.Words((i==0?"기질  ›  "+Bag.Address[a]:"보조  ›  "+Bag.Filling[b]),x+127,308,346,57,26,Ink,Left);
            }
            int bonus=NightStunt.Bonus(z,n.Kits[two]);
            string power="기본 1  +  부업 "+n.Earned(leg)+"  +  승리 "+n.WinnerAt(leg*4+3)+"  +  합작 "+
                Bag.RankAt(n.Kits[two],p.Key)+"  +  출발지 "+bonus+"   =   위력 "+Bag.Power(n,leg,two,p.Key);
            ui.Words(power,298,384,1002,54,23,Indigo);
            ui.Box(299,447,999,89,Ink,8);
            ui.Words("추첨   "+CaseChange(p.Aim,p.Raw),328,454,424,70,30,White);
            ui.Words("→",752,450,95,75,39,Milk);
            ui.Words("실제   "+CaseChange(p.To,p.Delta),851,456,422,67,33,p.Trouble?Coral:Aqua);
            ui.Words("한 턴 합계     팀 "+sample.Team+" → "+game.Team+"      적 "+sample.Enemy+" → "+game.Enemy,
                297,562,490,80,21,Indigo,Left);
            Button("turnCut","F5  주요 장면",795,569,226,68,Aqua,22);
            Button("nightCarry","F10  인계 대장",1039,569,256,68,Sun,21);
        }
    }
}

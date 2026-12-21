using UnityEngine;
using static Sillyeok.Board;
using C=Sillyeok.NightCatalog;
using F=Sillyeok.NightFizz;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        void CinemaDrinks()
        {
            if(cupList) {
                for(int i=0;i<8;i++) Button("turnFilmArea"+i,"맛  "+(i*2+1)+"·"+(i*2+2),
                    55+144*i,151,134,62,i==district?Sun:Milk,22);
            } else for(int i=0;i<3;i++) {
                string title=i==0?"오늘의 맛   1~8":i==1?"오늘의 맛   9~16":"컵과 대형 사고";
                Button("turnFilmArea"+i,title,55+388*i,151,373,62,i==district?Sun:Milk,24);
            }
            ui.Words("리필 1회 기준   /   F8  내 컵",1210,152,330,60,22,Aqua,Right);
            for(int i=0;i<8;i++) {
                int item=district*8+i,index=CurrentReel.Start+item;
                int id=cupList?item:TurnSample.OrderId(item),result=cupList?F.Lid:TurnSample.FlavorRoll(item);
                int hero=TurnSample.Performer(index),hue=SodaHue(result);
                float x=55+375*(i%4),y=233+296*(i/4);
                bool hot=Area("turnFilmPick"+index,x,y,357,278);
                bool rare=result>=F.Fountain;
                Paper(x,y,357,278,hot?Sun:Milk,11);
                ui.Box(x+6,y+6,345,131,Ink,6);
                ui.Box(x+11,y+11,335,121,rare?result==F.Rupture?0x701c41:0x014c69:Indigo,5);
                ui.Oval(x+78,y+69,109,109,rare?hue:0x414788);
                ui.Oval(x+78,y+114,101,13,Ink);
                float pop=hot && feedback>0?.5f+.5f*Mathf.Sin(Clock*8):0;
                ui.SodaCup(id,x+78,y+68-pop*5,122+9*pop,pop,9-pop*13);
                ui.Portrait(result!=F.Rupture,hero,x+140,y+12,65,false);
                ui.Words(Roster.Names[hero],x+211,y+17,123,48,23,Milk,Left);
                ui.Box(x+146,y+79,184,41,Ink,6);
                ui.Words(F.Cups[F.Cup(id)],x+151,y+79,174,39,21,hue);
                string label=cupList?F.Label(id):item==20?"얼음만 한 컵":item==21?"얼음 방어":SodaName(id,result);
                ui.Words(label,x+15,y+137,328,48,29,Ink);
                string line=hot?C.Zone[TurnSample.Venue(index)]+"   ·   한 턴 보기   ›":
                    result==F.Regular?F.Effects[F.Flavor(id)]:F.Rule(id,result);
                ui.Words(line,x+10,y+182,337,37,20,Indigo);
                ui.Box(x+15,y+222,327,43,Ink,6);
                string sub=cupList?F.Lids[F.Cup(id)]:result==F.Regular?C.Family[F.Flavor(id)]:result==F.Lid?"컵 발동":rare?"100만 분의 1":"얼음만 가득";
                ui.Words(sub,x+27,y+221,173,44,20,hue,Left);
                ui.Words(F.Rate(result),x+194,y+221,137,44,23,hue,Right);
            }
        }

        void DrinkResult()
        {
            var a=Trip.DrinkAt(Trip.Leg);
            if(!a.Seen) return;
            int owner=a.Owner;
            bool good=a.Delta==0?a.Gain>=0:(a.To<0)==(a.Delta<0);
            int hue=SodaHue(a.Result);
            ui.Box(246,99,1107,144,Ink,8);
            ui.SodaCup(a.Id,345,165,146,1,9);
            ui.Words(SodaName(a.Id,a.Result),431,111,493,76,41,Sun,Left);
            ui.Words("리필 시   "+F.Rate(a.Result),933,119,362,64,29,hue,Right);
            ui.Words(NameOf(owner)+"   "+Sip(a),434,179,852,50,25,White,Left);
            ui.Box(296,263,475,147,Indigo,9);
            ui.Portrait(false,game.Players[owner].Hero,300,270,136,false);
            ui.Words(a.Anchor<0?"적 체력 가득":"팀 체력 가득",443,275,304,53,25,Milk,Left);
            ui.Words("회복 "+a.Waste+" 초과",443,328,289,62,31,Sun,Left);
            ui.Words("›",772,269,55,118,53,Berry);
            ui.Box(829,263,475,147,Indigo,9);
            ui.Words(CallValue(a.To,a.Delta),860,270,410,72,37,good?Aqua:Coral,Left);
            ui.Words("합동기  "+a.Energy+" → "+(a.Energy+a.Gain)+"    /    X = "+Mathf.Min(F.Limit,a.Waste),
                861,344,417,51,23,Milk,Left);
            ui.Words(F.Label(a.Id)+"   ×   "+F.Cups[F.Cup(a.Id)]+"     /     "+F.Rule(a.Id,a.Result),
                295,417,1005,57,24,Indigo);
            string target=a.To<0?StreetTarget(a.Unit-1):NameOf(a.To)+"  ·  팀";
            string extra=a.Spill>0?"   ·   "+a.Spill+"마리도 −1씩":a.Overflow>0?"   ·   초과 회복 "+a.Overflow:
                a.Blocked>0?"   ·   방어 "+a.Blocked:a.Aid>0?"   ·   먼저 회복 +"+a.Aid:"";
            ui.Words("추첨   "+CallValue(a.Original,a.Raw)+"     ›     "+target+" 체력   "+
                (a.Left-a.Delta-a.Spill)+" → "+a.Left+extra,295,473,1005,66,27,Berry);
            Dashes(299,557,998,Indigo);
            ui.Words("한 턴 합계      팀 "+sample.Team+" → "+game.Team+"      적 "+sample.Enemy+" → "+game.Enemy,
                301,586,722,66,24,Indigo,Left);
            Button("nightMix","F8   리필 기록",1054,586,244,63,Aqua,22);
        }
    }
}

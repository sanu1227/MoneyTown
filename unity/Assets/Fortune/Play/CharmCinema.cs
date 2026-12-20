using UnityEngine;
using static Sillyeok.Board;
using Ch=Sillyeok.NightCharm;
using C=Sillyeok.NightCatalog;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        static readonly string[] CharmTrays={"기념품   1 ~ 8","기념품   9 ~ 16","기념품   17 ~ 24","마지막 하나와 사고들"};
        void CinemaCharms()
        {
            for(int i=0;i<4;i++)
                Button("turnFilmArea"+i,CharmTrays[i],55+375*i,151,357,62,i==district?Sun:Milk,24);
            for(int i=0;i<8;i++) {
                int item=district*8+i,index=TurnSample.CharmStart+item;
                int hero=TurnSample.Performer(index),zone=TurnSample.Pendant(item);
                int ring=TurnSample.Clasp(item),face=TurnSample.CharmFace(item);
                bool won=TurnSample.WonCharm(item);
                int hue=CharmHue(face);
                float x=55+375*(i%4),y=233+296*(i/4);
                bool hot=Area("turnFilmPick"+index,x,y,357,278);
                Paper(x,y,357,278,hot?Sun:Milk,10);
                ui.Box(x+7,y+6,343,132,Ink,6);
                ui.Box(x+12,y+11,333,122,face==Ch.Overtime?0x751b43:face>=Ch.Giant?0x054c6b:Indigo,4);
                float t=hot && feedback>0?Mathf.Sin(Clock*7):0;
                ui.Oval(x+78,y+119,106,12,Ink);
                CharmPin(zone,x+78+4*t,y+67,122,7-14*t);
                ui.Portrait(face!=Ch.Overtime && item!=26,hero,x+143,y+13,65,false);
                ui.Words(Roster.Names[hero],x+214,y+16,119,51,23,Milk,Left);
                ui.Box(x+146,y+80,182,40,Ink,6);
                ui.Words(C.Stage[Ch.Art(zone)],x+151,y+80,172,40,20,hue);
                ui.Words(face==Ch.Forward?Ch.Names[zone]:item==25?"적 체력 충전":item==26?"나한테 왜 그래":
                    item==28?"보스 대 보스":item==29?"뒤끝 있는 보스":Ch.FacesText[face],x+13,y+138,331,47,29,Ink);
                string line=hot?C.Zone[TurnSample.Venue(index)]+"  ·  한 턴 보기   ›":
                    face==Ch.Forward?C.Family[ring]+"   ·   "+Ch.Engravings[ring]:
                    face==Ch.Giant?(won?"지난 보스가 도와줘!":"지난 보스의 복수!"):Ch.Rules[face];
                ui.Words(line,x+11,y+181,335,39,21,Indigo);
                ui.Box(x+15,y+222,327,43,Ink,6);
                ui.Words(Ch.FacesText[face],x+30,y+222,147,42,21,hue,Left);
                ui.Words(Ch.Rate(won,face),x+177,y+222,148,42,22,White,Right);
            }
        }
        void CharmResult()
        {
            var a=Trip.CharmAt(Trip.Leg);
            if(!a.Seen) return;
            int owner=a.Owner;
            bool good=a.Delta==0 || (a.To<0)==(a.Delta<0);
            int hue=CharmHue(a.Result);
            ui.Box(246,99,1107,144,Ink,8);
            CharmPin(a.Zone,344,166,145,9);
            ui.Words(CharmName(a),433,109,491,75,41,Sun,Left);
            ui.Words("키링 발동 시   "+CharmRate(a),918,119,379,64,28,hue,Right);
            ui.Words(NameOf(owner)+"   "+CharmLine(a),436,179,853,51,25,White,Left);
            ui.Box(296,263,475,147,Indigo,9);
            ui.Portrait(false,game.Players[owner].Hero,300,270,136,false);
            ui.Words(Ch.Names[a.Zone]+"   ×   "+C.Family[a.Ring],443,275,304,53,23,Milk,Left);
            ui.Words("할증 −"+a.Fee+"    X = "+Mathf.Min(Ch.MaxFee,a.Fee),443,327,298,62,30,Sun,Left);
            ui.Words("›",772,269,55,118,53,Berry);
            ui.Box(829,263,475,147,Indigo,9);
            ui.Words(CallValue(a.To,a.Delta),858,270,411,72,36,good?Aqua:Coral,Left);
            ui.Words(Ch.FacesText[a.Result]+"   ·   "+(PreviousWin(a.Leg)?"지난 구간 승리":"지난 구간 패배"),861,344,418,51,23,Milk,Left);
            string effect=a.Result<=Ch.Reverse?Ch.Effects[a.Zone]+"    /    "+Ch.Engravings[a.Ring]:Ch.Rules[a.Result];
            ui.Words(effect,295,419,1007,53,24,Indigo);
            ui.Words(PendantDetails(a),295,475,1007,63,28,Berry);
            Dashes(299,557,998,Indigo);
            ui.Words("한 턴 합계      팀 "+sample.Team+" → "+game.Team+"      적 "+sample.Enemy+" → "+game.Enemy,
                301,586,722,66,24,Indigo,Left);
            Button("nightMix","F8   키링 기록",1054,586,244,63,Aqua,22);
        }
    }
}

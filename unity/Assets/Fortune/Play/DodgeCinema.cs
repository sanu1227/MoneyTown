using UnityEngine;
using static Sillyeok.Board;
using D=Sillyeok.NightDodge;
using S=Sillyeok.TurnSample;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        static readonly string[] CourtPairs={
            "폭죽 · 문어","철갑 · 수박","주먹 · 쌍둥이","번개 · 알람",
            "잔돈 · 미러볼","주사위 · 단체","눈 · 나사","비치볼 · 만두","벽과 대형 사고"
        };

        void CinemaDodge()
        {
            for(int i=0;i<CourtPairs.Length;i++)
                Button("turnFilmArea"+i,CourtPairs[i],56+i*166,150,157,62,i==district?Sun:Milk,20);
            for(int i=0;i<8;i++) {
                int item=8*district+i,index=S.DodgeStart+item;
                int pitcher=S.Thrower(item),catcher=S.Performer(index);
                int id=S.CourtId(item),face=S.CourtFace(item),coat=D.Coat(id);
                int hue=ThrowHue(face);
                float x=55+375*(i%4),y=233+296*(i/4);
                bool hot=Area("turnFilmPick"+index,x,y,357,278);
                Paper(x,y,357,278,hot?Sun:Milk,10);
                int bg=face==D.Meteor?0x852848:face==D.Moon?0x046485:Indigo;
                ui.Box(x+7,y+7,343,127,Ink,7);
                ui.Box(x+12,y+12,333,117,bg,5);
                float hop=hot && feedback>0?Mathf.Abs(Mathf.Sin(Clock*5)):0;
                ui.Portrait(false,pitcher,x+21,y+17,81,false);
                ui.Portrait(true,catcher,x+250,y+17,81,false);
                ui.Box(x+99,y+58,154,6,Ink,0);
                ui.Box(x+99,y+59,154,3,Milk);
                ui.Oval(x+171,y+112,95-18*hop,14,Ink);
                ui.CourtBall(id,x+172,y+65-11*hop,124+10*hop,6-14*hop);
                ui.Words(Roster.Names[pitcher],x+18,y+94,92,34,20,Milk);
                ui.Words(Roster.Names[catcher],x+243,y+94,96,34,20,Aqua);
                string title=face==D.Return?D.Label(id):face==D.Bank?D.Throws[coat]:D.Names[face];
                string line=face>=D.Ref?D.Rules[face]:NightWork.Dept[coat]+"   ·   "+(face==D.Bank?D.Label(id):D.Throws[coat]);
                ui.Words(title,x+16,y+134,325,49,29,Ink);
                ui.Words(hot?NightCatalog.Zone[S.Venue(index)]+"    ·    한 턴 보기   ›":line,x+13,y+181,331,38,21,Indigo);
                ui.Box(x+15,y+222,327,43,Ink,6);
                ui.Words(face==D.Return?(D.Match(id)?"같은 부서":"다른 부서"):face==D.Bank?"벽 맞고":"피구 한 번에",
                    x+29,y+222,156,42,20,hue,Left);
                ui.Words(D.Rate(face,D.Match(id)),x+184,y+222,142,42,22,White,Right);
            }
        }
        void DodgeResult()
        {
            var a=Trip.DodgeAt(Trip.Leg);
            if(!a.Seen) return;
            bool good=a.Delta==0 || (a.To<0)==(a.Delta<0);
            int id=a.Id,hue=ThrowHue(a.Result);
            ui.Box(246,99,1107,144,Ink,8);
            ui.CourtBall(id,343,169,146,-7);
            ui.Words(DodgeName(a),434,108,507,74,41,Sun,Left);
            ui.Words("피구 한 번에   "+DodgeRate(a),909,119,386,63,28,hue,Right);
            ui.Words(Shorten(NameOf(a.Owner),7)+"   "+DodgeLine(a),437,179,853,51,25,White,Left);
            ui.Box(296,263,475,147,Indigo,9);
            ui.Portrait(false,game.Players[a.Pitcher].Hero,300,270,136,false);
            ui.Words(Shorten(NameOf(a.Pitcher),6)+"   ·   "+D.Label(id),442,275,303,52,23,Milk,Left);
            ui.Words("첫 타     "+CallValue(a.Owner,a.Change),443,328,308,61,30,Sun,Left);
            ui.Words("›",772,269,55,118,53,Berry);
            ui.Box(829,263,475,147,Indigo,9);
            ui.Portrait(good,game.Players[a.Owner].Hero,832,270,136,false);
            ui.Words(Shorten(NameOf(a.Owner),6)+"   ·   "+NightWork.Dept[D.Coat(id)],978,275,301,52,23,Milk,Left);
            ui.Words(CallValue(a.To,a.Delta),978,328,301,61,32,good?Aqua:Coral,Left);
            string extras=a.ShieldGain>0 && a.Result!=D.Meteor?"   ·   방어막 합계 +"+a.ShieldGain:"";
            ui.Words((a.Result==D.Return?D.Detail(id):D.Rules[a.Result])+extras,295,420,1008,52,24,Indigo);
            ui.Words(ThrowDetails(a),295,476,1008,62,27,Berry);
            Dashes(299,557,998,Indigo);
            ui.Words("한 턴 합계      팀 "+sample.Team+" → "+game.Team+"      적 "+sample.Enemy+" → "+game.Enemy,
                301,586,722,66,24,Indigo,Left);
            Button("nightMix","F8   피구 기록",1054,586,244,63,Aqua,22);
        }
    }
}

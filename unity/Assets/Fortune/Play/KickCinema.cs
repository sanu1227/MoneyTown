using UnityEngine;
using static Sillyeok.Board;
using B=Sillyeok.NightKick;
using S=Sillyeok.TurnSample;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        static readonly string[] ShoePairs={
            "점화 · 태엽","완충 · 간호","고무 · 카본","절연 · 막차","반품 · 탭",
            "짝짝이 · 삼각","얼음 · 접착","풍선 · 방지","발등 · 매점","장거리 슛"
        };
        static int ShoeBackdrop(int id)
        {
            switch(B.Dept(id)) {
                case 0:return 0x8f3952;
                case 1:return 0x146776;
                case 2:return 0x663989;
                default:return 0x874933;
            }
        }
        void CinemaKick()
        {
            for(int i=0;i<ShoePairs.Length;i++)
                Button("turnFilmArea"+i,ShoePairs[i],55+i*149.8f,150,141,62,i==district?Sun:Milk,20);
            for(int i=0;i<8;i++) {
                int item=8*district+i,index=S.KickStart+item;
                int id=S.KickId(item),face=S.KickFace(item),hue=KickTint(face);
                int owner=S.Performer(index);
                float x=55+375*(i%4),y=233+296*(i/4);
                bool hot=Area("turnFilmPick"+index,x,y,357,278);
                Paper(x,y,357,278,hot?Sun:Milk,10);
                ui.Box(x+7,y+7,343,127,Ink,7);
                ui.Box(x+12,y+12,333,117,ShoeBackdrop(id),5);
                float hop=hot && feedback>0?Mathf.Abs(Mathf.Sin(Clock*5)):0;
                ui.Portrait(face!=B.Toe && face!=B.Rider && face!=B.Lost,owner,x+21,y+14,82,false);
                ui.Words(Roster.Names[owner],x+14,y+91,95,35,20,Milk);
                for(int k=0;k<3;k++) {
                    float x0=x+107+(k%2)*20;
                    ui.Line(new Vector2(x0,y+65+k*17),new Vector2(x0+56,y+52+k*17),4,Sun);
                }
                ui.Oval(x+193,y+115,99-17*hop,11,Ink);
                ui.KickBoot(id,x+185+15*hop,y+68-8*hop,145,-12-16*hop);
                ui.Badge(x+247,y+22,89,37,Ink,6);
                ui.Words(B.Distance[face],x+249,y+21,85,38,19,hue);
                ui.Words(Plus(S.KickForce(item)),x+248,y+62,86,56,31,Milk);
                string title=face==B.Aisle?B.Label(id):B.Outcome(id,face);
                string line=face==B.Aisle?NightWork.Dept[B.Dept(id)]+"   ·   "+B.Paths[B.Dept(id)]:B.Label(id);
                ui.Words(title,x+16,y+134,325,49,28,Ink);
                ui.Words(hot?NightCatalog.Zone[S.Venue(index)]+"    ·    한 턴 보기   ›":line,x+13,y+180,331,38,21,Indigo);
                ui.Box(x+15,y+222,327,43,Ink,6);
                ui.Words(face==B.Aisle?"적중 확률":"한 번 찰 때",x+29,y+222,149,42,20,hue,Left);
                ui.Words(B.Rate(id,face),x+173,y+222,153,42,22,White,Right);
            }
        }
        void KickResult()
        {
            var a=Trip.KickAt(Trip.Leg);
            if(!a.Seen) return;
            bool good=a.Delta==0 || (a.To<0)==(a.Delta<0);
            int id=a.Id,hue=KickTint(a.Result);
            ui.Box(246,99,1107,144,Ink,8);
            ui.KickBoot(id,341,169,160,-13);
            ui.Words(KickName(a)+"   ·   "+B.Distance[a.Result],434,108,528,74,39,Sun,Left);
            ui.Words("슛 한 번에   "+KickOdds(a),972,119,329,63,27,hue,Right);
            ui.Words(Shorten(NameOf(a.Owner),7)+"   "+KickLine(a),437,179,853,51,25,White,Left);
            ui.Box(296,263,475,147,Indigo,9);
            ui.Portrait(good,game.Players[a.Owner].Hero,300,270,136,false);
            ui.Words(B.Label(id)+"   ·   "+a.Fallen+"번 적 퇴장",442,275,303,52,23,Milk,Left);
            ui.Words("첫 타   −"+a.Hit+"    위력   "+B.Power(id,a.Turn,a.Fallen,a.Hit),443,328,308,61,28,Sun,Left);
            ui.Words("›",772,269,55,118,53,Berry);
            ui.Box(829,263,475,147,ShoeBackdrop(id),9);
            ui.Words(B.Paths[B.Dept(id)]+"    ·    "+NightWork.Dept[B.Dept(id)],845,274,444,51,23,Milk);
            ui.Words(KickScore(a),845,326,444,63,32,good?Aqua:Sun);
            ui.Words(B.PowerText[B.Shoe(id)]+"    ›    "+B.Rule(id,a.Result),295,420,1008,52,24,Indigo);
            ui.Words(KickInfo(a),295,476,1008,62,27,Berry);
            Dashes(299,557,998,Indigo);
            ui.Words("한 턴 합계      팀 "+sample.Team+" → "+game.Team+"      적 "+sample.Enemy+" → "+game.Enemy,
                301,586,722,66,24,Indigo,Left);
            Button("nightMix","F8   퇴근 슛",1054,586,244,63,Aqua,22);
        }
    }
}

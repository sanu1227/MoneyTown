using UnityEngine;
using static Sillyeok.Board;
using T=Sillyeok.NightTune;
using S=Sillyeok.TurnSample;
using C=Sillyeok.NightCatalog;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        static readonly string[] ServicePages={
            "방화 · 날개","턱끈 · 위생","거울 · 필름","피뢰 · 시계",
            "교환 · 공연","동전 · 커플","방한 · 나사","비행 · 조리","출장 수리","순정 · 반전","폭주 · 반품"
        };
        static readonly string[] ServiceShelf={"추천 88편","순정","출장 수리","기계 폭주","역접속"};
        static int ShelfOf(int page) => page<11?0:1+(page-11)/8;
        static int ShelfStart(int group) => group==0?0:11+8*(group-1);
        void ServiceSection(int group)
        {
            int prior=district-ShelfStart(ShelfOf(district));
            district=ShelfStart(group)+(prior<8?prior:0);
            RememberReel();
            focus=group;
            ClearChoices(options);
        }

        static int Enamel(int machine)
        {
            switch(machine) {
                case 0:return 0x96264c;
                case 1:return 0x2a549f;
                case 2:return 0x84432c;
                case 3:return 0x057177;
                default:return 0x70379a;
            }
        }
        void CinemaTunes()
        {
            // Keep the same hats in place when comparing a normal service,
            // another department, a runaway device and reversed wiring.
            int section=ShelfOf(district),start=ShelfStart(section);
            for(int i=0;i<ServiceShelf.Length;i++)
                Button("turnFilmBench"+i,ServiceShelf[i],55+300*i,139,290,38,i==section?Aqua:Indigo,21);
            int count=section==0?ServicePages.Length:8;
            float step=1498f/count;
            for(int k=0;k<count;k++)
                Button("turnFilmArea"+(k+start),ServicePages[k],55+step*k,183,step-8,40,
                    k+start==district?Sun:Milk,20);
            for(int i=0;i<8;i++) {
                int item=8*district+i,index=S.TuneStart+item,id=S.TuneId(item);
                int face=S.TuneFace(item),machine=T.Device(id),lead=S.Performer(index),mate=S.TuneMate(item);
                float x=55+375*(i%4),y=233+296*(i/4);
                bool hot=Area("turnFilmPick"+index,x,y,357,278);
                Paper(x,y,357,278,hot?Sun:Milk,10);
                ui.Box(x+7,y+7,343,127,Ink,7);
                ui.Box(x+12,y+12,333,117,Enamel(machine),5);
                float t=hot && feedback>0?Mathf.Sin(Clock*5):0;
                ui.Portrait(true,lead,x+23,y+10,89,false);
                ui.Portrait(face!=T.Fired,mate,x+245,y+10,89,false);
                ui.Words(Roster.Names[lead],x+16,y+90,105,37,21,Milk);
                ui.Words(Roster.Names[mate],x+237,y+90,105,37,21,Milk);
                ui.Oval(x+178,y+115,114,14,Ink);
                ui.RepairUnit(machine,x+178,y+68-7*Mathf.Abs(t),129,-7+12*t);
                ui.Words(T.Outcome(id,face),x+11,y+134,335,50,28,Ink);
                string pair=T.Cap(id)+"  ×  "+NightWork.Dept[T.Dept(id)];
                string line=face==T.Stock || face==T.Hat?pair:section!=0?pair+"  ·  "+C.Machine[machine]:
                    C.Machine[machine]+"    ·    "+T.Jobs[face];
                ui.Words(hot?"순정 "+Plus(S.TuneInput(item))+"    ›    수리 "+Plus(S.TuneForce(item))+"    ›    재생":line,
                    x+12,y+180,333,38,21,Indigo);
                ui.Box(x+15,y+222,327,43,Ink,7);
                int receiver=S.TuneTarget(item);
                string stock=(receiver<0?"보스":Roster.Names[receiver])+"  "+Plus(S.TuneInput(item));
                ui.Words(face==T.Stock?stock:"X = "+T.Power(id)+(T.Aligned(id)?"    같은 부서":""),
                    x+27,y+222,137,42,20,T.Aligned(id)?Sun:Aqua,Left);
                ui.Words(T.Rate(id,face),x+158,y+222,169,42,22,White,Right);
            }
        }
        void TuneResult()
        {
            var a=Trip.TuneAt(Trip.Leg);
            if(!a.Seen) return;
            bool good=a.Delta==0 || (a.To<0)==(a.Delta<0);
            int id=a.Id,device=T.Device(id);
            ui.Box(246,99,1107,144,Ink,8);
            ui.RepairUnit(device,341,171,146,-9);
            ui.Words(TuneName(a),435,109,503,71,40,Sun,Left);
            ui.Words("수리 한 번에   "+TuneRate(a),951,119,351,61,27,TuneHue(a.Result),Right);
            ui.Words(Shorten(NameOf(a.Result==T.Hat?a.Owner:a.Mate),7)+"   "+TuneQuip(a),436,178,858,52,26,White,Left);
            for(int i=0;i<2;i++) {
                int seat=i==0?a.Owner:a.Mate;
                float x=i==0?296:829;
                ui.Box(x,263,475,147,i==0?Indigo:Enamel(device),9);
                ui.Portrait(good,game.Players[seat].Hero,x+5,270,135,false);
                ui.Words(Shorten(NameOf(seat),6)+(i==0?"   ·   모자 주인":"   ·   수리 담당"),
                    x+149,276,303,51,23,Milk,Left);
                ui.Words(i==0?T.Cap(id):NightWork.Dept[T.Dept(id)]+"  X = "+T.Power(id),
                    x+148,326,305,61,27,Sun,Left);
            }
            ui.Words("×",771,275,56,111,50,Berry);
            ui.Words(C.Machine[device]+"    /    "+TuneNumbers(a),296,424,1008,51,24,Indigo);
            ui.Words(TuneActual(a),296,478,1008,62,29,Berry);
            Dashes(299,557,998,Indigo);
            ui.Words("한 턴 합계      팀 "+sample.Team+" → "+game.Team+"      보스 "+sample.Enemy+" → "+game.Enemy,
                301,586,722,66,24,Indigo,Left);
            Button("nightMix","F8   야매 수리",1054,586,244,63,Aqua,22);
        }
    }
}

using UnityEngine;
using static Sillyeok.Board;
using C=Sillyeok.NightCatalog;
using M=Sillyeok.NightMix;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        void CinemaMix()
        {
            ui.Badge(54,155,296,72,Ink);
            ui.Words("머리   /   표적",73,155,256,70,26,Milk);
            for(int i=0;i<4;i++) {
                float x=367+298*i;
                Button("turnFilmArea"+i,NightWork.Dept[i]+"   ›   "+M.Targets[i],x,155,282,72,district==i?Sun:Indigo,24);
            }
            ui.Box(56,244,1486,106,Ink,10);
            ui.Words("작업복",72,249,261,54,27,Sun);
            ui.Words("기본 효과   ×   신발",72,299,261,38,20,Milk);
            for(int i=0;i<4;i++) {
                float x=359+298*i;
                ui.Words(M.Soles[i],x+9,247,280,52,27,DeptColor[i]);
                ui.Words(M.Boots[i],x+9,294,280,46,18,Milk);
            }
            for(int row=0;row<4;row++) {
                float y=361+114*row;
                int part=district*16+row*4;
                Paper(55,y,295,103,Indigo,7);
                ui.Words(M.Names[part/4],68,y+4,262,55,27,Sun);
                ui.Words(M.Coats[row],69,y+53,262,42,20,White);
                for(int i=0;i<4;i++) {
                    float x=366+298*i;
                    int id=part+i,index=TurnSample.MixStart+id,actor=TurnSample.Performer(index);
                    bool hot=Area("turnFilmPick"+index,x,y,281,103);
                    Paper(x,y,281,103,hot?Sun:Milk,7);
                    bool self=Stamps.SeenGear(id,true),crew=Stamps.SeenGear(id,false);
                    ui.Box(x+8,y+9,81,85,DeptColor[i],5);
                    ui.Portrait(true,actor,x+7,y+9,84,false);
                    ui.Words((id+1).ToString("00")+"   "+M.Soles[i],x+98,y+6,166,49,22,Ink,Left);
                    ui.Words(self&&crew?"나와 동료 발동":self?"직접 발동":crew?"동료 발동":C.Zone[TurnSample.Venue(index)],x+99,y+50,165,42,18,self||crew?Berry:Indigo,Left);
                }
            }
        }

        void MixResult()
        {
            int seat=sample.Employee;
            var k=Trip.Kits[seat];
            int code=M.Code(k),slot=code-M.Start,shoe=M.Shoe(code);
            ui.Box(262,117,1073,126,Ink,11);
            ui.Box(277,126,112,106,DeptColor[shoe],9);
            ui.Portrait(true,game.Players[seat].Hero,280,126,105,false);
            ui.Words(M.Label(code)+"   /   "+M.Soles[shoe],418,122,679,67,34,Sun,Left);
            ui.Words(NameOf(seat)+"    “"+GearTalk[slot/4]+"”",420,181,866,51,24,Milk,Left);
            ui.Words((slot+1).ToString("00")+" / 64",1107,129,185,54,26,Aqua,Right);
            for(int i=0;i<3;i++) {
                float y=261+i*99;
                int id=k.Items[i+7];
                ui.Box(299,y,1001,91,Indigo,6,.1f);
                ItemIcon(id,353,y+46,75);
                ui.Words(C.Label(id),411,y+2,270,50,24,Ink,Left);
                ui.Words(i==0?M.Targets[M.Head(code)]:i==1?MixOdds(code,k.MixChange):MixRollNote(code,k),
                    412,y+44,284,40,19,Indigo,Left);
                ui.Box(709,y+8,4,75,Ink);
                string phase=i==0?"무기":i==1?"추첨":"적용";
                string target=i==0?MixChange(k.MixAnchor,k.MixChange):i==1?
                    MixChange(k.MixOriginal,k.MixRaw):MixChange(k.MixTarget,k.MixDelta);
                ui.Box(749,y+14,147,64,i==2?Sun:Ink,8);
                ui.Words(phase,758,y+13,129,64,23,i==2?Ink:White);
                ui.Words(target,910,y+6,363,76,30,i==2?Berry:Ink,Right);
            }
            Dashes(299,569,998,Indigo);
            ui.Words("한 턴 합계      팀 "+sample.Team+" → "+game.Team+"      적 "+sample.Enemy+" → "+game.Enemy,
                301,590,722,66,24,Indigo,Left);
            Button("nightMix","F8   조합 보기",1054,591,244,63,Aqua,22);
        }
    }
}

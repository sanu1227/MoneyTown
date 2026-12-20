using UnityEngine;
using static Sillyeok.Board;
using C=Sillyeok.NightCatalog;
using J=Sillyeok.NightTandem;
using D=Sillyeok.NightBonus;
using X=Sillyeok.NightRescue;
using M=Sillyeok.CrewMemory;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        void FindingTabs(int tab)
        {
            var d=Discoveries;
            for(int i=0;i<DiscoveryTabs.Length;i++) {
                int count=i==0?d.TapeCount:i==1?d.GuestCount:i==2?d.HabitCount:i==3?d.MenuCount:
                    i==4?d.CostumeCount:i==5?d.RibbonCount:d.CrewCount(i);
                float x=51+126*i+8*(i/3);
                int total=CollectibleCount(i);
                bool hot=Area("nightFindTab"+i,x,198,120,74);
                int fill=i==tab?Sun:hot?Milk:Indigo;
                int ink=i==tab || hot?Ink:Milk;
                ui.Box(x,198,120,74,fill,5);
                ui.Words(DiscoveryTabs[i],x+1,199,118,38,21,ink);
                ui.Words(count+" / "+total,x+1,234,118,33,19,i==tab || hot?DeepSea:count==total?Sun:Aqua);
                if(i==tab || count==total) ui.Box(x+5,266,110,5,i==tab?Berry:Sun);
            }
            ui.Words("사고첩",1204,198,159,34,20,Milk);
            ui.Words(d.Count+" / "+NightFindings.Total,1203,231,161,41,25,Sun);
            Button("nightFindTitle","칭호 보기   ›",1377,206,172,59,Aqua,22);
        }

        static int CrewModel(int tab,int slot,M a) => tab==M.Rescue?4*slot+a.Weapon:slot;
        static string CrewTitle(int tab,int slot) => tab==M.Pair?J.Names[slot]:
            tab==M.Parcel?D.Label(slot):X.Names[slot];
        static string CrewSeries(int tab) => tab==M.Pair?"콤비":tab==M.Parcel?"사은품":"수습반";
        static string CrewResult(int tab,int slot,M a) => tab==M.Pair?J.Outcomes[a.Result]:
            tab==M.Parcel?D.Result(slot,a.Result):X.Result(CrewModel(tab,slot,a),a.Result);
        static string CrewTarget(M a) => a.To<0?C.Stage[a.Stage]:Roster.Names[a.To];
        static string CrewRate(int tab,int result) => tab==M.Pair?J.Rate(result):tab==M.Parcel?D.Rate(result):X.Rate(result);
        static string CrewLine(int tab,int slot) => tab==M.Pair?J.Targets[slot/4]+"   ·   "+J.Effects[slot%4]:
            tab==M.Parcel?D.TargetNames[D.Pair(slot)]+"   ·   "+D.Effects[D.Extra(slot)]:RescueShort[slot];
        static string CrewOutfit(int tab,int slot) => tab==M.Pair?NightWork.Dept[slot/4]+"  ×  "+NightWork.Dept[slot%4]:
            tab==M.Parcel?D.Places[D.Place(slot)]+"만 달라":C.Suit[slot];
        static void CrewToken(Board b,int tab,int model,float x,float y,float size,float pop=0,bool badge=true)
        {
            if(tab==M.Pair) b.Clapper(model,x,y,size,pop,-6+7*pop);
            else if(tab==M.Parcel) b.LuckyBag(model,x,y,size,pop,-7+9*pop);
            else b.RescueRing(model,x,y,size,pop,10-9*pop,showWeapon:badge);
        }
        static string CrewHeading(int tab,int page)
        {
            if(tab==M.Parcel) return D.Places[page/2]+(page%2==0?"   1~8":"   9~16");
            if(tab==M.Pair) return page==0?"적 또는 짝꿍":"원래 표적 또는 반반";
            return page==0?"근무복  1~8":"근무복  9~16";
        }
        void CrewAlbum(int tab)
        {
            int group=DiscoveryGroup,pages=CollectiblePages;
            float width=918f/pages;
            var d=Discoveries;
            for(int p=0;p<pages;p++) {
                float x=51+p*width;
                int count=0;
                for(int i=0;i<8;i++) if(d.Saw(tab,p*8+i)) count++;
                bool hot=Area("nightFindRow"+p,x,289,width-11,80);
                int ink=group==p || hot?Ink:Milk;
                ui.Badge(x,289,width-11,80,group==p?Sun:hot?Milk:Indigo,5);
                ui.Words(CrewHeading(tab,p),x+3,292,width-17,38,22,ink);
                ui.Words(count+" / 8",x+5,331,width-21,32,19,group==p || hot?DeepSea:count==8?Sun:Aqua);
            }
            for(int i=0;i<8;i++) {
                int slot=group*8+i;
                var a=d.Crew(tab,slot);
                float x=51+i%2*459,y=383+i/2*115;
                bool hot=Area("nightIndex"+slot,x,y,447,103);
                int fill=PressColor(journalItem==slot,hot,a.Seen),ink=PaperText(fill);
                if(hot) ui.Box(x-4,y-4,455,111,Aqua,6);
                ui.Badge(x,y,447,103,fill,5);
                ui.Box(x+9,y+9,90,85,Ink,5);
                float pop=hot && feedback>0?.5f+Mathf.Sin(Clock*7)*.5f:0;
                CrewToken(ui,tab,CrewModel(tab,slot,a),x+54,y+51,86,pop,a.Seen);
                ui.Words(CrewTitle(tab,slot),x+116,y+6,218,46,26,ink,Left);
                ui.Words(WhoSaw(tab,slot),x+320,y+9,109,40,19,a.Seen?Berry:ink,Right);
                ui.Words(CrewLine(tab,slot),x+116,y+50,314,42,20,ink,Left);
                NewFindingDot(tab,slot,x,y);
            }
            CrewDetail(tab,journalItem,d.Crew(tab,journalItem));
        }

        void CrewDetail(int tab,int slot,M a)
        {
            Paper(985,286,564,552,Milk);
            ui.Badge(1006,303,522,111,Ink,8);
            CrewToken(ui,tab,CrewModel(tab,slot,a),1068,357,113,badge:a.Seen);
            ui.Words(CrewOutfit(tab,slot),1134,309,373,39,21,Aqua,Left);
            ui.Words(CrewTitle(tab,slot),1134,345,373,59,31,Sun,Left);
            if(a.Seen) {
                string actor=Roster.Names[a.Owner];
                if(tab==M.Pair) actor+=" × "+Roster.Names[a.Other];
                if(tab==M.Rescue) actor=Roster.Names[a.Other]+" 사고에 "+actor+" 출동";
                string who=a.Spill>0?"적 "+(a.Spill+1)+"마리":CrewTarget(a);
                ui.Words(actor+"   ›   "+who+"   "+Plus(a.Net),1014,419,505,43,22,Ink);
                ui.Words(C.Zone[a.Zone]+"   ·   "+CrewResult(tab,slot,a)+"   "+CrewRate(tab,a.Result),
                    1014,461,505,38,20,DeepSea);
            } else {
                ui.Words("아직 원정에서 못 봤어",1014,419,505,43,23,Berry);
                ui.Words(tab==M.Pair?"둘째 구역부터 일반전에서 합동기":tab==M.Parcel?
                    "넷째 구역부터 보스전에서 무기 적중":"다섯째 구역부터 일반전에서 동료가 실수하면",
                    1014,461,505,38,20,Ink);
            }
            Dashes(1016,501,500,Indigo);
            for(int i=0;i<M.Faces(tab);i++) {
                string name=tab==M.Pair?J.Outcomes[i]:tab==M.Parcel?D.Result(slot,i):X.Results[i];
                float x=1008+259*(i%2),y=514+44*(i/2);
                bool found=(a.Outcomes&(1<<i))!=0;
                int paper=found?DeepSea:Indigo;
                ui.Box(x,y,250,39,paper,4);
                if(found) ui.Oval(x+15,y+19,12,12,(newCrewEnds[tab-6][slot]&(1<<i))!=0?Sun:Aqua);
                ui.Words(name,x+27,y,127,38,19,White,Left);
                ui.Words(CrewRate(tab,i),x+156,y,82,38,18,found?Sun:Milk,Right);
            }
            if(tab!=M.Pair) ui.Words("발동 시 확률   ·   점은 목격",1268,603,249,37,18,Ink);
            if(tab==M.Rescue) {
                ui.Words("출동 무기",1009,651,109,47,19,Ink);
                for(int i=0;i<4;i++) {
                    float x=1126+100*i;
                    bool done=(a.Weapons&(1<<i))!=0;
                    ui.Box(x,654,91,41,done?DeepSea:Ink,4);
                    ui.Words(NightWork.Dept[i],x,654,91,41,19,done?Sun:Slate);
                    if((newWeapons[slot]&(1<<i))!=0) ui.Box(x+10,691,71,5,Berry);
                }
            } else {
                string hint=tab==M.Pair?"합동기 발동 시 확률    ·    점은 목격":"교환되면   "+D.Changes[D.Place(slot)];
                ui.Words(hint,1012,649,508,52,21,Ink);
            }
            DiscoveryPlay();
        }
    }
}

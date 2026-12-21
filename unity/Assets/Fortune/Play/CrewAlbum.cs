using UnityEngine;
using static Sillyeok.Board;
using C=Sillyeok.NightCatalog;
using J=Sillyeok.NightTandem;
using D=Sillyeok.NightBonus;
using X=Sillyeok.NightRescue;
using M=Sillyeok.CrewMemory;
using F=Sillyeok.NightFizz;
using Q=Sillyeok.NightCharm;
using Z=Sillyeok.NightDodge;
using K=Sillyeok.NightKick;
using T=Sillyeok.NightTune;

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
                float x=51+164*(i%7),y=197+40*(i/7);
                int total=CollectibleCount(i);
                bool hot=Area("nightFindTab"+i,x,y,158,36);
                int fill=i==tab?Sun:hot?Milk:Indigo;
                int ink=i==tab || hot?Ink:Milk;
                ui.Box(x,y,158,36,fill,4);
                ui.Words(DiscoveryTabs[i],x+10,y,84,36,19,ink,Left);
                ui.Words(count+"/"+total,x+92,y,57,36,18,i==tab || hot?DeepSea:count==total?Sun:Aqua,Right);
                if(i==tab || count==total) ui.Box(x+7,y+32,144,4,i==tab?Berry:Sun);
            }
            ui.Words("사고첩",1204,198,159,34,20,Milk);
            ui.Words(d.Count+" / "+NightFindings.Total,1203,231,161,41,25,Sun);
            Button("nightFindTitle","칭호 보기   ›",1377,206,172,59,Aqua,22);
        }

        static int CrewModel(int tab,int slot,M a) => tab==M.Rescue || tab==M.Tune?4*slot+a.Weapon:slot;
        static string CrewTitle(int tab,int slot) => tab==M.Pair?J.Names[slot]:
            tab==M.Parcel?D.Label(slot):tab==M.Refill?F.Label(slot):tab==M.Charm?Q.Names[slot]:
            tab==M.Dodge?Z.Label(slot):tab==M.Kick?K.Label(slot):tab==M.Tune?T.Cap(slot*4):X.Names[slot];
        static string CrewSeries(int tab) => tab==M.Pair?"콤비":tab==M.Parcel?"사은품":
            tab==M.Refill?"리필":tab==M.Charm?"키링":tab==M.Dodge?"피구":tab==M.Kick?K.Title:tab==M.Tune?T.Title:"수습반";
        static string CrewResult(int tab,int slot,M a) => tab==M.Pair?J.Outcomes[a.Result]:
            tab==M.Parcel?D.Result(slot,a.Result):tab==M.Refill?F.Outcome(slot,a.Result):
            tab==M.Charm?Q.FacesText[a.Result]:tab==M.Dodge?Z.Outcome(slot,a.Result):
            tab==M.Kick?K.Outcome(slot,a.Result):tab==M.Tune?T.Outcome(slot*4+a.Weapon,a.Result):X.Result(CrewModel(tab,slot,a),a.Result);
        static string CrewTarget(M a) => a.To<0?C.Stage[a.Stage]:Roster.Names[a.To];
        static string CrewRate(int tab,int slot,M a,int result) => tab==M.Pair?J.Rate(result):
            tab==M.Parcel?D.Rate(result):tab==M.Refill?F.Rate(result):
            tab==M.Charm?Q.Rate(a.Extra==1,result):tab==M.Dodge?Z.Rate(result,Z.Match(slot)):
            tab==M.Kick?K.Rate(slot,result):tab==M.Tune?T.Rate(slot*4+a.Weapon,result):X.Rate(result);
        static string CrewLine(int tab,int slot) => tab==M.Pair?J.Targets[slot/4]+"   ·   "+J.Effects[slot%4]:
            tab==M.Parcel?D.TargetNames[D.Pair(slot)]+"   ·   "+D.Effects[D.Extra(slot)]:
            tab==M.Refill?F.Cups[F.Cup(slot)]+"   ·   "+F.Lids[F.Cup(slot)]:
            tab==M.Dodge?NightWork.Dept[Z.Coat(slot)]+"   ·   "+Z.Throws[Z.Coat(slot)]:
            tab==M.Kick?NightWork.Dept[K.Dept(slot)]+"   ·   "+K.Paths[K.Dept(slot)]:RescueShort[slot];
        static string CrewOutfit(int tab,int slot) => tab==M.Pair?NightWork.Dept[slot/4]+"  ×  "+NightWork.Dept[slot%4]:
            tab==M.Parcel?D.Places[D.Place(slot)]+"만 달라":
            tab==M.Refill?C.Family[F.Flavor(slot)]+"  ×  "+F.Cups[F.Cup(slot)]:
            tab==M.Charm?C.Stage[Q.Art(slot)]:
            tab==M.Kick?NightWork.Dept[K.Dept(slot)]+"   ·   "+K.Paths[K.Dept(slot)]:
            tab==M.Tune?C.Machine[T.Device(slot*4)]:
            tab==M.Dodge?C.Family[Z.Ball(slot)]+"  ×  "+NightWork.Dept[Z.Coat(slot)]+" 작업복":C.Suit[slot];
        static string CrewGoal(int tab) => tab==M.Pair?"둘째 구역부터 일반전에서 합동기":
            tab==M.Parcel?"넷째 구역부터 보스전에서 무기 적중":
            tab==M.Refill?"1·2구간 일반전에서 회복이 전부 넘치면":
            tab==M.Charm?"다음 구간 보스전에서 할증을 맞으면":
            tab==M.Kick?"5·6구간 일반전에서 혼자 기본기로 적 처치":
            tab==M.Tune?"4~6구간 보스전에서 첫 합동기로 기계 가동":
            tab==M.Dodge?"3·4구간 일반전에서 친구의 첫 타를 받으면":
            "다섯째 구역부터 일반전에서 동료가 실수하면";
        static string CrewActor(int tab,M a)
        {
            string who=Roster.Names[a.Owner];
            if(tab==M.Kick) return who+"의 슛";
            if(tab==M.Tune) return who+" × "+Roster.Names[a.Other]+"("+NightWork.Dept[a.Weapon]+")";
            if(tab==M.Pair) return who+" × "+Roster.Names[a.Other];
            if(tab==M.Rescue) return Roster.Names[a.Other]+" 사고에 "+who+" 출동";
            if(tab==M.Dodge) return Roster.Names[a.Other]+" → "+who+" 캐치";
            if(tab==M.Refill) return who+" 리필";
            if(tab==M.Charm) return who+"의 키링";
            return who;
        }
        static void CrewToken(Board b,int tab,int model,float x,float y,float size,float pop=0,bool badge=true)
        {
            if(tab==M.Pair) b.Clapper(model,x,y,size,pop,-6+7*pop);
            else if(tab==M.Parcel) b.LuckyBag(model,x,y,size,pop,-7+9*pop);
            else if(tab==M.Refill) b.SodaCup(model,x,y,size*1.06f,pop,7-11*pop);
            else if(tab==M.Charm) CharmPin(b,model,x,y,size*.88f,-7+14*pop);
            else if(tab==M.Kick) b.KickBoot(model,x,y,size*1.04f,-9+18*pop);
            else if(tab==M.Tune) b.RepairUnit(T.Device(model),x,y,size,-6+11*pop);
            else if(tab==M.Dodge) b.CourtBall(model,x,y,size*1.05f,-10+18*pop);
            else b.RescueRing(model,x,y,size,pop,10-9*pop,showWeapon:badge);
        }
        static string CrewHeading(int tab,int page)
        {
            if(tab==M.Parcel) return D.Places[page/2]+(page%2==0?"   1~8":"   9~16");
            if(tab==M.Pair) return page==0?"적 또는 짝꿍":"원래 표적 또는 반반";
            if(tab==M.Kick) return "신발 "+(page*2+1)+"·"+(page*2+2);
            if(tab==M.Charm) return (page+1)+"구간 보스";
            if(tab==M.Refill || tab==M.Dodge) return (tab==M.Refill?"맛 ":"공 ")+(page*2+1)+"·"+(page*2+2);
            return page==0?"근무복  1~8":"근무복  9~16";
        }
        void CrewAlbum(int tab)
        {
            int group=DiscoveryGroup,pages=CollectiblePages,per=FindingsPerPage;
            float width=918f/pages;
            var d=Discoveries;
            if(tab==M.Tune) RepairPages(group);
            else for(int p=0;p<pages;p++) {
                float x=51+p*width;
                int count=0;
                for(int i=0;i<per;i++) if(d.Saw(tab,p*per+i)) count++;
                bool hot=Area("nightFindRow"+p,x,289,width-11,80);
                int ink=group==p || hot?Ink:Milk;
                ui.Badge(x,289,width-11,80,group==p?Sun:hot?Milk:Indigo,5);
                ui.Words(CrewHeading(tab,p),x+3,292,width-17,38,22,ink);
                ui.Words(count+" / "+per,x+5,331,width-21,32,19,group==p || hot?DeepSea:count==per?Sun:Aqua);
            }
            for(int i=0;i<per;i++) {
                int slot=group*per+i;
                if(tab==M.Charm) { CharmEntry(slot,i); continue; }
                if(tab==M.Tune) { RepairEntry(slot,i); continue; }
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
            if(tab==M.Kick || tab==M.Tune) LateDetail(tab,journalItem,d.Crew(tab,journalItem));
            else CrewDetail(tab,journalItem,d.Crew(tab,journalItem));
        }

        int inspectRing=-1;
        void StepRing(int direction)
        {
            focusMouse=false;
            int start=inspectRing<0?(direction>0?-1:0):inspectRing;
            inspectRing=(start+direction+Q.Rings)%Q.Rings;
        }
        static int PointedRing(Vector2 p,float y)
        {
            // Include the spaces between adjacent pins, even at 800×450.
            if(p.x<418 || p.x>=418+31*Q.Rings || p.y<y+38 || p.y>=y+78) return -1;
            return (int)((p.x-418)/31);
        }
        void CharmEntry(int slot,int row)
        {
            var a=Discoveries.Crew(M.Charm,slot);
            float y=383+row*92;
            bool hot=Area("nightIndex"+slot,51,y,906,81);
            int fill=PressColor(journalItem==slot,hot,a.Seen),ink=PaperText(fill);
            ui.Badge(51,y,906,81,fill,6);
            ui.Box(59,y+5,76,71,Ink,5);
            float pop=hot && feedback>0?.5f+.5f*Mathf.Sin(Clock*6):0;
            CrewToken(ui,M.Charm,slot,97,y+40,77,pop);
            ui.Words(Q.Names[slot],149,y+1,265,44,25,ink,Left);
            ui.Words(C.Stage[Q.Art(slot)],149,y+41,261,32,19,ink,Left);
            int ring=focusMouse?(hot?PointedRing(previousMouse,y):-1):slot==journalItem?inspectRing:-1;
            if(ring>=0) {
                bool has=(a.Weapons&(1<<ring))!=0;
                string label=(ring+1)+"   "+C.Family[ring]+"   ·   "+Q.Engravings[ring];
                ui.Words(label,422,y+1,399,39,20,ink,Left);
                ui.Words(has?"발견":"미발견",821,y+1,99,39,19,has?Berry:ink,Right);
            } else {
                ui.Words(WhoSaw(M.Charm,slot),782,y+1,138,39,20,a.Seen?Berry:ink,Right);
                string hint=slot==journalItem?"      [   ]   효과 보기":"";
                ui.Words("고리   "+C.Bits(a.Weapons)+" / 16"+hint,422,y+2,350,37,19,ink,Left);
            }
            for(int i=0;i<Q.Rings;i++) {
                float x=421+31*i;
                bool has=(a.Weapons&(1<<i))!=0;
                if(ring==i) ui.Box(x-3,y+40,31,33,fill==Sun?Berry:Sun,4);
                ui.Box(x,y+45,25,23,Ink,4);
                if(has) ui.Oval(x+12.5f,y+56,14,14,(newClasps[slot]&(1<<i))!=0?Sun:Aqua,4);
            }
            NewFindingDot(M.Charm,slot,51,y);
        }

        void ExtraContact(int tab,int slot,M a)
        {
            string top,bottom;
            if(tab==M.Charm) {
                top=a.Seen?(a.Extra==1?"지난 보스 승리":"지난 보스 패배")+" 기준   ·   할증 −"+a.Trigger:
                    "두 확률은 지난 보스 승리 / 패배 순서";
                bottom=a.Seen?C.Family[a.Weapon]+" 고리   ·   "+Q.Engravings[a.Weapon]:Q.Effects[slot];
            } else if(tab==M.Refill) {
                top=F.Effects[F.Flavor(slot)]+"   ·   컵 발동 시 "+F.LidRules[F.Cup(slot)];
                bottom=a.Seen?"넘친 회복 "+a.Trigger+"   ·   합동기 "+Plus(a.Extra):"X는 넘친 회복량, 최대 8";
            } else {
                top=Z.Throws[Z.Coat(slot)]+"   ·   "+(Z.Match(slot)?"같은 부서":"다른 부서")+" 확률";
                bottom=a.Seen?"받은 첫 타 "+Plus(a.Trigger)+"   ·   "+
                    (a.Result==Z.Meteor?"적 방어막 ":"팀 방어막 ")+Plus(a.Extra):Z.Detail(slot);
            }
            ui.Words(top,1009,643,511,34,19,Ink);
            ui.Words(bottom,1009,677,511,35,19,DeepSea);
        }

        void CrewDetail(int tab,int slot,M a)
        {
            Paper(985,286,564,552,Milk);
            ui.Badge(1006,303,522,111,Ink,8);
            CrewToken(ui,tab,CrewModel(tab,slot,a),1068,357,113,badge:a.Seen);
            ui.Words(CrewOutfit(tab,slot),1134,309,373,39,21,Aqua,Left);
            ui.Words(CrewTitle(tab,slot),1134,345,373,59,31,Sun,Left);
            if(a.Seen) {
                string actor=CrewActor(tab,a);
                string who=a.Spill>0?"적 "+(a.Spill+1)+"마리":CrewTarget(a);
                ui.Words(actor+"   ›   "+who+"   "+Plus(a.Net),1014,419,505,43,22,Ink);
                ui.Words(C.Zone[a.Zone]+"   ·   "+CrewResult(tab,slot,a)+"   "+CrewRate(tab,slot,a,a.Result),
                    1014,461,505,38,20,DeepSea);
            } else {
                ui.Words("아직 원정에서 못 봤어",1014,419,505,43,23,Berry);
                ui.Words(CrewGoal(tab),
                    1014,461,505,38,20,Ink);
            }
            Dashes(1016,501,500,Indigo);
            for(int i=0;i<M.Faces(tab);i++) {
                string name=tab==M.Pair?J.Outcomes[i]:tab==M.Parcel?D.Result(slot,i):
                    tab==M.Refill?F.Names[i]:tab==M.Charm?Q.FacesText[i]:tab==M.Dodge?Z.Names[i]:X.Results[i];
                float x=1008+259*(i%2),y=514+44*(i/2);
                bool found=(a.Outcomes&(1<<i))!=0;
                int paper=found?DeepSea:Indigo;
                ui.Box(x,y,250,39,paper,4);
                if(found) ui.Oval(x+15,y+19,12,12,(newCrewEnds[tab-6][slot]&(1<<i))!=0?Sun:Aqua);
                ui.Words(name,x+27,y,127,38,19,White,Left);
                string rate=tab==M.Charm && !a.Seen && i<2?Q.Rate(true,i)+"/"+Q.Rate(false,i):CrewRate(tab,slot,a,i);
                ui.Words(rate,x+133,y,107,38,18,found?Sun:Milk,Right);
            }
            if(M.Faces(tab)==5) ui.Words("발동 시 확률   ·   점은 목격",1268,603,249,37,18,Ink);
            if(tab>=M.Refill) ExtraContact(tab,slot,a);
            else if(tab==M.Rescue) {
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

using UnityEngine;
using static Sillyeok.Board;
using M=Sillyeok.CrewMemory;
using C=Sillyeok.NightCatalog;
using K=Sillyeok.NightKick;
using T=Sillyeok.NightTune;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        // A hat on a machine occupies one slot. Departments light up
        // independently. The saved receipt always belongs to its real crew.
        void ShowRepairDepartment()
        {
            int added=newDepartments[journalItem];
            if(added!=0) {
                for(int i=0;i<4;i++) if((added&(1<<i))!=0) { repairDept=i; return; }
            }
            repairDept=Discoveries.Crew(M.Tune,journalItem).Weapon;
        }

        void RepairPages(int group)
        {
            var d=Discoveries;
            for(int machine=0;machine<5;machine++) {
                float x=51+machine*183;
                ui.Box(x,286,176,40,Enamel(machine),4);
                ui.RepairUnit(machine,x+24,306,46,-7);
                ui.Words(C.Machine[machine],x+45,286,126,40,19,Milk);
                for(int half=0;half<2;half++) {
                    int page=machine*2+half,count=0;
                    for(int j=0;j<8;j++) if(d.Saw(M.Tune,page*8+j)) count++;
                    float left=x+half*90;
                    bool hot=Area("nightFindRow"+page,left,329,86,42);
                    int ink=group==page || hot?Ink:count==8?Sun:Aqua;
                    ui.Box(left,329,86,42,group==page?Sun:hot?Milk:Indigo,3);
                    ui.Words((half==0?"A  ":"B  ")+count+"/8",left,329,86,42,20,ink);
                }
            }
        }

        void RepairEntry(int slot,int row)
        {
            int id=slot*4;
            var a=Discoveries.Crew(M.Tune,slot);
            float x=51+row%2*459,y=383+row/2*115;
            bool hot=Area("nightIndex"+slot,x,y,447,103);
            int fill=PressColor(journalItem==slot,hot,a.Seen),ink=PaperText(fill);
            if(hot) ui.Box(x-4,y-4,455,111,Aqua,6);
            ui.Badge(x,y,447,103,fill,5);
            ui.Box(x+9,y+9,90,85,Ink,5);
            float tilt=hot && feedback>0?7*Mathf.Sin(Clock*7):0;
            ui.Item(T.Head(id)*C.PerFamily+C.Kind(7),x+54,y+51,78,1,-6+tilt);
            ui.Words(T.Cap(id),x+113,y+4,206,48,26,ink,Left);
            ui.Words(WhoSaw(M.Tune,slot),x+318,y+8,111,40,19,a.Seen?Berry:ink,Right);
            for(int j=0;j<4;j++) {
                float left=x+110+j*81;
                bool seen=(a.Weapons&(1<<j))!=0;
                ui.Box(left,y+54,76,37,seen?DeepSea:Indigo,4);
                ui.Words(NightWork.Dept[j],left+1,y+53,74,36,18,seen?Milk:Slate);
                if(seen) ui.Box(left+8,y+85,60,4,(newDepartments[slot]&(1<<j))!=0?Sun:Aqua);
            }
            NewFindingDot(M.Tune,slot,x,y);
        }

        // The receipt is historical. The sheet underneath is a preview
        // and updates with the selected department, including unseen ones.
        void LateDetail(int tab,int slot,M a)
        {
            bool repair=tab==M.Tune;
            int id=repair?slot*4+repairDept:slot;
            Paper(985,286,564,552,Milk);
            ui.Badge(1006,298,522,84,Ink,8);
            CrewToken(ui,tab,id,1066,340,91);
            string outfit=CrewOutfit(tab,slot);
            ui.Words(outfit,1120,300,390,36,20,Aqua,Left);
            ui.Words(CrewTitle(tab,slot),1120,333,390,45,28,Sun,Left);
            if(a.Seen) {
                string who=a.Spill>0?"적 "+(a.Spill+1)+"마리":CrewTarget(a);
                ui.Words("기록   "+CrewActor(tab,a)+"   ›   "+who+"   "+Plus(a.Net),1009,384,513,38,22,Ink);
                ui.Words(a.Turn+"턴   ·   "+CrewResult(tab,slot,a)+"   "+CrewRate(tab,slot,a,a.Result)+
                    (a.Extra!=0?"   ·   합동기 "+Plus(a.Extra):""),1009,419,513,35,19,DeepSea);
            } else {
                ui.Words("아직 원정에서 못 봤어",1009,384,513,38,22,Berry);
                ui.Words(CrewGoal(tab),1009,419,513,35,19,Ink);
            }
            Dashes(1015,458,500,Indigo);
            if(repair) {
                for(int i=0;i<4;i++) {
                    float x=1008+129*i;
                    bool hot=Area("nightFindDept"+i,x,467,123,43);
                    bool seen=(a.Weapons&(1<<i))!=0,selected=i==repairDept;
                    ui.Box(x,467,123,43,selected?Sun:hot?Aqua:Indigo,5);
                    ui.Words(NightWork.Dept[i],x+5,468,113,39,20,selected || hot?Ink:Milk);
                    if(seen) ui.Box(x+13,503,97,4,selected || hot?Berry:Aqua);
                }
                ui.Words("[ ] "+NightWork.Dept[repairDept]+" 확률   ·   X = "+T.Power(id)+(T.Aligned(id)?"   같은 부서":"")+
                    "   ·   "+Discoveries.RepairTeams+" / 320",1009,511,510,34,18,Ink);
            } else {
                string cause=a.Seen?a.Start+"번 적 처치  ·  첫 타 −"+a.Trigger+"    ›    X = "+
                    K.Power(slot,a.Turn,a.Start,a.Trigger):"X는 1부터 8까지";
                ui.Words(cause,1009,464,511,42,21,Ink);
                ui.Words("위력 계산   ·   "+K.PowerText[K.Shoe(slot)],1009,503,511,38,19,DeepSea);
            }
            for(int i=0;i<M.Faces(tab);i++) {
                float x=1008+259*(i%2),y=547+41*(i/2);
                string label=repair?T.Jobs[i]:K.Outcome(slot,i);
                bool seen=(a.Outcomes&(1<<i))!=0;
                ui.Box(x,y,251,37,seen?DeepSea:Indigo,4);
                if(seen) ui.Oval(x+15,y+18,12,12,(newCrewEnds[tab-6][slot]&(1<<i))!=0?Sun:Aqua);
                ui.Words(label,x+27,y,114,37,18,White,Left);
                ui.Words(repair?T.Rate(id,i):K.Rate(id,i),x+141,y,100,37,18,seen?Sun:Milk,Right);
            }
            if(!repair) ui.Words("슛 발동 시   ·   점은 목격",1269,670,246,36,17,DeepSea);
            DiscoveryPlay();
        }
    }
}

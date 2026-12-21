using System;
using System.Collections.Generic;
using UnityEngine;
using static Sillyeok.Board;
using C=Sillyeok.NightCatalog;
using T=Sillyeok.NightTape;
using H=Sillyeok.NightHabit;
using V=Sillyeok.VisitorTicket;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        static readonly string[] DiscoveryTabs={"T 개조","U 손님","K 직업병","L 메뉴","O 탈","P 리본","J 콤비","D 사은품","X 수습반","I 리필","Q 키링","Z 피구","E 슛","F 수리"};
        static readonly Reel[] DiscoveryLists={Reel.Tape,Reel.Visitors,Reel.Habits,Reel.Recipes,Reel.Masks,Reel.Ribbons,
            Reel.Tandems,Reel.Bonuses,Reel.Rescues,Reel.Cups,Reel.Charms,Reel.Dodges,Reel.Kicks,Reel.Tunes};
        static readonly KeyCode[] FindingKeys={KeyCode.T,KeyCode.U,KeyCode.K,KeyCode.L,KeyCode.O,KeyCode.P,
            KeyCode.J,KeyCode.D,KeyCode.X,KeyCode.I,KeyCode.Q,KeyCode.Z,KeyCode.E,KeyCode.F};
        // This strip lasts through journal browsing and previews, until a new
        // scored run starts. Permanent stamps are the only data written.
        readonly List<(int tab,int entry)> recentFinds=new List<(int,int)>();
        static int[][] CrewMarks()
        {
            var marks=new int[CrewMemory.Sections-CrewMemory.Pair][];
            for(int tab=CrewMemory.Pair;tab<CrewMemory.Sections;tab++)
                marks[tab-CrewMemory.Pair]=new int[CrewMemory.Slots(tab)];
            return marks;
        }
        readonly int[][] newCrewEnds=CrewMarks();
        readonly int[] newDepartments=new int[NightTune.Count/4];
        int repairDept;
        readonly int[] newClasps=new int[NightCharm.Count];
        readonly int[] newWeapons=new int[NightRescue.Count/4];
        bool otherWeapon;
        int discoveryGain => recentFinds.Count;
        int latestSection => recentFinds[0].tab;
        int latestEntry => recentFinds[0].entry;
        int titleGain,latestTitle,newEntries,extraEndings;
        readonly int[] newFits=new int[MaskTicket.Suits], newDeliveries=new int[NightRibbon.Count];

        void ClearDiscoveries()
        {
            recentFinds.Clear();
            souvenirFiles.Clear();
            titleGain=newEntries=extraEndings=0;
            Array.Clear(newFits,0,newFits.Length);
            Array.Clear(newDeliveries,0,newDeliveries.Length);
            foreach(var ends in newCrewEnds) Array.Clear(ends,0,ends.Length);
            Array.Clear(newWeapons,0,newWeapons.Length);
            Array.Clear(newClasps,0,newClasps.Length);
            Array.Clear(newDepartments,0,newDepartments.Length);
            otherWeapon=false;
        }
        bool HasNewRecords => discoveryGain>0 || titleGain>0;
        int chosenFit;
        static int CollectibleCount(int tab) => tab==3?NightRecipe.Count:tab==4?MaskTicket.Suits:
            tab==5?NightRibbon.Count:tab>=6?CrewMemory.Slots(tab):SceneRack.Get(DiscoveryLists[tab]).Count;
        int FindingsPerPage => journalPage==CrewMemory.Charm?5:journalPage==4?MaskTicket.PerGroup:journalPage>=5?8:DiscoveryPage.PerPage;
        int CollectiblePages => CollectibleCount(journalPage)/FindingsPerPage;
        int FindingScene => journalPage==CrewMemory.Tune?
            TurnSample.TuneStart+TurnSample.TuneItem(journalItem*4+repairDept):DiscoveryPage.Start+(journalPage==4?journalItem*MaskTicket.Fits+chosenFit:journalItem);
        void ChooseFit()
        {
            chosenFit=0;
            for(int i=MaskTicket.Fits-1;i>=0;i--) if((newFits[journalItem]&(1<<i))!=0) { chosenFit=i; return; }
            for(int i=MaskTicket.Fits-1;i>=0;i--) if(Discoveries.HasFit(journalItem,i)) { chosenFit=i; return; }
        }
        void TallyDiscoveries(NightStamps earlier)
        {
            int newTitles=Stamps.UnlockedCount-earlier.UnlockedCount;
            if(newTitles>0) {
                titleGain+=newTitles;
                for(int i=NightStamps.Titles-1;i>=0;i--) if(Stamps.Unlocked(i) && !earlier.Unlocked(i)) {
                    latestTitle=i; break;
                }
            }
            TrackEntries(earlier.Discoveries,Discoveries);
        }

        // A second result on the same page deserves a link, but does not
        // move the permanent completion counter or duplicate the N cycle.
        void TrackEntries(NightFindings before,NightFindings now)
        {
            for(int tab=0;tab<DiscoveryLists.Length;tab++) {
                for(int id=CollectibleCount(tab)-1;id>=0;id--) {
                    if(!now.Saw(tab,id)) continue;
                    bool first=!before.Saw(tab,id);
                    int added=0,weapons=0;
                    if(tab==4) {
                        for(int j=0;j<MaskTicket.Fits;j++)
                            if(now.HasFit(id,j) && !before.HasFit(id,j)) added|=1<<j;
                        newFits[id]|=added;
                    } else if(tab==5) {
                        added=now.Ribbon(id).Outcomes&~before.Ribbon(id).Outcomes;
                        newDeliveries[id]|=added;
                    } else if(tab>=6) {
                        var old=before.Crew(tab,id);
                        var current=now.Crew(tab,id);
                        added=current.Outcomes&~old.Outcomes;
                        newCrewEnds[tab-6][id]|=added;
                        if(tab==CrewMemory.Rescue || tab==CrewMemory.Charm || tab==CrewMemory.Tune) {
                            weapons=current.Weapons&~old.Weapons;
                            if(tab==CrewMemory.Tune) newDepartments[id]|=weapons;
                            else if(tab==CrewMemory.Charm) newClasps[id]|=weapons;
                            else newWeapons[id]|=weapons;
                            if(!first && weapons!=0 && added==0) otherWeapon=true;
                        }
                    }
                    if(!first && added==0 && weapons==0) continue;
                    if(first) newEntries++;
                    if(added!=0) extraEndings+=C.Bits(added)-(first?1:0);
                    recentFinds.Remove((tab,id));
                    recentFinds.Insert(0,(tab,id));
                }
            }
        }
        void ResultFindings()
        {
            string label=extraEndings==0?
                discoveryGain==0?"새 칭호  +"+titleGain:"사고첩  +"+discoveryGain+(titleGain>0?"    칭호  +"+titleGain:""):
                (newEntries>0?"새 칸 "+newEntries+"    ":"")+"새 결말 "+extraEndings+(titleGain>0?"    칭호 "+titleGain:"");
            if(otherWeapon) label="사고첩 "+discoveryGain+"칸 갱신"+(titleGain>0?"   칭호 +"+titleGain:"");
            if(network) {
                ui.Badge(763,23,327,58,Aqua,10);
                ui.Words(label,770,22,310,57,22,Ink);
            } else Button("nightNewFinds",label+"  ›",763,23,327,58,Sun,22);
        }
        NightFindings Discoveries => Stamps.Discoveries;
        SceneRack.Entry DiscoveryPage => SceneRack.Get(DiscoveryLists[journalPage]);
        int DiscoveryGroup => journalItem/FindingsPerPage;
        static int TapeOf(int index)
        {
            int pos=index%10;
            return index/10*4+(pos<4?pos/2:pos<7?2:3);
        }
        static int TapeEnd(int index) => index-T.Clip(TapeOf(index),0);
        void OpenDiscoveries(int tab,int entry=-1)
        {
            journalTab=7; journalPage=tab; inspectRing=-1;
            if(entry<0) {
                for(int i=0;i<CollectibleCount(tab);i++) if(Discoveries.Saw(tab,i)) { entry=i; break; }
            }
            journalItem=Math.Max(0,entry);
            if(tab==4) ChooseFit();
            if(tab==CrewMemory.Tune) ShowRepairDepartment();
            ClearChoices(options); focus=0;
        }
        void BrowseDiscovery(int delta)
        {
            int pages=CollectiblePages;
            OpenDiscoveries(journalPage,((DiscoveryGroup+delta+pages)%pages)*FindingsPerPage);
        }
        void DiscoveryAction(string id)
        {
            if(id=="nightFindNext" && discoveryGain>0) {
                int current=recentFinds.IndexOf((journalPage,journalItem));
                var next=recentFinds[(current+1)%discoveryGain];
                OpenDiscoveries(next.tab,next.entry);
                return;
            }
            if(id=="nightFindPrint") { OpenSouvenir(); return; }
            if(id=="nightFindStart") { fromStamps=true; PlaySample(FindingScene); return; }
            if(id=="nightFindTitle") {
                int title=journalPage==CrewMemory.Tune?78:journalPage>=6?48+4*(journalPage-6):journalPage==5?42:
                    journalPage==4?36:journalPage==3?28+DiscoveryGroup:16+2*journalPage;
                journalTab=6; OpenStamps(4); journalItem=title; return;
            }
            int at=id[id.Length-1]-'0';
            if(journalPage==CrewMemory.Tune && id.StartsWith("nightFindDept",StringComparison.Ordinal) &&
                (uint)at<4) { repairDept=at; return; }
            if(id.StartsWith("nightFindTab",StringComparison.Ordinal) && int.TryParse(id.Substring(12),out int tab) &&
                (uint)tab<DiscoveryTabs.Length)
                OpenDiscoveries(tab);
            else if(id.StartsWith("nightFindRow",StringComparison.Ordinal) && (uint)at<CollectiblePages)
                OpenDiscoveries(journalPage,at*FindingsPerPage);
            else if(id.StartsWith("nightFindFit",StringComparison.Ordinal) && journalPage==4 && (uint)at<MaskTicket.Fits)
                chosenFit=at;
        }
        string WhoSaw(int kind,int id)
        {
            var d=Discoveries;
            if(!d.Saw(kind,id)) return "미발견";
            if(kind==1 || kind==4) return "함께 목격";
            if(kind>=6) {
                var a=d.Crew(kind,id);
                return a.Self?a.Peer?"나 + 동료":"나":"동료";
            }
            if(kind==5) {
                var tie=d.Ribbon(id);
                return tie.Self?tie.Peer?"나 + 동료":"나":"동료";
            }
            bool mine=kind==3?d.Ordered(id,true):kind==0?d.Taped(id,true):(d.Self&(1<<id))!=0;
            bool them=kind==3?d.Ordered(id,false):kind==0?d.Taped(id,false):(d.Peers&(1<<id))!=0;
            return mine?them?"나 + 동료":"나":"동료";
        }
        void FindingIcon(int tab,int id,float cx,float cy,float size)
        {
            if(tab==0) ui.TapeIcon(TapeEnd(id),cx,cy,size);
            else if(tab==1) ui.Visitor(id/4,cx-size/2,cy-size/2,size);
            else ui.HabitPin(id/4,cx,cy,size);
        }
        void CatalogDiscoveries()
        {
            var d=Discoveries;
            int tab=journalPage,group=DiscoveryGroup,n=FindingsPerPage,pages=CollectiblePages;
            FindingTabs(tab);
            if(tab>=6) { CrewAlbum(tab); return; }
            if(tab==3) { MenuDiscoveries(); return; }
            if(tab==4) { CostumeDiscoveries(); return; }
            if(tab==5) { RibbonDiscoveries(); return; }
            int w=922/pages;
            for(int i=0;i<pages;i++) {
                float x=51+w*i;
                int count=0;
                for(int j=0;j<n;j++) if(d.Saw(tab,i*n+j)) count++;
                bool on=group==i,hot=Area("nightFindRow"+i,x,286,w-12,133);
                int ink=on?Ink:White;
                if(hot) ui.Box(x-5,281,w-2,143,Aqua,7);
                ui.Badge(x,286,w-12,133,on?Milk:Indigo,7);
                if(tab==0) {
                    int family=0;
                    while(family<15 && NightWork.Department(family)!=i) family++;
                    ItemIcon(family*C.PerFamily+1,x+(w-12)/2,325,59);
                }
                else FindingIcon(tab,i*n,x+(w-12)/2,325,65);
                ui.Words(tab==0?NightWork.Dept[i]+" 무기":tab==1?V.Visitors[i]:H.Impressions[i],
                    x+4,355,w-20,32,20,ink);
                ui.Words(count+" / "+n,x+5,385,w-22,31,18,on?DeepSea:count==n?Aqua:Slate);
            }
            float step=tab==0?81:204;
            for(int j=0;j<n;j++) {
                int id=group*n+j;
                float x=50+j%2*461,y=441+(j/2)*step,height=step-11;
                bool have=d.Saw(tab,id),hot=Area("nightIndex"+id,x,y,447,height);
                int fill=PressColor(journalItem==id,hot,have),ink=PaperText(fill);
                if(hot) ui.Box(x-5,y-5,457,height+10,Aqua,8);
                ui.Badge(x,y,447,height,fill,7);
                NewFindingDot(tab,id,x,y);
                if(tab==0) {
                    ui.TapeIcon(TapeEnd(id),x+39,y+35,47);
                    ui.Words(T.Names[TapeOf(id)],x+72,y+7,157,52,22,ink,Left);
                    ui.Words(T.Results[TapeEnd(id)],x+231,y+8,103,52,20,ink);
                    ui.Words(WhoSaw(tab,id),x+335,y+9,99,50,19,have?Berry:ink);
                } else {
                    ui.Words(tab==1?V.Number(V.First+id):NightWork.Dept[j]+" 특성",x+25,y+14,214,40,22,ink,Left);
                    ui.Words(WhoSaw(tab,id),x+249,y+14,170,40,21,have?Berry:ink,Right);
                    ui.Words(tab==1?V.Names[id]:H.Names[id],x+28,y+58,388,68,32,ink,Left);
                    ui.Words(tab==1?"한 턴  "+V.Rate(V.First+id):H.Replies[j],x+28,y+125,387,45,23,have?DeepSea:ink,Left);
                }
            }
            DiscoveryDetail(tab,journalItem);
        }
        void DiscoveryDetail(int tab,int id)
        {
            var d=Discoveries;
            bool have=d.Saw(tab,id);
            int bit=tab==2?1<<id:0,recipe=TapeOf(id),end=TapeEnd(id);
            string title=tab==0?T.Names[recipe]:tab==1?V.Names[id]:H.Names[id];
            string sub=tab==0?T.Results[end]+"    개조 시  "+T.Rate(recipe,end):
                tab==1?V.Visitors[id/4]+"    "+(char)('A'+id%4):H.Impressions[id/4];
            Paper(985,286,564,552,Milk);
            ui.Badge(1007,308,518,143,Ink,8);
            FindingIcon(tab,id,1086,379,123);
            ui.Words(sub,1169,319,335,49,22,Aqua,Left);
            ui.Words(title,1169,365,335,69,31,White,Left);
            ui.Words(have?"발견   ·   "+WhoSaw(tab,id):"아직 원정에서 못 봤어",1013,452,509,63,25,have?DeepSea:Berry);
            Dashes(1018,516,497,Indigo);
            if(tab==0) {
                ui.Words(NightWork.Dept[recipe/4]+" 무기  +  "+NightWork.Dept[recipe%4]+" 스킬",
                    1018,529,497,48,23,Ink);
                ui.Words(T.Actions[recipe/4]+"    /    "+T.Parts[recipe%4],1018,581,497,43,22,Indigo);
            } else if(tab==1) {
                ui.Words(V.Rules[id].Replace(" · ","\n"),1018,521,497,78,21,Ink);
                ui.Words("만난 뒤  "+V.Weights[id%4]+"%    /    한 턴  "+V.Rate(V.First+id),1018,597,497,43,21,DeepSea);
            } else {
                ui.Words(H.First[id/4]+"    ›    "+H.Replies[id%4],1017,525,499,51,25,Ink);
                for(int i=0;i<3;i++) {
                    bool done=((i==0?d.Ordinary:i==1?d.Reversed:d.Burst)&bit)!=0;
                    ui.Badge(1020+168*i,583,151,48,done?DeepSea:Indigo,5);
                    ui.Words(H.Endings[i]+(done?"  완료":"  ·"),1023+168*i,583,145,46,20,done?Aqua:Milk);
                }
            }
            ui.Words("“"+(tab==0?TapeLines[id]:tab==1?GuestReplies[id]:HabitLines[id])+"”",
                1016,643,499,62,22,Berry);
            DiscoveryPlay();
        }
        void NewFindingDot(int tab,int id,float x,float y)
        {
            if(!recentFinds.Contains((tab,id))) return;
            ui.Oval(x+11,y+11,25,25,Ink);
            ui.Oval(x+11,y+11,18,18,0xff354c);
        }
        void DiscoveryPlay()
        {
            if(CanPrintSouvenir) {
                string label=journalPage==CrewMemory.Tune?NightWork.Dept[repairDept]:journalPage==CrewMemory.Kick?"이 조합":journalPage==CrewMemory.Refill?"컵 발동":journalPage>=6?"기본":journalPage==5?"정상 배송":MaskTicket.Modes[chosenFit];
                Button("nightFindStart",label+" 시연   ›",1013,720,252,72,Sun,23);
                Button("nightFindPrint",printError==null?"C   한 컷 보기":"C   다시 그리기",1275,720,240,72,Aqua,23);
            }
            else Button("nightFindStart",journalPage==CrewMemory.Tune?NightWork.Dept[repairDept]+" 시연하기   ›":
                journalPage==CrewMemory.Kick?"이 조합 시연하기   ›":journalPage==CrewMemory.Refill?"컵 발동 시연하기   ›":journalPage>=6?"기본 시연하기   ›":journalPage==5?"정상 배송 시연하기   ›":journalPage==4?MaskTicket.Modes[chosenFit]+"   시연하기   ›":"이 장면 시연하기    ›",1028,720,477,72,Sun,25);
            ui.Words(journalPage==CrewMemory.Tune?"밑줄은 참여 부서   ·   점은 부서 공통 기록":CanPrintSouvenir?"시연은 연습용이야. 한 컷에는 내 기록을 담아.":journalPage>=4?"직접 목격하면 한 컷을 저장할 수 있어.":"시연은 수집에 포함되지 않아.",1017,792,498,41,19,DeepSea);
            ui.Words("정규 원정의 보스 정산 때만 기록해.     ·     PgUp / PgDn    묶음 이동",54,847,
                discoveryGain==0?1482:912,46,20,Milk);
            if(discoveryGain==0) return;
            int index=recentFinds.IndexOf((journalPage,journalItem));
            string progress=index<0?discoveryGain+"개":(index+1)+" / "+discoveryGain;
            if(discoveryGain==1 && index==0)
                ui.Words("이번 원정의 새 발견   1 / 1",991,844,546,48,21,Sun);
            else
                Button("nightFindNext","N    이번 원정의 새 발견    "+progress+"    ›",991,845,546,47,Aqua,21);
        }
    }
}

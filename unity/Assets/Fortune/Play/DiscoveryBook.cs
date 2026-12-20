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
        static readonly string[] DiscoveryTabs={"T   개조","U   손님","K   직업병","L   비밀 메뉴"};
        static readonly Reel[] DiscoveryLists={Reel.Tape,Reel.Visitors,Reel.Habits,Reel.Recipes};
        // This strip lasts through journal browsing and previews, until a new
        // scored run starts. Permanent stamps are the only data written.
        readonly List<(int tab,int entry)> recentFinds=new List<(int,int)>();
        int discoveryGain => recentFinds.Count;
        int latestSection => recentFinds[0].tab;
        int latestEntry => recentFinds[0].entry;
        int titleGain,latestTitle;
        bool HasNewRecords => discoveryGain>0 || titleGain>0;
        // The last six highlights compare outcomes, not additional recipes.
        static int CollectibleCount(int tab) => tab==3?NightRecipe.Count:SceneRack.Get(DiscoveryLists[tab]).Count;
        int CollectiblePages => CollectibleCount(journalPage)/DiscoveryPage.PerPage;
        void TallyDiscoveries(NightStamps earlier)
        {
            int count=Discoveries.Count-earlier.Discoveries.Count;
            int newTitles=Stamps.UnlockedCount-earlier.UnlockedCount;
            if(newTitles>0) {
                titleGain+=newTitles;
                for(int i=NightStamps.Titles-1;i>=0;i--) if(Stamps.Unlocked(i) && !earlier.Unlocked(i)) {
                    latestTitle=i; break;
                }
            }
            if(count<=0) return;
            for(int i=0;i<DiscoveryLists.Length;i++) {
                for(int j=CollectibleCount(i)-1;j>=0;j--) {
                    if(Discoveries.Saw(i,j) && !earlier.Discoveries.Saw(i,j))
                        recentFinds.Insert(0,(i,j));
                }
            }
        }
        void ResultFindings()
        {
            string label=discoveryGain==0?"새 칭호  +"+titleGain:"사고첩  +"+discoveryGain+(titleGain>0?"    칭호  +"+titleGain:"");
            if(network) {
                ui.Badge(763,23,327,58,Aqua,10);
                ui.Words(label,770,22,310,57,22,Ink);
            } else Button("nightNewFinds",label+"  ›",763,23,327,58,Sun,22);
        }
        NightFindings Discoveries => Stamps.Discoveries;
        SceneRack.Entry DiscoveryPage => SceneRack.Get(DiscoveryLists[journalPage]);
        int DiscoveryGroup => journalItem/DiscoveryPage.PerPage;
        static int TapeOf(int index)
        {
            int pos=index%10;
            return index/10*4+(pos<4?pos/2:pos<7?2:3);
        }
        static int TapeEnd(int index) => index-T.Clip(TapeOf(index),0);
        void OpenDiscoveries(int tab,int entry=-1)
        {
            journalTab=7; journalPage=tab;
            if(entry<0) {
                for(int i=0;i<CollectibleCount(tab);i++) if(Discoveries.Saw(tab,i)) { entry=i; break; }
            }
            journalItem=Math.Max(0,entry);
            ClearChoices(options); focus=0;
        }
        void BrowseDiscovery(int delta)
        {
            int pages=CollectiblePages;
            OpenDiscoveries(journalPage,((DiscoveryGroup+delta+pages)%pages)*DiscoveryPage.PerPage);
        }
        void DiscoveryAction(string id)
        {
            if(id=="nightFindNext" && discoveryGain>0) {
                int current=recentFinds.IndexOf((journalPage,journalItem));
                var next=recentFinds[(current+1)%discoveryGain];
                OpenDiscoveries(next.tab,next.entry);
                return;
            }
            if(id=="nightFindStart") { fromStamps=true; PlaySample(DiscoveryPage.Start+journalItem); return; }
            if(id=="nightFindTitle") { int title=journalPage==3?28+DiscoveryGroup:16+2*journalPage; journalTab=6; OpenStamps(4); journalItem=title; return; }
            int at=id[id.Length-1]-'0';
            if(id.StartsWith("nightFindTab",StringComparison.Ordinal) && (uint)at<DiscoveryTabs.Length)
                OpenDiscoveries(at);
            else if(id.StartsWith("nightFindRow",StringComparison.Ordinal) && (uint)at<CollectiblePages)
                OpenDiscoveries(journalPage,at*DiscoveryPage.PerPage);
        }
        string WhoSaw(int kind,int id)
        {
            var d=Discoveries;
            if(!d.Saw(kind,id)) return "미발견";
            if(kind==1) return "함께 목격";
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
            int tab=journalPage,group=DiscoveryGroup,n=DiscoveryPage.PerPage,pages=CollectiblePages;
            for(int i=0;i<DiscoveryTabs.Length;i++) {
                int count=i==0?d.TapeCount:i==1?d.GuestCount:i==2?d.HabitCount:d.MenuCount;
                Button("nightFindTab"+i,DiscoveryTabs[i]+"   "+count+" / "+CollectibleCount(i),
                    52+226*i,206,i==3?235:215,59,i==tab?Sun:Indigo,22);
            }
            ui.Words("사고첩    "+d.Count+" / "+NightFindings.Total,994,202,303,66,29,Sun,Left);
            Button("nightFindTitle","칭호 보기    ›",1300,206,245,59,Aqua,22);
            if(tab==3) { MenuDiscoveries(); return; }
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
            Button("nightFindStart","이 장면 시연하기    ›",1028,720,477,72,Sun,25);
            ui.Words("시연은 수집에 포함되지 않아.",1017,792,498,41,19,DeepSea);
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

using System;
using UnityEngine;
using C=Sillyeok.NightCatalog;
using static Sillyeok.Board;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        static readonly string[] StampTabs={"난이도","부업","합작기","검은 표","사원증","금박 표","짝짝이","방송","약관"};
        NightStamps Stamps => Notes.Stamps;
        int stampLeg,stampHero;
        string stampFile;

        void OpenStamps(int tab)
        {
            journalPage=tab;
            journalItem=tab==0?2:tab==4?Math.Max(0,Stamps.Title-1):0;
            stampLeg=0; stampHero=selected; stampFile=null;
            focus=0; ClearChoices(options);
        }

        void StampAction(string id)
        {
            if(id.StartsWith("nightSealPage",StringComparison.Ordinal)) {
                int tab=id[id.Length-1]-'0';
                if((uint)tab<StampTabs.Length) OpenStamps(tab);
                return;
            }
            if((journalPage==7 || journalPage==8) && id.StartsWith("nightSealShow",StringComparison.Ordinal) &&
                int.TryParse(id.Substring(13),out int clip) && (uint)clip<(journalPage==8?ClauseTicket.Count:SignalTicket.Count)*2) {
                fromStamps=true; PlaySample((journalPage==8?TurnSample.ClauseStart:TurnSample.SignalStart)+clip); return;
            }
            if(journalPage==6) {
                if(id.StartsWith("nightSealHead",StringComparison.Ordinal)) {
                    int head=id[id.Length-1]-'0';
                    if((uint)head<4) { stampLeg=head; journalItem=0; }
                } else if(id=="nightSealPlayGear") {
                    fromStamps=true; PlaySample(TurnSample.MixStart+stampLeg*16+journalItem);
                }
                return;
            }
            if(journalPage==5 && id.StartsWith("nightSealGold",StringComparison.Ordinal)) {
                int code=id[id.Length-1]-'0';
                if((uint)code<GoldTicket.Count) { fromStamps=true; PlaySample(TurnSample.GoldStart+code); }
                return;
            }
            if(id.StartsWith("nightSealLeg",StringComparison.Ordinal) && journalPage==1) {
                stampLeg=id[id.Length-1]-'0'; journalItem=0;
            } else if(id=="nightSealGo" && journalPage==1) {
                int enemy=4*(journalItem/3)+journalItem%3;
                journalTab=2; journalPage=stampLeg; journalItem=enemy; streetInfo=focus=0; ClearChoices(options);
            } else if(id=="nightSealDemo" && journalPage==3) {
                fromStamps=true; PlaySample(TurnSample.BlackStart+journalItem);
            } else if(journalPage==4) {
                if(id.Length==13 && id.StartsWith("nightSealJob",StringComparison.Ordinal) &&
                    (uint)(id[12]-'0')<NightStamps.Titles/12) {
                    int start=12*(id[id.Length-1]-'0');
                    int wear=Stamps.Title-1;
                    journalItem=wear>=start && wear<start+12?wear:start;
                    focus=0; ClearChoices(options);
                } else if(id=="nightSealWear") {
                    int title=journalItem+1;
                    if(journal.SetTitle(Stamps.Title==title?0:title)) { stampFile=null; Tone(5,.5f); }
                    else Say("수첩에 칭호를 저장하지 못했어.");
                } else if(id=="nightSealHero") {
                    stampHero=(stampHero+1)%4; stampFile=null;
                } else if(id=="nightSealPrint") {
                    if(stampFile!=null) OpenPrintDirectory();
                    else if(journal.Writable) PrintPass();
                }
            }
        }

        void CatalogStamps()
        {
            Button("nightPrev","이전",49,201,139,56,Milk,21);
            Button("nightNext","다음",1414,201,139,56,Milk,21);
            for(int i=0;i<StampTabs.Length;i++) {
                string count=i==0?Stamps.ClearedShifts+" / 6":i==1?Stamps.JobsDone+" / 90":
                    i==2?Stamps.Levels+" / 64":i==3?C.Bits(Stamps.Black)+" / 12":i==4?Stamps.UnlockedCount+" / "+NightStamps.Titles:
                    i==5?C.Bits(Stamps.Gold)+" / 4":i==6?Stamps.GearCount+" / 64":C.Bits(i==7?Stamps.Broadcasts:Stamps.Clauses)+" / 6";
                float x=198+i*135;
                bool selectedTab=journalPage==i;
                bool hot=Area("nightSealPage"+i,x,196,126,68);
                if(hot) ui.Box(x-4,192,134,76,Milk,8);
                ui.Badge(x,196,126,68,hot?Sun:selectedTab?Aqua:Indigo,7);
                ui.Words(StampTabs[i],x+5,198,116,33,20,hot || selectedTab?Ink:Milk);
                ui.Words(count,x+5,229,116,30,18,hot || selectedTab?Indigo:Slate);
            }
            switch(journalPage) {
                case 0: ShiftRecords(); break;
                case 1: StreetStamps(); break;
                case 2: ContractStamps(); break;
                case 3: TicketStamps(); break;
                case 4: StaffTitles(); break;
                case 5: GoldGallery(false,true); break;
                case 6: GearStamps(); break;
                case 7: case 8: InsertCards(journalPage==8,false,true); break;
            }
        }

        static int PaperText(int fill) => fill==Ink || fill==Indigo?White:Ink;
        static int PressColor(bool focus,bool hot,bool earned) => focus?Sun:hot?Aqua:earned?Milk:Indigo;
        void ShiftRecords()
        {
            int row=journalItem,level=Shift.Order[row],map=Stamps.Bosses[level];
            Paper(48,284,658,573,Milk);
            ui.Words("근무조",94,296,177,50,23,Ink,Left);
            ui.Words("완주",306,296,112,50,22,Ink);
            ui.Words("퇴근",428,296,112,50,22,Ink);
            ui.Words("퇴근율",550,296,117,50,22,Ink);
            for(int i=0;i<Shift.Count;i++) {
                int id=Shift.Order[i],trips=Stamps.Trips[id],wins=Stamps.Exits[id];
                float y=355+i*69;
                bool hot=Area("nightIndex"+i,81,y,589,60);
                int fill=i==row?Sun:hot?Aqua:trips>0?DeepSea:Indigo;
                int ink=i==row || hot?Ink:Milk;
                ui.Badge(81,y,589,60,fill,7);
                ui.Words(Shift.Names[id],106,y,140,58,26,ink,Left);
                ui.Words(trips.ToString(),306,y,112,58,23,ink);
                ui.Words(wins.ToString(),428,y,112,58,23,ink);
                ui.Words(trips==0?"—":(wins*100.0/trips).ToString("0.#")+"%",550,y,117,58,23,ink);
            }
            int older=Notes.Completed-Stamps.AllTrips;
            string note=older>0?"난이도 기록이 없는 완주 "+older+"회는 전체에만 포함":"연습과 시연은 빼고, 끝까지 달린 판만 집계해.";
            ui.Words(note,81,778,586,51,20,DeepSea);
            ui.Words(Shift.Names[level]+"    /    "+Shift.Rules[level],740,274,483,58,26,Sun,Left);
            ui.Words("보스 격파    "+C.Bits(map)+" / 30",1224,274,316,58,23,Aqua,Right);
            for(int g=0;g<6;g++) {
                float y=340+g*78;
                ui.Box(733,y,814,73,Ink,0,.87f);
                ui.Words(C.Section[g],747,y,165,72,20,Milk,Left);
                for(int j=0;j<5;j++) {
                    int zone=g*5+j;
                    bool won=(map&(1<<zone))!=0;
                    float x=924+j*124;
                    ui.Box(x,y+4,116,65,won?Milk:Indigo,3);
                    ui.Rival(zone*4+3,x+58,y+68,110,61,false,won?1:.62f);
                    if(won) {
                        ui.Oval(x+17,y+20,29,29,Berry);
                        ui.Words("승",x+4,y+4,26,30,16,White);
                    }
                }
            }
            ui.Words(Stamps.Unlocked(row)?"칭호 획득   ·   "+NightStamps.Names[row]:
                "이 난이도에서 퇴근하면   ‘"+NightStamps.Names[row]+"’",740,806,800,55,22,Milk);
        }

        void StreetStamps()
        {
            for(int i=0;i<6;i++)
                Button("nightSealLeg"+i,C.Section[i],51+250*i,276,244,52,stampLeg==i?Sun:Milk,21);
            int z=stampLeg*5+journalItem/3,task=NightWork.Task(z,journalItem%3);
            for(int r=0;r<5;r++) {
                float y=342+r*102;
                int zone=stampLeg*5+r;
                ui.Box(51,y,218,94,Ink,4);
                ui.Panorama(Roads[zone],.5f,55,y+4,210,54);
                ui.Words(C.Zone[zone],56,y+59,208,32,19,Milk);
                for(int i=0;i<3;i++) {
                    float x=277+i*246;
                    int idx=r*3+i,job=NightWork.Task(zone,i);
                    bool hot=Area("nightIndex"+idx,x,y,238,94);
                    bool done=(Stamps.Jobs[zone]&(1<<i))!=0;
                    int fill=PressColor(idx==journalItem,hot,done);
                    ui.Box(x,y,238,94,fill,4);
                    int ink=PaperText(fill);
                    ui.Words((i+1)+"길    "+(done?"도장 받음":Notes.Visited(4*zone+i)?"재도전":"미방문"),
                        x+13,y+6,210,34,18,done?Berry:ink);
                    ui.Words(NightWork.Titles[job],x+9,y+37,220,47,24,ink);
                }
            }
            Paper(1032,341,521,504,Milk);
            ui.Words(C.Zone[z]+"    /    "+(1+journalItem%3)+"길",1060,348,469,62,24,DeepSea);
            RoadPreview(z*4+journalItem%3,1063,412,461,179);
            ui.Words(NightWork.Titles[task],1055,596,474,57,29,Berry);
            ui.Words(NightWork.Jobs[task],1054,648,478,52,23,Ink);
            ui.Words("함께 달성   ·   연습은 기록되지 않아.",1056,697,476,41,19,DeepSea);
            Button("nightSealGo","구역 도감과 연습  ›",1072,751,440,65,Sun,23);
        }

        void ContractStamps()
        {
            int index=journalItem,lead=index/4,assist=index%4,marks=Stamps.Contracts[index];
            ui.Words("주역 ＼ 보조",47,285,151,55,21,White);
            for(int i=0;i<4;i++) {
                ui.Words(NightWork.Dept[i],202+204*i,285,198,56,23,Aqua);
                ui.Words(NightWork.Dept[i],39,344+124*i,156,115,23,Sun);
            }
            for(int i=0;i<16;i++) {
                int bits=Stamps.Contracts[i];
                float x=202+204*(i%4),y=344+124*(i/4);
                bool hot=Area("nightIndex"+i,x,y,196,115);
                int fill=PressColor(index==i,hot,bits!=0),ink=PaperText(fill);
                ui.Box(x,y,196,115,fill,5);
                ui.Words(NightWork.Names[i],x+6,y+6,184,51,22,ink);
                for(int rank=0;rank<4;rank++) {
                    bool signed=(bits&(1<<rank))!=0;
                    float dx=x+35+42*rank;
                    ui.Oval(dx,y+79,35,35,signed?Berry:ink,signed?0:2);
                    ui.Words((rank+1).ToString(),dx-18,y+59,36,38,19,signed?White:ink);
                }
            }
            Paper(1035,284,517,571,Milk);
            ui.Words(NightWork.Dept[lead]+"  ×  "+NightWork.Dept[assist],1064,305,454,50,23,DeepSea);
            ui.Words(NightWork.Names[index],1061,351,461,70,36,Ink);
            Dashes(1070,436,446,Ink);
            ui.Words(NightWork.Lead[lead],1060,455,462,48,22,Berry);
            for(int i=0;i<4;i++) {
                float y=513+i*59;
                int bonus=NightWork.Bonus(assist,i+1);
                bool seen=(marks&(1<<i))!=0;
                ui.Badge(1069,y,447,51,seen?DeepSea:Indigo,6);
                ui.Words((i+1)+"단계",1077,y,86,50,19,seen?Aqua:Milk);
                ui.Words(NightWork.Assist[assist]+bonus,1163,y,344,50,19,White);
            }
            ui.Words("내가 발동한 단계에만 도장을 찍어.\n변형 · 2세트 · 3세트마다 한 단계씩!",1062,756,465,81,20,DeepSea);
        }

        void TicketStamps()
        {
            for(int i=0;i<BlackTicket.Count;i++) {
                float x=51+(i%3)*323,y=289+(i/3)*141;
                int stub=BlackTicket.First+i;
                bool hot=Area("nightIndex"+i,x,y,312,130);
                bool have=(Stamps.Black&(1<<i))!=0;
                int fill=PressColor(journalItem==i,hot,have),ink=PaperText(fill);
                ui.Badge(x,y,312,130,fill,9);
                ui.Words(BlackTicket.Number(stub),x+26,y+7,119,38,21,ink,Left);
                ui.Words(BlackTicket.Rate(stub),x+148,y+7,136,38,21,ink,Right);
                ui.Words(BlackTicket.Names[i],x+9,y+41,292,47,26,ink);
                ui.Words(have?"목격 완료":"아직 못 봤어",x+12,y+87,283,35,18,have?Berry:ink);
            }
            Paper(1037,286,513,568,Milk);
            int pick=journalItem,id=BlackTicket.First+pick;
            bool owned=(Stamps.Black&(1<<pick))!=0;
            ui.Box(1066,316,455,164,Ink,5);
            ui.Portrait(pick%2==0,pick%4,1083,319,155,false);
            ui.Words(BlackTicket.Number(id),1254,320,240,59,29,Aqua);
            ui.Words(BlackTicket.Rate(id),1241,367,267,95,51,Sun);
            ui.Words(BlackTicket.Names[pick],1059,493,468,65,33,Berry);
            ui.Words(BlackTicket.Rules[pick].Replace(" · ","\n"),1055,551,477,111,22,Ink);
            ui.Words(owned?"원정 중 목격한 표야.":"시연은 수집 기록에 들어가지 않아.",1063,675,455,57,20,DeepSea);
            Button("nightSealDemo","이 표 시연하기   ›",1071,749,442,72,Sun,24);
        }
    }
}

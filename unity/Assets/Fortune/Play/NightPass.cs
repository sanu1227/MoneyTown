using System;
using UnityEngine;
using C=Sillyeok.NightCatalog;
using static Sillyeok.Board;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        void StaffTitles()
        {
            int worn=Stamps.Title-1;
            int page=journalItem/12,first=page*12;
            for(int tab=0;tab<NightStamps.Titles/12;tab++) {
                string label=tab==0?"근무":tab==1?"사고":tab==2?"비밀 메뉴":tab==3?"탈 · 리본":tab==4?"동료":tab==5?"뒤풀이":"막차";
                int unlocked=0;
                for(int i=0;i<12;i++) if(Stamps.Unlocked(tab*12+i)) unlocked++;
                Button("nightSealJob"+tab,label+"   "+unlocked+"/12",50+131*tab,285,125,61,page==tab?Sun:Indigo,19);
            }
            for(int i=first;i<first+12;i++) {
                bool earned=Stamps.Unlocked(i);
                float x=50+225*(i%4),y=364+162*((i-first)/4);
                bool hot=Area("nightIndex"+i,x,y,215,153);
                int fill=PressColor(i==journalItem,hot,earned),ink=PaperText(fill);
                ui.Box(x,y,215,153,fill,6);
                ui.Words(NightStamps.Names[i],x+8,y+10,199,51,24,ink);
                ui.Words(NightStamps.Goal(i),x+9,y+63,197,36,19,ink);
                ui.Words(worn==i?"착용 중":earned?"획득!":Stamps.Current(i)+" / "+NightStamps.Need(i),
                    x+10,y+105,195,34,20,earned?Berry:ink);
            }
            Paper(967,282,584,573,Milk);
            ui.Badge(989,309,533,63,Ink);
            ui.Words("파도랜드    /    폐장조 사원증",1013,309,485,59,24,Sun);
            ui.Art("Daybreak",-1,999,385,516,191);
            ui.Portrait(true,stampHero,1009,387,190,false);
            ui.Badge(1197,414,305,54,Ink,7);
            ui.Words(Roster.Names[stampHero],1205,418,290,44,26,White);
            ui.Badge(1197,481,305,55,Sun,7);
            ui.Words(worn<0?"수습 사원":NightStamps.Names[worn],1205,486,290,44,24,Ink);
            ui.Words(worn<0?"내가 맡은 구역이 어디더라?":NightStamps.Quips[worn],
                990,579,533,62,23,Ink);
            Dashes(994,640,524,Ink);
            Button("nightSealHero","사진 바꾸기",995,663,230,63,Indigo,21);
            bool open=Stamps.Unlocked(journalItem);
            Button("nightSealWear",!open?"조건 미달":journalItem==worn?"칭호 떼기":"선택한 칭호 달기",
                1231,663,294,63,Aqua,22,open && journal.Writable);
            Button("nightSealPrint",stampFile==null?"P    내 사원증 저장   ·   PNG":"P    저장한 폴더 열기",995,751,526,68,Sun,23,journal.Writable);
        }

        void PrintPass()
        {
            Texture2D result=null;
            try {
                result=NewsPrint.Render(this,b=>{
                    b.Begin();
                    DrawPass(b,stampHero,Notes);
                    b.End();
                });
                stampFile=NewsPrint.Save(result,PrintDirectory,pass:true);
                Say("사원증 저장 완료!");
                Tone(5,.55f);
            } catch(Exception error) {
                Debug.LogWarning("Staff pass "+error.GetType().Name);
                Say("사원증을 저장하지 못했어. 폴더를 확인해 줘.");
            } finally {
                if(result) Destroy(result);
                ClearChoices(options);
            }
        }

        // Only use ingredients from a dish that earned this title. This
        // also keeps the exported image independent of the current session.
        static int PassMenu(NightStamps stats)
        {
            int title=stats.Title-1;
            if(title<24 || title>=36) return -1;
            var d=stats.Discoveries;
            for(int id=0;id<NightRecipe.Count;id++) {
                bool mine=d.Ordered(id,true),peer=d.Ordered(id,false);
                if(title==24?mine:title==25?peer:title==26?mine && peer:
                    (title==27 || id/NightFindings.MenuPageSize==title-28) && (mine||peer)) return id;
            }
            return -1;
        }

        static int PassKeepsake(NightStamps stats)
        {
            int title=stats.Title-1;
            var d=stats.Discoveries;
            if(title<36) return -1;
            if(title>=48) {
                int tab=title>=78?CrewMemory.Tune:title>=72?CrewMemory.Kick:6+(title-48)/4;
                for(int i=0;i<CrewMemory.Slots(tab);i++) {
                    var a=d.Crew(tab,i);
                    if(!a.Seen) continue;
                    if(title>=72) {
                        if((title==72 || title==78) && !a.Self) continue;
                        if(title==73 && (a.Outcomes&(1<<NightKick.Toe))==0) continue;
                        if(title==79 && (a.Outcomes&(1<<NightTune.Cross))==0) continue;
                        if(title==81 && a.Weapons!=15) continue;
                    } else if(title%4==0 && !a.Self || title%4==1 && (a.Outcomes&2)==0) continue;
                    return i;
                }
                return -1;
            }
            if(title<42) {
                for(int i=0;i<MaskTicket.Suits;i++) {
                    if(!d.HasSuit(i) || title==37 && !d.HasFit(i,MaskTicket.Backwards) ||
                        title==38 && !d.HasFit(i,MaskTicket.Giant)) continue;
                    if(title==39 && !(d.HasFit(i,0) && d.HasFit(i,1) && d.HasFit(i,2))) continue;
                    return i;
                }
            } else for(int i=0;i<NightRibbon.Count;i++) {
                var note=d.Ribbon(i);
                if(note.Seen && (title!=42 || note.Self) && (title!=43 || note.Peer) &&
                    (title!=44 || note.Self && note.Peer)) return i;
            }
            return -1;
        }

        // Fixed game data only. In particular, the image has no network
        // nickname, journey ID, user-supplied text, path or room code.
        static void DrawPass(Board b,int hero,NightBook book)
        {
            var stats=book.Stamps;
            int title=stats.Title-1,accent=Colors[hero];
            b.Art("Daybreak",-1,0,0,1600,900);
            b.Box(0,0,1600,900,Ink,0,.47f);
            b.Box(92,65,1427,787,Ink,0,.66f);
            b.Box(76,48,1436,788,Ink);
            b.Box(84,56,1420,772,Milk);
            b.Box(84,56,1420,129,Ink);
            b.Box(104,77,64,85,accent,9);
            b.Box(162,77,32,85,Sun,9);
            b.Words("파도랜드   /   폐장조",225,63,660,109,52,White,Left);
            b.Words("사 원 증",1105,63,325,109,51,Sun,Right);
            b.Box(117,219,548,574,Ink);
            b.Art("Daybreak",-1,125,227,532,558);
            b.Portrait(true,hero,126,248,531,false);
            b.Badge(132,692,518,84,Sun);
            b.Words(Roster.Names[hero],149,695,484,73,44,Ink);
            for(int i=0;i<15;i++) b.Box(697,222+i*39,3,21,Indigo,0,.65f);
            b.Badge(740,223,705,108,Ink);
            int menu=PassMenu(stats),souvenir=PassKeepsake(stats);
            bool framed=menu>=0 || souvenir>=0;
            if(menu>=0) {
                b.Item(NightRecipe.First(menu),807,275,82,1,-9);
                b.Item(NightRecipe.Second(menu),1378,275,82,1,9);
            } else if(souvenir>=0 && title>=48) {
                int tab=title>=78?CrewMemory.Tune:title>=72?CrewMemory.Kick:6+(title-48)/4;
                var memory=stats.Discoveries.Crew(tab,souvenir);
                CrewToken(b,tab,CrewModel(tab,souvenir,memory),807,271,100);
                b.Portrait(true,memory.Owner,1333,229,92,false);
            } else if(souvenir>=0 && title<42) {
                b.Rival(MaskTicket.Boss(souvenir),808,317,98,90,false,rim:2);
                b.Item(MaskTicket.Family[souvenir]*C.PerFamily+1,1377,275,82,1,9);
            } else if(souvenir>=0) {
                b.Item(stats.Discoveries.Ribbon(souvenir).Gift,806,275,85,1,-9);
                DrawBow(b,souvenir,1379,272,94);
            }
            b.Words(title<0?"수습 사원":NightStamps.Names[title],framed?865:755,224,framed?455:675,99,54,Aqua);
            b.Words("“"+(title<0?"내가 맡은 구역이 어디더라?":NightStamps.Quips[title])+"”",
                739,343,705,84,31,Ink);
            bool finds=title>=16;
            var d=stats.Discoveries;
            bool menus=title>=24 && title<36;
            string[] labels=menus?new[]{"내 메뉴","동료 메뉴","둘 다 발동","비밀 메뉴"}:finds?new[]{"개조 결과","손님 결말","직업병","사고첩"}:new[]{"부업 도장","합작기 단계","보스 격파","검은 표"};
            int[] values=menus?new[]{NightFindings.Sum(d.SelfMenus),NightFindings.Sum(d.PeerMenus),d.Matched,d.MenuCount}:finds?new[]{d.TapeCount,d.GuestCount,d.HabitCount,d.Count}:new[]{stats.JobsDone,stats.Levels,stats.Stages,C.Bits(stats.Black)};
            int[] max=menus?new[]{48,48,48,48}:finds?new[]{40,24,24,NightFindings.Total}:new[]{90,64,30,12};
            if(title>=48) {
                int tab=title>=78?CrewMemory.Tune:title>=72?CrewMemory.Kick:6+(title-48)/4,total=CrewMemory.Slots(tab);
                labels=new[]{"내 "+CrewSeries(tab),"동료 출연","함께 수집","사고첩"};
                values=new[]{d.CrewCount(tab,1),d.CrewCount(tab,2),d.CrewCount(tab),d.Count};
                max=new[]{total,total,total,NightFindings.Total};
                if(tab==CrewMemory.Charm) { labels[3]="고리 조합"; values[3]=d.Clasps; max[3]=NightCharm.Rings*total; }
                if(tab==CrewMemory.Tune) { labels[3]="수리 조합"; values[3]=d.RepairTeams; max[3]=NightTune.Count; }
                if(tab==CrewMemory.Kick) { labels[3]="신발 종류"; values[3]=d.KickKinds(true); max[3]=16; }
                if(tab==CrewMemory.Rescue) { labels[3]="무기 조합"; values[3]=d.Dispatches; max[3]=NightRescue.Count; }
            } else if(title>=42) {
                labels=new[]{"내 리본","동료 리본","같은 조합","리본 수집"};
                values=new[]{d.RibbonTypes(1),d.RibbonTypes(2),d.RibbonTypes(3),d.RibbonCount};
                max=new[]{64,64,64,64};
            } else if(title>=36) {
                labels=new[]{"구간","탈 수집","세 결말","착용 결과"};
                values=new[]{d.VisitedGroups,d.CostumeCount,d.TripleCount,d.FitCount};
                max=new[]{MaskTicket.Groups,MaskTicket.Suits,MaskTicket.Suits,MaskTicket.Count};
            }
            for(int i=0;i<4;i++) {
                float x=746+176*i;
                b.Box(x,443,162,130,Indigo,4);
                b.Words(labels[i],x+2,449,158,52,25,Milk);
                b.Words(values[i]+" / "+max[i],x+2,502,158,57,30,Sun);
            }
            b.Words("퇴근한 난이도",747,580,318,62,26,DeepSea,Left);
            b.Words("누적 퇴근   "+book.Escaped+"회",1039,580,397,62,26,Berry,Right);
            for(int i=0;i<Shift.Count;i++) {
                float x=800+115*i;
                int difficulty=Shift.Order[i];
                bool done=stats.Exits[difficulty]>0;
                int color=done?Berry:Indigo;
                b.Oval(x,710,103,103,color,done?0:3);
                b.Oval(x,710,88,88,done?White:color,2);
                b.Words(Shift.Names[difficulty],x-65,684,130,51,24,done?Milk:color,rotation:done?-8:0);
            }
        }
    }
}

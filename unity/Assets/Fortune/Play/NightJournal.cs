using System;
using UnityEngine;
using static Sillyeok.Board;
using C=Sillyeok.NightCatalog;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        static readonly string[] JournalTitles={"진행 상황","부품 도감","구역 도감","명찰","휴게실","엽서첩","도장판","사고첩"};

        void DrawJournal()
        {
            if(ShowingPrint) { DrawNews(); return; }
            ui.Art("Backstage",-1,0,0,1600,900);
            ui.Box(0,0,1600,900,Ink,0,.75f);
            NightTop("모험","모험 기록");
            ui.Words("보스전 "+Notes.Shifts+"회    ·    최종 승리 "+Notes.Escaped+"회",817,15,480,67,25,Aqua,Right);
            Button("nightHome",journalCaller!=null?"Esc   결과로":"뒤로",1342,19,213,64,Milk,24);
            for(int i=0;i<JournalTitles.Length;i++) Button("nightBook"+i,(i+1)+"    "+JournalTitles[i],
                48+i*189,119,179,64,i==journalTab?Sun:Indigo,23);
            switch(journalTab) {
                case 1: CatalogItems(); break;
                case 2: CatalogZones(); break;
                case 3: CatalogPins(); break;
                case 4: CatalogWall(); break;
                case 5: CatalogPosts(); break;
                case 6: CatalogStamps(); break;
                case 7: CatalogDiscoveries(); break;
                default: CatalogProgress(); break;
            }
            if(!journal.Writable) SaveNotice();
        }

        void JournalArrows(string heading,int total,string tip)
        {
            Button("nightPrev","이전",52,209,139,55,Milk,22);
            ui.Words(No(journalPage+1)+" / "+No(total)+"    "+heading,206,203,459,62,27,Sun);
            Button("nightNext","다음",676,209,139,55,Milk,22);
            ui.Words(tip,863,199,676,70,21,White,Right);
        }

        void CatalogProgress()
        {
            var b=Notes;
            Paper(47,216,704,619,Milk);
            ui.Words("수집 현황",89,242,361,68,37,Ink,Left);
            ui.Words("완주 "+b.Completed+"회",450,249,247,52,27,DeepSea,Right);
            Dashes(91,330,605,Ink);
            int line=0;
            void Score(string what,int count,int goal) {
                float y=358+line++*56;
                ui.Words(what,94,y,184,48,23,Ink,Left);
                ui.Box(290,y+16,241,16,0xd2cfcc);
                if(count>0) ui.Box(290,y+16,Math.Max(3,241f*count/goal),16,count==goal?Berry:StampBlue);
                ui.Words(count+"  /  "+goal,540,y,151,49,22,Indigo,Right);
            }
            Score("획득한 부품",b.Found,224);
            Score("발동한 부품",b.Activated,224);
            Score("스킬 변형",C.Bits(b.Forms),32);
            Score("2세트 발동",C.Bits(b.Pairs),16);
            Score("3세트 발동",C.Bits(b.Triples),16);
            Score("마주친 상대",b.Met,120);
            Score("만난 보스",b.Bosses,30);
            Score("받은 명찰",C.Bits(b.Badges),16);

            Paper(784,216,765,619,Indigo);
            ui.Words("보스전 보상",831,240,392,76,34,Sun,Left);
            ui.Words(b.NextGoal==0?"모두 획득":"다음 보상까지 "+(b.NextGoal-b.Shifts)+"회",1215,250,288,52,24,Aqua,Right);
            ui.Words("승패와 관계없이 보스전을 마치면 1회로 계산합니다.",832,315,665,49,23,White,Left);
            for(int i=0;i<5;i++) {
                int milestone=MailGoal(i);
                bool full=b.Shifts>=milestone;
                bool hot=Area("nightPost"+(7+i),828+i*136,389,121,54);
                ui.Badge(828+i*136,389,121,54,hot?Sun:full?Aqua:Ink);
                ui.Words(milestone+(i==4?"  금테":"회"),830+i*136,389,115,52,21,hot||full?Ink:Slate);
            }
            ui.Words("보상을 선택하면 엽서를 볼 수 있습니다.",832,456,667,51,22,Milk,Left);
            Dashes(833,521,661,Slate);
            ui.Words("첫 합동기 때 켜지는 장치     /     친구들과 공유",835,536,660,46,22,Aqua,Left);
            for(int i=0;i<5;i++) {
                bool has=(b.Shelf&(1<<i))!=0;
                float y=584+i*43;
                ui.Words(has?C.Machine[i]:"미도착",835,y,180,41,21,has?Sun:Slate,Left);
                ui.Words(C.MachineRule[i],1028,y,473,41,19,has?White:Slate,Left);
            }
        }

        static int IndexCode(int family,int part)
        {
            if(part<14) return family*14+part;
            if(part<16) return C.FormBase+family*2+part-14;
            return C.SuitBase+family*2+part-16;
        }
        static string IndexKind(int part) => part<14?C.Category[part]:part<16?"변형":(part-14)+"세트";
        static string Pairing(int family,int alternate) =>
            C.Family[family]+" 무기  +  "+C.Family[alternate==0?family:C.Partners[family]]+" 스킬";
        static string FusionRule(int family,int part)
        {
            if(part<14) return C.About[family];
            if(part<16) return Pairing(family,part-14);
            return C.Family[family]+" 머리 · 작업복 · 신발 중 "+(part-14)+"개 착용";
        }
        bool Discovered(int code) => code<C.FormBase?Notes.Has(code):code<C.SuitBase?
            (Notes.Forms&(1<<(code-C.FormBase)))!=0:((code%2==0?Notes.Pairs:Notes.Triples)&(1<<((code-C.SuitBase)/2)))!=0;
        void CatalogItems()
        {
            int family=journalPage,part=journalItem;
            JournalArrows(C.Family[family]+" 계열",16,"부품을 눌러 효과 확인     /     PgUp · PgDn   계열 전환");
            for(int i=0;i<18;i++) {
                int code=IndexCode(family,i);
                float x=49+i%3*296,y=290+i/3*94;
                bool picked=i==part,got=Discovered(code);
                bool hot=Area("nightIndex"+i,x,y,285,85);
                ui.Box(x,y,285,85,picked?Sun:hot?Aqua:got?Milk:Indigo,7);
                ItemIcon(code,x+48,y+42,65,!got && !picked && !hot);
                ui.Words(IndexKind(i),x+95,y+7,162,25,17,picked||got||hot?DeepSea:Slate,Left);
                ui.Words(C.Label(code),x+94,y+32,175,44,21,picked||got||hot?Ink:White,Left);
            }
            int item=IndexCode(family,part);
            Paper(956,286,592,559,Milk);
            string state=part<14?(Notes.Triggered(item)?"발동 완료":Notes.Has(item)?"획득 완료":"아직 미획득"):
                Discovered(item)?"발동 완료":"아직 미발동";
            ui.Words(IndexKind(part)+"   /   "+state,1003,309,489,54,23,DeepSea,Left);
            ItemIcon(item,1253,460,171,false,-6);
            ui.Words(C.Label(item),989,551,523,62,34,Ink);
            ui.Words(C.Info(item),1000,617,500,92,23,Indigo);
            Dashes(1001,723,499,Ink);
            ui.Words(FusionRule(family,part),1000,733,509,87,22,Berry);
        }

        void RoadPreview(int stage,float x,float y,float w,float h,StreetGoal? objective=null)
        {
            ui.Panorama(Roads[stage/4],stage%4*.5f,x,y,w,h);
            int front=NightState.FrontSize(objective??C.Goals[stage]);
            float step=w/(front+1);
            for(int i=0;i<front;i++) {
                float cx=x+(i+1)*step,foot=y+h*(.69f+.10f*(i%2));
                ui.Oval(cx,foot,step*.85f,h*.068f,Ink,0,.45f);
                ui.Rival(NightState.StreetArt(stage,i),cx,foot,step,h*.52f,i<front/2,rim:1.9f);
            }
        }

        void CatalogZones()
        {
            int start=journalPage*20,id=start+journalItem;
            JournalArrows(C.Section[journalPage],6,"구역이나 임무를 눌러 봐    /    PgUp · PgDn   구간 전환");
            for(int row=0;row<5;row++) {
                float y=286+row*113;
                int zone=5*journalPage+row;
                bool hover=Area("nightZone"+row,50,y,202,103);
                int color=id/4==zone?Sun:hover?Aqua:Indigo;
                ui.Box(50,y,202,103,color,4);
                ui.Panorama(Roads[zone],.5f,56,y+5,190,60);
                ui.Words(C.Zone[zone],56,y+65,190,36,20,color==Indigo?White:Ink);
                for(int col=0;col<4;col++) {
                    int index=row*4+col,enemy=start+index;
                    float x=263+col*169;
                    bool hot=Area("nightIndex"+index,x,y,160,103);
                    bool seen=Notes.Visited(enemy),won=Notes.Defeated(enemy);
                    bool picked=index==journalItem;
                    ui.Box(x,y,160,103,picked?Sun:hot?Aqua:seen?Milk:Ink,7);
                    ui.Rival(enemy,x+80,y+75,136,69,false,seen||picked||hot?1:.48f);
                    if(won) ui.Oval(x+23,y+18,17,17,DeepSea);
                    if(col==0) ui.ParadeIcon(paradeChoice,x+131,y+24,43,0,-8);
                    if(col==1) BoothIcon(boothChoice,x+131,y+24,39);
                    if(col==2) ui.DetourIcon(signChoice,x+132,y+23,43,8);
                    if(col==3) {
                        ui.Box(x+116,y+5,41,23,Berry,4);
                        ui.Words("보스",x+117,y+5,38,22,14);
                    }
                    ui.Words(col==3?C.Stage[enemy]:col==0 && paradeChoice>0?ParadeName(paradeChoice):col==1 && boothChoice>0?BoothName(boothChoice):col==2 && signChoice>0?SignName(signChoice):C.StreetNames[(int)C.Goals[enemy]],x+6,y+73,148,29,17,picked||hot||seen?Ink:White);
                }
            }
            Paper(955,282,594,567,Milk);
            if(PickingAttraction) { CatalogSigns(id/4); return; }
            bool boss=id%4==3;
            ui.Words(C.Zone[id/4]+"   /   "+C.StreetNames[(int)C.Goals[id]],989,294,415,55,25,Indigo,Left);
            ui.Words(Notes.Defeated(id)?"승리":Notes.Visited(id)?"만남":"미방문",1396,294,114,55,20,Berry,Right);
            ui.Box(977,356,551,214,Ink);
            if(boss) {
                ui.Art(NightGrounds[id/4],-1,982,361,541,204);
                ui.Oval(1252,544,251,30,Ink,0,.26f);
                ui.Rival(id,1252,543,393,170);
            } else RoadPreview(id,982,361,541,204);
            ui.Words(boss?C.Stage[id]:C.Orders[(int)C.Goals[id]],981,572,543,50,25,Ink);
            if(boss) {
                ui.Words(C.StageRule[id],992,623,518,80,21,DeepSea);
                ui.Words("구역 연습은 보스를 제외한 일반 전투 3회입니다.",989,701,524,57,20,Indigo);
            } else {
                ui.Box(984,361,249,39,Ink,5,.92f);
                ui.Words(C.Footing[(int)StreetMap.Floor(id/4)],988,361,239,39,18,Aqua);
                for(int i=0;i<3;i++) {
                    int art=NightState.StreetArt(id,i);
                    float x=982+182*i;
                    bool hot=Area("nightSpecies"+i,x,626,176,52);
                    ui.Box(x,626,176,52,hot?Aqua:i==streetInfo?Sun:Indigo,4);
                    ui.Rival(art,x+25,671,47,39);
                    ui.Words(C.Stage[art],x+47,629,124,45,19,hot || streetInfo==i?Ink:White);
                }
                ui.Words(C.StageRule[NightState.StreetArt(id,streetInfo)],989,685,528,75,21,DeepSea);
            }
            Button("nightPractice","구역 연습  ›",978,766,156,62,Sun,21);
            for(int i=0;i<3;i++) Button(StreetPages[i],StreetShortcuts[i],1141+i*130,766,123,62,Aqua,21);
        }

        void CatalogPins()
        {
            ui.Words("기질과 맞는 사고가 나면 명찰이 생겨. 한 개를 골라 대기실에 달아 봐.",67,199,1305,73,24,White,Left);
            ui.Words(C.Bits(Notes.Badges)+" / 16",1335,201,194,70,27,Sun,Right);
            for(int i=0;i<16;i++) {
                float x=51+i%4*218,y=284+i/4*143;
                bool hot=Area("nightIndex"+i,x,y,207,133);
                bool got=(Notes.Badges&(1<<i))!=0,lit=i==journalItem || hot || got;
                ui.Box(x,y,207,133,i==journalItem?Sun:hot?Aqua:got?Milk:Indigo,8);
                ItemIcon(14*i,x+103,y+49,70,!lit);
                if(Notes.Pin==i+1) {
                    ui.Box(x+10,y+9,46,27,Berry,5);
                    ui.Words("착용",x+11,y+9,44,25,15);
                }
                ui.Words(C.Badge[i],x+9,y+85,187,42,21,lit?Ink:Slate);
            }
            int item=journalItem,stage=Notes.MedalStage[item]-1;
            Paper(955,279,594,570,Milk);
            ui.Words(C.Family[item]+" 기질",998,309,507,46,25,Berry);
            ItemIcon(item*14,1253,428,118,false,5);
            ui.Words(C.Badge[item],995,496,518,67,36,Ink);
            ui.Words(C.BadgeRule[item],997,568,514,91,23,Indigo);
            ui.Words(stage<0?"조건을 달성하면 보스전 후 지급":C.Zone[stage/4]+"  /  "+C.Stage[stage]+"전에서 획득",989,667,524,54,21,DeepSea);
            Button("nightWear",stage<0?"잠겨 있어":Notes.Pin==item+1?"명찰 떼기":"이 명찰 달기",1021,741,462,70,Sun,26,stage>=0);
        }

        void CatalogWall()
        {
            int total=Notes.Wall.Length;
            if(total>0) JournalArrows("친구 유물 사진",total,"마지막 구간에서 유물이 발동하면 최근 사진 8장을 보관해.");
            else ui.Words("친구가 뽑아 준 유물이 발동하면 기념사진이 생겨.",62,198,1425,79,25,White,Left);
            Paper(48,283,820,555,Milk);
            if(total==0) {
                ui.Rival(119,458,624,503,290);
                ui.Words("다섯 번째 보스 뒤에 선물 교환!",92,645,728,61,31,Ink);
                ui.Words("한 명씩 친구의 상자를 열어 줘. 셋 중 뭘 받을지는 운이야.",91,723,727,64,21,DeepSea);
            } else {
                var p=Notes.Wall[journalPage];
                ui.Box(74,307,767,333,Ink);
                ui.Art(NightGrounds[p.Stage/4],-1,80,313,755,321);
                ui.Crew(p.Friend,2,248,618,250,false);
                ui.Crew(p.Hero,1,670,619,253,true);
                ui.Oval(459,460,184,184,Ink);
                ui.Oval(459,460,169,169,Sun);
                ItemIcon(p.Part,459,460,131,false,-6);
                ui.Words(Roster.Names[p.Friend]+"의 선물    ›    "+Roster.Names[p.Hero]+"의 "+C.Part[p.Part],85,655,746,62,29,Ink);
                string record=p.Target==-2?"발동":(p.Target<0?C.Stage[p.Stage]:Roster.Names[p.Target])+
                    (p.Delta==0?" 효과 발동":" 체력 "+Plus(p.Delta));
                ui.Words(C.Zone[p.Stage/4]+"    /    "+C.Stage[p.Stage]+"전    /    "+record,93,725,726,69,23,Indigo);
            }
            Paper(898,283,651,555,Indigo);
            ui.Words("엔딩 다시 보기",944,310,385,61,28,Sun,Left);
            ui.Words(C.Bits(Notes.EndingMask)+" / 7",1348,308,144,60,26,Aqua,Right);
            for(int i=0;i<7;i++) {
                bool got=(Notes.EndingMask&(1<<i))!=0;
                float y=396+i*58;
                bool hot=Area("nightPost"+i,932,y,581,47);
                ui.Badge(939,y,205,46,hot?Sun:got?Aqua:Ink);
                ui.Words(i==0?"최종 패배":i==6?"승차권 5장 + 승리":C.Zone[24+i],951,y,181,44,19,got||hot?Ink:Slate);
                ui.Words(got?NightBook.Endings[i]:"미발견",1171,y,332,48,23,hot?Sun:got?White:Slate,Left);
            }
        }
    }
}

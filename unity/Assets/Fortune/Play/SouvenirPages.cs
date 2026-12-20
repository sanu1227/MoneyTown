using UnityEngine;
using static Sillyeok.Board;
using C=Sillyeok.NightCatalog;
using M=Sillyeok.MaskTicket;
using R=Sillyeok.NightRibbon;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        void CostumeDiscoveries()
        {
            var d=Discoveries;
            int section=DiscoveryGroup,id=journalItem;
            for(int i=0;i<M.Groups;i++) {
                float x=51+153*i;
                bool selectedSection=i==section,hot=Area("nightFindRow"+i,x,286,143,79);
                int text=selectedSection || hot?Ink:White;
                ui.Badge(x,286,143,79,selectedSection?ParkTints[i]:hot?White:Indigo,6);
                ui.Words(C.Section[i],x+5,289,133,40,23,text);
                ui.Words(d.SuitGroup(i)+" / 5",x+6,327,131,33,18,text);
            }
            for(int i=0;i<M.PerGroup;i++) {
                int suit=section*M.PerGroup+i;
                float x=51+i*184;
                bool found=d.HasSuit(suit),hot=Area("nightIndex"+suit,x,382,172,225);
                int fill=PressColor(suit==id,hot,found),ink=PaperText(fill);
                if(hot) ui.Box(x-4,378,180,233,Aqua,7);
                ui.Badge(x,382,172,225,fill,6);
                ui.Badge(x+9,391,154,134,Ink,4);
                ui.Rival(M.Boss(suit),x+86,513,140,112,false,found || hot || suit==id?1:.54f,rim:2);
                ui.Words(M.Title(suit),x+6,530,160,39,21,ink);
                for(int j=0;j<M.Fits;j++) {
                    float at=x+30+j*28;
                    ui.Oval(at,583,17,17,ink);
                    ui.Oval(at,583,11,11,d.HasFit(suit,j)?Berry:fill);
                }
                NewFindingDot(4,suit,x,382);
            }
            ui.Words("착용 결과   "+d.FitCount+" / "+M.Count,54,612,356,61,24,White,Left);
            ui.Words("한 가지라도 보면 그 탈을 모은 거야.",395,613,559,58,21,Slate,Right);
            for(int i=0;i<M.Fits;i++) {
                float x=51+184*i;
                bool done=d.HasFit(id,i),hot=Area("nightFindFit"+i,x,681,172,151);
                int fill=PressColor(chosenFit==i,hot,done),ink=PaperText(fill);
                if(hot) ui.Box(x-4,677,180,159,Aqua,6);
                ui.Badge(x,681,172,151,fill,6);
                ui.Words(M.Modes[i],x+6,687,160,46,23,ink);
                ui.Words(M.Odds[i],x+8,733,156,38,22,ink);
                ui.Box(x+14,779,144,40,done?DeepSea:Ink,4);
                ui.Words((newFits[id]&(1<<i))!=0?"이번 원정":done?"목격":"미발견",x+15,779,142,39,19,done?Aqua:Slate);
            }
            Paper(985,286,564,552,Milk);
            ui.Badge(1006,306,522,153,Ink,9);
            ui.Rival(M.Boss(id),1092,443,151,122,false,rim:2);
            ui.Words("매 턴   0.1%    /    "+C.Family[M.Family[id]],1184,319,321,49,22,Aqua,Left);
            ui.Words(M.Title(id)+" 탈",1184,366,321,67,30,White,Left);
            ui.Words(M.Acts[id]+"      ·      "+M.Tag(id),1010,465,504,57,26,Ink);
            ui.Words(M.Rules[id],1012,521,505,61,21,Indigo);
            Dashes(1014,589,502,Indigo);
            ui.Words(M.Modes[chosenFit]+"   /   매 턴 "+M.Rates[chosenFit],1010,597,510,50,22,Berry);
            ui.Words(M.Effects[chosenFit],1014,648,502,55,22,Ink);
            DiscoveryPlay();
        }

        void RibbonDiscoveries()
        {
            var d=Discoveries;
            int group=DiscoveryGroup,id=journalItem;
            for(int i=0;i<8;i++) {
                float x=51+i%4*230,y=286+i/4*71;
                int amount=C.Bits(d.RibbonColors(i*2))+C.Bits(d.RibbonColors(i*2+1));
                bool hot=Area("nightFindRow"+i,x,y,218,60);
                int ink=i==group || hot?Ink:White;
                ui.Badge(x,y,218,60,i==group?Sun:hot?White:Indigo,6);
                ui.Words(C.Family[i*2]+" · "+C.Family[i*2+1],x+11,y,134,58,22,ink,Left);
                ui.Words(amount+" / 8",x+150,y,57,58,19,ink);
            }
            for(int row=0;row<2;row++) {
                int family=group*2+row,ult=RibbonMemory.Ultimate(family*R.Colors);
                float y=438+205*row;
                ui.Box(51,y,908,185,Ink,6);
                ItemIcon(ult,155,y+65,103,false,-6);
                ui.Words(C.Family[family]+"   /   궁극기",59,y+113,190,31,19,Slate);
                ui.Words(C.Part[ult],55,y+144,199,35,22,White);
                for(int j=0;j<R.Colors;j++) {
                    int combo=family*R.Colors+j;
                    float x=262+j*173;
                    bool have=d.HasRibbon(combo),hot=Area("nightIndex"+combo,x,y+8,163,169);
                    int fill=PressColor(id==combo,hot,have),ink=PaperText(fill);
                    if(hot) ui.Box(x-4,y+4,171,177,Aqua,6);
                    ui.Box(x,y+8,163,169,fill,6);
                    Bow(combo,x+82,y+56,78);
                    ui.Words(R.Names[combo],x+5,y+93,153,41,21,ink);
                    ui.Words(WhoSaw(5,combo),x+6,y+135,151,34,18,have?Berry:ink);
                    NewFindingDot(5,combo,x,y+8);
                }
            }
            RibbonMoment(id,d.Ribbon(id));
            DiscoveryPlay();
        }

        static string WhoInPhoto(int hero,int zone) => hero<0?M.Title(zone):Roster.Names[hero];

        void RibbonMoment(int id,RibbonMemory note)
        {
            int family=id/R.Colors,color=id%R.Colors;
            Paper(985,286,564,552,Milk);
            ui.Badge(1008,303,516,100,Ink,7);
            Bow(id,1075,346,91);
            ui.Words(R.Color[color]+" 리본    /    "+WhoSaw(5,id),1156,307,346,40,20,RibbonHue(id),Left);
            ui.Words(R.Names[id],1156,345,346,52,29,White,Left);
            if(!note.Seen) {
                ui.Words(C.Part[RibbonMemory.Ultimate(id)]+"    ×    "+R.Color[color]+" 리본",1015,418,504,50,24,Berry);
                ui.Words("선물 계열     "+RibbonGifts[color],1015,476,504,53,21,Indigo);
                Dashes(1018,532,497,Ink);
                ui.Words(R.Conditions[family]+"   위력 +2",1015,543,504,67,22,DeepSea);
                ui.Words("마지막 보스전에서 실제로 발동하면\n가장 드문 결과를 여기에 남겨.",1015,609,504,89,23,Ink);
                return;
            }
            ItemIcon(note.Gift,1055,463,89,false,7);
            ui.Words(Roster.Names[note.Giver]+"  ›  "+Roster.Names[note.Receiver]+"    /    "+C.Part[note.Gift],
                1114,416,406,48,22,Ink,Left);
            ui.Words("원정 기록    "+R.Events[note.Result]+"   "+R.Rates[note.Result],1114,463,408,41,20,Berry,Left);
            ui.Badge(1009,518,516,100,Indigo,6);
            ui.Words(WhoInPhoto(note.Aim,note.Zone),1014,520,168,40,19,Slate);
            ui.Words("리본 적용",1191,520,137,40,18,RibbonHue(id));
            ui.Words(WhoInPhoto(note.To,note.Zone),1337,520,176,40,19,Milk);
            ui.Words(Plus(note.Raw),1027,555,138,57,29,White);
            ui.Words("›",1156,547,50,57,35,Sun);
            ui.Words(Plus(note.Amount(id)),1197,555,125,57,29,RibbonHue(id));
            ui.Words("›",1310,547,50,57,35,Sun);
            ui.Words(Plus(note.Delta),1354,555,140,57,29,note.Delta==0?White:
                (note.To<0)==(note.Delta<0)?Aqua:Coral);
            ui.Words(note.Route!=0?RibbonJourney[note.Route]+(note.Delta==0?"   변화 없음":""):note.Result>=R.DayOff?"첫 표적 기준으로 위력 32":
                note.Amount(id)==0?"첫 타와 리본이 서로 상쇄됐어.":note.Bonus?RibbonBonus[family]+"   ·   위력 +2":
                R.Rule[color]+" "+note.Power(id),1013,621,510,47,21,DeepSea);
            for(int j=0;j<4;j++) {
                bool known=(note.Outcomes&(1<<j))!=0;
                float x=1012+j*128;
                if(known) ui.Box(x,670,123,37,DeepSea,4);
                ui.Words(R.Events[j],x,670,123,36,18,known?White:Indigo);
                if((newDeliveries[id]&(1<<j))!=0) {
                    ui.Oval(x+4,672,20,20,Milk);
                    ui.Oval(x+4,672,14,14,Berry);
                }
            }
        }
    }
}

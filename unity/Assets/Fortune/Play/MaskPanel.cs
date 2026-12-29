using UnityEngine;
using static Sillyeok.Board;
using C=Sillyeok.NightCatalog;
using M=Sillyeok.MaskTicket;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        void MaskTable(bool cinema)
        {
            int id=cinema?district:maskPage,region=id/M.PerGroup;
            if(!cinema) {
                string note=Signing || Scheduled?"확정 턴에는 탈이 안 나와":"매 턴 3%    /    한 종류 0.1%";
                ui.Words("탈 대타   "+game.Turn.MaskCount+"번      "+note,68,81,810,57,27,MaskColor,Left);
                ui.Words("PgUp · PgDn     다른 탈",824,83,377,53,22,Milk,Right);
            }
            string action=cinema?"turnFilmArea":"turnMaskArea";
            for(int i=0;i<M.Groups;i++) {
                float x=51+i*251;
                bool current=region==i,hot=Area((cinema?"turnFilmRegion":"turnMaskZone")+i,x,147,240,56);
                int paper=current?ParkTints[i]:hot?White:Indigo;
                ui.Box(x,147,240,56,paper,10);
                ui.Words((i+1)+"   "+C.Section[i],x+9,147,222,53,26,current || hot?Ink:White);
            }
            int hue=ParkTints[region];
            for(int i=0;i<M.PerGroup;i++) {
                int suit=region*M.PerGroup+i;
                float y=224+i*119;
                bool active=suit==id,hot=Area(action+suit,52,y,466,108);
                int fill=active?hue:hot?White:Ink,ink=active || hot?Ink:White;
                if(active) ui.Box(45,y-4,482,116,Milk,9);
                ui.Box(52,y,466,108,fill,9,.97f);
                if(!active) ui.Box(59,y+5,112,98,Indigo,7);
                ui.Rival(M.Boss(suit),117,y+102,107,93,false,rim:2);
                ui.Words(M.Title(suit),189,y+5,300,53,28,ink,Left);
                ui.Words(C.Family[M.Family[suit]]+"   /   "+M.Tag(suit),189,y+55,304,42,22,active || hot?Indigo:Slate,Left);
            }
            ui.Box(548,219,1003,595,Ink,12);
            ui.Box(559,230,981,153,Milk,8);
            ui.Words(M.Title(id)+"    /    "+M.Acts[id],585,234,716,58,34,Ink,Left);
            ui.Badge(1304,240,204,48,hue,8);
            ui.Words("매 턴  0.1%",1313,239,185,46,22,Ink);
            ui.Words(M.Rules[id],585,292,914,44,26,Ink,Left);
            ui.Words("기질 또는 무기가 "+C.Family[M.Family[id]]+"이면 위력 +2    ·    전투가 이어지면 첫 타 대상에게 "+M.Tag(id),
                585,335,928,41,22,Indigo,Left);
            ui.Words(cinema?"결말을 누르면 그 한 턴을 재생해":"첫 직원의 행동 한 번에만 적용",593,387,494,55,23,Milk,Left);
            ui.Words("이 탈 안에서",1103,387,180,55,22,Slate);
            ui.Words("매 턴",1291,387,178,55,22,Slate);
            for(int fit=0;fit<M.Fits;fit++) {
                int item=id*M.Fits+fit,stub=M.First+item;
                float y=444+fit*71;
                bool hot=cinema && Area("turnFilmPick"+(TurnSample.MaskStart+item),568,y,952,63);
                bool seen=!cinema && game.Turn.SeenMask(stub);
                int paper=hot?Sun:seen?Milk:Indigo,ink=hot || seen?Ink:White;
                if(hot) ui.Box(563,y-4,962,71,White,9);
                ui.Box(568,y,952,63,paper,8);
                ui.Box(577,y+5,165,53,FittingColors[fit],8);
                ui.Words(M.Modes[fit],583,y+3,153,54,23,Ink);
                ui.Words(M.Effects[fit],758,y+1,350,59,21,ink,Left);
                ui.Words(M.Odds[fit],1111,y+1,155,59,24,ink);
                ui.Words(M.Rates[fit],1293,y+1,177,59,24,hot || seen?Indigo:FittingColors[fit]);
                ui.Words(cinema?"›":seen?"봄":"",1467,y+1,43,59,cinema?35:19,ink);
            }
            if(!cinema) ui.Words("이 탈 안에서    /    이미 탈을 뽑은 뒤의 착용 확률            매 턴    /    이 탈과 해당 결말이 함께 나올 확률",
                68,817,1466,51,22,White);
        }

        string MaskReason(TurnState t,Outtake cut)
        {
            if(M.Target(t)!=cut.To) return "대상 변경";
            if(cut.Waste) return "초과 회복";
            int left=cut.To<0?sample.Enemy+t.FoeChange:sample.Team+t.TeamChange;
            if(cut.Left==0 && cut.Delta==-left && t.MaskPower<cut.Delta) return "남은 체력 "+left;
            foreach(var h in game.Hits) if(h.At==cut.At && h.Order==0 && h.From==cut.From) {
                if(h.Blocked>0) return "방어 "+h.Blocked;
                if(h.Aid>0) return "응급 처치 +"+h.Aid;
                if(h.Delta!=h.Raw) return "효과 적용";
            }
            return "";
        }

        void MaskResult(TurnState t)
        {
            int stub=t.Stub,id=M.Suit(stub),fit=M.Fit(stub),hero=game.Players[t.Star].Hero;
            int accent=FittingColors[fit];
            ui.Box(268,117,1063,121,Ink,9);
            ui.Words(M.Title(id)+"   /   "+M.Modes[fit],302,124,729,65,40,accent,Left);
            ui.Words(M.Number(stub)+"      "+M.Acts[id],302,182,718,46,24,Milk,Left);
            ui.Badge(1039,145,252,60,accent,7);
            ui.Words("매 턴  "+M.Rates[fit],1042,143,246,60,24,Ink);
            ui.Box(284,263,300,327,Indigo,12);
            ui.Oval(435,478,242,37,Ink);
            WearCostume(ui,hero,stub,435,484,230,false,0,White,me==t.Star);
            ui.Words(Shorten(NameOf(t.Star),7),303,484,260,56,32,accent);
            ui.Words("소품   /   "+M.Tag(id),303,539,260,39,21,Milk);
            ui.Words("예고      "+MaskAim(t),620,251,674,58,31,Ink,Left);
            ui.Words(CostumeDetail(t),620,307,672,47,23,Indigo,Left);
            var cut=t.CutCount>0?t.Cuts[0]:default;
            bool struck=cut.Joke==Gag.Mask;
            bool good=cut.To<0?cut.Delta<0:cut.Delta>0;
            string who=cut.To<0?"적":Shorten(NameOf(cut.To),7);
            string why=struck?MaskReason(t,cut):"";
            string contact=!struck?"시간 초과":who+"  "+Plus(cut.Delta)+(why==""?"":"    ·    "+why);
            ui.Box(610,363,688,77,Ink,9);
            ui.Words("실제 첫 타     "+contact,630,365,643,69,31,!struck || cut.Delta==0?Milk:good?Mint:Coral,Left);
            int slot=t.Star+1;
            ui.Words("이 직원의 연쇄 포함    팀 "+Plus(t.Team[slot])+"     적 "+Plus(t.Foe[slot])+"     "+t.Hits[slot]+"타",
                620,447,670,53,24,Ink,Left);
            Dashes(626,506,651,Ink);
            ui.Words("한 턴 전체     팀 "+sample.Team+" → "+game.Team+"     적 "+sample.Enemy+" → "+game.Enemy,620,517,672,58,29,Ink,Left);
            Dashes(300,605,995,Ink);
            ui.Words("“"+(struck?MaskReply(cut):MaskBoasts[id])+"”",306,614,732,59,31,Indigo,lettering:lettering);
            if(struck) Button("turnCut","F5   주요 장면",1056,614,235,51,Aqua,22);
        }
    }
}

using UnityEngine;
using static Sillyeok.Board;
using C=Sillyeok.NightCatalog;
using R=Sillyeok.NightRibbon;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        static readonly string[] WrapNotes={
            "원래 수치에서 빼기","원래 수치에 더하기","원래 방향으로 더 세게","방향을 뒤집고 더 세게"
        };
        static readonly string[] ParcelNotes={
            "리본대로 첫 타가 바뀐다","리본 효과로 피해와 회복이 바뀐다",
            "적을 때리거나 팀을 살린다. 위력 32","적을 살리거나 팀을 때린다. 위력 32"
        };
        static readonly string[] FriendText={
            "“팔찌 풀렸어. 과자로 묶어 놨어.”","“영수증이 왜 거꾸로지?”",
            "“쉬라고 했지. 눕히랬어?”","“토요일도 일요일도 나래.”"
        };
        static readonly string[] RibbonGifts=GiftList();

        static string[] GiftList()
        {
            var labels=new string[4];
            for(int i=0;i<C.Families;i++) {
                int color=NightWork.Department(i);
                if(labels[color]!=null) labels[color]+=" · ";
                labels[color]+=C.Family[i];
            }
            return labels;
        }

        void CinemaRibbons()
        {
            bool bonus=district==C.Families;
            int family=bonus?TurnSample.Friendship:district;
            int ult=family*C.PerFamily+12;
            ui.Badge(53,149,474,58,Ink,8);
            ui.Words("궁극기 16종",75,149,269,58,28,Sun,Left);
            ui.Words("리본마다 한 편",288,149,215,58,20,White,Right);
            for(int i=0;i<=C.Families;i++) {
                bool extra=i==C.Families;
                float x=54+241*(i%2),y=224+i/2*65,w=extra?472:230;
                bool hot=Area("turnFilmArea"+i,x,y,w,55),selected=district==i;
                if(hot) ui.Box(x-5,y-4,w+10,64,White,8);
                ui.Box(x,y,w,55,selected?Sun:extra?Milk:Indigo,7);
                if(extra) Bow(1,x+42,y+22,55);
                else ItemIcon(i*C.PerFamily+12,x+36,y+26,53);
                ui.Words(extra?"같은 팔찌   /   결말 4개":C.Family[i],x+77,y,w-95,53,25,
                    selected || extra?Ink:White,Left);
            }
            Paper(556,149,987,175,Milk,12);
            ItemIcon(ult,645,235,139,false,-6);
            ui.Words(bonus?"단체 퇴근   ×   올 풀린 팔찌":C.Part[ult],744,155,759,63,35,Ink,Left);
            ui.Words(bonus?"선물과 궁극기 모두 우정   ·   리본 위력 3에서 시작":
                R.Conditions[family]+" 리본 위력 +2",744,218,749,47,24,DeepSea,Left);
            ui.Words(bonus?"보낸 친구의 기질까지 우정이면 +2   ·   같은 조합의 다른 날을 골라 봐.":
                "리본 위력 2   ·   유물도 "+C.Family[family]+" 계열이면 +1   ·   최종전 궁극기 첫 타에 한 번",745,266,750,42,21,Berry,Left);
            for(int j=0;j<4;j++) {
                int item=district*4+j;
                int id=TurnSample.RibbonId(item),wrap=id%R.Colors;
                float y=345+117*j;
                bool hot=Area("turnFilmPick"+(TurnSample.RibbonStart+item),555,y,988,105);
                int paper=hot?White:Ink;
                if(hot) ui.Box(550,y-5,998,114,Sun,10);
                ui.Box(555,y,988,105,paper,10);
                ui.Box(563,y+6,318,93,RibbonHue(id),7);
                Bow(id,625,y+45,83);
                ui.Words(bonus?R.Events[j]:R.Names[id],687,y+6,181,92,25,Ink,Left);
                ui.Words(bonus?R.Rates[j]+"    /    간식 당번":R.Color[wrap]+" 리본    /    "+WrapNotes[wrap],906,y+7,552,47,24,hot?Ink:White,Left);
                ui.Words(bonus?ParcelNotes[j]:"유물   "+RibbonGifts[wrap],907,y+54,552,44,21,hot?Indigo:Aqua,Left);
                ui.Words("›",1478,y+7,45,87,37,hot?Indigo:Sun);
            }
        }

        void RibbonResult()
        {
            int who=sample.Employee;
            var n=Trip;
            var k=n.Kits[who];
            var a=n.Tie(who);
            int id=R.Id(k),power=a.Power(k),amount=a.Amount(k);
            bool extra=sample.Index-TurnSample.RibbonStart>=R.Count;
            ui.Box(267,117,1066,110,Ink,10);
            Bow(id,337,165,97);
            ui.Words(R.Color[id%4]+" 리본    /    "+NameOf(k.Giver)+"  ›  "+NameOf(who),420,120,549,45,22,Aqua,Left);
            ui.Words(R.Names[id],419,159,535,57,36,White,Left);
            ui.Badge(957,137,349,62,RibbonHue(id),8);
            ui.Words(R.Events[a.Result]+"   "+R.Rates[a.Result],968,136,328,62,25,Ink);
            for(int i=0;i<2;i++) {
                int part=k.Items[10+i];
                float x=281+531*i;
                ui.Box(x,244,506,103,Indigo,7);
                ItemIcon(part,x+64,295,88,false,i==0?-6:5);
                ui.Words(NameOf(i==0?who:k.Giver)+(i==0?"의 궁극기":"의 선물"),x+128,247,350,39,20,Slate,Left);
                ui.Words(C.Part[part],x+128,284,350,52,27,White,Left);
            }
            string text=a.Result>=R.DayOff?"첫 표적에 따라 32로 교체":
                R.Rule[id%4]+" "+power+(a.Result==R.Reversed?"   /   마지막에 반대":"");
            ui.Words(a.Result>=R.DayOff?text:"리본 위력 "+power+"     ·     기본 2"+
                (R.Paired(k.Items[10],k.Items[11])?"   +   같은 계열 1":"")+
                (a.Bonus?"   +   조건 2     /     "+RibbonBonus[id/4]:""),295,351,1015,57,25,Berry);
            ui.Box(283,415,1034,119,Ink,8);
            ui.Words("첫 표적    "+NameOf(a.Aim),303,418,309,47,21,Slate);
            ui.Words(a.Result>=R.DayOff?R.Events[a.Result]:text,623,418,337,47,21,Sun);
            ui.Words("실제    "+NameOf(a.To),985,418,306,47,21,Slate);
            ui.Words(Plus(a.Raw),303,460,309,64,35,White);
            ui.Words("›",580,438,49,70,48,Sun);
            ui.Words(Plus(amount),631,460,326,64,35,Sun);
            ui.Words("›",952,438,49,70,48,Sun);
            ui.Words(Plus(a.Delta),990,460,300,64,35,a.Delta==0?White:(a.To<0)==(a.Delta<0)?Aqua:Coral);
            string detail=a.Route!=0?RibbonJourney[a.Route]:
                a.Delta!=amount?"장비, 방어, 남은 체력에 따라 실제 숫자는 달라져.":
                amount==0?"리본과 첫 타가 정확히 상쇄됐어.":amount<0?"첫 타가 피해로 들어갔어.":"첫 타가 회복으로 들어갔어.";
            ui.Words(detail,294,541,1015,54,23,Indigo);
            Dashes(308,602,981,Ink);
            ui.Words(extra?FriendText[a.Result]:"한 턴 전체     팀 "+sample.Team+"  →  "+game.Team+
                "        적 "+sample.Enemy+"  →  "+game.Enemy,304,613,993,54,26,Ink);
        }
    }
}

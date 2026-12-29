using UnityEngine;
using static Sillyeok.Board;
using C=Sillyeok.NightCatalog;
using R=Sillyeok.NightRibbon;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        static readonly int[] RibbonPaper={0xff8774,0x81ecdd,0xffdc47,0xdcaaff};
        static readonly int[] RibbonFold={0xd43746,0x168da7,0xf08a1d,0x8753c9};
        static int RibbonHue(int id) => RibbonPaper[id%R.Colors];
        static readonly string[] RibbonBonus={
            "불씨가 남아 있었어", "소환 기록이 있어", "친구가 방어막을 둘렀어", "팀 체력이 절반 이하였어",
            "친구가 맞은 적이 있어", "친구가 궁극기를 썼어", "전하가 남아 있었어", "예약이 대기 중이었어",
            "첫 표적이 우리 편이었어", "합동기가 두 칸 이상이었어", "팀 체력이 홀수였어", "친구 기질과 유물이 맞았어",
            "서리가 남아 있었어", "자석이 붙어 있었어", "풍선이 남아 있었어", "소금이나 설탕이 묻어 있었어"
        };
        static string RibbonSize(int value) => value.ToString()+"~"+(value+2);
        bool HasRibbon(Impact h) => OnNight && Trip.Tied(h);

        void Bow(int id,float cx,float cy,float width) => DrawBow(ui,id,cx,cy,width);
        static void DrawBow(Board board,int id,float cx,float cy,float width)
        {
            int hue=RibbonHue(id),fold=RibbonFold[id%R.Colors];
            float u=width/100;
            for(int side=-1;side<=1;side+=2) {
                var a=new Vector2(cx+3*u*side,cy);
                var b=a+new Vector2(20*side*u,(side<0?38:31)*u);
                board.Line(a,b,21*u,Ink);
                board.Line(a,b,13*u,fold);
                float edge=cx+side*25*u;
                board.Oval(edge,cy-6*u,52*u,46*u,Ink);
                board.Oval(edge,cy-6*u,42*u,36*u,hue);
                board.Oval(edge+side*5*u,cy-10*u,16*u,10*u,Milk);
                board.Line(a,a+new Vector2(23*side*u,2*u),9*u,fold);
            }
            board.Box(cx-14*u,cy-15*u,28*u,32*u,Ink,4*u);
            board.Box(cx-9*u,cy-10*u,18*u,22*u,hue,3*u);
            board.Box(cx-6*u,cy-7*u,11*u,6*u,White,1*u);
        }

        // An offer is just the three visible gifts and the recipient's
        // ultimate. It never reads the ticket selected behind the envelopes.
        void GiftRibbon(NightKit receiver,int part,float x,float y,float w)
        {
            int ult=receiver.Items[10],id=R.Id(ult,part);
            if(id<0) return;
            string size=RibbonSize(R.Power(ult,part,false));
            ui.Box(x,y,w,40,Ink,6);
            Bow(id,x+23,y+17,36);
            ui.Words("리본   "+R.Rule[id%4]+" "+size,x+46,y+1,w-58,37,19,RibbonHue(id));
        }

        static string RibbonRoute(RibbonNote a,NightKit k)
        {
            return Plus(a.Raw)+"   ›   "+Plus(a.Amount(k));
        }

        bool RibbonLanded(RibbonNote a) => a.Seen && Present>=a.At+HitBeat.Flight;
        static string RibbonEffect(int value) => value<0?"피해 "+(-value):
            value>0?"회복 "+value:"체력 변화 없음";

        string RibbonHitName(Impact h)
        {
            var a=Trip.Tie(h.From);
            return a.Result==R.Straight?R.Names[R.Id(Trip.Kits[h.From])]:R.Events[a.Result];
        }

        static readonly string[] RibbonStops={"","자석","대신 맞기","자석·경호","회복 전달","자석·전달"};
        static readonly string[] RibbonJourney={
            "", "자석이 첫 타를 끌어갔어.", "동료가 대신 맞았어.", "자석이 끌어간 공격을 동료가 대신 맞았어.",
            "회복이 다른 동료에게 넘어갔어.", "자석이 끌어간 회복을 다른 동료에게 넘겼어."
        };

        void RibbonHeadline(Impact h)
        {
            var k=Trip.Kits[h.From];
            var a=Trip.Tie(h.From);
            if(SimpleFight) { bonusChance="리본 "+R.Rates[a.Result]; return; }
            int id=R.Id(k),hue=RibbonHue(id);
            ui.Box(471,148,658,47,Ink,9);
            ui.Box(484,152,246,37,hue,6);
            Bow(id,491,164,51);
            ui.Words(Shorten(NameOf(k.Giver),6)+"의 "+R.Color[id%4]+" 리본",523,151,197,39,20,Ink);
            ui.Words(R.Rates[a.Result],736,149,98,43,21,hue);
            ui.Words((h.Combo==0?"기본 ":"합작 ")+RibbonRoute(a,k),839,148,204,43,22,White);
            ui.Words(a.Route!=0?RibbonStops[a.Route]:a.Amount(k)!=h.Delta?"적용 전":a.Bonus && a.Result<R.DayOff?"조건 +2":"",1033,150,86,40,18,hue);
        }

        void RibbonDetails(NightKit k)
        {
            int ult=k.Items[10],gift=k.Items[11]>=0?k.Items[11]:k.Unwrapped;
            if(ult<0 || k.Giver<0) {
                ui.Words("마지막 보스전   /   선물 리본",1015,613,481,43,24,Berry,Left);
                ui.Words(ult<0?"4구간에서 궁극기가 나와. 5구간 보스의\n선물 후보 셋과 어떤 리본이 되는지 보여 줄게.":
                    C.Part[ult]+"에 붙을 리본은 친구가 뽑아 줘.\n"+R.Conditions[ult/14]+" 위력 +2.",
                    1015,663,487,86,21,Indigo,Left);
                ui.Words("첫 화면  F2  ›  P   조합 64개 미리 보기",1015,761,487,51,21,DeepSea,Left);
                return;
            }
            if(gift<0) {
                ui.Words("최종전  ·  "+C.Part[ult]+"의 리본",1015,605,490,45,23,Berry,Left);
                for(int i=0;i<3;i++) {
                    int code=k.Gifts[i];
                    float y=656+52*i;
                    ui.Words(C.Part[code],1011,y,190,39,19,Ink,Left);
                    GiftRibbon(k,code,1205,y,302);
                }
                return;
            }
            int id=R.Id(ult,gift);
            var a=Trip.Tie(nightSeat);
            bool landed=RibbonLanded(a);
            int power=R.Power(ult,gift,false);
            string size=landed?a.Power(k).ToString():RibbonSize(power);
            ui.Box(1010,605,501,53,RibbonHue(id),7);
            Bow(id,1040,627,53);
            ui.Words(R.Names[id],1076,605,197,50,24,Ink,Left);
            ui.Words(landed && a.Result>=R.DayOff?"위력 32로 교체":R.Rule[id%4]+" "+size,1275,605,220,51,22,Ink,Right);
            if(landed) {
                // A ribbon can turn damage into healing. The redirected or
                // capped HP change belongs to the recipient, not the roll.
                string via=a.Route==0?"":"   ·   "+RibbonStops[a.Route];
                ui.Words("실제   "+NameOf(a.To)+"   "+RibbonEffect(a.Delta)+via,
                    1014,660,495,48,27,a.Delta<0?Berry:DeepSea,Left);
                ui.Words("기본 "+RibbonEffect(a.Raw)+"   →   리본 적용 후 "+RibbonEffect(a.Amount(k)),
                    1014,707,495,39,22,Ink,Left);
                ui.Words(R.Events[a.Result]+"   ·   이 결과가 나올 확률 "+R.Rates[a.Result],
                    1014,748,495,39,22,Indigo,Left);
                ui.Words(a.Result>=R.DayOff?"리본 위력과 상관없이 32로 바뀌었어.":
                    a.Bonus?RibbonBonus[id/4]+". 위력 +2!":"추가 조건은 맞지 않았어.",1014,788,495,39,21,DeepSea,Left);
            } else {
                bool missed=!a.Seen && Trip.Final && (!k.Ultimate(true) || Replay || game.Phase==Phase.Result);
                ui.Words(missed?"이번 궁극기는 리본 없이 끝났어.":"최종전 궁극기 첫 타   /   보통 · 장치 표",1015,662,489,41,22,Berry,Left);
                ui.Words("기본 "+power+(power>2?" (같은 계열)":"")+"   ·   "+R.Conditions[id/4]+" +2",1015,705,487,41,20,Indigo,Left);
                ui.Words("정상 배송 95%   ·   반대로 붙임 4.98%\n유급 휴가와 주말 출근 32   ·   각각 0.01%",1015,749,488,76,21,DeepSea,Left);
            }
        }
    }
}

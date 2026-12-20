using UnityEngine;
using static Sillyeok.Board;
using C=Sillyeok.NightCatalog;
using X=Sillyeok.NightTransfer;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        static readonly int[] TramColors={0xff9789,0x82d8ff,Sun,0xd4adff,0x88f6ad,0xffac67};
        static readonly string[] TramCases={
            "첫 스킬 한 번 더","둘째 스킬 한 번 더","첫째, 둘째 순서로 발동",
            "다른 직원이 스킬 사용","적에게 기본 피해 40","나에게 기본 피해 40"
        };
        static readonly string[] TramJokes={
            "“아까 그 손님 또 탔는데요?”","“분명 종점이라고 했잖아.”","“한 분씩 타세요! 한 분씩!”",
            "“거기 제 자린데요.”","“손님, 여기서 내리시면 됩니다.”","“기사님! 저 아직 근무 중인데요!”"
        };

        void CinemaTransfers()
        {
            ui.Box(54,151,1492,94,Ink,9);
            ui.Badge(62,161,261,74,Sun,9);
            ui.Words("막차 환승",70,161,244,72,36,Ink);
            ui.Words("서로 다른 계열의 스킬 두 장이 먼저 나가면",365,154,858,44,27,Aqua,Left);
            ui.Words("혼자 남은 무기가 마지막에 한 번 더 손님을 태워.",365,195,858,44,26,White,Left);
            ui.Words("새로 섞은 세 장 중",1196,157,322,40,21,Slate);
            ui.Words("무기가 마지막   1/3",1196,195,322,43,26,Sun);
            for(int id=0;id<X.Count;id++) {
                float x=57+504*(id%3),y=268+275*(id/3);
                bool hot=Area("turnFilmPick"+(TurnSample.TransferStart+id),x,y,478,252);
                int accent=TramColors[id];
                if(hot) ui.Box(x-8,y-8,494,268,Aqua,12);
                Paper(x,y,478,252,hot?White:Milk,11);
                ui.Box(x+4,y+4,470,157,accent,8);
                ui.Oval(x+130,y+89,173,126,Milk);
                ui.Badge(x+245,y+23,201,52,Ink,5);
                ui.Words(X.Rates[id],x+246,y+20,198,56,29,accent);
                ui.Words(X.Names[id],x+228,y+82,225,60,32,Ink);
                ui.Box(x+5,y+154,468,6,Ink);
                ui.Tram(id,x+125,y+82,205,hot?-4:0);
                ui.Words(TramCases[id],x+20,y+166,359,73,25,Ink,Left);
                ui.Oval(x+426,y+203,58,58,hot?Ink:Indigo);
                ui.Words("›",x+396,y+162,61,72,47,hot?Sun:White);
            }
        }

        // Report contacts actually applied, after redirects, guards and KO.
        // Merely activating a base skill is not proof that it dealt damage.
        Impact TramContact(TransferNote a,int who,int source)
        {
            foreach(var h in game.Hits)
                if(h.Root==a.Root && h.From==who && h.Source==source+1 && h.Order>0) return h;
            return null;
        }

        void TransferResult()
        {
            int who=sample.Employee;
            var a=Trip.Transfer(who);
            int id=a.Result,shade=TramColors[id];
            var k=Trip.Kits[who];
            ui.Box(267,117,1066,110,Ink,10);
            ui.Tram(id,353,170,157);
            ui.Words("막차 환승     /     "+NameOf(who),465,121,451,45,22,Aqua,Left);
            ui.Words(X.Names[id],464,160,452,58,36,White,Left);
            ui.Badge(962,139,338,63,shade,8);
            ui.Words("환승 중    "+X.Rates[id],970,139,321,63,26,Ink);
            for(int i=0;i<3;i++) {
                int slot=i==2?1:i+2,part=k.Items[slot];
                float x=282+i*352;
                ui.Box(x,253,327,109,Indigo,8);
                ItemIcon(part,x+51,309,83,false,i==2?-8:5);
                ui.Words(slot==1?"마지막 무기":(slot==2?"첫 스킬":"둘째 스킬")+"   ·   "+C.Family[part/C.PerFamily],
                    x+102,258,207,43,20,slot==1?Sun:Slate,Left);
                ui.Words(C.Part[part],x+102,302,208,53,25,White,Left);
                if(i<2) ui.Words(i==0?"+":"›",x+327,267,25,73,i==0?24:37,Berry);
            }
            ui.Words(TramJokes[id],293,370,1014,59,29,Berry);
            int count=id==X.Both?2:1;
            for(int i=0;i<count;i++) {
                bool rare=id>=X.Eject;
                int rider=id==X.Friend?a.Guest:who,slot=id==X.Friend?a.Slot:id==X.Second?3:2+i;
                int source=rare?X.Start+id-X.Eject:Trip.Kits[rider].Items[slot];
                var h=TramContact(a,rider,source);
                float y=436+i*70;
                ui.Box(286,y,1028,64,Ink,7);
                ui.Words(NameOf(rider),306,y,169,63,25,Aqua,Left);
                ui.Words(rare?TramCases[id]:C.Part[source],477,y,363,63,25,White,Left);
                ui.Words("›",840,y-4,59,63,39,shade);
                ui.Words(h==null?"발동":NameOf(h.To),913,y,236,63,25,White,Left);
                if(h!=null) ui.Words(Plus(h.Delta),1150,y,138,63,32,h.Delta==0?White:(h.To<0)==(h.Delta<0)?Aqua:Coral);
            }
            if(count==1) ui.Words(id==X.Friend?NameOf(a.Guest)+"의 손패    ·    새치기로 쓴 패 0장    /    턴 끝에 남은 패 "+C.Bits(Trip.Kits[a.Guest].Hand)+"장":id>=X.Eject?
                "방어와 장비, 남은 체력에 따라 실제 피해가 달라져.":"변형과 비밀 메뉴 없이 원래 스킬을 한 번 더 써.",298,509,1001,63,24,Indigo);
            Dashes(309,588,980,Ink);
            ui.Words("한 턴 전체     팀 "+sample.Team+"  →  "+game.Team+"        적 "+
                sample.Enemy+"  →  "+game.Enemy,304,603,993,61,27,Ink);
        }
    }
}

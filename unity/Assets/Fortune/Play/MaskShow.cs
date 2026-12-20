using UnityEngine;
using static Sillyeok.Board;
using C=Sillyeok.NightCatalog;
using M=Sillyeok.MaskTicket;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        const int MaskColor=0xadee87;
        bool HasMasks => OnNight && Trip.Masks;
        int maskPage;
        static readonly int[] FittingColors={MaskColor,0xff9685,0xbfb2ff,Sun,0xff91ba};
        static readonly string[] MaskBoasts={
            "솜은 제 걸로 채울게요.", "셋 세면 눌러!", "태엽 한 바퀴만 더.", "내릴 때 말해 줘!", "동전 넣은 사람 누구야?",
            "튜브에 손부터 넣어!", "충전기 안 빼고 왔어.", "여기 금화 소리 나지?", "나도 입김 나오네.", "꼬리가 문에 꼈어.",
            "뚜껑 좀 잡아 줘!", "내가 다 열어 볼게.", "반품 사유 써 주세요.", "현관 앞에 두고 갈게.", "오늘은 간 안 봐도 돼.",
            "너도 손 올려 봐.", "이 문은 밀어야 돼.", "감독님, 제 대역은요?", "퇴근 시간입니다!", "해동 버튼이 어디야?",
            "왼발이 왜 두 개지?", "불 붙이면 도망쳐!", "하나 둘, 들리세요?", "막곡 딱 하나만!", "입에 바람 좀 넣어 줘.",
            "꽉 잡아, 막차야!", "내 봉투가 제일 얇아.", "여기 역이 있었나?", "한 명까진 더 타도 돼.", "활주로에 누가 세웠어?"
        };
        static string MaskReply(Outtake c)
        {
            if(c.Delta==0) return c.Waste?"탈 안에 다 샜잖아.":"비싼 탈인데 소리만 나네.";
            int mode=M.Fit(c.Stub);
            if(c.To==c.From && c.Delta<0) return "혼자 탈 쓰고 혼자 맞네.";
            if(c.To>=0 && c.Delta<0) return mode==M.Jammed?"지퍼 말고 나부터 풀어!":
                c.Left==0?"범인, 탈 벗지 마.":"나 여기서 같이 일하잖아!";
            if(c.To<0 && c.Delta>0) return "거기 본사 아니야!";
            if(mode==M.Promotion) return "방금 명함도 나왔어.";
            if(mode==M.Giant) return "저거 반납할 때 어쩌지?";
            if(mode==M.Backwards || mode==M.Jammed) return "거꾸로 쓰니까 더 잘하네.";
            return c.To>=0?"안에 구급상자도 있었어?":c.Left==0?"이제 두 분 다 벗으세요.":"왜 평소보다 잘해?";
        }
        string MaskAim(TurnState t)
        {
            int seat=M.Target(t);
            int amount=t.MaskPower;
            if(amount>0 && game.Rule==MarketRule.Clinic) amount*=2;
            return (seat<0?"적":Shorten(NameOf(seat),7))+(amount>0?" 회복 ":" 피해 ")+Mathf.Abs(amount);
        }
        string CostumeDetail(TurnState t)
        {
            int id=M.Suit(t.Stub),fit=M.Fit(t.Stub);
            if(fit>=M.Promotion) return M.Effects[fit];
            bool boost=M.Matching(id,Trip.Kits[t.Star]);
            return M.Rules[id]+(boost?"    "+C.Family[M.Family[id]]+" +2":"")+
                (fit==M.Giant?"   ×3":"")+(t.MaskPower>0 && game.Rule==MarketRule.Clinic?"   회복 ×2":"");
        }

        // Keep the employee's pose and shoes under the rented head. Their
        // badge stays on the outside, including when it is on backwards.
        static void WearCostume(Board b,int hero,int stub,float x,float y,float side,bool left,
            float tilt,int hue,bool mine)
        {
            int id=M.Suit(stub);
            bool flipped=left^M.Reverse(stub);
            // Shoes only on costumes without legs in the illustration.
            bool feet=id>=6 && id<=9 || id==11 || id==13 || id>=15 && id<=18 || id>=25;
            if(feet) b.CostumeFeet(hero,x,y,side,left,tilt,hue,mine);
            b.Rival(M.Boss(id),x,y-(feet?.142f:.01f)*side,side*1.02f,side*(feet?.81f:.945f),flipped,1,tilt,hue,
                Mathf.Clamp(side*.025f,2,6));
            float span=(side<175?.323f:.293f)*side;
            float sign=left?1:-1,cx=x+sign*.373f*side,cy=y-.28f*side;
            var clip=new Vector2(cx,cy-.48f*span);
            var shoulder=new Vector2(x+sign*.241f*side,y-.525f*side);
            b.Line(clip,shoulder,span*.17f,Ink);
            b.Line(clip,shoulder,span*.077f,mine?Sun:MaskColor);
            b.Box(cx-.53f*span,cy-.54f*span,1.06f*span,1.17f*span,Ink,span*.12f);
            b.Box(cx-.46f*span,cy-.47f*span,.92f*span,1.02f*span,mine?Sun:Milk,span*.09f);
            b.Box(cx-.46f*span,cy+.43f*span,.92f*span,.14f*span,Colors[hero]);
            b.Portrait(!M.Reverse(stub),hero,cx-.445f*span,cy-.46f*span,.89f*span,false);
            b.Box(cx-.15f*span,cy-.61f*span,.3f*span,.17f*span,Ink,.02f*span);
        }

        void MaskScene(TurnState t,float age)
        {
            int stub=t.Stub,id=M.Suit(stub),fit=M.Fit(stub),hue=FittingColors[fit];
            int hero=game.Players[t.Star].Hero;
            float time=feedback==0?37:age;
            float inwards=1-Smooth(time/5),jump=Hop((time-6)/9);
            float wobble=feedback==0?0:Mathf.Sin(time*.26f);
            float panel=607+inwards*400,cx=361-inwards*398;
            float side=(fit==M.Giant?389:334)*(1+.07f*jump);
            ui.NextGroup();
            ui.Box(0,76,1600,655,Ink,0,.77f);
            // A changing-room mirror with its lights, a hanger and the shift ticket.
            ui.Box(cx-225,112,450,538,Ink,9);
            ui.Box(cx-211,123,422,510,hue,7);
            ui.Box(cx-185,149,370,459,Indigo,5);
            for(int i=-1;i<=1;i+=2) for(int j=0;j<10;j++)
                ui.Oval(cx+i*194,175+38*j,12,12,j%2==0?White:Milk);
            ui.Oval(cx,537,292,52,Ink,0,.74f);
            if(time<5) ui.Crew(hero,0,cx,548,331);
            else WearCostume(ui,hero,stub,cx,548-25*jump,side,false,wobble*2-jump*7,White,t.Star==me);
            ui.Badge(cx-196,537,392,81,Ink,14);
            ui.Words(Shorten(NameOf(t.Star),7)+"   /   대타",cx-178,539,356,71,36,hue);
            ui.Box(panel,139,849,488,Ink,28);
            ui.Box(panel+12,151,825,464,Milk,19);
            ui.Box(panel+30,169,789,64,Ink,10);
            ui.Words("탈 대타     "+M.Number(stub),panel+54,167,390,64,29,hue,Left);
            ui.Words("매 턴   "+M.Rates[fit],panel+436,167,350,64,29,White,Right);
            ui.Words(M.Title(id),panel+46,237,522,98,55,Ink,Left);
            ui.Box(panel+578,252,228,65,hue,11);
            ui.Words(M.Modes[fit],panel+580,251,224,64,30,Ink);
            ui.Words("“"+MaskBoasts[id]+"”",panel+44,326,763,63,32,Indigo,Left,lettering:lettering);
            Dashes(panel+48,400,754,Indigo);
            ui.Words(M.Acts[id]+"    →    "+MaskAim(t),panel+46,410,762,86,42,M.Reverse(stub)?0xa42e4d:0x126342,Left);
            ui.Words(CostumeDetail(t),panel+46,503,755,46,26,Ink,Left);
            ui.Words("첫 타 뒤 생존 시   "+M.Tag(id)+"     /     장비로 결과가 바뀔 수 있어",panel+46,549,763,43,22,Indigo,Left);
            ui.Badge(435,643,736,60,hue,12);
            ui.Words("탈 전체  3%    ·    이 탈  0.1%    ·    이 탈 안에서  "+M.Odds[fit],449,642,708,58,24,Ink);
        }

        void MaskRail(TurnState t)
        {
            int id=M.Suit(t.Stub),fit=M.Fit(t.Stub);
            ui.Rival(M.Boss(id),162,789,69,49,M.Reverse(t.Stub));
            ui.Words(Shorten(NameOf(t.Star),6)+"   "+M.Acts[id],205,734,238,32,20,FittingColors[fit],Left);
            ui.Words(M.Modes[fit]+"   "+M.Rates[fit],205,764,238,26,17,Milk,Left);
        }
    }
}

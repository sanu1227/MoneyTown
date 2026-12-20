using static Sillyeok.Board;
using C=Sillyeok.NightCatalog;
using T=Sillyeok.NightTape;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        // Short reactions to the actual casts in TurnSample. The numbers, gear
        // and the target portrait below always come from the finished turn.
        static readonly string[] TapeLines={
            "약 봉투에 심지를 왜 달았어?",
            "저기요. 손님 상처가 다 나았는데요.",
            "붕대 감아 달랬지. 숨은 쉬게 해 줘야지.",
            "저쪽은 산재 처리 안 되는데.",
            "볼륨 줄여. 저쪽에서 부품 떨어진다.",
            "어? 한 번 더 들으니까 안 아픈데?",
            "소리만 크다며!",
            "착불이라더니 누가 몸으로 받으래?",
            "반품까지 같은 차로 갔습니다.",
            "한 상자 시켰는데 한 차가 왔네.",
            "연고 발라 줄게. 거기 딱 서 봐.",
            "사장님, 연고가 굳어서 돌이 됐어요.",
            "다 먹고 쓰러져. 한 줄 남았어.",
            "그거 유통기한 지난 거야!",
            "소리 지르면 낫는다길래. 조금 덜 아프지?",
            "마이크 끄니까 딱 원래대로네.",
            "끝 음을 그렇게까지 올릴 일이야?",
            "약국에서 보낸 게 맞아? 사람 하나 살렸는데.",
            "약값이랑 배송비가 같아서 취소했어.",
            "여긴 한 알이 한 상자야?",
            "한 발 더요? 손님이 원하신 거예요.",
            "관객이 박수를 쳐서 한 대 더 맞을 뻔했어.",
            "박자 맞췄어. 맥박은 조금 빨라졌고.",
            "박자 놓쳐서 살았다.",
            "나 이제 박수 소리만 나도 움찔해.",
            "저쪽에서 사인해 달래. 팬이래.",
            "앵콜 금지. 진짜로 금지.",
            "문 앞에 놓고 벨 누르랬지, 문을 치랬어?",
            "메아리랑 원래 소리가 서로 지웠어.",
            "두 번 주문하신 분? 어, 이미 받으셨네.",
            "방향 틀었어. 맞을 건 맞고 가셔야죠.",
            "다행이다. 택배가 조금만 터졌네.",
            "이 약통, 사람보다 길을 잘 찾아.",
            "저쪽도 단골이라 그냥 두고 왔어.",
            "끝까지 들었으면 더 아팠을걸.",
            "이 노래 신청한 사람 누구야. 잠깐 보자.",
            "손님, 이 곡은 중간에 못 끊습니다.",
            "주소 안 썼는데 어떻게 찾아갔지?",
            "도착하자마자 회수해 갔어.",
            "주소록 첫 줄에 네 이름 써 놓길 잘했다."
        };

        void CinemaTape()
        {
            for(int i=0;i<4;i++) {
                float x=49+i*378;
                bool hot=Area("turnFilmArea"+i,x,152,365,65);
                bool on=i==district;
                ui.Box(x,152,365,65,on?Sun:hot?Milk:Indigo,10);
                ui.Words((i+1)+"   "+NightWork.Dept[i]+" 무기",x+5,153,354,58,26,on||hot?Ink:White);
                if(on) ui.Box(x+169,204,17,17,Sun,0,1,45);
            }
            ui.Box(48,237,1502,56,Ink,7);
            ui.Words("테이프 개조   /   "+T.Actions[district],73,236,697,54,26,Sun,Left);
            ui.Words("거꾸로 붙으면 방향이 바뀌고, 한 롤을 다 쓰면 더 세져.",752,237,761,51,21,Milk,Right);
            for(int part=0;part<4;part++) {
                int recipe=district*4+part;
                float y=307+part*127;
                Paper(48,y,1500,113,Milk,10);
                ui.TapeIcon(0,102,y+55,75,1,part*12-15);
                ui.Words(T.Names[recipe],154,y+9,342,52,30,Ink,Left);
                ui.Words(NightWork.Dept[part]+" 스킬  ·  "+T.Parts[part],156,y+60,337,37,20,DeepSea,Left);
                int count=T.Weight(recipe,2)>0?3:2;
                float pitch=1016f/count;
                for(int r=0;r<count;r++) {
                    int clip=T.Clip(recipe,r);
                    float x=509+pitch*r,w=pitch-11;
                    bool hot=Area("turnFilmPick"+(TurnSample.TapeStart+clip),x,y+12,w,89);
                    int hue=TapeColor(r);
                    ui.Box(x,y+12,w,89,hot?hue:Indigo,8);
                    ui.Box(x+6,y+23,6,67,hot?Ink:hue);
                    ui.Words(T.Results[r],x+27,y+16,w*.51f-26,42,24,hot?Ink:hue,Left);
                    ui.Words(T.Rate(recipe,r),x+w*.51f,y+15,w*.49f-23,44,25,hot?Ink:White,Right);
                    string amount=r==0 && part==1?"2 · 위급하면 5":r<2 && part==3?
                        "기본값만큼":T.Power(recipe,r,false,1).ToString();
                    ui.Words("위력  "+amount,x+27,y+56,w-68,35,19,hot?Ink:Milk,Left);
                    ui.Words("›",x+w-57,y+47,43,47,32,hot?Ink:hue);
                }
            }
        }

        void TapeResultCard()
        {
            var h=sample.TapeHit;
            int code=T.Id(h.Tape),mark=T.Read(h.Tape),result=T.Outcome(mark);
            int hue=TapeColor(result),actor=h.From;
            var kit=Trip.Kits[actor];
            ui.Box(259,115,1080,108,Ink,10);
            ui.TapeIcon(result,329,169,104,1,-9);
            ui.Words("테이프 개조    /    "+C.Zone[Trip.Zone],399,121,561,42,21,hue,Left);
            ui.Words(T.Names[code],397,159,543,55,35,White,Left);
            ui.Words(T.Results[result]+"    "+T.Rate(code,result),913,126,384,83,32,hue,Right);

            ui.Box(277,243,1046,215,Indigo,12);
            ui.Portrait(!h.Blunder,game.Players[actor].Hero,313,254,161,false);
            ui.Words(NameOf(actor),291,411,203,44,23,Milk,border:2);
            if(h.To<0) {
                int enemy=Trip.Pack.Trail[game.Hits.IndexOf(h)].To;
                ui.Rival(Trip.UnitArt(enemy),1202,405,178,147,false);
            } else ui.Portrait(h.Delta>=0,game.Players[h.To].Hero,1116,254,161,true);
            ui.Words(StrikeTarget(h),1080,410,235,44,23,Milk,border:2);

            int slot=T.Slot(mark);
            ItemIcon(kit.Items[1],548,291,62,false,-6);
            ItemIcon(kit.Items[slot],1044,291,62,false,6);
            ui.Words(C.Part[kit.Items[1]]+"  +  "+C.Part[kit.Items[slot]],586,268,423,53,23,Milk);
            int adjustment=TapeChange(h);
            ui.Box(511,336,564,99,Ink,6);
            void Value(int column,string title,int number,int color) {
                float x=524+column*185;
                ui.Words(title,x,339,162,37,19,White);
                ui.Words(Plus(number),x,370,162,62,35,color);
            }
            Value(0,"기본",h.Raw,Milk);
            Value(1,T.Low(mark)?"비상 붕대":"테이프",adjustment,hue);
            ui.Words("›",682,350,35,76,30,Slate);
            ui.Words("=",869,350,35,76,25,Slate);
            Value(2,h.Delta==0?"상쇄":h.Delta<0?"피해":"회복",h.Delta,ResultInk(h));
            ui.Words("“"+TapeLines[sample.Index-TurnSample.TapeStart]+"”",283,470,1035,76,30,Ink);
            Dashes(301,550,991,Ink);
            ui.Words("턴 종료     /     팀 체력 "+game.Team+"     ·     적 "+game.Enemy+"     ·     합동기 "+game.Charge,
                310,568,977,66,25,Indigo);
        }
    }
}

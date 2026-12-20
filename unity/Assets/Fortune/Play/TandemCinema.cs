using UnityEngine;
using static Sillyeok.Board;
using T=Sillyeok.NightTandem;
using C=Sillyeok.NightCatalog;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        static readonly string[] DoubleBillLines={
            "“폭죽 두 발이요. 심지는 하나입니다.”","“환자분, 왜 저희를 때리시죠?”",
            "“한 번 더! …그건 안 해도 됐는데.”","“완충재가… 화약인데요?”",
            "“우리 친한 거 맞지? 맞기 전에 대답해.”","“둘이서 왔는데 침대가 하나네.”",
            "“맨 앞줄 한 분만 눈 감으세요.”","“배송 완료. 옆에 있던 분께 드렸어요.”",
            "“방금 박수 소리 맞죠?”","“다음 환자분! 어디 가세요!”",
            "“오늘 두 배로 받기로 했어.”","“앙코르 신청한 분 어디 계세요?”",
            "“반송료는 제가 몸으로 낼게요.”","“문병 왔는데 제가 눕게 생겼어요.”",
            "“누가 무대고 누가 객석이지?”","“보낸 사람도 받는 사람도 저래요.”",
            "“다행이다. 거꾸로 들고 있었어.”","“처방전 뒤에 뭐라고 쓴 거야?”",
            "“한 숟갈에 한 병씩이라고요?”","“앰프는 한 대만 켜라니까!”",
            "“네 대본에 내 이름 써 있어.”","“쟤가 우리 파트까지 다 외웠어.”",
            "“회장님 카드예요. 일시불로 긁어 주세요.”","“소품팀! 이거 진짜잖아!”"
        };

        void CinemaTandems()
        {
            for(int pageId=0;pageId<6;pageId++) {
                string label=pageId<4?NightWork.Dept[pageId]+" 주연":pageId==4?"거꾸로 · 두 배":"교환 · 대형 사고";
                Button("turnFilmArea"+pageId,label,55+250*pageId,152,237,58,pageId==district?Sun:Milk,24);
            }
            for(int j=0;j<4;j++) {
                int item=district*4+j,index=TurnSample.TandemStart+item;
                int id=TurnSample.ScenePair(item),result=TurnSample.SceneEffect(item);
                int lead=TurnSample.Performer(index),mate=TurnSample.SceneMate(item);
                int zone=TurnSample.Venue(index);
                float x=54+375*j;
                bool hot=Area("turnFilmPick"+index,x,236,358,569);
                int col=result==T.Script?DeptColor[id%4]:ActHues[result];
                float bounce=hot && feedback>0?(1+Mathf.Sin(Clock*8))*.5f:0;
                Paper(x,236,358,570,hot?Sun:Milk);
                ui.Box(x+8,244,342,296,Ink,4);
                ui.Panorama(Roads[zone],.51f,x+11,248,336,285);
                ui.Box(x+11,248,336,285,Ink,0,.14f);
                ui.Oval(x+169,494,283,41,Ink,opacity:.68f);
                ui.Crew(lead,1,x+105,502,196,false,10*bounce,4,rim:2);
                ui.Crew(mate,2,x+255,506,195,true,7*bounce,-3,rim:2);
                ui.Box(x+17,256,183,48,Ink,6);
                ui.Words(C.Zone[zone],x+22,255,171,50,22,White);
                ui.Clapper(id,x+274,289,114,.64f+bounce*.36f,8);
                ui.Box(x+15,501,328,48,Ink,8);
                ui.Words(Roster.Names[lead]+"    ×    "+Roster.Names[mate],x+22,500,313,47,23,Milk);
                ui.Words(T.Names[id],x+13,557,332,62,34,Ink);
                ui.Words(T.Targets[id/4]+"   /   "+T.Effects[id%4],x+15,619,326,44,21,Indigo);
                ui.Box(x+16,675,326,58,Ink,8);
                ui.Words(T.Outcomes[result],x+25,675,186,56,23,col);
                ui.Words(T.Rate(result),x+208,675,124,56,24,White);
                ui.Words(hot?"이 장면 재생    ›":result==T.Swap?T.Names[T.Roles(id,result)]+"로 교환":
                    result==T.Script?NightWork.Dept[id/4]+"  +  "+NightWork.Dept[id%4]:T.Rules[result],
                    x+14,739,330,50,22,hot?Ink:Indigo);
            }
        }

        void TandemResult()
        {
            var a=Trip.TandemAt(Trip.Leg);
            int id=a.Id,slot=T.Slot(a.Leg),outcome=a.Result;
            int color=ActHues[outcome];
            ui.Box(273,127,1055,93,Ink,10);
            ui.Clapper(a.Roles,346,160,138,.82f,7);
            ui.Words(PairLabel(a),432,129,489,84,41,Milk,Left);
            ui.Box(939,142,369,63,color,8);
            ui.Words(ActRate(a),947,142,353,61,29,Ink);
            ui.Box(289,240,438,261,Ink,6);
            ui.Panorama(Roads[Trip.Zone],.53f,295,245,426,249);
            ui.Oval(508,470,364,35,Ink,opacity:.65f);
            for(int i=0;i<2;i++) {
                int seat=i==0?a.Lead:a.Mate;
                float x=410+196*i,y=241+88*i;
                int code=Trip.Kits[seat].Items[slot];
                ui.Crew(game.Players[seat].Hero,seat==a.To?(a.Delta<0?3:1):2,x,475,236,i==1,rim:3);
                ui.Box(750,y,565,78,DeptColor[i==0?id/4:id%4],9);
                ItemIcon(code,800,y+39,72);
                ui.Words(NameOf(seat)+"   ·   "+C.Label(code),852,y,440,40,23,Ink,Left);
                ui.Words(i==0?"표적    "+T.Targets[id/4]:"효과    "+T.Effects[id%4],853,y+37,432,38,20,Indigo,Left);
            }
            string change=outcome==T.Swap?T.Names[a.Roles]+"로 교환":T.Rules[outcome];
            ui.Words(change,752,419,562,38,22,Berry,Left);
            ui.Words(ActChange(a),752,457,567,43,22,Indigo,Left);
            ui.Words(DoubleBillLines[sample.Index-TurnSample.TandemStart],282,503,1039,63,27,Ink);
            ui.Box(286,575,1027,84,Indigo,10);
            ui.Words(ActSum(a)+"   "+Plus(a.Delta),302,576,392,43,27,a.Delta<0?0xffa589:Aqua);
            ui.Words(ActHealth(a),302,617,392,38,20,Milk);
            ui.Words("한 턴 합계     팀  "+sample.Team+" → "+game.Team+"     적  "+sample.Enemy+" → "+game.Enemy,
                690,575,600,82,22,White);
        }
    }
}

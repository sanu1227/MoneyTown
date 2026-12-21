using UnityEngine;
using static Sillyeok.Board;
using C=Sillyeok.NightCatalog;
using M=Sillyeok.CrewMemory;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        static string CrewQuip(int tab,M a)
        {
            if(tab==M.Pair) {
                if(a.Result==NightTandem.Swap) return "잠깐만. 방금 네 대사였잖아.";
                if(a.Result==NightTandem.Payday) return "그 카드로 내 월급도 돼요?";
                if(a.Result==NightTandem.Prop) return "소품이라면서요!";
                if(a.To==a.Other && a.Delta<0) return "우리, 무대 밖에서 보자.";
                if(a.To==a.Owner && a.Delta<0) return "네가 나 좀 말리지 그랬어.";
                if(a.To<0 && a.Delta>0) return "쟤도 우리 팀이었어?";
                if(a.Delta==0) return "박수 소리만 컸네.";
                return a.Result==NightTandem.Twice?"앙코르까지 한 번에!":"저희 합 맞춘 적 없는데요?";
            }
            if(tab==M.Parcel) {
                if(a.Result==NightBonus.Refund) return "환불금이 왜 저쪽으로 가요?";
                if(a.Result==NightBonus.Sellout) return "창고 문을 누가 다 열었어?";
                if(a.Result==NightBonus.Wholesale) return "한 박스요? 한 개랬는데!";
                if(a.To<0 && a.Delta>0) return "사장님한테 사은품을 왜 줘?";
                if(a.To==a.Owner && a.Delta<0) return "반품 사유는 이 멍이요.";
                if(a.To>=0 && a.Delta<0) return "이거 착불이었구나.";
                return a.Delta==0?"빈 상자도 덤에 쳐요?":"영수증 버려도 돼?";
            }
            if(tab==M.Refill) {
                if(a.Result==NightFizz.Fountain) return "사장님! 수도부터 잠가요!";
                if(a.Result==NightFizz.Rupture) return "이제 진짜 다 비웠어.";
                if(a.Result==NightFizz.Ice) return "얼음 빼면 몇 모금인데요?";
                if(a.To<0 && a.Delta>0) return "저쪽 테이블은 누가 쐈어?";
                if(a.To>=0 && a.Delta<0) return "빨대 끝이 좀 날카롭네.";
                return a.Extra<0?"근데 보증금은 왜 떼 가요?":"다 마셨는데 또 차네?";
            }
            if(tab==M.Charm) {
                if(a.Result==NightCharm.Dismiss) return "가방에 퇴근 버튼 있었어?";
                if(a.Result==NightCharm.Overtime) return "내일도 같이 차고 오라고요?";
                if(a.Result==NightCharm.Giant) return "기념품이 원래 이렇게 커?";
                if(a.Result==NightCharm.Refund) return "영수증 없이도 되네요.";
                return a.To<0?"아는 사이 아니었어?":"너 아직도 나 기억해?";
            }
            if(tab==M.Kick) {
                switch(a.Result) {
                    case NightKick.Toe:return "발이 아직 거기 있었네.";
                    case NightKick.Orbit:return "한 바퀴 돌고도 얘가 먼저 왔어.";
                    case NightKick.Rider:return "신발아, 주인 좀 잡아 줘!";
                    case NightKick.Store:return "이 안에 간식 넣은 사람?";
                    case NightKick.Lost:return "신발을 왜 네가 신고 나와?";
                    default:return a.Net>0?"끈은 씹지 마!":"양말로 퇴근해도 되죠?";
                }
            }
            if(tab==M.Tune) {
                switch(a.Result) {
                    case NightTune.Fired:return "전 직원 착불로 보냈다고?";
                    case NightTune.Evict:return "반품 사유는 야근입니다.";
                    case NightTune.Warranty:return "사람도 무상 교체가 돼요?";
                    case NightTune.Stock:return "이 나사는 원래 남는 거야.";
                    case NightTune.Cross:return "빨간 선이 두 갠데?";
                    case NightTune.Machine:return "전원부터 뽑으랬잖아!";
                    default:return a.Net>0?"다음엔 저도 좀 고쳐 주세요.":"이제 고장 난 데가 두 곳이네.";
                }
            }
            if(tab==M.Dodge) {
                if(a.Result==NightDodge.Moon) return "이거 달인데 던져도 돼?";
                if(a.Result==NightDodge.Meteor) return a.Trigger>0?"살려 줬더니 운석을 던져?":"공이 타고 있는데?";
                if(a.Result==NightDodge.Bench) return "구경만 한다며!";
                if(a.Result==NightDodge.Ref) return "심판은 누구 편인데요?";
                if(a.To==a.Other && a.Delta<0) return "먼저 던진 건 너야.";
                return a.To<0 && a.Delta>0?"상대 팀인데 왜 받아 줘!":"나 이거 잘 잡지?";
            }
            if(a.Result==NightRescue.Again) return "다시 하라는 말은 안 했는데!";
            if(a.Result==NightRescue.Approved) return "이게 승인된다고요?";
            if(a.Result==NightRescue.Deducted) return "월급날에 돈을 냈어.";
            if(a.To==a.Other && a.Delta<0) return "반성문은 이걸로 퉁치자.";
            if(a.To>=0 && a.Delta<0 || a.To<0 && a.Delta>0) return "수습반 한 명 더 불러!";
            return a.Delta==0?"도착하니까 끝났어.":"다음 사고는 내일 내 줘.";
        }

        // The three panels are one saved contact. The number at the main
        // target excludes splash. The bottom receipt includes every victim.
        void CrewCard(Board b,int tab,int slot,M a)
        {
            int hue=tab==M.Pair?Sun:tab==M.Parcel?Aqua:0xff967d;
            bool boss=M.IsBoss(tab),duet=tab==M.Pair || tab==M.Tune,enemy=a.To<0;
            int tone=a.Net==0?Milk:enemy!=(a.Net>0)?Aqua:0xff8979;
            int model=CrewModel(tab,slot,a);
            string ground=boss?NightGrounds[a.Zone]:Roads[a.Zone];
            CardMasthead(b,CrewSeries(tab),slot,CrewTitle(tab,slot),hue,C.Zone[a.Zone]);
            b.Box(34,133,1532,561,Milk,9);
            b.Panorama(ground,.18f,50,148,592,531);
            b.Box(50,148,592,531,Ink,0,.23f);
            b.Box(652,148,373,531,Indigo);
            b.Panorama(ground,.84f,1035,148,515,531);
            b.Box(1035,148,515,531,Ink,0,.26f);
            CardRays(b,new Vector2(838,374),168,159,hue);
            b.Oval(838,374,277,277,Ink);
            b.Oval(838,374,254,254,Milk);
            CrewToken(b,tab,model,838,369,238,1);
            b.Badge(670,164,335,65,hue);
            b.Words(CrewResult(tab,slot,a),677,163,320,64,31,Ink);
            b.Words(CrewRate(tab,slot,a,a.Result),662,531,353,63,42,White);
            string by=CrewActor(tab,a);
            if(M.HasPartner(tab)) {
                b.Crew(a.Other,duet || tab==M.Dodge?2:3,222,548,285,false,0,-7,rim:4);
                b.Crew(a.Owner,2,442,583,388,false,0,4,rim:5);
            } else {
                b.Crew(a.Owner,2,333,590,408,false,0,3,rim:5);
                if(tab==M.Parcel) by+=" 개봉";
            }
            if(a.Delta<0) b.Art("Broadcast",2,1068,169,443,422,false,.98f,9);
            else if(a.Delta>0) b.Oval(1292,381,427,426,0x1acf86,opacity:.65f);
            if(enemy) b.Rival(a.Stage,1304,584,462,363,false,1,-6,rim:5);
            else b.Crew(a.To,a.Delta<0?3:1,1303,582,357,true,0,-5,rim:5);
            b.Words(Plus(a.MainChange),1097,151,388,145,101,a.Delta<0?Sun:a.Delta>0?Aqua:Milk,border:6,rotation:6);
            void Label(int x,int w,string value,int color) {
                b.Box(x,602,w,77,Ink);
                b.Words(value,x+12,603,w-24,71,29,color);
            }
            Label(50,592,by,White);
            string part=tab==M.Rescue?NightWork.Dept[a.Weapon]+" 무기":tab==M.Charm?
                C.Family[a.Weapon]+" 고리  ·  "+(a.Extra==1?"승리":"패배"):CrewOutfit(tab,slot);
            Label(652,373,part,hue);
            Label(1035,515,CrewTarget(a),White);
            if(tab>=M.Refill) {
                string line=tab==M.Kick?a.Turn+"턴   ·   첫 타 −"+a.Trigger+"    ›   "+NightKick.Distance[a.Result]:
                    tab==M.Tune?a.Turn+"턴   ·   순정 "+Plus(a.Trigger)+"    ›   수리 "+Plus(a.Raw):
                    tab==M.Refill?"넘친 회복 "+a.Trigger+"   ·   합동기 "+Plus(a.Extra):
                    tab==M.Charm?"할증 −"+a.Trigger+"   ·   "+NightCharm.Engravings[a.Weapon]:
                    "첫 타 "+Plus(a.Trigger)+"   ·   "+(a.Result==NightDodge.Meteor?"적 방어막 ":"팀 방어막 ")+Plus(a.Extra);
                b.Badge(69,165,550,65,Ink);
                b.Words(line,82,166,524,60,26,Sun);
            }
            b.Words("“"+CrewQuip(tab,a)+"”",53,712,860,131,48,Milk,Left,lettering:lettering);
            b.Box(942,719,607,133,hue,10);
            string breakdown="기본 "+Plus(a.Raw);
            if((tab==M.Kick || tab==M.Tune) && a.Extra!=0) breakdown+="   ·   합동기 "+Plus(a.Extra);
            if(a.Aid>0) breakdown="선회복 +"+a.Aid+"     피해 "+(-a.Delta);
            if(a.Spill>0) breakdown="주 표적 "+Plus(a.MainChange)+"     주변 "+a.Spill+"마리 −1씩";
            b.Words(breakdown,955,722,577,55,28,Ink);
            b.Words((enemy?boss?"보스":"적 무리":"우리 팀")+" 체력   "+Plus(a.Net),954,774,577,66,34,Ink);
            b.Box(954,752,10,62,tone,4);
        }
    }
}

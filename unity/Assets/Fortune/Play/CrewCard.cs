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
            bool boss=tab==M.Parcel,duet=tab==M.Pair,enemy=a.To<0;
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
            b.Words(CrewRate(tab,a.Result),662,531,353,63,42,White);
            string by=Roster.Names[a.Owner];
            if(!boss) {
                b.Crew(a.Other,duet?2:3,222,548,285,false,0,-7,rim:4);
                b.Crew(a.Owner,2,442,583,388,false,0,4,rim:5);
                by=duet?by+"  ×  "+Roster.Names[a.Other]:Roster.Names[a.Other]+" 사고에 "+by+" 출동";
            } else {
                b.Crew(a.Owner,2,333,590,408,false,0,3,rim:5);
                by+=" 개봉";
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
            Label(652,373,tab==M.Rescue?NightWork.Dept[a.Weapon]+" 무기":CrewOutfit(tab,slot),hue);
            Label(1035,515,CrewTarget(a),White);
            b.Words("“"+CrewQuip(tab,a)+"”",53,712,860,131,48,Milk,Left,lettering:lettering);
            b.Box(942,719,607,133,hue,10);
            string breakdown="기본 "+Plus(a.Raw);
            if(a.Aid>0) breakdown="선회복 +"+a.Aid+"     피해 "+(-a.Delta);
            if(a.Spill>0) breakdown="주 표적 "+Plus(a.MainChange)+"     주변 "+a.Spill+"마리 −1씩";
            b.Words(breakdown,955,722,577,55,28,Ink);
            b.Words((enemy?boss?"보스":"적 무리":"우리 팀")+" 체력   "+Plus(a.Net),954,774,577,66,34,Ink);
            b.Box(954,752,10,62,tone,4);
        }
    }
}

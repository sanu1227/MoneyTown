using UnityEngine;
using C=Sillyeok.NightCatalog;
using Q=Sillyeok.ClauseTicket;
using static Sillyeok.Board;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        bool clauseGuide;
        bool HasClauses => OnNight && Trip.Clauses && game.Turn!=null;
        bool Signing => HasClauses && Trip.SignHere && (game.Phase==Phase.Draw ||
            game.Turn.Number==1 && (game.Picking || game.Turn.Step==TurnStep.Spinning));
        int Unread => Q.Count-C.Bits(Trip.Signed);
        const int SealingWax=0xf83454;
        static readonly int[] ClauseHues={0x87ebe1,0xff898f,Sun,0xc0ef78,0xb7b6ff,0xffb479};
        static readonly ParkProp[] ClauseArt={
            ParkProp.GoldenTicket,ParkProp.Lightning,ParkProp.Token,
            ParkProp.FirstAid,ParkProp.Mirror,ParkProp.Vinyl
        };
        // Short lines fit two columns even in an 800x450 window.
        static readonly string[] ClauseText={
            "팀 완치. 적이 스스로 피해 80.\n직원도 적에게 20씩.",
            "반장부터 적까지 전부 한통속.\n차례대로 반장에게 피해 20씩.",
            "양쪽 체력 절반. 반반으로 한쪽에 +20.\n더 늘어난 쪽에 적이 80. 동점은 반반.",
            "팀 체력 1. 적이 팀을 80 회복.\n직원은 팀 체력만큼 적 공격.",
            "적이 반반으로 한쪽에 피해 8.\n직원은 실제 맞은 대상에게 40씩.",
            "직원은 ¼로 자신, 나머지는 적에게 4.\n팀이 맞았으면 적, 아니면 팀에 80."
        };
        static readonly string[] ClausePairs={
            "선 퇴근","단체 도장","첫 반장","대타 투입","정산 성공","환불 폭탄",
            "진료 완료","오진","복사 성공","급지 오류","산 증인","전원 무죄"
        };
        static readonly string[] ClauseEnd={
            "팀은 완치. 퇴근 도장은 적 이마에 찍혔다.",
            "도장 하나로 부족해서 전 직원이 줄을 섰다.",
            "반장이 제일 먼저 자기를 때렸다. 다들 따라 했다.",
            "중간에 한 명이 대신 맞았다. 그래도 반장은 퇴장했다.",
            "체력을 더 많이 돌려받은 막차가 스스로 환급금을 냈다.",
            "치료비가 회복량보다 비쌌다. 팀이 전액 부담했다.",
            "팀 체력 1에서 79 회복. 치료받은 손으로 적을 때렸다.",
            "적이 자기 체력을 1 회복했다. 환자 쪽은 끝내 쓰러졌다.",
            "첫 공격이 적에게 박혔다. 사본도 같은 곳으로 갔다.",
            "직원한테 쏜 한 발을 우리 직원들이 두 번 더 복사했다.",
            "동료가 스스로 맞아 줬다. 고발 성공, 막차가 대신 냈다.",
            "전 직원이 적만 잘 때렸다. 고발할 게 없어 우리가 맞았다."
        };
        string NextClause()
        {
            if(Unread!=1) return "남은 "+Unread+"장   ·   각각 1/"+Unread;
            int last=0;
            while((Trip.Signed&(1<<last))!=0) last++;
            return Q.Names[last]+" 확정";
        }
        string ClauseRates()
        {
            if(Signing) return "첫 턴 약관   /   "+NextClause()+"   ·   Y 약관";
            if(Scheduled) return BroadcastRates();
            return "희귀 6%   검정 0.5%   장치 20%   금박 0.00004%   F9 방송   Y 약관";
        }
        void ClauseGuide()
        {
            ui.NextGroup();
            ui.Box(0,0,1600,900,Ink,0,.94f);
            ui.Box(0,0,1600,8,SealingWax);
            ui.Badge(61,34,166,66,Sun,8);
            ui.Words("제197조",66,34,155,64,29,Ink);
            ui.Words("깨알 약관",252,26,353,85,47,White,Left);
            string header=Signing?"첫 턴   /   "+NextClause():Trip.Waiver?"보스전 첫 턴마다 한 장씩":"원정 한 턴마다    ·    각각 10억 분의 1";
            ui.Words(header,574,40,678,63,28,Sun,Left);
            Button("turnClauses","Y   기본표",1254,40,160,61,Aqua,21);
            Button("turnGuide","닫기",1422,40,130,61,Milk,21);
            ui.Words(Trip.Waiver?"보스 서명   "+C.Bits(Trip.Signed)+" / 6    ·    한 번 뽑은 약관은 다음 보스의 추첨에서 빠져.":
                "197번이 나오면 500만 장 중 한 장을 뽑아. 여섯 종류 합쳐 0.0000006%.",
                63,114,1478,64,24,Milk,Left);
            InsertCards(true,false,false);
            string note=Trip.Waiver?"보스 첫 턴 외에는 정규 확률. 체험은 수첩 기록과 보상에서 제외돼.":
                "직원과 적이 한 턴 동안 함께 적용해. 난이도, 자석, 방어막, 구역 효과도 그대로야.";
            ui.Words(note,63,804,1100,64,22,Aqua,Left);
            ui.Words(network?game.Picking?"선택 "+game.Turn.Seconds+"초 남음":"온라인 진행 중":"F2   닫기",1163,804,372,64,22,Sun,Right);
        }

        void SignatureStatus(float x,float y,int bit,int color)
        {
            bool done=(Trip.Signed&bit)!=0;
            bool live=Signing && !done;
            ui.Box(x,y,208,111,live?color:done?Indigo:Ink,8);
            if(done) {
                ui.Words("서명 완료",x+7,y+14,194,76,32,Aqua,rotation:-7);
                Dashes(x+24,y+87,160,Aqua);
            } else {
                ui.Words((live?"이번":"다음")+" 보스",x+6,y+8,196,39,19,live?Indigo:White);
                ui.Words(Unread==1?"확정":"1 / "+Unread,x+6,y+42,196,60,36,live?Ink:Sun);
            }
        }
    }
}

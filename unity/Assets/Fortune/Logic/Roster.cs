using System;

namespace Sillyeok
{
    public static class Roster
    {
        public static readonly string[] Names = { "건우", "해나", "보리", "시후" };
        public static readonly string[] Cheers = { "ㅋㅋㅋ", "미안!", "최고!", "억울해!" };
        public static readonly string[] Stats = { "상대 피해", "상대 회복", "아군 피해", "아군 회복", "도장 발동" };
        public static readonly string[] Awards = { "펀치왕", "상대 전담 주치의", "우정 파괴자", "우리 팀 의무실", "도장 수집왕" };
        public static readonly string[] Art = { "Gunwoo", "Haena", "Bori", "Sihu" };
        public static readonly string[] Jobs = { "힘자랑 기계 담당", "퍼레이드 연주자", "팝콘 매점 담당", "범퍼카 안전요원" };
        public static readonly string[] Bios = {
            "쉬는 시간마다 작업복을 돌돌 말아 베고 잔다. 뺨에 지퍼 자국이 난 채로 손님을 맞은 게 벌써 세 번째다.",
            "퍼레이드가 끝나고 매표소에 표 한 장이 남아 있었다. 보리가 딱 천 장을 세고 물 마시러 간 사이였다.",
            "여름 내내 넷이 모은 표를 팝콘 통에 담아 뒀다. 열 장씩 백 묶음. 아까까지만 해도 그랬다.",
            "범퍼카가 멈추면 벨트부터 풀어 준다. 오늘은 퇴근 전에 휴게실 문 폭부터 쟀다. 호랑이 어깨보다 좁다."
        };
        public static readonly string[] Intros = {
            "오늘은 베개 베고 잔다. 진짜로.",
            "반 줄까? 아직 안 먹은 쪽 있어.",
            "아흔일곱, 아흔여덟… 야, 말 걸지 마.",
            "일단 따 와. 문은 내가 뗄게."
        };
        public static readonly string[] Blunders = {
            "이제 한 대 더 칠 수 있잖아.", "나 한 입도 안 먹었어!", "그건 시식용인데.", "내가 멈추랬지."
        };
        public static readonly string[] Tricks = { "별망치 내려찍기", "엇박자 탬버린", "팝콘 한 바가지", "호루라기 돌려차기" };
        public static readonly string[] Beasts = { "꿀꺽통", "DJ 쿵", "솜대장" };
        public static readonly string[] Streets = { "매표소", "범퍼카장", "뽑기 광장" };
        public static readonly string[] Rounds = { "예선", "준결승", "결승" };
        public static readonly string[] Taunts = {
            "잔돈이요? 잠깐만요. 꿀꺽.", "한 번 부딪치고 끝낼 거야?", "나 베고 자면 너도 물 거야."
        };
        public static readonly string[] Signatures = { "토큰 뒤집기", "더블 비트", "사탕 뺏기" };
        public static string SignatureInfo(int stage)
        {
            int self=ActionOdds.SelfHitPercent(stage);
            string team="우리 편 "+(100-self)+"%",boss=Beasts[stage]+" "+self+"%";
            if(stage==0) return "맞는 쪽   ·   앞면 "+team+"    /    뒷면 "+boss;
            if(stage==1) return "맞는 쪽 (두 번 추첨)   ·   "+team+"    /    "+boss;
            return "체력을 뺏길 쪽   ·   "+team+"    /    "+boss;
        }
        public static readonly string[] Seals = { "반사 신경", "응급처치", "과충전", "나눔의 미덕", "수상한 보상", "뒤늦은 사과" };
        // The clinic doubles healing before the health cap, never damage.
        static string[] SealEffects(int heal) => new[] {
            "맞으면 아무에게나 피해 2", "맞으면 팀 체력 "+heal+" 회복", "회복되면 아무에게나 피해 4",
            "회복받으면 팀 체력 "+heal+" 추가 회복", "적을 회복시키면 팀 체력 "+(heal*2)+" 회복", "동료를 때리면 맞은 동료 "+heal+" 회복"
        };
        public static readonly string[] Effects=SealEffects(2);
        static readonly string[] ClinicEffects=SealEffects(4);
        public static string[] EffectsFor(int rule) => rule==MarketRule.Clinic?ClinicEffects:Effects;

        public static readonly string[] Rules = { "첫 손님", "사탕 두 배", "인기 폭발", "막판 뒤집기", "첫인상", "쌍도장", "랜덤 캡슐", "꼬인 끈", "사탕 시식", "되갚기" };
        public static readonly string[] RuleInfo = {
            "처음 맞은 팀원의 도장은 조건 없이 발동합니다.",
            "양쪽 모두 회복량이 두 배가 됩니다.",
            "아군에게 향하는 기본 효과가 한 명에게 집중됩니다. 대상은 주기적으로 바뀝니다.",
            "솜대장 체력이 절반 이하가 되면 도장 피해가 두 배가 됩니다.",
            "솜대장의 첫 행동은 효과가 세 배입니다.",
            "첫 합동기 때 두 사람의 새 도장이 조건 없이 발동합니다.",
            "합동기 후 누군가 피해 8을 받거나 체력 8을 회복합니다.",
            "평소보다 아군을 더 자주 맞힙니다.",
            "아군과 적 모두 평소보다 자주 회복합니다.",
            "첫 아군 오발과 첫 상대 회복을 각각 한 번씩, 행동한 사람이나 상대에게 되돌립니다."
        };
        public static readonly string[] Calls = { "자동", "앞으로", "왼쪽", "뒤로", "오른쪽", "공격", "회피", "파고들기", "내려찍기" };
        public static readonly string[] Story = {
            "휴게실에 둘 호랑이 인형은 경품표 1,000장.",
            "통에 999장. 남은 한 장은 해나 입에 있다.",
            "폐장조가 세 경기를 이기면 까랑이 마지막 한 장을 준다. 네 사람의 체력은 하나다."
        };

        public static string Actor(int seat, Frame frame)
        {
            return seat < 0 ? Beasts[frame.Stage] : Names[frame.Players[seat].Hero];
        }

        public static string RulingName(int verdict) =>
            BlackTicket.Ends(verdict)?BlackTicket.Names[verdict-BlackTicket.First]:
            verdict==Moment.Timeout?"무작위 판정":"최종 판정";
        public static string RulingSide(Impact h) => h.To<0?"상대 체력":"팀 체력";

        public static string Describe(Impact hit, Frame frame)
        {
            return Describe(hit,Actor(hit.From,frame),Actor(hit.To,frame),hit.Partner<0?null:Actor(hit.Partner,frame),Moment.Verdict(frame,hit));
        }
        public static string Describe(Impact hit,string subject,string target,string partner=null,int verdict=0)
        {
            if(hit.Cause==Technique.Overtime) return RulingName(verdict)+"  ›  "+RulingSide(hit)+" "+Change(hit);
            if(partner!=null) return subject+" + "+partner+"  ›  "+target+" "+Change(hit);
            if(hit.Cause==Technique.Coin) return (hit.To<0?"뒷면! ":"앞면! ")+target+" "+Change(hit);
            if(hit.Cause==Technique.Payback) return subject+"의 되갚기! "+target+" "+Change(hit);
            if(hit.Cause==Technique.Pouch) return subject+"의 랜덤 캡슐! "+target+" "+Change(hit);
            if(Technique.IsExtra(hit.Cause) || hit.Cause==Technique.Drum || hit.Cause==Technique.Bite)
                return Technique.Name(hit.Cause)+"! "+target+" "+Change(hit);
            string amount = Math.Abs(hit.Delta).ToString();
            if (hit.Delta == 0) return subject + "의 회복! " + target + " 체력은 이미 가득";
            if (hit.From == hit.To) return subject + (hit.Delta > 0 ? " 자가 회복 +" : " 자폭 -") + amount;
            return subject + (hit.Delta > 0 ? "의 회복! " : "의 일격! ") + target + (hit.Delta > 0 ? " +" : " -") + amount;
        }
        public static string Change(Impact hit) => hit.Delta==0?"가득":hit.Delta>0?"+"+hit.Delta:hit.Delta.ToString();
    }
}

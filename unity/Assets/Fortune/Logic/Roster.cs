using System;

namespace Sillyeok
{
    public static class Roster
    {
        public static readonly string[] Names = { "깡쇠", "장단", "홍시", "휘영" };
        public static readonly string[] Cheers = { "ㅋㅋㅋ", "미안!", "최고!", "억울해!" };
        public static readonly string[] Stats = { "상대 피해", "상대 회복", "아군 피해", "아군 회복", "도장 발동" };
        public static readonly string[] Awards = { "펀치왕", "상대 전담 주치의", "우정 파괴자", "우리 팀 의무실", "도장 수집왕" };
        public static readonly string[] Art = { "Mallet", "Tambourine", "Popcorn", "Wing" };
        public static readonly string[] Jobs = { "펀치 기계 단골", "퍼레이드 맨 앞줄", "경품표 총무", "고소공포증 있는 새" };
        public static readonly string[] Bios = {
            "망치로 종을 울리면 표를 열 장 준다. 깡쇠는 그 옆에 달린 화재경보기를 두 번이나 울렸다.",
            "경품표가 딱 한 장 남길래 사탕으로 바꿨다. 홍시가 천 장씩 묶는 중인 줄은 몰랐다.",
            "여름 내내 모은 표를 팝콘 통에 숨겼다. 표를 세다 말고 떨어진 사탕 껍질을 발견했다.",
            "날아가는 건 괜찮다. 발판에 묶여 천천히 올라가는 게 싫다. 그래서 범퍼카만 열일곱 번 탔다."
        };
        public static readonly string[] Intros = {
            "세 번 안에 끝낸다. 몇 번째 세 번인지는 묻지 마.",
            "이거 다 먹고 나면, 나도 두 손 쓸 수 있어.",
            "자, 마지막으로 한 번만 더 세자.",
            "내가 가서 차고 올게. 넌 팝콘이나 받아."
        };
        public static readonly string[] Blunders = {
            "두 번 이기려고 살려 둔 거야!", "이거 또 먹으면 안 되는데.", "사탕도 한 장인 거 알지?", "내가 잘못 본 걸로 하자."
        };
        public static readonly string[] Tricks = { "종 울리기", "한 박자 먼저", "팝콘 날리기", "공중 돌려차기" };
        public static readonly string[] Beasts = { "꿀꺽통", "DJ 쿵", "솜대장" };
        public static readonly string[] Streets = { "매표소", "범퍼카장", "뽑기 광장" };
        public static readonly string[] Rounds = { "예선", "준결승", "결승" };
        public static readonly string[] Taunts = {
            "잔돈이요? 잠깐만요. 꿀꺽.", "한 번 부딪치고 끝낼 거야?", "근데 나, 너희 집에 가기 싫은데."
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
        public static readonly string[] Effects = {
            "맞으면 아무나 2 피해", "맞으면 우리 편 2 회복", "회복되면 아무나 4 피해",
            "회복되면 다른 친구 2 회복", "상대를 살리면 우리 편 4 회복", "친구를 때리면 그 친구 2 회복"
        };
        public static readonly string[] Rules = { "첫 손님", "사탕 두 배", "인기 폭발", "막판 뒤집기", "첫인상", "쌍도장", "랜덤 캡슐", "꼬인 끈", "사탕 시식", "되갚기" };
        public static readonly string[] RuleInfo = {
            "처음 맞은 우리 편은 조건 없이 도장이 한 번 터져!",
            "별사탕이 두 알씩! 양쪽 다 회복량 두 배.",
            "5초마다 한 명에게 우리 편을 향한 기본 효과가 몰린다.",
            "솜대장 체력이 절반까지 내려가면 모든 도장 피해가 두 배.",
            "솜대장이 첫 동작에 힘을 쏟는다. 첫 효과만 세 배!",
            "첫 합동기 뒤 두 사람의 새 도장이 차례로 터져!",
            "합동기 뒤 짝꿍이 던져. 아무나 피해 8 또는 회복 8, 반반.",
            "신발 끈이 엉켰다! 상대 공격도 아군 오발도 40%.",
            "한 입씩만! 아군 회복도 상대 회복도 20%.",
            "친구 오발과 상대 회복, 한 번씩 받은 만큼 돌려준다!"
        };
        public static readonly string[] Calls = { "자동", "앞으로", "왼쪽", "뒤로", "오른쪽", "공격", "회피", "파고들기", "내려찍기" };
        public static readonly string[] Story = {
            "대왕 호랑이 인형은 경품표 1,000장.",
            "올여름에 모은 표는 999장. 나머지 한 장은 장단 입에 있다.",
            "폐장 후 세 경기를 이기면 마지막 한 장을 준다. 경기권은 한 장, 체력도 하나다."
        };

        public static string Actor(int seat, Frame frame)
        {
            return seat < 0 ? Beasts[frame.Stage] : Names[frame.Players[seat].Hero];
        }

        public static string Describe(Impact hit, Frame frame)
        {
            return Describe(hit,Actor(hit.From,frame),Actor(hit.To,frame),hit.Partner<0?null:Actor(hit.Partner,frame));
        }
        public static string Describe(Impact hit,string subject,string target,string partner=null)
        {
            if(hit.Cause==Technique.Overtime) subject="끝장 추첨";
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

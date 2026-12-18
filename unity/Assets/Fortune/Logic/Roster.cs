using System;

namespace Sillyeok
{
    public static class Roster
    {
        public static readonly string[] Names = { "깡쇠", "장단", "홍시", "휘영" };
        public static readonly string[] Cheers = { "ㅋㅋㅋ", "미안!", "최고!", "억울해!" };
        public static readonly string[] Stats = { "상대 피해", "상대 회복", "아군 피해", "아군 회복", "도장 발동" };
        public static readonly string[] Awards = { "장터의 해결사", "상대 전담 주치의", "우정 파괴자", "시장 명의", "도장 수집왕" };
        public static readonly string[] Art = { "Club", "Gong", "Fan", "Wing" };
        public static readonly string[] Jobs = { "떡집 도깨비", "방송반 토끼", "과일전 장부꾼", "지붕을 나는 배달부" };
        public static readonly string[] Bios = {
            "새벽 배달에 신발이 터졌다. 크고 작은 모든 사고는 계획에 있었다고 우긴다.",
            "경품 소식을 전하면서 ‘우승 시’를 쏙 빼먹었다. 언젠가는 까랑처럼 중계하는 게 꿈이다.",
            "매화 부채 뒷면에 외상값을 쓴다. 친구가 손해 본 건 슬쩍 자기 몫에 적어 넣는다.",
            "장터에서 가장 빠르지만 착지가 서툴다. 친구들 신발을 묶고 자기 끈은 짧게 남겼다."
        };
        public static readonly string[] Intros = {
            "세 번 안에 끝낸다. 몇 번째 세 번인지는 묻지 마.",
            "준비, 시… 어? 벌써 쳤는데?",
            "한 켤레씩. 발 큰 순서로 가져가면 안 돼.",
            "뛰는 건 맡겨. 내리는 건 각자."
        };
        public static readonly string[] Blunders = {
            "두 번 이기려고 살려 둔 거야!", "한 박자 빨리 끝냈어!", "이거 외상으로 적어도 돼?", "배송지는 정확했는데."
        };
        public static readonly string[] Tricks = { "쾌속 떡메", "앙코르 한 박", "외상 회오리", "당일 배송" };
        public static readonly string[] Beasts = { "엽전통", "둥둥장군", "범장원" };
        public static readonly string[] Streets = { "장터 입구", "풍물마당", "꽃씨름판" };
        public static readonly string[] Rounds = { "예선", "준결승", "결승" };
        public static readonly string[] Taunts = {
            "내 동전 떨어지면 주워서 다시 넣어라!", "네 징이랑 내 북, 오늘 누가 먼저 울까?", "열 번째 우승 사진엔 꼭 꽃을 달고 싶구나!"
        };
        public static readonly string[] Signatures = { "엽전 뒤집기", "두드림", "꽃값 뜯기" };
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
        public static readonly string[] Rules = { "첫 손님", "과잉 진료", "인기 폭발", "막판 뒤집기", "첫인상", "쌍도장", "복주머니", "꼬인 끈", "한약 시음", "되갚기" };
        public static readonly string[] RuleInfo = {
            "처음 맞은 우리 편은 조건 없이 도장이 한 번 터져!",
            "약방에서 약을 쏟았다! 모두 회복량 두 배.",
            "5초마다 한 명에게 우리 편을 향한 기본 효과가 몰린다.",
            "범장원 체력이 절반까지 내려가면 모든 도장 피해가 두 배.",
            "범장원이 첫 동작에 힘을 쏟는다. 첫 효과만 세 배!",
            "첫 합동기 뒤 두 사람의 새 도장이 차례로 터져!",
            "합동기마다 짝꿍이 던져! 아무나 피해 8 또는 회복 8, 반반.",
            "신발 끈이 엉켰다! 상대 공격도 아군 오발도 40%.",
            "한 모금씩만! 아군 회복도 상대 회복도 20%.",
            "친구 오발과 상대 회복, 한 번씩 받은 만큼 돌려준다!"
        };
        public static readonly string[] Calls = { "자동", "앞으로", "왼쪽", "뒤로", "오른쪽", "공격", "회피", "파고들기", "내려찍기" };
        public static readonly string[] Story = {
            "복작시장 수선대에 맡긴 우리 운동화 네 켤레가 몽땅 터졌다.",
            "복권 앞면엔 ‘운동화 네 켤레 증정’. 뒷면엔 아주 작게 ‘장원전 우승 시’.",
            "장단이 이미 출전 징을 쳤다. 복권 하나에 서명한 네 친구는 체력도 함께 쓴다."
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
            if(hit.Cause==Technique.Pouch) return subject+"의 복주머니! "+target+" "+Change(hit);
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

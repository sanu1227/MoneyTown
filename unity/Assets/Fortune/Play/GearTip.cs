namespace Sillyeok
{
    // The first deal only. Use the resolved card code so a transformed
    // skill keeps its own pair of lines, even on a teammate's card.
    internal readonly struct GearTip
    {
        internal readonly string First,Second;
        GearTip(string first,string second) { First=first; Second=second; }

        internal static GearTip For(int code)
        {
            switch(code) {
                // 폭죽
                case 1: return new GearTip("첫 타 대상에 불씨 1개","이미 있다면 폭발 피해 3"); // 심지 망치
                case 2: return new GearTip("첫 타 대상과 다른 한 명","둘에게 불씨 1개씩"); // 로켓 우산
                case 3: return new GearTip("불씨를 터뜨려 한 명 더 점화","없으면 첫 타 대상부터 점화"); // 불꽃 도미노
                case 4: return new GearTip("발밑에서 폭발 피해 2","나와 상대가 반반"); // 폭죽 반품
                case 5: return new GearTip("두 명에게 불씨 1개씩","둘 중 한 명은 하나 더"); // 폭죽 돌리기
                // 소환
                case 15: return new GearTip("첫 타 대상을 다시 조준","내 다음 행동 뒤 피해 2"); // 팝콘 포탑
                case 16: return new GearTip("내가 받을 다음 피해 −2","한 번 막으면 사라져"); // 풍선 강아지
                case 17: return new GearTip("내 다음 행동 뒤 불씨 제거","없으면 아군 한 명 회복 2"); // 청소 드론
                case 18: return new GearTip("오리 두 마리 돌진","서로 다른 두 명에 피해 1씩"); // 오리 행진
                case 19: return new GearTip("내 마지막 소환물 복귀","처음이면 미니 포탑"); // 점장 호출
                // 경호
                case 29: return new GearTip("내게 방어막 2","내가 표적이면 친구에게"); // 안전 펜스
                case 30: return new GearTip("상대 공격 대신 맞기","내가 표적이면 방어막 2"); // 구조용 튜브
                case 31: return new GearTip("방어막 없는 아군 둘에 1씩","한 명뿐이면 2"); // 안전 점검
                case 32: return new GearTip("다음 피해 최대 2 보관","내 다음 행동 뒤에 받아"); // 사물함 숨기
                case 33: return new GearTip("친구에게 방어막 3","내 것도 있으면 1 더 전달"); // 로프 구조
                // 회복
                case 43: return new GearTip("첫 타 대상과 같은 편","한 명 뽑아 회복 2"); // 구급 물총
                case 44: return new GearTip("나는 방어막 1","아군 한 명은 회복 1"); // 얼음 주걱
                case 45: return new GearTip("친구 둘에게 회복 1씩","2인 팀이면 나와 친구에게"); // 단체 주문
                case 46: return new GearTip("구급 상자로 회복 3","아군 75% · 상대 25%"); // 응급 배달
                case 47: return new GearTip("한 명에게 회복 4","넘친 만큼 피해로 돌아와"); // 못 먹는 약
                // 반격
                case 57: return new GearTip("나를 마지막에 친 사람 −2","아직 없으면 내가 맞아"); // 고무 망치
                case 58: return new GearTip("첫 타 대상의 다음 공격","피해 1은 본인이 받아"); // 후진 기어
                case 59: return new GearTip("마지막 피해 최대 4 반사","기록 없으면 방어막 2"); // 블랙박스
                case 60: return new GearTip("다음 상대 공격에 나 +1표","내가 뽑히면 상대 피해 3"); // 경적 울리기
                case 61: return new GearTip("내 방어막 최대 3을 피해로","없으면 방어막 2 획득"); // 범퍼 갈기
                // 복제
                case 71: return new GearTip("같은 대상에게 한 번 더","첫 타의 절반, 소수점 올림"); // 카메라 봉
                case 72: return new GearTip("첫 타처럼 피해나 회복","다른 한 명에게 2만큼"); // 쌍둥이 거울
                case 73: return new GearTip("상대가 회복했다면 상대 +3","공격했다면 나 −3"); // 즉석 인화
                case 74: return new GearTip("친구가 내 첫 타를 재연","새 대상에 같은 효과 2"); // 유령 교대
                case 75: return new GearTip("직전처럼 피해나 회복","서로 다른 둘에게 1씩"); // 두 장 주세요
                // 감전
                case 85: return new GearTip("첫 타 대상에게 전하","있으면 다른 한 명에 피해 2"); // 전기 파리채
                case 86: return new GearTip("첫 타 대상과 나를 연결","맞으면 반대쪽도 피해 1"); // 전선 릴
                case 87: return new GearTip("최대 두 명 즉시 방전","전하가 없으면 한 명 충전"); // 누전 사고
                case 88: return new GearTip("두 명에게 차례로 번개","처음엔 피해 2, 다음엔 1"); // 번개 배송
                case 89: return new GearTip("아군 전하를 상대에게","없으면 아군 방어막 2"); // 접지 공사
                // 예약
                case 99: return new GearTip("첫 타 대상에 알람 예약","다음 기본 행동 뒤 피해 2"); // 알람 시계
                case 100: return new GearTip("첫 타 효과를 1 줄여","내 다음 행동 뒤 2로 돌려줘"); // 저금통
                case 101: return new GearTip("다음에 내가 맞기 직전","내 체력 3 먼저 회복"); // 선주문
                case 102: return new GearTip("아군 피해 최대 3 보관","그 아군의 다음 행동 뒤 청구"); // 배송 지연
                case 103: return new GearTip("예약 하나 즉시 처리","없으면 아군 회복 2 예약"); // 마감 방송
                // 환불
                case 113: return new GearTip("첫 타 대상에게 정반대로","피해면 회복 2, 회복엔 피해 2"); // 반품 도장
                case 114: return new GearTip("반대편 한 명에게 정반대로","피해면 회복 2, 회복엔 피해 2"); // 뒤집힌 국자
                case 115: return new GearTip("최근 맞은 친구 회복 최대 3","돌려주면 내가 피해 1"); // 교환 신청
                case 116: return new GearTip("직전 기본 행동의 체력 변화","최대 4까지 되돌려"); // 영수증 취소
                case 117: return new GearTip("회복이면 다시 뽑아 회복 2","피해면 그 대상에 방어막 2"); // 서비스입니다
                // 공연
                case 127: return new GearTip("피해면 합동기 +1칸","회복이면 친구 방어막 2"); // 별 탬버린
                case 128: return new GearTip("직전 합동기 짝 회복 2","짝이 없으면 친구 한 명"); // 메가폰
                case 129: return new GearTip("다음 합동기가 나올 때","파트너에게 방어막 2"); // 앞줄 초대
                case 130: return new GearTip("친구가 혼자 행동한 직후","그 친구가 한 명에게 피해 2"); // 마이크 넘기기
                case 131: return new GearTip("합동기 +1칸","나와 친구 한 명 회복 1씩"); // 야간 행진
                // 행운
                case 141: return new GearTip("1칸은 상대 −6, 2칸은 나 −2","나머지 3칸은 불발"); // 룰렛 권총
                case 142: return new GearTip("상대와 친구 중 반반","회복 1, 2, 4 중 하나"); // 행운의 집게
                case 143: return new GearTip("상대 −4 · 팀 +4 · 상대 +4","각각 1/3 확률"); // 스크래치 복권
                case 144: return new GearTip("동전 둘이 같으면 상대 −4","다르면 내 체력 −2"); // 앞면 뒷면
                case 145: return new GearTip("방어막 2 · 불씨 · 전하","셋 중 하나가 내게 붙어"); // 꽝도 경품
                // 우정
                case 155: return new GearTip("첫 타 대상과 다른 한 명","두 명에게 회복 1씩"); // 두 갈래 빨대
                case 156: return new GearTip("첫 타 대상과 친구를 연결","맞으면 반대쪽도 피해 2"); // 견인 밧줄
                case 157: return new GearTip("내 다음 회복을 양보해","친구 한 명이 대신 받아"); // 교대 사인
                case 158: return new GearTip("아군 피해 2 이상이면","동료가 최대 2 나눠 받아"); // 단체 보험
                case 159: return new GearTip("나와 친구 회복 1씩","친구에게 방어막 1도"); // 사탕 돌리기
                // 서리
                case 169: return new GearTip("첫 타 대상에게 서리","얼어 있으면 기본 피해 3"); // 냉동 국자
                case 170: return new GearTip("나와 아군 한 명에게 서리","우리 팀에 방어막 1씩"); // 얼음 나팔
                case 171: return new GearTip("두 명을 한꺼번에 얼려","다음에 받을 피해 +2"); // 급속 냉동
                case 172: return new GearTip("얼어 있는 둘까지 피해 2씩","없으면 상대에게 서리"); // 빙판 박치기
                case 173: return new GearTip("아군 서리 녹이고 회복 2씩","없으면 내가 회복 1"); // 해동 시간
                // 자석
                case 183: return new GearTip("첫 타 대상에게 자석","다음 첫 타를 끌어당겨"); // 자석 낚싯대
                case 184: return new GearTip("자석 달린 쪽에 피해 3","없으면 내게 자석"); // 쇳조각 새총
                case 185: return new GearTip("나와 상대 중 한 명에게","자석과 방어막 2"); // 고철 자판기
                case 186: return new GearTip("아군 한 명에게 자석","상대에게는 피해 2"); // 극성 바꾸기
                case 187: return new GearTip("나를 친 사람에게 자석","기록이 없으면 내게 붙어"); // 공중 견인
                // 풍선
                case 197: return new GearTip("첫 타 대상에 풍선 2개","3개면 다른 한 명에 피해 2"); // 풍선 펌프
                case 198: return new GearTip("풍선이 가장 많은 한 명","전부 터뜨려 개수 +1 피해"); // 압정 주머니
                case 199: return new GearTip("아군 전원 풍선 1개씩","상대에게는 2개"); // 바람 나눔
                case 200: return new GearTip("아군 한 명에게 풍선 3개","날아가 다른 한 명에 피해 2"); // 공중 산책
                case 201: return new GearTip("내 풍선을 전부 상대에게","없어도 상대는 1개 받아"); // 매듭 풀기
                // 주방
                case 211: return new GearTip("첫 타 대상에게 소금","다음에 받을 피해 +2"); // 소금 그라인더
                case 212: return new GearTip("첫 타 대상에게 설탕","다음에 받을 회복 +3"); // 설탕 집게
                case 213: return new GearTip("한 명에게 설탕과 회복 2","설탕이 더해지면 총 5"); // 설탕 폭탄
                case 214: return new GearTip("한 명은 소금과 피해 1","다른 한 명은 설탕과 회복 1"); // 시식 코너
                case 215: return new GearTip("소금 묻은 셋까지 피해 1씩","없으면 상대에게 소금"); // 불맛 볶음
                // Weapon and skill pairings
                case 224: return new GearTip("첫 타 대상에 불씨 2개","다른 한 명에게 불씨 1개"); // 화약 창고
                case 225: return new GearTip("발밑에서 폭발 피해 4","상대 2/3 · 나 1/3"); // 불발탄 복권
                case 226: return new GearTip("내 다음 행동 뒤 출동","포탑 발사 후 드론이 청소"); // 교대 출근
                case 227: return new GearTip("내 다음 행동 뒤에 발사","첫 타 대상에 피해 2와 불씨"); // 불꽃 팝콘
                case 228: return new GearTip("아군 둘에게 방어막 2씩","먼저 깨진 쪽은 한 번 더"); // 인간 방파제
                case 229: return new GearTip("아군 한 명에 방어막 3","깨지면 공격자에 피해 3"); // 튀어 오르는 펜스
                case 230: return new GearTip("한 명에게 회복 2씩 세 번","넘치면 나머진 반대편에"); // 시식 무제한
                case 231: return new GearTip("아군 회복 2, 다음에 또 2","넘치면 두 번째는 상대에게"); // 왕진 로봇
                case 232: return new GearTip("최근 두 공격에 2씩 반격","빈 기록마다 내 방어막 1"); // 역주행
                case 233: return new GearTip("친구 대신 맞고 두 배 반격","반격 피해는 최대 6"); // 대신 맞고 두 배
                case 234: return new GearTip("첫 타 대상에 1씩 두 번","그사이 다른 한 명에게도 1"); // 네 컷 사진
                case 235: return new GearTip("친구의 직전 효과를 반대로 3","다른 한 명엔 원래대로 2"); // 뒤집힌 필름
                case 236: return new GearTip("서로 다른 둘에게 전하","하나가 터지면 둘 다 방전"); // 정전 복구
                case 237: return new GearTip("친구와 나 중 한쪽이 맞으면","다른 쪽엔 전하, 공격자 −2"); // 인간 전선
                case 238: return new GearTip("첫 타 대상에 피해 3 예약","회복 3은 한 번 더 늦게 도착"); // 심야 배송
                case 239: return new GearTip("내 직전 행동과 이번 첫 타","원래 대상에 각각 2씩 예약"); // 어제의 나
                case 240: return new GearTip("양쪽 손실 최대 3씩 환불","손실 없던 쪽은 수수료 1"); // 무조건 환불
                case 241: return new GearTip("다음 피해 최대 3 미루기","나중에 피해·회복 반반"); // 할부 취소
                case 242: return new GearTip("합동기 +2칸","다음 합동기 짝이 2만큼 복제"); // 객석 점거
                case 243: return new GearTip("합동기 +1칸","다음 합동기 둘에게 전하"); // 전기 기타 솔로
                case 244: return new GearTip("상대 −5 · 팀 +5 · 양쪽 −3","각각 1/3 확률"); // 돌아가는 잭팟
                case 245: return new GearTip("앞면 회복 4 · 뒷면 피해 4","넘치면 다른 한 명도 회복 4"); // 약이야 독이야
                case 246: return new GearTip("나부터 세 번 회복 1씩","마지막 사람은 방어막 1도"); // 비상 연락망
                case 247: return new GearTip("합동기 둘이 회복 1씩","한 명이 첫 타 피해 1 부담"); // 둘이서 한 표
                case 248: return new GearTip("상대를 얼리고 기본 피해 3","아군 한 명에게도 서리"); // 빙하 충돌
                case 249: return new GearTip("상대에게 서리와 자석","다음 첫 타를 끌어당겨"); // 냉장고 자석
                case 250: return new GearTip("상대에게 자석","나와 친구는 방어막 2씩"); // 고철 폭풍
                case 251: return new GearTip("자석 달린 쪽에 풍선 3개","없으면 나와 상대 반반"); // 놀이공원 크레인
                case 252: return new GearTip("나와 상대에게 풍선 3개씩","날아가 다른 쪽에 피해 2씩"); // 대기권 돌파
                case 253: return new GearTip("아군 한 명에게 풍선 2개","회복 2에 설탕 보너스 +3"); // 솜사탕 구름
                case 254: return new GearTip("한 명에게 소금과 피해 1","이어서 설탕과 회복 1"); // 설탕 소금 반반
                case 255: return new GearTip("한 명에게 소금과 서리","이어서 기본 피해 2"); // 소금 아이스크림
                default: return default;
            }
        }
    }
}

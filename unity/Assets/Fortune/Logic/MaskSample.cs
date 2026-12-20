namespace Sillyeok
{
    public sealed partial class TurnSample
    {
        // Each row follows the ordinary, backwards, oversized, promotion,
        // jammed order. Older reels retain their exact rules and casts.
        static readonly Stop[] Costumes={
            // 솜대장
            new Stop(1718378,8,6,1), new Stop(1715987,17,2,2), new Stop(1718993,23,2,0),
            new Stop(12469208,3,1,1), new Stop(21737027,4,1,1),
            // 삼구 슬롯
            new Stop(1721005,25,1,2), new Stop(1714871,11,5,2), new Stop(1676354,3,1,2),
            new Stop(9008842,4,1,0), new Stop(4698614,0,1,3),
            // 태엽 공룡
            new Stop(1714324,4,2,3), new Stop(1720453,13,5,2), new Stop(1721962,22,2,3),
            new Stop(25535172,0,1,2), new Stop(5900679,1,1,2),
            // 목마 기수 0호
            new Stop(1712127,27,2,3), new Stop(1710212,2,2,3), new Stop(1670594,0,1,2),
            new Stop(8565778,1,1,0), new Stop(20975400,2,1,1),
            // 자력왕 핀볼
            new Stop(1719013,13,10,0), new Stop(1718255,5,5,2), new Stop(1716668,8,3,3),
            new Stop(4362115,2,1,0), new Stop(9420222,3,1,2),
            // 구조대장 꽥
            new Stop(1717755,15,1,2), new Stop(1718925,15,2,0), new Stop(1673456,2,1,2),
            new Stop(24865422,3,1,2), new Stop(24101969,4,1,1),
            // 심해 전기뱀장어
            new Stop(1720172,2,3,0), new Stop(1718289,9,3,2), new Stop(1720372,22,2,1),
            new Stop(7244266,4,1,0), new Stop(11797385,0,1,1),
            // 선장 통조림
            new Stop(1716591,21,2,3), new Stop(1719046,16,2,2), new Stop(1716793,13,4,1),
            new Stop(18603210,0,1,2), new Stop(41962236,1,1,3),
            // 냉동 고래
            new Stop(1718898,18,2,2), new Stop(1716316,16,2,0), new Stop(1714493,23,2,1),
            new Stop(29614845,1,1,1), new Stop(3115899,2,1,1),
            // 제트 상어
            new Stop(1716810,0,4,2), new Stop(1718109,9,6,0), new Stop(1676137,1,1,1),
            new Stop(8443245,2,1,1), new Stop(1827765,3,1,0),
            // 팝콘 부장
            new Stop(1711991,11,4,1), new Stop(1720758,18,2,3), new Stop(1710604,4,2,0),
            new Stop(16335807,3,1,0), new Stop(13591318,4,1,0),
            // 열쇠 꾸러미
            new Stop(1718723,23,2,1), new Stop(1712008,28,4,0), new Stop(1710004,4,2,3),
            new Stop(10605755,4,1,1), new Stop(2800969,0,1,3),
            // 무인 계산대
            new Stop(1711165,25,4,2), new Stop(1711797,27,2,2), new Stop(1711036,16,2,2),
            new Stop(12259860,0,1,3), new Stop(17850973,1,1,2),
            // 심야 배송왕
            new Stop(1714417,7,2,2), new Stop(1710907,7,1,2), new Stop(1672631,0,1,0),
            new Stop(4536573,1,1,1), new Stop(8577391,2,1,3),
            // 요리사 랍스터
            new Stop(1714490,20,4,3), new Stop(1711831,1,2,0), new Stop(1721380,10,2,2),
            new Stop(23748926,2,1,1), new Stop(37168425,3,1,1),
            // 교대 거울상
            new Stop(1717499,29,5,0), new Stop(1719408,18,3,3), new Stop(1711455,15,1,2),
            new Stop(9770853,3,1,0), new Stop(4177439,4,1,1),
            // 문지기 13호
            new Stop(1713529,19,3,0), new Stop(1720269,9,4,2), new Stop(1710152,2,1,3),
            new Stop(13429315,4,1,3), new Stop(10183505,0,1,0),
            // 대역 감독
            new Stop(1710107,17,3,2), new Stop(1710118,28,2,0), new Stop(1711532,2,4,0),
            new Stop(39250775,0,1,0), new Stop(7810208,1,1,2),
            // 열두 시의 뻐꾸기
            new Stop(1718898,18,3,0), new Stop(1716720,0,3,0), new Stop(1715085,15,2,3),
            new Stop(14667624,1,1,0), new Stop(1720081,1,2,0),
            // 급속 냉각 로봇
            new Stop(1718215,25,2,1), new Stop(1712407,7,4,1), new Stop(1713149,29,3,1),
            new Stop(4441727,2,1,1), new Stop(4606188,3,1,2),
            // 짝짝이 단장
            new Stop(1719530,20,2,0), new Stop(1710899,29,1,3), new Stop(1712888,8,3,3),
            new Stop(7544688,3,1,2), new Stop(17644612,4,1,2),
            // 불꽃선장
            new Stop(1719818,8,5,2), new Stop(1712892,12,5,1), new Stop(1721306,26,2,2),
            new Stop(6478584,4,1,2), new Stop(17011154,0,1,1),
            // 자동 중계기
            new Stop(1711383,3,4,2), new Stop(1671622,3,1,0), new Stop(1720732,22,2,3),
            new Stop(43811874,0,1,2), new Stop(7866771,1,1,2),
            // 앵콜 여왕
            new Stop(1714529,29,2,1), new Stop(1715794,4,2,1), new Stop(1712192,2,3,3),
            new Stop(21443469,1,1,0), new Stop(17955168,2,1,2),
            // 고무 용
            new Stop(1721415,15,2,1), new Stop(1713654,24,1,3), new Stop(1716455,5,3,2),
            new Stop(6325292,2,1,1), new Stop(5743689,3,1,0),
            // 0번 막차
            new Stop(1714073,23,3,3), new Stop(1711847,17,2,2), new Stop(1711010,20,2,1),
            new Stop(3718215,3,1,3), new Stop(17040013,4,1,0),
            // 월급날 막배
            new Stop(1720446,6,4,0), new Stop(1717412,2,4,0), new Stop(1711336,16,3,2),
            new Stop(10682391,4,1,0), new Stop(11580664,0,1,1),
            // 순환열차 404
            new Stop(1721701,1,5,0), new Stop(1710097,7,2,2), new Stop(1711581,21,3,0),
            new Stop(7897618,0,1,0), new Stop(7206469,1,1,0),
            // 구름 끝 곤돌라
            new Stop(1712105,5,2,1), new Stop(1721777,17,2,2), new Stop(1713751,1,1,3),
            new Stop(1884459,1,1,3), new Stop(4714739,2,1,2),
            // 퇴근 전용기
            new Stop(1710628,28,4,3), new Stop(1720485,15,2,3), new Stop(1720450,10,2,2),
            new Stop(4885476,2,1,1), new Stop(2197104,3,1,0),
        };
        public static int MaskStart => MenuStart+Orders.Length;
        public bool Mask => Index>=MaskStart && Index<RibbonStart;
    }
}

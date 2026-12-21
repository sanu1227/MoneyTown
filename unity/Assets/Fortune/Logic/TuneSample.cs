namespace Sillyeok
{
    public sealed partial class TurnSample
    {
        // One instance of each cap and department, then service, stock,
        // reversed terminals, overload and the three warranty draws. No rolls
        // or impacts are set by this list. Metadata below is for the poster.
        static readonly Stop[] RepairScenes={
            new Stop(5802178,28,2,3,true), // 방화 두건 · 불꽃 용접 · 2 → -6 → -6, 합동기 0
            new Stop(5802526,16,1,1,true), // 방화 두건 · 불꽃 용접 · -2 → -4 → -4, 합동기 0
            new Stop(5806294,19,1,3,true), // 방화 두건 · 불꽃 용접 · 2 → -4 → -4, 합동기 0
            new Stop(5801578,28,1,0,true), // 방화 두건 · 불꽃 용접 · 4 → -6 → -6, 합동기 0
            new Stop(5804142,27,2,2,true), // 프로펠러 모자 · 천장 선풍기 · 2 → 2 → 2, 합동기 0
            new Stop(5806545,15,1,3,true), // 프로펠러 모자 · 천장 선풍기 · 2 → 2 → 2, 합동기 0
            new Stop(5802528,18,1,2,true), // 프로펠러 모자 · 천장 선풍기 · -2 → -4 → -4, 합동기 0
            new Stop(5802539,29,1,0,true), // 프로펠러 모자 · 천장 선풍기 · -2 → -2 → -2, 합동기 0
            new Stop(5800571,26,1,2,true), // 턱끈 헬멧 · 안전 제일 · 2 → 3 → 3, 합동기 0
            new Stop(5800418,23,2,2,true), // 턱끈 헬멧 · 안전 제일 · 2 → 5 → 5, 합동기 0
            new Stop(5801046,21,1,2,true), // 턱끈 헬멧 · 안전 제일 · -2 → 3 → 2, 합동기 0
            new Stop(5802484,19,1,2,true), // 턱끈 헬멧 · 안전 제일 · 4 → 5 → 5, 합동기 0
            new Stop(5800107,27,1,0,true), // 위생모 · 살균 모드 · -2 → 4 → 4, 합동기 0
            new Stop(5806592,17,1,1,true), // 위생모 · 살균 모드 · -4 → 8 → 8, 합동기 0
            new Stop(5809457,17,1,2,true), // 위생모 · 살균 모드 · -2 → 4 → 4, 합동기 0
            new Stop(5804564,29,1,2,true), // 위생모 · 살균 모드 · -2 → 4 → 4, 합동기 0
            new Stop(5802513,18,1,3,true), // 후사경 헬멧 · 후진 주의 · 2 → -3 → -3, 합동기 0
            new Stop(5802821,26,1,0,true), // 후사경 헬멧 · 후진 주의 · 2 → -3 → -3, 합동기 0
            new Stop(5802921,21,1,2,true), // 후사경 헬멧 · 후진 주의 · 2 → -3 → -3, 합동기 0
            new Stop(5802422,17,1,0,true), // 후사경 헬멧 · 후진 주의 · -4 → 7 → 7, 합동기 0
            new Stop(5807485,25,2,2,true), // 필름 모자 · 즉석 인화 · 2 → 4 → 4, 합동기 0
            new Stop(5806089,24,2,0,true), // 필름 모자 · 즉석 인화 · 2 → 4 → 4, 합동기 0
            new Stop(5801287,22,2,3,true), // 필름 모자 · 즉석 인화 · -2 → -8 → -8, 합동기 0
            new Stop(5802858,18,2,2,true), // 필름 모자 · 즉석 인화 · -2 → -4 → -4, 합동기 0
            new Stop(5805507,27,1,3,true), // 피뢰침 모자 · 벼락 충전 · 2 → -4 → -4, 합동기 5
            new Stop(5802506,26,1,0,true), // 피뢰침 모자 · 벼락 충전 · -2 → -2 → -2, 합동기 5
            new Stop(5802933,18,1,2,true), // 피뢰침 모자 · 벼락 충전 · -2 → -2 → -1, 합동기 5
            new Stop(5805252,27,1,1,true), // 피뢰침 모자 · 벼락 충전 · 4 → -4 → -4, 합동기 5
            new Stop(5807381,26,2,2,true), // 회중시계 핀 · 시간제 요금 · 2 → -4 → -4, 합동기 0
            new Stop(5800999,19,1,1,true), // 회중시계 핀 · 시간제 요금 · 2 → -3 → -3, 합동기 0
            new Stop(5803822,22,2,3,true), // 회중시계 핀 · 시간제 요금 · 2 → -4 → -4, 합동기 0
            new Stop(5805714,24,1,2,true), // 회중시계 핀 · 시간제 요금 · 2 → -5 → -5, 합동기 0
            new Stop(5806240,25,1,2,true), // 교환원 캡 · 교환 완료 · 2 → 2 → 2, 합동기 0
            new Stop(5804481,21,1,1,true), // 교환원 캡 · 교환 완료 · -2 → 2 → 2, 합동기 0
            new Stop(5802604,19,1,3,true), // 교환원 캡 · 교환 완료 · -2 → 2 → 2, 합동기 0
            new Stop(5805476,26,1,0,true), // 교환원 캡 · 교환 완료 · -4 → 6 → 6, 합동기 0
            new Stop(5801109,24,1,2,true), // 공연용 헤드폰 · 앵콜 요청 · 4 → -5 → -5, 합동기 0
            new Stop(5800332,27,1,1,true), // 공연용 헤드폰 · 앵콜 요청 · 2 → -3 → -3, 합동기 0
            new Stop(5806309,19,1,1,true), // 공연용 헤드폰 · 앵콜 요청 · 2 → -5 → -5, 합동기 0
            new Stop(5806602,27,1,3,true), // 공연용 헤드폰 · 앵콜 요청 · -2 → -3 → -3, 합동기 0
            new Stop(5806476,21,1,0,true), // 동전 챙모자 · 동전 투입 · 2 → -1 → -1, 합동기 2
            new Stop(5806322,17,1,2,true), // 동전 챙모자 · 동전 투입 · -2 → -1 → -1, 합동기 2
            new Stop(5806163,23,1,2,true), // 동전 챙모자 · 동전 투입 · -2 → -1 → -1, 합동기 4
            new Stop(5801173,28,2,1,true), // 동전 챙모자 · 동전 투입 · -4 → -1 → -1, 합동기 4
            new Stop(5806095,15,2,2,true), // 커플 머리띠 · 커플 할인 · -2 → 2 → 2, 합동기 2
            new Stop(5802571,16,2,0,true), // 커플 머리띠 · 커플 할인 · 2 → 4 → 4, 합동기 2
            new Stop(5802744,24,1,2,true), // 커플 머리띠 · 커플 할인 · -2 → 2 → 2, 합동기 2
            new Stop(5806368,18,1,1,true), // 커플 머리띠 · 커플 할인 · 2 → 2 → 2, 합동기 2
            new Stop(5802693,18,1,1,true), // 귀마개 · 급속 냉각 · 2 → -5 → -5, 합동기 0
            new Stop(5802585,15,1,0,true), // 귀마개 · 급속 냉각 · -2 → -3 → -3, 합동기 0
            new Stop(5802568,28,1,2,true), // 귀마개 · 급속 냉각 · -2 → -3 → -3, 합동기 0
            new Stop(5806127,17,2,3,true), // 귀마개 · 급속 냉각 · 4 → -5 → -5, 합동기 0
            new Stop(5806335,15,1,1,true), // 나사 모자 · 나사 하나 남음 · 2 → 1 → 1, 합동기 2
            new Stop(5801094,24,1,3,true), // 나사 모자 · 나사 하나 남음 · 2 → 1 → 1, 합동기 2
            new Stop(5806001,26,1,3,true), // 나사 모자 · 나사 하나 남음 · -2 → -1 → 0, 합동기 2
            new Stop(5809594,19,1,0,true), // 나사 모자 · 나사 하나 남음 · -2 → -1 → -1, 합동기 4
            new Stop(5802366,21,1,3,true), // 비행사 고글 · 저공 비행 · 2 → -8 → -8, 합동기 0
            new Stop(5800998,18,1,3,true), // 비행사 고글 · 저공 비행 · 2 → -4 → -4, 합동기 0
            new Stop(5809282,22,2,3,true), // 비행사 고글 · 저공 비행 · -2 → -4 → -4, 합동기 0
            new Stop(5806433,23,1,1,true), // 비행사 고글 · 저공 비행 · -4 → -8 → -8, 합동기 0
            new Stop(5806577,17,1,3,true), // 조리장 모자 · 야식 배달 · 2 → 4 → 4, 합동기 0
            new Stop(5805681,21,2,0,true), // 조리장 모자 · 야식 배달 · 2 → 8 → 8, 합동기 0
            new Stop(5803584,24,2,3,true), // 조리장 모자 · 야식 배달 · -2 → 4 → 4, 합동기 0
            new Stop(5802763,28,1,1,true), // 조리장 모자 · 야식 배달 · -2 → 4 → 4, 합동기 0
            new Stop(5800986,21,1,3,true), // 동전 챙모자 · 고압 세척 · 2 → -5 → -5, 합동기 0
            new Stop(5804982,27,1,2,true), // 필름 모자 · 긴급 처치 · -2 → 5 → 5, 합동기 0
            new Stop(5801256,21,1,0,true), // 나사 모자 · 순회공연 · 2 → 2 → 2, 합동기 2
            new Stop(5800224,24,2,3,true), // 필름 모자 · 착불 수리 · -4 → -4 → -4, 합동기 1
            new Stop(5801485,25,1,1,true), // 비행사 고글 · 고압 세척 · -2 → -7 → -7, 합동기 0
            new Stop(5804497,22,1,1,true), // 커플 머리띠 · 긴급 처치 · 2 → 7 → 10, 합동기 0
            new Stop(5803565,20,1,1,true), // 필름 모자 · 순회공연 · -2 → -4 → -4, 합동기 2
            new Stop(5800433,23,2,2,true), // 교환원 캡 · 착불 수리 · -2 → -4 → -4, 합동기 1
            new Stop(5800139,29,2,1,true), // 후사경 헬멧 · 캔 자판기 · 2 → 2 → 2, 합동기 0
            new Stop(5800069,19,2,3,true), // 귀마개 · 영수증 복사기 · -2 → -2 → -2, 합동기 0
            new Stop(5800324,19,2,1,true), // 필름 모자 · 반품함 · 2 → 2 → 2, 합동기 0
            new Stop(5800127,17,1,0,true), // 후사경 헬멧 · 고장 난 선풍기 · -2 → -2 → -2, 합동기 0
            new Stop(5800065,15,1,1,true), // 커플 머리띠 · 전자레인지 · 4 → 4 → 4, 합동기 0
            new Stop(5800022,17,1,2,true), // 나사 모자 · 역접속 · 4 → -6 → -6, 합동기 0
            new Stop(5805324,24,2,2,true), // 필름 모자 · 역접속 · -4 → 6 → 6, 합동기 0
            new Stop(5800611,21,1,1,true), // 공연용 헤드폰 · 역접속 · 4 → -6 → -6, 합동기 0
            new Stop(5801614,19,2,3,true), // 동전 챙모자 · 캔 무한 리필 · 2 → 12 → 12, 합동기 0
            new Stop(5800886,26,2,1,true), // 피뢰침 모자 · 복사 백 장 · -2 → -12 → -12, 합동기 0
            new Stop(5800288,28,2,0,true), // 동전 챙모자 · 전액 환불 · 2 → -12 → -12, 합동기 0
            new Stop(5800739,29,1,2,true), // 나사 모자 · 강풍 주의보 · -2 → -8 → -8, 합동기 0
            new Stop(5800866,21,1,0,true), // 공연용 헤드폰 · 은박지 투입 · 4 → -12 → -12, 합동기 5
            new Stop(13787893,16,1,2,true), // 커플 머리띠 · 무상 교체 · 2 → 12 → 12, 합동기 5
            new Stop(842816478,19,1,3,true), // 귀마개 · 보스 반품 · 2 → -99 → -56, 합동기 5
            new Stop(1953968225,17,1,3,true), // 위생모 · 전원 반품 · 4 → -99 → -80, 합동기 0
        };
        static readonly ushort[] RepairIds={0,193,66,259,132,5,198,71,8,201,74,267,140,269,206,79,16,209,82,275,148,21,214,87,24,217,90,283,156,29,222,95,32,225,98,291,292,37,230,103,40,233,106,299,172,45,238,111,48,241,114,307,180,53,246,119,56,249,122,315,188,61,254,127,40,213,118,279,184,45,214,99,19,112,150,211,301,311,278,294,42,88,170,247,294,173,176,269};
        static readonly byte[] RepairMates={2,3,1,2,0,2,0,1,1,3,0,3,3,0,0,3,0,3,3,3,0,3,1,0,1,1,3,0,0,0,0,3,0,0,0,1,1,0,2,2,2,3,1,3,3,1,0,0,2,1,0,2,0,1,2,2,2,0,0,2,0,2,2,3,0,1,1,1,3,2,2,0,3,2,0,1,0,0,3,0,1,2,3,0,1,0,1,2};
        static readonly sbyte[] RepairTargets={-1,1,1,1,3,3,0,-1,-1,0,-1,-1,-1,1,2,0,-1,3,-1,-1,-1,2,1,-1,0,3,-1,-1,3,3,1,-1,-1,-1,2,-1,1,3,2,2,0,1,3,2,0,-1,3,-1,-1,0,-1,-1,-1,1,2,1,-1,1,0,0,-1,1,0,3,0,0,0,2,0,-1,2,3,-1,2,-1,2,0,-1,2,0,3,-1,1,3,-1,-1,3,0};
        static readonly sbyte[] RepairInputs={2,-2,2,4,2,2,-2,-2,2,2,-2,4,-2,-4,-2,-2,2,2,2,-4,2,2,-2,-2,2,-2,-2,4,2,2,2,2,2,-2,-2,-4,4,2,2,-2,2,-2,-2,-4,-2,2,-2,2,2,-2,-2,4,2,2,-2,-2,2,2,-2,-4,2,2,-2,-2,2,-2,2,-4,-2,2,-2,-2,2,-2,2,-2,4,4,-4,4,2,-2,2,-2,4,2,2,4};
        public static int TuneStart => KickStart+ShoeScenes.Length;
        public bool Tune => Index>=TuneStart;
        public static int TuneId(int item) => item<Showcase?RepairIds[item]:WorkshopScenes[item-Showcase].Id;
        public static int TuneMate(int item) => item<Showcase?RepairMates[item]:WorkshopScenes[item-Showcase].Mate;
        public static int TuneInput(int item) => item<Showcase?RepairInputs[item]:WorkshopScenes[item-Showcase].Input;
        public static int TuneTarget(int item) => item<Showcase?RepairTargets[item]:WorkshopScenes[item-Showcase].Target;
        public static int TuneFace(int item) => item<64?NightTune.Hat:item<72?NightTune.Crew:
            item<77?NightTune.Stock:item<80?NightTune.Cross:item<85?NightTune.Machine:item<Showcase?item-80:
            item<Showcase+64?NightTune.Stock:item<Showcase+128?NightTune.Crew:item<Showcase+192?NightTune.Machine:NightTune.Cross;
        public static int TuneForce(int item)
        {
            var s=TuneStop(item);
            NightTune.Apply(TuneId(item),TuneFace(item),s.Employee,TuneMate(item),s.Turn,
                TuneTarget(item),TuneInput(item),out _,out int raw,out _);
            return raw;
        }
    }
}

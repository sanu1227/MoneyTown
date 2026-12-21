using System;

namespace Sillyeok
{
    // A real, reproducible rehearsal. The catalogue stores only a route
    // seed, venue, turn number and featured employee. No ticket or damage override is available.
    public sealed partial class TurnSample
    {
        readonly struct Stop
        {
            public readonly uint Seed;
            public readonly int Zone,Turn,Employee;
            public readonly bool LastBoss;
            public Stop(uint seed,int zone,int turn,int employee=-1,bool last=false) { LastBoss=last; Seed=seed; Zone=zone; Turn=turn; Employee=employee; }
        }
        static readonly Stop[] Scenes={
            // Four lucky, four unlucky and four odd.
            new Stop(300102,24,6), new Stop(312760,22,10),
            new Stop(320001,18,7), new Stop(330072,16,12),
            new Stop(340071,13,3), new Stop(350006,2,6),
            new Stop(360009,10,3), new Stop(3103036,0,9),
            new Stop(1010436,11,14), new Stop(390002,21,4),
            new Stop(1084740,2,11), new Stop(410029,18,9),
            // Two performances per venue, favourable then adverse.
            new Stop(141406,0,7), new Stop(188416,0,4),
            new Stop(4373873,1,1), new Stop(142973,1,8),
            new Stop(567630,2,2), new Stop(97530,2,3),
            new Stop(52087,3,5), new Stop(193117,3,6),
            new Stop(570764,4,6), new Stop(147674,4,4),
            new Stop(520001,5,2), new Stop(530000,5,8),
            new Stop(540000,6,5), new Stop(550000,6,3),
            new Stop(560000,7,3), new Stop(570000,7,1),
            new Stop(580000,8,13), new Stop(590001,8,2),
            new Stop(600000,9,8), new Stop(610000,9,7),
            new Stop(620000,10,11), new Stop(630000,10,7),
            new Stop(640002,11,12), new Stop(650000,11,4),
            new Stop(660000,12,3), new Stop(670000,12,10),
            new Stop(680001,13,1), new Stop(690000,13,3),
            new Stop(700000,14,8), new Stop(710003,14,3),
            new Stop(720000,15,4), new Stop(730000,15,2),
            new Stop(740000,16,1), new Stop(750003,16,8),
            new Stop(760000,17,4), new Stop(770000,17,4),
            new Stop(780000,18,4), new Stop(790000,18,5),
            new Stop(800000,19,4), new Stop(810001,19,4),
            new Stop(820000,20,10), new Stop(830000,20,2),
            new Stop(840000,21,5), new Stop(850000,21,1),
            new Stop(860000,22,6), new Stop(870000,22,5),
            new Stop(880000,23,5), new Stop(890000,23,9),
            new Stop(900000,24,7), new Stop(910003,24,2),
            new Stop(920000,25,2), new Stop(930001,25,10),
            new Stop(940000,26,10), new Stop(950001,26,5),
            new Stop(960001,27,11), new Stop(970001,27,1),
            new Stop(980000,28,4), new Stop(990001,28,6),
            new Stop(1000002,29,4), new Stop(1010000,29,1),
            // Black tickets, A through L, including both immediate finishes.
            new Stop(1021124,28,7), new Stop(1031199,5,14),
            new Stop(202962,12,8), new Stop(1050336,19,7),
            new Stop(1060334,26,4), new Stop(203001,3,10),
            new Stop(1080054,10,14), new Stop(1090229,17,7),
            new Stop(1101523,24,4), new Stop(1113349,1,6),
            new Stop(1141786,8,11), new Stop(1147402,15,6),
            new Stop(2834741,2,8), new Stop(2496540,3,7), new Stop(2382783,0,7), new Stop(4049244,4,10)
        };
        // The second wheel is conditional on an ordinary ticket. These
        // entries point to the turn that actually carries the boarding hit.
        static readonly Stop[] Attractions={
            new Stop(724109,0,6), new Stop(724104,1,5), new Stop(724112,2,3), new Stop(724192,3,6),
            new Stop(724101,5,9), new Stop(724115,6,6), new Stop(724226,7,2), new Stop(724134,8,1),
            new Stop(724100,10,2), new Stop(724158,11,10), new Stop(724129,12,5), new Stop(724119,13,13),
            new Stop(724098,15,5), new Stop(724204,16,7), new Stop(724163,17,5), new Stop(724114,18,6),
            new Stop(724098,20,4), new Stop(724112,21,4), new Stop(724191,22,2), new Stop(724102,23,6),
            new Stop(724100,25,14), new Stop(724092,26,8), new Stop(724154,27,1), new Stop(724123,28,7)
        };
        static readonly Stop[] Showcases={
            new Stop(825991,27,1,0), new Stop(826084,24,4,1), new Stop(825874,22,2,2), new Stop(826584,29,1,3),
            new Stop(825607,25,4,1), new Stop(825638,20,2,2), new Stop(825687,20,1,3), new Stop(825692,24,5,0),
            new Stop(826152,25,4,2), new Stop(825750,28,5,3), new Stop(825891,23,3,0), new Stop(825614,27,4,1),
            new Stop(825667,23,3,3), new Stop(825601,22,3,0), new Stop(825708,23,1,1), new Stop(825806,24,3,2),
            new Stop(827112,25,2,1), new Stop(825929,29,6,2), new Stop(826038,22,1,3), new Stop(826089,28,11,0),
            new Stop(826551,26,5,2), new Stop(825672,20,4,3), new Stop(826319,21,6,0), new Stop(825830,22,3,1),
            new Stop(825680,20,5,3), new Stop(825920,28,5,0), new Stop(825937,28,4,1), new Stop(825636,24,8,2),
            new Stop(825829,29,7,0), new Stop(827784,29,9,1), new Stop(826055,24,8,2), new Stop(825627,25,6,3),
            new Stop(825829,22,2,2), new Stop(825675,24,2,3), new Stop(825626,22,4,0), new Stop(825641,24,1,1),
            new Stop(825919,20,2,3), new Stop(825604,25,5,0), new Stop(826265,24,4,1), new Stop(825714,27,2,2),
            new Stop(826271,25,7,0), new Stop(826519,22,10,1), new Stop(825693,27,8,2), new Stop(825746,27,9,3),
            new Stop(827025,25,4,1), new Stop(826050,24,5,2), new Stop(825870,25,6,3), new Stop(825880,28,6,0),
            new Stop(825796,24,3,3), new Stop(825988,20,7,0), new Stop(825735,28,3,1), new Stop(825632,22,2,2),
            new Stop(826851,22,2,0), new Stop(826259,29,7,1), new Stop(825629,24,7,2), new Stop(826220,22,3,3),
            new Stop(826332,28,13,1), new Stop(825950,27,9,2), new Stop(825691,24,8,3), new Stop(827122,25,9,0),
            new Stop(825847,22,8,2), new Stop(825931,27,1,3), new Stop(825623,21,1,0), new Stop(825714,20,1,1)
        };
        // Two independent, unmodified examples of each broadcast.
        static readonly Stop[] Broadcasts={
            new Stop(208692888,28,2,0,true), new Stop(36710249,3,4,0),
            new Stop(6162833,1,1,3), new Stop(101581914,29,2,0,true),
            new Stop(10625349,2,5,2), new Stop(98844325,27,1,3,true),
            new Stop(178749169,28,10,2,true), new Stop(186028757,29,1,0,true),
            new Stop(126546214,29,3,3,true), new Stop(73226493,29,3,0,true),
            new Stop(120500724,25,1,1,true), new Stop(287030696,27,6,1,true)
        };
        static readonly Stop[] Parcels={
            new Stop(241005,7,1,3), new Stop(241185,8,1,0), new Stop(241130,7,2,1), new Stop(243190,8,1,0), new Stop(241040,8,1,2),
            new Stop(241186,11,1,3), new Stop(241166,13,1,1), new Stop(241051,13,2,3), new Stop(241301,12,2,0), new Stop(241036,13,2,2),
            new Stop(241092,15,1,0), new Stop(241582,17,1,2), new Stop(241037,15,1,2), new Stop(242537,17,2,0), new Stop(241022,17,1,0),
            new Stop(241263,24,1,0), new Stop(241323,22,2,3), new Stop(241108,20,1,1), new Stop(241458,23,1,3), new Stop(242698,24,1,2),
            new Stop(241069,27,1,1), new Stop(241029,27,1,0), new Stop(241319,25,2,3), new Stop(241064,28,1,0), new Stop(241304,29,1,3),
        };
        // Natural counterexamples in street order, three per venue.
        static readonly Stop[] Trucks={
            new Stop(251001,0,6,3), new Stop(251002,0,8,0), new Stop(251004,0,9,1),
            new Stop(254003,1,2,1), new Stop(254005,1,5,1), new Stop(254006,1,12,2),
            new Stop(257007,2,2,3), new Stop(257006,2,5,1), new Stop(257007,2,9,3),
            new Stop(260002,3,2,0), new Stop(260003,3,6,3), new Stop(260003,3,11,2),
            new Stop(263006,4,2,3), new Stop(263003,4,6,2), new Stop(263009,4,8,1),
            new Stop(266015,5,2,0), new Stop(266026,5,6,3), new Stop(266016,5,8,0),
            new Stop(269002,6,2,0), new Stop(269003,6,7,0), new Stop(269003,6,13,1),
            new Stop(272001,7,2,0), new Stop(272002,7,4,1), new Stop(272001,7,13,3),
            new Stop(275005,8,2,1), new Stop(275003,8,5,3), new Stop(275003,8,12,2),
            new Stop(278014,9,2,2), new Stop(278014,9,5,2), new Stop(278003,9,8,0),
            new Stop(281003,10,2,0), new Stop(281002,10,5,1), new Stop(281002,10,11,1),
            new Stop(284011,11,2,1), new Stop(284030,11,4,3), new Stop(284009,11,7,1),
            new Stop(287002,12,2,0), new Stop(287001,12,4,1), new Stop(287002,12,8,3),
            new Stop(290001,13,2,0), new Stop(290002,13,5,2), new Stop(290001,13,7,1),
            new Stop(293004,14,2,2), new Stop(293004,14,4,1), new Stop(293002,14,9,1),
            new Stop(296001,15,2,0), new Stop(296009,15,4,3), new Stop(296006,15,7,0),
            new Stop(299002,16,2,2), new Stop(299002,16,4,0), new Stop(299005,16,9,1),
            new Stop(302004,17,2,0), new Stop(302001,17,5,2), new Stop(302004,17,10,0),
            new Stop(305001,18,2,0), new Stop(305002,18,11,3), new Stop(305004,18,14,0),
            new Stop(308002,19,2,0), new Stop(308002,19,5,1), new Stop(308001,19,9,3),
            new Stop(311002,20,2,1), new Stop(311002,20,5,2), new Stop(311002,20,10,0),
            new Stop(314004,21,2,2), new Stop(314002,21,4,3), new Stop(314005,21,9,3),
            new Stop(317005,22,2,3), new Stop(317001,22,5,0), new Stop(317008,22,8,1),
            new Stop(320001,23,2,0), new Stop(320005,23,4,0), new Stop(320005,23,9,1),
            new Stop(323011,24,2,3), new Stop(323003,24,4,2), new Stop(323015,24,14,3),
            new Stop(326002,25,2,2), new Stop(326004,25,6,2), new Stop(326007,25,9,0),
            new Stop(329003,26,2,2), new Stop(329002,26,4,1), new Stop(329005,26,9,0),
            new Stop(332007,27,2,0), new Stop(332004,27,7,3), new Stop(332011,27,7,2),
            new Stop(335002,28,2,3), new Stop(335006,28,5,0), new Stop(335006,28,8,2),
            new Stop(338001,29,4,3), new Stop(338004,29,4,1), new Stop(338004,29,8,3),
        };
        // Two natural rolls for each 197 insert. In particular, a doctor
        // can heal the wrong team and a report can incriminate its author.
        static readonly Stop[] Agreements={
            new Stop(254339768,29,3,3,true), new Stop(27568919,0,11,0),
            new Stop(102037317,1,2,2), new Stop(1335049054,28,7,0,true),
            new Stop(1050873573,25,4,0,true), new Stop(471672157,2,1,0),
            new Stop(379642787,27,2,0,true), new Stop(333586344,3,9,2),
            new Stop(551530357,27,10,3,true), new Stop(1459823240,26,1,3,true),
            new Stop(285958146,25,1,2,true), new Stop(863266265,29,3,0,true)
        };
        // These crews roll the same armband effects in real street practice.
        static readonly Stop[] Armbands={
            new Stop(503968,0,6,0), new Stop(504317,13,6,1),
            new Stop(603618,11,11,0), new Stop(603412,9,5,2),
            new Stop(703733,7,3,0), new Stop(705973,27,3,1),
            new Stop(803711,4,8,0), new Stop(804240,17,4,3),
            new Stop(903732,2,4,0), new Stop(903560,28,8,0),
            new Stop(905084,16,9,3), new Stop(903923,19,5,1)
        };
        static readonly Stop[] Habits={
            new Stop(1017347,28,6,0), // 추가 근무 그대로 0 -7 -> -7
            new Stop(1017393,24,6,1), // 진심 어린 사과 반전 0 -3 -> -3
            new Stop(1014324,25,2,2), // 실전 교육 폭주 0 -21 -> -21
            new Stop(1021092,23,9,3), // 치료비 송금 그대로 1 7 -> 7
            new Stop(1022411,22,8,1), // 뒤끝 작렬 반전 1 6 -> 6
            new Stop(1017429,20,8,1), // 우정 봉합 폭주 1 8 -> 8
            new Stop(1017554,25,4,1), // 범인 정정 그대로 2 -5 -> -5
            new Stop(1021135,26,4,3), // 책임 전가 반전 2 -4 -> -4
            new Stop(1022034,25,8,0), // 두 번 꽈당 폭주 2 -28 -> -28
            new Stop(1016195,26,9,1), // 셀프 산재 그대로 3 7 -> 7
            new Stop(1015766,27,3,3), // 너도 한 번 반전 3 7 -> 7
            new Stop(1014627,28,3,2), // 옆집 위로금 폭주 3 30 -> 5
            new Stop(1014224,25,5,0), // 단골 환자 그대로 0 4 -> 4
            new Stop(1020130,21,5,2), // 진료비 청구 반전 0 3 -> 3
            new Stop(1016275,26,4,1), // 이직 성공 폭주 0 15 -> 15
            new Stop(1015347,28,5,3), // 약병 투척 그대로 1 -7 -> -7
            new Stop(1016324,25,10,2), // 평생 보증 반전 0 -3 -> -3
            new Stop(1018217,28,6,0), // 붕대 압박 폭주 1 -6 -> -6
            new Stop(1014976,27,5,2), // 병문안 길치 그대로 2 5 -> 5
            new Stop(1022691,22,2,2), // 진통제 직구 반전 3 6 -> 6
            new Stop(1021593,24,12,0), // 간식 독점 폭주 1 12 -> 15
            new Stop(1019859,20,8,1), // 체할 때까지 그대로 3 -5 -> -5
            new Stop(1021828,29,1,2), // 떡 하나 더 반전 0 -7 -> -7
            new Stop(1021108,29,1,1), // 빈 도시락 폭주 2 -12 -> -6
        };
        static readonly Stop[] VisitorScenes={
            new Stop(904526,0,1,3), // 한 입만
            new Stop(908832,0,1,2), // 내 거 내놔
            new Stop(911613,2,1,1), // 소금 반 통
            new Stop(1306038,3,1,3), // 통째로 꿀꺽
            new Stop(906650,0,1,1), // 둥둥 낮잠
            new Stop(923155,2,1,1), // 튜브 뒤집기
            new Stop(926687,4,1,1), // 인명 구조
            new Stop(1265139,4,1,3), // 온천 개장
            new Stop(906679,2,1,1), // 무료 리필
            new Stop(906099,3,1,2), // 안 터진 옥수수
            new Stop(920502,2,1,0), // 끝없는 통
            new Stop(1426705,0,1,2), // 전자레인지 폭발
            new Stop(912950,3,1,0), // 따라 해 봐
            new Stop(922141,4,1,2), // 필름 반전
            new Stop(958365,4,1,1), // 눈 감았어
            new Stop(1118136,1,1,0), // 단체 사진
            new Stop(905350,4,1,0), // 음계 연습
            new Stop(906020,0,1,2), // 삑사리
            new Stop(945061,3,1,3), // 주고받기
            new Stop(1302665,2,1,3), // 고막 주의
            new Stop(910712,0,1,1), // 문 닫힙니다
            new Stop(909477,1,1,2), // 무임승차
            new Stop(916126,2,1,2), // 홀짝 검표
            new Stop(1079772,0,1,1), // 종점입니다
        };
        static readonly Stop[] TapeScenes={
            // 발사반
            new Stop(839695,4,4,0), new Stop(841242,1,6,1),
            new Stop(831826,5,3,1), new Stop(841612,1,4,1),
            new Stop(837511,0,4,2), new Stop(845057,6,4,2), new Stop(836702,1,6,2),
            new Stop(836008,7,3,0), new Stop(832549,8,3,3), new Stop(831500,9,3,2),
            // 구호반
            new Stop(836156,5,1,0), new Stop(837483,2,5,3),
            new Stop(836803,2,5,1), new Stop(835755,4,3,1),
            new Stop(833695,4,3,3), new Stop(845750,9,4,1), new Stop(833464,3,4,3),
            new Stop(844431,0,3,2), new Stop(842238,7,3,3), new Stop(833115,4,2,3),
            // 공연반
            new Stop(830836,5,1,0), new Stop(845555,4,2,0),
            new Stop(832041,0,4,1), new Stop(844097,6,3,1),
            new Stop(831265,4,3,2), new Stop(840336,5,4,2), new Stop(834300,9,9,3),
            new Stop(840578,7,5,2), new Stop(841539,8,4,3), new Stop(836440,9,5,3),
            // 배달반
            new Stop(834087,6,6,0), new Stop(839664,3,1,0),
            new Stop(835240,9,9,1), new Stop(844004,3,9,3),
            new Stop(841235,4,3,2), new Stop(839535,4,1,2), new Stop(836369,8,4,0),
            new Stop(835529,8,4,3), new Stop(838982,1,5,3), new Stop(835427,6,4,2),
        };
        public static int BandLevel(int scene) => Math.Min(NightBand.Inferno,1+scene/2);
        public static int MixStart => Count+Attractions.Length;
        public static int SignalStart => MixStart+Showcases.Length;
        public static int CarryStart => SignalStart+Broadcasts.Length;
        public static int RoadStart => CarryStart+Parcels.Length;
        public static int ClauseStart => RoadStart+Trucks.Length;
        public static int BandStart => ClauseStart+Agreements.Length;
        public static int TapeStart => BandStart+Armbands.Length;
        public static int VisitorStart => TapeStart+TapeScenes.Length;
        public static int HabitStart => VisitorStart+VisitorScenes.Length;
        public static int Total => TuneStart+RepairScenes.Length;
        public bool Stunt => Index>=Count && Index<MixStart;
        public bool Mix => Index>=MixStart && Index<SignalStart;
        public bool Signal => Index>=SignalStart && Index<CarryStart;
        public bool Parcel => Index>=CarryStart && Index<RoadStart;
        public bool Road => Index>=RoadStart && Index<ClauseStart;
        public bool Clause => Index>=ClauseStart && Index<BandStart;
        public bool Band => Index>=BandStart && Index<TapeStart;
        public bool Tape => Index>=TapeStart && Index<VisitorStart;
        public bool Visitor => Index>=VisitorStart && Index<HabitStart;
        public bool Habit => Index>=HabitStart && Index<MenuStart;
        public Impact HabitHit {
            get {
                if(!Habit) return null;
                var hits=State.Hits;
                for(int i=hits.Count-1;i>=0;i--)
                    if(hits[i].Source==NightHabit.Start+Index-HabitStart+1 && hits[i].From==Employee) return hits[i];
                return null;
            }
        }
        public Impact TapeHit {
            get {
                if(!Tape) return null;
                var hits=State.Hits;
                for(int i=hits.Count-1;i>=0;i--)
                    if(hits[i].Tape>0 && hits[i].From==Employee) return hits[i];
                return null;
            }
        }
        public static bool Boss(int index) => Scene(index).LastBoss;
        public int Employee => Performer(Index);
        public static int Performer(int index) => Scene(index).Employee;
        static Stop Scene(int index) => index>=TuneStart?RepairScenes[index-TuneStart]:index>=KickStart?ShoeScenes[index-KickStart]:index>=CupStart?CupScenes[index-CupStart]:index>=DodgeStart?CourtScenes[index-DodgeStart]:index>=CharmStart?CharmScenes[index-CharmStart]:index>=DrinkStart?RefillScenes[index-DrinkStart]:index>=RescueStart?ResponderScenes[index-RescueStart]:index>=BonusStart?Coupons[index-BonusStart]:index>=TandemStart?DoubleBills[index-TandemStart]:index>=TransferStart?LastTrams[index-TransferStart]:
            index>=RibbonStart?ParcelsWithRibbon[index-RibbonStart]:index>=MaskStart?Costumes[index-MaskStart]:index>=MenuStart?Orders[index-MenuStart]:index>=HabitStart?Habits[index-HabitStart]:index>=VisitorStart?VisitorScenes[index-VisitorStart]:index>=TapeStart?TapeScenes[index-TapeStart]:
            index>=BandStart?Armbands[index-BandStart]:index>=ClauseStart?Agreements[index-ClauseStart]:index>=RoadStart?Trucks[index-RoadStart]:index>=CarryStart?Parcels[index-CarryStart]:index>=SignalStart?Broadcasts[index-SignalStart]:index>=MixStart?Showcases[index-MixStart]:index>=Count?Attractions[index-Count]:Scenes[index];
        public static int GoldStart => Count-GoldTicket.Count;
        public static int BlackStart => GoldStart-BlackTicket.Count;
        public static int Count => Scenes.Length;
        public readonly PracticeRound Round;
        public readonly int Index,Team,Enemy,Charge;
        public Frame State => Round.State;
        public static int Venue(int index) => Scene(index).Zone;
        public static bool Matches(int index,int ticket)
        {
            if((uint)index>=Total) return false;
            if(index>=TransferStart) return ticket>0 && ticket<TurnTable.Tickets && TurnTable.Kind(ticket)==Surprise.Normal;
            if(index>=RibbonStart) return ticket>0 && ticket<TurnTable.Tickets && NightRibbon.Allowed(TurnTable.Kind(ticket));
            if(index>=MaskStart) return ticket==MaskTicket.First+index-MaskStart;
            if(index>=HabitStart) return ticket>0 && ticket<TurnTable.Tickets && TurnTable.Kind(ticket)==Surprise.Normal;
            if(index>=VisitorStart) return ticket==VisitorTicket.First+index-VisitorStart;
            if(index>=BandStart) return ticket>0 && ticket<200 && TurnTable.Kind(ticket)==Surprise.Normal;
            if(index>=ClauseStart) return ticket==ClauseTicket.First+(index-ClauseStart)/2;
            if(index>=CarryStart) return ticket>0 && TurnTable.Kind(ticket)==Surprise.Normal;
            if(index>=SignalStart) return ticket==SignalTicket.First+(index-SignalStart)/2;
            if(index>=Count) return ticket>0 && ticket<TurnTable.Tickets && TurnTable.Kind(ticket)==Surprise.Normal;
            if(index<TurnTable.Rare) return ticket==index+1;
            if(index>=GoldStart) return ticket==GoldTicket.First+index-GoldStart;
            if(index>=BlackStart) return ticket==BlackTicket.First+index-BlackStart;
            return TurnTable.Kind(ticket)==Surprise.Ride && TurnTable.GoodRide(ticket)==(index%2==0);
        }

        public TurnSample(int index,int seat)
        {
            if((uint)index>=Total) throw new ArgumentOutOfRangeException(nameof(index));
            var sample=Scene(index);
            Index=index;
            // Earlier episodes use their original rules to preserve their casts.
            Round=Tune?PracticeRound.TuneTrial(sample.Seed,seat,sample.Zone):
                Charm?PracticeRound.CharmTrial(sample.Seed,seat,Pendant(index-CharmStart)):
                Rescue?PracticeRound.StreetTrial(sample.Seed,seat,sample.Zone,turns:true,fullRules:true,kicks:false):
                (Dodge || Drink || Kick)?PracticeRound.RegularStreet(sample.Seed,seat,sample.Zone):
                Bonus?PracticeRound.BossTrial(sample.Seed,seat,new NightRoutes(sample.Seed^0x1a67e6d3u).Next(),1,true):
                Tandem?PracticeRound.StreetTrial(sample.Seed,seat,sample.Zone,1,true,bonuses:false):
                (Transfer || Ribbon)?PracticeRound.BossTrial(sample.Seed,seat,new NightRoutes(sample.Seed^0x1a67e6d3u).Next(),1,true,transfers:Transfer,tandems:false):
                Mask?PracticeRound.StreetTrial(sample.Seed,seat,sample.Zone,1,true,transfers:false):
                Menu && sample.LastBoss?
                PracticeRound.BossTrial(sample.Seed,seat,new NightRoutes(sample.Seed^0x1a67e6d3u).Next(),1,true,masks:false):
                sample.LastBoss?
                PracticeRound.BossTrial(sample.Seed,seat,new NightRoutes(sample.Seed^0x1a67e6d3u).Next(),1,true,carry:Parcel || Road || Clause,traffic:Road || Clause,tape:false):
                PracticeRound.StreetTrial(sample.Seed,seat,sample.Zone,1,true,Band?BandLevel(index-BandStart):0,
                    carry:Parcel || Road || Clause || Band || Tape || Visitor || Habit || Menu,traffic:Road || Clause || Band || Tape || Visitor || Habit || Menu,
                    tape:Tape || Visitor || Habit || Menu,visitors:Visitor || Habit || Menu,habits:Habit || Menu,recipes:Menu,masks:false);
            var s=State;
            int guard=12000;
            while(!s.Picking || s.Turn.Id!=sample.Turn) {
                if(s.Phase==Phase.Result || s.Turn.Id>sample.Turn || --guard<=0)
                    throw new InvalidOperationException("Lost practice turn "+index);
                if(s.Picking) Round.Stamp(s.Turn.Id,5+s.Turn.Id%4);
                Round.Tick();
            }
            // The warm-up set up the scene off camera. Preserve its stats
            // but don't offer the viewer a strip from an invisible turn.
            s.Night.RoadReel=Road;
            s.Night.BandReel=Band;
            s.Night.HabitReel=Habit;
            s.Turn.FunnyCount=0;
            s.Turn.Cuts=Array.Empty<Outtake>();
            Team=s.Team; Enemy=s.Enemy; Charge=s.Charge;
        }

        // Stop on the final pose, before drawing the next ticket or presenting
        // the next reward. The ordinary training settlement guard still applies.
        public bool Ended {
            get {
                var s=State;
                if(s.Phase==Phase.Replay) return s.Age>=Math.Min(21,s.Night.Replay-1);
                return s.Phase==Phase.Result || s.Turn.Id!=Scene(Index).Turn ||
                    s.Turn.Step==TurnStep.Landing && s.Now-s.Turn.At>=TurnTable.Landing-1;
            }
        }
    }
}

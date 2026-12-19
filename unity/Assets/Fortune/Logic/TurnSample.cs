using System;

namespace Sillyeok
{
    // A real, reproducible street rehearsal. The catalogue stores only a route
    // seed, venue and turn number. No ticket or damage override is available.
    public sealed class TurnSample
    {
        readonly struct Stop
        {
            public readonly uint Seed;
            public readonly int Zone,Turn;
            public Stop(uint seed,int zone,int turn) { Seed=seed; Zone=zone; Turn=turn; }
        }
        static readonly Stop[] Scenes={
            // Four lucky, four unlucky and four odd.
            new Stop(300136,24,10), new Stop(317429,22,6),
            new Stop(320001,18,1), new Stop(330006,16,13),
            new Stop(340195,13,1), new Stop(6114810,2,16),
            new Stop(360009,10,2), new Stop(3103036,0,9),
            new Stop(382448,11,10), new Stop(390005,21,4),
            new Stop(1084740,2,11), new Stop(410018,18,3),
            // Two performances per venue, favourable then adverse.
            new Stop(141406,0,7), new Stop(188416,0,4),
            new Stop(4373873,1,1), new Stop(142973,1,8),
            new Stop(567630,2,2), new Stop(97530,2,3),
            new Stop(52087,3,5), new Stop(193117,3,6),
            new Stop(570764,4,6), new Stop(147674,4,4),
            new Stop(431301,5,9), new Stop(5508381,5,1),
            new Stop(540002,6,11), new Stop(550000,6,3),
            new Stop(560000,7,1), new Stop(570000,7,13),
            new Stop(2410422,8,7), new Stop(590001,8,8),
            new Stop(600000,9,6), new Stop(4527439,9,7),
            new Stop(620000,10,12), new Stop(630000,10,7),
            new Stop(101013,11,6), new Stop(650000,11,7),
            new Stop(660000,12,10), new Stop(3591940,12,8),
            new Stop(680000,13,13), new Stop(690000,13,8),
            new Stop(700002,14,3), new Stop(710001,14,9),
            new Stop(720000,15,3), new Stop(730000,15,3),
            new Stop(101010,16,1), new Stop(750003,16,8),
            new Stop(760001,17,2), new Stop(770000,17,2),
            new Stop(780001,18,5), new Stop(790000,18,6),
            new Stop(800000,19,2), new Stop(810002,19,1),
            new Stop(820000,20,4), new Stop(877896,20,3),
            new Stop(840000,21,1), new Stop(850000,21,4),
            new Stop(860000,22,6), new Stop(870000,22,7),
            new Stop(880006,23,8), new Stop(890000,23,6),
            new Stop(900002,24,5), new Stop(910003,24,2),
            new Stop(920000,25,1), new Stop(930000,25,3),
            new Stop(940000,26,6), new Stop(950001,26,5),
            new Stop(960002,27,3), new Stop(970000,27,3),
            new Stop(980000,28,5), new Stop(990002,28,4),
            new Stop(1000002,29,4), new Stop(1010000,29,1),
            // Black tickets, A through L, including both immediate finishes.
            new Stop(1020581,28,7), new Stop(1031225,5,9),
            new Stop(202962,12,8), new Stop(1050116,19,4),
            new Stop(1060277,26,4), new Stop(203001,3,10),
            new Stop(1080054,10,10), new Stop(1090128,17,6),
            new Stop(1100655,24,3), new Stop(202712,1,5),
            new Stop(1147688,8,6), new Stop(1138080,15,9),
            new Stop(2834741,2,8), new Stop(2496540,3,7), new Stop(2382783,0,7), new Stop(8758389,4,7)
        };
        public static int GoldStart => Count-GoldTicket.Count;
        public static int BlackStart => GoldStart-BlackTicket.Count;
        public static int Count => Scenes.Length;
        public readonly PracticeRound Round;
        public readonly int Index,Team,Enemy,Charge;
        public Frame State => Round.State;
        public static int Venue(int index) => Scenes[index].Zone;
        public static bool Matches(int index,int ticket)
        {
            if((uint)index>=Count) return false;
            if(index<TurnTable.Rare) return ticket==index+1;
            if(index>=GoldStart) return ticket==GoldTicket.First+index-GoldStart;
            if(index>=BlackStart) return ticket==BlackTicket.First+index-BlackStart;
            return TurnTable.Kind(ticket)==Surprise.Ride && TurnTable.GoodRide(ticket)==(index%2==0);
        }

        public TurnSample(int index,int seat)
        {
            if((uint)index>=Count) throw new ArgumentOutOfRangeException(nameof(index));
            var sample=Scenes[index];
            Index=index;
            Round=PracticeRound.StreetTrial(sample.Seed,seat,sample.Zone,1,true);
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
                return s.Phase==Phase.Result || s.Turn.Id!=Scenes[Index].Turn ||
                    s.Turn.Step==TurnStep.Landing && s.Now-s.Turn.At>=TurnTable.Landing-1;
            }
        }
    }
}

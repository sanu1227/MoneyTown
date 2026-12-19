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
            new Stop(101011,24,3), new Stop(203105,22,2),
            new Stop(1109812,18,8), new Stop(2375948,16,9),
            new Stop(1666097,13,4), new Stop(6114810,2,16),
            new Stop(9841136,10,10), new Stop(3103036,0,9),
            new Stop(2744193,11,8), new Stop(4922323,21,6),
            new Stop(1084740,2,11), new Stop(3413302,18,15),
            // Two performances per venue, favourable then adverse.
            new Stop(141406,0,7), new Stop(188416,0,4),
            new Stop(4373873,1,1), new Stop(142973,1,8),
            new Stop(567630,2,2), new Stop(97530,2,3),
            new Stop(52087,3,5), new Stop(193117,3,6),
            new Stop(570764,4,6), new Stop(147674,4,4),
            new Stop(431301,5,9), new Stop(5508381,5,1),
            new Stop(1043998,6,5), new Stop(667918,6,2),
            new Stop(8238095,7,9), new Stop(5887595,7,11),
            new Stop(2410422,8,7), new Stop(9649962,8,1),
            new Stop(4386409,9,9), new Stop(4527439,9,7),
            new Stop(2037476,10,4), new Stop(4858076,10,8),
            new Stop(101013,11,6), new Stop(101010,11,4),
            new Stop(2416690,12,11), new Stop(3591940,12,8),
            new Stop(349817,13,7), new Stop(537857,13,9),
            new Stop(10035444,14,11), new Stop(4018164,14,10),
            new Stop(23881,15,9), new Stop(1152121,15,10),
            new Stop(101010,16,1), new Stop(307508,16,8),
            new Stop(2330505,17,14), new Stop(1531335,17,1),
            new Stop(4776592,18,10), new Stop(4917622,18,6),
            new Stop(1393439,19,10), new Stop(688289,19,12),
            new Stop(1159956,20,15), new Stop(877896,20,3),
            new Stop(4358203,21,6), new Stop(2853883,21,14),
            new Stop(4782860,22,2), new Stop(4923890,22,5),
            new Stop(4220307,23,13), new Stop(101010,23,7),
            new Stop(179014,24,7), new Stop(101010,24,7),
            new Stop(101011,25,1), new Stop(3424271,25,7),
            new Stop(101011,26,1), new Stop(3143778,26,13),
            new Stop(418765,27,5), new Stop(653815,27,17),
            new Stop(101011,28,1), new Stop(44252,28,12),
            new Stop(2020239,29,12), new Stop(1456119,29,8),
            // Black tickets, A through L, including both immediate finishes.
            new Stop(202923,28,9), new Stop(203065,5,8),
            new Stop(202962,12,8), new Stop(202723,19,1),
            new Stop(203078,26,5), new Stop(203001,3,10),
            new Stop(202748,10,8), new Stop(202676,17,9),
            new Stop(204237,24,6), new Stop(202712,1,5),
            new Stop(209413,8,9), new Stop(216176,15,6)
        };
        public static int BlackStart => Count-BlackTicket.Count;
        public static int Count => Scenes.Length;
        public readonly PracticeRound Round;
        public readonly int Index,Team,Enemy,Charge;
        public Frame State => Round.State;
        public static int Venue(int index) => Scenes[index].Zone;
        public static bool Matches(int index,int ticket)
        {
            if((uint)index>=Count) return false;
            if(index<TurnTable.Rare) return ticket==index+1;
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

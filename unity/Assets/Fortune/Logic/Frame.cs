using System;
using System.Collections.Generic;

namespace Sillyeok
{
    public enum Phase { Draw, Fight, Replay, Result }

    // All gameplay time is expressed in 50 ms ticks on one authoritative clock.
    [Serializable]
    public sealed class Fighter
    {
        public int Hero, X, Y, StartX, StartY, MoveAt = -100, Verb, LastSeal;
        public int Seals, Dealt, Friendly, Saved, EnemyHeal, Triggers, Inputs;
        public int Cheer, CheerAt;
        public bool Has(int index) { return (Seals & (1 << index)) != 0; }
    }

    [Serializable]
    public sealed class Impact
    {
        // -1 is the current opponent. Cause -1 = base roll, 0..5 = seal, 6 = overtime.
        public int From, To, Delta, Cause, At, Root, Order, Verb, Focus;
        public bool Double;
        public bool Blunder { get { return From >= 0 && (To < 0 ? Delta > 0 : Delta < 0); } }
    }

    [Serializable]
    public sealed class Frame
    {
        public const int Rate = 20, IntroTicks = 108, ReplayTicks = 68, Limit = 100*Rate;
        public const int CheerTicks=28;
        public Phase Phase;
        public int Now, Since, Stage, Rule, Team, MaxTeam, Enemy, MaxEnemy, Favorite = -1;
        public int BasicCount, Roll, PhaseTicks, Streak, Best, TargetAt, Actor, Cause, Verb, SlowAt = -999;
        public bool Frenzy, Spotlight, Won, Healing, Double;
        public Fighter[] Players;
        public List<Impact> Hits = new List<Impact>(16);
        public int Age { get { return Now - Since; } }
        public Impact Latest { get { return Hits.Count == 0 ? null : Hits[Hits.Count-1]; } }
        public int Count { get { return Players.Length; } }

        public string Award(out int seat)
        {
            seat = 0;
            for (int i = 1; i < Count; i++) if (Players[i].EnemyHeal > Players[seat].EnemyHeal) seat = i;
            if (Players[seat].EnemyHeal > 0) return "상대 전담 주치의  ·  회복 " + Players[seat].EnemyHeal;
            for (int i = 1; i < Count; i++) if (Players[i].Friendly > Players[seat].Friendly) seat = i;
            if (Players[seat].Friendly > 0) return "우정 파괴자  ·  아군 피해 " + Players[seat].Friendly;
            for (int i = 1; i < Count; i++) if (Players[i].Dealt > Players[seat].Dealt) seat = i;
            return "장터의 해결사  ·  상대 피해 " + Players[seat].Dealt;
        }
    }
}

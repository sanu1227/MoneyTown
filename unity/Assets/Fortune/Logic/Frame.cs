using System;
using System.Collections.Generic;

namespace Sillyeok
{
    public enum Phase { Draw, Fight, Replay, Result }
    public enum SealCue { None, Guest, Twin }

    // All gameplay time is expressed in 50 ms ticks on one authoritative clock.
    [Serializable]
    public sealed class Fighter
    {
        public int Hero, X, Y, StartX, StartY, MoveAt = -100, Verb, LastSeal;
        public int Seals, Dealt, Friendly, Saved, EnemyHeal, Triggers, Inputs;
        public bool HealedTiger, DoubleBlunder;
        public int Cheer, CheerAt;
        public bool Has(int index) { return (Seals & (1 << index)) != 0; }
        public bool ValidSeals(int stage)
        {
            if((uint)stage>2 || (uint)Seals>=64 || (uint)LastSeal>=6 || !Has(LastSeal)) return false;
            int count=0;
            for(int mask=Seals;mask!=0;mask&=mask-1) count++;
            return count==stage+1;
        }
        public int Stat(int column) => column==0?Dealt:column==1?EnemyHeal:column==2?Friendly:column==3?Saved:Triggers;
    }

    [Serializable]
    public sealed class Impact
    {
        // -1 is the current opponent, or no partner. Cause values live in Technique.
        public int From, To, Delta, Cause, At, Root, Order, Verb, Focus;
        public int Partner=-1, PartnerVerb, ChargeBefore;
        // Zero is an ordinary hit. Expedition events use NightCatalog index + 1.
        public int Source, Blocked, Overflow, Original, Raw, Aid, Combo, Tape;
        // Actual card activated by a primary hit, index + 1. The impact itself
        // can still be a normal attack. Zero also covers older relays.
        public int Drawn;
        public bool Double;
        public SealCue Cue;
        public bool Blunder { get { return From >= 0 && (To < 0 ? Delta > 0 : Delta < 0); } }
    }

    [Serializable]
    public sealed class Frame
    {
        public const int Rate = 20, IntroTicks = 108, ReplayTicks = 68, Limit = 100*Rate;
        public const int MoveTicks=7, CheerTicks=28;
        public Phase Phase;
        public int Now, Since, Stage, Rule, Team, MaxTeam, Enemy, MaxEnemy, Favorite = -1;
        public int BasicCount, Roll, PhaseTicks, Streak, Best, TargetAt, Actor, Cause, Verb, SlowAt = -999;
        public int Partner=-1, PartnerVerb, Charge;
        public int Capacity => Count+1;
        public bool Frenzy, Spotlight, Won, Healing, Double;
        public bool AllowPayback;
        public int Repaid;
        public SealCue Cue;
        public Fighter[] Players;
        public TurnState[] Turns=Array.Empty<TurnState>();
        public TurnState Turn => Turns?.Length==1?Turns[0]:null;
        public bool Picking => Phase==Phase.Fight && Turn?.Picking==true;
        public bool Between => Phase==Phase.Fight && Turn?.Paused==true;
        public NightState[] Expeditions=Array.Empty<NightState>();
        public NightState Night => Expeditions?.Length==1?Expeditions[0]:null;
        public int RoundKey => Night==null?Stage:Night.Key;
        public int DrawTicks => Night==null?IntroTicks:Night.Intro;
        public List<RoundStart> Starts;
        public BingoStamp[] Bingo;
        public List<Impact> Hits = new List<Impact>(16);
        public List<Moment> Moments = new List<Moment>(3);
        // At results only. A chain shared with a round highlight is not sent twice.
        public Moment[] Incidents;
        public RoundReceipt[] Receipts;
        public int Prize,Star;
        public int Age { get { return Now - Since; } }
        public Impact Latest { get { return Hits.Count == 0 ? null : Hits[Hits.Count-1]; } }
        public int Count { get { return Players.Length; } }

        // Pick a category with a real contribution, then choose fairly among tied leaders.
        internal void PresentAward(DrawBag draw)
        {
            Prize=-1;
            int available=0;
            for(int k=0;k<Roster.Awards.Length;k++) {
                int record=0,tied=0,seat=0;
                for(int i=0;i<Count;i++) {
                    int score=Players[i].Stat(k);
                    if(score==0 || score<record) continue;
                    if(score>record) { record=score; tied=0; }
                    if(draw.Pick(++tied)==0) seat=i;
                }
                if(record>0 && draw.Pick(++available)==0) { Prize=k; Star=seat; }
            }
            if(Prize<0) Star=draw.Pick(Count);
        }

        public string Award(out int seat)
        {
            seat=Star;
            if(Prize<0) return "운도 실력상  ·  전원 무기록";
            return Roster.Awards[Prize]+"  ·  "+Roster.Stats[Prize]+" "+Players[seat].Stat(Prize);
        }
    }
}

using System;

namespace Sillyeok
{
    // Four columns match Player.Stat. Keep only the strongest landed hit
    // in each and its count. No nicknames, seed, position or future draw.
    [Serializable]
    public struct NightHighlight
    {
        public const int Columns=4, Damage=0, EnemyHeal=1, Friendly=2, Recovery=3;
        public int Count,Key,Turn,At,To,Unit,Spill,Delta,Order,Source,Combo,Tape,Partner,Ride,Ticket;
        public bool Before,Kept;
        public bool Seen => Count>0;
        public int Value => Math.Abs(Delta);
        public static int Column(Impact h) => h.To<0?(h.Delta<0?Damage:EnemyHeal):
            h.Delta<0?Friendly:Recovery;
        public static bool Helps(int column) => column==Damage || column==Recovery;

        internal void Remember(Frame s,Impact h,bool before=false)
        {
            Count++;
            // The first of two equal numbers wins, even when a later
            // hit came from a more spectacular piece of equipment.
            int amount=before?h.Aid:h.Delta;
            if(Count>1 && Math.Abs(amount)<=Value) return;
            var n=s.Night;
            Key=n.Key;
            var t=s.Turn;
            Turn=t.Number;
            Kept=t.Kind==Surprise.Normal && GoldTicket.Applies(t);
            Ticket=Kept?t.Gilded:t.Kind==Surprise.Normal?0:t.Stub;
            At=h.At;
            To=h.To;
            Delta=amount;
            Before=before;
            Order=h.Order;
            Source=before?0:h.Source;
            Combo=before?0:h.Combo;
            Tape=before || h.Tape==0?0:1+NightTape.Id(h.Tape);
            Partner=before || h.Order>0?0:h.Partner+1;
            Ride=!before && n.Mounted(h)?n.StuntId+1:0;
            Unit=Spill=0;
            if(h.To<0 && !n.Boss) {
                var line=n.Pack.Trail[n.Pack.Trail.Count-1];
                Unit=line.To+1;
                Spill=NightCatalog.Bits(line.Spill);
            }
        }

        internal bool TicketValid(TurnState t)
        {
            if(Kept && (!GoldTicket.Is(Ticket) || Turn<2 || t.Totals[0]==0)) return false;
            if(Ticket==0) return t.Totals[0]>0;
            if((uint)Ticket<=TurnTable.LastRide) return t.Totals[(int)TurnTable.Kind(Ticket)]>0;
            return t.SawSpecial(Ticket);
        }

        public int Stage(NightState n)
        {
            int stage=4*n.Zones[Key/4]+Key%4;
            return Unit>0?NightState.StreetArt(stage,Unit-1):stage;
        }
    }

    public sealed partial class Match
    {
        NightHighlight[] leaders;

        void TallyHighlights(Impact hit)
        {
            var s=State;
            if(s.Turn==null || s.Night.IsRehearsal || hit.Cause==Technique.Overtime) return;
            leaders??=new NightHighlight[s.Count*NightHighlight.Columns];
            // Mitigation can pay a stored heal even on a fully blocked hit.
            // It belongs to the target in Player.Saved, not the attacker.
            if(hit.Aid>0) leaders[hit.To*NightHighlight.Columns+NightHighlight.Recovery].Remember(s,hit,true);
            if(hit.From>=0 && hit.Delta!=0)
                leaders[hit.From*NightHighlight.Columns+NightHighlight.Column(hit)].Remember(s,hit);
        }

        // Publish the compact summary once. A late client receives every
        // highlight on the result snapshot without seeing an older fight.
        void CloseHighlights()
        {
            if(State.Night.IsRehearsal || State.Turn==null || trialHits!=null) return;
            State.Night.Highlights=leaders??new NightHighlight[State.Count*NightHighlight.Columns];
        }
    }

    public sealed partial class NightState
    {
        // A previous host sends neither a summary nor an empty placeholder.
        public NightHighlight[] Highlights=Array.Empty<NightHighlight>();
        public bool HasHighlights => Highlights!=null && Highlights.Length>0;
        public NightHighlight Highlight(int seat,int column)
        {
            if((uint)column>=NightHighlight.Columns || (uint)seat>=Kits.Length || !HasHighlights) return default;
            return Highlights[seat*NightHighlight.Columns+column];
        }
        public int BestSide(int seat,bool positive)
        {
            int a=positive?NightHighlight.Damage:NightHighlight.Friendly;
            int b=positive?NightHighlight.Recovery:NightHighlight.EnemyHeal;
            var left=Highlight(seat,a);
            var right=Highlight(seat,b);
            return right.Value>left.Value || right.Value==left.Value && right.At<left.At?b:a;
        }

        // Used resets before every fight. Fired survives the whole run.
        bool MenuPlayed(int code)
        {
            if(!NightRecipe.Is(code)) return true;
            foreach(var k in Kits)
                if((k.Fired&NightRecipe.Flag)!=0 && NightRecipe.Id(k)==code-NightRecipe.Start) return true;
            return false;
        }

        internal bool ValidMoment(Frame s,NightHighlight a,int seat)
        {
            if((uint)a.Key>Key || WinnerAt(a.Key)<0 || a.At<1 || a.At>s.Now || a.Turn<1 || a.Turn>s.Turn.Draws ||
                !a.TicketValid(s.Turn) || (a.Ride>0 || a.Tape>0) && a.Ticket!=0 ||
                (uint)a.Order>=4 || !Actor(a.To) || (uint)a.Partner>Kits.Length ||
                a.Partner>0 && (seat<0 || a.Partner==seat+1) || !Code(a.Source-1) || !MenuPlayed(a.Source-1) ||
                a.Order>0 && (a.Partner>0 || !a.Before && a.Source==0) ||
                a.Ride!=0 && (!Stunts || (uint)(a.Ride-1)>=NightStunt.Names.Length ||
                    (a.Ride-1)/NightStunt.Acts!=a.Key/4 || a.Key%4==3 || a.Order>0 ||
                    a.Source!=0 || a.Tape!=0) ||
                (uint)a.Combo>NightWork.Names.Length || (uint)a.Tape>NightTape.Count ||
                a.Combo!=0 && (a.Order>0 || a.Key%4!=3) || a.Tape!=0 && (!Taped || a.Order>0 || a.Combo!=0 || a.Partner!=0 || a.Source!=0)) return false;
            if(NightDodge.Is(a.Source-1) && !DodgeAt(a.Key/4).Matches(a,seat)) return false;
            // Only a park finisher can refer to a scratch. Never award a
            // personal highlight or let the ticket finish another district.
            if(NightScratch.Is(a.Source-1)) {
                var stub=Scratch;
                if(seat!=-1 || a.Key!=ScratchNote.Key || !stub.Seen || a.At!=stub.At || a.To!=stub.To ||
                    a.Order!=stub.Order || a.Source!=stub.Code+1 || a.Turn!=stub.Turn || a.Delta!=stub.Delta ||
                    a.Ticket!=0 || a.Kept || a.Before || a.Partner!=0) return false;
            }
            if(NightTune.Is(a.Source-1) && !TuneAt(a.Key/4).Matches(a,seat)) return false;
            if(NightKick.Is(a.Source-1) && !KickAt(a.Key/4).Matches(a,seat)) return false;
            if(NightCharm.Is(a.Source-1) && !CharmAt(a.Key/4).Matches(a,seat)) return false;
            if(NightFizz.Is(a.Source-1) && !DrinkAt(a.Key/4).Matches(a,seat)) return false;
            if(NightRescue.Is(a.Source-1) && !RescueAt(a.Key/4).Matches(a,seat)) return false;
            if(NightBonus.Is(a.Source-1) && !BonusAt(a.Key/4).Matches(a,seat)) return false;
            if(a.To<0 && a.Key%4!=3) {
                int size=UnitCount(GoalAt(a.Key/4,a.Key%4));
                if(a.Unit<1 || a.Unit>size || (uint)a.Spill>=size || a.Spill>0 && a.Delta> -a.Spill) return false;
            } else if(a.Unit!=0 || a.Spill!=0) return false;
            return true;
        }

        internal bool ValidHighlights(Frame s)
        {
            if(!HasHighlights) return true;
            if(s.Phase!=Phase.Result || s.Turn==null || Rehearsal ||
                Highlights.Length!=Kits.Length*NightHighlight.Columns) return false;
            for(int i=0;i<Highlights.Length;i++) {
                int seat=i/NightHighlight.Columns,col=i%NightHighlight.Columns;
                int total=s.Players[seat].Stat(col);
                var a=Highlights[i];
                if(total==0) {
                    if(!a.Equals(default(NightHighlight))) return false;
                    continue;
                }
                bool rival=col<=NightHighlight.EnemyHeal;
                if(!a.Seen || a.Count>total || a.Count>4*s.Roll || a.Delta==0 || a.Delta< -s.MaxTeam ||
                    a.Delta>s.MaxTeam || a.Value+a.Count-1>total || a.Value*a.Count<total ||
                    (a.Delta<0)!=(col==NightHighlight.Damage || col==NightHighlight.Friendly) ||
                    rival!=(a.To<0) || !ValidMoment(s,a,seat)) return false;
                if(a.Before && (col!=NightHighlight.Recovery || a.To!=seat || a.Value>3 || a.Source!=0 ||
                    a.Combo!=0 || a.Tape!=0 || a.Partner!=0 || a.Ride!=0)) return false;
                for(int j=0;j<i;j++) if(Highlights[j].At==a.At) {
                    var b=Highlights[j];
                    if(a.Before==b.Before || a.To!=b.To || a.Key!=b.Key || a.Turn!=b.Turn ||
                        a.Order!=b.Order || a.Ticket!=b.Ticket || a.Kept!=b.Kept || (a.Before?b.Delta:a.Delta)>=0) return false;
                }
            }
            return true;
        }
    }
}

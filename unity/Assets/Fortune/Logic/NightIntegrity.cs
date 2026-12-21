using System;

namespace Sillyeok
{
    // The room can reconnect on any tick. Validate all variable-length tables
    // before using their entries as atlas, inventory or history indices.
    public sealed partial class NightState
    {
        public bool Valid(Frame s)
        {
            if(s==null || s.Night!=this || s.Players==null || s.Count<2 || s.Count>4 ||
                !Guid.TryParseExact(Id,"N",out _) || !NightRoutes.Valid(Zones) ||
                (uint)Leg>=6 || (uint)Round>=4 || !ValidBooths() || !ValidSigns() || !ValidParades() || (uint)Machine>=5 || !TurnState.Valid(s) ||
                (Masks && !Recipes) || (Recipes && (!Habits || s.Turn==null || s.Turn.Online && !Detours)) || !ValidSignals(s.Turn) || !ValidClauses(s.Turn) ||
                Kits==null || Kits.Length!=s.Count || Status==null || Status.Length!=s.Count+1 ||
                (uint)s.Phase>3 || s.Since<0 || s.Since>s.Now || s.Now>120000 ||
                (uint)s.Stage>2 || s.Stage!=(Boss?2:Round==0?0:1) ||
                (s.Rule!=MarketRule.First && s.Rule!=MarketRule.Knot && s.Rule!=MarketRule.Clinic) ||
                s.MaxTeam!=20*s.Count || s.MaxEnemy!=Health(s.Count) ||
                (uint)s.Team>s.MaxTeam || (uint)s.Enemy>s.MaxEnemy || (uint)s.Charge>s.Capacity ||
                (uint)EntryCharge>s.Capacity || (uint)Setup>=1000000000 ||
                s.Hits==null || s.Hits.Count>12 || s.Hits.Contains(null) || (uint)s.Streak>3 ||
                !Actor(s.Actor) || !Actor(s.Partner) || (uint)s.Verb>8 || (uint)s.PartnerVerb>8 ||
                !Code(LastCode) || !Actor(LastOwner) || !Seat(LastTarget) || !Time(LastAt,s.Now) ||
                (uint)DuetMask>=(1<<s.Count) || (uint)TriggerCount>100000 ||
                s.Roll<0 || s.BasicCount<0 || s.Roll>12000 || s.BasicCount>s.Roll) return false;
            bool ended=s.Phase==Phase.Replay || s.Phase==Phase.Result;
            if(ended?((s.Team==0)==(s.Enemy==0) || s.Hits.Count==0):(s.Team==0 || s.Enemy==0)) return false;
            if(Launched && (!Final || s.Phase==Phase.Draw)) return false;
            if(s.Phase==Phase.Draw && (s.Age>=Intro || s.Enemy!=s.MaxEnemy || s.Hits.Count!=0)) return false;
            if(s.Phase==Phase.Replay && s.Age>=Replay) return false;
            if(s.Phase==Phase.Result && ((!LastFight && !(IsStreetTrial && s.Team==0)) || s.Won!=(s.Enemy==0) || (uint)s.Star>=s.Count ||
                s.Prize< -1 || s.Prize>=Roster.Awards.Length)) return false;
            if(s.Phase!=Phase.Draw && !Action(s.Cause,s.Actor,s.Partner,s.Streak,s.Double)) return false;
            if(s.Phase==Phase.Fight && (s.TargetAt<=s.PhaseTicks || s.TargetAt>Frame.Limit+128 ||
                s.PhaseTicks<0 || s.TargetAt-s.PhaseTicks>(Mounted(s)?NightStunt.Windup+8:32))) return false;
            if(Settled!=Leg+(ended && Boss?1:0) || (Visited&Mask)==0 || (Visited>>(Key+1))!=0 ||
                (Victories&~Visited)!=0 || ((Victories&Mask)!=0)!=(ended && s.Enemy==0)) return false;
            int tickets=0;
            for(int i=0;i<=Leg;i++) {
                int bits=(Visited>>(4*i))&15, victories=(Victories>>(4*i))&15;
                if(i<Leg || Boss) {
                    if(bits!=9 && bits!=11 && bits!=15) return false;
                    if(i<5 && (victories&8)!=0) tickets++;
                    int expected=bits==9?0:bits==11?1:((victories&4)==0?3:7);
                    if((victories&7)!=expected) return false;
                } else if(bits!=(1<<(Round+1))-1 || (victories&~(1<<Round))!=(1<<Round)-1) return false;
            }
            if(Tickets!=tickets || Wins!=NightCatalog.Bits((Victories>>(4*Leg))&7)) return false;
            foreach(var st in Status)
                if(st==null || (uint)st.Shield>4 || (uint)st.Balloons>=3 || (uint)st.Hits>1000 ||
                    (uint)st.Pending>256 || (uint)st.Summons>256) return false;

            if(Pack==null || !Pack.Valid(s) || !ValidScore(s) || !WorkValid(s) || !ValidBands(s)) return false;
            int heroes=0,givers=0;
            for(int i=0;i<s.Count;i++) {
                var f=s.Players[i];
                if(f==null || (uint)f.Hero>=4 || (heroes&(1<<f.Hero))!=0 ||
                    (uint)f.X>1600 || (uint)f.Y>900 || (uint)f.StartX>1600 || (uint)f.StartY>900 ||
                    (uint)f.Cheer>Roster.Cheers.Length || (uint)f.CheerAt>s.Now || (uint)f.Verb>8 ||
                    f.MoveAt< -100 || f.MoveAt>s.Now || (uint)f.Dealt>200000 || (uint)f.Saved>200000 ||
                    (uint)f.EnemyHeal>200000 || (uint)f.Friendly>200000 || (uint)f.Triggers>100000 ||
                    !ValidKit(Kits[i],s.Now)) return false;
                heroes|=1<<f.Hero;
            }
            // Zero is also what a pre-0.36 relay sends on a boss receipt.
            if(PaidMenus!=0 && (!Scored || !Recipes || Settled<2 || (PaidMenus&~FiredMenus)!=0 ||
                Settled>Leg && PaidMenus!=FiredMenus)) return false;
            if(Key>=19) {
                int index=0;
                for(int i=0;i<s.Count;i++) {
                    var kit=Kits[index];
                    if((givers&(1<<index))!=0 || kit.Giver==index) return false;
                    givers|=1<<index;
                    index=kit.Giver;
                    int second=kit.Main==Kits[index].Main?kit.Support:Kits[index].Main;
                    if(Array.IndexOf(kit.Gifts,kit.Main*14+13)<0 || Array.IndexOf(kit.Gifts,second*14+13)<0)
                        return false;
                    if(kit.Unwrapped>=0 && GiftRound && !ended) return false;
                }
                if(index!=0) return false;
            }
            if(!ValidCarry(s) || !ValidTape(s) || !ValidHabits(s) || !ValidTies(s) || !ValidTransfers(s) || !ValidPairs(s) || !ValidBonuses(s) || !ValidRescues(s) || !ValidDrinks(s) || !ValidCharms(s) || !ValidDodges(s) || !ValidKicks(s) || !ValidTunes(s) || !ValidScratch(s)) return false;
            if(Recipes) {
                if(!KnownMenu(LastCode)) return false;
                foreach(var k in Kits) if(!KnownMenu(k.Last)) return false;
            }
            int lastTime=-1;
            foreach(var h in s.Hits) {
                if(!Actor(h.From) || !Actor(h.To) || !Actor(h.Partner) || !Actor(h.Original) ||
                    // A rival can ring a player's turret or discharge its electricity.
                    // The telegraph belongs to the rival, the impact to the actual source.
                    !Action(h.Cause,h.Cause==Technique.NightSpecial?-1:h.From,h.Partner,h.Order,h.Double) || h.At<=lastTime || h.At>s.Now ||
                    h.Root<1 || h.Root>s.Roll || (uint)h.Order>=4 || (uint)h.Verb>8 || (uint)h.PartnerVerb>8 ||
                    !Code(h.Source-1) || !KnownMenu(h.Source-1) || h.Delta< -s.MaxTeam || h.Delta>s.MaxTeam ||
                    (uint)h.Blocked>6 || (uint)h.Aid>3 || (uint)h.Overflow>512 || h.Raw< -512 || h.Raw>512 ||
                    (uint)h.ChargeBefore>s.Capacity) return false;
                if(h.Drawn!=0 && (h.Order!=0 || h.From<0 || h.Partner>=0 || h.Source!=0 ||
                    h.Drawn<1 || (h.Drawn>NightCatalog.SuitBase && (!Recipes || !NightRecipe.Is(h.Drawn-1))) ||
                    !Kits[h.From].HasPlayed(h.Drawn-1,Boss,h.Double))) return false;
                if(NightCarry.Is(h.Source-1) && (Leg==0 || Boss || Incoming.Key!=Key ||
                    h.Source!=NightCarry.Start+Origin+1 || !Incoming.Matches(h))) return false;
                if(NightDodge.Is(h.Source-1) && (DodgeAt(Leg).Key!=Key || !DodgeAt(Leg).Matches(h))) return false;
                if(NightScratch.Is(h.Source-1) && (Key!=ScratchNote.Key || !Scratch.Matches(h))) return false;
                if(NightTune.Is(h.Source-1) && (TuneAt(Leg).Key!=Key || !TuneAt(Leg).Matches(h))) return false;
                if(NightKick.Is(h.Source-1) && (KickAt(Leg).Key!=Key || !KickAt(Leg).Matches(h))) return false;
                if(NightCharm.Is(h.Source-1) && (CharmAt(Leg).Key!=Key || !CharmAt(Leg).Matches(h))) return false;
                if(NightFizz.Is(h.Source-1) && (DrinkAt(Leg).Key!=Key || !DrinkAt(Leg).Matches(h))) return false;
                if(NightRescue.Is(h.Source-1) && (RescueAt(Leg).Key!=Key || !RescueAt(Leg).Matches(h))) return false;
                if(NightBonus.Is(h.Source-1) && (!Boss || !BonusAt(Leg).Matches(h))) return false;
                if(NightMix.Is(h.Source-1) && (h.From<0 || h.Cause!=Technique.NightEffect || h.Order!=1 ||
                    h.Source!=NightMix.Code(Kits[h.From])+1 || Kits[h.From].MixAt!=h.At ||
                    h.Raw!=Kits[h.From].MixRaw || h.Original!=Kits[h.From].MixOriginal ||
                    h.Delta!=Kits[h.From].MixDelta || h.To!=Kits[h.From].MixTarget)) return false;
                if(h.Combo!=0 && (!Boss || h.Order!=0 || h.From<0 || h.Combo!=NightWork.Combo(Kits[h.From])+1 ||
                    h.Root>WorkRoll || Spent(Leg)==0)) return false;
                lastTime=h.At;
            }
            var t=s.Turn;
            if(t?.Step==TurnStep.Showing && MaskTicket.Is(t.Stub) && MaskTicket.Power(s)!=t.MaskPower) return false;
            return ValidStunt(s) && ValidMix(s) && ValidRoad(s) && ValidHighlights(s) && ValidFinishes(s);
        }

        static bool Action(int cause,int actor,int mate,int streak,bool doubled)
        {
            if(cause==Technique.Duet) return streak==0 && actor>=0 && mate>=0 && actor!=mate && !doubled;
            if(mate!=-1) return false;
            if(streak!=0) return cause==Technique.NightEffect && !doubled;
            return cause==Technique.Basic || (!doubled && actor<0 &&
                (cause==Technique.NightSpecial || cause==Technique.Overtime));
        }
        bool Actor(int a) => a>=-1 && a<Kits.Length;
        bool Seat(int a) => a>=-2 && a<Kits.Length;
        // The order may be delivered by a copied action, a friend's microphone
        // or a charged rival. Its original card still had to be played.
        bool KnownMenu(int code)
        {
            if(!NightRecipe.Is(code)) return true;
            foreach(var k in Kits)
                if((k.Used&NightRecipe.Flag)!=0 && NightRecipe.Id(k)==code-NightRecipe.Start) return true;
            return false;
        }
        bool Code(int v) => v>=-1 && v<=(Scratches?NightScratch.End:Tunes?NightTune.End:Kicks?NightKick.End:Dodges?NightDodge.End:Charms?NightCharm.End:Drinks?NightFizz.End:Rescues?NightRescue.End:Bonuses?NightBonus.End:Transfers?NightTransfer.End:Recipes?NightRecipe.End:Habits?NightHabit.End:Carries?NightCarry.End:MixedGear?NightMix.End:NightCatalog.Fare);
        static bool Time(int v,int now) => v>=-1 && v<=now;
        bool ValidKit(NightKit k,int now)
        {
            if(k==null || k.Items==null || k.Items.Length!=12 || k.Gifts==null || k.Gifts.Length!=3 ||
                (uint)k.Support>=16 || (uint)k.Wish>3 || (uint)k.Used>=1<<17 || (uint)k.Fired>=1<<17 ||
                (k.Used&~k.Fired)!=0 || !Time(k.At,now) || !Code(k.Last) || !Seat(k.Target) ||
                !Seat(k.GiftTarget) || !Time(k.GiftAt,now) || !Time(k.BadgeAt,now) ||
                k.BadgeStage< -1 || k.BadgeStage>=120 || k.GiftStage< -1 || k.GiftStage>=120 ||
                k.GiftDelta< -80 || k.GiftDelta>80 || k.Delta< -80 || k.Delta>80) return false;
            for(int i=0;i<12;i++) {
                int item=k.Items[i];
                if(NightCatalog.RewardAt(i)>Key) {
                    if(item!=-1 || k.FiredSlot(i)) return false;
                } else if(!NightCatalog.Fits(i,item) || k.Slot(item)!=i) return false;
            }
            if(k.Main==k.Support || (k.Weapon!=k.Main && k.Weapon!=k.Support) ||
                (k.Bag&~(k.Size==2?6:14))!=0 ||
                (k.Form<0 && (k.Fired&NightKit.FormFlag)!=0) ||
                ((k.Fired&NightRecipe.Flag)!=0 && (!Recipes || NightRecipe.Id(k)<0)) ||
                (k.Pieces<2 && (k.Fired&NightKit.PairFlag)!=0) ||
                (k.Pieces<3 && (k.Fired&NightKit.TripleFlag)!=0)) return false;
            if(Key<19) return k.Giver==-1 && k.Unwrapped==-1 && k.Wish==0;
            if((uint)k.Giver>=Kits.Length) return false;
            for(int i=0;i<3;i++)
                if(!NightCatalog.Fits(11,k.Gifts[i]) || Array.IndexOf(k.Gifts,k.Gifts[i])!=i) return false;
            return (k.Unwrapped==-1 || Array.IndexOf(k.Gifts,k.Unwrapped)>=0) && (Key<20 || k.Unwrapped==k.Items[11]);
        }
    }
}

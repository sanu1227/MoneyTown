using System;
using System.Collections.Generic;
using C=Sillyeok.NightCatalog;

namespace Sillyeok
{
    // Each Match owns one resolver. Effects can only enqueue another contact,
    // never advance time or invoke a second attack recursively. Private state
    // (future deliveries, the opponent's memory) stays on the host.
    internal sealed partial class NightCombat
    {
        const int Foe=-1, None=-2;
        const int Explosion=1, Discharge=2, Delivered=4, Retaliation=8, Duplicate=16,
            Pet=32, Handoff=64, Shared=128, Rush=256, Counterpart=512, Direct=1024;
        struct Shot
        {
            internal int By, To, Amount, Code, Flags, Rank, Orig, Extra;
            internal RivalPocket Caster;
            internal bool Is(int flag) => (Flags&flag)!=0;
            internal Shot(int by,int to,int amount,int code,int flags=0,int rank=0,int extra=0)
            {
                By=by; To=Orig=to; Amount=amount; Code=code; Flags=flags; Rank=rank; Extra=extra; Caster=null;
            }
        }
        struct Record
        {
            internal int By, To, Delta, Amount, Roll;
            internal int Sign => Amount>0?1:-1;
            internal bool Known => Roll>0;
            internal Record(Impact hit)
            {
                By=hit.From; To=hit.To; Delta=hit.Delta; Amount=hit.Raw; Roll=hit.Root;
            }
        }
        sealed class Person
        {
            internal int SparkBy=None, ChargeBy=None, IceBy=None, MagnetBy=None, SaltBy=None, SugarBy=None;
            internal int SparkTime, ChargeTime, LastHit, Hitters, Loss, Heals, Acts, HitChain;
            internal int Hitter=None, Earlier=None, Oldest=None, PetKind, DogBy=None, PupCode;
            internal int PendingGuard, Locker, Prepaid, Insurance, HandOff=None, Heart, Coupon, Change;
            internal int ShockLink=None, Drag=None, Partner=None, Bestie=None, DuplicateAt=None, MirrorAt=None;
            internal int BounceBy=None, ChargeTwin=None, Bumper, StopBy=None, BumperBy=None;
            internal int SaltSeen, LinkCode, LinkAt, ShotAt, CoinAt, BumperAt, MagnetTime, HandOffAt;
            internal int Await, Owes, Rebate, Aim, Job, Food, HitsTogether, Mic;
            internal bool WheelMiss, FrontRow, Echo, Guitar, Bus, Paired, Slippers, Spotlight, LooseCoin;
            internal Record Basic;
        }
        readonly Frame s;
        readonly NightState n;
        readonly DrawBag draw;
        DrawBag setup;
        readonly List<Shot> queue=new List<Shot>(16);
        readonly Record[] previous=new Record[3], lastDamage=new Record[2], lastBad=new Record[2];
        readonly int[] sideCover=new int[2], sideLoss=new int[2];
        readonly Person[] persons;
        Shot current;
        Record root, recent, latestHurt, latestHeal, latestPlayerHeal, latestPlayerHurt, heroBasic, maxBlow;
        int priority, starter, partner, played, playSlot, dmgCount, lastWeapon, hitOrdinal;
        int lastStar, lastPartner, duetTarget, lastShield, lastShieldAmount, lastFlyer, lastLanding, lastPulled;
        int lastCharger, lastBlast, serial, partyHits, priorVictim;
        int duetCount, healFoe, skipped;
        bool survived;
        int Count => s.Count;
        NightStatus Status(int t) => n.Status[t+1];
        Person P(int t) => persons[t+1];
        NightKit K(int seat) => n.Kits[seat];
        int Pick(int max) => (setup??draw).Pick(max);
        bool Coin() => Pick(2)==0;
        int Ally() => Pick(Count);
        int Side() => Coin()?Foe:Ally();
        int Any() => Pick(Count+1)-1;
        int Everyone => (1<<(Count+1))-1;
        int Allies => Everyone&~1;
        static int Bit(int t) => t< -1?0:1<<(t+1);
        int Choose(int mask) => mask==0?None:C.PickBit(setup??draw,mask)-1;
        int Other(int t) => Choose(Everyone&~Bit(t));
        int Friend(int seat) => Choose(Allies&~Bit(seat));
        int Opposite(int t) => t<0?Ally():Foe;
        int SameSide(int t) => t<0?Foe:Ally();
        static int SideOf(int who) => who<0?0:1;
        static int Clamp(int v,int max) => v<0?0:v>max?max:v;
        static int Sign(int d) => d>0?1:-1;
        static int Up(int v) => (v+1)/2;
        int IfKnown(int t) => t==None?Any():t;
        void Charge(int amount=1) => s.Charge=Clamp(s.Charge+amount,s.Capacity);
        bool Alive => s.Team>0 && s.Enemy>0;
        bool Has(int owner,int code) => owner>=0 && K(owner).Has(code);
        bool Ready(int owner,int code) => owner>=0 && K(owner).Ready(code);

        internal NightCombat(Frame frame,DrawBag fortune)
        {
            s=frame; n=s.Night; draw=fortune;
            persons=new Person[Count+1];
        }

        internal void ArrangeUnits()
        {
            n.Pack.Start(n);
            BeginRival();
        }

        internal void Start()
        {
            queue.Clear();
            delays.Clear();
            Array.Clear(previous,0,previous.Length);
            Array.Clear(lastBad,0,lastBad.Length);
            Array.Clear(lastDamage,0,lastDamage.Length);
            Array.Clear(sideLoss,0,2);
            Array.Clear(sideCover,0,2);
            recent=latestHurt=latestHeal=latestPlayerHeal=latestPlayerHurt=heroBasic=maxBlow=root=default;
            starter=partner=played=playSlot=lastWeapon=lastStar=lastPartner=duetTarget=lastShield=lastFlyer=
                lastLanding=lastPulled=lastCharger=lastBlast=priorVictim=None;
            lastShieldAmount=serial=hitOrdinal=duetCount=returnedPets=skipped=0;
            survived=false;
            for(int i=0;i<persons.Length;i++) persons[i]=new Person();
            setup=new DrawBag((uint)n.Setup+1);
            ArrangeUnits();
            n.AssignBand();
            bool lit=false;
            for(int i=0;i<Count;i++) {
                if(Use(i,154)) P(i).Partner=Friend(i);
                if(Use(i,182)) { Magnet(i,i); Shield(i,2); }
                if(Set(i,2)) Shield(Ally(),2);
                if(Set(i,9)) lit=true;
                if(Set(i,11)) P(i).Bestie=Friend(i);
            }
            if(lit) Charge();
            setup=null;
        }

        void Signal(int owner,int code,int to=None,int amount=0)
        {
            n.LastOwner=owner; n.LastCode=code; n.LastAt=s.Now; n.LastTarget=to;
            if(owner<0) return;
            var kit=K(owner);
            kit.Last=code; kit.At=s.Now; kit.Target=to; kit.Delta=amount;
            if(kit.Items[11]==code && (kit.GiftAt<0 || kit.GiftAt==s.Now)) {
                kit.GiftAt=s.Now; kit.GiftStage=n.Enemy; kit.GiftTarget=to; kit.GiftDelta=amount;
            }
        }
        void Fire(int owner,int code,int flag,int to=None)
        {
            var kit=K(owner);
            kit.Used|=flag;
            kit.Fired|=flag;
            s.Players[owner].Triggers++;
            n.TriggerCount++;
            Signal(owner,code,to);
        }
        bool Use(int owner,int code,int to=None)
        {
            if(owner<0) return false;
            int slot=K(owner).Slot(code);
            if(slot<0 || (K(owner).Used&(1<<slot))!=0) return false;
            Fire(owner,code,1<<slot,to);
            return true;
        }
        static int Suit(int family,int count=2) => C.SuitBase+family*2+count-2;
        bool Set(int owner,int family,int count=2)
        {
            if(owner<0) return false;
            var kit=K(owner);
            int flag=count==3?NightKit.TripleFlag:NightKit.PairFlag;
            if((kit.Used&flag)!=0 || kit.Suit!=family || kit.Pieces<count) return false;
            Fire(owner,Suit(family,count),flag);
            return true;
        }
        void Badge(int owner,int family)
        {
            if(owner<0 || K(owner).Main!=family || K(owner).BadgeAt>=0) return;
            K(owner).BadgeAt=s.Now;
            K(owner).BadgeStage=n.Enemy;
        }
        void Hit(int by,int to,int amount,int code,int flags=0,int extra=0)
        {
            if(to< Foe || to>=Count || by<Foe || by>=Count) throw new InvalidOperationException("night target");
            if(queue.Count>=48 || s.Streak>=3) { skipped++; return; }
            queue.Add(new Shot(by,to,amount,code,flags,priority,extra) { Caster=code==C.Rival?rival:null });
        }
        Shot Take()
        {
            // Preserve authored multi-hit order. Randomize independent reactions
            // within one priority, without ever reading a player's input order.
            int best=0,ties=1;
            for(int i=1;i<queue.Count;i++) {
                var a=queue[i]; var b=queue[best];
                if(a.Rank<b.Rank) { best=i; ties=1; }
                else if(a.Rank==b.Rank && a.Rank>=2 && a.Code!=b.Code && Pick(++ties)==0) best=i;
            }
            var shot=queue[best];
            queue.RemoveAt(best);
            return shot;
        }
        internal bool FollowUp()
        {
            if(queue.Count==0) return false;
            current=Take();
            s.Streak++;
            s.Actor=current.By;
            s.Partner=-1; s.Verb=s.PartnerVerb=0;
            s.Cause=Technique.NightEffect;
            s.Double=s.Spotlight=false;
            if(NightHabit.Is(current.Code)) { n.HabitRoll=s.Roll; n.HabitTurn=s.Turn.Number; }
            s.Healing=current.Amount>0 && !NightMix.Is(current.Code) && !NightCarry.Is(current.Code);
            ArmTune();
            ArmScratch();
            if(NightCarry.Is(current.Code)) {
                n.CaseRoll=s.Roll; n.CaseBy=current.By; n.CaseAt=s.Now;
            }
            return true;
        }
        void Open(int to,int value)
        {
            queue.Clear();
            priority=dmgCount=partyHits=healFoe=0;
            chargeCutoff=serial;
            starter=s.Actor; partner=s.Partner;
            rival=n.Boss?rivals[0]:n.Pack.Acting<0?null:rivals[n.Pack.Acting];
            lastCard=false;
            playSlot=played=-1;
            root=default;
            for(int i=-1;i<Count;i++) P(i).HitChain=P(i).HitsTogether=0;
            if(s.Cause==Technique.NightSpecial) {
                if(n.Final && !n.Launched) {
                    n.Launched=true;
                    Hit(Foe,Pick(100)<n.CrashChance?Foe:Ally(),-(Count+1),C.Launch,Direct);
                } else Special();
                if(queue.Count==0) Hit(Foe,Foe,0,C.Rival);
                current=Take();
            } else {
                if(starter>=0 && partner<0) {
                    var kit=K(starter);
                    lastCard=n.CanTransfer(starter) && kit.Hand==(1<<1);
                    playSlot=kit.Play(draw,n.Boss,s.Double);
                    played=kit.CardCode(playSlot,n.Recipes);
                }
                if(value>0 && s.Rule==MarketRule.Clinic) value*=2;
                current=new Shot(starter,to,value,-1);
            }
            if(starter>=0 && partner>=0) s.Charge=0;
        }

        internal Impact Land(int target,int value,Impact h)
        {
            bool primary=s.Streak==0, overtime=s.Cause==Technique.Overtime;
            int energy=s.Charge;
            TandemNote pair=default;
            if(primary && n.CanPair(s)) pair=CastPair(ref target,ref value);
            if(primary) {
                if(overtime) { queue.Clear(); current=new Shot(Foe,target,value,-1); }
                else Open(target,value);
            }
            priority=2;
            if(current.Caster!=null) rival=current.Caster;
            if(NightBonus.Is(current.Code)) OpenBonus();
            if(NightRescue.Is(current.Code)) OpenRescue();
            if(NightFizz.Is(current.Code)) OpenDrink();
            if(NightCharm.Is(current.Code)) OpenCharm();
            if(NightDodge.Is(current.Code)) OpenDodge();
            if(NightKick.Is(current.Code)) OpenKick();
            if(n.TuneRoll>0) OpenTune();
            if(n.ScratchRoll>0) OpenScratch();
            int to=current.To, actor=current.By, hpBeforeImpact=s.Team;
            if(NightHabit.Is(current.Code)) DrawHabit();
            int amount=Shift.Pressure(s,actor,to,current.Amount);
            h.Raw=amount; h.Original=current.Orig; h.Blocked=h.Overflow=h.Aid=0;
            h.From=actor; h.Cause=s.Cause; h.Source=current.Code+1;
            h.Combo=primary && actor>=0 && n.WorkRoll==s.Roll?1+NightWork.Combo(K(actor)):0;
            h.At=s.Now; h.Root=s.Roll; h.Order=s.Streak; h.Verb=s.Verb;
            h.Focus=s.Spotlight?1:0; h.Double=s.Double; h.Partner=s.Partner;
            h.PartnerVerb=s.PartnerVerb; h.ChargeBefore=energy;
            h.Drawn=h.Tape=0;
            if(!overtime) {
                if(primary && actor>=0) {
                    if(n.Taped) ApplyTape(h,ref amount);
                    if(n.Ribbons) TieRibbon(h,ref amount);
                }
                Modify(ref to,ref amount,h);
            }
            int before=to<0?s.Enemy:s.Team, max=to<0?s.MaxEnemy:s.MaxTeam;
            int after=Clamp(before+amount,max);
            if(!overtime && to>=0 && after==0 && !survived) {
                int rescue=RandomReady(34);
                if(rescue>=0 && Use(rescue,34,to)) { after=1; survived=true; h.Blocked++; }
            }
            h.To=to;
            if(!n.Boss) {
                int change=n.Pack.Resolve(s,draw,h,to,amount,current.Caster?.Unit??-1);
                if(to<0) {
                    // Escorts retreat when an objective is complete. Never
                    // credit the team with damage to unhit survivors.
                    h.Delta=change;
                    s.Enemy=before+change;
                }
            }
            if(to>=0 || n.Boss) {
                if(to<0) s.Enemy=after; else s.Team=after;
                h.Delta=after-before;
                h.Overflow=Math.Max(0,before+amount-max);
            }
            if(!n.Boss) {
                // A tug can finish on a real team heal. Use final HP after
                // clamping and rescue, never the attempted strength.
                var trail=n.Pack.Trail;
                n.MarkImpact(trail[trail.Count-1],h,s.Team>0);
                if(pair.Seen) n.NotePair(pair,h,s.Team);
                if(n.StreetCleared) s.Enemy=0;
            }
            if(overtime) return h;
            if(primary && n.Ribbons && n.Final && actor>=0 && n.Ties[actor].Root==h.Root) {
                n.Ties[actor].To=h.To;
                n.Ties[actor].Delta=h.Delta;
                n.Ties[actor].Route=(pulledFrom!=None?RibbonNote.Pulled:0) |
                    (tookFor!=None?RibbonNote.Covered:0) | (healingPassed?RibbonNote.SharedHeal:0);
            }
            if(primary && actor>=0 && partner<0) Charge(h.Blunder?2:1);
            // Use the intended ride result for equipment on the ride. A
            // magnet or a guard can still change the final victim.
            if(n.Mounted(h)) {
                bool towardsUs=NightStunt.To[n.StuntId]!=NightStunt.Opponent;
                if(n.Leg==1) Shield(towardsUs==(NightStunt.Force[n.StuntId]>0)?actor:Foe,2);
                if(n.Leg==4) s.Charge=towardsUs?0:s.Capacity;
            }
            if(actor>=0) {
                var player=s.Players[actor];
                if(h.Double && h.Blunder) player.DoubleBlunder=true;
                if(to<0) {
                    if(h.Delta<0) player.Dealt-=h.Delta;
                    else player.EnemyHeal+=h.Delta;
                } else {
                    if(h.Delta<0) player.Friendly-=h.Delta;
                    else player.Saved+=h.Delta;
                }
            }
            if(NightHabit.Is(current.Code)) LandHabit(h,hpBeforeImpact);
            LandMix(h,hpBeforeImpact);
            if(NightBonus.Is(current.Code)) LandBonus(h);
            if(NightRescue.Is(current.Code)) LandRescue(h);
            if(NightFizz.Is(current.Code)) LandDrink(h);
            if(NightCharm.Is(current.Code)) LandCharm(h);
            if(NightDodge.Is(current.Code)) LandDodge(h);
            if(NightKick.Is(current.Code)) LandKick(h);
            if(NightTune.Is(current.Code)) LandTune(h);
            if(NightScratch.Is(current.Code)) LandScratch(h);
            LandCase(h);
            DropBand(h);
            if(h.Source>0) Signal(actor,h.Source-1,to,h.Delta);
            if(primary) {
                root=new Record(h);
                P(starter).Acts++;
            }
            if(actor>=0 && to==Foe && h.Delta<0) {
                if(current.Is(Retaliation) && s.Enemy==0 && (P(actor).Hitters&1)!=0) Badge(actor,4);
                if(current.Is(Delivered) && s.Enemy==0) Badge(actor,7);
                if(healFoe>0 && actor==starter && -h.Delta>healFoe) Badge(actor,8);
            }
            if(h.Delta<0) {
                var person=P(to);
                priorVictim=latestHurt.Known?latestHurt.To:None;
                person.LastHit=++hitOrdinal;
                person.Oldest=person.Earlier; person.Earlier=person.Hitter; person.Hitter=actor;
                person.Hitters|=Bit(actor);
                person.Loss=-h.Delta;
                person.HitChain++;
                Status(to).Hits++;
                if(to>=0) partyHits|=Bit(to);
                dmgCount++;
            } else if(h.Delta>0) {
                P(to).Heals++;
                if(to<0 && actor==starter) healFoe+=h.Delta;
            }

            if(primary && starter==Foe && n.Traffic) {
                priority=0;
                PassVehicle(h);
            }
            if(Alive) {
                priority=0;
                if(primary) {
                    CostumeProp(h);
                    if(starter>=0 && partner<0) {
                        var kit=K(starter);
                        int flag=1<<playSlot;
                        if(NightRecipe.Is(played)) flag=NightRecipe.Flag;
                        else if(played>=C.FormBase) flag=NightKit.FormFlag;
                        h.Drawn=played+1;
                        Fire(starter,played,flag,h.To);
                        if(playSlot==1) lastWeapon=starter;
                        QueueMix(starter,h);
                        QueueBonus(starter,h);
                        QueueHabit(h);
                        QueueCase(h);
                        Card(starter,root.To,played);
                        if(lastCard && playSlot==1) TransferWeapon(h);
                        QueueRescue(h);
                    }
                    if(partner>=0) { QueueCase(h); Duet(); }
                }
                AfterDirect(h);
                // Closing time. A full boss action also bills one randomly chosen
                // employee. The ticket roll replaces the very first final action.
                if(primary && starter==Foe && n.Boss && current.Code!=C.Launch)
                    Hit(Foe,Ally(),-n.Surcharge,C.Fare);
                if(primary) {
                    priority=1;
                    Deliver(starter);
                    AfterAction();
                }
                priority=2;
                Reactions(h);
                RivalResponse(h);
                if(primary && starter>=0 && partner<0) {
                    QueueDrink(h);
                    QueueDodge(h);
                    QueueKick(h);
                }
                if(!primary && n.Charms && n.Boss) QueueCharm(h);
            }
            if(primary) ObserveFirst(h);
            RecordHit(h,primary);
            return h;
        }

        void RecordHit(Impact h,bool primary)
        {
            if(h.Delta!=0) recent=new Record(h);
            if(h.Delta>0) {
                latestHeal=recent;
                if(h.To>=0) latestPlayerHeal=recent;
            } else if(h.Delta<0) {
                if(h.To>=0) {
                    latestPlayerHurt=recent;
                    if(h.From>=0) { lastBad[1]=lastBad[0]; lastBad[0]=recent; }
                }
                sideLoss[SideOf(h.To)]=-h.Delta;
                lastDamage[SideOf(h.From)]=recent;
                latestHurt=recent;
            }
            if(!primary) return;
            P(starter).Basic=root;
            previous[2]=previous[1]; previous[1]=previous[0]; previous[0]=root;
            if(starter>=0) heroBasic=root;
            if(root.Delta<maxBlow.Delta) maxBlow=root;
            if(partner>=0) { lastStar=starter; lastPartner=partner; duetTarget=h.To; }
        }

        int RandomReady(int code,int except=None)
        {
            int mask=0;
            for(int i=0;i<Count;i++) if(i!=except && Ready(i,code)) mask|=Bit(i);
            return Choose(mask);
        }
        Record FriendPhoto(int me)
        {
            Record best=default;
            for(int i=0;i<Count;i++)
                if(i!=me && P(i).Basic.Roll>best.Roll) best=P(i).Basic;
            return best.Known?best:root;
        }
    }
}

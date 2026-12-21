using System;
using C=Sillyeok.NightCatalog;
using J=Sillyeok.NightTandem;
using D=Sillyeok.NightBonus;
using X=Sillyeok.NightRescue;
using F=Sillyeok.NightFizz;
using Q=Sillyeok.NightCharm;
using Z=Sillyeok.NightDodge;
using K=Sillyeok.NightKick;
using T=Sillyeok.NightTune;

namespace Sillyeok
{
    // A signed contact in a settled district. Keep game characters, never
    // network names, seat numbers, room codes or an entire combat snapshot.
    [Serializable]
    public struct CrewMemory
    {
        public const int Pair=6, Parcel=7, Rescue=8, Refill=9, Charm=10, Dodge=11, Kick=12, Tune=13, Sections=14;
        public const int Mine=1, Others=2;
        public int SeenBy, Outcomes, Weapons, Weapon, Result, Stage, Owner, Other, To, Raw, Delta, Aid, Spill;
        // Refill: lost healing and meter change. Charm: fare and previous win.
        // Dodge: actual first contact and total shields awarded.
        public int Trigger, Extra;
        // Later rides preserve their exact cause. For a shoe, Start is the
        // one-based unit that fell and Trigger the damage of that hit.
        // For a machine they are the original target hero and signed power.
        public int Turn, Start;
        public bool Seen => SeenBy!=0;
        public bool Self => (SeenBy&Mine)!=0;
        public bool Peer => (SeenBy&Others)!=0;
        public int Zone => Stage/4;
        public int MainChange => Delta+Spill;
        public int Net => Delta+Aid;
        public static int Slots(int tab) => tab==Pair?J.Count:tab==Parcel?D.Count:tab==Rescue?X.Count/4:
            tab==Refill?F.Count:tab==Charm?Q.Count:tab==Dodge?Z.Count:tab==Kick?K.Count:tab==Tune?T.Count/4:0;
        public static int Faces(int tab) => tab==Pair?J.Results:tab==Parcel?D.Weights.Length:tab==Rescue?X.Weights.Length:
            tab==Refill?F.Weights.Length:tab==Charm?Q.Win.Length:tab==Kick?K.Outcomes:tab==Tune?T.Outcomes:Z.Paired.Length;
        public static int FirstLeg(int tab) => tab==Pair?1:tab==Parcel?3:tab==Rescue?X.FirstLeg:
            tab==Refill?0:tab==Charm?1:tab==Kick?K.FirstLeg:tab==Tune?T.FirstLeg:Z.FirstLeg;
        static int EndLeg(int tab) => tab==Refill?F.Legs:tab==Dodge?Z.FirstLeg+Z.Legs:6;
        public static bool HasPartner(int tab) => tab==Pair || tab==Rescue || tab==Dodge || tab==Tune;
        public static bool IsBoss(int tab) => tab==Parcel || tab==Charm || tab==Tune;
        // Earlier collections rank by the categories defined in their
        // journals. Shoes and tools are ranked by the department's actual
        // chance. E.g. a hat job can be rarer than a crew repair or vice versa.
        static int Priority(int tab,int slot,int weapon,int result) =>
            tab==Kick?-K.Weight(slot,result):tab==Tune?-T.Weight(slot*4+weapon,result):Math.Min(result,Faces(tab)-2);
        static int Hero(Frame s,int i) => i<0?-1:s.Players[i].Hero;

        internal void Add(Frame s,int seat,int tab,int key,int owner,int other,int result,int weapon,
            int unit,int to,int raw,int delta,int aid,int spill,int trigger=0,int extra=0,int turn=0,int start=0,int slot=0)
        {
            // The mate performs the duet. A rescue's starter caused the
            // accident but didn't perform the rescue. Only credit its owner.
            bool mine=seat==owner || (tab==Pair || tab==Dodge || tab==Tune) && seat==other;
            int prior=Priority(tab,slot,Weapon,Result),next=Priority(tab,slot,weapon,result);
            bool keep=Seen && (prior!=next?prior>next:Math.Abs(Net)>Math.Abs(delta+aid));
            SeenBy|=mine?Mine:Others;
            Outcomes|=1<<result;
            if(tab==Rescue || tab==Charm || tab==Tune) Weapons|=1<<weapon;
            if(keep) return;
            Weapon=weapon;
            Result=result;
            int stage=s.Night.Zones[key/4]*4+key%4;
            Stage=unit>0?NightState.StreetArt(stage,unit-1):stage;
            Owner=Hero(s,owner); Other=Hero(s,other); To=Hero(s,to);
            Raw=raw; Delta=delta; Aid=aid; Spill=spill; Trigger=trigger; Extra=extra; Turn=turn; Start=start;
        }

        bool ValidFinish(int tab,int slot)
        {
            if(Turn<1 || Turn>12000 || Extra< -5 || Extra>5) return false;
            // When several departments share a slot, do not invent an
            // outcome-to-department pairing for contacts we did not keep.
            int best=Priority(tab,slot,Weapon,Result);
            int possible=0;
            int branches=tab==Kick?1:Weapons;
            for(int result=0;result<Faces(tab);result++) {
                if((Outcomes&(1<<result))==0) continue;
                int match=0;
                for(int i=0;i<4;i++)
                    if((branches&(1<<i))!=0 && Priority(tab,slot,i,result)<=best) match|=1<<i;
                if(match==0) return false;
                possible|=match;
            }
            if(possible!=branches) return false;
            if(tab==Kick) {
                if(Start<1 || Start>6 || Trigger<1 || Trigger>80) return false;
                // The amount is independent of which actor is next.
                K.Shoot(slot,Result,0,4,Turn,Start,Trigger,out _,out int expected);
                return Raw==expected && (Extra==0 || Math.Sign(Extra)==K.Meter(slot,Result));
            }
            int id=slot*4+Weapon;
            if(Start< -1 || Start>3 || (T.Device(id)==4?Trigger!=4 && Trigger!=-4:
                Trigger!=2 && (Trigger!=-2 || T.Device(id)==0))) return false;
            T.Apply(id,Result,Owner,Other,Turn,Start,Trigger,out _,out int power,out int charge);
            return Raw==power && (Extra==0 || Math.Sign(Extra)==Math.Sign(charge) && Math.Abs(Extra)<=Math.Abs(charge));
        }

        internal bool Valid(int tab,int slot)
        {
            if(!Seen) return (Outcomes|Weapons|Weapon|Result|Stage|Owner|Other|To|Raw|Delta|Aid|Spill|Trigger|Extra|Turn|Start)==0;
            if((uint)SeenBy>3 || (uint)Result>=Faces(tab) || (uint)Outcomes>=1<<Faces(tab) ||
                (Outcomes&(1<<Result))==0 || tab<Kick && Result<Faces(tab)-2 && Outcomes>=2<<Result ||
                (uint)Stage>=120 || Zone/5<FirstLeg(tab) || Zone/5>=EndLeg(tab) || (Stage%4==3)!=IsBoss(tab) ||
                (uint)Owner>=4 || (HasPartner(tab)?(uint)Other>=4 || Owner==Other:Other!=-1) ||
                To< -1 || To>=4 || Raw==0 || Raw< -154 || Raw>154 || Delta< -80 || Delta>80 ||
                (uint)Spill>5 || Spill>0 && (IsBoss(tab) || To>=0 || Delta>= -Spill) ||
                (uint)Aid>3 || Aid>0 && (To<0 || Delta>0)) return false;
            if(tab==Rescue || tab==Charm || tab==Tune) {
                int options=tab==Charm?Q.Rings:4;
                if((uint)Weapons>=1<<options || (uint)Weapon>=options || (Weapons&(1<<Weapon))==0) return false;
            } else if((Weapons|Weapon)!=0) return false;
            if(tab==Kick || tab==Tune) return ValidFinish(tab,slot);
            if(Turn!=0 || Start!=0) return false;
            if(tab==Refill) {
                if(Trigger<1 || Trigger>512 || Extra< -5 || Extra>5) return false;
                if(Result==F.Fountain) return Raw==99 && Extra>=0;
                if(Result==F.Rupture) return Raw==-99 && Extra<=0;
                if(Result==F.Ice) return Raw==-1 && (uint)Extra<=2;
                return Math.Abs(Raw)<=(Result==F.Lid && F.Cup(slot)==0?32:16);
            }
            if(tab==Charm) {
                if(Trigger<1 || Trigger>=80 || (uint)Extra>1 || Zone/5!=slot/5+1) return false;
                if(Result==Q.Refund) return Raw==Trigger;
                if(Result==Q.Giant) return Raw==-3*Math.Min(Q.MaxFee,Trigger);
                if(Result>=Q.Dismiss) return Raw==-99;
                return Math.Abs(Raw)<=32;
            }
            if(tab==Dodge) {
                // Shield sharing can raise Bench above two per player.
                // The cap is four on each actual recipient, as in ValidDodges.
                int cap=Result==Z.Meteor?4:Z.Guard(Result)>0?16:0;
                if(Trigger< -80 || Trigger>80 || (uint)Extra>cap) return false;
                if(Result==Z.Moon) return Raw==99;
                if(Result==Z.Meteor) return Raw==-99;
                return Math.Abs(Raw)<=13 && (Result!=Z.Ref || Raw<0) && (Result!=Z.Bench || Raw>0);
            }
            if((Trigger|Extra)!=0) return false;
            if(tab==Pair) {
                if(Result==J.Payday) return Raw==J.Emergency || Raw==2*J.Emergency;
                if(Result==J.Prop) return Raw==-J.Emergency;
                return Raw>= -24 && Raw<=48;
            }
            if(tab==Parcel) {
                if(Result==D.Sellout) return Raw==-D.Grand;
                if(Result==D.Refund) return Raw==D.Grand;
                return Math.Abs(Raw)<=(Result==D.Wholesale?50:10);
            }
            if(Result==X.Approved) return Raw==X.Cost;
            if(Result==X.Deducted) return Raw==-X.Cost;
            return Math.Abs(Raw)<=24;
        }
    }

    public sealed partial class NightFindings
    {
        public CrewMemory[] Duets,Parcels,Rescues;
        public CrewMemory[] Refills,Charms,Dodges;
        public CrewMemory[] Kicks=Array.Empty<CrewMemory>(),Tunes=Array.Empty<CrewMemory>();
        internal void ResetExtras()
        {
            Refills=Charms=Dodges=Kicks=Tunes=Array.Empty<CrewMemory>();
            Contacts=Array.Empty<int>();
        }
        internal void ResetCrew()
        {
            Duets=Parcels=Rescues=Array.Empty<CrewMemory>();
            ResetExtras();
        }
        CrewMemory[] Section(int tab) => tab==CrewMemory.Pair?Duets:tab==CrewMemory.Parcel?Parcels:
            tab==CrewMemory.Rescue?Rescues:tab==CrewMemory.Refill?Refills:tab==CrewMemory.Charm?Charms:
            tab==CrewMemory.Dodge?Dodges:tab==CrewMemory.Kick?Kicks:tab==CrewMemory.Tune?Tunes:Array.Empty<CrewMemory>();
        public CrewMemory Crew(int tab,int id)
        {
            var section=Section(tab);
            return (uint)id<section.Length?section[id]:default;
        }
        public int CrewCount(int tab,int role=0)
        {
            int count=0;
            foreach(var a in Section(tab)) if(a.Seen && (a.SeenBy&role)==role) count++;
            return count;
        }
        public int CrewTotal => CrewCount(CrewMemory.Pair)+CrewCount(CrewMemory.Parcel)+CrewCount(CrewMemory.Rescue);
        public int ExtraTotal => CrewCount(CrewMemory.Refill)+CrewCount(CrewMemory.Charm)+CrewCount(CrewMemory.Dodge);
        public int LateTotal => CrewCount(CrewMemory.Kick)+CrewCount(CrewMemory.Tune);
        public int KickKinds(bool shoes)
        {
            int bits=0;
            for(int i=0;i<Kicks.Length;i++) if(Kicks[i].Seen) bits|=1<<(shoes?K.Shoe(i):K.Dept(i));
            return C.Bits(bits);
        }
        public int RepairTeams {
            get {
                int count=0;
                foreach(var a in Tunes) count+=C.Bits(a.Weapons);
                return count;
            }
        }
        public int AllDepartments {
            get {
                int count=0;
                foreach(var a in Tunes) if(a.Weapons==15) count++;
                return count;
            }
        }
        public int Machines {
            get {
                int bits=0;
                for(int i=0;i<Tunes.Length;i++) if(Tunes[i].Seen) bits|=1<<T.Device(i*4);
                return C.Bits(bits);
            }
        }
        public int Clasps {
            get {
                int total=0;
                foreach(var a in Charms) total+=C.Bits(a.Weapons);
                return total;
            }
        }
        public int CrewEndings(int tab,int outcome)
        {
            int count=0;
            foreach(var a in Section(tab)) if((a.Outcomes&(1<<outcome))!=0) count++;
            return count;
        }
        public int ParcelPlaces {
            get {
                int places=0;
                for(int i=0;i<Parcels.Length;i++) if(Parcels[i].Seen) places|=1<<D.Place(i);
                return C.Bits(places);
            }
        }
        public int Departments {
            get {
                int mask=0;
                foreach(var a in Rescues) mask|=a.Weapons;
                return C.Bits(mask);
            }
        }
        public int Dispatches {
            get {
                int count=0;
                foreach(var a in Rescues) count+=C.Bits(a.Weapons);
                return count;
            }
        }
        bool CrewValid(int shifts,int completed)
        {
            if(Contacts==null || Contacts.Length!=0) return false;
            for(int tab=CrewMemory.Pair;tab<CrewMemory.Sections;tab++) {
                var records=Section(tab);
                if(records==null || records.Length!=0 && records.Length!=CrewMemory.Slots(tab)) return false;
                int minimum=0;
                for(int slot=0;slot<records.Length;slot++) {
                    var a=records[slot];
                    if(!a.Valid(tab,slot)) return false;
                    minimum+=Math.Max(C.Bits(a.SeenBy),Math.Max(C.Bits(a.Outcomes),C.Bits(a.Weapons)));
                }
                // At most one of each act per district. Incomplete runs have
                // at most five paid districts, never six. They can be older
                // than the rotating receipt list.
                int skip=CrewMemory.FirstLeg(tab),remaining=shifts-6*completed;
                int possible=(6-skip)*completed+(5-skip)*(remaining/5)+Math.Max(0,remaining%5-skip);
                // Short runs could restart immediately after either eligible street.
                if(tab==CrewMemory.Refill) possible=F.Legs*completed+remaining;
                if(tab==CrewMemory.Dodge) possible=Z.Legs*completed+Z.Legs*(remaining/4)+Math.Max(0,remaining%4-skip);
                if(minimum>possible) return false;
            }
            return true;
        }

        void RecordCrew(Frame s,int seat,int paid)
        {
            var n=s.Night;
            // Each signed leg is applied once, including after a late reconnect.
            if(n.Kicks) foreach(var a in n.KickLog) if(a.Leg>=paid && a.Leg<n.Settled) {
                if(Kicks.Length==0) Kicks=new CrewMemory[K.Count];
                Kicks[a.Id].Add(s,seat,CrewMemory.Kick,a.Key,a.Owner,-1,a.Result,0,
                    a.Unit,a.To,a.Raw,a.Delta,a.Aid,a.Spill,a.Hit,a.Charge,a.Turn,a.Fallen,a.Id);
            }
            if(n.Tunes) foreach(var a in n.TuneLog) if(a.Leg>=paid && a.Leg<n.Settled) {
                if(Tunes.Length==0) Tunes=new CrewMemory[T.Count/4];
                int slot=a.Id/4;
                Tunes[slot].Add(s,seat,CrewMemory.Tune,a.Key,a.Owner,a.Mate,a.Result,T.Dept(a.Id),
                    0,a.To,a.Raw,a.Delta,a.Aid,0,a.Power,a.Charge,a.Turn,a.Input<0?-1:s.Players[a.Input].Hero,slot);
            }
            if(n.Drinks) foreach(var a in n.FizzLog) if(a.Leg>=paid && a.Leg<n.Settled) {
                if(Refills.Length==0) Refills=new CrewMemory[F.Count];
                Refills[a.Id].Add(s,seat,CrewMemory.Refill,a.Key,a.Owner,-1,a.Result,0,
                    a.Unit,a.To,a.Raw,a.Delta,a.Aid,a.Spill,a.Waste,a.Gain);
            }
            if(n.Charms) foreach(var a in n.CharmLog) if(a.Leg>=paid && a.Leg<n.Settled) {
                if(Charms.Length==0) Charms=new CrewMemory[Q.Count];
                Charms[a.Zone].Add(s,seat,CrewMemory.Charm,a.Key,a.Owner,-1,a.Result,a.Ring,
                    0,a.To,a.Raw,a.Delta,a.Aid,0,a.Fee,n.WinnerAt(a.Key-4));
            }
            if(n.Dodges) foreach(var a in n.DodgeLog) if(a.Leg>=paid && a.Leg<n.Settled) {
                if(Dodges.Length==0) Dodges=new CrewMemory[Z.Count];
                Dodges[a.Id].Add(s,seat,CrewMemory.Dodge,a.Key,a.Owner,a.Pitcher,a.Result,0,
                    a.Unit,a.To,a.Raw,a.Delta,a.Aid,a.Spill,a.Change,a.ShieldGain);
            }
            if(n.Tandems) foreach(var a in n.PairLog) if(a.Leg>=paid && a.Leg<n.Settled) {
                if(Duets.Length==0) Duets=new CrewMemory[J.Count];
                Duets[a.Id].Add(s,seat,CrewMemory.Pair,a.Key,a.Lead,a.Mate,a.Result,0,
                    a.Unit,a.To,a.Raw,a.Delta,a.Aid,a.Spill);
            }
            if(n.Bonuses) foreach(var a in n.BonusLog) if(a.Leg>=paid && a.Leg<n.Settled) {
                if(Parcels.Length==0) Parcels=new CrewMemory[D.Count];
                Parcels[a.Id].Add(s,seat,CrewMemory.Parcel,a.Key,a.Owner,-1,a.Result,0,
                    0,a.To,a.Raw,a.Delta,a.Aid,0);
            }
            if(n.Rescues) foreach(var a in n.RescueLog) if(a.Leg>=paid && a.Leg<n.Settled) {
                if(Rescues.Length==0) Rescues=new CrewMemory[X.Count/4];
                Rescues[X.Suit(a.Id)].Add(s,seat,CrewMemory.Rescue,a.Key,a.Owner,a.Starter,a.Result,X.Dept(a.Id),
                    a.Unit,a.To,a.Raw,a.Delta,a.Aid,a.Spill);
            }
        }
    }
}

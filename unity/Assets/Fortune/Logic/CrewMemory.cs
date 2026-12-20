using System;
using C=Sillyeok.NightCatalog;
using J=Sillyeok.NightTandem;
using D=Sillyeok.NightBonus;
using X=Sillyeok.NightRescue;

namespace Sillyeok
{
    // A signed contact in a settled district. Keep game characters, never
    // network names, seat numbers, room codes or an entire combat snapshot.
    [Serializable]
    public struct CrewMemory
    {
        public const int Pair=6, Parcel=7, Rescue=8, Mine=1, Others=2;
        public int SeenBy, Outcomes, Weapons, Weapon, Result, Stage, Owner, Other, To, Raw, Delta, Aid, Spill;
        public bool Seen => SeenBy!=0;
        public bool Self => (SeenBy&Mine)!=0;
        public bool Peer => (SeenBy&Others)!=0;
        public int Zone => Stage/4;
        public int MainChange => Delta+Spill;
        public int Net => Delta+Aid;
        public static int Slots(int tab) => tab==Pair?J.Count:tab==Parcel?D.Count:tab==Rescue?X.Count/4:0;
        public static int Faces(int tab) => tab==Pair?J.Results:tab==Parcel?D.Weights.Length:X.Weights.Length;
        public static int FirstLeg(int tab) => tab==Pair?1:tab==Parcel?3:X.FirstLeg;
        static int Rarity(int tab,int result) => Math.Min(result,Faces(tab)-2);
        static int Hero(Frame s,int i) => i<0?-1:s.Players[i].Hero;

        internal void Add(Frame s,int seat,int tab,int key,int owner,int other,int result,int weapon,
            int unit,int to,int raw,int delta,int aid,int spill)
        {
            // The mate performs the duet. A rescue's starter caused the
            // accident but didn't perform the rescue. Only credit its owner.
            bool mine=seat==owner || tab==Pair && seat==other;
            bool keep=Seen && (Rarity(tab,Result)!=Rarity(tab,result)?Rarity(tab,Result)>Rarity(tab,result):
                Math.Abs(Net)>Math.Abs(delta+aid));
            SeenBy|=mine?Mine:Others;
            Outcomes|=1<<result;
            if(tab==Rescue) Weapons|=1<<weapon;
            if(keep) return;
            Weapon=weapon;
            Result=result;
            int stage=s.Night.Zones[key/4]*4+key%4;
            Stage=unit>0?NightState.StreetArt(stage,unit-1):stage;
            Owner=Hero(s,owner); Other=Hero(s,other); To=Hero(s,to);
            Raw=raw; Delta=delta; Aid=aid; Spill=spill;
        }

        internal bool Valid(int tab)
        {
            if(!Seen) return (Outcomes|Weapons|Weapon|Result|Stage|Owner|Other|To|Raw|Delta|Aid|Spill)==0;
            if((uint)SeenBy>3 || (uint)Result>=Faces(tab) || (uint)Outcomes>=1<<Faces(tab) ||
                (Outcomes&(1<<Result))==0 || Result<Faces(tab)-2 && Outcomes>=2<<Result ||
                (uint)Stage>=120 || Zone/5<FirstLeg(tab) || (Stage%4==3)!=(tab==Parcel) ||
                (uint)Owner>=4 || (tab==Parcel?Other!=-1:(uint)Other>=4 || Owner==Other) ||
                To< -1 || To>=4 || Raw==0 || Raw< -154 || Raw>154 || Delta< -80 || Delta>80 ||
                (uint)Spill>5 || Spill>0 && (tab==Parcel || To>=0 || Delta>= -Spill) ||
                (uint)Aid>3 || Aid>0 && (To<0 || Delta>0)) return false;
            if(tab==Rescue) {
                if((uint)Weapons>=16 || (uint)Weapon>=4 || (Weapons&(1<<Weapon))==0) return false;
            } else if((Weapons|Weapon)!=0) return false;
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
        internal void ResetCrew()
        {
            Duets=Parcels=Rescues=Array.Empty<CrewMemory>();
        }
        CrewMemory[] Section(int tab) => tab==CrewMemory.Pair?Duets:tab==CrewMemory.Parcel?Parcels:
            tab==CrewMemory.Rescue?Rescues:Array.Empty<CrewMemory>();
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
            for(int tab=CrewMemory.Pair;tab<=CrewMemory.Rescue;tab++) {
                var records=Section(tab);
                if(records==null || records.Length!=0 && records.Length!=CrewMemory.Slots(tab)) return false;
                int minimum=0;
                foreach(var a in records) {
                    if(!a.Valid(tab)) return false;
                    minimum+=Math.Max(C.Bits(a.SeenBy),Math.Max(C.Bits(a.Outcomes),C.Bits(a.Weapons)));
                }
                // At most one of each act per district. Incomplete runs have
                // at most five paid districts, never six. They can be older
                // than the rotating receipt list.
                int skip=CrewMemory.FirstLeg(tab),remaining=shifts-6*completed;
                int possible=(6-skip)*completed+(5-skip)*(remaining/5)+Math.Max(0,remaining%5-skip);
                if(minimum>possible) return false;
            }
            return true;
        }

        void RecordCrew(Frame s,int seat,int paid)
        {
            var n=s.Night;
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

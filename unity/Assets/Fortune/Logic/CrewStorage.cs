using System;
using M=Sillyeok.CrewMemory;

namespace Sillyeok
{
    public sealed partial class NightFindings
    {
        // v8 disk layout. The six section lengths and their rows replace
        // repeated JSON keys. All values remain signed integers, so loading
        // cannot turn an out-of-range value into a valid flag by truncation.
        // The ordinary arrays stay readable for v7 import and in-memory copies.
        public int[] Contacts=Array.Empty<int>();
        const int Fields=15, Tables=M.Sections-M.Pair;

        internal NightFindings StorageCopy()
        {
            var copy=(NightFindings)MemberwiseClone();
            copy.ResetCrew();
            int length=Tables;
            for(int tab=M.Pair;tab<M.Sections;tab++) length+=Section(tab).Length*Fields;
            var rows=copy.Contacts=new int[length];
            int k=Tables;
            for(int tab=M.Pair;tab<M.Sections;tab++) {
                var records=Section(tab);
                rows[tab-M.Pair]=records.Length;
                foreach(var a in records) {
                    rows[k++]=a.SeenBy; rows[k++]=a.Outcomes; rows[k++]=a.Weapons; rows[k++]=a.Weapon;
                    rows[k++]=a.Result; rows[k++]=a.Stage; rows[k++]=a.Owner; rows[k++]=a.Other;
                    rows[k++]=a.To; rows[k++]=a.Raw; rows[k++]=a.Delta; rows[k++]=a.Aid;
                    rows[k++]=a.Spill; rows[k++]=a.Trigger; rows[k++]=a.Extra;
                }
            }
            return copy;
        }

        internal bool RestoreCrew()
        {
            var rows=Contacts;
            if(rows==null || rows.Length<Tables) return false;
            // Check every length against the catalog before allocating.
            int length=Tables;
            for(int tab=M.Pair;tab<M.Sections;tab++) {
                int count=rows[tab-M.Pair];
                if(Section(tab)?.Length!=0 || count!=0 && count!=M.Slots(tab)) return false;
                length+=count*Fields;
            }
            if(rows.Length!=length) return false;
            int k=Tables;
            CrewMemory[] Read(int tab) {
                int count=rows[tab-M.Pair];
                if(count==0) return Array.Empty<M>();
                var records=new M[count];
                for(int i=0;i<count;i++) records[i]=new M {
                    SeenBy=rows[k++], Outcomes=rows[k++], Weapons=rows[k++], Weapon=rows[k++],
                    Result=rows[k++], Stage=rows[k++], Owner=rows[k++], Other=rows[k++],
                    To=rows[k++], Raw=rows[k++], Delta=rows[k++], Aid=rows[k++],
                    Spill=rows[k++], Trigger=rows[k++], Extra=rows[k++]
                };
                return records;
            }
            Duets=Read(M.Pair);
            Parcels=Read(M.Parcel);
            Rescues=Read(M.Rescue);
            Refills=Read(M.Refill);
            Charms=Read(M.Charm);
            Dodges=Read(M.Dodge);
            Contacts=Array.Empty<int>();
            return true;
        }
    }
}

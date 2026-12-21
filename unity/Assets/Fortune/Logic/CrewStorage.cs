using System;
using M=Sillyeok.CrewMemory;

namespace Sillyeok
{
    public sealed partial class NightFindings
    {
        // v8 used six lengths followed by 15 integers per contact.
        // v9 adds two tables with turn and origin, and a final table of
        // ribbons. Keeping the signed values but sharing their field names
        // leaves room for a full journal inside the 32 KiB archive.
        public int[] Contacts=Array.Empty<int>();
        const int Fields=15, RibbonFields=13, Tables=M.Sections-M.Pair;
        static int Width(int tab) => tab<M.Kick?Fields:Fields+2;

        internal NightFindings StorageCopy()
        {
            var copy=(NightFindings)MemberwiseClone();
            copy.ResetCrew();
            copy.Ribbons=Array.Empty<RibbonMemory>();
            int length=Tables+1+Ribbons.Length*RibbonFields;
            for(int tab=M.Pair;tab<M.Sections;tab++) length+=Section(tab).Length*Width(tab);
            var rows=copy.Contacts=new int[length];
            int k=Tables+1;
            for(int tab=M.Pair;tab<M.Sections;tab++) {
                var records=Section(tab);
                rows[tab-M.Pair]=records.Length;
                foreach(var a in records) {
                    rows[k++]=a.SeenBy; rows[k++]=a.Outcomes; rows[k++]=a.Weapons; rows[k++]=a.Weapon;
                    rows[k++]=a.Result; rows[k++]=a.Stage; rows[k++]=a.Owner; rows[k++]=a.Other;
                    rows[k++]=a.To; rows[k++]=a.Raw; rows[k++]=a.Delta; rows[k++]=a.Aid;
                    rows[k++]=a.Spill; rows[k++]=a.Trigger; rows[k++]=a.Extra;
                    if(tab>=M.Kick) { rows[k++]=a.Turn; rows[k++]=a.Start; }
                }
            }
            rows[Tables]=Ribbons.Length;
            foreach(var a in Ribbons) {
                rows[k++]=a.SeenBy; rows[k++]=a.Outcomes; rows[k++]=a.Result;
                rows[k++]=a.Receiver; rows[k++]=a.Giver; rows[k++]=a.Zone; rows[k++]=a.Gift;
                rows[k++]=a.Raw; rows[k++]=a.Aim; rows[k++]=a.To;
                rows[k++]=a.Delta; rows[k++]=a.Route; rows[k++]=a.Bonus?1:0;
            }
            return copy;
        }

        internal bool RestoreCrew(bool legacy)
        {
            var rows=Contacts;
            int end=legacy?M.Kick:M.Sections,header=legacy?M.Kick-M.Pair:Tables+1;
            if(rows==null || rows.Length<header) return false;
            int length=header;
            for(int tab=M.Pair;tab<end;tab++) {
                int count=rows[tab-M.Pair];
                if(Section(tab)?.Length!=0 || count!=0 && count!=M.Slots(tab)) return false;
                length+=count*Width(tab);
            }
            if(legacy) {
                if(Kicks?.Length>0 || Tunes?.Length>0) return false;
            } else {
                if(Ribbons?.Length!=0 || rows[Tables]!=0 && rows[Tables]!=NightRibbon.Count) return false;
                length+=rows[Tables]*RibbonFields;
            }
            if(rows.Length!=length) return false;
            int k=header;
            CrewMemory[] Read(int tab) {
                if(tab>=end) return Array.Empty<M>();
                int count=rows[tab-M.Pair];
                if(count==0) return Array.Empty<M>();
                var records=new M[count];
                for(int i=0;i<count;i++) records[i]=new M {
                    SeenBy=rows[k++], Outcomes=rows[k++], Weapons=rows[k++], Weapon=rows[k++],
                    Result=rows[k++], Stage=rows[k++], Owner=rows[k++], Other=rows[k++],
                    To=rows[k++], Raw=rows[k++], Delta=rows[k++], Aid=rows[k++],
                    Spill=rows[k++], Trigger=rows[k++], Extra=rows[k++],
                    Turn=tab>=M.Kick?rows[k++]:0, Start=tab>=M.Kick?rows[k++]:0
                };
                return records;
            }
            Duets=Read(M.Pair);
            Parcels=Read(M.Parcel);
            Rescues=Read(M.Rescue);
            Refills=Read(M.Refill);
            Charms=Read(M.Charm);
            Dodges=Read(M.Dodge);
            Kicks=Read(M.Kick);
            Tunes=Read(M.Tune);
            if(!legacy) {
                Ribbons=new RibbonMemory[rows[Tables]];
                for(int i=0;i<Ribbons.Length;i++) {
                    if((uint)rows[k+RibbonFields-1]>1) return false;
                    Ribbons[i]=new RibbonMemory {
                        SeenBy=rows[k++], Outcomes=rows[k++], Result=rows[k++],
                        Receiver=rows[k++], Giver=rows[k++], Zone=rows[k++], Gift=rows[k++],
                        Raw=rows[k++], Aim=rows[k++], To=rows[k++],
                        Delta=rows[k++], Route=rows[k++], Bonus=rows[k++]==1
                    };
                }
            }
            Contacts=Array.Empty<int>();
            return true;
        }
    }
}

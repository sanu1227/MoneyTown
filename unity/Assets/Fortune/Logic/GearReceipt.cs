using C=Sillyeok.NightCatalog;

namespace Sillyeok
{
    // A receipt reads existing evidence only. A fired bit means "at least
    // once during the run"; it cannot tell us how many times, or how much.
    internal readonly struct GearReceipt
    {
        internal readonly int Owned,Active,Slot,Item,Column,Amount;
        internal bool HasHit => Column>=0;

        // A secret recipe and a transformed skill can both use the same
        // slot. Count the slot once without saying its base skill fired.
        internal static int Played(NightKit kit,int slot)
        {
            if((uint)slot>=C.Slots || kit.Items[slot]<0) return -1;
            if(slot==3 && (kit.Fired&NightRecipe.Flag)!=0) {
                int recipe=NightRecipe.Id(kit);
                if(recipe>=0) return NightRecipe.Start+recipe;
            }
            if((kit.Fired&NightKit.FormFlag)!=0 && slot==kit.FormSlot) return C.FormBase+kit.Form;
            return kit.FiredSlot(slot)?kit.Items[slot]:-1;
        }

        static int SlotOf(NightKit kit,int item)
        {
            if(item<0) return -1;
            if(item<C.FormBase) {
                int slot=kit.Slot(item);
                return slot>=0 && kit.FiredSlot(slot)?slot:-1;
            }
            if(item<C.SuitBase)
                return kit.Form==item-C.FormBase && (kit.Fired&NightKit.FormFlag)!=0?kit.FormSlot:-1;
            if(NightRecipe.Is(item) && NightRecipe.Id(kit)==item-NightRecipe.Start &&
                (kit.Fired&NightRecipe.Flag)!=0) return 3;
            return -1;
        }

        internal GearReceipt(NightState trip,int seat)
        {
            var kit=trip.Kits[seat];
            Owned=Active=Amount=0;
            Slot=Item=Column=-1;
            for(int i=0;i<C.Slots;i++) {
                if(kit.Items[i]<0) continue;
                Owned++;
                int code=Played(kit,i);
                if(code<0) continue;
                Active++;
                // No matched hit yet. Prefer a transformed skill, then
                // the gift or ultimate over an ordinary piece of equipment.
                if(Slot>=0 && (Item>=C.FormBase || code<C.FormBase && i<10)) continue;
                Slot=i;
                Item=code;
            }
            if(Active==0) return;
            for(int col=0;col<NightHighlight.Columns;col++) {
                var h=trip.Highlight(seat,col);
                if(!h.Seen || h.Before || h.Source<=0 || h.Value<=Amount ||
                    h.Partner!=0 || h.Combo!=0 || h.Tape!=0 || h.Ride!=0) continue;
                int source=SlotOf(kit,h.Source-1);
                if(source<0) continue;
                Slot=source;
                Item=h.Source-1;
                Column=col;
                Amount=h.Value;
            }
        }
    }
}

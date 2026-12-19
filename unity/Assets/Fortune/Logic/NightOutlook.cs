using C=Sillyeok.NightCatalog;

namespace Sillyeok
{
    // Conditional build odds from the visible slots only. Each unknown draw has
    // 70 tickets. The result concerns assembly, not whether an effect will fire.
    public readonly struct NightOutlook
    {
        public readonly int Form, Pair, Triple, Denominator, Next;
        public int Mixed => Denominator-Pair;
        public const int Tickets=70;
        public NightOutlook(NightKit kit)
        {
            Next=-1;
            for(int i=0;i<C.Slots;i++) if(kit.Items[i]<0 &&
                (Next<0 || C.RewardAt(i)<C.RewardAt(Next))) Next=i;
            Form=kit.Form>=0?Tickets:kit.Items[3]>=0?0:
                kit.Weight(kit.Weapon)+kit.Weight(C.Partners[kit.Weapon]);
            int head=kit.Items[7],coat=kit.Items[8];
            if(kit.Items[9]>=0) {
                Denominator=1;
                Pair=kit.Pieces>=2?1:0;
                Triple=kit.Pieces==3?1:0;
            } else if(coat>=0) {
                Denominator=Tickets;
                int weight=kit.Weight(head/14);
                bool same=head/14==coat/14;
                Pair=same?Tickets:weight+kit.Weight(coat/14);
                Triple=same?weight:0;
            } else {
                int square=0,cube=0;
                for(int i=0;i<C.Families;i++) {
                    int w=kit.Weight(i);
                    square+=w*w;
                    cube+=w*w*w;
                }
                if(head>=0) {
                    Denominator=Tickets*Tickets;
                    int w=kit.Weight(head/14);
                    Triple=w*w;
                    Pair=2*Tickets*w+square-2*Triple;
                } else {
                    Denominator=Tickets*Tickets*Tickets;
                    Triple=cube;
                    Pair=3*Tickets*square-2*Triple;
                }
            }
        }

        public static int Remaining(NightKit k,int slot,int family)
        {
            int result=0;
            for(int i=0;i<C.Variants(slot);i++) if(!k.Has(family*14+C.Kind(slot)+i)) result++;
            return result;
        }
    }
}

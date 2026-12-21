using C=Sillyeok.NightCatalog;
using S=Sillyeok.NightScratch;

namespace Sillyeok
{
    internal sealed partial class NightCombat
    {
        DrawBag halves;
        ScratchNote scratching;
        int scratchMeter;
        internal void ScratchSeed(uint seed) => halves=new DrawBag(seed^0x712fbd3au);

        // Wait until an existing fare reaches the front. The preceding hit
        // can finish the fight or use up the fourth and last contact.
        void ArmScratch()
        {
            if(current.Code!=C.Fare || !n.HasScratch || s.Turn.Kind!=Surprise.Normal ||
                GoldTicket.Applies(s.Turn)) return;
            n.ScratchRoll=s.Roll;
            n.ScratchOwner=current.To;
            n.ScratchMate=(current.To+1+halves.Pick(Count-1))%Count;
            s.Healing=false;
        }

        void OpenScratch()
        {
            int owner=n.ScratchOwner,mate=n.ScratchMate,id=S.Id(K(owner),K(mate));
            int result=S.Draw(id,halves.Pick(S.Faces));
            scratching=new ScratchNote {
                At=s.Now,Turn=s.Turn.Number,Root=s.Roll,Order=s.Streak,Owner=owner,Mate=mate,Id=id,Result=result
            };
            S.Apply(id,result,owner,mate,Count,s.Turn.Number,out int to,out int amount,out scratchMeter);
            // The park remains the charging party. Employees receive no
            // attack credit and cannot trigger weapon actions on this fee.
            current=new Shot(Foe,to,amount,scratching.Code);
        }

        void LandScratch(Impact h)
        {
            n.ScratchRoll=n.ScratchOwner=n.ScratchMate=0;
            scratching.FromCharge=s.Charge;
            Charge(scratchMeter);
            scratching.Charge=s.Charge-scratching.FromCharge;
            scratching.Original=h.Original; scratching.To=h.To; scratching.Raw=h.Raw;
            scratching.Delta=h.Delta; scratching.Left=h.To<0?s.Enemy:s.Team;
            scratching.Aid=h.Aid; scratching.Blocked=h.Blocked; scratching.Overflow=h.Overflow;
            n.ScratchLog=new[]{scratching};
        }
    }
}

using System;
using C=Sillyeok.NightCatalog;
using T=Sillyeok.NightTune;

namespace Sillyeok
{
    internal sealed partial class NightCombat
    {
        DrawBag tunes;
        TuneNote tuning;
        int tuneMeter;
        internal void TuneSeed(uint seed) => tunes=new DrawBag(seed^0xf14f679du);

        // Duet has already rolled the ordinary device, in its usual order.
        // Mark it only after it actually reached the front of the queue.
        // A KO on the first contact cannot spend a repair.
        void ArmTune()
        {
            if(current.Code!=C.MachineBase+n.Machine || !n.HasTune || s.Streak!=1 ||
                s.Turn.Kind!=Surprise.Normal || GoldTicket.Applies(s.Turn)) return;
            n.TuneRoll=s.Roll;
            s.Healing=false;
        }
        void OpenTune()
        {
            int id=T.Id(n.Machine,K(starter),K(partner));
            int result=T.Draw(id,tunes.Pick(T.Faces));
            tuning=new TuneNote {
                Leg=n.Leg,Turn=s.Turn.Number,Root=s.Roll,At=s.Now,Owner=starter,Mate=partner,Id=id,Result=result,
                First=root.To,Sign=root.Sign,Input=current.To,Power=current.Amount
            };
            T.Apply(id,result,starter,partner,tuning.Turn,current.To,current.Amount,out int to,out int raw,out tuneMeter);
            current=new Shot(starter,to,raw,tuning.Code);
        }
        void LandTune(Impact h)
        {
            n.TuneRoll=0;
            tuning.FromCharge=s.Charge;
            Charge(tuneMeter);
            tuning.Charge=s.Charge-tuning.FromCharge;
            tuning.To=h.To; tuning.Delta=h.Delta; tuning.Original=h.Original; tuning.Raw=h.Raw;
            tuning.Left=h.To<0?s.Enemy:s.Team;
            tuning.Blocked=h.Blocked; tuning.Overflow=h.Overflow; tuning.Aid=h.Aid;
            int index=n.TuneLog.Length;
            Array.Resize(ref n.TuneLog,index+1);
            n.TuneLog[index]=tuning;
        }
    }
}

using System;
using C=Sillyeok.NightCatalog;
using B=Sillyeok.NightKick;

namespace Sillyeok
{
    internal sealed partial class NightCombat
    {
        DrawBag kick;
        internal void KickSeed(uint seed) => kick=new DrawBag(seed^0x52dc7f49u);

        // No extra strike when a weapon, a reflex or a combo already follows.
        // Never expose or even draw the landing before the shoe hits.
        void QueueKick(Impact h)
        {
            if(!n.HasKick || queue.Count!=0 || h.To>=0 || n.Mounted(h) ||
                s.Turn.Kind!=Surprise.Normal || GoldTicket.Applies(s.Turn)) return;
            var line=n.Pack.Trail[n.Pack.Trail.Count-1];
            if(!KickNote.Knockout(h,line,n.Pack)) return;
            n.KickRoll=s.Roll;
            Hit(h.From,h.From,0,B.Start+B.Id(K(h.From)));
        }
        void OpenKick()
        {
            int id=current.Code-B.Start;
            var line=n.Pack.Trail[n.Pack.Trail.Count-1];
            int result=B.Draw(id,kick.Pick(B.Faces));
            B.Shoot(id,result,starter,Count,s.Turn.Number,line.To+1,-line.MainChange(root.Delta),out int to,out int raw);
            current=new Shot(starter,to,raw,current.Code,extra:result);
        }
        void LandKick(Impact h)
        {
            n.KickRoll=0;
            int id=current.Code-B.Start,result=current.Extra,before=s.Charge;
            Charge(B.Meter(id,result)*s.Capacity);
            var trail=n.Pack.Trail;
            var first=trail[trail.Count-2];
            var last=trail[trail.Count-1];
            int index=n.KickLog.Length;
            Array.Resize(ref n.KickLog,index+1);
            n.KickLog[index]=new KickNote {
                Key=n.Key,Turn=s.Turn.Number,Root=h.Root,At=h.At,Owner=h.From,Id=id,Result=result,
                Fallen=first.To+1,Hit=-first.MainChange(root.Delta),Charge=s.Charge-before,
                Original=h.Original,Raw=h.Raw,To=h.To,Delta=h.Delta,Unit=last.To+1,Spill=C.Bits(last.Spill),
                Left=h.To<0?n.Pack.Life[last.To]:s.Team,Blocked=h.Blocked,Overflow=h.Overflow,Aid=h.Aid
            };
            Fire(h.From,current.Code,0,h.To);
        }
    }
}

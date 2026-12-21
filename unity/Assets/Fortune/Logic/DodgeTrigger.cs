using System;
using C=Sillyeok.NightCatalog;
using D=Sillyeok.NightDodge;

namespace Sillyeok
{
    internal sealed partial class NightCombat
    {
        DrawBag dodge;
        internal void DodgeSeed(uint seed) => dodge=new DrawBag(seed^0x622839a1u);

        // Leave every reserved contact in place, including normal reactions.
        // Only an otherwise finished solo action can turn into a catch.
        void QueueDodge(Impact h)
        {
            if(!n.HasBall || queue.Count!=0 || !DodgeNote.Catch(h) || n.Mounted(h) ||
                s.Turn.Kind!=Surprise.Normal || GoldTicket.Applies(s.Turn)) return;
            n.DodgeRoll=s.Roll;
            Hit(h.To,h.To,0,D.Start+D.Id(K(h.From),K(h.To)));
        }

        void OpenDodge()
        {
            int id=current.Code-D.Start, catcher=current.By;
            int result=D.Draw(dodge.Pick(D.Faces),D.Match(id));
            D.Throw(id,result,starter,catcher,Count,s.Turn.Number,root.Delta,out int to,out int raw);
            current=new Shot(catcher,to,raw,current.Code,extra:result);
        }

        int CourtShield(int result)
        {
            int points=D.Guard(result);
            if(points==0) return 0;
            int first=result==D.Meteor?Foe:0, end=first<0?0:Count;
            int gain=0;
            for(int i=first;i<end;i++) gain-=Status(i).Shield;
            for(int i=first;i<end;i++) Shield(i,points);
            for(int i=first;i<end;i++) gain+=Status(i).Shield;
            return gain;
        }

        void LandDodge(Impact h)
        {
            n.DodgeRoll=0;
            int gain=CourtShield(current.Extra);
            int index=n.DodgeLog.Length;
            var line=n.Pack.Trail[n.Pack.Trail.Count-1];
            Array.Resize(ref n.DodgeLog,index+1);
            n.DodgeLog[index]=new DodgeNote {
                Key=n.Key,Turn=s.Turn.Number,Root=h.Root,At=h.At,Owner=h.From,Pitcher=starter,
                Id=current.Code-D.Start,Result=current.Extra,Change=root.Delta,ShieldGain=gain,
                Original=h.Original,Raw=h.Raw,To=h.To,Delta=h.Delta,Unit=line.To+1,Spill=C.Bits(line.Spill),
                Left=h.To<0?n.Pack.Life[line.To]:s.Team,Blocked=h.Blocked,Overflow=h.Overflow,Aid=h.Aid
            };
            Fire(h.From,current.Code,0,h.To);
        }
    }
}

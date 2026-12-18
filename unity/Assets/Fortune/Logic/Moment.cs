using System;
using System.Collections.Generic;

namespace Sillyeok
{
    // One real chain per arena. Record only the decisions and ground positions needed to
    // re-stage it, without saving video, player names, room credentials or random seeds.
    [Serializable]
    public sealed class Moment
    {
        public int Stage,Rule,Team,Enemy,MaxEnemy;
        public List<Impact> Hits=new List<Impact>(4);
        public List<int> Feet=new List<int>(32);

        internal void Append(Frame s,Impact hit)
        {
            Stage=s.Stage;
            Rule=s.Rule;
            Team=s.Team;
            Enemy=s.Enemy;
            MaxEnemy=s.MaxEnemy;
            Hits.Add(hit);
            foreach(var p in s.Players) {
                Feet.Add(p.X);
                Feet.Add(p.Y);
            }
        }

        static int Interest(Impact h) =>
            (h.Blunder?(h.To<0?22:h.To==h.From?10:15):0)+(h.Double?9:0)+
            (h.Cause==Technique.Duet?11:Technique.IsExtra(h.Cause)?4:0)+Math.Abs(h.Delta);
        public Impact Headline {
            get {
                var best=Hits[0];
                for(int i=1;i<Hits.Count;i++) if(Interest(Hits[i])>Interest(best)) best=Hits[i];
                return best;
            }
        }
        internal int Score => Interest(Headline)+9*(Hits.Count-1)+(Team==0 || Enemy==0 ? 4:0);

        // Separate pose and HP state. The caller can scrub this frame while the relay keeps running.
        public Frame View(Fighter[] roster)
        {
            int at=Hits[Hits.Count-1].At;
            var view=new Frame {
                Phase=Phase.Replay,Now=at,Since=at,Stage=Stage,Rule=Rule,Team=Team,MaxTeam=20*roster.Length,
                Enemy=Enemy,MaxEnemy=MaxEnemy,Hits=new List<Impact>(Hits),Players=new Fighter[roster.Length]
            };
            for(int i=0;i<roster.Length;i++) view.Players[i]=new Fighter {Hero=roster[i].Hero};
            Place(view,0);
            return view;
        }

        public void Place(Frame view,int index)
        {
            int pos=index*view.Count*2;
            foreach(var p in view.Players) {
                p.X=p.StartX=Feet[pos++];
                p.Y=p.StartY=Feet[pos++];
            }
        }
    }
}

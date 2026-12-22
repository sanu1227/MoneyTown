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

        // The last turn alone can tell an immediate black ticket from a
        // timeout. Old films and earlier arenas carry no proof either way.
        public const int Timeout=-1;
        public static int Verdict(Frame s,Impact hit)
        {
            if(hit?.Cause!=Technique.Overtime || s?.Hits==null || s.Latest?.At!=hit.At ||
                s.Latest.Root!=hit.Root || s.Latest.Cause!=hit.Cause) return 0;
            int stub=s.Turn?.Stub??0;
            return BlackTicket.Ends(stub)?stub:Timeout;
        }

        // The automatic finish replay uses the last root in Frame.Hits and
        // the positions at the end of the fight. Reuse them even when the
        // highlight for that arena came from an earlier turn. No new rolls,
        // no extra replay in the room report and no mutation of its roster.
        public static Moment Finish(Frame s)
        {
            if(s==null || s.Phase!=Phase.Result || s.Turn==null || s.Night!=null ||
                s.Hits==null || s.Latest==null || s.Latest.Delta>=0 || (s.Latest.To<0)!=s.Won ||
                (uint)s.Latest.Order>=4 || s.Hits.Count<=s.Latest.Order) return null;
            int first=s.Hits.Count-1-s.Latest.Order;
            var scene=new Moment();
            for(int i=first;i<s.Hits.Count;i++) {
                var h=s.Hits[i];
                if(h==null || h.Root!=s.Latest.Root || h.Order!=i-first) return null;
                scene.Append(s,h);
            }
            return scene;
        }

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

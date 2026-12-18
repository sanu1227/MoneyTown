#if FESTIVAL_PROBE
using System;
using System.Collections.Generic;

namespace Sillyeok
{
    // Find natural examples against today's rules. Only the QA executable includes
    // this code. No seed selection, test events or time jumps in a player's game.
    static class Showcase
    {
        public static bool Apology(Frame s)
        {
            var a=s.Players[1];
            var b=s.Players[2];
            return s.Phase==Phase.Fight && a.Cheer==4 && b.Cheer==2 &&
                b.CheerAt==s.Now && b.CheerAt-a.CheerAt==4 && s.Latest!=null &&
                s.Latest.From==2 && s.Latest.To==1 && s.Latest.Delta<0;
        }

        public static uint Friends()
        {
            for(uint seed=1;seed<256;seed++) {
                var game=new PracticeRound(seed,0);
                while(game.State.Phase!=Phase.Result) {
                    game.Tick();
                    if(Apology(game.State)) return seed;
                }
            }
            throw new InvalidOperationException("No friends with a real apology");
        }

        public static uint FullCard()
        {
            for(uint seed=1;seed<4096;seed++) {
                var m=new Match(seed,0,1,2,3);
                var f=m.State;
                bool simultaneous=false;
                while(f.Phase!=Phase.Result) {
                    m.Tick();
                    if(f.Phase!=Phase.Fight || f.Latest?.At!=f.Now) continue;
                    var card=new BingoView(f.Bingo);
                    if(card.NewLines>=2 && card.LastAt==f.Now) simultaneous=true;
                }
                if(!simultaneous || f.Stage!=2 || new BingoView(f.Bingo).Total!=8) continue;
                foreach(var stamp in f.Bingo) if(stamp.Kind==Bingo.Flowers) return seed;
            }
            throw new InvalidOperationException("No simultaneous lines on a fully stamped card");
        }

        public const int ShotCount=12;
        public static string Still(Frame f)
        {
            if(f.Phase!=Phase.Fight) return null;
            var h=f.Latest;
            int wind=f.TargetAt-f.PhaseTicks;
            if(wind==7 && f.Opening && f.Cause>=2) return "opening-ready";
            if(wind==11) {
                if(f.Cause==Technique.Coin) return "coin";
                if(f.Cause==Technique.Drum) return "drums";
                if(f.Cause==Technique.Bite) return "tiger";
                if(f.Cause==Technique.Duet && f.Stage==2 && f.Actor==0) return "duet-ready";
            }
            if(h==null || h.At+2!=f.Now) return null;
            if(h.Opening && h.Cause>=2) return "opening-stamp";
            if(h.Cause==Technique.Echo) return "echo";
            if(h.Cause==Technique.Bloom && h.Delta>0) return h.To<0?"flowers":"refund";
            if(h.Cause==Technique.Duet && f.Stage==2 && h.Delta<0 && h.From!=h.To && h.Partner!=h.To)
                return h.Blunder?"duet-miss":"duet";
            return h.Order==3?"relay":null;
        }

        public static uint Signatures()
        {
            var shots=new HashSet<string>();
            for(uint seed=1;seed<4096;seed++) {
                var m=new Match(seed,0,1,2,3);
                shots.Clear();
                while(m.State.Phase!=Phase.Result) {
                    m.Tick();
                    var image=Still(m.State);
                    if(image!=null) shots.Add(image);
                }
                if(shots.Count==ShotCount) return seed;
            }
            throw new InvalidOperationException("No live match covers all signature shots");
        }

        // Tick counts sum to 25 seconds. Keep the two-beat moves and the four-hit
        // friendly-fire chain intact. The camera only ever jumps forward in one run.
        public static readonly int[] Duration={59,62,80,120,98,81};
        static bool Scene(int i,Frame f,Impact root,Impact hit)
        {
            switch(i) {
                case 0: return hit.Opening && hit.Cause>=2;
                case 1: return hit.Cause==Technique.Coin;
                case 2: return hit.Cause==Technique.Echo && hit.To!=root.To;
                case 3: return hit.Order==3 && root.Cause==Technique.Duet && root.Delta<0 && root.To>=0;
                case 4: return hit.Cause==Technique.Bloom && hit.To<0 && hit.Delta>0;
                default: return hit.Cause==Technique.Duet && hit.To<0 && hit.Delta<0;
            }
        }

        public static uint Reel(out int[] at,out int[] contacts)
        {
            var before=new[]{12,24,30,32,30,32};
            at=new int[Duration.Length];
            contacts=new int[Duration.Length];
            for(uint seed=1;seed<4096;seed++) {
                var m=new Match(seed,0,1,2,3);
                var f=m.State;
                int next=0,until=0;
                while(f.Phase!=Phase.Result) {
                    m.Tick();
                    if(f.Phase==Phase.Replay && f.Now<until) break;
                    if(next==Duration.Length && f.Now>=until) return seed;
                    if(next>=Duration.Length || f.Phase!=Phase.Fight || f.Latest?.At!=f.Now) continue;
                    var h=f.Latest;
                    var root=f.Hits[f.Hits.Count-1-h.Order];
                    int start=root.At-before[next];
                    if(start<Math.Max(f.Since,until) || !Scene(next,f,root,h)) continue;
                    at[next]=start;
                    contacts[next]=h.At;
                    until=start+Duration[next++];
                }
            }
            throw new InvalidOperationException("No uncut series of combat exchanges");
        }
    }
}
#endif

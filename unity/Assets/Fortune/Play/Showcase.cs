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

        public static bool ClubContact(Frame f,bool duet)
        {
            var h=f.Latest;
            if(f.Phase!=Phase.Fight || f.Stage!=1 || h==null || h.At!=f.Now || h.Order!=0 ||
                h.From!=0 || h.To>=0 || h.Delta> -4 || (h.Partner>=0)!=duet || f.Players[0].X>650 ||
                f.Cause!=Technique.Basic) return false;
            // Keep the bingo jingle separate from this weapon-layer count.
            var card=new BingoView(f.Bingo);
            return card.LastAt!=h.At || card.NewLines==0;
        }

        public static uint Club(bool duet)
        {
            for(uint seed=1;seed<512;seed++) {
                var round=new PracticeRound(seed,0);
                while(round.State.Phase!=Phase.Result && round.State.Stage<2) {
                    round.Tick();
                    if(ClubContact(round.State,duet)) return seed;
                }
            }
            throw new InvalidOperationException("No clean club strike");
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

        public const int MarketCount=7;
        public static string MarketStill(Frame f)
        {
            if(f.Rule!=MarketRule.Twin && f.Rule!=MarketRule.Pouch) return null;
            if(f.Phase==Phase.Draw && f.Age==40) return f.Stage==1?"twin-rules":"pouch-rules";
            if(f.Phase!=Phase.Fight) return null;
            int left=f.TargetAt-f.PhaseTicks;
            if(left==7 && f.Cue==SealCue.Twin && f.Streak==1) return "twin-ready";
            if(left==6 && f.Cause==Technique.Pouch) return "pouch-ready";
            var h=f.Latest;
            if(h==null || h.At+4!=f.Now) return null;
            if(h.Cue==SealCue.Twin && h.Order==2) return "twin-pair";
            if(h.Cause!=Technique.Pouch) return null;
            if(h.Delta>=5) return "pouch-heal";
            return h.Delta<=-5?"pouch-hit":null;
        }

        // One match returns both packets to the initiating teammate.
        // In the other the drum general receives both, including its own heal.
        public static uint ReturnPair(bool toRival)
        {
            for(uint seed=1;seed<=2048;seed++) {
                var match=new Match(seed,0,1,2,3);
                var f=match.State;
                while(f.Stage==0 && f.Phase!=Phase.Result) match.Tick();
                if(f.Stage!=1 || f.Rule!=MarketRule.Payback) continue;
                int both=0;
                while(f.Stage==1 && f.Phase!=Phase.Result) {
                    match.Tick();
                    var h=f.Latest;
                    if(h==null || h.At!=f.Now || h.Cause!=Technique.Payback ||
                        (h.To<0)!=toRival || h.Delta==0 || f.Phase!=Phase.Fight) continue;
                    both|=h.From<0?Technique.ReturnHeal:Technique.ReturnDamage;
                    if(both==3) return seed;
                }
            }
            throw new InvalidOperationException("Both natural returns not found");
        }

        public static uint Market()
        {
            var shots=new HashSet<string>();
            for(uint seed=1;seed<2048;seed++) {
                var m=new Match(seed,0,1,2,3);
                shots.Clear();
                while(m.State.Phase!=Phase.Result) {
                    m.Tick();
                    var image=MarketStill(m.State);
                    if(image!=null) shots.Add(image);
                }
                if(shots.Count==MarketCount) return seed;
            }
            throw new InvalidOperationException("No market preview covering both partner effects");
        }

        public static uint Court(int ticks)
        {
            for(uint seed=1;seed<1024;seed++) {
                var p=new PracticeRound(seed,0);
                var f=p.State;
                while(f.Phase!=Phase.Result && !(f.Stage==2 && f.Phase==Phase.Fight)) p.Tick();
                int minX=1600,minY=900,maxX=0,maxY=0;
                bool front=false,back=false;
                for(int i=0;i<ticks && f.Phase==Phase.Fight;i++) {
                    if(i!=0 && i%8==0) p.Press(1);
                    var actor=f.Players[0];
                    minX=Math.Min(minX,actor.X);
                    minY=Math.Min(minY,actor.Y);
                    maxX=Math.Max(maxX,actor.X);
                    maxY=Math.Max(maxY,actor.Y);
                    if(Math.Abs(actor.X-Ring.Center)<190) {
                        front|=actor.Y>600;
                        back|=actor.Y<320;
                    }
                    p.Tick();
                }
                if(f.Phase==Phase.Fight && front && back && maxX-minX>1100 && maxY-minY>410) return seed;
            }
            throw new InvalidOperationException("No continuous court traversal");
        }

        public const int ShotCount=12;
        public static string Still(Frame f)
        {
            if(f.Phase!=Phase.Fight) return null;
            var h=f.Latest;
            int wind=f.TargetAt-f.PhaseTicks;
            if(wind==7 && f.Cue==SealCue.Guest && f.Cause>=2) return "opening-ready";
            if(wind==11) {
                if(f.Cause==Technique.Coin) return "coin";
                if(f.Cause==Technique.Drum) return "drums";
                if(f.Cause==Technique.Bite) return "tiger";
                if(f.Cause==Technique.Duet && f.Stage==2 && f.Actor==0) return "duet-ready";
            }
            if(h==null || h.At+2!=f.Now) return null;
            if(h.Cue==SealCue.Guest && h.Cause>=2) return "opening-stamp";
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
        public static readonly int[] Duration={60,60,80,100,98,102};
        static bool Scene(int i,Frame f,Impact root,Impact hit)
        {
            switch(i) {
                case 0: return hit.Cue==SealCue.Guest && hit.Cause>=2;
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
                    // Keep half a second to see the result after the projectile lands.
                    if(next>0 && f.Now==until-1) {
                        var last=f.Latest;
                        if(last==null || until-last.At<Frame.Rate/2+HitBeat.Flight) break;
                        if(next==Duration.Length) {
                            // Finish with an actual apology after the player gets hit.
                            if(last.From==3 && last.To==0 && last.Order==1 && last.Cause==5 && last.Delta>0)
                                return seed;
                            break;
                        }
                    }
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

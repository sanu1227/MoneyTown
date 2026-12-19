using System;

namespace Sillyeok
{
    // Local practice only. The three friends use the same inputs as any other players.
    // Their timing has its own random stream and cannot peek at an unresolved target.
    public sealed class PracticeRound
    {
        readonly Match match;
        readonly int human;
        readonly DrawBag timing,echo,banter;
        int echoCue,echoAt;
        readonly int[] nextMove=new int[4];
        int nextChat,replyAt,replyFrom=-1;
        public Frame State => match.State;

        public PracticeRound(uint seed,int seat,int[] route=null,int shelf=1)
        {
            if(seat<0 || seat>=4) throw new ArgumentOutOfRangeException(nameof(seat));
            human=seat;
            timing=new DrawBag(seed^0xbb67ae85u);
            echo=new DrawBag(seed^0x3c6ef372u);
            banter=new DrawBag(seed^0xa54ff53au);
            match=route==null?new Match(seed,0,1,2,3):Match.ForNight(seed,new[]{0,1,2,3},route,shelf);
        }

        // Run the very same deal, fights and automatic parcels up to the final
        // draw. No choices, saved rewards or extra random calls are involved.
        public static PracticeRound BossTrial(uint seed,int seat,int[] route,int shelf=1)
        {
            return Rehearse(seed,seat,route,23,shelf);
        }

        public static PracticeRound StreetTrial(uint seed,int seat,int zone,int shelf=1)
        {
            if((uint)zone>=NightCatalog.Zone.Length) throw new ArgumentOutOfRangeException(nameof(zone));
            var route=new NightRoutes(seed^0x1a67e6d3u).Next();
            route[zone/5]=zone;
            return Rehearse(seed,seat,route,4*(zone/5),shelf);
        }

        static PracticeRound Rehearse(uint seed,int seat,int[] route,int key,int shelf)
        {
            if(route==null) throw new ArgumentNullException(nameof(route));
            var game=new PracticeRound(seed,seat,route,shelf);
            var s=game.State;
            var n=s.Night;
            // Fast-forward real fights before enabling the local stop rule.
            // The practice flag must never travel in a network snapshot.
            while(n.Key<key) game.match.NextNightBeat();
            n.Rehearsal=true;
            n.TriggerCount=0;
            for(int i=0;i<s.Count;i++) {
                var player=s.Players[i];
                player.Dealt=player.Friendly=player.Saved=player.EnemyHeal=0;
                player.DoubleBlunder=false;
                var kit=n.Kits[i];
                kit.Fired=kit.Used;
                kit.BadgeAt=kit.BadgeStage=kit.GiftAt=kit.GiftStage=-1;
                kit.GiftTarget=-2;
                kit.GiftDelta=0;
                player.Triggers=NightCatalog.Bits(kit.Used);
                n.TriggerCount+=player.Triggers;
            }
            return game;
        }

        public bool Wish(int pick) => match.Wish(human,pick);
        public bool OpenGift() => match.OpenGift(human);
        public bool Press(int value) => match.Press(human,value);
        public bool React(int cue)
        {
            if(!match.React(human,cue)) return false;
            // Only laugh and praise freely. Apologies and protests still belong
            // to the actual culprit and victim of a resolved hit.
            if(cue==1 || cue==3) {
                echoCue=cue;
                echoAt=State.Now+6+echo.Pick(5);
            }
            return true;
        }

        void Answer(Frame s)
        {
            if(echoCue==0 || s.Now<echoAt) return;
            int cue=echoCue;
            echoCue=0;
            if(Chorus.Read(s,cue,s.Now).Count>1) return;
            int first=echo.Pick(3);
            for(int j=0;j<3;j++) {
                int actor=(human+1+(first+j)%3)%4;
                if(actor!=replyFrom && match.React(actor,cue)) return;
            }
        }

        public void Tick()
        {
            match.Tick();
            var s=State;
            if(s.Night!=null && s.Night.GiftRound && s.Phase!=Phase.Fight)
                for(int i=0;i<4;i++) if(i!=human) {
                    if(s.Phase==Phase.Draw && s.Age==24+i*12) match.Wish(i,1+banter.Pick(3));
                    if(s.Phase==Phase.Replay && s.Age==32+i*17) match.OpenGift(i);
                }
            if(s.Phase!=Phase.Fight) return;
            if(s.Age==0) {
                for(int i=0;i<4;i++) nextMove[i]=14+i*9+timing.Pick(9);
                nextChat=echoCue=0;
                replyFrom=-1;
                return;
            }

            var hit=s.Latest;
            for(int i=0;i<4;i++) {
                if(i==human || s.Age<nextMove[i] || s.Actor==i || s.Partner==i) continue;
                // Let the last attack land and the characters recoil before moving away.
                if(hit!=null && s.Now-hit.At<12 && (hit.From==i || hit.To==i || hit.Partner==i)) continue;
                if(!match.Press(i,1+timing.Pick(4))) continue;
                nextMove[i]=s.Age+49+timing.Pick(42);
            }
            if(replyFrom>=0 && s.Now>=replyAt) {
                match.React(replyFrom,2);
                replyFrom=-1;
            }
            if(echoCue!=0) {
                // Give spontaneous remarks priority at the contact beat.
                if(hit==null || s.Now-hit.At!=5) Answer(s);
            }
            // Contact is at tick 2. Speak at ticks 5 and 9, before any follow-up at tick 10.
            if(hit==null || s.Now-hit.At!=5 || s.Now<nextChat || hit.Delta==0) return;
            int from=hit.From,to=hit.To;
            int friend=(human+1+banter.Pick(3))%4;
            bool sent=false;
            if(from>=0 && to>=0 && hit.Delta<0 && from!=to) {
                if(to!=human) sent=match.React(to,4);
                if(from!=human) {
                    if(sent) { replyFrom=from; replyAt=s.Now+4; }
                    else sent=match.React(from,2);
                }
            } else if(from>=0 && to<0 && hit.Delta>0) {
                sent=from==human?match.React(friend,1):match.React(from,2);
            } else if(from==to && hit.Delta<0) {
                sent=match.React(from<0 || from==human?friend:from,1);
            } else if(from>=0 && to>=0 && from!=to && to!=human && hit.Delta>0) {
                sent=match.React(to,3);
            }
            if(sent) nextChat=s.Now+4*Frame.Rate;
        }
    }
}

using System;

namespace Sillyeok
{
    // Local practice only. The three friends use the same inputs as any other players.
    // Their timing has its own random stream and cannot peek at an unresolved target.
    public sealed class PracticeRound
    {
        readonly Match match;
        readonly int human;
        readonly DrawBag timing;
        readonly int[] nextMove=new int[4];
        int nextChat,replyAt,replyFrom=-1;
        public Frame State => match.State;

        public PracticeRound(uint seed,int seat)
        {
            if(seat<0 || seat>=4) throw new ArgumentOutOfRangeException(nameof(seat));
            human=seat;
            timing=new DrawBag(seed^0xbb67ae85u);
            match=new Match(seed,0,1,2,3);
        }

        public bool Press(int value) => match.Press(human,value);
        public bool React(int cue) => match.React(human,cue);

        public void Tick()
        {
            match.Tick();
            var s=State;
            if(s.Phase!=Phase.Fight) return;
            if(s.Age==0) {
                for(int i=0;i<4;i++) nextMove[i]=14+i*9+timing.Pick(9);
                nextChat=0;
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
            // Contact is at tick 2. Speak at ticks 5 and 9, before any follow-up at tick 10.
            if(hit==null || s.Now-hit.At!=5 || s.Now<nextChat || hit.Delta==0) return;
            int from=hit.From,to=hit.To;
            int friend=(human+1+timing.Pick(3))%4;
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

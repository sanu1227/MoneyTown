namespace Sillyeok
{
    // A row of matching cards shares one boast. Replies are stage directions
    // on the local strip. The cards and claims in the black box stay intact.
    internal static class TurnBanter
    {
        static readonly string[,] Replies={
            { "나도 적만!", "어느 쪽이 적이지?", "일단 난 아니야!" },
            { "난 네 뒤에!", "그럼 난 어디로?", "잠깐, 좀 비켜!" },
            { "나도 살릴래!", "환자는 누구야?", "적만 빼고!" },
            { "나도 한 방!", "누구를?", "난 빼 줘!" },
            { "난 아군이야!", "나도 아군!", "다들 왜 날 봐?" },
            { "난 벌써 피했어", "어디로?", "내 뒤로 왔어!" },
            { "손 들면 돼?", "두 손 다?", "왜 적도 들지?" },
            { "한 명에 한 방?", "그럼 몇 방이야?", "계산은 퇴근 후!" },
            { "눈은 뜨고 쳐!", "나 보고 한 말?", "아직 안 쳤어!" },
            { "난 엎드릴게!", "그럼 난 뛸게!", "서로 보긴 해!" },
            { "내가 먼저야!", "줄 서야 해?", "번호표 뽑았어!" },
            { "큰소린 일등!", "둘째는 나야!", "일단 좀 때려!" }
        };

        internal static string Line(TurnState turn,int seat)
        {
            int pick=turn.Picks[seat],earlier=0;
            if(!turn.Expanded || turn.Picking || pick<5 || pick>8 || (turn.TimedOut&(1<<seat))!=0)
                return null;
            for(int i=0;i<seat;i++)
                if(turn.Picks[i]==pick && (turn.TimedOut&(1<<i))==0) earlier++;
            int row=pick-5+4*(turn.Id>0?(turn.Id-1)%3:0);
            return earlier==0?Outtake.Boasts[pick-5]:Replies[row,earlier-1];
        }

        internal static int Together(TurnState turn)
        {
            if(!turn.Expanded || turn.Picking || turn.TimedOut!=0 || turn.Picks.Length<2) return 0;
            int pick=turn.Picks[0];
            if(pick<5 || pick>8) return 0;
            for(int i=1;i<turn.Picks.Length;i++) if(turn.Picks[i]!=pick) return 0;
            return pick;
        }

        // The room can have the next roll in hand before this one lands.
        // Attribute a joke only to a public, deliberate choice on this hit.
        internal static string Retort(TurnState turn,HitBeat beat,out int speaker)
        {
            speaker=-1;
            if(turn==null || !turn.Expanded || turn.Picking || !beat.Caption) return null;
            var h=beat.Hit;
            if(h.At<turn.At || h.Order!=0 || h.Cause==Technique.Overtime || h.Delta==0) return null;
            bool Manual(int i) => (uint)i<turn.Picks.Length && (turn.TimedOut&(1<<i))==0;
            bool miss=h.To>=0 && h.Delta<0;
            if(Manual(h.From) && h.Verb==turn.Picks[h.From]) {
                switch(h.Verb) {
                    case 5 when miss:
                        speaker=h.From;
                        return h.From==h.To?"내가 적이었나?":"적만 친다며?!";
                    case 7 when h.Blunder:
                        speaker=h.From;
                        return h.To<0?"적을 살렸잖아!":h.To==h.From?"나부터 살려 줘!":"그게 치료야?!";
                    case 8 when h.Blunder:
                        speaker=h.From;
                        return h.To<0?"한 방에 회복!":h.From==h.To?"내가 한 방에?!":"왜 우리한테?!";
                    case 8 when h.To<0 && h.Delta==-1 && !beat.Finisher:
                        speaker=h.From;
                        return "딱 1 깎았어!";
                }
            }
            if(miss && Manual(h.To) && turn.Picks[h.To]==6) {
                speaker=h.To;
                return "다 피한다며?!";
            }
            return null;
        }

        // Only final targets and signed contact deltas count. A ticket, an
        // advance payment and a foreman's adjustment are not hits or heals.
        internal static string Result(TurnJournal book,int pick)
        {
            if(pick<5 || pick>8 || book.Count==0 || book.Known!=book.Count) return null;
            int lost=0,mistake=0,self=0,friendly=0,targets=0,enemy=0,attacks=0,teamCare=0,rivalCare=0;
            for(int i=0;i<book.Count;i++) {
                var h=book[i];
                if(h.To>=0 && h.Delta<0) {
                    lost-=h.Delta;
                    targets|=1<<h.To;
                }
                if(h.From<0) continue;
                if(h.To<0) {
                    if(h.Delta<0) { enemy-=h.Delta; attacks++; }
                    else rivalCare+=h.Delta;
                } else if(h.Delta>0) teamCare+=h.Delta;
                else if(h.Delta<0) {
                    mistake-=h.Delta;
                    if(h.From==h.To) self++;
                    else friendly++;
                }
            }
            switch(pick) {
                case 5:
                    if(friendly>0 && self>0) return "동료 "+friendly+"번, 자기 자신 "+self+"번 명중";
                    if(friendly>0) return "동료한테 "+friendly+"번 명중";
                    if(self>0) return "자기 자신한테 "+self+"번 명중";
                    if(rivalCare>0) return "적한테 회복 +"+rivalCare;
                    return attacks>0?"진짜 적만 "+attacks+"번 맞혔어!":"우리 쪽이 준 피해 0";
                case 6:
                    if(lost==0) return "이번 턴 피격 피해 0!";
                    int people=NightCatalog.Bits(targets);
                    return people+"명이 받은 피해 "+lost;
                case 7:
                    if(rivalCare>0 && teamCare==0) return "적만 살렸어!   적 회복 +"+rivalCare;
                    if(rivalCare>0) return "우리 회복 +"+teamCare+"   적도 +"+rivalCare;
                    if(mistake>0 && teamCare>0) return "회복 +"+teamCare+"   우리끼리 -"+mistake;
                    if(teamCare>0) return "우리 팀 회복 +"+teamCare;
                    if(friendly>0) return "회복 0, 동료한테 "+friendly+"번 명중";
                    return "다 같이 외치고 회복은 0";
                default:
                    if(attacks==0 && mistake>0) return "적 피해 0   우리끼리 -"+mistake;
                    if(attacks==0) return rivalCare>0?"때리는 대신 적 회복 +"+rivalCare:"적한테 맞힌 건 0방";
                    if(attacks==1 && enemy==1) return "딱 한 방. 피해도 딱 1.";
                    return "적한테 "+attacks+"방   합계 피해 "+enemy;
            }
        }
    }
}

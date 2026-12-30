namespace Sillyeok
{
    // Only explain a zero total from the contacts already shown on screen.
    // HP taken and then restored is different from a strike that never landed.
    internal readonly struct TurnBalance
    {
        internal readonly string Label;
        internal readonly int First,Second,Sides;
        internal bool Paired => First!=0;
        internal string Lead => Signed(First);
        internal string Tail => Signed(Second);
        static string Signed(int value) => value>0?"+"+value:value.ToString();

        TurnBalance(string label,int first=0,int sides=0)
        {
            Label=label;
            First=first;
            Second=-first;
            Sides=sides;
        }

        static string Side(int sides) => sides==1?"팀":sides==2?"적":"양쪽";

        internal static bool TapeOff(Impact hit) => hit.Tape>0 &&
            hit.Raw+NightTape.Change(hit.Tape,hit.Raw,hit.Original)==0;
        internal static bool RibbonOff(NightState trip,Impact hit) =>
            trip!=null && trip.Tied(hit) && trip.Tie(hit.From).Amount(trip.Kits[hit.From])==0;

        internal static TurnBalance Read(TurnJournal book,Frame frame,int seat,int visible)
        {
            int start=book.StartOf(frame,seat,visible);
            if(start<0) return new TurnBalance("체력 합계 0");
            int total=0,team=0,enemy=0,first=0,moved=0,blocked=0,stops=0,excess=0,full=0;
            bool tape=false,ribbon=false,loss=false,heal=false;
            for(int i=start;i<start+visible;i++) {
                var h=book[i];
                var hp=book.Health(i);
                // Prepaid aid precedes contact, an armband settles after it.
                int foe=hp.FoeAfter-hp.FoeBefore;
                int own=hp.TeamAfter-hp.TeamBefore;
                team+=own;
                enemy+=foe;
                if(h.Aid>0 || own!=0) moved|=1;
                if(foe!=0) moved|=2;
                if(first==0) first=h.Aid>0?1:foe!=0?foe:own;
                total+=h.Aid+System.Math.Max(0,own-h.Aid)+System.Math.Max(0,foe);
                int side=h.To<0?2:1;
                if(h.Blocked>0) { blocked+=h.Blocked; stops|=side; }
                if(h.Overflow>0 || frame.Night==null && h.Delta==0) {
                    excess+=h.Overflow; full|=side;
                }
                tape|=TapeOff(h);
                ribbon|=RibbonOff(frame.Night,h);
                loss|=h.Raw<0;
                heal|=h.Raw>0;
            }
            if(team!=0 || enemy!=0) return new TurnBalance("체력 합계 0");
            // More than two contacts can alternate. These are side totals,
            // not a claim that just two contacts made up the whole chain.
            if(total!=0) return new TurnBalance(Side(moved),first<0?-total:total,moved);
            if(blocked>0 && full!=0) return new TurnBalance("방어 · 회복 초과");
            if(blocked>0) return new TurnBalance(Side(stops)+" 방어 "+blocked);
            if(full!=0) return new TurnBalance(Side(full)+(excess==0?" 회복 +0":" 회복 초과 "+excess));
            if(tape) return new TurnBalance("테이프 상쇄");
            if(ribbon) return new TurnBalance("리본 상쇄");
            if(loss!=heal) return new TurnBalance(loss?"피해 무효":"회복 0");
            return new TurnBalance("체력 합계 0");
        }
    }
}

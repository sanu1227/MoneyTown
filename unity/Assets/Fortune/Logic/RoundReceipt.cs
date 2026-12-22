using System;

namespace Sillyeok
{
    // One row per stage and initiating seat. The last target is the opponent.
    // Record only rolls using the team's four displayed action probabilities.
    [Serializable]
    public sealed class RoundReceipt
    {
        public int[] Hits, Heals, Damage, Restored;
        public int Duets, Assists, Doubles, FullHealth;
        public int Rival => Hits.Length-1;
        public int Attacks => Hits[Rival];
        public int Gifts => Heals[Rival];
        public int Misfires => Friends(Hits);
        public int Saves => Friends(Heals);
        public int Rolls => Attacks+Misfires+Saves+Gifts;

        public RoundReceipt() { }
        internal RoundReceipt(int count)
        {
            Hits=new int[count+1];
            Heals=new int[count+1];
            Damage=new int[count+1];
            Restored=new int[count+1];
        }

        static int Friends(int[] values)
        {
            int total=0;
            for(int i=0;i<values.Length-1;i++) total+=values[i];
            return total;
        }

        internal static bool Listed(Impact hit) => hit.From>=0 && hit.Order==0 &&
            (hit.Cause==Technique.Basic || hit.Cause==Technique.Duet);

        // Column order matches the opening table. A healing roll at
        // full health still belongs to a healing column.
        internal static int Column(Impact hit,bool healing) =>
            !Listed(hit)?-1:hit.To<0?(healing?3:0):(healing?2:1);

        internal static int Flags(Impact hit,bool healing)
        {
            int kind=Column(hit,healing);
            if(kind<0) return 0;
            return (1<<kind) | (hit.Partner>=0?1<<4:0) | (hit.Double?1<<5:0);
        }

        internal static void Record(RoundReceipt[] rows,Frame s,Impact hit)
        {
            if(!Listed(hit)) return;
            int first=s.Stage*s.Count;
            var row=rows[first+hit.From];
            int to=hit.To<0?s.Count:hit.To;
            if(s.Healing) {
                row.Heals[to]++;
                row.Restored[to]+=hit.Delta;
                if(hit.Delta==0) row.FullHealth++;
            } else {
                row.Hits[to]++;
                row.Damage[to]-=hit.Delta;
            }
            if(hit.Double) row.Doubles++;
            if(hit.Partner>=0) {
                row.Duets++;
                rows[first+hit.Partner].Assists++;
            }
        }

        // The public result carries only counters, never the seed or future targets.
        // As an additive extension, an older protocol-6 result may omit all receipts.
        public static bool Available(Frame s) => s?.Phase==Phase.Result && s.Receipts!=null &&
            s.Receipts.Length>0 && s.Receipts.Length==(s.Stage+1)*s.Count;

        public static RoundReceipt Read(Frame s,int stage,int seat)
        {
            if(!Available(s) || stage<0 || stage>s.Stage || seat< -1 || seat>=s.Count) return null;
            if(seat>=0) return s.Receipts[stage*s.Count+seat];
            var total=new RoundReceipt(s.Count);
            for(int i=0;i<s.Count;i++) {
                var row=s.Receipts[stage*s.Count+i];
                total.Duets+=row.Duets;
                total.Assists+=row.Assists;
                total.Doubles+=row.Doubles;
                total.FullHealth+=row.FullHealth;
                for(int j=0;j<=s.Count;j++) {
                    total.Hits[j]+=row.Hits[j];
                    total.Heals[j]+=row.Heals[j];
                    total.Damage[j]+=row.Damage[j];
                    total.Restored[j]+=row.Restored[j];
                }
            }
            return total;
        }

        bool WellFormed(int count,int limit,int strike)
        {
            int size=count+1;
            if(Hits?.Length!=size || Heals?.Length!=size || Damage?.Length!=size || Restored?.Length!=size ||
                Duets<0 || Duets>limit || Assists<0 || Assists>limit || Doubles<0 || Doubles>1 ||
                FullHealth<0 || FullHealth>limit) return false;
            int capped=0,possible=0;
            for(int j=0;j<size;j++) {
                // A black 200-H can quadruple an 8-point double.
                // The clinic doubles healing once more. HP can truncate either.
                if(Hits[j]<0 || Hits[j]>limit || Heals[j]<0 || Heals[j]>limit ||
                    Damage[j]<Hits[j] || Damage[j]>Hits[j]*strike ||
                    Restored[j]<0 || Restored[j]>Heals[j]*2*strike) return false;
                capped+=Math.Max(0,Heals[j]-Restored[j]);
                possible+=Heals[j]-(Restored[j]+2*strike-1)/(2*strike);
            }
            return Rolls<=limit && Duets+Doubles<=Rolls && FullHealth>=capped && FullHealth<=possible;
        }

        // Called after the frame's player count, stage and seat data have been checked.
        public static bool Valid(Frame s)
        {
            if(s.Receipts==null || s.Receipts.Length==0) return true;
            if(!Available(s)) return false;
            int limit=Frame.Limit/Technique.Windup(Technique.Basic,false)+1;
            int strike=s.Turn?.GoldCount>0?60:((s.Turn?.BlackMask??0)&(1<<(208-BlackTicket.First)))!=0?32:8;
            int minDraws=0,maxDraws=0;
            for(int stage=0;stage<=s.Stage;stage++) {
                int first=stage*s.Count,low=limit,high=0,duets=0,assists=0,doubles=0,rolls=0;
                for(int seat=0;seat<s.Count;seat++) {
                    var row=s.Receipts[first+seat];
                    if(row==null || !row.WellFormed(s.Count,limit,strike)) return false;
                    duets+=row.Duets;
                    assists+=row.Assists;
                    doubles+=row.Doubles;
                    int n=row.Rolls;
                    low=Math.Min(low,n);
                    high=Math.Max(high,n);
                    rolls+=n;
                }
                if(high-low>1 || duets!=assists || doubles>1 || rolls>limit) return false;
                for(int i=0;i<s.Count;i++) {
                    var row=s.Receipts[first+i];
                    if(row.Duets+row.Assists>duets) return false;
                }
                // A shuffled cycle gives the opponent one draw alongside each seat.
                minDraws+=rolls+Math.Max(0,high-1);
                maxDraws+=rolls+low+1;
            }
            if(s.BasicCount<minDraws || s.BasicCount>maxDraws) return false;
            for(int i=0;i<s.Count;i++) {
                int enemy=0,allies=0,gift=0,aid=0;
                for(int stage=0;stage<=s.Stage;stage++) {
                    var row=s.Receipts[stage*s.Count+i];
                    enemy+=row.Damage[s.Count];
                    allies+=Friends(row.Damage);
                    gift+=row.Restored[s.Count];
                    aid+=Friends(row.Restored);
                }
                var p=s.Players[i];
                if(enemy>p.Dealt || allies>p.Friendly || gift>p.EnemyHeal || aid>p.Saved) return false;
            }
            return true;
        }
    }
}

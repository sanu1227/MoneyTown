using System;

namespace Sillyeok
{
    // Split the last ordinary ticket into 500 faces. A single draw selects
    // both numbers. Looking at the inner face never advances the wheel twice.
    public static class BlackTicket
    {
        public const int Faces=500, Range=TurnTable.Tickets*Faces;
        public const int First=201, Count=12, Last=First+Count-1;
        public const int Volunteer=205, Scapegoat=206, Finish=211, Fired=212;
        public const double SpecialRate=(TurnTable.Rare+1.0)/TurnTable.Tickets;
        public static readonly string[] Names={
            "사장님이 쏜다","적자 파티","눈치 게임","회식비 정산",
            "독박 야근","대타 출근","사랑의 매","민원 폭주",
            "마지막 한 입","새로고침","칼퇴 승인","단체 해고"
        };
        public static readonly string[] Rules={
            "팀 완치 · 합동기 가득 · 우리 카드로 적에게 피해 8",
            "적 완치 · 우리 카드로 적에게 회복 8",
            "양쪽 체력 1 · 먼저 때린 쪽이 어디를 칠까?",
            "양쪽 체력 절반 · 우리 카드로 옆 사람에게 피해 4",
            "한 명에게 카드 전부 집중 · 피해 8씩",
            "한 명에게 카드 전부 집중 · 회복 8씩",
            "우리 카드로 홀수 번째는 적, 짝수 번째는 우리에게 피해 8",
            "적 먼저 행동 · 우리 카드의 피해와 회복 4배",
            "출전 적 체력 1 · 우리 먼저 · 적에게 피해 8씩",
            "양쪽 완치 · 합동기 0 · 우리 카드로 자신에게 피해 8씩",
            "우리 팀 완치 후 이번 경기 즉시 승리",
            "상대가 완치한 뒤 이번 경기 즉시 패배"
        };
        public static bool Is(int code) => (uint)(code-First)<Count;
        public static bool Focus(int code) => code==12 || code==Volunteer || code==Scapegoat;
        public static bool Ends(int code) => code==Finish || code==Fired;
        public static string Number(int code) => Is(code)?"200-"+(char)('A'+code-First):code.ToString("000");
        public static int Weight(int code) => Is(code)?code<209?60:code<211?9:1:Faces;
        public static string Rate(int code) => Is(code)?code<209?"0.06%":code<211?"0.009%":"0.001%":"0.5%";
        public static int Ticket(int roll)
        {
            if((uint)roll>=Range) throw new ArgumentOutOfRangeException(nameof(roll));
            int stub=1+roll%TurnTable.Tickets;
            if(stub!=TurnTable.Tickets) return stub;
            int face=roll/TurnTable.Tickets;
            return face<480?First+face/60:face<498?209+(face-480)/9:Finish+(face-498);
        }

        // Opening changes affect only the units already on the floor. Even
        // sudden death produces a real, recorded final impact via the timeout
        // resolver, which knows how to retire a reserve wave and the escorts.
        internal static int Health(int code,bool team,int life,int cap)
        {
            switch(code) {
                case 201: case Finish: return team?cap:life;
                case 202: case Fired: return team?life:cap;
                case 203: return 1;
                case 204: return (life+1)/2;
                case 209: return team?life:1;
                case 210: return cap;
                default: return life;
            }
        }
        internal static void Open(Frame s)
        {
            var t=s.Turn;
            int code=t.Stub;
            if(Focus(code)) return;
            if(code==201) s.Charge=s.Capacity;
            if(code==210) s.Charge=0;
            AdjustHealth(s,code);
            if(code==208 || code==209 || Ends(code)) TurnTable.PlaceRival(t,code==209);
        }
        internal static void AdjustHealth(Frame s,int code)
        {
            s.Team=Health(code,true,s.Team,s.MaxTeam);
            if(s.Night==null || s.Night.Boss) s.Enemy=Health(code,false,s.Enemy,s.MaxEnemy);
            else {
                var pack=s.Night.Pack;
                int live=pack.InPlay;
                for(int i=0;i<pack.Count;i++) if((live&(1<<i))!=0)
                    pack.Life[i]=Health(code,false,pack.Life[i],s.Night.UnitHP(i));
                s.Enemy=pack.Total;
            }
        }
        internal static void Card(Frame s,ref int target,ref int value)
        {
            var t=s.Turn;
            switch(t.Stub) {
                case 201: case 209: target=-1; value=-8; break;
                case 202: target=-1; value=8; break;
                case 204: target=(s.Actor+1)%s.Count; value=-4; break;
                case Volunteer: target=t.Star; value=-8; break;
                case Scapegoat: target=t.Star; value=8; break;
                case 207:
                    int before=t.Position;
                    if(Array.IndexOf(t.Order,-1)<before) before--;
                    target=before%2==0?-1:s.Actor;
                    value=-8;
                    break;
                case 208: value*=4; break;
                case 210: target=s.Actor; value=-8; break;
            }
        }
    }
}

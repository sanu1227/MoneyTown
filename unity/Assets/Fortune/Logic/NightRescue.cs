using System;
using C=Sillyeok.NightCatalog;

namespace Sillyeok
{
    // An employee in a complete uniform can answer a co-worker's accident.
    // The suit supplies the remedy. The weapon supplies the alternate plan.
    public static class NightRescue
    {
        public const string Title="수습반";
        public const int Start=NightBonus.End+1,Count=64,End=Start+Count-1;
        public const int Regular=0,Again=1,Weapon=2,Approved=3,Deducted=4;
        public const int Faces=100000,Windup=28,Cost=99;
        public const int FirstLeg=4; // Shoes arrive at the fourth boss.
        public static readonly int[] Weights={65000,20000,14998,1,1};
        public static readonly string[] Results={"기본 수습","사고 재방송","무기 난입","산재 승인","자비 부담"};
        public static readonly string[] Names={
            "사과 폭죽","접착 오리","현장 단속","메뉴판 파스",
            "견인 범퍼","삭제 요청","누전 차단","주인 찾아요",
            "이중 환급","관객 몰이","홀짝 보험","품앗이",
            "냉각 팩","반송 자석","안전 쿠션","맵기 조절"
        };
        public static readonly string[] Remedies={
            "적 피해 4","맞은 아군 회복 4 · 없으면 본인","적 피해 3 · 팀이 맞았으면 6","맞은 아군 회복 X+2 · 없으면 본인",
            "적 피해 X×2","사고가 난 쪽에 반대로 X","적 피해 2 · 적 회복 시 7","사고 친 직원 회복 3 · 자폭이면 7",
            "사고가 난 쪽에 반대로 X×2","적 피해 인원수×2","X 홀수면 적 피해 7 · 짝수면 사고 친 직원 회복 7","본인 회복 인원수×2",
            "맞은 아군 회복 5 · 적 회복 시 적 피해 3","팀이 맞으면 적 피해 X+2 · 아니면 본인 회복 X+2",
            "다른 아군이 맞으면 회복 6 · 아니면 적 피해 3","X가 3 이하면 적 피해 6 · 넘으면 본인 회복 6"
        };
        public static readonly string[] Specials={"긴급 축포","구급차 출동","장면 되감기","착불 반송"};
        public static readonly string[] WeaponRules={
            "적 피해 12","사고 친 직원 회복 12","사고가 난 쪽에 반대로 X×4","반대편에 그대로 X×4"
        };
        public static bool Is(int code) => code>=Start && code<=End;
        public static int Id(NightKit k) => k.Pieces==3?4*k.Suit+NightWork.Department(k.Weapon):-1;
        public static int Suit(int id) => id/4;
        public static int Dept(int id) => id%4;
        public static string Label(int id) => Names[Suit(id)];
        public static string Detail(int id) => Remedies[Suit(id)]+" · "+Specials[Dept(id)]+" "+Rate(Weapon);
        public static string Result(int id,int result) => result==Regular?Label(id):result==Weapon?Specials[Dept(id)]:Results[result];
        public static string Rule(int id,int result) => result==Regular?Remedies[Suit(id)]:
            result==Again?"사고가 난 쪽에 그대로 X×2":result==Weapon?WeaponRules[Dept(id)]:
            result==Approved?"사고 친 직원 회복 "+Cost:"사고 친 직원 피해 "+Cost;
        public static string Rate(int result) => (Weights[result]/1000m).ToString("0.###",System.Globalization.CultureInfo.InvariantCulture)+"%";
        public static int Draw(int face)
        {
            if((uint)face>=Faces) throw new ArgumentOutOfRangeException(nameof(face));
            for(int i=0;i<Weights.Length;i++) {
                if(face<Weights[i]) return i;
                face-=Weights[i];
            }
            throw new InvalidOperationException();
        }

        // X is what actually landed after shields and missing health, capped
        // at six. The pack chooses a living enemy after redirection as usual.
        public static void Apply(int id,int result,int owner,int seats,int starter,int anchor,int change,
            out int to,out int raw)
        {
            if((uint)id>=Count || (uint)result>=Weights.Length || seats<2 || seats>4 ||
                (uint)owner>=seats || (uint)starter>=seats || owner==starter || anchor< -1 || anchor>=seats ||
                change< -80 || change>80 || (anchor<0?change<=0:change>=0)) throw new ArgumentOutOfRangeException();
            bool hurt=anchor>=0;
            int x=Math.Min(6,Math.Abs(change)),same=hurt?-x:x,patient=hurt?anchor:owner;
            to=starter;
            if(result==Approved) { raw=Cost; return; }
            if(result==Deducted) { raw=-Cost; return; }
            if(result==Again) { to=anchor; raw=2*same; return; }
            if(result==Weapon) {
                switch(Dept(id)) {
                    case 0: to=-1; raw=-12; return;
                    case 1: raw=12; return;
                    case 2: to=anchor; raw=-4*same; return;
                    default: to=hurt?-1:owner; raw=4*same; return;
                }
            }
            switch(Suit(id)) {
                case 0: to=-1; raw=-4; break;
                case 1: to=patient; raw=4; break;
                case 2: to=-1; raw=hurt?-6:-3; break;
                case 3: to=patient; raw=x+2; break;
                case 4: to=-1; raw=-2*x; break;
                case 5: to=anchor; raw=-same; break;
                case 6: to=-1; raw=hurt?-2:-7; break;
                case 7: raw=anchor==starter?7:3; break;
                case 8: to=anchor; raw=-2*same; break;
                case 9: to=-1; raw=-2*seats; break;
                case 10: to=x%2==1?-1:starter; raw=to<0?-7:7; break;
                case 11: to=owner; raw=2*seats; break;
                case 12: to=anchor; raw=hurt?5:-3; break;
                case 13: to=hurt?-1:owner; raw=hurt?-x-2:x+2; break;
                case 14: to=hurt && starter!=anchor?anchor:-1; raw=to<0?-3:6; break;
                default: to=x<=3?-1:owner; raw=to<0?-6:6; break;
            }
        }
    }

    [Serializable]
    public struct RescueNote
    {
        public int Key,Turn,Root,At,Owner,Starter,Anchor,Change,Id,Result;
        public int Original,Raw,To,Delta,Unit,Spill,Left,Blocked,Overflow,Aid;
        public int Leg => Key/4;
        public int Prior => Left-Delta-Spill;
        public bool Seen => At>0;
        public static bool Accident(Impact h) => h!=null && h.Blunder && h.Order==0 && h.Drawn>0 &&
            h.Cause==Technique.Basic && h.Partner==-1 && h.Source==0 && h.Combo==0 && h.Tape==0;
        public bool Follows(Impact h) => Accident(h) && h.Root==Root && h.From==Starter &&
            h.At<At && h.To==Anchor && h.Delta==Change;
        public bool Matches(NightHighlight a,int seat) => Seen && a.Key==Key && a.Turn==Turn && a.At==At &&
            a.Order==1 && Owner==seat && a.To==To && a.Delta==Delta && a.Unit==Unit && a.Spill==Spill &&
            a.Source==NightRescue.Start+Id+1 && a.Ticket==0 && !a.Before;
        public bool Matches(Impact h) => Seen && h!=null && h.From==Owner && h.At==At && h.Root==Root &&
            h.Order==1 && h.Cause==Technique.NightEffect && h.Partner==-1 && !h.Double &&
            h.Source==NightRescue.Start+Id+1 && h.To==To && h.Delta==Delta && h.Original==Original &&
            h.Raw==Raw && h.Blocked==Blocked && h.Overflow==Overflow && h.Aid==Aid &&
            h.Combo==0 && h.Tape==0 && h.Drawn==0;
    }

    public sealed partial class NightState
    {
        public bool Rescues;
        public int RescueRoll;
        public RescueNote[] RescueLog=Array.Empty<RescueNote>();
        public RescueNote RescueAt(int leg)
        {
            if(Rescues && RescueLog!=null) foreach(var note in RescueLog) if(note.Leg==leg) return note;
            return default;
        }
        public bool Responding(Frame s) => Rescues && RescueRoll>0 && s.Roll==RescueRoll &&
            s.Phase==Phase.Fight && !s.Between && s.Streak==1 && s.Cause==Technique.NightEffect;
        public int Responders(int except=-1)
        {
            int mask=0;
            if(Rescues && Leg>=NightRescue.FirstLeg && !Boss && !RescueAt(Leg).Seen)
                for(int i=0;i<Kits.Length;i++) if(i!=except && Kits[i].Pieces==3) mask|=1<<i;
            return mask;
        }
        bool RescueSource(int code,int owner,int at)
        {
            if(!NightRescue.Is(code)) return true;
            var note=RescueAt(Leg);
            return note.Seen && note.Key==Key && note.Owner==owner && note.At==at && code==NightRescue.Start+note.Id;
        }
        bool ValidRescueTrail(Frame s,RescueNote a)
        {
            if(s.Phase==Phase.Draw || s.Hits.Count==0 || a.Root==StuntRoll || a.Turn>s.Turn.Number) return false;
            for(int i=0;i<s.Hits.Count;i++) {
                var h=s.Hits[i];
                if(h.At!=a.At && (h.Root!=a.Root || h.Order!=1)) continue;
                var line=Pack.Trail[i];
                if(!a.Matches(h) || i>0 && !a.Follows(s.Hits[i-1]) || line.To+1!=a.Unit ||
                    C.Bits(line.Spill)!=a.Spill) return false;
                if(i==s.Hits.Count-1) {
                    // A later draw can change team HP before the next contact.
                    int left=a.To<0?Pack.Life[a.Unit-1]:s.Team;
                    var t=s.Turn;
                    if(a.At<t.At && (t.Step==TurnStep.Showing || t.Step==TurnStep.Acting)) {
                        if(a.To<0 && t.FoeChange!=0) return true;
                        if(a.To>=0) left-=t.TeamChange;
                    }
                    if(left!=a.Left) return false;
                }
                return true;
            }
            return s.Hits.Count==12 && s.Hits[0].At>a.At;
        }
        internal bool ValidRescues(Frame s)
        {
            if(!Rescues) return RescueRoll==0 && (RescueLog==null || RescueLog.Length==0);
            if(!Parades || s.Turn==null || RescueLog==null || RescueLog.Length>C.Legs-NightRescue.FirstLeg ||
                !RescueSource(LastCode,LastOwner,LastAt)) return false;
            for(int i=0;i<Kits.Length;i++) if(!RescueSource(Kits[i].Last,i,Kits[i].At)) return false;
            int leg=NightRescue.FirstLeg-1,last=0,roll=0;
            foreach(var a in RescueLog) {
                if((uint)a.Key>Key || a.Leg<=leg || a.Key%4==3 || WinnerAt(a.Key)<0 ||
                    a.Root<=roll || a.Root>s.Roll || a.At<=last || a.At>s.Now || a.Turn<1 || a.Turn>s.Turn.Draws ||
                    (uint)a.Owner>=s.Count || (uint)a.Starter>=s.Count || a.Owner==a.Starter ||
                    (uint)a.Id>=NightRescue.Count || a.Id!=NightRescue.Id(Kits[a.Owner]) ||
                    (uint)a.Result>=NightRescue.Weights.Length || !Actor(a.Anchor) || !Actor(a.To) ||
                    (a.Anchor<0?a.Change<=0:a.Change>=0) || a.Change< -s.MaxTeam || a.Change>s.MaxTeam ||
                    a.Delta< -s.MaxTeam || a.Delta>s.MaxTeam || a.Aid>0 && (a.To<0 || a.Delta>0) ||
                    (uint)a.Blocked>6 || (uint)a.Overflow>512 || (uint)a.Aid>3) return false;
                NightRescue.Apply(a.Id,a.Result,a.Owner,s.Count,a.Starter,a.Anchor,a.Change,out int to,out int raw);
                if(a.Original!=to || a.Raw!=raw) return false;
                if(a.To<0) {
                    int count=UnitCount(GoalAt(a.Leg,a.Key%4));
                    if(a.Unit<1 || a.Unit>count || (uint)a.Spill>=count || a.Spill>0 && a.Delta>= -a.Spill) return false;
                } else if(a.Spill!=0 || a.Unit!=0) return false;
                int cap=a.To<0 && a.Key==Key?UnitHP(a.Unit-1):s.MaxTeam;
                if((uint)a.Left>cap || a.Prior<=a.Aid || a.Prior>cap || a.Overflow>0 &&
                    (a.Delta<0 || (a.To>=0 || a.Key==Key) && a.Left!=cap)) return false;
                if(a.Key==Key && !ValidRescueTrail(s,a)) return false;
                leg=a.Leg; last=a.At; roll=a.Root;
            }
            if(RescueRoll==0) return true;
            var first=s.Latest;
            return Responding(s) && !s.Healing && RescueNote.Accident(first) && first.From<s.Count &&
                first.Root==RescueRoll && !Mounted(first) && (uint)s.Actor<s.Count &&
                (Responders(first.From)&(1<<s.Actor))!=0 && s.TargetAt-s.PhaseTicks<=NightRescue.Windup &&
                s.Turn.Kind==Surprise.Normal && !GoldTicket.Applies(s.Turn);
        }
    }

    internal sealed partial class NightCombat
    {
        DrawBag dispatch;
        internal void RescueSeed(uint seed) => dispatch=new DrawBag(seed^0x83712561u);

        // A booked second contact keeps its place. This also excludes mixed
        // clothes, habits, parcels and direct card follow-ups. No fifth hit.
        void QueueRescue(Impact h)
        {
            if(!n.Rescues || n.Boss || n.Leg<NightRescue.FirstLeg || queue.Count!=0 || !RescueNote.Accident(h) ||
                n.Mounted(h) || s.Turn.Kind!=Surprise.Normal || GoldTicket.Applies(s.Turn)) return;
            int mask=n.Responders(h.From);
            if(mask==0) return;
            int owner=C.PickBit(dispatch,mask);
            n.RescueRoll=s.Roll;
            priority=-1;
            Hit(owner,owner,0,NightRescue.Start+NightRescue.Id(K(owner)));
            priority=0;
        }

        // Only the helper is visible during the run-up. Draw the remedy at
        // contact, then let normal redirection, shields and street rules run.
        void OpenRescue()
        {
            int seat=current.By;
            int result=NightRescue.Draw(dispatch.Pick(NightRescue.Faces));
            NightRescue.Apply(current.Code-NightRescue.Start,result,seat,Count,starter,root.To,root.Delta,
                out int to,out int raw);
            current=new Shot(seat,to,raw,current.Code,extra:result);
        }

        void LandRescue(Impact h)
        {
            n.RescueRoll=0;
            int index=n.RescueLog.Length;
            var line=n.Pack.Trail[n.Pack.Trail.Count-1];
            Array.Resize(ref n.RescueLog,index+1);
            n.RescueLog[index]=new RescueNote {
                Key=n.Key,Turn=s.Turn.Number,Root=h.Root,At=h.At,Owner=h.From,Starter=starter,
                Id=current.Code-NightRescue.Start,Result=current.Extra,Anchor=root.To,Change=root.Delta,
                Original=h.Original,Raw=h.Raw,To=h.To,Delta=h.Delta,Unit=line.To+1,Spill=C.Bits(line.Spill),
                Left=h.To<0?n.Pack.Life[line.To]:s.Team,Blocked=h.Blocked,Overflow=h.Overflow,Aid=h.Aid
            };
            Fire(h.From,current.Code,0,h.To);
        }
    }
}

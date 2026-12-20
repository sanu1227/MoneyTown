using System;
using C=Sillyeok.NightCatalog;

namespace Sillyeok
{
    // One adjustment to an existing skill contact. The base card, all defenses,
    // and the normal skill still resolve. No new attack or chain slot is spent.
    public static class NightTape
    {
        public const int Count=16, Faces=16, Clips=40;
        public static int Clip(int code,int result) => code/4*10+(code%4<3?2*(code%4):7)+result;
        public const int Holds=0, Backwards=1, Jackpot=2;
        public const string Title="테이프 개조";
        public const string Trigger="변형이 없을 때 구역마다 첫 보통 스킬 한 번";
        public static readonly string[] Names={
            "두 줄 폭죽","압박 붕대","소리 폭탄","착불 대포",
            "연고 발사기","구급 김밥","확성기 처방","약국 배달",
            "앙코르 포","맥박 박자","무한 박수","울림 배송",
            "유도 로켓","찾아가는 약통","신청곡 도착","주소 자동 완성"
        };
        public static readonly string[] Actions={"피해 추가","회복 추가","원래 효과 증폭","적은 피해 · 팀은 회복"};
        public static readonly string[] Parts={"심지","붕대","앰프","송장"};
        public static readonly string[] Results={"찰싹","거꾸로","한 롤 다!"};
        public static readonly string[] Powers={
            "위력 3   /   거꾸로 5",
            "위력 2 · 팀 체력 절반 이하면 5   /   거꾸로 3",
            "위력 2   /   거꾸로 4   /   대박 8",
            "기본 위력만큼   /   거꾸로 같은 양   /   대박 12"
        };
        static readonly int[] Normal={12,14,8,10};
        static readonly int[] Reverse={4,2,6,5};
        // Three outcome columns per skill. -1 uses the magnitude of the hit.
        static readonly int[] Strength={3,5,0, 2,3,0, 2,4,8, -1,-1,12};
        public const int Emergency=5;

        public static int Recipe(NightKit k,int slot)
        {
            if(slot<2 || slot>3 || k.Items[slot]<0) return -1;
            int family=k.Items[slot]/C.PerFamily;
            if(family==k.Weapon || family==C.Partners[k.Weapon]) return -1;
            return NightWork.Department(k.Weapon)*4+NightWork.Department(family);
        }
        public static int Weight(int recipe,int outcome) {
            if((uint)recipe>=Count || (uint)outcome>Jackpot) return 0;
            int skill=recipe%4;
            return outcome==Holds?Normal[skill]:outcome==Backwards?Reverse[skill]:Faces-Normal[skill]-Reverse[skill];
        }
        public static string Rate(int recipe,int outcome) =>
            (100m*Weight(recipe,outcome)/Faces).ToString("0.##",System.Globalization.CultureInfo.InvariantCulture)+"%";
        public static int Pick(int recipe,int face)
        {
            if((uint)face>=Faces || (uint)recipe>=Count) throw new ArgumentOutOfRangeException();
            int part=recipe%4;
            return face<Normal[part]?Holds:face<Normal[part]+Reverse[part]?Backwards:Jackpot;
        }

        // One nibble per leg in the kit. 0 means unused. Only the chosen skill,
        // outcome and the conditional bandage power are needed after the hit.
        public static int Mark(int slot,int result,bool low) => 1+slot-2+2*result+(low?6:0);
        public static int Slot(int mark) => 2+(mark-1)%2;
        public static int Outcome(int mark) => (mark-1)/2%3;
        public static bool Low(int mark) => mark>6;
        public static int Entry(NightKit k,int leg) => (k.TapeLog>>(4*leg))&15;
        public static int Encode(int recipe,int mark) => 1+recipe+Count*(mark-1);
        public static int Id(int hit) => (hit-1)%Count;
        public static int Read(int hit) => 1+(hit-1)/Count;
        public static bool ValidMark(int recipe,int mark) =>
            (uint)(mark-1)<12 && Weight(recipe,Outcome(mark))>0 &&
            (!Low(mark) || recipe%4==1 && Outcome(mark)==Holds);

        public static int Power(int recipe,int result,bool low,int raw)
        {
            if(Weight(recipe,result)==0) throw new ArgumentOutOfRangeException();
            if(recipe%4==1 && result==Holds && low) return Emergency;
            int value=Strength[3*(recipe%4)+result];
            return value<0?Math.Abs(raw):value;
        }
        public static int Change(int hit,int raw,int original)
        {
            int recipe=Id(hit),mark=Read(hit);
            if(hit<=0 || !ValidMark(recipe,mark) || raw==0 || raw< -512 || raw>512)
                throw new ArgumentOutOfRangeException();
            int result=Outcome(mark),weapon=recipe/4;
            bool hurt=weapon==0 || weapon==2 && raw<0 || weapon==3 && original<0;
            int power=Power(recipe,result,Low(mark),raw);
            return hurt==(result==Backwards)?power:-power;
        }
        public static bool Available(NightKit k,int leg) => k.Form<0 && Entry(k,leg)==0;
    }

    public sealed partial class NightState
    {
        public bool Taped;

        internal bool ValidTape(Frame s)
        {
            if(Taped && !Armbands) return false;
            for(int i=0;i<Kits.Length;i++) {
                var k=Kits[i];
                if(k.TapeLog==0) continue;
                if(!Taped || (uint)k.TapeLog>>(4*(Leg+1))!=0 ||
                    Round==0 && s.Phase==Phase.Draw && NightTape.Entry(k,Leg)!=0) return false;
                for(int leg=0;leg<=Leg;leg++) {
                    int mark=NightTape.Entry(k,leg);
                    if(mark==0) continue;
                    int slot=NightTape.Slot(mark);
                    if(C.RewardAt(slot)>leg*4+3 || k.FormSlot>=0 && C.RewardAt(k.FormSlot)<=leg*4 ||
                        !NightTape.ValidMark(NightTape.Recipe(k,slot),mark)) return false;
                }
            }
            int actors=0;
            foreach(var h in s.Hits) {
                if(h==null) return false;
                if(h.Tape==0) continue;
                if(!Taped || (uint)h.From>=Kits.Length || h.Partner!=-1 || h.Order!=0 || h.Cause!=Technique.Basic ||
                    h.Source!=0 || h.Combo!=0 || Mounted(h) || h.Raw==0 || (actors&(1<<h.From))!=0) return false;
                actors|=1<<h.From;
                var k=Kits[h.From];
                int mark=NightTape.Entry(k,Leg);
                if(mark==0 || k.FormSlot>=0 || h.Tape!=NightTape.Encode(NightTape.Recipe(k,NightTape.Slot(mark)),mark))
                    return false;
            }
            return true;
        }
    }

    internal sealed partial class NightCombat
    {
        DrawBag tapeFaces;
        internal void TapeSeed(uint seed) { tapeFaces=new DrawBag(seed^0x7ca4d953u); }

        void ApplyTape(Impact h,ref int amount)
        {
            if(playSlot<2 || playSlot>3 || h.Cause!=Technique.Basic || h.Partner>=0 || h.Raw==0 ||
                s.Turn.Kind!=Surprise.Normal || GoldTicket.Applies(s.Turn) || h.Combo!=0 || n.Mounted(h) ||
                n.CanDeliver && h.From!=n.Incoming.Sender) return;
            var k=K(h.From);
            if(!NightTape.Available(k,n.Leg)) return;
            int code=NightTape.Recipe(k,playSlot);
            int result=NightTape.Pick(code,tapeFaces.Pick(NightTape.Faces));
            bool low=code%4==1 && result==NightTape.Holds && s.Team*2<=s.MaxTeam;
            int stamp=NightTape.Mark(playSlot,result,low);
            k.TapeLog|=stamp<<(4*n.Leg);
            h.Tape=NightTape.Encode(code,stamp);
            amount+=NightTape.Change(h.Tape,h.Raw,h.Original);
        }
    }
}

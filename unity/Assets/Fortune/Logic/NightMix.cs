using System;
using C=Sillyeok.NightCatalog;

namespace Sillyeok
{
    // When none of the three garments forms a pair, every piece does
    // a different job. One draw supplies two independent faces, 4 x 8.
    public static class NightMix
    {
        public const int Start=C.Fare+1, Count=64, End=Start+Count-1, Faces=32, Windup=23;
        public const int Flag=1<<15;
        public static readonly string[] Names={
            "유도 폭죽","적군 의무실","공연 재방송","반대로 쏴",
            "셀프 폭죽","비상 도시락","거울 셀카","청개구리 약",
            "두 번 맞기","상처에 파스","따라쟁이","되감기",
            "옆자리 지뢰","간식 돌리기","같이 당해","너라도 살아"
        };
        public static readonly string[] Targets={"적","자신","직전 대상","옆 동료"};
        public static readonly string[] Coats={"피해 75%","회복 75%","직전과 같은 효과 75%","피해·회복 뒤집기 75%"};
        public static readonly string[] Soles={"불꽃창","구조화","탭 슈즈","반품화"};
        public static readonly string[] Boots={
            "위력 2 · 12.5%로 위력 6",
            "위력 2 · 팀 체력 절반 이하면 4",
            "직전 체력 변화만큼 · 최대 5",
            "위력 3 · 25%로 반대편에 배달"
        };
        public const string Rule="체력을 바꾼 첫 무기 타격 뒤 전투당 한 번 추가타";
        public static bool Is(int code) => code>=Start && code<=End;
        public static int Code(NightKit kit)
        {
            if(kit.Items[9]<0 || kit.Items[8]<0 || kit.Items[7]<0 || kit.Suit>=0) return -1;
            int Dept(int slot) => NightWork.Department(kit.Items[slot]/C.PerFamily);
            return Start+16*Dept(7)+4*Dept(8)+Dept(9);
        }
        public static int Head(int code) => (code-Start)/16;
        public static int Coat(int code) => (code-Start)/4%4;
        public static int Shoe(int code) => (code-Start)%4;
        public static string Label(int code) => Names[(code-Start)/4];
        public static string Detail(int code) => Targets[Head(code)]+" · "+Coats[Coat(code)]+" · "+Boots[Shoe(code)];
        public static bool Hurts(int code,int previous)
        {
            int body=Coat(code);
            return body==0 || body==2 && previous<0 || body==3 && previous>0;
        }
        public static int Anchor(int code,int seat,int seats,int last)
        {
            int head=Head(code);
            return head==0?-1:head==1?seat:head==2?last:(seat+1)%seats;
        }
        public static void Roll(int code,int face,int seat,int seats,int last,int change,bool low,out int to,out int value)
        {
            if(!Is(code) || (uint)face>=Faces || change==0 || change< -80 || change>80 ||
                seats<2 || seats>4 || (uint)seat>=seats || last< -1 || last>=seats)
                throw new ArgumentOutOfRangeException(nameof(face));
            to=Anchor(code,seat,seats,last);
            int shoe=Shoe(code), soleFace=face/4;
            int power=shoe==0?(soleFace==7?6:2):shoe==1?(low?4:2):shoe==2?Math.Min(5,Math.Abs(change)):3;
            if(shoe==3 && soleFace>=6) to=to<0?seat:-1;
            value=Hurts(code,change)==(face%4<3)?-power:power;
        }
    }

    public sealed partial class NightState
    {
        public bool MixedGear;
        public int MixAt, MixBy, MixRoll, PaidMix;
        public int FiredMix {
            get {
                int bits=0;
                for(int i=0;i<Kits.Length;i++) if(Kits[i].MixCount>0) bits|=1<<i;
                return bits;
            }
        }
        internal bool ValidMix(Frame s)
        {
            if(MixedGear && !Stunts || (uint)MixRoll>s.Roll || (uint)MixAt>s.Now || (uint)MixBy>=s.Count) return false;
            if((PaidMix&~FiredMix)!=0 || Settled<4 && PaidMix!=0 ||
                Settled>Leg && PaidMix!=FiredMix) return false;
            if(MixRoll==0) {
                if(MixAt!=0 || MixBy!=0) return false;
            } else if(!MixedGear || Key<15 || s.Phase==Phase.Draw || MixAt==0 ||
                NightMix.Code(Kits[MixBy])<0 || Kits[MixBy].MixFace==0 && (!Mixing(s) ||
                s.Actor!=MixBy || s.Healing || s.TargetAt-s.PhaseTicks>NightMix.Windup ||
                s.Latest==null || s.Latest.At!=MixAt || s.Latest.From!=MixBy ||
                s.Latest.Root!=MixRoll || s.Latest.Order!=0 || s.Latest.Delta==0)) return false;
            for(int i=0;i<Kits.Length;i++) {
                var k=Kits[i];
                if((uint)k.MixCount>Math.Max(0,Key-14) ||
                    ((k.Fired&NightMix.Flag)!=0)!=(k.MixCount>0) ||
                    ((k.Used&NightMix.Flag)!=0)!=(k.MixFace!=0) ||
                    k.MixCount>0 && (!MixedGear || NightMix.Code(k)<0) ||
                    NightMix.Is(k.Last) && (k.Last!=NightMix.Code(k) || k.At!=k.MixAt || k.MixFace==0)) return false;
                if(k.MixFace==0) {
                    if(k.MixAt!=0 || k.MixTarget!=0 || k.MixDelta!=0 || k.MixOriginal!=0 ||
                        k.MixRaw!=0 || k.MixAnchor!=0 || k.MixChange!=0 || k.MixHP!=0) return false;
                    continue;
                }
                if(MixRoll==0 || (uint)(k.MixFace-1)>=NightMix.Faces || k.MixAt<=0 || k.MixAt>s.Now ||
                    i==MixBy && k.MixAt<=MixAt || !Actor(k.MixTarget) ||
                    k.MixDelta< -s.MaxTeam || k.MixDelta>s.MaxTeam || (uint)(k.MixHP-1)>=s.MaxTeam ||
                    !Actor(k.MixAnchor) || k.MixChange==0 || k.MixChange< -s.MaxTeam || k.MixChange>s.MaxTeam) return false;
                NightMix.Roll(NightMix.Code(k),k.MixFace-1,i,s.Count,k.MixAnchor,k.MixChange,k.MixHP*2<=s.MaxTeam,
                    out int target,out int raw);
                if(k.MixOriginal!=target || k.MixRaw!=raw) return false;
            }
            return true;
        }
        public bool Mixing(Frame s) => MixedGear && MixRoll>0 && s.Roll==MixRoll && s.Streak==1 &&
            s.Phase==Phase.Fight && !s.Between && Kits[MixBy].MixFace==0;
    }

    internal sealed partial class NightCombat
    {
        void QueueMix(int owner,Impact h)
        {
            var k=K(owner);
            if(!n.MixedGear || playSlot!=1 || h.Delta==0 || (k.Used&NightMix.Flag)!=0) return;
            int code=NightMix.Code(k);
            if(code<0) return;
            // Reserve contact two before ordinary card reactions. No increase
            // to the existing four-contact cap and no recursive weapon roll.
            int face=Pick(NightMix.Faces);
            NightMix.Roll(code,face,owner,Count,h.To,h.Delta,s.Team*2<=s.MaxTeam,out int to,out int amount);
            priority=-1;
            Hit(owner,to,amount,code,0,face+1);
            priority=0;
            n.MixAt=s.Now; n.MixBy=owner; n.MixRoll=s.Roll;
        }
        void LandMix(Impact h,int hpBeforeImpact)
        {
            if(!NightMix.Is(current.Code)) return;
            int seat=h.From;
            var k=K(seat);
            // Expose the face only after it hits. A player reconnecting
            // during the windup knows which shoes, but not the next face.
            k.MixFace=current.Extra;
            k.MixAt=h.At; k.MixTarget=h.To; k.MixDelta=h.Delta;
            k.MixRaw=h.Raw; k.MixOriginal=h.Original;
            k.MixAnchor=s.Latest.To; k.MixChange=s.Latest.Delta;
            // An advance payment can restore team HP before h.Delta is measured.
            k.MixHP=hpBeforeImpact;
            k.MixCount++;
            Fire(seat,current.Code,NightMix.Flag,h.To);
        }
    }
}

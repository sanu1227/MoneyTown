using UnityEngine;
using C=Sillyeok.NightCatalog;
using H=Sillyeok.NightHabit;
using static Sillyeok.Board;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        bool HasHabits => OnNight && Trip.Habits;
        static readonly string[] HabitAxes={"반응","위력","변수"};
        static readonly string[] HabitShort={"재발","반성","상대 교대","교대와 반전"};
        static readonly string[] HabitBranches={"같은 곳에 같은 효과","같은 곳에 반대 효과","건너편에 같은 효과","건너편에 반대 효과"};
        static int HabitArt(int code) => (code-H.Start)/4;
        static string HabitOdds(int dept,int ending)
        {
            string outcome=H.Endings[ending];
            if(ending==H.Rush && dept>=0) outcome+=" ×"+H.Multiplier(dept,ending);
            return outcome+"   "+H.Rate(dept,ending);
        }
        string HabitTarget(int to) => to<0?"적":Shorten(NameOf(to),7);
        int HabitAim(int owner,NightKit k) => H.Aim(H.Department(k,4),k.Habit.Target,owner,game.Count);
        static int HabitKind(int owner,HabitNote note) => H.Kind(owner,note.Target,note.Delta);

        void TraitLink(NightKit kit,int axis)
        {
            int d=H.Department(kit,4+axis),code=H.Code(nightSeat,kit);
            ui.Words("직업병    /    "+(code<0?"첫인상을 기다리는 중":H.Label(code)),1016,608,480,45,24,Berry,Left);
            string what=d<0?"이 특성이 들어오면 "+HabitAxes[axis]+" 결정":
                axis==0?HabitBranches[d]:axis==1?H.Force[d]:HabitOdds(d,H.Flip)+"      "+HabitOdds(d,H.Rush);
            ui.Words(what,1016,663,485,58,22,Indigo,Left);
            Button("nightHabit","K    첫인상과 특성 조합 보기",1016,745,482,64,Sun,23);
        }

        void InspectHabit()
        {
            InspectSeats();
            var n=Trip; var k=n.Kits[nightSeat]; var a=k.Habit;
            int code=H.Code(nightSeat,k),type=HabitKind(nightSeat,a);
            bool known=a.Known && Present>=a.FirstAt+HitBeat.Flight;
            int third=H.Department(k,6);
            bool ready=known && code>=0,spent=ready && a.Mark(n.Leg)>0 && Present>=a.At+HitBeat.Flight;
            int tone=!known?Milk:a.Delta<0?0xffa881:Mint;
            ui.Box(46,294,406,510,Indigo,10);
            ui.Words("첫인상",74,305,350,49,24,tone);
            ui.Oval(248,455,220,220,Ink);
            ui.Oval(248,455,198,198,tone,6);
            if(known) ui.HabitPin(type,247,453,192,-6);
            else ui.Words("?",108,350,278,199,99,Sun);
            ui.Words(known?H.Impressions[type]:"첫 타 대기",71,574,355,57,34,White);
            ui.Words(known?HabitTarget(a.Target)+"   "+Plus(a.Delta):"첫 개인 카드로",69,633,359,52,28,tone);
            string where=known?C.Zone[n.Zones[a.FirstKey/4]]+"   ·   "+(a.FirstKey%4==3?"보스":(a.FirstKey%4+1)+"길")+
                "   "+a.FirstTurn+"턴":"체력이 바뀌면 기록해.";
            ui.Words(where,60,696,375,49,21,White);
            ui.Words(known?"원정 끝까지 기억해.":"합동기와 연쇄는 제외해.",66,747,361,45,20,Slate);

            for(int i=0;i<3;i++) {
                int slot=4+i, part=k.Items[slot],dept=H.Department(k,slot);
                float y=294+i*174;
                ui.Box(467,y,532,161,part<0?Indigo:Milk,9);
                if(part>=0) ItemIcon(part,537,y+80,103);
                else ui.Words("?",490,y+22,93,112,49,Slate);
                string source=part<0?Arrival(C.RewardAt(slot)):NightWork.Dept[dept]+"   ·   "+C.Label(part);
                ui.Words("특성 "+(i+1)+"     "+source,610,y+11,360,43,20,part<0?Slate:DeepSea,Left);
                string rule=part<0?i==0?"첫 특성을 받으면 시작":i==1?"기본 위력 3":"아직 반전·폭주 없음":
                    i==0?HabitBranches[dept]:i==1?H.Force[dept]:HabitOdds(dept,H.Rush);
                ui.Words(HabitAxes[i]+"   /   "+rule,609,y+50,367,57,24,part<0?White:Ink,Left);
                string hint=i==0?"첫인상과 같은 상대를 맞히면":i==1?"직업병 발동 직전 기준":"피해와 회복이 뒤집힐 수 있어.";
                ui.Words(hint,610,y+108,362,38,19,part<0?Slate:Indigo,Left);
            }
            float x=1016;
            ui.Box(x,294,534,510,Milk,10);
            ui.Box(x+13,307,508,67,Ink,9);
            ui.Words(ready?H.Label(code):"직업병",x+34,309,283,60,28,Sun,Left);
            ui.Words(!ready?"미완성":spent?"사용 완료":"발동 대기",x+302,309,188,60,22,Aqua,Right);
            if(ready) {
                int to=HabitAim(nightSeat,k);
                int key=spent?a.Key:n.Key;
                bool low=2*(spent?a.Health:game.Team)<=game.MaxTeam;
                int basic=H.Raw(k,key,low,spent?a.Charge:game.Charge,H.Plain);
                ui.Words(spent?"이번 구간에 나온 값":"지금 발동한다면",x+30,380,465,45,19,Indigo,Left);
                for(int j=0;j<3;j++) {
                    float row=430+68*j;
                    bool hit=spent && a.Ending==j;
                    ui.Box(x+22,row,487,58,hit?Sun:Indigo,7,hit?1:.10f);
                    if(H.Weight(third,j)==0) {
                        ui.Words(H.Endings[j]+"   /   세 번째 특성부터",x+39,row,445,55,20,Indigo,Left);
                        continue;
                    }
                    int amount=basic*H.Multiplier(third,j);
                    ui.Words(HabitOdds(third,j),x+37,row,264,56,21,Ink,Left);
                    ui.Words(HabitTarget(to)+"  "+Plus(amount),x+304,row,185,56,23,
                        (to<0)==(amount<0)?DeepSea:Berry,Right);
                }
                if(spent) ui.Words("실제    "+HabitTarget(a.To)+"   "+Plus(a.Change),x+31,638,467,61,28,Ink);
                else ui.Words("다시 맞힐 상대    "+HabitTarget(a.Target),x+31,638,467,61,24,Berry);
            } else {
                ui.Words("첫인상과 특성 1이 만나면",x+18,425,496,58,31,Ink);
                ui.Words("직업병 24개 중 하나가 생겨.",x+18,484,496,60,27,Berry);
                ui.Words("보통 턴에 같은 직원이나 적을 다시\n맞히면 두 번째 타격이 따라와.",x+27,556,480,109,23,Indigo);
            }
            for(int leg=0;leg<6;leg++) {
                float col=x+27+81*leg;
                int mark=leg==n.Leg && !spent?0:a.Mark(leg);
                ui.Box(col,715,70,64,leg==n.Leg?Sun:Indigo,5);
                ui.Words((leg+1)+"구간",col+2,717,66,28,16,leg==n.Leg?Ink:Slate);
                ui.Words(mark>0?H.Endings[mark-1]:"·",col+2,743,66,32,17,leg==n.Leg?Ink:mark==3?Sun:Aqua);
            }
            ui.Words("개인당 구간마다 한 번   ·   팀에서 한 턴에 한 명   ·   합작기, 탑승, 개조, 인계품, 짝짝이와 겹치면 다음 기회에 발동",
                56,817,1494,50,20,Milk,Left);
        }

        void FlyHabit(HitBeat beat,int code,Vector2 from,Vector2 to)
        {
            float t=beat.FlightProgress,fade=beat.Landed?.57f*(1-beat.Age/1.2f):1;
            Vector2 p=Vector2.Lerp(from,to,t);
            p.y-=42+Hop(t)*62;
            float r=feedback==1?0:Mathf.Lerp(-34,10,t);
            ui.Oval(p.x,p.y,91,91,Ink,0,fade*.8f);
            ui.HabitPin(HabitArt(code),p.x,p.y,83+12*beat.Shock,r,fade);
        }

        bool HabitBanner(HitBeat beat)
        {
            if(!HasHabits || beat.Recap) return false;
            var h=beat.Hit;
            bool show=h!=null && H.Is(h.Source-1) && beat.Age<13;
            if(!show && (!Trip.Repeating(game) || Present-game.Latest.At<9)) return false;
            int seat=show?h.From:game.Actor;
            var k=Trip.Kits[seat];
            int code=H.Code(seat,k);
            bool landed=show && beat.Landed;
            int tone=landed?ResultInk(h):Sun;
            string result=landed?H.Endings[k.Habit.Ending]+"   ›   "+StrikeTarget(h)+"  "+StrikeValue(h):
                "첫인상   "+H.First[HabitArt(code)]+"   /   "+HabitShort[H.Department(k,4)];
            ui.Badge(423,91,754,91,Ink,11);
            ui.Badge(434,102,208,70,tone,9);
            ui.HabitPin(HabitArt(code),478,136,61,landed?-9:6);
            ui.Words("직업병",516,104,109,65,24,Ink);
            ui.Words(Shorten(NameOf(seat),7)+"   ·   "+H.Label(code),659,93,486,46,24,White);
            ui.Words(result,655,137,498,40,21,tone);
            return true;
        }
    }
}

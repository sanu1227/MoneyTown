using UnityEngine;
using static Sillyeok.Board;
using D=Sillyeok.NightDodge;
using C=Sillyeok.NightCatalog;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        bool dodgePanel;
        int pitcherSeat=-1, courtLeg=-1;
        bool HaveCourt => OnNight && Trip.Dodges && Trip.Leg>=D.FirstLeg;
        bool CourtStreet => HaveCourt && !Trip.Boss && Trip.Leg<D.FirstLeg+D.Legs;
        DodgeNote OpenDodgeNote(int leg)
        {
            var a=Trip.DodgeAt(leg);
            return a.Seen && (a.Key!=Trip.Key || game.Phase==Phase.Result ||
                Present>=a.At+HitBeat.Flight)?a:default;
        }
        void CourtFocus()
        {
            courtLeg=pitcherSeat=-1;
            if(!dodgePanel || !HaveCourt) return;
            if(Trip.Returning(game)) {
                pitcherSeat=game.Latest.From; nightSeat=game.Actor;
                return;
            }
            int leg=Mathf.Min(3,Trip.Leg);
            var a=OpenDodgeNote(leg);
            if(!a.Seen && leg==3 && !CourtStreet) a=OpenDodgeNote(2);
            if(!a.Seen) return;
            courtLeg=a.Leg; pitcherSeat=a.Pitcher; nightSeat=a.Owner;
        }
        void SwitchCourt()
        {
            dodgePanel=!dodgePanel;
            tunePanel=kickPanel=drinkPanel=charmPanel=false;
            CourtFocus();
            JumpSheet(6);
        }
        bool CourtAction(string id)
        {
            if(!ReadingNight || nightTab!=6 || !HaveCourt) return false;
            if(id=="nightCourt") { SwitchCourt(); return true; }
            if(!dodgePanel) return false;
            if(id.StartsWith("nightPitcher",System.StringComparison.Ordinal) &&
                int.TryParse(id.Substring(12),out int seat) && (uint)seat<game.Count && seat!=nightSeat) {
                pitcherSeat=seat; courtLeg=-1; return true;
            }
            if(id.StartsWith("nightCatch",System.StringComparison.Ordinal) &&
                int.TryParse(id.Substring(10),out int leg) && leg>=2 && leg<=3) {
                var a=OpenDodgeNote(leg);
                if(a.Seen) { courtLeg=leg; nightSeat=a.Owner; pitcherSeat=a.Pitcher; }
                return true;
            }
            return false;
        }

        int CurrentPitcher => (uint)pitcherSeat<game.Count && pitcherSeat!=nightSeat?pitcherSeat:(nightSeat+1)%game.Count;
        void ShiftPitcher(int dir)
        {
            int seat=CurrentPitcher;
            do seat=(seat+dir+game.Count)%game.Count; while(seat==nightSeat);
            pitcherSeat=seat; courtLeg=-1;
        }
        // Keep all available outfit pages one key away. Press the current
        // page key again to return to the three equipment pieces.
        void GearLinks(string title)
        {
            float left=HaveTools?68:HaveShoes?207:267;
            float step=HaveTools?(HaveShoes?125:156):HaveShoes?119:140;
            if(!HaveTools) ui.Words(title,77,304,left-86,61,26,Ink,Left);
            Button("nightDrinkSwitch",drinkPanel?"G   옷 조합":"G   리필",left,307,step-9,56,drinkPanel?Sun:Aqua,20);
            Button("nightCourt",dodgePanel?"Z   옷 조합":"Z   피구",left+step,307,step-9,56,dodgePanel?Sun:Aqua,20);
            Button("nightKeyring",charmPanel?"Q   옷 조합":"Q   키링",left+step*2,307,step-9,56,charmPanel?Sun:Aqua,20);
            if(HaveShoes) Button("nightShoe",kickPanel?"E   옷 조합":"E   퇴근 슛",left+step*3,307,step-9,56,kickPanel?Sun:Aqua,20);
            if(HaveTools) Button("nightTune",tunePanel?"F   옷 조합":"F   수리",left+step*(HaveShoes?4:3),307,step-9,56,tunePanel?Sun:Aqua,20);
        }

        string CourtState(int leg)
        {
            if(Trip.IsStreetTrial && Trip.Leg!=leg) return "연습 밖";
            if(Trip.Leg<leg) return "도착 전";
            if(Trip.Leg>leg || Trip.Boss || game.Phase==Phase.Result) return "발동 없음";
            return Trip.Returning(game) || Trip.DodgeAt(leg).Seen?"날아오는 중":"기회 남음";
        }
        static string ThrowDetails(DodgeNote a)
        {
            string detail=a.Blocked>0?"    방어 "+a.Blocked:a.Overflow>0?"    초과 "+a.Overflow:
                a.Aid>0?"    선회복 +"+a.Aid:"";
            if(a.Spill>0) return "기본 "+CallValue(a.Original,a.Raw)+"   ›   "+(a.Spill+1)+"마리에 걸쳐 적 체력 "+Plus(a.Delta)+detail;
            return "기본 "+CallValue(a.Original,a.Raw)+"   ›   "+(a.To<0?"적":"팀")+" 체력 "+
                (a.Left-a.Delta)+" → "+a.Left+detail;
        }
        void CourtSheet()
        {
            InspectSeats();
            int catcher=nightSeat,pitcher=CurrentPitcher;
            int id=D.Id(Trip.Kits[pitcher],Trip.Kits[catcher]),coat=D.Coat(id);
            bool match=D.Match(id);
            DodgeNote a=courtLeg<0?default:OpenDodgeNote(courtLeg);
            if(a.Seen && (a.Pitcher!=pitcher || a.Owner!=catcher)) a=default;
            Paper(46,291,662,551,Milk);
            GearLinks(D.Title);
            ui.Words("던진 사람",78,375,153,53,23,Ink,Left);
            float step=447f/(game.Count-1);
            for(int i=0,slot=0;i<game.Count;i++) {
                if(i==catcher) continue;
                Button("nightPitcher"+i,Shorten(NameOf(i),6),238+step*slot++,375,step-8,51,i==pitcher?Sun:Aqua,20);
            }
            ui.Badge(80,445,164,150,Ink,9);
            ui.Badge(86,451,152,138,Indigo,7);
            float bob=feedback>0?Mathf.Sin(Clock*4):0;
            ui.CourtBall(id,161,515+bob*6,143,-12+bob*5);
            ui.Words(Shorten(NameOf(pitcher),6)+"  스킬 2    ·    "+NightWork.Dept[D.Dept(id)],267,441,410,39,20,DeepSea,Left);
            ui.Words(D.Label(id)+"    ×    "+D.Throws[coat],264,482,417,60,28,Ink,Left);
            ui.Words(Shorten(NameOf(catcher),6)+"  작업복    ·    "+NightWork.Dept[coat],267,543,410,40,20,Berry,Left);
            ui.Box(79,604,598,47,Ink,6);
            ui.Words("위력    "+D.PowerText[D.Ball(id)]+"    /    X는 첫 타 변화량, 최대 6",90,604,576,47,20,Sun);
            for(int leg=2;leg<=3;leg++) {
                float x=78+305*(leg-2);
                var ticket=OpenDodgeNote(leg);
                bool hot=ticket.Seen && Area("nightCatch"+leg,x,668,294,143);
                bool active=ticket.Seen && a.Seen && ticket.Leg==a.Leg;
                ui.Box(x,668,294,143,hot?Aqua:active?Sun:Ink,8);
                ui.Box(x+5,673,284,133,Indigo,6);
                ui.Words((leg+1)+"구간   "+(ticket.Seen?ThrowPair(ticket.Pitcher,ticket.Owner):CourtState(leg)),
                    x+14,680,266,36,20,active?Sun:White,Left);
                if(ticket.Seen) {
                    ui.CourtBall(ticket.Id,x+49,755,81,6);
                    ui.Words(DodgeName(ticket),x+91,714,186,43,23,ThrowHue(ticket.Result),Left);
                    ui.Words(CallValue(ticket.To,ticket.Delta)+"   ›",x+91,754,186,40,22,Milk,Left);
                } else ui.Words(C.Zone[Trip.Zones[leg]],x+16,722,261,71,21,Slate,Left);
            }
            Paper(734,291,818,551,Indigo);
            ui.Words(a.Seen?(a.Leg+1)+"구간   ·   "+a.Turn+"턴":"피구 한 번에",772,305,312,60,31,Sun,Left);
            ui.Words(match?"같은 부서    ·    받아치기 80%":"다른 부서    ·    받아치기 60%",1084,311,423,53,22,match?Mint:Milk,Right);
            for(int i=0;i<D.Loose.Length;i++) {
                float y=374+i*48;
                bool hit=a.Seen && a.Result==i;
                int hue=ThrowHue(i);
                ui.Box(771,y,741,43,hit?hue:Ink,4);
                ui.Words(D.Names[i],786,y,134,43,21,hit?Ink:hue,Left);
                ui.Words(D.Rate(i,match),920,y,144,43,22,hit?Ink:hue,Right);
                ui.Words(i==D.Return?D.Aim[coat]:D.Rules[i],1086,y,410,43,20,hit?Ink:Milk,Left);
            }
            Dashes(774,676,733,Slate);
            if(a.Seen) {
                ui.Words("첫 타  "+Plus(a.Change)+"   ›   "+DodgeName(a)+"     "+ThrowScore(a),776,684,729,51,25,Sun,Left);
                ui.Words(ThrowDetails(a),776,735,733,44,22,White,Left);
            } else {
                bool live=Trip.Returning(game) && game.Actor==catcher && game.Latest.From==pitcher;
                ui.Words(live?"받았다!   닿으면 결과 공개":"보통 턴에 친구에게 공이 가면 한 번 더 던져.",776,686,729,48,24,Sun,Left);
                ui.Words("3·4구간 일반전에서 각 한 번   ·   금박과 예약된 추가타 제외",776,733,729,44,21,Milk,Left);
            }
            ui.Words((coat>=2?"체력 변화가 0이면 회복으로 복사    /    ":"")+
                "1~"+game.Count+" 받는 사람"+(game.Count>2?"     [  ] 던진 사람":""),776,778,729,42,20,Slate,Left);
        }
    }
}

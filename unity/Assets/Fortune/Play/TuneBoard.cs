using UnityEngine;
using static Sillyeok.Board;
using T=Sillyeok.NightTune;
using C=Sillyeok.NightCatalog;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        bool tunePanel;
        int tuneLeg=-1,tuneMate=-1;
        bool HaveTools => OnNight && Trip.Tunes && T.Available(Trip.Leg);
        TuneNote OpenTune(int leg)
        {
            var a=Trip.TuneAt(leg);
            return a.Seen && (a.Key!=Trip.Key || game.Phase==Phase.Result ||
                Present>=a.At+HitBeat.Flight)?a:default;
        }
        int Technician => (uint)tuneMate<game.Count && tuneMate!=nightSeat?tuneMate:(nightSeat+1)%game.Count;
        void ReadRepair(TuneNote a)
        {
            if(!a.Seen) return;
            nightSeat=a.Owner; tuneMate=a.Mate; tuneLeg=a.Leg;
        }
        void SwitchTools()
        {
            tunePanel=!tunePanel;
            kickPanel=dodgePanel=drinkPanel=charmPanel=false;
            tuneLeg=tuneMate=-1;
            if(tunePanel) {
                if(Trip.Tuning(game)) {
                    nightSeat=game.Actor;
                    tuneMate=game.Latest.Partner;
                } else ReadRepair(OpenTune(Trip.Leg));
            }
            JumpSheet(6);
        }
        void MoveTech(int dir)
        {
            int candidate=(Technician+dir+game.Count)%game.Count;
            if(candidate==nightSeat) candidate=(candidate+dir+game.Count)%game.Count;
            tuneMate=candidate; tuneLeg=-1;
        }
        bool TuneAction(string id)
        {
            if(!HaveTools) return false;
            if(id=="nightTune" && CanRead && comparing && !ReadingNight) {
                NightSheet(true); SwitchTools(); return true;
            }
            if(!ReadingNight || nightTab!=6) return false;
            if(id=="nightTune") { SwitchTools(); return true; }
            if(!tunePanel) return false;
            if(id.StartsWith("nightTech",System.StringComparison.Ordinal) &&
                int.TryParse(id.Substring(9),out int mate) && (uint)mate<game.Count && mate!=nightSeat) {
                tuneMate=mate; tuneLeg=-1; return true;
            }
            if(id.StartsWith("nightFix",System.StringComparison.Ordinal) &&
                int.TryParse(id.Substring(8),out int leg) && T.Available(leg)) {
                ReadRepair(OpenTune(leg)); return true;
            }
            return false;
        }

        string RepairStatus(int leg)
        {
            if(Trip.IsRehearsal && leg!=Trip.Leg) return "연습 밖";
            if(Trip.Leg<leg || Trip.Leg==leg && !Trip.Boss) return "보스 대기";
            if(Trip.Leg>leg || game.Phase==Phase.Replay || game.Phase==Phase.Result) return "발동 없음";
            if(Trip.Tuning(game) || Trip.TuneAt(leg).Seen) return "수리 중";
            return Trip.Dispensed?"기회 끝":"첫 합동기";
        }
        void RepairSheet()
        {
            InspectSeats();
            int mate=Technician;
            int id=T.Id(Trip.Machine,Trip.Kits[nightSeat],Trip.Kits[mate]);
            int hat=Trip.Kits[nightSeat].Items[7],trait=Trip.Kits[mate].Items[5];
            var note=OpenTune(tuneLeg);
            bool marked=note.Seen && note.Owner==nightSeat && note.Mate==mate;
            int hue=T.Aligned(id)?Sun:Aqua;
            Paper(46,291,662,551,Milk);
            GearLinks(T.Title);
            ui.Box(72,380,611,159,Ink,9);
            ui.Box(80,388,139,143,Indigo,6);
            ui.RepairUnit(Trip.Machine,148,458,142,feedback>0?Mathf.Sin(Clock*2.6f)*4:0);
            ui.Words(C.Machine[Trip.Machine],243,386,425,49,28,Milk,Left);
            ui.Item(hat,258,459,43);
            ui.Words(Shorten(NameOf(nightSeat),5)+"   "+C.Label(hat),292,438,374,39,22,White,Left);
            ui.Item(trait,258,505,43);
            ui.Words(Shorten(NameOf(mate),5)+"   "+C.Label(trait)+"   ·   "+NightWork.Dept[T.Dept(id)],
                292,482,371,44,21,Aqua,Left);
            ui.Words("위는 모자 주인    /    아래는 수리 담당   [  ]",81,543,590,41,21,Indigo,Left);
            float step=607f/(game.Count-1);
            for(int i=0,p=0;i<game.Count;i++) {
                if(i==nightSeat) continue;
                float x=78+step*p++;
                bool hot=Area("nightTech"+i,x,583,step-8,65);
                bool selected=mate==i;
                ui.Badge(x,583,step-8,65,selected?Ink:hot?Sun:Indigo,8);
                ui.Portrait(true,game.Players[i].Hero,x+7,584,63,false);
                ui.Words(Shorten(NameOf(i),5),x+67,583,step-83,63,23,selected?Sun:hot?Ink:White);
            }
            ui.Words("조합만 비교할 수 있어. 실제 두 사람은 추첨으로 정해져.",77,652,613,51,21,Ink);
            for(int leg=T.FirstLeg;leg<T.FirstLeg+T.Legs;leg++) {
                float x=78+(leg-T.FirstLeg)*202;
                var receipt=OpenTune(leg);
                bool hot=receipt.Seen && Area("nightFix"+leg,x,713,193,100);
                bool active=marked && tuneLeg==leg;
                ui.Box(x,713,193,100,active?Ink:hot?Sun:receipt.Seen?Aqua:0xd8d5c8,8);
                ui.Words((leg+1)+"구간"+(receipt.Seen?"  ●":""),x+4,718,185,39,21,active?Sun:Ink);
                ui.Words(receipt.Seen?T.Outcome(receipt.Id,receipt.Result):RepairStatus(leg),
                    x+4,760,185,40,22,active?White:Indigo);
            }

            Paper(735,291,819,551,Ink);
            ui.Words("수리 한 번에",769,303,254,51,29,Milk,Left);
            ui.Words("X = "+T.Power(id)+(T.Aligned(id)?"    ·    같은 부서 +2 포함":"    ·    같은 부서면 +2"),
                1034,303,480,51,23,hue,Right);
            for(int j=0;j<T.Outcomes;j++) {
                float y=360+j*43;
                bool chosen=marked && note.Result==j;
                ui.Box(761,y,767,40,chosen?Sun:Indigo,5);
                ui.Words(j==T.Stock?"순정":T.Outcome(id,j),772,y,156,40,20,chosen?Ink:Milk,Left);
                ui.Words(T.Rate(id,j),919,y,164,40,20,chosen?Ink:j>=T.Warranty?Sun:Aqua,Right);
                ui.Words(T.Rule(id,j),1103,y,410,40,20,chosen?Ink:White,Left);
            }
            if(marked) {
                ui.Words((note.Leg+1)+"구간   "+note.Turn+"턴     "+TuneNumbers(note),
                    767,717,754,48,22,Sun,Left);
                ui.Words(TuneActual(note),766,766,752,49,24,Aqua,Left);
            } else {
                ui.Words("4~6구간 보스전   ·   첫 합동기의 기계 한 번만 수리해.",769,713,758,51,23,Sun,Left);
                ui.Words("보통 턴만 해당해. 금박이거나 첫 타로 끝나면 수리할 수 없어.",769,762,757,57,21,Milk,Left);
            }
        }
    }
}

using UnityEngine;
using static Sillyeok.Board;
using T=Sillyeok.NightTandem;
using C=Sillyeok.NightCatalog;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        bool duetSheet;
        int actLeg=-1;

        TandemNote VisibleAct(int leg)
        {
            var a=Trip.TandemAt(leg);
            return a.Seen && (a.Key<Trip.Key || game.Phase==Phase.Result || Present>=a.At+HitBeat.Flight)?a:default;
        }

        void ToggleActSheet()
        {
            duetSheet=!duetSheet;
            actLeg=duetSheet?Trip.Leg:-1;
        }

        void OpenWork()
        {
            NightSheet(true,"nightWork");
            nightTab=4;
            if((uint)workSubject<game.Count) nightSeat=workSubject;
            if(Trip.Tandems && sample?.Tandem==true) {
                nightSeat=sample.Employee;
                ToggleActSheet();
            }
        }

        bool ActAction(string id)
        {
            if(!ReadingNight || nightTab!=4 || !Trip.Tandems) return false;
            if(id=="nightDuet") { ToggleActSheet(); return true; }
            if(!duetSheet || !id.StartsWith("nightAct",System.StringComparison.Ordinal)) return false;
            if(id=="nightActPreview") actLeg=-1;
            else if(int.TryParse(id.Substring(8),out int i) && i>=1 && i<=Trip.Leg && VisibleAct(i).Seen)
                actLeg=actLeg==i?-1:i;
            return true;
        }

        // A boss can already have awarded the next trait. Use it to preview
        // the next district only, keeping each old pair of pins intact.
        int PreviewLeg {
            get {
                int leg=Trip.Leg;
                if(leg==0 || Trip.Boss && leg<5 && T.Id(Trip.Kits[0],Trip.Kits[1],leg+1)>=0) return leg+1;
                return leg;
            }
        }

        void ActSheet()
        {
            var a=VisibleAct(actLeg);
            Paper(47,291,767,550,Milk);
            Paper(833,291,722,550,Ink);
            if(a.Seen) ActStub(a);
            else ActPreview();

            // The five windows double as shortcuts for the original actors.
            for(int i=1;i<6;i++) {
                float x=67+(i-1)*147;
                var note=VisibleAct(i);
                bool hot=note.Seen && Area("nightAct"+i,x,753,138,68);
                bool picked=note.Seen && actLeg==i;
                bool done=i<Trip.Leg || i==Trip.Leg && Trip.Boss;
                int fill=hot?Sun:picked?Aqua:note.Seen?Ink:0xdde3ef;
                int ink=hot || picked || !note.Seen?Indigo:White;
                ui.Box(x,753,138,68,fill,6);
                ui.Words((i+1)+"구역",x+5,753,128,33,18,ink);
                ui.Words(note.Seen?T.Outcomes[note.Result]:done || Trip.IsRehearsal && i!=Trip.Leg?"—":"대기",
                    x+4,782,130,36,19,ink==White?ActHues[note.Result]:ink);
            }

            ui.Words("콤비가 나왔다면?",860,302,412,65,32,Sun,Left);
            Button("nightDuet","J   부업·합작  ›",1270,307,255,49,Milk,22);
            for(int i=0;i<T.Results;i++) {
                float y=374+i*60;
                bool hit=a.Seen && a.Result==i;
                int hue=ActHues[i],ink=hit?Ink:hue;
                ui.Box(857,y,674,54,hit?hue:Indigo,6);
                ui.Words(T.Outcomes[i],869,y,143,52,21,ink);
                ui.Words(T.Rate(i),1016,y,95,52,22,ink,Right);
                ui.Words(T.Rules[i],1140,y,370,52,21,hit?Ink:Milk,Left);
            }
            ui.Words("2구역부터 구역당 한 번. 일반전 기계가 돈 뒤\n금박·돌발 탑승이 없는 첫 보통 표 합동기에 발동해.",
                867,742,647,82,21,White,Left);
        }

        void ActPreview()
        {
            var n=Trip;
            int leg=PreviewLeg,slot=T.Slot(leg);
            var k=n.Kits[nightSeat];
            int first=T.Role(k,leg);
            if(first<0) {
                ui.Clapper(1,433,415,200,1,8);
                ui.Words("첫 특성은 첫 보스에서",72,527,713,66,37,Ink);
                ui.Words("내 특성이 표적을 정하고 짝꿍의 특성이 효과를 정해.\n우리 둘을 바꿔 읽으면 같은 특성으로 다른 사고가 나.",
                    76,601,706,103,23,Indigo);
                return;
            }
            string title=leg==Trip.Leg && VisibleAct(leg).Seen?"이미 공연한 구역":leg==Trip.Leg && n.Boss?"일반전 종료":"조합 미리 보기";
            ui.Words((leg+1)+"구역   /   "+title,75,301,700,43,24,Indigo,Left);
            ui.Box(68,349,722,84,Ink,8);
            ItemIcon(k.Items[slot],117,391,69);
            ui.Words(NameOf(nightSeat)+"   ·   "+C.Label(k.Items[slot]),168,351,598,42,24,White,Left);
            ui.Words(NightWork.Dept[first]+"     표적    "+T.Targets[first],169,390,592,40,22,DeptColor[first],Left);
            int row=0;
            for(int i=0;i<game.Count;i++) {
                if(i==nightSeat) continue;
                int id=T.Id(k,n.Kits[i],leg);
                if(id<0) continue;
                float y=446+91*row++;
                ui.Box(69,y,721,83,0xdfe6fa,6);
                ui.Clapper(id,121,y+34,93,1,-6);
                ui.Words(NameOf(i),176,y+2,206,39,22,Ink,Left);
                ui.Words(C.Label(n.Kits[i].Items[slot]),176,y+38,213,40,20,Indigo,Left);
                ui.Words(T.Names[id],400,y+1,375,41,24,Ink,Left);
                ui.Words(NightWork.Dept[id%4]+"   "+T.Effects[id%4],400,y+40,374,37,20,Indigo,Left);
            }
            ui.Words("위에서 주인공을 바꾸거나 아래에서 지난 대본을 열어 봐.",73,714,715,32,19,Berry,Left);
        }

        string ActTarget(TandemNote a) => a.To<0?C.Stage[a.Stage(Trip)]:NameOf(a.To);
        string ActSum(TandemNote a) => a.Spill>0?(a.Spill+1)+"마리 합계":ActTarget(a);
        static string ActChange(TandemNote a)
        {
            string line=a.Planned==a.Raw?"위력 "+Plus(a.Raw):"사탕 두 배  "+Plus(a.Planned)+" → "+Plus(a.Raw);
            if(a.Blocked>0) line+="   ·   방어 "+a.Blocked;
            if(a.Aid>0) line+="   ·   선회복 "+a.Aid;
            if(a.Overflow>0) line+="   ·   초과 "+a.Overflow;
            return line;
        }

        string ActHealth(TandemNote a)
        {
            string target=a.Spill>0?"주 표적 "+ActTarget(a):a.To<0?ActTarget(a):"팀 체력";
            return target+"   "+a.Prior+" → "+a.Left+(a.Spill>0?"    외 "+a.Spill+"마리 각 -1":"");
        }

        void ActStub(TandemNote a)
        {
            int slot=T.Slot(a.Leg);
            ui.Words((a.Leg+1)+"구역   "+C.Zone[Trip.Zones[a.Leg]]+"   /   "+(a.Key%4+1)+"길 "+a.Turn+"턴",75,304,487,52,23,Indigo,Left);
            Button("nightActPreview","조합 보기  ›",590,306,193,49,Sun,21);
            ui.Box(69,371,720,99,Ink,7);
            ui.Clapper(a.Id,134,414,115,.85f,5);
            ui.Words(PairLabel(a),207,373,325,49,30,Sun,Left);
            ui.Words(Pair(a.Lead,a.Mate),208,420,543,44,24,White,Left);
            ui.Words(ActRate(a),528,375,239,44,22,ActHues[a.Result],Right);
            for(int i=0;i<2;i++) {
                float x=71+365*i;
                int code=Trip.Kits[i==0?a.Lead:a.Mate].Items[slot];
                int role=i==0?a.Id/4:a.Id%4;
                ui.Box(x,485,350,85,DeptColor[role],7);
                ItemIcon(code,x+47,526,72);
                ui.Words(C.Label(code),x+96,486,246,43,23,Ink,Left);
                ui.Words(NightWork.Dept[role]+(i==0?"    표적":"    효과"),x+96,525,244,42,19,Indigo,Left);
            }
            string reason=a.Result==T.Swap?"배역 교환   ›   "+T.Names[a.Roles]:
                a.Result>=T.Payday?T.Rules[a.Result]:T.Targets[a.Id/4]+"    /    "+T.Effects[a.Id%4];
            if(a.Original!=a.To) reason+="    /    "+(a.Original<0?"적":NameOf(a.Original))+" 대신 맞음";
            ui.Words(reason,77,576,705,47,24,Indigo,Left);
            ui.Words(ActChange(a),77,623,697,46,23,Indigo,Left);
            ui.Box(69,677,720,63,0xdde6fb,6);
            ui.Words(ActHealth(a),85,677,472,61,23,Ink,Left);
            ui.Words((a.Spill>0?"합계":a.To<0?"":NameOf(a.To))+"   "+Plus(a.Delta),567,676,199,60,29,a.Delta<0?Berry:DeepSea,Right);
        }
    }
}

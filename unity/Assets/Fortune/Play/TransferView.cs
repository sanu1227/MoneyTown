using UnityEngine;
using static Sillyeok.Board;
using C=Sillyeok.NightCatalog;
using X=Sillyeok.NightTransfer;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        bool baseSkillView;
        bool HasTram(Impact h) => OnNight && Trip.Transferred(h);

        string PassengerName(int seat,TransferNote a)
        {
            var k=Trip.Kits[seat];
            if(a.Result==X.Friend)
                return NameOf(a.Guest)+"   ·   "+C.Part[Trip.Kits[a.Guest].Items[a.Slot]];
            if(a.Result==X.Both) return C.Part[k.Items[2]]+"  +  "+C.Part[k.Items[3]];
            if(a.Result>=X.Eject) return TramCases[a.Result];
            return C.Part[k.Items[a.Result+2]];
        }

        // Conditional order of this bag only. The encounter can end before
        // it empties, and the opening hit must leave a live target.
        static string TramOrder(NightKit k)
        {
            int d=X.Denominator(k);
            return d==0?"무기 사용 완료":d==1?"마지막 카드가 무기입니다.":"남은 카드 "+d+"장   ·   무기가 마지막이면 환승";
        }

        // A current transformation is what the odds badge on the left
        // will draw. Show that card first and keep transfer one tap away.
        bool SkillFirst(NightKit k)
        {
            bool active=(OpenCards(k)&8)!=0 && k.FormSlot==3 && (k.Used&NightKit.FormFlag)==0;
            return baseSkillView!=active;
        }

        // Leave the original tape and transformation panel accessible even
        // when slot 3 now links to a transfer.
        void TransferSwitch(NightKit k)
        {
            string title=SkillFirst(k)?"환승 확률 보기":k.Form<0 && HasTape?"개조 확률 보기":"변형 조합 보기";
            Button("nightTram",title+"     ›",1150,433,354,47,Indigo,21);
        }

        void TransferDetails(NightKit k)
        {
            var a=Trip.Transfer(nightSeat);
            int id=a.Seen && Present>=a.At+HitBeat.Flight?a.Result:-1;
            string label=id>=0?"환승 완료   ·   "+PassengerName(nightSeat,a):TramOrder(k);
            ui.Words(label,1011,599,499,44,22,Berry,Left);
            for(int i=0;i<X.Count;i++) {
                float x=1011+252*(i%2),y=648+49*(i/2);
                bool selected=i==id;
                ui.Box(x,y,246,45,selected?TramColors[i]:Indigo,5);
                ui.Tram(i,x+25,y+22,49);
                ui.Words(X.Names[i],x+49,y,110,44,18,selected?Ink:White);
                ui.Words(X.Rates[i],x+160,y,79,44,18,selected?Ink:TramColors[i]);
            }
            ui.Words(id>=0?"이번 전투의 환승을 썼어.": "마지막 무기의 첫 타로 끝나지 않으면 한 번",1012,797,496,35,19,Indigo,Left);
        }

        void TransferHeadline(Impact h)
        {
            var a=Trip.Transfer(h.From);
            int id=a.Result,hue=TramColors[id];
            if(SimpleFight) { effectLabel=X.Names[id]; return; }
            ui.Box(470,148,660,50,Ink,9);
            ui.Box(482,152,239,40,hue,6);
            ui.Tram(id,507,169,65);
            ui.Words("환승   ·   "+X.Names[id],542,151,176,42,20,Ink);
            ui.Words("환승",729,151,105,42,21,hue);
            ui.Words(PassengerName(h.From,a),842,151,273,42,21,White);
        }

        void FlyTram(HitBeat beat,int code,Vector2 from,Vector2 to)
        {
            int id=code-X.Start+X.Eject;
            float t=beat.FlightProgress,side=from.x<to.x?-1:1;
            float hop=Hop(t);
            var center=Vector2.Lerp(from,to,t)+Vector2.down*(PathBend(beat,from,to)*hop*.47f);
            if(beat.Hit.From==beat.Hit.To)
                center=to+new Vector2((from.x<800?1:-1)*79*hop,-117*hop);
            float size=116+beat.Shock*25;
            float fade=beat.Landed?.72f*(1-beat.Age/1.2f):1;
            ui.Tram(id,center.x,center.y,size,side*(id==X.Miss?98:23)*hop,fade);
        }
    }
}

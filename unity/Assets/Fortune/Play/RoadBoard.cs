using UnityEngine;
using static Sillyeok.Board;
using C=Sillyeok.NightCatalog;
using R=Sillyeok.NightRoad;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        bool HasTraffic => OnNight && Trip.Traffic;

        void RoadForecast(bool brief)
        {
            var n=Trip;
            int id=R.Effect(n.Zone,n.Round);
            string power=id==R.Pad?"방어막 +2":R.Reactions[id];
            if(brief) {
                bool on=Area("nightTraffic",56,628,342,104);
                ui.Box(56,628,342,104,on?Sun:Indigo,10);
                ui.Words("H   "+R.Vehicles[n.Zone]+"   /   "+power,64,628,326,38,21,on?Ink:Sun);
                ui.Words(R.Chances[n.Round],64,661,326,33,18,on?Ink:White);
                ui.Words("두 배·합동기 명중  ›  다른 적도 피해 1",61,691,331,37,17,on?Indigo:Aqua);
            } else {
                bool on=Area("nightTraffic",47,234,1069,52);
                ui.Badge(47,234,1069,52,on?Sun:Ink,8);
                ui.Words("H   "+R.Vehicles[n.Zone]+"    /    "+power,68,231,402,54,22,on?Ink:Sun,Left);
                ui.Words(R.Chances[n.Round],468,232,622,52,22,on?Indigo:White,Right);
            }
        }

        string LaneName(int target) => target<0?"적 무리":NameOf(target);

        void InspectRoads()
        {
            var n=Trip;
            int z=n.Zone;
            bool practiceBoss=n.IsRehearsal && n.Boss;
            Paper(42,205,1514,165,Milk);
            ui.Box(54,216,245,142,Indigo,8);
            ui.Panorama(Roads[z],.5f,62,222,229,129);
            ui.Oval(176,333,180,24,Ink,0,.48f);
            ui.Midway(new RideMotion(new RoadMotion(z,176,338,.83f,feedback==0?0:Clock)));
            ui.Words("긴급 출동    /    "+R.Vehicles[z],335,214,938,62,32,Ink,Left);
            ui.Words("길마다 보통 턴의 첫 적 기본기에 한 번 출동해. 장비가 표적을 바꾸면 실제로 맞은 쪽이 기준이야.",
                336,275,1195,41,22,Indigo,Left);
            ui.Words("마지막 일격이면 추가 효과는 없어. 출동할 차례가 오기 전에 길을 통과할 수도 있어.",
                336,314,1195,41,21,DeepSea,Left);
            for(int i=0;i<3;i++) {
                int eff=R.Effect(z,i);
                float x=45+509*i;
                int paint=RoadHue(i);
                var p=n.Passes[i];
                bool here=n.Round==i,passed=n.Round>i || game.Phase==Phase.Result || Replay && here;
                int key=n.Leg*4+i;
                bool played=n.WinnerAt(key)>=0;
                // Use the public stamp only after contact, even when the
                // employee opens the register on either of the flight ticks.
                bool landed=p.Hit && (!here || p.At+HitBeat.Flight<=Present);
                string phase=practiceBoss?"연습 제외":landed?"도착":p.Seen?"접근 중":
                    passed?played?"출동 전 종료":"건너뜀":here?"이번 길":"다음 길";
                Paper(x,394,486,445,Milk,9);
                ui.Box(x+10,404,466,76,Ink,7);
                ui.Words((i+1)+"길    "+R.Reactions[eff],x+27,405,288,70,29,paint,Left);
                ui.Words(phase,x+302,405,157,71,22,White,Right);
                ui.Words(R.Rules[eff],x+21,487,444,49,23,Indigo);
                int dir=landed && p.HasEffect?R.Direction(i,p.Face):-1;
                for(int j=0;j<3;j++) {
                    float left=x+20+j*149;
                    int faces=R.Weight(i,j);
                    ui.Box(left,549,144,89,j==dir?Ink:paint,8,faces>0?1:.38f);
                    ui.Words(j==0?"맞은 쪽":j==1?"반대쪽":"양쪽",left,550,144,41,21,j==dir?White:Indigo);
                    ui.Words(faces==0?"—":RoadRate(i,j),left,586,144,46,26,j==dir?paint:Ink);
                }
                Dashes(x+22,659,437,Indigo);
                if(p.Seen) {
                    ui.Words("예고    "+LaneName(p.Aim),x+21,669,445,46,22,Indigo);
                    if(landed) {
                        ui.Words("실제    "+LaneName(p.To)+"   "+Plus(p.Delta),x+19,711,447,49,26,
                            p.Aim!=p.To?Berry:Ink);
                        ui.Words(dir<0?"전투 종료   /   추가 효과 없음":RoadCaption(p,dir,i),
                            x+21,762,445,54,22,DeepSea);
                    } else ui.Words("도착 후 효과가 정해져.",x+22,723,438,65,23,Ink);
                } else {
                    string note=practiceBoss?"보스 연습은 일반전을 건너뛰어.":passed?played?
                        "출동할 틈 없이 전투 종료":"팀 체력이 다 떨어져 보스전으로 이동":here?
                        "첫 적 기본기를 기다리는 중":"이 길에 들어서면 출동을 기다려.";
                    ui.Words(note,x+24,678,437,116,22,Indigo);
                }
            }
        }
    }
}

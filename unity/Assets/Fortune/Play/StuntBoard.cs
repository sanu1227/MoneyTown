using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        bool HasStunts => HasWork && Trip.Stunts;
        void BoardingNotice()
        {
            var n=Trip;
            if(!Street || !n.Stunts || sample!=null || !game.Picking) return;
            bool used=n.StuntRoll!=0,ready=NightStunt.Ready(game) && game.Turn.Gilded==0;
            bool hot=Area("nightRide",1390,90,187,52);
            ui.Box(1390,90,187,52,hot?Milk:ready?Sun:Ink,8,.96f);
            ui.Words(used?"F7   탑승 끝":ready?"F7   탑승 예정":"F7   놀이기구",1393,90,181,51,20,hot||ready?Ink:Milk);
            if(hot) {
                string note=used?n.StuntTitle+" 종료":game.Turn.Gilded!=0?"금박 우선":ready?"다음 보통 표에 탑승":"한 마리 잡으면 대기";
                ui.Box(1196,148,381,47,Ink,8,.96f);
                ui.Words(note,1204,148,365,46,20,Aqua);
            }
        }

        bool BoardingCall(HitBeat beat)
        {
            var n=Trip;
            if(!n.Stunts || n.StuntRoll==0) return false;
            bool took=n.Mounted(beat.Hit) && beat.Landed && beat.Age<14;
            bool fresh=n.Mounted(game) && Present-n.StuntAt>=5;
            if(!fresh && !took) return false;
            int seat=n.StuntBy,id=n.StuntId;
            string owner=NameOf(seat);
            string text=took?StrikeTarget(beat.Hit)+"   "+StrikeValue(beat.Hit):
                NightStunt.Effect(id);
            int label=NightStunt.To[id]==NightStunt.Opponent?NightStunt.Force[id]<0?Mint:Coral:
                NightStunt.Force[id]>0?Mint:Coral;
            ui.Badge(429,93,742,89,Ink,15);
            ui.Badge(442,101,198,73,label,12);
            ui.Words(n.StuntTitle,450,98,177,45,24,Ink);
            ui.Words(NightStunt.Rate(id),449,137,183,31,18,Ink);
            ui.Words(owner+"    “"+NightStunt.Lines[id]+"”",644,93,493,48,24,Milk);
            ui.Words((took?"결과    ":"위력 "+n.StuntPower+"    /    ")+text,644,137,487,40,22,label);
            return true;
        }

        void InspectRides()
        {
            var n=Trip;
            int zone=n.Zone,leg=n.Leg;
            var k=n.Kits[nightSeat];
            int rank=NightWork.Rank(k),bonus=NightStunt.Bonus(zone,k);
            int motor=NightStunt.Motor[zone];
            int accent=motor==4?Sun:DeptColor[motor];
            InspectSeats();
            Paper(47,291,575,551,Milk);
            ui.Box(64,307,540,74,Ink,8);
            ui.Words(NightStunt.Local[zone],86,308,336,69,32,Sun,Left);
            ui.Words(NightStunt.Props[leg],389,311,192,66,22,White,Right);
            ui.Words("주력    "+NightWork.Dept[NightWork.Department(k.Main)],72,394,246,49,23,Indigo);
            ui.Box(321,394,277,49,accent,7);
            ui.Words(NightStunt.MotorText(zone),323,393,274,50,23,Ink);
            int hero=game.Players[nightSeat].Hero;
            StuntDisplay(hero,leg);
            ui.Box(75,690,518,79,Ink,9);
            ui.Words("기본 2  +  장비 단계 "+rank+"  +  구역 "+bonus,77,690,512,43,21,White);
            ui.Words("탑승 위력  "+NightStunt.Base(zone,k)+(leg==3?"   + 직전 변화":leg==5?"   + 승차권 "+n.Tickets:""),
                78,728,509,38,23,Sun);
            ui.Words("변형, 2세트, 3세트를 갖출 때마다 1단계 상승",62,778,536,47,19,Ink);

            Paper(643,291,908,551,White);
            ui.Words("돌발 탑승",682,302,316,60,33,Indigo,Left);
            ui.Words("이번 원정    "+n.StuntCount+"회",1047,307,460,57,23,Berry,Right);
            ui.Words(NightStunt.Trigger,683,361,827,47,24,Ink,Left);
            for(int i=0;i<4;i++) {
                int id=leg*4+i;
                bool picked=n.StuntRoll!=0 && n.StuntId==id;
                float y=421+72*i;
                ui.Box(670,y,852,64,picked?Sun:0xe7e9f6,7);
                ui.Box(681,y+7,116,50,Ink,6);
                ui.Words(NightStunt.Rate(id),682,y+4,114,54,23,Sun);
                ui.Words(NightStunt.Names[id],823,y,294,61,24,Ink,Left);
                ui.Words(NightStunt.Effect(id),1131,y,363,61,24,Indigo,Right);
            }
            string state=n.Boss?"보스전은 도장을 쓴 합작기가 나와.   F6":n.StuntRoll!=0?
                NameOf(n.StuntBy)+"   /   "+n.StuntTitle+"    ·    위력 "+n.StuntPower+
                (n.Arrived?"    →    "+(n.StuntTo<0?"적":NameOf(n.StuntTo))+" "+(n.StuntDelta==0?"변화 없음":Plus(n.StuntDelta)):" 탑승 중"):
                game.Turn.Gilded!=0?"금박 효과 때문에 이번 경기에는 쉬어.":
                game.Phase==Phase.Replay || game.Phase==Phase.Result?"이번 길은 탑승 없이 끝났어.":
                NightStunt.Ready(game)?"첫 적 퇴장! 보통 표로 움직일 직원을 기다려.":"장비와 방어막에 따라 실제 결과는 달라져.";
            ui.Words(NightStunt.Extras[leg],674,707,846,55,22,Ink);
            ui.Box(672,767,845,54,Indigo,8);
            ui.Words(state,685,768,819,51,22,White);
        }

        static RideMotion StuntModel(int hero,int leg,float x,float y,float size)
        {
            // Scale the whole prop, not just the rider. The live fight clamps
            // changes to an actor's height before applying the prop scale.
            float lift=(leg==0?40:leg==3?17:7)*size;
            var view=new StuntMotion(new Vector2(x,y),lift,128,1,.46f,size,1,0,Colors[hero]);
            return new RideMotion(leg,view);
        }

        void StuntDisplay(int hero,int leg,float x=334,float y=663,float size=1)
        {
            var model=StuntModel(hero,leg,x,y,size);
            ui.Midway(model);
            ui.Crew(hero,leg==0?3:1,x,y,128*size,false,y-model.Stunt.Feet.y,leg==4?18:0,White,rim:2*size);
            ui.Midway(model,true);
        }
    }
}

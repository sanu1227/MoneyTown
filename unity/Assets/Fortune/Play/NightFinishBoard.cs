using System;
using UnityEngine;
using static Sillyeok.Board;
using C=Sillyeok.NightCatalog;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        readonly NightFinish[] stopHistory=new NightFinish[24];
        int stopKey=-1;
        bool stopsReceived;
        float stopAt;

        // The room resolves the hit two ticks before the picture. Gate
        // the stamp, the ticket, the log and the detail button together.
        bool BeforeLanding => game.Phase!=Phase.Result && game.Latest!=null &&
            Present<game.Latest.At+HitBeat.Flight;
        bool PendingWin => Replay && BeforeLanding && game.Enemy==0;
        int TicketDisplay => Trip.Tickets-(PendingWin && Trip.Boss && !Trip.Final?1:0);

        void ResetStops()
        {
            Array.Clear(stopHistory,0,stopHistory.Length);
            stopKey=-1;
            stopsReceived=false;
        }

        void ObserveStops()
        {
            var n=Trip;
            if(n.IsRehearsal || game.Turn==null || stopsReceived) return;
            if(game.Phase==Phase.Result && n.Finishes!=null && n.Finishes.Length>0) {
                foreach(var row in n.Finishes) stopHistory[row.Key]=row;
                stopsReceived=true;
            } else if((Replay || game.Phase==Phase.Result) && !stopHistory[n.Key].Hit.Seen && !BeforeLanding)
                stopHistory[n.Key]=NightFinish.Read(game);
        }

        bool HasStop(int key) => (uint)key<24 && stopHistory[key].Hit.Seen && RouteOutcome(key)>=0;

        // A defeat can skip the rest of a district. Do not substitute an
        // older match when the last one is missing after a reconnect.
        int PreviousStop()
        {
            if(!OnNight || Trip.IsRehearsal) return -1;
            for(int key=Trip.Key-1;key>=0;key--)
                if((Trip.Visited&(1<<key))!=0) return HasStop(key)?key:-1;
            return -1;
        }

        void PreviousButton(int key,float x,float y,bool compact)
        {
            var row=stopHistory[key];
            string title=row.Boss?"보스전":C.StreetNames[(int)row.Goal(Trip)];
            string result=row.Won?row.Boss?" 승리":" 통과":" 패배";
            Button("nightPrevious",compact?"Home   직전 전투  ›":"Home   직전 전투    ·    "+title+result+"  ›",
                x,y,compact?280:574,70,Indigo,24);
        }

        void OpenPrevious()
        {
            int previous=PreviousStop();
            if(previous<0) return;
            if(!ReadingNight) NightSheet(true,"nightPrevious");
            JumpSheet(1,false);
            SelectStop(previous);
        }

        void SelectStop(int key)
        {
            stopKey=HasStop(key)?key:-1;
            stopAt=Clock;
        }

        void ShiftStop(int direction)
        {
            int start=stopKey<0?(direction<0?24:-1):stopKey;
            for(int step=1;step<=24;step++) {
                int key=(start+step*direction+24)%24;
                if(!HasStop(key)) continue;
                FocusStop(key);
                return;
            }
        }

        void FocusStop(int key)
        {
            SelectStop(key);
            string id="nightStop"+key;
            for(int i=0;i<options.Count;i++) if(options[i].Id==id) {
                focus=i; focusMouse=false; break;
            }
        }

        // Use the final hit records that all seats receive, including rejoiners.
        // Equal HP keeps the earlier fight. HasStop excludes hits still in flight.
        void ClosestStops(out int win,out int loss,out int seen)
        {
            win=loss=-1; seen=0;
            for(int key=0;key<stopHistory.Length;key++) {
                if(!HasStop(key)) continue;
                seen++;
                var row=stopHistory[key];
                if(row.Won) {
                    if(win<0 || row.Team<stopHistory[win].Team) win=key;
                } else if(loss<0 || row.Left<stopHistory[loss].Left) loss=key;
            }
        }

        void SelectClosest(bool won)
        {
            ClosestStops(out int win,out int loss,out _);
            int key=won?win:loss;
            if(key>=0) FocusStop(key);
        }

        void StopAction(string id)
        {
            if(!ReadingNight || nightTab!=1 || Trip.IsRehearsal) return;
            if(id=="nightStopWin" || id=="nightStopLoss") SelectClosest(id=="nightStopWin");
            else if(id=="nightStopBack") SelectStop(-1);
            else if(id=="nightStopPrev") ShiftStop(-1);
            else if(id=="nightStopNext") ShiftStop(1);
            else if(int.TryParse(id.Substring(9),out int key) && HasStop(key)) SelectStop(key);
        }

        static bool Ruling(NightFinish row) => row.Cause==Technique.Overtime;
        string StopRival(NightFinish row,bool source)
        {
            int id=source?row.Attacker(Trip):row.Hit.Stage(Trip);
            string name=C.Stage[id];
            if(row.Boss || row.Goal(Trip)==StreetGoal.Waves) return name;
            int unit=(source?row.By:row.Hit.Unit)-1;
            int count=NightState.UnitCount(row.Goal(Trip));
            for(int i=0;i<count;i++) if(i!=unit && NightState.StreetArt(row.Stage(Trip),i)==id)
                return name+(unit<i?"A":"B");
            return name;
        }
        string LastMover(NightFinish row)
        {
            if(Ruling(row)) return BlackTicket.Ends(row.Hit.Ticket)?TurnTable.Name(game,row.Hit.Ticket):"무작위 판정";
            return row.From<0?StopRival(row,true):NameOf(row.From);
        }
        string LastTarget(NightFinish row)
        {
            var h=row.Hit;
            if(Ruling(row)) return h.To<0?"상대":"우리 팀";
            if(h.To==row.From) return "본인";
            return h.To<0?StopRival(row,false):NameOf(h.To);
        }

        string StopMove(NightFinish row)
        {
            var h=row.Hit;
            if(Ruling(row)) return BlackTicket.Ends(h.Ticket)?"검은 표 한 장으로 승패 확정":"시간 종료    ·    무작위 판정";
            if(row.Boss && row.Cause==Technique.NightSpecial && h.Source==C.Rival+1 && h.Order==0)
                return C.StageMove[row.Stage(Trip)];
            if(PeakPair(h,out var a)) return PairLabel(a);
            string name=h.Source==0 && h.Combo==0 && h.Tape==0 && h.Ride==0 && h.Partner==0?
                row.Cause==Technique.NightSpecial?"고유기":h.Delta>0?"회복":h.To==row.From?"자폭":
                h.To>=0 && row.From>=0?"오발":"공격":PeakCause(h,false);
            return (row.Double?"두 배    ":"")+name;
        }

        string StopHeadline(NightFinish row)
        {
            var h=row.Hit;
            string from=LastMover(row);
            if(h.Partner>0) from+=" + "+NameOf(h.Partner-1);
            if(!Ruling(row) && h.To==row.From && h.Spill==0)
                return from+"    "+(h.Delta>0?"자가 회복  ":"자폭!  ")+Plus(h.Delta);
            return from+"   ›   "+(h.Spill>0?(h.Spill+1)+"마리 합계":LastTarget(row))+"  "+Plus(h.Delta);
        }

        string StopScore(NightFinish row)
        {
            if(row.Boss) return row.Key==23?(row.Won?"최종 보스전 승리":"최종 보스전 패배"):
                row.Won?"승리   ·   승차권 +1":"보스전 패배";
            int need=Trip.NeedAt(row.Key);
            if(!row.Won) return "체력 소진   ·   보스전 직행";
            if(!row.FinishedJob(Trip)) return "상대 전원 퇴장!";
            if(row.Goal(Trip)==StreetGoal.Tug) return "줄 위치   "+Plus(row.Prior-NightBooth.Finish)+"   →   +"+NightBooth.Finish;
            return "목표   "+row.Prior+"   →   "+row.Score+" / "+need;
        }

        void StopScene(NightFinish row,int zone)
        {
            var h=row.Hit;
            bool self=h.To==row.From,single=self || Ruling(row),hurt=h.Delta<0;
            if(row.Boss) ui.Art(NightGrounds[zone],-1,57,633,328,190);
            else ui.Panorama(Roads[zone],row.Key%4*.5f,57,633,328,190);
            ui.Box(57,633,328,190,Ink,0,.21f);
            float jump=feedback==0?0:Hop(Mathf.Clamp01((Clock-stopAt)/.32f));
            const float feet=810;
            // A ruling hits a whole side. Do not imply that a randomly
            // selected teammate or one of the remaining enemies did it.
            if(Ruling(row) && (!row.Boss || !row.Won)) {
                ui.Art("Broadcast",2,131,644,180,172,false,.91f,18);
                ui.Prop(BlackTicket.Ends(h.Ticket)?ParkProp.GoldenTicket:ParkProp.Token,
                    new Vector2(195,729-7*jump),149,149,14+14*jump);
                ui.Words(Plus(h.Delta),215,675,165,92,47,Sun,border:4,rotation:7);
                return;
            }
            if(!single) {
                float from=143+7*jump;
                ui.Oval(from,feet,100,18,Ink,opacity:.59f);
                if(row.From<0) ui.Rival(row.Attacker(Trip),from,feet,158,127,true,1,5*jump,rim:2);
                else ui.Crew(game.Players[row.From].Hero,hurt?5:2,from,feet,143,false,4*jump,5*jump,rim:2);
            }
            float who=single?221:300;
            ui.Oval(who,feet,112,17,Ink,opacity:.59f);
            if(hurt) ui.Art("Broadcast",2,who-74,670,148,148,false,.95f,18);
            else ui.Oval(who,738,133,133,Mint,opacity:.72f);
            if(h.To<0) ui.Rival(h.Stage(Trip),who,feet-6*jump,161,127,false,1,-9,rim:2);
            else ui.Crew(game.Players[h.To].Hero,hurt?3:1,who,feet,143,!self,6*jump,hurt?-8:2,rim:2);
            ui.Words((h.Spill>0?"총 ":"")+Plus(h.Delta),single?221:145,636-7*jump,148,63,48,hurt?Sun:Mint,border:4,rotation:7);
        }

        string StopNote(NightFinish row)
        {
            var h=row.Hit;
            string ticket=PeakEvent(h);
            if(Ruling(row) && !BlackTicket.Ends(h.Ticket))
                return "시간이 끝나면 남은 체력과 관계없이 승패가 결정됩니다.";
            if(row.Won && row.Goal(Trip)>=StreetGoal.Relay && row.FinishedJob(Trip)) {
                string pool=(h.To<0?"적":"팀")+"  "+row.PoolBefore+" → "+(h.To<0?row.Left:row.Team);
                return ParadeResult(row)+"    /    "+pool;
            }
            if(h.Spill>0) return "주 표적 "+Plus(h.Delta+h.Spill)+"   ·   다른 "+h.Spill+"마리 각 -1"+
                (ticket==""?"":"    /    "+ticket);
            if(h.To>=0 && row.Won) return "팀 회복으로 목표 달성"+(PeakPair(h,out _)?"    /    "+ticket:"");
            if(Trip.Bands!=null && Trip.Bands.Length==6 && Trip.Bands[row.Key/4].At==h.At) {
                var band=Trip.Bands[row.Key/4];
                return NightBand.Outcome(game.Turn.Level,band.Face)+"    /    "+BandEffectText(game.Turn.Level,band);
            }
            if(row.Aid>0) return "피격 직전 먼저 회복  +"+row.Aid;
            if(ticket!="") return ticket;
            if(h.To==row.From) return row.From<0?"적 자폭":"자기 공격에 맞아 탈락";
            if(row.Boss) return "";
            return C.Orders[(int)row.Goal(Trip)];
        }

        void StopPanel(NightFinish row)
        {
            var h=row.Hit;
            int leg=row.Key/4,zone=Trip.Zones[leg],tone=row.Won?Aqua:Coral;
            ui.Box(45,621,1510,214,Ink,14);
            ui.Box(50,626,1500,204,Indigo,11);
            StopScene(row,zone);
            string title=(leg+1)+"구역   "+C.Zone[zone]+"   /   "+(row.Boss?"보스":
                (row.Key%4+1)+"길   "+C.StreetNames[(int)row.Goal(Trip)]);
            ui.Words(title,411,630,434,50,23,Sun,Left);
            ui.Words(h.Turn+"턴   "+(h.Order+1)+"타",917,630,139,50,21,Slate,Right);
            ui.Words(StopHeadline(row),408,675,653,57,31,White,Left);
            ui.Words(StopMove(row)+(h.Spill>0?"     ·     주 표적  "+LastTarget(row):""),411,733,648,40,23,tone,Left);
            string note=StopNote(row);
            if(note!="") ui.Words(note,411,772,648,46,21,Milk,Left);
            ui.Box(1082,638,452,180,Ink,9);
            if(row.Boss) {
                ui.Words(StopScore(row),1107,651,403,65,30,tone,Left);
                ui.Words(row.Won?"남은 팀 체력":"남은 보스 체력",1107,731,253,56,23,Slate,Left);
                ui.Words((row.Won?row.Team:row.Left).ToString(),1361,730,150,58,32,White,Right);
                return;
            }
            ui.Box(1099,654,92,40,tone,4);
            ui.Words(row.Won?"통과":"실패",1099,653,92,40,22,Ink);
            ui.Words(StopScore(row),1202,645,313,56,24,tone,Right);
            ui.Words("남은 팀 체력",1107,700,253,52,23,Slate,Left);
            ui.Words(row.Team.ToString(),1361,698,150,55,32,row.Won?White:Coral,Right);
            string remains=row.Left>0?"남은 적 체력  "+row.Left+(row.Won?"   ·   퇴장":""):
                "모두 소탕!";
            ui.Words(remains,1107,755,403,48,23,White,Left);
        }

        // Special encounters replace the map's base goal on entry.
        // Never present the fallback as a scheduled fight.
        string RouteGoal(int leg,int road)
        {
            var n=Trip;
            int key=leg*4+road;
            if((n.Visited&(1<<key))==0) {
                if(key<n.Key) return "—";
                if(key>n.Key && !n.IsRehearsal && (road==0?n.Parades:road==1?n.Booths:n.Detours)) return "미정";
            }
            return C.StreetNames[(int)n.GoalAt(leg,road)];
        }

        static string StopLocation(int key) => (key/4+1)+"구역 "+(key%4==3?"보스":(key%4+1)+"길");

        void RouteFooter()
        {
            if(Trip.IsRehearsal) return;
            ClosestStops(out int win,out int loss,out int seen);
            if(seen==0) return;
            ui.Words("전투 기록   "+seen+"개",53,841,221,53,21,Milk,Left);
            Button("nightStopWin",win<0?"승리 기록 없음":",   "+StopLocation(win)+"   승리  ›",
                285,845,321,46,Aqua,21,win>=0);
            Button("nightStopLoss",loss<0?"패배 기록 없음":".   "+StopLocation(loss)+"   패배  ›",
                624,845,326,46,Coral,21,loss>=0);
            Button("nightStopBack","노선 설명",971,845,166,46,Milk,20,stopKey>=0);
            Button("nightStopPrev","[   이전 경기",1153,845,183,46,Aqua,20);
            Button("nightStopNext","]   다음 경기",1353,845,193,46,Aqua,20);
        }

        void RouteCard(int leg)
        {
            var n=Trip;
            int zone=n.Zones[leg],boss=zone*4+3,end=leg*4+3,won=RouteOutcome(end);
            bool current=leg==n.Leg && game.Phase!=Phase.Result;
            float x=46+leg*253;
            Paper(x,204,241,402,current?Sun:Milk,7);
            ui.Words((leg+1)+"   "+C.Zone[zone],x+11,210,219,57,25,Ink);
            ui.Panorama(Roads[zone],.5f,x+10,266,221,91);
            for(int j=0;j<3;j++) {
                int key=leg*4+j,win=RouteOutcome(key);
                float y=363+j*43;
                bool here=current && n.Round==j;
                bool view=HasStop(key),hot=view && Area("nightStop"+key,x+10,y,221,40);
                bool chosen=stopKey==key;
                int shade=win==1?DeepSea:win==0?Berry:here?Ink:Indigo;
                string prefix=win==1?"통과":win==0?"실패":here?"지금":key<n.Key?"생략":(j+1)+"길";
                ui.Box(x+10,y,221,40,hot || chosen?Ink:shade,6);
                if(chosen || hot) ui.Box(x+13,y+3,215,34,hot?Aqua:Sun,5);
                int ink=chosen || hot?Ink:here?Sun:White;
                ui.Words(prefix+"   "+RouteGoal(leg,j),x+15,y,view?189:211,39,19,ink);
                if(view) ui.Words("›",x+202,y-1,26,38,25,ink);
            }
            bool can=HasStop(end),peek=can && Area("nightStop"+end,x+9,492,223,104);
            bool bright=peek || stopKey==end;
            if(bright) {
                ui.Box(x+8,492,225,104,Ink,8);
                ui.Box(x+11,495,219,98,peek?Aqua:Sun,6);
            }
            ui.Rival(boss,x+49,584,78,83,false,leg>n.Leg?.7f:1);
            ui.Words(C.Stage[boss],x+87,494,138,50,19,Ink);
            string label=won==1?"승리":won==0?"패배":current?"현재 구역":"예정";
            ui.Box(x+91,547,129,37,won==1?DeepSea:won==0?Berry:current?Indigo:Ink,5);
            ui.Words(label+(can?"   ›":""),x+91,546,129,37,19);
        }
    }
}

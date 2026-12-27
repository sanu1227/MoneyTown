using System;
using UnityEngine;
using static Sillyeok.Board;
using C=Sillyeok.NightCatalog;
using H=Sillyeok.NightHighlight;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        static readonly int[] PeakOrder={H.Damage,H.Recovery,H.Friendly,H.EnemyHeal};
        static readonly string[] PeakLabels={"적 피해","적 회복","오발","팀 회복"};
        static string ScoreLabel(int col) => col==H.Friendly?"오발 피해":PeakLabels[col];
        int peakSeat=-1,peakGood,peakBad;
        float goodAt,badAt;
        bool ShowPeaks => OnNight && game.Phase==Phase.Result && !Trip.IsRehearsal && Trip.HasHighlights;
        bool PeakKeys(Func<KeyCode,bool> down)
        {
            if(!ShowPeaks) return false;
            if(peakSeat>=0 && (down(KeyCode.Escape) || down(KeyCode.JoystickButton1))) {
                Activate("nightPeakBack"); return true;
            }
            for(int i=0;i<game.Count;i++) if(down(KeyCode.Alpha1+i) || down(KeyCode.Keypad1+i)) {
                Activate("nightPeak"+i); return true;
            }
            if(peakSeat>=0 && down(KeyCode.P)) { Activate("nightPeakSave"); return true; }
            if(peakSeat>=0 && (down(KeyCode.Q) || down(KeyCode.E))) {
                int alternate=down(KeyCode.Q)?
                    (peakGood==H.Damage?H.Recovery:H.Damage):
                    (peakBad==H.Friendly?H.EnemyHeal:H.Friendly);
                Activate("nightPeakCol"+alternate);
                return true;
            }
            return false;
        }

        void PeakAction(string id)
        {
            if(!ShowPeaks) return;
            if(id=="nightPeakSave") {
                if(peakSeat>=0) PrintPeaks();
                return;
            }
            if(id=="nightPeakBack") {
                if(peakSeat<0) return;
                ReturnToResult("nightPeak"+(ShortResult?me:peakSeat));
                peakSeat=-1;
                buffered=0;
                return;
            } else if(id.StartsWith("nightPeakCol",StringComparison.Ordinal)) {
                if(peakSeat<0 || !int.TryParse(id.Substring(12),out int col) || (uint)col>=H.Columns) return;
                if(H.Helps(col)) { peakGood=col; goodAt=Clock; }
                else { peakBad=col; badAt=Clock; }
                return;
            } else {
                if(!int.TryParse(id.Substring(9),out int seat) || (uint)seat>=game.Count) return;
                peakSeat=seat;
                peakGood=Trip.BestSide(seat,true);
                peakBad=Trip.BestSide(seat,false);
                goodAt=badAt=Clock;
            }
            focus=buffered=0;
            ClearChoices(options);
        }

        void PeakPair()
        {
            NightTop(NameOf(peakSeat)+"의 한 방","");
            Button("nightPeakBack",ShortResult?"Esc   결산으로":"Esc   전체 기록",1323,22,224,59,Milk,23);
            float span=819f/game.Count;
            for(int i=0;i<game.Count;i++) {
                float x=283+span*i;
                bool hot=Area("nightPeak"+i,x,18,span-12,67);
                int ink=hot || i==peakSeat?Ink:White;
                ui.Badge(x,20,span-12,63,hot?Sun:i==peakSeat?Aqua:Indigo,8);
                ui.Words((i+1)+"   "+NameOf(i),x+11,21,span-34,59,23,ink);
            }
            Button("nightPeakSave",PeakPrinted?"P   저장 폴더":"P   사진 저장",1109,22,194,59,PeakPrinted?Aqua:Sun,23);
            ui.Box(0,101,1600,625,Ink,0,.42f);
            for(int side=0;side<2;side++) {
                bool left=side==0;
                float x=left?51:813;
                int col=left?peakGood:peakBad;
                int accent=left?Aqua:Coral;
                Paper(x,122,734,590,Milk,0);
                ui.Box(x+5,127,724,84,Ink);
                ui.Words(left?"Q   활약":"E   사고",x+18,133,133,70,27,accent,Left);
                for(int j=0;j<2;j++) {
                    int index=PeakOrder[2*side+j];
                    float a=x+151+j*282;
                    bool hot=Area("nightPeakCol"+index,a,137,273,61);
                    int tone=hot || col==index?Ink:White;
                    ui.Box(a,137,273,61,hot?Sun:col==index?accent:Indigo,8);
                    ui.Words(PeakLabels[index],a+19,138,127,60,25,tone,Left);
                    ui.Words("총 "+game.Players[peakSeat].Stat(index),a+145,137,108,61,24,tone,Right);
                }
                PeakScene(ui,x,col,accent,Clock-(left?goodAt:badAt));
            }
            ShiftFooter();
        }

        string PeakName(int who,bool print) => print?Roster.Names[game.Players[who].Hero]:NameOf(who);

        string PeakCause(H h,bool print)
        {
            if(NightFizz.Is(h.Source-1)) {
                var drink=Trip.DrinkAt(h.Key/4);
                if(drink.Seen && drink.At==h.At) return SodaName(drink.Id,drink.Result);
            }
            if(NightTune.Is(h.Source-1)) {
                var job=Trip.TuneAt(h.Key/4);
                if(job.Seen && job.At==h.At) return TuneName(job);
            }
            if(NightKick.Is(h.Source-1)) {
                var shoe=Trip.KickAt(h.Key/4);
                if(shoe.Seen && shoe.At==h.At) return KickName(shoe);
            }
            if(NightDodge.Is(h.Source-1)) {
                var note=Trip.DodgeAt(h.Key/4);
                if(note.Seen && note.At==h.At) return DodgeName(note);
            }
            if(NightCharm.Is(h.Source-1)) {
                var note=Trip.CharmAt(h.Key/4);
                if(note.Seen && note.At==h.At) return CharmName(note);
            }
            if(NightRescue.Is(h.Source-1)) {
                var call=Trip.RescueAt(h.Key/4);
                if(call.Seen && call.At==h.At) return NightRescue.Result(call.Id,call.Result);
            }
            string move=PeakPair(h,out var a)?PairLabel(a):h.Before?"피격 직전 선회복":h.Ride>0?NightStunt.Names[h.Ride-1]:
                h.Tape>0?NightTape.Names[h.Tape-1]:h.Combo>0?NightWork.Names[h.Combo-1]:
                h.Source>0?C.Label(h.Source-1):h.Partner>0?"합동기":"기본 행동";
            return h.Partner==0?move:move+"   + "+Shorten(PeakName(h.Partner-1,print),5);
        }

        string PeakEvent(H h)
        {
            if(NightFizz.Is(h.Source-1)) {
                var drink=Trip.DrinkAt(h.Key/4);
                if(drink.Seen && drink.At==h.At) return NightFizz.Title+"   /   "+SodaRate(drink);
            }
            if(NightTune.Is(h.Source-1)) {
                var job=Trip.TuneAt(h.Key/4);
                if(job.Seen && job.At==h.At) return RepairPair(job.Owner,job.Mate)+"   /   "+TuneRate(job);
            }
            if(NightKick.Is(h.Source-1)) {
                var shoe=Trip.KickAt(h.Key/4);
                if(shoe.Seen && shoe.At==h.At) return NightKick.Title+"   /   "+NightKick.Distance[shoe.Result]+"   "+KickOdds(shoe);
            }
            if(NightDodge.Is(h.Source-1)) {
                var note=Trip.DodgeAt(h.Key/4);
                if(note.Seen && note.At==h.At) return NightDodge.Title+"   /   "+NightDodge.Label(note.Id)+"   "+DodgeRate(note);
            }
            if(NightCharm.Is(h.Source-1)) {
                var note=Trip.CharmAt(h.Key/4);
                if(note.Seen && note.At==h.At) return NightCharm.Title+"   /   "+NightCharm.Names[note.Zone]+"   "+CharmRate(note);
            }
            if(NightRescue.Is(h.Source-1)) {
                var call=Trip.RescueAt(h.Key/4);
                if(call.Seen && call.At==h.At) return NightRescue.Title+"   /   "+RescueRate(call);
            }
            if(NightBonus.Is(h.Source-1)) {
                var bill=Trip.BonusAt(h.Key/4);
                if(bill.Seen && bill.At==h.At) return NightBonus.Title+"   /   "+BonusRate(bill);
            }
            if(PeakPair(h,out var a)) return NightTandem.Title+"    /    "+ActRate(a);
            if(h.Ride>0) return "돌발 탑승    /    탑승 시 "+NightStunt.Rate(h.Ride-1);
            int code=h.Ticket;
            if(code==0) return "";
            if(TurnTable.Kind(code)==Surprise.Ride) {
                int zone=Trip.Zones[h.Key/4];
                return "구역 장치    "+TurnTable.Rides[zone]+(TurnTable.GoodRide(code)?"    우리 쪽":"    상대 쪽")+"   10%";
            }
            string title=TurnTable.Name(game,code);
            if(h.Kept) return "금박 유지    /    "+title;
            if(h.Turn==1 && h.Key%4==3 && Trip.Waiver && ClauseTicket.Is(code)) return "약관 체험    /    "+title;
            if(h.Turn==1 && (h.Key%4==0 || h.Key%4==3) && Trip.Party && SignalTicket.Is(code)) return "특집 방송    /    "+title;
            if(MaskTicket.Is(code)) title+="    "+MaskTicket.Modes[MaskTicket.Fit(code)];
            return "이 턴의 표    "+title+"    "+TurnTable.Rate(code);
        }

        void PeakScene(Board b,float x,int col,int accent,float age,bool print=false)
        {
            var h=Trip.Highlight(peakSeat,col);
            bool help=H.Helps(col);
            int hero=game.Players[peakSeat].Hero;
            if(!h.Seen) {
                b.Box(x+9,214,716,386,Indigo);
                b.Portrait(!help,hero,x+228,269,277,false);
                b.Words(PeakLabels[col]+"   0회",x+26,526,682,63,30,White);
                string note=col==H.EnemyHeal?"상대에게 돌아간 회복은 없어.":col==H.Friendly?
                    "우리 팀은 한 번도 안 맞혔어!":col==H.Damage?"적에게 준 피해가 없어.":"팀에 채워 준 체력이 없어.";
                b.Words(note,x+24,611,686,80,26,Indigo);
                return;
            }

            bool enemy=h.To<0,self=h.To==peakSeat,hurt=h.Delta<0;
            int zone=Trip.Zones[h.Key/4];
            float jump=feedback==0?0:Hop(Mathf.Clamp01(age/.32f));
            float who=x+(self?343:531);
            const float feet=532;
            if(h.Key%4==3) b.Art(NightGrounds[zone],-1,x+9,215,716,385);
            else b.Panorama(Roads[zone],h.Key%4*.5f,x+9,215,716,385);
            b.Box(x+9,215,716,385,Ink,0,.16f);
            if(!self) {
                float launch=x+171+14*jump;
                b.Oval(launch,feet,205,27,Ink,opacity:.57f);
                b.Crew(hero,hurt?5:2,launch,feet,257,false,8*jump,4*jump,rim:3);
            }
            b.Oval(who,feet,222,26,Ink,opacity:.57f);
            if(hurt) b.Art("Broadcast",2,who-133,277,266,266,false,.91f,17);
            else {
                b.Oval(who,410,257,257,0x49ffbb,opacity:.62f);
                b.Oval(who,410,270,270,Milk,5,.84f);
                b.Oval(who,410,254,254,0x0b956e,9,.76f);
            }
            float up=11*jump;
            if(enemy) b.Rival(h.Stage(Trip),who,feet-up,311,207,false,1,hurt?-7:4,rim:3);
            else b.Crew(game.Players[h.To].Hero,hurt?3:1,who,feet,247,!self,up,hurt?-9:3,rim:3);

            bool flyingBoot=NightKick.Is(h.Source-1),machine=IsMachineCode(h.Source-1);
            if(!hurt) {
                float dx=self?-1:1;
                b.Prop(ParkProp.Hearts,new Vector2(who+116*dx,341-up),76,76,17*dx);
                if(!flyingBoot && !machine) b.Prop(ParkProp.FirstAid,new Vector2(who-135*dx,466-up),55,55,-9*dx);
            }
            if(flyingBoot || machine) {
                float air=feedback>1?jump:0;
                float sx=x+(self?141:341)+air*16;
                if(machine) b.RepairUnit(Trip.Machine,sx,454-up,137,-6-air*26);
                else b.KickBoot(h.Source-1-NightKick.Start,sx,454-up,138,-8-air*33);
            }
            string where=(h.Key/4+1)+"구간    "+C.Zone[zone]+"    /    "+(h.Key%4==3?"보스":(h.Key%4+1)+"길");
            b.Box(x+9,215,716,54,Ink,0,.89f);
            b.Words(where,x+25,217,459,48,23,White,Left);
            b.Words(h.Turn+"턴    "+(h.Order+1)+"타",x+487,216,219,50,23,accent,Right);
            string number=(h.Spill>0?"합계  ":"")+Plus(h.Delta);
            b.Words(number,x+(self?461:249),285-up,230,105,h.Spill>0?54:83,hurt?Sun:Mint,
                border:5,rotation:7);
            string target=enemy?C.Stage[h.Stage(Trip)]+(h.Spill==0?"":" 외 "+h.Spill+"마리"):
                self?"본인":PeakName(h.To,print);
            string ticket=PeakEvent(h);
            bool two=ticket.Length>0;
            b.Badge(x+43,two?537:545,649,two?81:66,Ink,10);
            b.Words(PeakCause(h,print)+"    ›    "+target,x+67,two?538:545,600,two?42:63,two?25:28,White);
            if(two) b.Words(ticket,x+65,577,603,35,20,Sun);
            b.Words(PeakLabels[col]+" "+h.Count+"회 중 최대",x+24,623,332,64,25,Indigo,Left);
            string what=h.Spill>0?"주 표적 "+Plus(h.Delta+h.Spill)+"   나머지 각 −1":
                (enemy?"적":"팀")+" 체력  "+Plus(h.Delta);
            b.Words(what,x+352,622,353,66,28,help?DeepSea:Berry,Right);
        }
    }
}

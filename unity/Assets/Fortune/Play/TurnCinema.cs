using System;
using UnityEngine;
using C=Sillyeok.NightCatalog;
using static Sillyeok.Board;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        TurnSample sample;
        bool rideList,blackList,goldList,fromHome,fromStamps;
        int district;
        bool SampleFinished => sample!=null && sample.Ended;

        void PlaySample(int index)
        {
            if((uint)index>=TurnSample.Count || network && page==Page.Game) return;
            var next=new TurnSample(index,selected);
            ClearOdds();
            me=selected; nightMode=true; network=false;
            carry=0; local=next.Round; game=next.State;
            displayAt=Clock; lastPhase=lastShot=-1;
            goldList=index>=TurnSample.GoldStart;
            blackList=!goldList && index>=TurnSample.BlackStart;
            rideList=!goldList && !blackList && index>=TurnTable.Rare;
            district=Trip.Zone/5;
            Go(Page.Game);
            sample=next;
        }

        void CinemaAction(string id)
        {
            if(menu || ReadingNight || turnGuide) return;
            if(id=="turnFilm" && (page==Page.Home || page==Page.NightHome)) {
                fromStamps=false; fromHome=page==Page.Home;
                goldList=blackList=rideList=false; district=0;
                Go(Page.Cinema);
            } else if(sample!=null) {
                if(id=="turnFilmList") {
                    int previous=sample.Index;
                    game=null; local=null;
                    if(fromStamps) {
                        fromStamps=false;
                        Go(Page.Journal); journalTab=6; OpenStamps(goldList?5:3);
                        journalItem=previous-(goldList?TurnSample.GoldStart:TurnSample.BlackStart); return;
                    }
                    Go(Page.Cinema);
                    focus=goldList?previous-TurnSample.GoldStart:blackList?previous-TurnSample.BlackStart:rideList?6+(previous-TurnTable.Rare)%10:previous;
                } else if(SampleFinished && id=="turnFilmAgain") PlaySample(sample.Index);
                else if(SampleFinished && id=="turnFilmNext") {
                    int stop=goldList?TurnSample.Count:blackList?TurnSample.GoldStart:rideList?TurnSample.BlackStart:TurnTable.Rare;
                    int first=goldList?TurnSample.GoldStart:blackList?TurnSample.BlackStart:rideList?TurnTable.Rare:0;
                    PlaySample(sample.Index+1==stop?first:sample.Index+1);
                } else return;
            } else if(page==Page.Cinema) {
                if(id=="turnFilmBack") Go(fromHome?Page.Home:Page.NightHome);
                else if(id=="turnFilmRare" || id=="turnFilmRides" || id=="turnFilmBlack" || id=="turnFilmGold") {
                    goldList=id=="turnFilmGold";
                    rideList=id=="turnFilmRides"; blackList=id=="turnFilmBlack"; focus=0;
                    ClearChoices(options);
                } else if(id.StartsWith("turnFilmArea",StringComparison.Ordinal) &&
                    int.TryParse(id.Substring(12),out int area) && (uint)area<6) {
                    district=area; focus=area; ClearChoices(options);
                } else if(id.StartsWith("turnFilmPick",StringComparison.Ordinal) &&
                    int.TryParse(id.Substring(12),out int at) && (uint)at<TurnSample.Count)
                    PlaySample(at);
                else return;
            } else return;
            Tone(0);
        }

        bool CinemaKeys(Vector2 pos)
        {
            if(menu || ReadingNight || turnGuide || albumOpen || film!=null) return false;
            if((page==Page.Home || page==Page.NightHome) && Down(KeyCode.F2)) {
                Activate("turnFilm"); return true;
            }
            if(page!=Page.Cinema && sample==null) return false;
            if(Down(KeyCode.Escape) || Down(KeyCode.JoystickButton1)) {
                Activate(sample==null?"turnFilmBack":"turnFilmList");
                return true;
            }
            if(page==Page.Cinema) {
                if(Down(KeyCode.B)) Activate("turnFilmBlack");
                else if(Down(KeyCode.G)) Activate("turnFilmGold");
                else if(Down(KeyCode.F2)) Activate(rideList?"turnFilmRare":goldList?"turnFilmRides":blackList?"turnFilmGold":"turnFilmBlack");
                else if(rideList && (Down(KeyCode.PageDown) || Down(KeyCode.PageUp)))
                    Activate("turnFilmArea"+(district+(Down(KeyCode.PageDown)?1:5))%6);
                else Navigate(pos,false);
                return true;
            }
            if(!SampleFinished) return false;
            if(Down(KeyCode.Space)) Activate("turnFilmAgain");
            else if(Down(KeyCode.N)) Activate("turnFilmNext");
            else Navigate(pos,false);
            return true;
        }

        void TurnCinema()
        {
            ui.Art("Cinema",-1,0,0,1600,900);
            ui.Box(0,0,1600,900,Ink,0,.55f);
            ui.Box(0,0,1600,132,Ink);
            ui.Box(0,0,1600,7,Sun);
            ui.Words("사건 시연",57,15,347,77,50,Sun,Left);
            ui.Words("실제 추첨 한 턴   ·   수첩 기록 없음",
                60,80,449,44,22,Milk,Left);
            if(goldList) GoldGallery(true);
            else if(rideList) CinemaRides();
            else CinemaRarities();
            Button("turnFilmRare","희귀 사건  12",514,37,191,64,rideList||blackList||goldList?Indigo:Sun,22);
            Button("turnFilmBlack","B   검은 표  12",716,37,203,64,blackList?Sun:Indigo,22);
            Button("turnFilmGold","G   금박 표  4",930,37,192,64,goldList?Sun:Indigo,22);
            Button("turnFilmRides","구역 장치  30",1133,37,196,64,rideList?Sun:Indigo,22);
            Button("turnFilmBack","Esc   뒤로",1343,37,194,64,Milk,23);
            ui.Box(0,829,1600,71,Ink);
            ui.Words(goldList?"199번 5만 장 중 단 4장    /    금박은 이 경기의 남은 보통 턴에도 적용돼.":blackList?"200번 안에 12가지 사건이 들어 있어. 적힌 확률은 한 턴에 바로 뽑을 확률이야.":rideList?"양쪽 효과가 각각 10%로 발동해.":"실전에서는 매 턴 200장 중 한 장을 뽑아. 같은 사건이 연달아 나올 수도 있어.",
                54,835,1088,56,23,Milk,Left);
            ui.Words(rideList?"PgUp / PgDn    구역 이동":goldList?"F2    장치 보러 가기":blackList?"F2    금박 표 보러 가기":"F2    검은 표 보러 가기",1132,835,414,56,23,Aqua,Right);
        }

        void CinemaRarities()
        {
            for(int i=0;i<3;i++) {
                float x=54+501*i;
                int color=blackList?BlackColor(i):DrawColors[i+1];
                ui.Badge(x,162,486,76,color,14);
                ui.Words(blackList?BlackTitle(i):TurnTable.Categories[i+1]+"    2%",x+28,163,223,69,34,Ink,Left);
                ui.Words(blackList?BlackOdds(i):"각 0.5%",x+253,164,203,68,25,Ink,Right);
                for(int j=0;j<4;j++) {
                    int k=i*4+j;
                    float y=257+139*j;
                    int code=blackList?BlackTicket.First+k:k+1;
                    bool hot=Area("turnFilmPick"+(blackList?TurnSample.BlackStart+k:k),x,y,484,124);
                    if(hot) {
                        y-=4;
                        ui.Box(x-5,y-4,494,133,Aqua,9);
                    }
                    Paper(x,y,484,124,hot?White:Milk,8);
                    ui.Box(x+10,y+10,76,104,color,6);
                    ui.Oval(x+90,y+3,15,16,Ink);
                    ui.Oval(x+90,y+121,15,16,Ink);
                    for(int b=0;b<7;b++) ui.Box(x+89,y+16+b*14,2,8,Ink,0,.6f);
                    ui.Words(BlackTicket.Number(code),x+9,y+9,75,49,blackList?19:24,Ink);
                    ui.Words(blackList?BlackTicket.Rate(code):"보기",x+9,y+57,75,49,blackList?17:21,Ink);
                    ui.Words(blackList?BlackTicket.Names[k]:TurnTable.Names[k+1],x+108,y+12,345,52,33,Ink,Left);
                    ui.Words(blackList?BlackTicket.Rules[k]:TurnTable.Rules[k+1],x+106,y+63,353,45,20,Indigo,Left);
                }
            }
        }

        void CinemaRides()
        {
            for(int i=0;i<6;i++) Button("turnFilmArea"+i,(i+1)+"   "+StationNames[i],
                53+251*i,164,234,63,i==district?Sun:Indigo,23);
            for(int i=0;i<5;i++) {
                int z=district*5+i,at=TurnTable.Rare+z*2;
                float x=51+i*302;
                Paper(x,259,286,425,Milk,3);
                ui.Panorama(Roads[z],.5f,x+11,270,264,148);
                ui.Words(C.Zone[z],x+10,431,266,38,21,DeepSea);
                ui.Words(TurnTable.Rides[z],x+10,467,266,51,32,Ink);
                Dashes(x+19,529,247,Ink);
                Button("turnFilmPick"+at,"우리 편   10%",x+20,546,246,54,Mint,22);
                Button("turnFilmPick"+(at+1),"상대 편   10%",x+20,610,246,54,Coral,22);
            }
            ui.Box(53,718,1492,87,Ink,12);
            ui.Words("우리 편",79,727,140,65,24,Mint);
            ui.Words(TurnTable.RideRules[district*2],220,727,560,65,23,White,Left);
            ui.Words("상대 편",808,727,140,65,24,Coral);
            ui.Words(TurnTable.RideRules[district*2+1],950,727,566,65,23,White,Left);
        }

        void SampleResult()
        {
            var t=game.Turn;
            NightArena();
            ClearChoices(pending);
            ui.NextGroup();
            ui.Box(0,0,1600,900,Ink,0,.59f);
            Paper(242,97,1116,706,Milk,15);
            int color=t.Kind==Surprise.Ride?TurnTable.GoodRide(t.Stub)?Mint:Coral:DrawColors[(int)t.Kind];
            ui.Box(262,117,1073,119,Ink,11);
            ui.Box(274,126,223,99,color,8);
            ui.Words((BlackTicket.Is(t.Stub)||GoldTicket.Is(t.Stub))?TurnTable.Number(t.Stub):t.Stub.ToString("000")+" / 200",283,128,200,44,22,Ink);
            ui.Words(t.Kind==Surprise.Ride?"10%":TurnTable.Rate(t.Stub),283,162,200,57,GoldTicket.Is(t.Stub)?28:36,Ink);
            ui.Words(TurnTable.Name(game,t.Stub),530,123,752,60,37,color,Left);
            ui.Words(TurnTable.Rule(game,t.Stub),530,182,766,42,23,White,Left);
            ui.Words("한 턴 결산",312,261,238,49,29,Ink,Left);
            ui.Words("추첨 전",550,260,226,49,25,Indigo);
            ui.Words("사건 직후",787,260,226,49,25,Berry);
            ui.Words("턴 종료",1026,260,226,49,25,Indigo);
            SampleBar(326,"팀 체력",sample.Team,t.TeamChange,game.Team);
            SampleBar(406,"적 체력",sample.Enemy,t.FoeChange,game.Enemy);
            SampleBar(486,"합동기",sample.Charge,t.PowerChange,game.Charge);
            Dashes(300,578,995,Ink);
            ui.Words(C.Zone[Trip.Zone]+"   ·   "+t.Number+"턴     /     시연 결과는 저장되지 않아.",
                300,592,t.CutCount>0?742:995,63,24,Indigo);
            if(t.CutCount>0) Button("turnCut","F5   블랙박스",1058,594,237,58,Aqua,22);
            Button("turnFilmNext","N    다음 시연",304,687,308,77,Sun,25);
            Button("turnFilmAgain","Space    한 번 더",631,687,341,77,Indigo,24);
            Button("turnFilmList",fromStamps?"Esc    도장판":"Esc    목록",990,687,304,77,White,25);
        }

        void SampleBar(float y,string field,int start,int delta,int end)
        {
            ui.Box(296,y,1000,72,Ink,7,.085f);
            ui.Words(field,315,y,233,70,26,Ink,Left);
            ui.Words(start.ToString(),550,y,226,70,32,Ink);
            ui.Words("›",764,y-3,34,70,33,Indigo);
            ui.Words((start+delta)+(delta==0?"":"   ("+Plus(delta)+")"),787,y,226,70,28,delta==0?Ink:Berry);
            ui.Words("›",1002,y-3,34,70,33,Indigo);
            ui.Words(end.ToString(),1026,y,226,70,32,Ink);
        }
    }
}

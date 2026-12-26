using UnityEngine;
using C=Sillyeok.NightCatalog;
using static Sillyeok.Board;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        string RoadName => (sample!=null?"시연":Trip.IsStreetTrial?Trip.SingleStreet?PracticeName(Trip):"연습 "+(Trip.Round+1)+"/3":(Trip.Leg+1)+"-"+(Trip.Round+1))+"    "+C.Zone[Trip.Zone];
        string RoadNote => C.Footing[(int)StreetMap.Floor(Trip.Zone)];
        // Designate twins by the same letter on the ground and in hit history.
        string UnitLetter(int i)
        {
            if(Trip.Goal!=StreetGoal.Waves)
                for(int j=0;j<Trip.Units;j++)
                    if(i!=j && Trip.UnitArt(i)==Trip.UnitArt(j)) return i<j?"A":"B";
            return "";
        }
        string StreetTarget(int i) => C.Stage[Trip.UnitArt(i)]+UnitLetter(i);
        string SideName(Impact hit,bool source=false)
        {
            int who=source?hit.From:hit.To;
            if(!Street || who>=0) return NameOf(who);
            int index=game.Hits.IndexOf(hit);
            if(index<0) return "적 무리";
            var c=Trip.Pack.Trail[index];
            int id=source?c.By:c.To;
            return id>=0?StreetTarget(id):"적 무리";
        }

        string StrikeTarget(Impact hit)
        {
            if(Street && hit.To<0) {
                int spill=Trip.Pack.Trail[game.Hits.IndexOf(hit)].Spill;
                if(spill!=0) return (C.Bits(spill)+1)+"마리";
            }
            return SideName(hit);
        }

        // Keep a single goal from selection through contact. Longer rules
        // and ground movement are explained before stepping onto the street.
        static readonly string[] RoadGoal={
            "세 마리 모두 잡기", "두 마리씩 두 무리 잡기", "열쇠 든 두 마리 잡기",
            "여섯 마리 모두 잡기", "넷 다 잡기  ·  잡으면 폭발", "보스 쓰러뜨리기",
            "물풍선 네 개 터뜨리기", "동그라미와 세모 하나씩 잡기", "꼬리표 단 마지막 적 잡기",
            "타격 75% 채우거나 전부 잡기", "아무나 한 마리 잡기",
            "집게 바로 아래 적 맞히기", "세 판을 같은 면으로 맞추기", "피해로 딱 7점 · 넘으면 반사",
            "한 번에 둘 쓰러뜨리기", "적 타격·우리 회복으로 +2",
            "번갈아 적에게 피해 3회", "6칸 채우기  ·  회복은 3칸", "네 대 모두 멈추기",
            "한 행동 3타째부터 체력 변화", "0 빼고 같은 숫자 두 번 연속", "오발 또는 적 회복 후 생존"
        };

        void StreetProgress()
        {
            var n=Trip;
            int taken=C.Bits(clearedUnits&n.Objective),need=C.Bits(n.Objective);
            ui.Badge(20,17,378,61,Ink);
            ui.Words(RoadName,48,20,326,51,26,White,Left);
            // Leave the strip clear of the strike banner starting at x=350.
            bool turn=game.Turn!=null;
            ui.Badge(25,82,turn?304:287,44,Ink,9);
            ui.Words(turn?RoadGoal[(int)n.Goal]:RoadNote,43,82,turn?268:251,43,turn?22:19,Aqua,Left);
#if FESTIVAL_PROBE
            sightObjective=ui.LastDropText;
#endif
            if(HasBands && n.Standing && (!game.Picking || Signing || Scheduled))
                Button("turnBands","F4  완장",417,20,128,55,BandColors[game.Turn.Level],20);
            if(n.Parade!=0) { ParadeProgress(); return; }
            if(n.Booth!=0) { BoothProgress(); return; }
            if(n.Detour!=0) { DetourProgress(); return; }
            ui.Badge(557,17,486,67,Ink);
            ui.Badge(571,25,198,48,Sun,10);
            bool waves=n.Goal==StreetGoal.Waves;
            if(waves) WaveHeading(taken);
            else {
                ui.Words(EntryTitle(),584,22,171,51,25,Ink);
#if FESTIVAL_PROBE
                if(n.Refill) swapTitle=ui.LastDropText;
#endif
            }
            if(n.Marks!=0) KeyProgress(taken);
            else {
                float spacing=116f/need;
                for(int j=0;j<need;j++) {
                    float x=waves?793+24*(j%2)+65*(j/2):782+spacing*(j+.5f);
                    ui.Oval(x,48,17,17,j<taken?Aqua:Slate,0,j<taken?1:.38f);
                    if(j>=taken) ui.Oval(x,48,10,10,Ink);
                }
            }
            ui.Words(taken+" / "+need,899,21,112,53,29,White);
        }

        // The new toy takes the old one's spot. Leave the attacker's name
        // and damage in the strike strip once its floating number is gone.
        static readonly string[] RefillTitles={null,"1마리 난입","2마리 난입","3마리 난입"};
        string EntryTitle()
        {
            var n=Trip;
            if(!n.Refill || game.Turn==null || Replay || game.Picking) return n.Mission;
            int at=n.Pack.LastEntry;
            float age=Present-at-HitBeat.Flight;
            if(at<=0 || age<StreetHandoff || age>=18) return n.Mission;
            int count=0;
            for(int i=n.Front;i<n.Units;i++)
                if(n.Pack.Joined[i]==at && (visibleUnits&~clearedUnits&(1<<i))!=0) count++;
            // The tag gets a dedicated arrival message beside the counter.
            if(count==1 && n.Goal==StreetGoal.Tail && n.Pack.Joined[5]==at) return n.Mission;
            return RefillTitles[count]??n.Mission;
        }

        // Keep the hit headline for the outgoing pair. Both members of a
        // wave enter from the same side, even on a mirrored street.
        void WaveHeading(int taken)
        {
            var n=Trip;
            bool next=(clearedUnits&3)==3 && n.Pack.Joined[2]>0;
            StreetMap.Position(n,next?2:0,out int x,out _);
            int side=taken==4?0:x<800?-1:1;
            ui.Words(next && side!=0?"둘째 무리":n.Mission,599-14*side,22,142,51,25,Ink);
#if FESTIVAL_PROBE
            waveSide=side;
            waveLabel=ui.LastDropText;
#endif
            if(side==0) return;
            float age=Present-n.Pack.Joined[2]-HitBeat.Flight;
            float push=next && feedback>0?Hop(age/10f)*feedback*2:0;
            float tip=670+side*(77+push);
            for(int k=-1;k<=1;k+=2)
                ui.Line(new Vector2(tip-side*13,48+11*k),new Vector2(tip,48),6,Ink);
            ui.Box(next?849:784,63,42,5,Sun,2);
        }

        // Pack.Down already contains future hits during the flight. Read the
        // same visible defeats as the counter, in order of pickup, even when
        // a single spread collects both keys.
        void KeyProgress(int taken)
        {
            int marks=clearedUnits&Trip.Marks;
            int first=int.MaxValue,last=-1;
            for(int i=0;i<Trip.Units;i++) {
                if((marks&(1<<i))==0) continue;
                int down=Trip.Pack.Down[i];
                first=Mathf.Min(first,down);
                last=Mathf.Max(last,down);
            }
#if FESTIVAL_PROBE
            lockedSlots=stampedKeys=keyFlashes=0;
#endif
            for(int slot=0;slot<2;slot++) {
                float x=805+56*slot;
                if(slot>=taken) {
                    ui.Oval(x,42,21,22,Slate,5);
                    ui.Box(x-15,44,30,21,Slate,2);
                    ui.Oval(x,52,8,8,Ink);
                    ui.Box(x-2,54,4,7,Ink);
#if FESTIVAL_PROBE
                    lockedSlots++;
#endif
                    continue;
                }
                float age=Present-(slot==0?first:last)-HitBeat.Flight;
                float pop=feedback>0?1-Smooth(age/8):0;
                float bounce=feedback==2?pop:pop*.3f;
                StreetKey(x,48-6*bounce,.82f+.16f*bounce);
                if(pop>0 && feedback==2) {
                    for(int d=-1;d<=1;d+=2) {
                        ui.Line(new Vector2(x+d*11,29),new Vector2(x+d*16,22),4,Sun,pop);
                        ui.Line(new Vector2(x+d*7,65),new Vector2(x+d*10,73),4,White,pop);
                    }
                }
#if FESTIVAL_PROBE
                stampedKeys++;
                if(pop>0) keyFlashes++;
#endif
            }
        }

        bool StreetBanner(HitBeat beat)
        {
            var n=Trip;
            if(beat.Caption && HasPair(beat.Hit) && (!Replay || beat.Age<10)) return false;
            if(Replay && beat.Age>=5) {
                bool clear=game.Enemy==0;
                string what=clear?(n.Booth!=0?(n.BoothProgress(n.SignScore)==n.StreetNeed?NightBooth.Shouts[n.Booth]:"전부 소탕!"):
                    n.Marks!=0?"열쇠 확보!":NightDetour.Shouts[n.Detour]):"체력 소진!";
                string next=(!clear || n.Round==2?"보스전으로":"다음 길로")+
                    (clear?"   ·   보스전 체력 +"+2*game.Count:"");
                if(n.IsStreetTrial) next=n.SingleStreet?PracticeName(n)+"   ·   "+n.Mission:(!clear?"연습 종료":n.Round==2?"세 길 모두 통과!":"다음 길로")+"   ·   "+n.Wins+" / 3";
                if(clear && n.Parade>0) {
                    what=ParadePoints==n.StreetNeed?NightParade.Shouts[n.Parade]:"전부 소탕!";
                    if(n.IsStreetTrial && ParadePoints==n.StreetNeed) next=ParadeResult(NightFinish.Read(game));
                }
                if(clear && n.Detour>0 && n.Progress(n.Pack.Gone,n.SignScore)!=n.StreetNeed) what="전부 소탕!";
                if(HasPair(game.Latest)) next=ActRate(n.TandemAt(n.Leg))+"    ·    "+next;
                ui.Badge(440,106,720,116,Ink,14);
                ui.Box(449,115,230,98,clear?Sun:Chili,9);
                ui.Words(what,460,114,207,96,31,clear?Ink:White);
                var h=game.Latest;
                string cause=game.Turn!=null?StopHeadline(NightFinish.Read(game)):SideName(h,true)+"   ›   "+StrikeTarget(h)+" "+StrikeValue(h);
                ui.Words(cause,698,113,442,52,25,clear?Aqua:Coral,Left);
                ui.Words(next,698,161,367,49,22,White,Left);
                float dx=feedback==0?0:Mathf.Sin(beat.Age*.47f)*9;
                for(int j=0;j<2;j++) {
                    var p=new Vector2(1100+dx+j*23,186);
                    ui.Line(p+new Vector2(-12,-11),p,7,Sun);
                    ui.Line(p+new Vector2(-12,11),p,7,Sun);
                }
                return true;
            }
            if(BoardingCall(beat)) return true;
            float age=Present-n.Pack.LastEntry-HitBeat.Flight;
            // Give the outgoing contact its own headline. A later hit
            // always takes precedence over the reinforcement notice.
            if(n.Refill && !Replay && game.Turn==null &&
                n.Pack.LastEntry>0 && age>=StreetHandoff && age<14 &&
                (!beat.Landed || beat.Hit.At<=n.Pack.LastEntry)) {
                ui.Badge(606,99,389,53,Sun);
                ui.Words(n.Goal==StreetGoal.Tail && (visibleUnits&32)!=0?"꼬리표 등장!":"추가 난입!",633,96,338,55,24,Ink);
                return true;
            }
            return false;
        }

        // Keep the stage visible between skirmishes. No equipment changes
        // here, so use the walk to show the next goal and its opening odds.
        void OnTheWay()
        {
            var n=Trip;
            var beat=new HitBeat(game,Present);
            DrawRoad(true);
            StageCast(beat,Present,200);
            if(game.Turn!=null) ui.Midway(new RideMotion(game,beat,Vector2.zero,RideTime(),Present,feedback,0,rideTargets,0,
                course:ReadFloor(beat,Present)));
            KeepInside();
            if(n.Booth!=0) BoothFloor(beat);
            if(n.Detour!=0) DetourFloor();
            ui.NextGroup();
            PaintCast(null,beat);
            ui.NextGroup();
            numberRect=contactPrint=slashPrint=default;
            PlayerLabels(true,Present);
            ui.NextGroup();
            ui.Box(0,0,1600,128,Ink,0,.96f);
            ui.Box(0,124,1600,5,Sun);
            ui.Words(RoadName,42,9,CanFoldPreview?232:375,53,28,Milk,Left);
            ui.Words(RoadNote,43,65,350,43,21,Aqua,Left);
            ui.Box(425,19,3,90,Indigo);
            ui.Words("이번 승률",457,11,201,42,22,White);
            ui.Words(WinGuess(),453,47,209,66,42,Sun);
            bool trial=n.SingleStreet;
            ui.Words(trial?"실전 등장":n.IsStreetTrial?"세 길 통과":"최종 귀가",673,11,168,42,21,Slate);
            ui.Words(trial?PracticeChance(n)+"%":WinGuess(true),667,49,180,62,31,Aqua);
            ui.Box(865,19,3,90,Indigo);
            ChanceColumns(883,9,704,true,false);
            RevealFooter();
            if(CanFoldPreview) Button("viewDraw","간단히",282,10,130,50,Indigo,21);
            if(n.Booth!=0) BoothIntro();
            else if(n.Detour!=0) DetourIntro();
            else {
                ui.Badge(326,147,946,74,Ink);
                ui.Badge(337,154,232,60,Sun);
                ui.Words(n.Mission,352,152,200,60,27,Ink);
                ui.Words(n.Order,588,152,661,62,25,White);
            }
            if(HasTraffic) RoadForecast(false);
            ui.Badge(1157,233,396,40,Ink,8);
            ui.Words("기본 행동 확률   ·   "+RuleName(game.Rule),1174,231,356,41,18,Sun);
            for(int i=0;i<game.Count;i++) {
                var p=spots[i];
                if(Area("nightSeat"+i,p.x-68,p.y-137,136,174)) ui.Oval(p.x,p.y,109,32,Sun,4);
            }
            if(n.OnDuty) BandForecast();
        }

        void StreetLineup()
        {
            var n=Trip;
            if(n.Parade>0) {
                ui.ParadeIcon(n.Parade,89,172,60,0,-8);
                ui.Words(n.Mission,122,144,181,55,25,White);
                ui.Words(NightParade.Percent[n.Parade]+"%",307,144,73,55,24,ParadeColors[n.Parade],Right);
            } else ui.Words(n.Mission,64,144,329,55,29,White);
            if(n.Booth!=0) BoothIcon(n.Booth,96,172,51);
            else if(n.Detour!=0) ui.DetourIcon(n.Detour,96,172,51);
            int count=n.Front;
            float span=(count==2?147:count==3?109:84);
            for(int i=0;i<count;i++) {
                float x=228+(i-(count-1)*.5f)*span;
                float y=366+(i%2)*10;
                bool marked=(n.Marks&(1<<i))!=0;
                int kind=NightState.Kind(i);
                bool hot=Area("nightSpecies"+kind,x-span*.5f,260,span,141);
                if(hot || kind==streetInfo) ui.Oval(x,y-4,span*.94f,32,hot?Milk:Sun);
                ui.Oval(x,y,span*.76f,18,Ink,0,.2f);
                ui.Rival(n.UnitArt(i),x,y,span*1.05f,108,i%2!=0);
                if(marked) StreetKey(x,y-99,.71f);
                else if(n.Goal==StreetGoal.Circuit) Socket(new Vector2(x,y-96),(n.CircuitA&(1<<i))!=0,true,31);
                ui.Words(n.UnitHP(i).ToString(),x-29,y,58,40,22,White,border:2);
            }
            ui.Words(n.Order,64,204,329,54,20,Ink);
        }
    }
}

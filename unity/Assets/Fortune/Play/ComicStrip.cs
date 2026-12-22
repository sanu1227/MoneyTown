using UnityEngine;
using static Sillyeok.Board;
using C=Sillyeok.NightCatalog;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        static string GagName(Gag joke)
        {
            switch(joke) {
                case Gag.Traffic: return "긴급 출동";
                case Gag.Dodged: return "얼굴로 피했다";
                case Gag.RivalMedic: return "경쟁사 전담 의사";
                case Gag.Friend: return "우정 테스트";
                case Gag.Self: return "셀프 계산대";
                case Gag.Duo: return "둘이 짰냐?";
                case Gag.FreeCare: return "복지 좋은 적군";
                case Gag.Oops: return "셀프 퇴근";
                case Gag.Fired: return "동반 퇴근";
                case Gag.OwnGoal: return "내부 사정으로 휴무";
                case Gag.TooLate: return "만피에 물 붓기";
                case Gag.Close: return "실낱같은 고용";
                case Gag.Refund: return "한 방 부족";
                case Gag.Tiny: return "간지럼 주의";
                default: return "나랑 싸우기";
            }
        }

        static readonly string[] Replies={
            "봉투 필요하세요?", "난 안 샀는데?", "영수증 드릴게요.", "재도전 천 원.",
            "퇴근도 저렇게 해.", "물 반, 알바 반.", "구명조끼가 너야?", "쟨 수영 잘해.",
            "문 앞에 두랬잖아.", "쿠폰은 내가 쓸게.", "상자부터 열어!", "별점 좀 부탁해.",
            "걔도 야근해?", "둘 다 출근 찍어.", "보험 돼요?", "성불 취소됐네.",
            "실내 행사잖아!", "불발인데 아파.", "출연료 두 배지?", "총구가 이쪽이야.",
            "기사님도 내려요!", "가방만 먼저 갔어.", "우리 역인데?", "쟤도 직원이야?"
        };

        static readonly string[] GuestReplies={
            "내가 감자야?", "새한테 삥 뜯겼어.", "물! 물 좀!", "접시는 반납인데!",
            "파도도 자네.", "위아래가 어디야?", "괜찮냐고 먼저 물어.", "때수건 빌릴래?",
            "컵은 하나잖아.", "방금 이빨 나갔어.", "통째로 들이붓네.", "영화는 시작도 안 했어.",
            "쟨 왜 웃어?", "인화하지 마.", "눈을 어떻게 떠!", "저 사진 지워.",
            "지금 몇 옥타브야?", "들었어. 다 들었어.", "내 파트 어딨어?", "귀는 어디서 고쳐?",
            "내 가방이 밖에!", "승차권 먹었잖아.", "나 두 번 셌어.", "내릴게요! 여기서!"
        };

        string Retort(Outtake c)
        {
            if(endingGag==1) return "……";
            if(endingGag==2) return "나만 왜 이래!";
            if(endingGag==3) return "계획대로야!";
            if(c.Joke==Gag.Habit) {
                int stamp=Trip.Kits[c.From].Habit.Mark(c.Round/4);
                if(stamp==2) return c.Delta<0?"반대로 했잖아!":"이건 고맙네?";
                if(stamp==3 && c.Delta==0) return "그게 다 어디 갔어?";
                return HabitReplies[c.Habit-1];
            }
            if(c.Joke==Gag.Mask) return MaskReply(c);
            if(c.Joke==Gag.Visitor) return GuestReplies[c.Stub-VisitorTicket.First];
            if(c.Joke==Gag.Foreman) return BandSpeech(c,true);
            if(c.Joke==Gag.Traffic) return RoadLines[2*Trip.Zones[c.Round/4]+1];
            if(c.Joke==Gag.Delivery) return ParcelReply(c);
            if(c.Joke==Gag.Clause) return ClauseReply(c);
            if(c.Joke==Gag.Broadcast) return BroadcastReply(c);
            if(c.Ride>0) {
                if(c.Delta==0) return c.Waste?"남은 건 포장해.":"방어막이 살렸다.";
                if(c.To!=NightStunt.Seat(c.Ride-1,c.From,game.Count)) return "예약은 쟤가 했어!";
                return Replies[c.Ride-1];
            }
            if(c.Verb==7 && c.From>=0 && c.To<0 && c.Delta>0) return "누굴 살린 거야!";
            if(c.Verb==8 && c.From>=0 && c.To>=0 && c.Left==0) return "우리 한 방 컷.";
            if(c.Verb==5 && c.From!=c.To && c.To>=0 && c.Delta<0) return "나 오늘부터 적이야?";
            if(c.Mate>=0 && c.Joke==Gag.Duo) return "둘 다 시말서.";
            if(c.Combo!=0 && c.To>=0 && c.Delta<0) return "도장 도로 내놔.";
            switch(c.Joke) {
                case Gag.Dodged: return "바닥은 피했어.";
                case Gag.RivalMedic: return "거기 정규직 나왔어?";
                case Gag.Friend: return "우리 편 좀 들어 줘.";
                case Gag.Self: return "출근한 내가 밉다.";
                case Gag.FreeCare: return "저쪽에 자리 있어요?";
                case Gag.Oops: return "출근 취소할게요.";
                case Gag.Fired: return "내일은 따로 오자.";
                case Gag.OwnGoal: return "저흰 가도 돼요?";
                case Gag.TooLate: return "남는 건 포장해 줘.";
                case Gag.Close: return "1이면 출근 가능.";
                case Gag.Refund: return "딱 1 모자라!";
                case Gag.Tiny: return "바람 좀 불었어?";
                default: return "끼어들지 말자.";
            }
        }

        int CutRival(Outtake c)
        {
            if(!OnNight) return c.Round;
            int enemy=Trip.Zones[c.Round/4]*4+c.Round%4;
            return c.Unit<0?enemy:NightState.StreetArt(enemy,c.Unit);
        }

        string CutName(Outtake c,int who,bool print)
        {
            if(who<0) return OnNight?C.Stage[CutRival(c)]:Roster.Beasts[c.Round];
            if(print) return Roster.Names[game.Players[who].Hero];
            string name=NameOf(who);
            return network && (RoleName(name) || OnNight && name==C.Stage[CutRival(c)])?
                (who+1)+"P "+name:name;
        }

        string CutImpact(Outtake c,bool print,bool compact=false)
        {
            string to=compact && !print && c.To>=0?smallName[c.To]:CutName(c,c.To,print);
            string label=to+(c.Splash>0?" 외 "+c.Splash+"명  합계":"");
            return label+(c.Delta==0?c.Waste?"   회복 0":"   변화 없음":c.Delta>0?"   회복 +"+c.Delta:"   피해 "+(-c.Delta));
        }

        void CutActor(Board b,Outtake c,int who,int pose,float x,float y,float size,bool left,float lift,float angle)
        {
            b.Oval(x,y-5,size*.58f,size*.069f,Ink,0,.27f);
            if(who>=0) b.Crew(game.Players[who].Hero,pose,x,y,size,left,lift,angle,White,1,3);
            else if(OnNight) b.Rival(CutRival(c),x,y-lift,size*.95f,size*.88f,!left,1,angle,White,3);
            else {
                string sheet=c.Round==2?"Plush":pose==3?"RivalHit":"Rivals";
                b.Actor(sheet,c.Round==2?(pose==3?2:0):c.Round*2,x,y,size,!left,lift,angle,White,1,3);
            }
        }

        void ComicStrip(Board b,Outtake c,float age,bool print)
        {
            int speaker=c.Speak,star=speaker>=0?speaker:0;
            int responder=c.To>=0 && c.From!=c.To && c.To!=speaker?c.To:
                c.From<0 && c.To>=0?c.To:(star+1)%game.Count;
            if(speaker<0) responder=0;
            if(c.Vehicle>0 && speaker>=0) responder=(speaker+1)%game.Count;
            bool hurt=c.Delta<0;
            string where=OnNight?C.Zone[Trip.Zones[c.Round/4]]:Roster.Streets[c.Round];
            string ground=OnNight?(c.Round%4==3?NightGrounds:Roads)[Trip.Zones[c.Round/4]]:
                c.Round==0?"Boardwalk":c.Round==1?"Bumpers":"GrandPrize";
            int color=hurt?0xf26953:0x28b99b;
            float motion=feedback==2?1:feedback==1?.33f:0;
            float impact=Hop((age-.43f)/.28f)*motion;
            float laugh=Hop((age-.98f)/.35f)*motion;
            b.Box(0,0,1600,900,Ink);
            b.Box(0,0,1600,9,Sun);
            b.Box(37,28,305,69,Sun,12);
            b.Words("실력겜   /   블랙박스",44,28,288,65,27,Ink);
            bool masked=c.Joke==Gag.Mask;
            bool foreman=c.Joke==Gag.Foreman;
            int guest=c.Joke==Gag.Visitor?VisitorTicket.Guest(c.Stub):-1;
            var duty=foreman?Trip.Bands[c.Round/4]:default;
            bool signed=c.Joke==Gag.Clause,aired=c.Joke==Gag.Broadcast;
            if(signed && speaker>=0 && speaker==responder) responder=(speaker+1)%game.Count;
            int vehicle=c.Vehicle>0?Trip.Zones[c.Round/4]:-1;
            int dir=vehicle>=0?NightRoad.Direction(c.Round%4,c.Vehicle):-1;
            b.Words(masked?MaskTicket.Name(c.Stub):c.Habit>0?NightHabit.Names[c.Habit-1]:guest>=0?TurnTable.Name(game,c.Stub):foreman?NightBand.Outcome(c.Band,duty.Face):signed?TurnTable.Name(game,c.Stub):vehicle>=0?NightRoad.Vehicles[vehicle]:c.Parcel>0?NightCarry.Names[c.Parcel-1]:aired?SignalTicket.Names[c.Stub-SignalTicket.First]:c.Ride>0?NightStunt.Names[c.Ride-1]:GagName(c.Joke),368,18,645,83,54,Milk,Left,lettering:lettering);
            b.Words(where+"   /   "+c.Number+"턴",1008,22,546,46,26,Aqua,Right);
            string cause=masked?MaskTicket.Modes[MaskTicket.Fit(c.Stub)]+"   "+TurnTable.Rate(c.Stub):c.Habit>0?"직업병    /    "+NightHabit.Impressions[(c.Habit-1)/4]+"   "+NightHabit.Endings[Trip.Kits[c.From].Habit.Mark(c.Round/4)-1]:guest>=0?"손님 난입   "+VisitorTicket.Rate(c.Stub):foreman?BandRate(c.Band,duty.Face):signed?(Trip.Waiver && c.Round%4==3 && c.Number==1?"약관 체험":"약관   10억 분의 1"):vehicle>=0?NightRoad.Directions[dir]+"    "+RoadRate(c.Round%4,dir):c.Parcel>0?"인계품   /   "+NightCarry.Stamp(c.Parcel-1,Trip.Cases[c.Round/4-1].Face):aired?Trip.Party?"특집 방송":"방송 사고   1억 분의 1":c.Ride>0?NightStunt.Props[(c.Ride-1)/4]+"   "+NightStunt.Rate(c.Ride-1):c.Combo!=0?"합작기   "+NightWork.Names[c.Combo-1]:
                c.Mate>=0?"합동기":c.Twice?"두 배":c.Auto?"시간 초과   ·   자동 선택":"";
            b.Words(cause+(cause!=""?"    /    ":"")+"추첨표  "+TurnTable.Number(c.Stub),
                950,64,602,35,20,Milk,Right);

            // The three comic panels use the actual stage art, attacker and
            // target. Hand-drawn rays and shadows stay inside their own frame.
            b.Box(33,114,1534,575,Milk,11);
            b.Panorama(ground,.24f,48,127,414,550);
            b.Box(48,127,414,550,Ink,0,.18f);
            b.Box(470,127,660,550,color);
            b.Panorama(ground,.83f,1138,127,413,550);
            bool smug=endingGag==3 || endingGag==0 && (c.Joke==Gag.OwnGoal || c.Joke==Gag.FreeCare || c.Joke==Gag.Payback);
            int accent=endingGag==1?Indigo:smug?0xffa024:0x6221ac;
            b.Box(1138,127,413,550,accent,0,.79f);
            for(int i=0;i<32;i++) {
                float a=i*Mathf.PI/16;
                var ray=new Vector2(Mathf.Cos(a)*306,Mathf.Sin(a)*241);
                var center=new Vector2(800,394);
                b.Line(center+ray*(.41f+.08f*(i%3)),center+ray,(i%2==0?22:8),Milk,i%2==0?.43f:.65f);
            }
            for(int i=0;i<7;i++) {
                float x=1174+i*54;
                b.Box(x,130,10,164+(i*83)%114,Ink,0,.44f);
                b.Box(x+17,130,4,89+(i*63)%78,Ink,0,.47f);
            }
            b.Box(460,127,13,550,Ink);
            b.Box(1127,127,13,550,Ink);

            float boast=Hop(age/.4f)*motion;
            string talk=masked?MaskBoasts[MaskTicket.Suit(c.Stub)]:c.Habit>0?HabitLines[c.Habit-1]:guest>=0?VisitorTicket.Lines[c.Stub-VisitorTicket.First]:foreman?BandSpeech(c,false):signed?ClauseBoast(c):vehicle>=0?RoadLines[2*vehicle]:c.Parcel>0?"나 열어 본다?":aired?BroadcastBoast(c):c.Ride>0?NightStunt.Lines[c.Ride-1]:c.Verb==0?"내가 알아서 해!":Outtake.Boasts[c.Verb-5];
            if(masked) WearCostume(b,game.Players[speaker].Hero,c.Stub,251,607-14*boast,325,false,6*boast,White,speaker==me);
            else if(guest>=0) b.Visitor(guest,73,277-boast*14,355,5*boast);
            else if(c.Ride>0) {
                int rider=game.Players[speaker].Hero, leg=(c.Ride-1)/4;
                float lift=leg==0?56:leg==3?32:15;
                float y=550-12*boast;
                var view=new StuntMotion(new Vector2(251,y),lift,173,1,.46f+.08f*boast,1,1,(c.Ride-1)%4,Colors[rider]);
                var model=new RideMotion(leg,view);
                b.Midway(model);
                b.Crew(rider,leg==0?3:1,251,y,173,false,lift,leg==4?18:0,White,1,2);
                b.Midway(model,true);
            } else CutActor(b,c,speaker,c.Verb==0?0:StubPoses[c.Verb-5],251,612,337,false,18*boast,4*boast);
            if(c.Habit>0) {
                b.Oval(371,505,137,137,Ink);
                b.HabitPin((c.Habit-1)/4,371,505-12*boast,124,-11+19*boast);
            }
            if(c.Parcel>0) {
                Trunk(b,new Vector2(373,498-18*boast),c.Parcel-1,130,-11+7*boast);
                b.Badge(63,521,149,59,Sun,9);
                b.Words("인계 완료",66,521,143,56,22,Ink);
            }
            if(foreman) {
                BandItem(b,new Vector2(381,490-15*boast),120,c.Band,duty.Face,1);
                b.Badge(58,522,153,56,BandColors[c.Band],9);
                b.Words("둘째 길",61,519,148,56,23,Ink);
            }
            if(signed) {
                b.Oval(122,522,110,110,Milk);
                Seal(b,new Vector2(122,522),109,"결재",-9);
                RubberStamp(b,new Vector2(386,478-boast*18),116,ClauseHues[c.Stub-ClauseTicket.First]);
            }
            if(aired) {
                b.Badge(62,531,131,56,0xcd1947,7);
                b.Words("방송 중",65,529,125,56,23,White);
                b.Prop(BroadcastArt[c.Stub-SignalTicket.First],new Vector2(380,485-boast*22),101,101,-15+boast*30);
            }
            b.Balloon(63,147,377,137,292,341,true);
            if(guest>=0 || c.Habit>0) b.Words(talk,96,157,310,115,34,Ink,lettering:lettering,rotation:2);
            else b.Words(talk,80,157,341,109,43,Ink,lettering:lettering,rotation:3);
            b.Badge(99,603,312,56,Ink,8);
            b.Words(guest>=0?VisitorTicket.Visitors[guest]:CutName(c,speaker,print)+(c.Auto?"   /   자동":""),111,604,287,50,25,White);

            if(age>=.47f) {
                b.Star(new Vector2(835,399),319+impact*70,16+impact*9,.91f);
                bool duet=c.Mate>=0;
                bool self=c.From==c.To && !duet && vehicle<0;
                bool backfire=duet && hurt && c.To>=0;
                int scale=self?353:299;
                if(vehicle>=0) {
                    b.Oval(654,540,259,45,Ink,0,.32f);
                    b.Midway(new RideMotion(new RoadMotion(vehicle,648+58*impact,544-23*impact,1.54f,age*motion)));
                } else if(duet && (c.From==c.To || c.Mate==c.To)) {
                    // The victim is already in the pair. Show each person once.
                    int other=c.From==c.To?c.Mate:c.From;
                    CutActor(b,c,other,backfire && age>=.79f?PoseFrame.Flub:5,
                        646+24*impact,576,271,false,6*impact,-8);
                } else if(!self) {
                    if(c.Mate>=0) CutActor(b,c,c.Mate,2,590,460,201,false,12*impact,13);
                    CutActor(b,c,c.From,5,665+45*impact,581,c.Mate>=0?259:scale,false,6*impact,-8);
                }
                CutActor(b,c,c.To,hurt?3:2,self?855:951+28*impact,576,scale,!self,37*impact,hurt?-12-impact*15:8);
                string from=CutName(c,c.From,print)+(c.Mate>=0?" + "+CutName(c,c.Mate,print):"");
                b.Box(499,145,600,62,Ink,9);
                string what=vehicle>=0?NightRoad.Reactions[NightRoad.Effect(vehicle,c.Round%4)]:
                    backfire?"합동기 오발":self?"스스로":c.Delta==0?"접촉":c.Delta>0?"치료":"공격";
                b.Words(from+"   /   "+what,511,146,576,56,25,White);
#if FESTIVAL_PROBE
                if(!print) comicLead=b.LastDropText;
#endif
                b.Words(c.Delta==0?"0":Plus(c.Delta),self?500:581,self?252:199,self?218:437,139,self?96:112,hurt?Sun:White,
                    border:4,lettering:lettering,rotation:7);
                b.Box(492,594,613,65,Ink,10);
                b.Words(foreman?BandEffectText(c.Band,duty):CutImpact(c,print),507,595,583,59,31,hurt?Sun:Aqua);
            } else b.Words("?",491,222,617,320,184,White,lettering:lettering,rotation:-9);

            if(age>=.98f) {
                int hero=game.Players[responder].Hero;
                b.Portrait(smug,hero,1155,277-laugh*17,383,hero!=3);
                b.Balloon(1150,145,388,151,1331,333,endingGag!=1);
                b.Words(Retort(c),1175,159,338,106,c.Habit>0?34:38,Ink,lettering:lettering,rotation:-2);
                b.Badge(1195,603,310,56,Ink,8);
                b.Words(CutName(c,responder,print),1208,604,283,50,25,White);
            } else b.Words("…",1151,243,380,260,104,White);

            if(!print) return;
            b.Box(0,718,1600,182,Sun);
            b.Box(58,742,214,52,Ink,9);
            b.Words("사건 경위서",67,743,196,49,24,White);
            b.Words(CutName(c,c.From,true)+(c.Mate>=0?" + "+CutName(c,c.Mate,true):"")+"   →   "+
                CutImpact(c,true),305,730,1224,75,37,Ink,Left);
            b.Words("파도랜드   /   폐장조     ·     "+Shift.Names[game.Turn.Level]+"     ·     누적 "+c.Turn+"턴",
                63,814,978,53,25,Ink,Left);
            b.Words("그림은 재연, 수치는 실화.",1049,807,492,60,30,Ink,Right,lettering:lettering);
        }
    }
}

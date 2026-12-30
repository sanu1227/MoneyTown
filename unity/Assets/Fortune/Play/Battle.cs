using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        readonly Vector2[] spots=new Vector2[4];
        readonly float[] sizes=new float[4];
        readonly float[] lifts=new float[4];
        readonly Rect[] nameplates=new Rect[4],balloons=new Rect[4];
        const float OpponentX=Ring.Center, OpponentY=517;
        bool inspecting;
        string lastRole,lastLine,lastReply;
        bool Replay => game.Phase==Phase.Replay;
        string Venue => game.Night!=null?NightVenue(game.Night):game.Stage==0?"Boardwalk":game.Stage==1?"Bumpers":"GrandPrize";
        bool ShowingHistory => !Replay && !menu && (inspecting || historyOpen);
        string NameOf(int seat) => seat<0 ? (game.Night!=null?NightCatalog.Stage[game.Night.Enemy]:Roster.Beasts[game.Stage]) :
            network?room.Seats[seat].Name:Roster.Names[game.Players[seat].Hero];
        string Describe(Impact h) => Caption(h).Description;
        string Pair(int actor,int partner) => NameOf(actor)+" + "+NameOf(partner);
        // Moment.View restores the hits but has no live turn or card picker.
        bool TurnGestures => game.Turn!=null || film!=null && screenView==review && review!=null;
        string FinishName(int verb) => verb<5?"기본":TurnGestures?Gestures[verb-5]:Roster.Calls[verb];
        int DuoId(int from,int mate) => Duo.Find(Weapon(from),Weapon(mate));

        string Reason(Impact h)
        {
            if(h.Cause==Technique.Overtime) {
                int verdict=VerdictOf(h);
                if(BlackTicket.Ends(verdict)) return "검은 표   ·   "+TurnTable.Rate(verdict);
                return verdict==Moment.Timeout?"시간 종료   ·   무작위 판정":"최종 판정";
            }
            if(h.Cue==SealCue.Guest) return "첫 손님 · "+Technique.Name(h.Cause);
            if(h.Cue==SealCue.Twin) return "쌍도장 · "+Technique.Name(h.Cause);
            if(h.Double) return "더블 찬스  ×2";
            if(h.Partner>=0) {
                int id=DuoId(h.From,h.Partner);
                return h.Verb>=5 || h.PartnerVerb>=5
                    ?Duo.Name(id)+"  ·  "+FinishName(h.Verb)+" + "+FinishName(h.PartnerVerb)
                    :Duo.Call(id);
            }
            if(h.Cause!=Technique.Basic) return Technique.Name(h.Cause);
            if(h.From<0) return "상대 행동";
            if(h.Verb==0) return "자동 추첨";
            return TurnGestures && h.Verb>=5?FinishName(h.Verb):Roster.Calls[h.Verb]+" 시도";
        }

        void SendCheer(int cue)
        {
            if(!InFight || menu || cue<1 || cue>Roster.Cheers.Length) return;
            var p=game.Players[me];
            if(p.Cheer!=0 && game.Now-p.CheerAt<Frame.CheerTicks) return;
            if(network) _=link.Command("react",cue);
            else local.React(cue);
        }

        void DrawMatch()
        {
            if(game==null) return;
            if(game.Night!=null) { DrawNight(); return; }
            if(game.Phase==Phase.Draw) Reveal();
            else if(game.Phase==Phase.Result) {
                if(film!=null) DrawFilm();
                else if(bingoOpen && HasCard) BingoResults();
                else if(receiptOpen) ReceiptView();
                else if(endingOpen) Ending();
                else Results();
            }
            else Arena(Present);
        }

        // A portrait in a player's colour links a nickname to the same
        // fighter before the draw and on the results sheet.
        void FriendPortrait(int hero,float x,float bottom,float width,float height,bool happy)
        {
            ui.Box(x,bottom-height,width,height,Colors[hero],5);
            float side=width-3;
            ui.Portrait(happy,hero,x+2,bottom-side+2,side,hero==3);
        }

        void SealCard(int seat,float x,float y,float width)
        {
            int current=game.Players[seat].LastSeal;
            int prior=game.Stage;
            bool first=prior==0;
            float rise=Mathf.Clamp01((game.Age-5-4*seat)/8f);
            float bounce=feedback>0?Mathf.Sin(rise*Mathf.PI)*feedback*.09f:0;
            float size=(first?80:66)*(1+bounce);
            ui.Seal(current,new Vector2(x+50,y+(first?125:103)),size,seat%2==0?-6:5);
            ui.Words(Roster.Seals[current],x+92,y+(first?70:63),width-110,first?58:45,
                first?32:29,Ink);
            ui.Words(Roster.EffectsFor(game.Rule)[current],x+92,y+(first?126:104),width-115,39,21,Indigo);
            if(first) return;

            // Read already-issued stamps in visit order, even after reconnect.
            ui.Box(x+18,y+147,width-36,2,Ink,0,.27f);
            ui.Words("보유",x+12,y+149,51,40,19,Indigo);
            float column=(width-82)/prior;
            for(int j=0;j<prior;j++) {
                int stamp=game.Starts[j].Stamps[seat];
                float left=x+62+j*column+(prior==1?52:0);
                ui.Seal(stamp,new Vector2(left+17,y+170),33);
                ui.Words(Roster.Seals[stamp],left+37,y+148,prior==1?155:column-37,42,19,Ink,TextAnchor.MiddleLeft);
            }
        }

        // Keep the same order when the three shorter cards expand.
        int PreviewSeat(int slot) => slot==0?me:slot<=me?slot-1:slot;

        void FirstSeals()
        {
            var mine=game.Players[me];
            float y=546+(feedback==0?0:Mathf.Max(0,10-game.Age)*3);
            Paper(58,y,683,215,Sun);
            ui.Box(69,y+11,196,193,Colors[mine.Hero],8);
            ui.Portrait(true,mine.Hero,72,y+15,190,mine.Hero==3);
            ui.Box(258,y+11,472,55,Ink,8);
            ui.Words("내 도장",275,y+10,132,55,28,Sun);
            ui.Words(NameOf(me),424,y+11,276,53,25,Milk,TextAnchor.MiddleRight);
            ui.Seal(mine.LastSeal,new Vector2(329,y+133),99,-6);
            ui.Words(Roster.Seals[mine.LastSeal],391,y+76,327,63,39,Ink,TextAnchor.MiddleLeft);
            ui.Words(Roster.Effects[mine.LastSeal],392,y+137,326,55,26,Ink,TextAnchor.MiddleLeft);
#if FESTIVAL_PROBE
            firstStampText=ui.LastDropText;
            firstStampMask=1<<me;
#endif
            for(int slot=1;slot<game.Count;slot++) {
                int i=PreviewSeat(slot);
                var p=game.Players[i];
                float x=761+(slot-1)*263;
                float top=y+(feedback==0?0:Mathf.Max(0,11+4*slot-game.Age)*2);
                Paper(x,top,248,215,Milk);
                ui.Box(x+6,top+6,236,58,Ink,8);
                FriendPortrait(p.Hero,x+14,top+64,70,55,true);
                ui.Words(NameOf(i),x+89,top+6,143,57,24,White);
                ui.Seal(p.LastSeal,new Vector2(x+124,top+114),76,slot==2?-5:5);
                ui.Words(Roster.Seals[p.LastSeal],x+12,top+150,224,54,27,Ink);
#if FESTIVAL_PROBE
                firstStampMask|=1<<i;
#endif
            }
        }

        void AllSeals()
        {
            float w=Mathf.Min(357,1400f/game.Count);
            bool ownFirst=FirstPreview;
            for(int slot=0;slot<game.Count;slot++) {
                int i=ownFirst?PreviewSeat(slot):slot;
                var p=game.Players[i];
                float x=800-(w+16)*game.Count/2+slot*(w+16);
                // Expanding a paused draw must not freeze the cards under the footer.
                float y=541+(HasShortPreview?0:Mathf.Max(0,11+4*slot-game.Age)*4);
                ui.Box(x+3,y+8,w,196,Ink,12);
                ui.Box(x,y,w,196,i==me?Sun:Ink,12);
                ui.Box(x+6,y+6,w-12,184,i==me?0xfff1a2:Milk,9);
                ui.Box(x+6,y+6,w-12,56,Ink,8);
                FriendPortrait(p.Hero,x+14,y+62,84,56,true);
                ui.Words((me==i?"나  /  ":"")+NameOf(i),x+104,y+3,w-123,56,24,me==i?Sun:White);
                SealCard(i,x,y,w);
                ReadingMarker(i,x,y,w);
            }
        }

        void Reveal()
        {
            if(ShortPreview) { PreviewTicket(); return; }
            int stage=game.Stage;
            ui.Art(Venue,-1,0,0,1600,900);
            if(detailsOpen) {
                ui.Box(0,0,1600,900,Ink,0,.86f);
                ui.Badge(64,27,308,75,Sun);
                ui.Words("전투 규칙",60,24,312,75,38,Ink);
                ui.Words(Roster.Rounds[stage]+"   /   "+Roster.Beasts[stage],417,25,730,77,30,Milk,TextAnchor.MiddleLeft);
                RoundDetails(stage,false);
                ReadingBar();
                TurnNotice(750);
                Button("oddsMore","P   돌아가기",1172,30,245,65,Milk,25);
                PauseButton();
                return;
            }
            ui.Box(0,0,1600,900,Ink,0,.21f);
            ui.Box(-244,0,1222,900,Ink,166,.94f);
            ui.Box(-242,0,1237,900,Ink,166,.34f);
            ui.RidePass(stage,stage==0 || feedback<2?1:Mathf.Clamp01((game.Age-2)/6f));
            ui.Words(Roster.Beasts[stage],64,85,791,94,72,White,TextAnchor.MiddleLeft,3);
            ui.Words("“"+Roster.Taunts[stage]+"”",68,167,792,51,31,Milk,TextAnchor.MiddleLeft,lettering:lettering);
            ui.Badge(58,239,180,53,Aqua,11);
            ui.Words(Roster.Rules[game.Rule],60,238,174,53,24,Ink);
            ui.Words(BattleRule(),253,220,592,86,25,White,TextAnchor.MiddleLeft);
            ui.Box(63,312,759,3,Slate,0,.32f);
            ui.Words("동작 결과",65,328,298,55,30,White,TextAnchor.MiddleLeft);
            for(int i=0;i<4;i++) {
                float x=65+i*192;
                ui.ChanceIcon(i,x+84,416,62);
                ui.Words(OddsLabels[i],x,448,168,53,25,Milk);
            }
            float intro=Mathf.Clamp01(game.Age/12f);
            float offset=HasShortPreview?0:(1-intro)*(1-intro)*280;
            ui.Oval(1210+offset,441,430,39,Ink,0,.28f);
            DrawBeast(1210+offset,446,stage==2?337:studyOdds?261:294,0,feedback>0?5*Mathf.Sin(game.Age*.15f):0);
            ui.Box(860,457,710,58,Ink,11,.94f);
            ui.Words(Roster.Signatures[stage],870,456,166,56,23,Sun);
            ui.Words(Customs[stage],1036,456,511,56,22,Milk);
            if(HasShortPreview) {
                ui.Badge(832,30,255,60,Ink,10);
                ui.Words("난이도",844,29,82,60,20,Milk);
                ui.Words(Shift.Names[game.Turn.Level],928,29,146,60,25,Sun);
            } else {
                ui.Badge(925,25,475,100,Ink,17);
                ui.Words("난이도",954,26,137,96,28,Milk);
                ui.Words(Shift.Names[game.Turn?.Level??0],1100,24,259,100,42,Sun);
            }
            if(FirstPreview && !allFirstStamps) FirstSeals();
            else AllSeals();
            ReadingBar();
            if(HasShortPreview) {
                PreviewButtons(true);
                Button("oddsMore","P   규칙",1414,104,141,56,Indigo,22);
                return;
            }
            // At y=740..783 the online row belongs to the friends' ready
            // markers. Never lay a clickable event strip over that row.
            if(studyOdds && !network) TurnNotice(750);
            Button("oddsMore","P   규칙",1442,81,141,56,Indigo,22);
            if(game.Turn!=null && (!studyOdds || network))
                Button("turnGuide","F2   정보",1442,146,141,56,Indigo,21);
            PauseButton();
        }

        void DrawBeast(float center,float feet,float size,int pose,float lift)
        {
            if(game.Stage==2) ui.Actor("Plush",pose,center,feet,size,false,lift);
            else ui.Actor("Rivals",game.Stage*2+(pose==1?1:0),center,feet,size,false,lift);
        }

        void PauseButton()
        {
            bool play=game.Phase!=Phase.Draw;
            Button("pause","메뉴",play?328:1463,19,108,50,White,21);
        }

        RoomContact roomContact;
        ContactPace contactPace;
        // A late report and a fast turn can describe the same missed
        // pose. Use the longer hold only, never add two delays together.
        HitBeat DrawArenaAction(float tick,out float wind)
        {
            // Both routes need current names before placing actors and labels.
            if(TurnLabels) ShortNames();
            var s=game;
            float delay=0;
            if(feedback>0 && !ShowingHistory && screenView==null && s.Turn!=null &&
                (!network || s.Latest?.At!=returnedContact)) {
                float speed=network?DisplayRate:Tutoring?1:TurnPace.Rate(s,sample==null?soloSpeed:0);
                delay=contactPace.Delay(s,tick,speed);
                if(network) {
                    int draw=menu || turnGuide || resuming || Time.unscaledDeltaTime>.25f?-1:Time.frameCount;
                    delay=Mathf.Max(delay,roomContact.Delay(s,tick,speed,draw));
                }
            }
            var beat=new HitBeat(s,tick,delay);
            if(screenView!=null) film.Place(s,beat.Index);
            wind=s.Between?200:Replay?0:s.TargetAt-s.PhaseTicks-(tick-s.Now);
            DrawExchange(beat,tick,wind);
#if FESTIVAL_PROBE
            renderBeat=beat;
            arenaMotion=ui.ArenaOffset;
            ReadRoomImpact(beat);
#endif
            // Keep name tags, gauges, broadcast and buttons steady even when a hit moves the ring.
            ui.ArenaOffset=Vector2.zero;
            ui.NextGroup();
            return beat;
        }

        void Arena(float tick)
        {
            var s=game;
            var beat=DrawArenaAction(tick,out float wind);
            var hit=beat.Hit;
            float age=beat.Age;
            int chainEnd=VisibleChainEnd(beat,tick);
            recordRect=default;
            if(!ShowingHistory) {
                PlayerLabels(chainEnd>=0 || beat.Recap,tick);
                DrawSlip(beat,wind);
                HoldReturn(beat,wind);
                FinalPortraits(beat);
            }
            if(beat.Recap) ReplayFrame();
            if(TurnFight && !ShowingHistory) {
                ui.NextGroup();
                TurnBattle(beat,wind);
                return;
            }
            if(SimpleFinish) {
                ui.NextGroup();
                LastExchange(beat,wind);
                return;
            }
            if(!TurnFight) LearnByPlaying(beat);
            ui.NextGroup();
            Bars(beat,tick);
            ui.NextGroup();
            if(!beat.Recap) BingoContact(tick);
            if(beat.Recap) {
                int count=s.Hits.Count-beat.Start;
                ui.Badge(25,19,286,57,Chili);
                string heading=screenView==null?"리플레이":Roster.Rounds[s.Stage]+
                    (PlayingFinish?(hit.Cause==Technique.Overtime?" 최종 판정":" 결정타"):" 명장면");
                if(screenView!=null && filmCell>=0)
                    heading=Roster.Rounds[s.Stage]+" · "+Bingo.Names[session.Bingo[filmCell].Kind];
                ui.Words(heading+"    "+(beat.Index-beat.Start+1)+" / "+count,34,19,268,56,23);
                ui.Badge(1143,22,431,66,Ink);
                bool ruling=hit.Cause==Technique.Overtime;
                string reply=ruling?null:BoothReply(beat);
                string call=beat.Landed?Describe(hit):ruling?"최종 판정":NameOf(hit.From)+"의 한 수";
                ui.Words(call,1155,reply==null?24:21,407,reply==null?60:34,24,Sun);
                if(reply!=null) {
                    ui.Box(1144,54,428,33,Milk,9);
                    ui.Words(reply,1154,53,409,33,20,Ink);
                }
                if(screenView!=null) {
                    FilmControls(beat);
                    return;
                }
                if(beat.Finisher && beat.Landed) {
                    bool won=beat.Enemy==0;
                    string verdict=Roster.Rounds[s.Stage]+(won?" 승리":" 패배");
                    ui.Badge(574,97,452,47,won?Sun:Chili,13);
                    ui.Words(verdict,587,96,426,47,23,won?Ink:White);
                }
                ui.Words(CauseAt(beat.Index),34,822,432,61,25,Aqua,TextAnchor.MiddleLeft);
                for(int step=0;step<count;step++) {
                    float left=1535-(count-1-step)*71;
                    int current=beat.Index-beat.Start;
                    ui.Box(left-38,830,60,49,step==current?Sun:step<current?Aqua:Indigo,10);
                    ui.Words((step+1).ToString(),left-38,828,60,49,23,step<=current?Ink:White);
                }
            } else {
                ui.Badge(24,18,296,56,Ink,14);
                if(s.Rule==MarketRule.Payback && !ShowingHistory) PaybackTitle(beat);
                else ui.Words(RoundHeading(),36,18,267,55,23,Sun);
                Forecast(beat,wind);
                // Keep the opening estimate separate from the live health bars.
                if(ShowingHistory) {
                    ui.Box(1158,18,426,58,Ink,12,.94f);
                    if(TurnFight && inspecting) Button("turnRecord","기록 닫기",1170,20,390,56,Milk,22);
                    else ui.Words(historyClose,1158,19,426,55,23,Milk);
                    SealList(beat.VisibleCount);
                    PauseButton();
                    return;
                }
                if(chainEnd>=0) ChainStrip(chainEnd);
                // A long chain already has its own strip. Hand the announcer back to the
                // next signature in time to see it coming, without revealing its victim.
                bool announce=s.Spotlight && wind>3 && (hit==null || beat.Landed) &&
                    (!beat.Landed || age>=((s.Double || s.Cause!=Technique.Basic)?9:18));
                bool report=!announce && beat.Landed && age<18 && (hit.Focus!=0 || hit.Order>0 || hit.Blunder);
                if(s.Cue!=SealCue.None && beat.Landed && age>=6) {
                    string cue=s.Cue==SealCue.Guest?"첫 손님":"쌍도장 "+s.Streak+"/2";
                    Broadcast(cue+"   "+NameOf(s.Actor),Technique.Name(s.Cause)+"  발동!",true);
                }
                else if(s.Cause==Technique.Payback && beat.Landed && age>=6 && hit.From>=0) {
                    Broadcast(NameOf(s.Actor)+"의 되갚기  "+Roster.Change(hit),
                        NameOf(hit.From)+"  /  DJ 쿵  반반!",true);
                }
                else if(s.Cause==Technique.Pouch && beat.Landed && age>=6) {
                    Broadcast(NameOf(s.Actor)+"의 랜덤 캡슐","피해 8  /  회복 8",true);
                }
                else if(report) {
                    string reply=hit.Focus!=0 || hit.To<0 || Technique.IsExtra(hit.Cause)?BoothReply(beat):null;
                    if(hit.Partner>=0) Broadcast(Pair(hit.From,hit.Partner),Caption(hit).Target,false,reply,DuoId(hit.From,hit.Partner));
                    else if(hit.Cause==Technique.Pouch || hit.Cause==Technique.Payback)
                        Broadcast(NameOf(hit.From)+"의 "+Technique.Name(hit.Cause),Caption(hit).Target,false,reply);
                    else if(hit.Cause>=Technique.Coin && hit.Cause<=Technique.Bloom)
                        Broadcast(Technique.Name(hit.Cause),hit.Cause==Technique.Coin?Describe(hit):Caption(hit).Target,false);
                    else {
                        string label=hit.Cue!=SealCue.None?Reason(hit):hit.Order>0?(hit.Order+1)+"연쇄  ·  "+Reason(hit):
                            hit.Double || hit.Cause!=Technique.Basic?Reason(hit):hit.Blunder?"완벽한 팀워크!":"까랑의 특별 중계";
                        Broadcast(label,Describe(hit),false,reply);
                    }
                }
                else if(announce) Announce();
                else if(beat.Landed && age<18) {
                    ui.Box(1145,30,426,52,Ink,16,.91f);
                    ui.Words(Describe(hit),1153,32,408,48,22);
                }
            }
            PauseButton();
        }

        void ChangeBadge(Impact h,float x,float top,float width)
        {
            ui.Box(x,top+4,width,28,Ink,8,.38f);
            ui.Words(Caption(h).Badge,x+7,top-1,width-14,35,22,h.Delta>0?0xbaff60:0xff9978,TextAnchor.MiddleCenter,2);
        }

        // Numbers stay constant for many rendered frames, including the
        // interval between a network update and the visible impact.
        struct GaugeText
        {
            string prefix,spacing,caption;
            int value,limit;

            public string Show(string label,int current,int capacity,string gap="     ")
            {
                if(current!=value || capacity!=limit || prefix!=label || spacing!=gap) {
                    prefix=label;
                    spacing=gap;
                    value=current;
                    limit=capacity;
                    caption=label+gap+current+" / "+capacity;
                }
                return caption;
            }
        }
        GaugeText enemyText,teamText,chargeText;
        int visibleSeals=-1;
        string sealText;

        string HeldSeals()
        {
            // The same mask can occur with a different acquisition order.
            int order=0;
            for(int j=0;j<=game.Stage;j++) order=order*7+1+game.Starts[j].Stamps[me];
            if(visibleSeals==order) return sealText;
            visibleSeals=order;
            sealText="";
            for(int j=0;j<=game.Stage;j++)
                sealText+=(j==0?"":"   /   ")+Roster.Seals[game.Starts[j].Stamps[me]];
            return sealText;
        }

        string[] InputLabels(string suffix)
        {
            var labels=new string[Roster.Calls.Length];
            for(int verb=0;verb<labels.Length;verb++)
                labels[verb]=(verb==7?dashKey+"  ":verb==8?slamKey+"  ":"")+Roster.Calls[verb]+suffix;
            return labels;
        }


        void Bars(HitBeat beat,float tick)
        {
            var s=game;
            int enemy=beat.Enemy,team=beat.Team;
            float trail=beat.BarTrail;
            var h=beat.Hit;
            bool received=beat.Receipt && h.To>=0;
            float gain=feedback>0?beat.HealingTrail:0;
            ui.Badge(457,24,686,67,Milk,22);
            ui.Box(476,39,646,37,Ink,13);
            if(trail>0 && h.To<0) ui.Box(478,41,642f*(enemy-h.Delta*trail)/s.MaxEnemy,33,Milk,11);
            ui.Box(478,41,(642f*enemy/s.MaxEnemy),33,Chili,11);
            if(gain>0 && h.To<0) ui.Box(478+642f*(enemy-h.Delta)/s.MaxEnemy,41,642f*h.Delta/s.MaxEnemy,33,0xbaff60,6,gain);
            ui.Box(482,43,637f*enemy/s.MaxEnemy,7,White,4,.38f);
            if(enemy>0 && enemy*4<=s.MaxEnemy) ui.Words("막판!",504,35,114,41,22,Sun,TextAnchor.MiddleCenter,2);
            ui.Words(enemyText.Show(Roster.Beasts[s.Stage],enemy,s.MaxEnemy),493,23,614,65,27,White,TextAnchor.MiddleCenter,2);
            if(beat.Receipt && h.To<0) ChangeBadge(h,993,39,110);
            ui.Box(0,810,1600,90,Ink,0,.96f);
            ui.Box(0,810,1600,4,White);
            float top=Replay?835:822;
            ui.Box(548,top,513,40,Indigo,10);
            if(trail>0 && h.To>=0) ui.Box(548,top,513f*(team-h.Delta*trail)/s.MaxTeam,40,0xff784c,10);
            ui.Box(548,top,513f*team/s.MaxTeam,40,0x09cead,10);
            if(gain>0 && h.To>=0) ui.Box(548+513f*(team-h.Delta)/s.MaxTeam,top,513f*h.Delta/s.MaxTeam,40,0xbaff60,6,gain);
            ui.Box(550,top+2,508f*team/s.MaxTeam,7,Aqua,3);
            ui.Art("Broadcast",3,491,805,91,91);
            bool danger=team>0 && team*4<=s.MaxTeam;
            ui.Words(teamText.Show(danger?"팀 위기!":"팀 체력",team,s.MaxTeam),661,top-11,220,58,25,
                danger?Sun:White,TextAnchor.MiddleCenter,2);
            if(received) ChangeBadge(h,886,top+2,168);
            if(!Replay) {
                ChargeMeter(beat);
                if(TurnFight) {
                    ui.Words(turnHelp,24,816,466,34,20,White,TextAnchor.MiddleLeft);
                    ui.Words(turnCheers,24,851,466,34,19,Slate,TextAnchor.MiddleLeft);
                } else if(coaching) LessonStrip();
                else {
                    if(HandsVisible(beat)) RecentHands(beat,tick);
                    else {
                        ui.Words(fightHelp,24,816,466,34,19,White,TextAnchor.MiddleLeft);
                        ui.Words(cheerHelp,24,847,466,34,18,Slate,TextAnchor.MiddleLeft);
                    }
                    float fill=Mathf.Clamp01((Clock-lastInput)/.35f);
                    ui.Box(26,884,434,5,Indigo);
                    ui.Box(26,884,434*fill,5,Aqua);
                }
                string mine=HeldSeals();
                string status=buffered!=0?queuedInput[buffered]:Clock-lastInput<.6f?lastGesture[localVerb]:"도장과 전투 기록";
                if(HasCard) BingoMeter(tick,status,mine);
                else {
                    ui.Words(historyKey+"     ·     "+status,1088,819,492,35,20,Sun,TextAnchor.MiddleRight);
                    ui.Words(mine,1081,852,499,39,21,White,TextAnchor.MiddleRight);
                }
            }
        }

        static string[] SealPhrases(int rule)
        {
            var names=new string[Roster.Seals.Length];
            for(int i=0;i<names.Length;i++) names[i]=Roster.Seals[i]+"    "+Roster.EffectsFor(rule)[i];
            return names;
        }
        static readonly string[] legend=SealPhrases(MarketRule.First),clinicLegend=SealPhrases(MarketRule.Clinic);
        readonly string[] historyLabels=new string[7],historyEvents=new string[7];
        int historyTick=-1;

        void SealList(int shown)
        {
            ui.Box(547,143,476,195,Ink,9,.96f);
            ui.Words(Roster.Rules[game.Rule],573,150,424,55,27,Sun,TextAnchor.MiddleLeft);
            ui.Words(BattleRule(),573,207,424,118,23,White,TextAnchor.UpperLeft);
            if(HasCard) QuickCard();
            ui.Box(22,143,504,629,Ink,10,.96f);
            ui.Words("이번 판의 도장",51,154,437,49,30,Sun,TextAnchor.MiddleLeft);
            for(int seat=0; seat<game.Count;seat++) {
                float y=215+133*seat;
                ui.Words(NameOf(seat),52,y,436,31,21,Aqua,TextAnchor.MiddleLeft);
                for(int j=0;j<=game.Stage;j++) {
                    int stamp=game.Starts[j].Stamps[seat];
                    y+=29;
                    ui.Seal(stamp,new Vector2(61,y+16),29);
                    ui.Words((game.Rule==MarketRule.Clinic?clinicLegend:legend)[stamp],83,y,424,31,19,White,TextAnchor.MiddleLeft);
                }
            }
            ui.Box(1039,143,539,629,Ink,10,.96f);
            ui.Words("까랑의 중계 기록",1068,154,476,49,30,Sun,TextAnchor.MiddleLeft);
            ui.Words("최신순",1428,157,108,46,20,Slate,TextAnchor.MiddleRight);
            if(shown==0)
                ui.Words("첫 추첨을 기다리는 중",1064,351,478,56,24);
            // One visible contact per tick. New network reports contain fresh
            // objects but can't change the names or outcome of an old contact.
            int latest=shown==0?-1:game.Hits[shown-1].At;
            for(int i=0;i<historyLabels.Length && i<shown;i++) {
                var hit=game.Hits[shown-i-1];
                float y=214+77*i;
                if(latest!=historyTick) {
                    historyLabels[i]=(hit.Order>0?(hit.Order+1)+"연쇄  /  ":"")+CauseAt(shown-i-1);
                    historyEvents[i]=Describe(hit);
                }
                ui.Words(historyLabels[i],1070,y,472,31,19,hit.Blunder?Sun:Aqua,TextAnchor.MiddleLeft);
                ui.Words(historyEvents[i],1070,y+28,470,37,22,White,TextAnchor.MiddleLeft);
            }
            historyTick=latest;
        }
        string BoothReply(HitBeat beat)
        {
            var line=BoothLine.Read(game,beat);
            if(line.Text==null) return null;
            // The action names the player. The quip belongs to the character.
            string who=Roster.Actor(line.Speaker,game);
            if(who!=lastRole || line.Text!=lastLine) {
                lastRole=who;
                lastLine=line.Text;
                lastReply=who+"   “"+line.Text+"”";
            }
            return lastReply;
        }

        void Broadcast(string label,string action,bool pendingResult,string reply=null,int crest=-1)
        {
            ui.Art("Broadcast",0,1384,-17,228,208);
            ui.Badge(1161,20,255,45,pendingResult?Sun:Chili);
            ui.Words(label,1175,20,crest<0?227:181,42,21,pendingResult?Ink:White);
            ui.Box(1139,72,284,42,Ink,12);
            ui.Words(action,1148,71,266,42,21);
            if(crest>=0) ui.Crest(new Vector2(1385,43),81,crest,-7);
            // Keep the reply beside its cause, clear of the entire playing surface.
            if(reply!=null) {
                ui.Badge(1107,117,433,42,Milk,10);
                ui.Words(reply,1115,117,417,40,20,Ink);
            }
        }

        void Cross(float x,float y,float a,bool rival)
        {
            int color=rival?DuoArt.RivalCandy:0xacff29;
            ui.Box(x-14,y-6,28,12,Ink,0,a);
            ui.Box(x-6,y-14,12,28,Ink,0,a);
            ui.Box(x-12,y-4,24,8,color,0,a);
            ui.Box(x-4,y-12,8,24,color,0,a);
        }
    }
}

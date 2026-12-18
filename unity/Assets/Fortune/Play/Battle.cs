using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        readonly Vector2[] spots=new Vector2[4];
        readonly float[] sizes=new float[4];
        readonly float[] lifts=new float[4];
        readonly Rect[] nameplates=new Rect[4];
        const float OpponentX=Ring.Center, OpponentY=517;
        bool inspecting;
        static readonly string[] Excuses={
            "좋아. 손목은 풀렸네.", "박자 맞추랬지, 친구 맞추랬나?",
            "잠깐, 방금 누구 장부였지?", "배송지는 정확했는데."
        };
        bool Replay => game.Phase==Phase.Replay;
        string Venue => game.Stage==0?"MarketGate":game.Stage==1?"DrumCourt":"Festival";
        bool ShowingHistory => !Replay && !menu && (inspecting || Input.GetKey(KeyCode.Tab));
        string NameOf(int seat) => seat<0 ? Roster.Beasts[game.Stage] :
            network?room.Seats[seat].Name:Roster.Names[game.Players[seat].Hero];
        string Describe(Impact h) => Roster.Describe(h,NameOf(h.From),NameOf(h.To),h.Partner<0?null:NameOf(h.Partner));
        string Pair(int actor,int partner) => NameOf(actor)+" + "+NameOf(partner);
        static string FinishName(int verb) => verb<5?"기본":Roster.Calls[verb];
        static string Reason(Impact h)
        {
            if(h.Cue==SealCue.Guest) return "첫 손님 · "+Technique.Name(h.Cause);
            if(h.Cue==SealCue.Twin) return "쌍도장 · "+Technique.Name(h.Cause);
            if(h.Double) return "곱빼기 복권  ×2";
            if(h.Partner>=0 && (h.Verb>=5 || h.PartnerVerb>=5))
                return "합동기  ·  "+FinishName(h.Verb)+" + "+FinishName(h.PartnerVerb);
            if(h.Cause!=Technique.Basic) return Technique.Name(h.Cause);
            return h.From<0?"상대 행동":h.Verb==0?"자동 추첨":Roster.Calls[h.Verb]+" 시도";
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
            if(game.Phase==Phase.Draw) Reveal();
            else if(game.Phase==Phase.Result) {
                if(film!=null) DrawFilm();
                else if(bingoOpen && HasCard) BingoResults();
                else Results();
            }
            else Arena(Present);
        }

        void Reveal()
        {
            int stage=game.Stage;
            ui.Art(Venue,-1,0,0,1600,900);
            ui.Box(0,0,1600,900,Ink,0,.21f);
            ui.Box(-244,0,1222,900,Ink,166,.94f);
            ui.Box(-242,0,1237,900,Ink,166,.34f);
            for(int j=0;j<3;j++) {
                float left=62+228*j;
                ui.Badge(left,27,228,54,stage==j?Sun:stage>j?Aqua:Indigo);
                ui.Words("0"+(j+1)+"   "+Roster.Streets[j],left+8,28,210,50,24,stage>=j?Ink:Slate);
            }
            ui.Words(Roster.Beasts[stage],64,85,791,94,72,White,TextAnchor.MiddleLeft,3);
            ui.Words("“"+Roster.Taunts[stage]+"”",68,167,792,51,31,Milk,TextAnchor.MiddleLeft,lettering:lettering);
            ui.Badge(58,225,180,49,Aqua,11);
            ui.Words(Roster.Rules[game.Rule],60,225,174,48,23,Ink);
            ui.Words(Roster.RuleInfo[game.Rule],253,225,620,48,23,White,TextAnchor.MiddleLeft);
            ui.Badge(58,282,180,49,Sun,11);
            ui.Words(Roster.Signatures[stage],60,282,174,48,23,Ink);
            ui.Words(signatureOdds,253,282,610,48,23,Milk,TextAnchor.MiddleLeft);
            ActionChances();
            float intro=Mathf.Clamp01(game.Age/12f);
            float offset=(1-intro)*(1-intro)*280;
            ui.Oval(1210+offset,494,438,45,Ink,0,.28f);
            DrawBeast(1210+offset,502,stage==2?458:stage==1?344:356,0,feedback>0?6*Mathf.Sin(game.Age*.15f):0);
            WinForecast();
            float w=Mathf.Min(357,1400f/game.Count);
            for(int i=0;i<game.Count;i++) {
                var p=game.Players[i];
                float x=800-(w+16)*game.Count/2+i*(w+16);
                float y=541+Mathf.Max(0,11+4*i-game.Age)*4;
                ui.Box(x+3,y+8,w,196,Ink,12);
                ui.Box(x,y,w,196,i==me?Sun:Ink,12);
                ui.Box(x+6,y+6,w-12,184,i==me?0xfff1a2:Milk,9);
                ui.Box(x+6,y+6,w-12,56,Ink,8);
                ui.Box(x+20,y+14,11,38,Colors[p.Hero],3);
                ui.Words((me==i?"나  /  ":"")+NameOf(i),x+38,y+3,w-65,56,24,me==i?Sun:White);
                ui.Words(Roster.Seals[p.LastSeal],x+12,y+67,w-24,65,32,Ink);
                ui.Words(Roster.Effects[p.LastSeal],x+13,y+131,w-26,45,21,Indigo);
            }
            float pct=Mathf.Clamp01(game.Age/(float)Frame.IntroTicks);
            ui.Box(0,794,1600,106,Ink,0,.96f);
            ui.Box(0,794,1600*pct,7,Aqua);
            ui.Words("팀 체력  "+game.Team+" / "+game.MaxTeam,67,808,270,40,26,Aqua,TextAnchor.MiddleLeft);
            ui.Words(chargeText.Show("합동기",game.Charge,game.Capacity,"  "),67,849,270,37,22,Sun,TextAnchor.MiddleLeft);
            string guide=stage==0?"우리 패 한 칸, 오발은 두 칸! 가득 차면 합동기가 나간다.":stage==1?"합동기는 둘이 같이 쳐. 친구를 맞혀도 위력은 그대로야.":"범장원은 뺏은 체력을 반대편에 꽃으로 건넨다.";
            if(changedOdds) guide="처음 맞은 우리 편은 도장 발동!    /    오발은 합동기 두 칸.";
            ui.Words(guide,344,bingoHint==null?814:804,network?870:744,bingoHint==null?68:43,23);
            if(bingoHint!=null) ui.Words(bingoHint,344,845,network?870:744,45,21,Aqua);
            int seconds=Mathf.CeilToInt((Frame.IntroTicks-game.Age)/(float)Frame.Rate);
            if(network) ui.Words(seconds+"초 뒤 시작",1229,814,291,68,27,Sun,TextAnchor.MiddleRight);
            else {
                ui.Words(seconds+"초",1094,814,99,68,25,White);
                Button("skip","Space   바로 시작",1209,818,321,62,Sun,24);
            }
            PauseButton();
        }

        void DrawBeast(float center,float feet,float size,int pose,float lift)
        {
            if(game.Stage==2) ui.Actor("Tiger",pose,center,feet,size,false,lift);
            else ui.Actor("Rivals",game.Stage*2+(pose==1?1:0),center,feet,size,false,lift);
        }

        void PauseButton()
        {
            bool play=game.Phase!=Phase.Draw;
            Button("pause","메뉴",play?328:1463,19,108,50,White,21);
        }

        void Arena(float tick)
        {
            var s=game;
            var beat=new HitBeat(s,tick);
            if(screenView!=null) film.Place(s,beat.Index);
            var hit=beat.Hit;
            float age=beat.Age;
            float wind=Replay?0:s.TargetAt-s.PhaseTicks-(tick-s.Now);
            DrawExchange(beat,tick,wind);
            // Keep name tags, gauges, broadcast and buttons steady even when a hit moves the ring.
            ui.ArenaOffset=Vector2.zero;
            int chainEnd=VisibleChainEnd(beat,tick);
            if(!ShowingHistory)
                for(int i=0;i<s.Count;i++) Tag(i,chainEnd>=0 || beat.Recap);
            LearnByPlaying(beat);
            Bars(beat,tick);
            if(!beat.Recap) BingoContact(tick);
            if(beat.Recap) {
                int count=s.Hits.Count-beat.Start;
                ui.Badge(25,19,286,57,Chili);
                string heading=screenView!=null?Roster.Rounds[s.Stage]+" 명장면":"결정적 장면";
                if(screenView!=null && filmCell>=0)
                    heading=Roster.Rounds[s.Stage]+" · "+Bingo.Names[session.Bingo[filmCell].Kind];
                ui.Words(heading+"    "+(beat.Index-beat.Start+1)+" / "+count,34,19,268,56,23);
                ui.Badge(1143,22,431,66,Ink);
                ui.Words(beat.Landed?Describe(hit):NameOf(hit.From)+"의 한 수",1155,24,407,60,24,Sun);
                if(screenView!=null) {
                    FilmControls(beat);
                    return;
                }
                if(beat.Finisher && beat.Landed) {
                    bool won=beat.Enemy==0;
                    string estimate=roundForecasts[s.Stage];
                    string verdict=(estimate==null?"":"예상 "+estimate+"    /    ")+Roster.Rounds[s.Stage]+(won?" 승리!":" 패배");
                    ui.Badge(596,97,408,47,won?Sun:Chili,13);
                    ui.Words(verdict,609,96,382,47,23,won?Ink:White);
                }
                ui.Words("발동   /   "+Reason(hit),34,822,432,61,26,Aqua,TextAnchor.MiddleLeft);
                for(int step=0;step<count;step++) {
                    float left=1535-(count-1-step)*71;
                    int current=beat.Index-beat.Start;
                    ui.Box(left-38,830,60,49,step==current?Sun:step<current?Aqua:Indigo,10);
                    ui.Words((step+1).ToString(),left-38,828,60,49,23,step<=current?Ink:White);
                }
            } else {
                ui.Badge(24,18,296,56,Ink,14);
                string title=s.Rule>0?Roster.Rules[s.Rule]+(s.Frenzy?" 발동":""):Roster.Streets[0];
                ui.Words(Roster.Rounds[s.Stage]+"   /   "+title,36,18,267,55,23,Sun);
                Forecast(beat,wind);
                // Keep the opening estimate separate from the live health bars.
                if(ShowingHistory) {
                    ui.Words("Tab 키를 놓으면 닫기",1145,30,426,52,22,White,TextAnchor.MiddleCenter,3);
                    SealList();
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
                else if(s.Cause==Technique.Pouch && beat.Landed && age>=6) {
                    Broadcast(NameOf(s.Actor)+"의 복주머니","피해 8  /  회복 8",true);
                }
                else if(report) {
                    string reply=null;
                    if(hit.Blunder && (hit.To<0 || (hit.From!=hit.To && hit.Focus!=0))) {
                        int hero=s.Players[hit.From].Hero;
                        reply=NameOf(hit.From)+"   “"+(hit.To<0?Roster.Blunders[hero]:Excuses[hero])+"”";
                    }
                    if(hit.Partner>=0) Broadcast("합동   "+Pair(hit.From,hit.Partner),NameOf(hit.To)+"  "+Roster.Change(hit),false,reply);
                    else if(hit.Cause==Technique.Pouch)
                        Broadcast(NameOf(hit.From)+"의 복주머니",NameOf(hit.To)+"  "+Roster.Change(hit),false,reply);
                    else if(hit.Cause>=Technique.Coin && hit.Cause<=Technique.Bloom)
                        Broadcast(Technique.Name(hit.Cause),hit.Cause==Technique.Coin?Describe(hit):NameOf(hit.To)+"  "+Roster.Change(hit),false);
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

        void Tag(int i,bool chainVisible)
        {
            var p=spots[i];
            float size=sizes[i];
            int shade=Colors[game.Players[i].Hero];
            bool away=network && !room.Seats[i].Online;
            bool star=!Replay && game.Favorite==i;
            bool warning=!Replay && game.Spotlight && (game.Actor==i || game.Partner==i) && game.TargetAt-game.PhaseTicks>6;
            string name=(i==me?"나 ":"")+NameOf(i)+(away?"  자동":"")+(star?"  인기 폭발":"");
            float w=Mathf.Clamp(26+name.Length*16,65,223);
            float x=Mathf.Clamp(p.x,w/2+10,1590-w/2);
            float y=Mathf.Max(102,p.y-size*.92f-lifts[i]-46);
            // Avoid placing a name over a rival's paw or a friend's shoes.
            bool below=p.y>OpponentY && Mathf.Abs(p.x-OpponentX)<cast[BossSlot].Size*.58f;
            if(x+w*.5f>1100 && y<167) below=true;
            if(x-w*.5f<330 && y<141) below=true;
            if(chainVisible && x+w*.5f>444 && x-w*.5f<1156 && y<151) below=true;
            if(numberRect.Overlaps(new Rect(x-w*.5f,y,w,44))) below=true;
            for(int j=0;j<i;j++)
                if(nameplates[j].Overlaps(new Rect(x-w*.5f,y,w,44))) below=true;
            for(int j=0;j<game.Count;j++)
                if(i!=j && Mathf.Abs(p.x-spots[j].x)<w*.5f+sizes[j]*.36f &&
                    spots[j].y>=y-10 && spots[j].y<y+80) below=true;
            if(below) {
                y=Mathf.Min(p.y+15,777);
                if(numberRect.Overlaps(new Rect(x-w*.5f,y,w,31))) {
                    float side=x<numberRect.center.x?-1:1;
                    x=Mathf.Clamp(numberRect.center.x+side*(numberRect.width+w+8)*.5f,w/2+10,1590-w/2);
                }
                for(int j=0;j<i;j++) {
                    Rect tag=nameplates[j];
                    if(!tag.Overlaps(new Rect(x-w*.5f,y,w,31))) continue;
                    float left=tag.xMin-w*.5f-4,right=tag.xMax+w*.5f+4;
                    x=right+w*.5f>1590 || (x<tag.center.x && left-w*.5f>=10)?left:right;
                }
            }
            else {
                ui.Pointer(x,y+43,25,17,Ink);
                ui.Pointer(x,y+39,16,11,shade);
            }
            nameplates[i]=new Rect(x-w*.5f-4,y-3,w+(warning?39:8),below?36:48);
            ui.Box(x-w*.5f,y,w,29,Ink,6,.93f);
            ui.Box(x-w*.5f+6,y+4,4,21,shade,2);
            ui.Words(name,x-w*.5f+10,y-1,w-16,28,18,i==me||star?Sun:White);
            if(warning) {
                int verb=game.Actor==i?game.Verb:game.PartnerVerb;
                string sign=verb==7?"Q":verb==8?"E":"!";
                ui.Words(sign,x+w/2-2,y-16,38,55,sign=="!"?42:31,Sun,TextAnchor.MiddleCenter,3);
            }
            if(!Replay) Reaction(i,x,y,w,warning);
        }

        void Reaction(int i,float x,float y,float tagWidth,bool warning)
        {
            var f=game.Players[i];
            float age=Present-f.CheerAt;
            if(f.Cheer==0 || age<0 || age>=Frame.CheerTicks) return;
            // Keep the name visible. Prefer the clear side at the same height, including near the HUD.
            float cy=Mathf.Clamp(y+10,175,770);
            float best=float.MaxValue,cx=x;
            for(int k=0;k<2;k++) {
                float dir=(x<800)==(k==0)?1:-1;
                float test=x+dir*(tagWidth*.5f+94+(dir>0 && warning?27:0));
                if(test<84 || test>1516) continue;
                float penalty=0;
                if(numberRect.Overlaps(new Rect(test-80,cy-36,160,72))) penalty+=7;
                if(Mathf.Abs(test-OpponentX)<cast[BossSlot].Size*.5f+65 && cy>OpponentY-cast[BossSlot].Size && cy<OpponentY+40) penalty+=2;
                for(int j=0;j<game.Count;j++) if(i!=j && Mathf.Abs(spots[j].x-test)<144 &&
                    spots[j].y>cy-49 && spots[j].y<cy+sizes[j]+80) penalty+=4;
                if(penalty<best) { best=penalty; cx=test; }
            }
            float grow=feedback==0?1:1+.12f*Hop(age/4);
            float w=143*grow,h=68*grow;
            ui.Balloon(cx-w*.5f,cy-h*.5f,w,h,x+(cx>x?1:-1)*(tagWidth*.5f+3),y+16);
            ui.Words(Roster.Cheers[f.Cheer-1],cx-w*.43f,cy-h*.43f,w*.86f,h*.86f,36,Ink,lettering:lettering,rotation:cx>x?4:-4);
        }

        void ChangeBadge(Impact h,float x,float top,float width)
        {
            ui.Box(x,top+4,width,28,Ink,8,.38f);
            string who=h.To<0?"":NameOf(h.To)+"  ";
            ui.Words(who+Roster.Change(h),x+7,top-1,width-14,35,22,h.Delta>0?0xbaff60:0xff9978,TextAnchor.MiddleCenter,2);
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

        string HeldSeals(Fighter player)
        {
            if(visibleSeals==player.Seals) return sealText;
            visibleSeals=player.Seals;
            sealText="";
            for(int i=0;i<Roster.Seals.Length;i++) if(player.Has(i))
                sealText+=(sealText==""?"":"   /   ")+Roster.Seals[i];
            return sealText;
        }

        static string[] InputLabels(string suffix)
        {
            var labels=new string[Roster.Calls.Length];
            for(int verb=0;verb<labels.Length;verb++)
                labels[verb]=(verb==7?"Q  ":verb==8?"E  ":"")+Roster.Calls[verb]+suffix;
            return labels;
        }
        static readonly string[] queuedInput=InputLabels(" 대기"),lastGesture=InputLabels(" 시도");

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
                if(coaching) LessonStrip();
                else {
                    ui.Words("WASD 이동   클릭 공격   Space 회피   Q 파고들기   E 찍기",24,816,466,34,19,White,TextAnchor.MiddleLeft);
                    ui.Words("1 ㅋㅋㅋ    2 미안!    3 최고!    4 억울해!     T 조작 안내",24,847,466,34,18,Slate,TextAnchor.MiddleLeft);
                    float fill=Mathf.Clamp01((Clock-lastInput)/.35f);
                    ui.Box(26,884,434,5,Indigo);
                    ui.Box(26,884,434*fill,5,Aqua);
                }
                string mine=HeldSeals(s.Players[me]);
                string status=buffered!=0?queuedInput[buffered]:Clock-lastInput<.6f?lastGesture[localVerb]:"확률 · 도장 · 기록";
                if(HasCard) BingoMeter(tick,status,mine);
                else {
                    ui.Words("Tab     ·     "+status,1088,819,492,35,20,Sun,TextAnchor.MiddleRight);
                    ui.Words(mine,1081,852,499,39,21,White,TextAnchor.MiddleRight);
                }
            }
        }

        static string[] SealPhrases()
        {
            var names=new string[Roster.Seals.Length];
            for(int i=0;i<names.Length;i++) names[i]=Roster.Seals[i]+"    "+Roster.Effects[i];
            return names;
        }
        static readonly string[] legend=SealPhrases();
        readonly string[] historyLabels=new string[7],historyEvents=new string[7];
        int historyTick=-1;

        void SealList()
        {
            OddsRecap();
            if(HasCard) QuickCard();
            ui.Box(22,143,504,629,Ink,10,.96f);
            ui.Words("이번 판의 도장",51,154,437,49,30,Sun,TextAnchor.MiddleLeft);
            for(int seat=0; seat<game.Count;seat++) {
                var p=game.Players[seat];
                float y=215+133*seat;
                ui.Words(NameOf(seat),52,y,436,31,21,Aqua,TextAnchor.MiddleLeft);
                for(int t=0;t<6;t++) if(p.Has(t)) {
                    y+=28;
                    ui.Words(legend[t],52,y,438,31,19,White,TextAnchor.MiddleLeft);
                }
            }
            ui.Box(1039,143,539,629,Ink,10,.96f);
            ui.Words("까랑의 중계 기록",1068,154,476,49,30,Sun,TextAnchor.MiddleLeft);
            ui.Words("최신순",1428,157,108,46,20,Slate,TextAnchor.MiddleRight);
            int shown=game.Hits.Count;
            if(shown>0 && Present-game.Latest.At<HitBeat.Flight) shown--;
            if(shown==0)
                ui.Words("첫 추첨을 기다리는 중",1064,351,478,56,24);
            // One visible contact per tick. New network reports contain fresh
            // objects but can't change the names or outcome of an old contact.
            int latest=shown==0?-1:game.Hits[shown-1].At;
            for(int i=0;i<historyLabels.Length && i<shown;i++) {
                var hit=game.Hits[shown-i-1];
                float y=214+77*i;
                if(latest!=historyTick) {
                    historyLabels[i]=(hit.Order>0?(hit.Order+1)+"연쇄  /  ":"")+Reason(hit);
                    historyEvents[i]=Describe(hit);
                }
                ui.Words(historyLabels[i],1070,y,472,31,17,hit.Blunder?Sun:Aqua,TextAnchor.MiddleLeft);
                ui.Words(historyEvents[i],1070,y+28,470,37,22,White,TextAnchor.MiddleLeft);
            }
            historyTick=latest;
        }
        void Broadcast(string label,string action,bool pendingResult,string reply=null)
        {
            ui.Art("Broadcast",0,1384,-17,228,208);
            ui.Badge(1161,20,255,45,pendingResult?Sun:Chili);
            ui.Words(label,1175,20,227,42,21,pendingResult?Ink:White);
            ui.Box(1139,72,284,42,Ink,12);
            ui.Words(action,1148,71,266,42,21);
            // Keep the reply beside its cause, clear of the entire playing surface.
            if(reply!=null) {
                ui.Badge(1107,117,433,42,Milk,10);
                ui.Words(reply,1115,117,417,40,20,Ink);
            }
        }

        void Cross(float x,float y,float a)
        {
            ui.Box(x-14,y-6,28,12,Ink,0,a);
            ui.Box(x-6,y-14,12,28,Ink,0,a);
            ui.Box(x-12,y-4,24,8,0xacff29,0,a);
            ui.Box(x-4,y-12,8,24,0xacff29,0,a);
        }
    }
}

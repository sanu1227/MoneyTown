using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        readonly Vector2[] spots=new Vector2[4];
        readonly float[] sizes=new float[4];
        readonly float[] lifts=new float[4];
        const float OpponentX=806, OpponentY=517;
        bool inspecting;
        static readonly string[] Excuses={
            "좋아. 손목은 풀렸네.", "박자 맞추랬지, 친구 맞추랬나?",
            "잠깐, 방금 누구 장부였지?", "배송지는 정확했는데."
        };
        bool Replay => game.Phase==Phase.Replay;
        bool ShowingHistory => !Replay && !menu && (inspecting || Input.GetKey(KeyCode.Tab));
        string NameOf(int seat) => seat<0 ? Roster.Beasts[game.Stage] :
            network?room.Seats[seat].Name:Roster.Names[game.Players[seat].Hero];

        void DrawMatch()
        {
            if(game==null) return;
            if(game.Phase==Phase.Draw) Reveal();
            else if(game.Phase==Phase.Result) Results();
            else Arena();
        }

        void Reveal()
        {
            int stage=game.Stage;
            ui.Backdrop();
            ui.Badge(592,36,416,62,Sun);
            ui.Words("복작시장    /    "+Roster.Rounds[stage]+"    0"+(stage+1),589,36,420,61,27,Ink);
            ui.Words(Roster.Beasts[stage]+" 등장!",75,124,766,106,67,White,TextAnchor.MiddleLeft,3);
            ui.Words(Roster.Taunts[stage],80,246,748,64,30,Milk,TextAnchor.MiddleLeft);
            ui.Badge(77,335,266,60,Aqua);
            ui.Words(Roster.Rules[game.Rule],77,334,266,58,29,Ink);
            ui.Words(Roster.RuleInfo[game.Rule],80,408,835,74,27,White,TextAnchor.MiddleLeft);
            float intro=Mathf.Clamp01(game.Age/12f);
            float offset=(1-intro)*(1-intro)*280;
            ui.Oval(1190+offset,465,485,59,Ink,0,.6f);
            DrawBeast(1190+offset,478,432,0,0);
            float w=Mathf.Min(357,1400f/game.Count);
            for(int i=0;i<game.Count;i++) {
                var p=game.Players[i];
                float x=800-(w+16)*game.Count/2+i*(w+16);
                float y=535+Mathf.Max(0,11+4*i-game.Age)*4;
                ui.Box(x,y,w,202,i==me?Sun:Ink,10);
                ui.Box(x+6,y+6,w-12,190,Ink,8);
                ui.Box(x+7,y+6,w-14,54,Colors[p.Hero],8);
                ui.Words((me==i?"나  /  ":"")+NameOf(i),x+15,y+3,w-30,54,25,White,TextAnchor.MiddleCenter,2);
                ui.Words(Roster.Seals[p.LastSeal],x+12,y+65,w-24,67,33,Sun);
                ui.Words(Roster.Effects[p.LastSeal],x+13,y+136,w-26,45,20,White);
            }
            float pct=Mathf.Clamp01(game.Age/(float)Frame.IntroTicks);
            ui.Box(300,810,1000,10,Slate,4,.4f);
            ui.Box(300,810,1000*pct,10,Aqua,4);
            ui.Words("모두의 체력  "+game.Team+" / "+game.MaxTeam+"     ·     "+Mathf.CeilToInt((Frame.IntroTicks-game.Age)/(float)Frame.Rate)+"초 뒤 시작",256,834,1088,46,22);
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

        void Arena()
        {
            var s=game;
            float tick=Present;
            var beat=new HitBeat(s,tick);
            var hit=beat.Hit;
            float age=beat.Age;
            float wind=Replay?0:s.TargetAt-s.PhaseTicks-(tick-s.Now);
            DrawExchange(beat,tick,wind);
            // Keep name tags, gauges, broadcast and buttons steady even when a hit moves the ring.
            ui.ArenaOffset=Vector2.zero;
            if(!ShowingHistory)
                for(int i=0;i<s.Count;i++) Tag(i,beat);
            Bars(beat);
            if(beat.Recap) {
                int count=s.Hits.Count-beat.Start;
                ui.Badge(25,19,286,57,Chili);
                ui.Words("결정적 장면    "+(beat.Index-beat.Start+1)+" / "+count,34,19,268,56,23);
                ui.Badge(1143,22,431,66,Ink);
                ui.Words(beat.Landed?Roster.Describe(hit,s):NameOf(hit.From)+"의 한 수",1155,24,407,60,24,Sun);
                string why=hit.Order>0?Roster.Seals[hit.Cause]:hit.Cause==6?"끝장 추첨":
                    hit.From<0?"상대 행동":hit.Verb==0?"자동 추첨":Roster.Calls[hit.Verb]+" 시도";
                ui.Words("발동   /   "+why,34,822,432,61,26,Aqua,TextAnchor.MiddleLeft);
                for(int step=0;step<count;step++) {
                    float left=1535-(count-1-step)*71;
                    int current=beat.Index-beat.Start;
                    ui.Box(left-38,830,60,49,step==current?Sun:step<current?Aqua:Indigo,10);
                    ui.Words((step+1).ToString(),left-38,828,60,49,23,step<=current?Ink:White);
                }
            } else {
                ui.Badge(24,18,296,56,Ink,14);
                ui.Words(Roster.Rounds[s.Stage]+"    /    "+Roster.Streets[s.Stage],36,18,267,55,24,Sun);
                if(s.Rule>0) {
                    ui.Box(35,85,243,43,Indigo,10);
                    ui.Words(Roster.Rules[s.Rule]+(s.Frenzy?" 발동":""),40,83,232,43,21,Aqua);
                }
                // The two record panels replace the floating captions, leaving the ring visible.
                if(ShowingHistory) {
                    ui.Words("Tab 키를 놓으면 닫기",1145,30,426,52,22,White,TextAnchor.MiddleCenter,3);
                    SealList();
                    PauseButton();
                    return;
                }
                bool report=beat.Landed && age<18 && (hit.Focus!=0 || hit.Order>0 || hit.Blunder);
                if(report)
                    Broadcast(hit.Order>0?Roster.Seals[hit.Cause]+"  ×"+(hit.Order+1):hit.Blunder?"완벽한 팀워크!":"까랑의 특별 중계",Roster.Describe(hit,s),false);
                else if(s.Spotlight && wind>6) Broadcast(s.Cause==6?"끝장 추첨":NameOf(s.Actor)+"의 한 수", "결과는 잠시 후!",true);
                else if(beat.Landed && age<18) {
                    ui.Box(1145,30,426,52,Ink,16,.91f);
                    ui.Words(Roster.Describe(hit,s),1153,32,408,48,22);
                }
                if(s.Spotlight && s.Actor>=0 && wind>6)
                    ui.Words("!",spots[s.Actor].x-110,spots[s.Actor].y-212,64,80,62,Sun,TextAnchor.MiddleCenter,3);
                if(beat.Landed && hit.Blunder && hit.To<0 && age<19) {
                    Quip(NameOf(hit.From)+"   “"+Roster.Blunders[s.Players[hit.From].Hero]+"”");
                } else if(beat.Landed && hit.Blunder && hit.From!=hit.To && hit.Focus!=0 && age<19) {
                    Quip(NameOf(hit.From)+"   “"+Excuses[s.Players[hit.From].Hero]+"”");
                }
            }
            PauseButton();
        }

        void Quip(string line)
        {
            float left=0,right=1600;
            for(int i=0;i<game.Count;i++) if(spots[i].y>600) {
                if(spots[i].x<800) left=spots[i].x+sizes[i]*.46f+14;
                else right=spots[i].x-sizes[i]*.46f-14;
            }
            if(right-left<224) return;
            float w=Mathf.Min(480,right-left);
            float x=Mathf.Clamp(800-w/2,left,right-w);
            ui.Badge(x,572,w,65,Milk);
            ui.Words(line,x+12,572,w-24,63,22,Ink);
        }

        void Tag(int i,HitBeat beat)
        {
            var p=spots[i];
            float size=sizes[i];
            bool front=game.Players[i].Y>600;
            int shade=Colors[game.Players[i].Hero];
            bool away=network && !room.Seats[i].Online;
            string name=(i==me?"나  ":"")+NameOf(i)+(away?"  자동":"");
            bool star=!Replay && game.Favorite==i;
            float w=Mathf.Clamp(44+name.Length*18,99,239);
            float x=front?p.x:p.x+(p.x>800?-1:1)*(size*.45f+w*.5f);
            // When a back-row attacker leaps toward the middle, leave the striking limb visible.
            if(!front && beat.Hit!=null && beat.Hit.From==i && beat.Thrust>0) {
                float outside=p.x+(p.x>800?1:-1)*(size*.45f+w*.5f);
                if(outside>w/2+8 && outside<1592-w/2) x=outside;
            }
            x=Mathf.Clamp(x,w/2+9,1591-w/2);
            float y=front?Mathf.Min(767,p.y+11):Mathf.Max(144,p.y-size*.79f);
            ui.Box(x-w/2,y,w,36,Ink,8);
            ui.Box(x-w/2+7,y+5,5,26,shade);
            ui.Words(name,x-w/2+12,y-1,w-19,34,20,i==me?Sun:White);
            float arrow=p.y-size*.92f-lifts[i];
            ui.Pointer(p.x,arrow,39,27,Ink);
            ui.Pointer(p.x,arrow-6,26,18,shade);
            if(star) ui.Words("인기 폭발",p.x-84,arrow-62,168,33,20,Sun,TextAnchor.MiddleCenter,2);
        }

        void Bars(HitBeat beat)
        {
            var s=game;
            int enemy=beat.Enemy,team=beat.Team;
            float trail=beat.BarTrail;
            ui.Badge(457,24,686,67,Milk,22);
            ui.Box(476,39,646,37,Ink,13);
            if(trail>0 && beat.Hit.To<0) ui.Box(478,41,642f*(enemy-beat.Hit.Delta*trail)/s.MaxEnemy,33,Milk,11);
            ui.Box(478,41,(642f*enemy/s.MaxEnemy),33,Chili,11);
            ui.Box(482,43,637f*enemy/s.MaxEnemy,7,White,4,.38f);
            ui.Words(Roster.Beasts[s.Stage]+"     "+enemy+" / "+s.MaxEnemy,493,23,614,65,27,White,TextAnchor.MiddleCenter,2);
            ui.Box(0,810,1600,90,Ink,0,.96f);
            ui.Box(0,810,1600,4,White);
            ui.Box(548,835,513,40,Indigo,10);
            if(trail>0 && beat.Hit.To>=0) ui.Box(548,835,513f*(team-beat.Hit.Delta*trail)/s.MaxTeam,40,0xff784c,10);
            ui.Box(548,835,513f*team/s.MaxTeam,40,0x09cead,10);
            ui.Box(550,837,508f*team/s.MaxTeam,7,Aqua,3);
            ui.Art("Broadcast",3,491,805,91,91);
            ui.Words("팀 체력     "+team+" / "+s.MaxTeam,591,824,452,58,25,White,TextAnchor.MiddleCenter,2);
            if(!Replay) {
                ui.Words("WASD  이동     클릭  공격     Space  회피     Q E  특수",24,824,466,43,19,White,TextAnchor.MiddleLeft);
                float fill=Mathf.Clamp01((Clock-lastInput)/.35f);
                ui.Box(28,871,434,5,Indigo);
                ui.Box(28,871,434*fill,5,Aqua);
                var p=s.Players[me];
                string mine="";
                for(int i=0;i<6;i++) if(p.Has(i)) mine+=(mine==""?"":"   /   ")+Roster.Seals[i];
                int verb=buffered!=0?buffered:localVerb;
                string action=verb>=7?Roster.Tricks[p.Hero]:Roster.Calls[verb];
                string status=buffered!=0?action+" 대기":Clock-lastInput<.6f?action+" 시도":"Tab  도장과 사건 기록";
                ui.Words("내 도장   "+(s.Stage+1)+"개     ·     "+status,1088,819,492,35,18,Sun,TextAnchor.MiddleRight);
                ui.Words(mine,1081,852,499,39,21,White,TextAnchor.MiddleRight);
            }
        }

        void SealList()
        {
            ui.Box(22,143,504,629,Ink,10,.96f);
            ui.Words("이번 판의 도장",51,154,437,49,30,Sun,TextAnchor.MiddleLeft);
            for(int seat=0; seat<game.Count;seat++) {
                var p=game.Players[seat];
                float y=215+133*seat;
                ui.Words(NameOf(seat),52,y,436,31,21,Aqua,TextAnchor.MiddleLeft);
                for(int t=0;t<6;t++) if(p.Has(t)) {
                    y+=28;
                    ui.Words(Roster.Seals[t]+"    "+Roster.Effects[t],52,y,438,31,19,White,TextAnchor.MiddleLeft);
                }
            }
            ui.Box(1039,143,539,629,Ink,10,.96f);
            ui.Words("까랑의 중계 기록",1068,154,476,49,30,Sun,TextAnchor.MiddleLeft);
            ui.Words("최신순",1428,157,108,46,20,Slate,TextAnchor.MiddleRight);
            int shown=game.Hits.Count;
            if(shown>0 && Present-game.Latest.At<HitBeat.Flight) shown--;
            if(shown==0)
                ui.Words("첫 추첨을 기다리는 중",1064,351,478,56,24);
            for(int i=0;i<7 && i<shown;i++) {
                var hit=game.Hits[shown-i-1];
                float y=214+77*i;
                string reason=hit.Order>0?(hit.Order+1)+"연쇄  /  "+Roster.Seals[hit.Cause]:
                    hit.Cause==6?"끝장 추첨":hit.From<0?"상대 행동":hit.Verb==0?"자동 추첨":Roster.Calls[hit.Verb]+" 시도";
                ui.Words(reason,1070,y,472,31,17,hit.Blunder?Sun:Aqua,TextAnchor.MiddleLeft);
                ui.Words(Roster.Describe(hit,game),1070,y+28,470,37,22,White,TextAnchor.MiddleLeft);
            }
        }
        void Broadcast(string label,string action,bool pendingResult)
        {
            ui.Art("Broadcast",0,1384,-17,228,208);
            ui.Badge(1161,24,255,53,pendingResult?Sun:Chili);
            ui.Words(label,1175,24,227,49,21,pendingResult?Ink:White);
            ui.Box(1084,87,339,56,Ink,13);
            ui.Words(action,1096,89,315,50,21);
        }

        void Cross(float x,float y,float a)
        {
            ui.Box(x-19,y-8,38,16,Ink,0,a);
            ui.Box(x-8,y-19,16,38,Ink,0,a);
            ui.Box(x-16,y-5,32,10,0xacff29,0,a);
            ui.Box(x-5,y-16,10,32,0xacff29,0,a);
        }
    }
}

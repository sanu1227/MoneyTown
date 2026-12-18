using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        readonly Vector2[] spots=new Vector2[4];
        readonly float[] sizes=new float[4];
        const float OpponentX=817, OpponentY=483;
        bool Replay => game.Phase==Phase.Replay;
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
            Button("pause","메뉴",1463,19,113,50,White,21);
        }

        void Arena()
        {
            var s=game;
            ui.Art("Festival",-1,0,0,1600,900);
            float tick=Present;
            int start=s.Hits.Count-1;
            if(Replay) {
                while(start>0 && s.Hits[start-1].Root==s.Latest.Root) start--;
                ui.Box(0,0,1600,900,Ink,0,.17f);
            }
            int count=s.Hits.Count-start;
            float replayTime=Replay?Mathf.Clamp((tick-s.Since)*count/Frame.ReplayTicks,0,count-.001f):0;
            int visible=Replay?start+Mathf.FloorToInt(replayTime):start;
            Impact hit=visible<0?null:s.Hits[visible];
            float age=hit==null?999:Replay?(replayTime%1f)*24-7:tick-hit.At;
            int team=s.Team,enemy=s.Enemy;
            if(Replay) for(int j=visible+(age<0?0:1);j<s.Hits.Count;j++) {
                var future=s.Hits[j];
                if(future.To<0) enemy-=future.Delta; else team-=future.Delta;
            }
            float recoil=age>=0 && age<10 ? Mathf.Sin(Mathf.PI*age/10f):0;
            float wind=Replay?0:s.TargetAt-s.PhaseTicks;
            bool act=wind>0 && wind<6;
            int bossPose=act && s.Actor<0?1:0;
            if(hit!=null && age<12) {
                if(hit.From<0 && age<6) bossPose=1;
                if(hit.To<0 && age>=0) bossPose=hit.Delta<0?2:3;
            }
            float bossSize=s.Stage==2?443:s.Stage==1?317:307;
            bool tapped=hit!=null && hit.To<0 && age<12 && age>=0;
            float bossY=OpponentY+(bossPose==1?16:0);
            ui.Oval(OpponentX,bossY,bossSize*.88f,62,Ink,0,.21f);
            DrawBeast(OpponentX+(tapped?12*recoil:0),bossY,bossSize,bossPose,
                tapped?26*recoil:3*Mathf.Sin(tick*.21f));

            for(int i=0;i<s.Count;i++) {
                var f=s.Players[i];
                float elapsed=Replay?20:tick-f.MoveAt;
                float t=Mathf.SmoothStep(0,1,Mathf.Clamp01(elapsed/6f));
                float px=Mathf.Lerp(f.StartX,f.X,t);
                float py=Mathf.Lerp(f.StartY,f.Y,t);
                float size=f.Hero==2?199:f.Hero==3?224:211;
                float jump=elapsed<7?Mathf.Sin(Mathf.PI*Mathf.Clamp01(elapsed/7f))*(f.Verb==6?54:22):0;
                int pose=elapsed<7?(f.Verb>=5 && f.Verb!=6?2:1):0;
                if(act && s.Actor==i) pose=2;
                if(hit!=null && hit.From==i && age<7) pose=2;
                if(hit!=null && hit.To==i && hit.Delta<0 && age>=0 && age<11) { pose=3; jump+=recoil*40; }
                bool right=px>800;
                if(pose==2) px+=(right?-1:1)*18*recoil;
                spots[i]=new Vector2(px,py);
                sizes[i]=size;
                int shade=Colors[f.Hero];
                ui.Oval(px,py+4,size*.86f,39,0x442859,0,.32f);
                ui.Oval(px,py+3,size*.87f,42,Ink,8);
                ui.Oval(px,py+3,size*.86f,40,shade,5);
                if(i==me) ui.Oval(px,py+3,size*.96f,54,White,4);
                bool mirror=(f.Hero==3 && pose==0)?!right:right;
                ui.Actor(Roster.Art[f.Hero],pose,px,py,size,mirror,jump);
                float tag=py-size*.97f-jump;
                bool away=network && !room.Seats[i].Online;
                string name=(i==me?"나  ":"")+NameOf(i)+(away?"  자동":"");
                float tagW=Mathf.Clamp(48+name.Length*18,103,232);
                ui.Box(px-tagW/2,tag-45,tagW,36,Ink,8);
                ui.Words(name,px-tagW/2+6,tag-46,tagW-12,34,20,i==me?Sun:White);
                ui.Pointer(px,tag+12,35,24,Ink);
                ui.Pointer(px,tag+6,23,16,shade);
                if(!Replay && s.Favorite==i) ui.Words("인기 폭발",px-79,py+19,158,34,20,Sun,TextAnchor.MiddleCenter,2);
            }
            if(hit!=null && age<16) PaintImpact(hit,age);
            Bars(team,enemy);
            if(Replay) {
                ui.Badge(25,19,258,57,Chili);
                ui.Words("결정적 장면",25,19,256,56,24);
                ui.Badge(333,716,934,78,Ink);
                ui.Words((visible-start+1)+" / "+count+"     "+Roster.Describe(hit,s),353,719,892,69,32,Sun);
            } else {
                ui.Badge(24,18,296,56,Ink,14);
                ui.Words(Roster.Rounds[s.Stage]+"    /    "+Roster.Streets[s.Stage],36,18,267,55,24,Sun);
                if(s.Rule>0) {
                    ui.Box(35,85,243,43,Indigo,10);
                    ui.Words(Roster.Rules[s.Rule]+(s.Frenzy?" 발동":""),40,83,232,43,21,Aqua);
                }
                if(s.Spotlight && wind>6) Broadcast(s.Cause==6?"끝장 추첨":NameOf(s.Actor)+"의 한 수", "결과는 잠시 후!",true);
                else if(hit!=null && age<18 && (hit.Focus!=0 || hit.Order>0 || hit.Blunder))
                    Broadcast(hit.Order>0?Roster.Seals[hit.Cause]+"  ×"+(hit.Order+1):hit.Blunder?"완벽한 팀워크!":"특별 중계",Roster.Describe(hit,s),false);
                else if(hit!=null && age<18) {
                    ui.Box(1145,82,426,52,Ink,16,.91f);
                    ui.Words(Roster.Describe(hit,s),1153,84,408,48,22);
                }
                if(s.Spotlight && s.Actor>=0 && wind>6)
                    ui.Words("!",spots[s.Actor].x-110,spots[s.Actor].y-212,64,80,62,Sun,TextAnchor.MiddleCenter,3);
                if(hit!=null && hit.Blunder && hit.To<0 && age<19) {
                    ui.Badge(515,522,565,58,Milk);
                    ui.Words(NameOf(hit.From)+"   “"+Roster.Blunders[s.Players[hit.From].Hero]+"”",526,522,543,58,23,Ink);
                }
            }
            PauseButton();
        }

        void Bars(int team,int enemy)
        {
            var s=game;
            ui.Badge(457,24,686,67,Milk,22);
            ui.Box(476,39,646,37,Ink,13);
            ui.Box(478,41,(642f*enemy/s.MaxEnemy),33,Chili,11);
            ui.Box(482,43,637f*enemy/s.MaxEnemy,7,White,4,.38f);
            ui.Words(Roster.Beasts[s.Stage]+"     "+enemy+" / "+s.MaxEnemy,493,23,614,65,27,White,TextAnchor.MiddleCenter,2);
            ui.Box(0,810,1600,90,Ink,0,.96f);
            ui.Box(0,810,1600,4,White);
            ui.Box(548,835,513,40,Indigo,10);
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
                string action=p.Verb>=7?Roster.Tricks[p.Hero]:Roster.Calls[p.Verb];
                ui.Words("내 도장   "+(s.Stage+1)+"개     ·     "+(Clock-lastInput<.6f?action+" 시도":"Tab  자세히"),1088,819,492,35,18,Sun,TextAnchor.MiddleRight);
                ui.Words(mine,1081,852,499,39,21,White,TextAnchor.MiddleRight);
                if(Input.GetKey(KeyCode.Tab) && !menu) SealList();
            }
        }

        void SealList()
        {
            ui.Box(20,130,496,594,Ink,10,.96f);
            ui.Words("이번 판의 도장",51,145,437,49,30,Sun,TextAnchor.MiddleLeft);
            for(int seat=0; seat<game.Count;seat++) {
                var p=game.Players[seat];
                float y=203+127*seat;
                ui.Words(NameOf(seat),52,y,436,31,21,Aqua,TextAnchor.MiddleLeft);
                for(int t=0;t<6;t++) if(p.Has(t)) {
                    y+=28;
                    ui.Words(Roster.Seals[t]+"    "+Roster.Effects[t],52,y,438,31,19,White,TextAnchor.MiddleLeft);
                }
            }
        }
        void Broadcast(string label,string action,bool pendingResult)
        {
            ui.Art("Broadcast",0,1307,63,230,214);
            ui.Badge(1143,82,248,51,pendingResult?Sun:Chili);
            ui.Words(label,1157,84,220,45,21,pendingResult?Ink:White);
            ui.Box(1098,139,337,56,Ink,13);
            ui.Words(action,1110,141,310,50,21);
        }

        Vector2 Body(int seat) => seat<0 ? new Vector2(OpponentX,OpponentY-165) :
            spots[seat]+Vector2.up*(-sizes[seat]*.55f);

        void PaintImpact(Impact h,float age)
        {
            Vector2 from=Body(h.From),to=Body(h.To);
            if(h.Delta>0 && h.To<0) to+=new Vector2(0,-126);
            bool heal=h.Delta>0;
            float intensity=Mathf.Clamp01((15-age)/7f);
            if(h.From!=h.To && age<10) {
                Vector2 prev=from;
                for(int i=1;i<=16;i++) {
                    float t=i/16f;
                    Vector2 next=Vector2.Lerp(from,to,t);
                    next.y-=Mathf.Sin(t*Mathf.PI)*(heal?108:45);
                    if(age>=0 || t<(age+7)/7f) {
                        ui.Line(prev,next,(heal?13:9)*intensity,heal?0xe02071:0xff4f16,.9f);
                        ui.Line(prev,next,4*intensity,heal?Milk:Sun);
                        if(heal && i%3==0) ui.Art("Broadcast",1,next.x-28,next.y-28,58,58,false,intensity);
                        if(heal && i%5==0) Cross(next.x+28,next.y+25,intensity);
                    }
                    prev=next;
                }
            }
            if(age<0) return;
            if(age<7 && h.Delta<0) {
                float w=64+age*14;
                ui.Art("Broadcast",2,to.x-w*.5f,to.y-w*.5f,w,w,false,Mathf.Clamp01(1-age/8f));
            }
            if(heal) Cross(to.x-55,to.y-13,1);
            float y=Mathf.Max(106,to.y-65-age*3.6f);
            ui.Words((heal?"+":"")+h.Delta,to.x-80,y,160,80,57,heal?0xafff55:Sun,TextAnchor.MiddleCenter,4,intensity);
            if(h.Order>0) ui.Words(Roster.Seals[h.Cause],to.x-94,y+72,188,46,23,Aqua,TextAnchor.MiddleCenter,2,intensity);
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

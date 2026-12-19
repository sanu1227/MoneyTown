using UnityEngine;
using static Sillyeok.Board;
using M=Sillyeok.NightMix;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        static readonly string[] GearTalk={
            "겨눌 때까진 맞았는데.","의무실에 적도 와요?","한 번 더 하래요.","그럼 거꾸로!",
            "왜 제 이름이 있죠?","제 도시락 맞죠?","잠깐, 이게 나야?","약 봉지 뒤집지 마!",
            "거기 그대로 계세요!","아픈 데 한 장 더.","방금 그거 따라 해!","없던 일로 합시다.",
            "네 발밑 좀 봐.","한 입만 먹어 봐.","너도 당해 봐!","난 틀렸어. 너라도 가!"
        };
        // Keep the weapon result readable for the first half second. Do
        // not show which side was rolled while the three parts assemble.
        bool MixBanner(HitBeat beat)
        {
            if(!HasMix || beat.Recap) return false;
            var n=Trip; var h=beat.Hit;
            bool show=h!=null && M.Is(h.Source-1) && beat.Age<12;
            if(!show && (!n.Mixing(game) || Present-n.MixAt<10)) return false;
            int seat=show?h.From:n.MixBy;
            var k=n.Kits[seat];
            int code=M.Code(k),shoe=M.Shoe(code);
            bool contact=show && beat.Landed;
            int tone=contact?(h.Blunder?Coral:Aqua):DeptColor[shoe];
            string a=contact?NameOf(seat)+"   “"+GearTalk[(code-M.Start)/4]+"”":
                NameOf(seat)+"    ›    "+M.Targets[M.Head(code)]+"    /    "+M.Coats[M.Coat(code)];
            string b=contact?MixRollNote(code,k)+"   ›   "+StrikeTarget(h)+"  "+StrikeValue(h):M.Boots[shoe];
            ui.Badge(431,93,738,91,Ink,16);
            ui.Badge(442,102,195,72,tone,10);
            ui.Words(M.Label(code),452,101,174,42,24,Ink);
            ui.Words(M.Soles[shoe],453,139,171,32,18,Ink);
            ui.Words(a,647,95,486,44,22,White);
            ui.Words(b,647,138,486,39,21,tone);
            return true;
        }

        void LaunchGear(HitBeat beat,float tick)
        {
            if(feedback==0 || ShowingHistory || !HasMix || !Trip.Mixing(game)) return;
            float time=tick-Trip.MixAt-6;
            if(time<=0) return;
            int owner=Trip.MixBy;
            var k=Trip.Kits[owner];
            var f=Body(owner);
            float side=f.Chest.x>800?-1:1;
            var palm=f.Chest+new Vector2(side*f.Size*.42f,3);
            var center=palm+new Vector2(side*44,Mathf.Max(-77,244-palm.y));
            float pop=Hop((time-11)/7),opacity=Smooth(time/3);
            int shoe=M.Shoe(M.Code(k)),hue=DeptColor[shoe];
            if(time>11 && feedback>1) {
                float d=48+76*Smooth((time-11)/6);
                ui.Oval(center.x,center.y,d,d,hue,pop*6+.35f,pop);
                for(int i=0;i<7;i++) {
                    float theta=i*Mathf.PI*2/7;
                    var ray=new Vector2(Mathf.Cos(theta),Mathf.Sin(theta));
                    ui.Line(center+ray*d*.51f,center+ray*(d*.54f+13*pop),3,Milk,pop);
                }
            }
            for(int i=0;i<3;i++) {
                float t=Mathf.Clamp01((time-i*2)/11);
                if(t<=0) continue;
                float flash=feedback==1?0:Hop(t);
                var point=Vector2.Lerp(palm,center,t)+new Vector2((i-1)*100,-68)*flash;
                float size=44+(i==2?28*Smooth(t)+pop*10:3);
                float weight=i==2?opacity:opacity*(1-Smooth((time-12)/3));
                if(weight<=0) continue;
                int art=k.Items[7+i];
                ui.Oval(point.x,point.y,size+11,size+11,Ink,0,weight);
                ui.Oval(point.x,point.y,size+4,size+4,DeptColor[NightWork.Department(art/14)],0,weight);
                ui.Item(art,point.x,point.y,size,weight,side*(flash*39-13));
            }
        }
        void FlyingBoot(HitBeat beat,Vector2 to)
        {
            int seat=beat.Hit.From;
            var f=Body(seat);
            float t=beat.FlightProgress,side=f.Chest.x>800?-1:1;
            var a=f.Chest+new Vector2(side*(f.Size*.42f+44),Mathf.Max(-74,244-f.Chest.y));
            var b=to+new Vector2(-side*28,-34);
            var p=Vector2.Lerp(a,b,t)+new Vector2(0,-86*Hop(t));
            float fade=1-Smooth(beat.Age/1.2f);
            var k=Trip.Kits[seat];
            int hue=DeptColor[M.Shoe(M.Code(k))];
            if(feedback>1) {
                var tail=Vector2.Lerp(a,p,.34f);
                ui.Stroke(tail,(tail+p)*.5f+Vector2.down*43,p,21,Ink,fade*.66f);
                ui.Stroke(tail,(tail+p)*.5f+Vector2.down*43,p,14,hue,fade*.88f);
            }
            ui.Oval(p.x,p.y,83,83,Ink,0,fade);
            ui.Oval(p.x,p.y,76,76,hue,0,fade);
            ui.Item(k.Items[9],p.x,p.y,72,fade,side*(100*t-13));
        }
    }
}

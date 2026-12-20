using UnityEngine;
using static Sillyeok.Board;
using P=Sillyeok.NightParade;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        int ParadePoints => Trip.Progress(clearedUnits,shownScore);
        string ParadeLabel(int id,int score,int points)
        {
            if(points>=Trip.StreetNeed) return "통과!";
            switch(id) {
                case P.Baton:
                    int who=P.Holder(score);
                    return who<0?"번갈아 쳐!":Shorten(NameOf(who),5)+" 보유";
                case P.Flower: return "회복 +3";
                case P.Cars: return "남은 차";
                case P.Wave: return "최고 연쇄";
                case P.Drums: return score==0?"두 번 같게!":"한 번 더!";
                default: return "오발하면 통과!";
            }
        }

        void ParadeProgress()
        {
            var n=Trip;
            int id=n.Parade,tint=ParadeColors[id],points=ParadePoints;
            var beat=new HitBeat(game,Present);
            float jump=ParadePulse(beat);
            ui.Badge(557,17,486,67,Ink);
            ui.Badge(575,25,210,48,tint,9);
            ui.ParadeIcon(id,599,48-4*jump,65+7*jump,jump,-6+jump*8);
            ui.Words(n.Mission,630,23,145,47,23,Ink);
            string label=ParadeLabel(id,shownScore,points);
            bool full=id==P.Wrong || id==P.Drums && shownScore==0;
            if(!full) {
                string counter=id==P.Cars?(n.StreetNeed-points)+"대":
                    id==P.Drums?(points<2?shownScore.ToString():"성공"):
                    points+" / "+n.StreetNeed;
                ui.Words(counter,916,23,100,49,29,tint);
            }
            ui.Words(label,786,24,full?228:132,47,full?24:20,White);
        }

        string ParadeResult(NightFinish row)
        {
            var h=row.Hit;
            switch(row.Goal(Trip)) {
                case StreetGoal.Relay: return LastMover(row)+"의 타격으로 세 번째 주자 도착!";
                case StreetGoal.Flowers:
                    return h.Delta>0?(h.To<0?"적을 회복시켜서 꽃이 다 폈어!":"회복 한 번에 꽃 세 송이!"):"여섯 번째 꽃이 피었어!";
                case StreetGoal.Cars: return "범퍼카 네 대 모두 운행 종료!";
                case StreetGoal.Wave: return "한 번에 "+(h.Order+1)+"타까지 이어졌어!";
                case StreetGoal.Drums: return "두 번 연속 "+h.Value+"! 짝이 맞았어.";
                case StreetGoal.Misfire:
                    return h.To<0?"적을 살려서 우리가 이겼어.":h.To==row.From?"자기가 때리고 자기가 통과!":"우리 팀을 맞혀서 통과!";
                default: return "";
            }
        }

        float ParadePulse(HitBeat beat)
        {
            if(feedback==0 || !beat.Landed || beat.Age>=9) return 0;
            if(Trip.SignBefore==shownScore && (Trip.Parade!=P.Cars || beat.Hit.To>=0 || beat.Hit.Delta>=0)) return 0;
            return Hop(Mathf.Clamp01(beat.Age/9))*feedback*.5f;
        }

        // A trolley rolls overhead in both stage directions. The strip below
        // the announcer stays free of player feet, nameplates and the card tray.
        void FlowerTrolley(int count,float time,float jump,HitBeat beat)
        {
            float sign=StreetMap.Reversed(Trip)?-1:1;
            float progress=count;
            if(feedback>0 && beat.Hit!=null && beat.Landed && beat.Age<9) {
                float t=Smooth(beat.Age/9);
                progress=Mathf.Lerp(Trip.SignBefore,count,t);
            }
            float x=800+sign*(progress-3)*100;
            float lower=Replay?(feedback==0?1:Smooth((beat.Age-1)/4f)):0;
            float y=276+27*lower;
            ReserveSign(x,y-35,320,100);
            ui.Line(new Vector2(239,206),new Vector2(1361,206),11,Ink,.88f);
            ui.Line(new Vector2(239,205),new Vector2(1361,205),4,Sun,.91f);
            for(int i=-1;i<=1;i+=2) {
                float cx=x+i*130;
                ui.Box(cx-6,207,12,y-210,Ink,0);
                ui.Box(cx-2,207,4,y-210,Milk,0);
                ui.Oval(cx,206,24,24,Ink);
                ui.Oval(cx,206,15,15,Sun);
                ui.Oval(cx,206,8,8,Berry);
            }
            ui.Box(x-158,y-20,316,32,Ink,6);
            ui.Box(x-152,y-14,304,19,0xff6099,4);
            for(int i=0;i<6;i++) {
                float cx=x+sign*(-117.5f+i*47);
                float lift=2*Mathf.Sin(i+time*.21f)+8*jump;
                if(i<count) ui.ParadeIcon(P.Flower,cx,y-31-lift,57,jump,i%2==0?-7:7);
                else {
                    ui.Oval(cx,y-18,29,29,Ink);
                    ui.Oval(cx,y-18,17,17,Milk);
                }
            }
        }

        void ParadeFloor(HitBeat beat)
        {
            int id=Trip.Parade,count=ParadePoints;
            float jump=ParadePulse(beat);
            float time=feedback==0?0:Present;
            float bottom=703-146*Tray();
            switch(id) {
                case P.Baton:
                    // A finish line and three hand-off zones painted on the road.
                    float dir=StreetMap.Reversed(Trip)?-1:1;
                    for(int i=0;i<3;i++) {
                        var a=new Vector2(800+dir*(-336+227*i),bottom-29);
                        var b=a+new Vector2(dir*207,-19);
                        ui.Line(a,b,33,Ink,.55f);
                        ui.Line(a,b,25,i<count?Aqua:Milk,i<count?.89f:.48f);
                        for(int j=0;j<3;j++) {
                            var c=Vector2.Lerp(a,b,.41f+j*.115f);
                            ui.Line(c,c+new Vector2(-10*dir,-7),5,Ink,.8f);
                            ui.Line(c,c+new Vector2(-8*dir,9),5,Ink,.8f);
                        }
                    }
                    ui.ParadeIcon(0,800+dir*355,bottom-113,78,jump,-7);
                    int seat=P.Holder(shownScore);
                    if(seat>=0 && seat<game.Count) {
                        var feet=cast[seat].Ground;
                        ui.Oval(feet.x,feet.y,154+32*jump,46+9*jump,Aqua,6,.94f);
                    }
                    break;
                case P.Flower:
                    FlowerTrolley(count,time,jump,beat);
                    break;
                case P.Cars:
                    // Follow the four reserved places, even after a car leaves.
                    for(int i=0;i<4;i++) {
                        StreetMap.Position(Trip,i,out int x0,out int y0);
                        StreetMap.Position(Trip,(i+1)%4,out int x1,out int y1);
                        float tray=Tray();
                        var first=new Vector2(x0,TurnFight?LaneDepth(y0,tray):y0);
                        var last=new Vector2(x1,TurnFight?LaneDepth(y1,tray):y1);
                        var u=(last-first).normalized;
                        var v=new Vector2(-u.y,u.x);
                        ui.Line(first,last,31,Ink,.48f);
                        ui.Line(first,last,23,0xf57053,.74f);
                        for(int j=0;j<3;j++) {
                            var center=Vector2.Lerp(first,last,.40f+.10f*j);
                            ui.Line(center-u*10+v*6,center,5,White,.83f);
                            ui.Line(center-u*10-v*6,center,5,White,.83f);
                        }
                    }
                    break;
                case P.Wave:
                    float height=bottom-28-count*9;
                    ui.Surf(height,time,jump);
                    for(int i=0;i<8;i++) {
                        float phase=i*2.9f+time*.17f;
                        float px=225+161*i+Mathf.Sin(phase)*15;
                        float py=height-35-18*Mathf.Sin(phase);
                        ui.Oval(px,py,11+4*jump,10+4*jump,Milk,3,.93f);
                        if(i%2==0) ui.Oval(px+12,py-10,6,6,White,opacity:.85f);
                    }
                    break;
                case P.Drums:
                    for(int side=-1;side<=1;side+=2) {
                        float cx=800+side*305;
                        float cy=bottom-67;
                        ui.Oval(cx,cy+36,110,26,Ink,opacity:.41f);
                        ui.ParadeIcon(id,cx,cy-13*jump,119+12*jump,jump,side*(7+jump*7));
                        if(count==1) {
                            float sy=cy+10-13*jump;
                            ReserveSign(cx,sy,68,54);
                            ui.Oval(cx,sy,60,46,Ink);
                            ui.Words(shownScore.ToString(),cx-35,sy-24,70,48,33,Sun);
                        }
                    }
                    break;
                case P.Wrong:
                    for(int i=0;i<game.Count;i++) {
                        var p=cast[i].Ground;
                        for(int ring=0;ring<3;ring++)
                            ui.Oval(p.x,p.y+2,174-ring*40,55-ring*11,ring==1?Milk:Chili,6,.66f);
                    }
                    break;
            }
        }

        void ParadeCar(float x,float y,float w,float alpha,HitBeat beat)
        {
            float height=w*.27f;
            float width=w*1.12f;
            float jump=ParadePulse(beat);
            float dy=y-8*jump;
            ui.Oval(x,dy-height*.24f,width,height*1.35f,Ink,opacity:alpha);
            ui.Oval(x,dy-height*.33f,width*.92f,height*.98f,Chili,opacity:alpha);
            ui.Oval(x,dy-height*.34f,width*.80f,height*.81f,0xfd8932,opacity:alpha);
            ui.Oval(x,dy-height*.05f,width*.91f,height*.36f,Ink,opacity:alpha);
            for(int side=-1;side<=1;side+=2)
                ui.Oval(x+side*w*.35f,dy-height*.4f,w*.11f,w*.077f,Milk,opacity:alpha);
            ui.Star(new Vector2(x,dy-height*.28f),w*.255f,8,alpha);
        }

        void ParadeHit(HitBeat beat)
        {
            if(!beat.Landed || !beat.Caption || feedback==0) return;
            var n=Trip;
            var h=beat.Hit;
            var c=n.Pack.Trail[beat.Index];
            float t=Mathf.Clamp01(beat.Age/9),jump=Hop(t);
            if(t>=1) return;
            if(n.Parade==P.Cars) {
                if(c.To<0 || c.Spill==0 || (c.Spill&(c.Spill-1))!=0) return;
                int dest=0;
                while(dest<n.Units && (c.Spill&(1<<dest))==0) dest++;
                if(dest>=n.Units) return;
                var a=cast[BossSlot+c.To].Ground;
                var b=cast[BossSlot+dest].Ground;
                var spot=Vector2.Lerp(a,b,Smooth(t));
                ui.Star(spot-Vector2.up*(44+38*jump),63,jump*90,1-t);
                return;
            }
            if(n.SignBefore==shownScore) return;
            if(n.Parade==P.Baton) {
                int current=P.Holder(shownScore);
                if(current<0 || current>=game.Count) return;
                int prior=P.Holder(n.SignBefore);
                var a=prior>=0?cast[prior].Ground:new Vector2(800,562);
                var b=cast[current].Ground;
                var point=Vector2.Lerp(a,b,Smooth(t));
                ui.ParadeIcon(n.Parade,point.x,point.y-35-jump*137,64+19*jump,jump,t*173,1-t*t);
            } else if(n.Parade==P.Flower || n.Parade==P.Wrong) {
                int dest=h.To<0?BossSlot+c.To:h.To;
                var p=cast[dest].Ground;
                float side=p.x<800?1:-1;
                ui.ParadeIcon(n.Parade,p.x+side*(94+38*jump),p.y-72-69*t,63+19*jump,jump,side*(16-24*t),1-t*t);
            }
        }
    }
}

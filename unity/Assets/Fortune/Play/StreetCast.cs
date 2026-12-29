using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        bool Street => OnNight && !Trip.Boss;
        int contactUnit,visibleUnits,clearedUnits;
        readonly int[] streetHP=new int[6];
        readonly float[] unitOpacity=new float[6];
        // Keys, a badge, its burst, splash numbers and the next windup
        // can coexist. Reuse the buffer, growing only at a new high water mark.
        readonly System.Collections.Generic.List<Rect> roadSigns=new System.Collections.Generic.List<Rect>(12);
        int roadSignCount => roadSigns.Count;
        int keyCount;

        void ReserveSign(float x,float y,float w,float h,bool key=false)
        {
            var box=new Rect(x-w/2,y-h/2,w,h);
            if(key) roadSigns.Insert(keyCount++,box);
            else roadSigns.Add(box);
        }

        static readonly string[] Roads={
            "TrailPrizes","TrailCoins","TrailStitches","TrailPonies","TrailSpring",
            "TrailSurf","TrailReef","TrailCannons","TrailGlacier","TrailTurbo",
            "TrailNacho","TrailLost","TrailQueue","TrailBelts","TrailLunch",
            "TrailPrism","TrailBoo","TrailFilm","TrailCogs","TrailAtom",
            "TrailSamba","TrailSparks","TrailAntenna","TrailEncore","TrailFloat",
            "TrailStation","TrailPort","TrailRail","TrailAltitude","TrailHangar"
        };

        // The same wide illustration follows the party from the entrance to
        // the far end. Pan between fights, never move the action under input.
        void DrawRoad(bool entering=false)
        {
            var n=Trip;
            float step=n.Round*.5f;
            if(CameraMoves) {
                if(entering && n.Round!=0) step-=.28f*(1-Smooth(game.Age/16f));
                if(Replay && game.Enemy==0 && n.Round!=2) step+=.22f*Smooth((game.Age-12)/16f);
            }
            ui.Panorama(Roads[n.Zone],step);
        }

        // The room resolves the entire contact in one tick. Delay all victims
        // (including splash), replacements and the objective until visual impact.
        const float StreetHandoff=6;
        const float FeedStart=4,FeedRun=5,FeedTouch=FeedStart+FeedRun,FeedSettle=4;

        // After the jump both feet and the belt sink and return together.
        static float BeltBrake(float birth) => Hop((birth-FeedTouch)/FeedSettle);

        void PlacePack(HitBeat beat,float tick)
        {
            var n=Trip;
            var p=n.Pack;
            bool intro=game.Phase==Phase.Draw;
            var contact=beat.Hit==null?new StreetContact {By=-1,To=-1}:p.Trail[beat.Index];
            contactUnit=contact.To>=0?contact.To:contact.By>=0?contact.By:Mathf.Max(0,p.Acting);
            int sourceX=0;
            if(contact.Spill!=0 && beat.Landed)
                StreetMap.Position(n,contact.To,out sourceX,out _);
            visibleUnits=clearedUnits=0;
            shownScore=beat.Hit!=null && !beat.Landed?n.SignBefore:n.SignScore;
            roadSigns.Clear(); keyCount=0;
#if FESTIVAL_PROBE
            keysDrawn=0;
#endif
            for(int i=0;i<p.Count;i++) {
                int flag=1<<i;
                float birth=p.Joined[i]>0?tick-p.Joined[i]-HitBeat.Flight:100;
                float age=p.Down[i]<0?-100:FallAge(beat,p.Down[i],tick);
                bool splash=(contact.Spill&flag)!=0;
                int hp=p.Life[i];
                if(!beat.Landed && beat.Hit!=null) {
                    if(splash) hp++;
                    else if(contact.To==i) hp-=contact.MainChange(beat.Hit.Delta);
                }
                if(age>=0) clearedUnits|=flag;
                streetHP[i]=hp;
                // An animated entrant approaches from the edge. A still
                // replacement goes straight to the same footprint, so it must
                // wait for the previous hit and splash numbers to clear.
                bool swap=n.Refill && p.Joined[i]>0;
                float delay=swap?(feedback>0?FeedStart:StreetHandoff):0;
                if(p.Joined[i]<0 || birth<delay || age>=14) continue;
                visibleUnits|=flag;
                StreetMap.Position(n,i,out int px,out int py);
                float drift=feedback==0?0:1;
                bool involved=beat.Hit!=null && (i==contact.By || i==contact.To || splash);
                float phase=StreetFloor.Phase(involved?beat.PoseTick(tick):tick,i);
                float wave=Mathf.Sin(phase*.79f);
                float side=px<800?-1:1;
                // Direct detour practice starts on a paused hand, with no approach ticks.
                float approach=intro?n.CanReroll?0:1-Smooth((game.Age-i*1.5f)/12f):
                    1-Smooth((birth-delay)/(swap?FeedRun:9));
                // A booth can finish with a living target. Let its last number
                // land before this one character steps out, otherwise an
                // early retreat drags the amount right off the screen.
                bool finalHit=beat.Hit!=null && beat.Hit.To<0 && contactUnit==i;
                float leave=Replay && game.Enemy==0 && hp>0?
                    (finalHit?Smooth((beat.Age-7)/7f):Smooth((beat.Age-5)/9f)):0;
                if(feedback==0) { approach=0; leave=leave>=1?1:0; }
                float size=Mathf.Lerp(102,141,Mathf.InverseLerp(399,710,py));
                // The burst starts at the direct target. A toy just inside
                // either rail recoils away from that hit, along the fan.
                float impact=splash && beat.Landed?1-Smooth(beat.Motion/6f):0;
                float recoil=impact*Mathf.Clamp((px-sourceX)/128f,-1,1)*feedback*.5f;
                bool mounted=StreetFloor.Supports(n.Goal);
                float sway=mounted || n.Goal==StreetGoal.Cars || n.Goal==StreetGoal.Claw ||
                    n.Goal==StreetGoal.Bowling || n.Goal==StreetGoal.Tug?StreetFloor.TravelWidth:33;
                float exit=finalHit?Mathf.Clamp((side<0?px:1600-px)-126,0,123):574;
                bool belt=swap && n.Goal==StreetGoal.Rush && feedback>0 && !intro && birth<FeedTouch+FeedSettle+4 &&
                    !involved && age<0 && leave==0;
                float press=belt?feedback*.5f*BeltBrake(birth):0;
                // Hold the planted pose throughout compression and recoil.
                float idle=belt?Smooth((birth-FeedTouch-FeedSettle)/4):drift;
                float x=px+side*(approach*246+leave*exit)+wave*sway*idle+recoil*43;
                float y=py+Mathf.Cos(phase*.56f)*(mounted?4:10)*idle+6*press;
                float leap=belt?Hop((birth-FeedStart)/FeedRun)*(feedback==2?48:24):
                    Hop(approach)*48+Hop(leave)*62;
                float tilt=side*(approach*(belt && feedback==1?9:19)-leave*30)+wave*3*idle+recoil*17;
                float fade=beat.Finisher?Smooth((age-7)/6):Smooth((age-3)/5);
                if(beat.Prize==i) {
                    float pull=feedback==0?0:Smooth(beat.Motion/9f);
                    // Lift even a defeated splash victim. Keep it under the
                    // rail, separate from the other toys sliding off stage.
                    leave=0;
                    x=px+drift*wave*(8+13*pull);
                    leap=Mathf.Max(0,y-size-322)*pull;
                    tilt=drift*wave*9*pull;
                    fade=Smooth((beat.Age-11)/3);
                }
                if(n.Refill && feedback==0 && age>=StreetHandoff && p.Down[i]==p.LastEntry) {
                    visibleUnits&=~flag;
                    fade=1;
                }
                unitOpacity[i]=(1-fade)*(1-leave)*(1-approach*(swap?1:.62f));
                cast[BossSlot+i]=new Figure {
                    Ground=new Vector2(x,y),Size=size,Left=leave>0 || n.Goal==StreetGoal.Cars || n.Goal==StreetGoal.Burst || n.Goal==StreetGoal.Claw || n.Goal==StreetGoal.Bowling?side<0:side>0,
                    Lift=leap+idle*(4+4*Mathf.Sin(phase*1.75f)), Tilt=tilt, ResponseLean=-side*9*press,
                    Tint=impact>0 && beat.ContactAge<1.5f && feedback>0?0xffa898:White
                };
            }
        }

        // The strike lands where the opponent stood. Let the defeated toy
        // tumble away only after that spot and the attack path have been set.
        void TumbleToys(HitBeat beat,float tick)
        {
            if(beat.Finisher || clearedUnits==0) return;
            var p=Trip.Pack;
            for(int i=0;i<p.Count;i++) {
                if((clearedUnits&visibleUnits&(1<<i))==0) continue;
                ref var f=ref cast[BossSlot+i];
                float age=FallAge(beat,p.Down[i],tick);
                f.Size*=1-.65f*Smooth((age-3)/6);
                if(feedback==0) continue;
                StreetMap.Position(Trip,i,out int x,out _);
                float side=x<800?-1:1,t=TumbleTime(beat,p.Down[i],age);
                var kind=RivalImpact.Agent(Trip.UnitArt(i));
                float power=feedback==2?1:.39f;
                float turn=kind==MaterialHit.Ticket?163:kind==MaterialHit.Steel?57:104;
                f.Lift+=Hop(t)*ToyLift(kind)*power;
                f.Tilt+=t*side*turn*power;
                f.Ground.x-=t*t*side*66*power;
            }
        }

        // Players can be standing on an empty landing pad when the second pair
        // arrives. Keep the roll, the shared positions and the incoming toys fixed.
        // Slide only the drawing until the player's next step takes over.
        Vector2 WaveSidestep(int seat,float tick,float travel,bool returning)
        {
            var n=Trip;
            var p=n.Pack;
            if(p.Count<4 || p.Joined[2]<=0) return default;
            int joined=p.Joined[2];
            float age=tick-joined-HitBeat.Flight;
            if(age<0) return default;
            var f=game.Players[seat];
            bool leaving=returning || f.MoveAt>joined;
            float weight=(leaving?1-travel:1)*(feedback==0?1:Smooth(age/5));
            if(weight<=0) return default;
            int x=leaving?f.StartX:f.X,y=leaving?f.StartY:f.Y;
            for(int id=2;id<4;id++) {
                if(p.Down[id]>=0 && f.MoveAt>p.Down[id]) continue;
                StreetMap.Position(n,id,out int px,out int py);
                int dx=x-px,dy=y-py;
                // Same safe footprint as a normal step on a populated street.
                if(dx*dx+2*dy*dy>=132*132) continue;
                int inward=px<800?1:-1;
                var best=Vector2.zero;
                float cost=float.PositiveInfinity;
                // The toys fly in from outside. Prefer the centre aisle,
                // unless a teammate is in the way or the detour is long.
                for(int lane=0;lane<4;lane++) {
                    int a=lane<2?px+(lane==0?inward:-inward)*132:x;
                    int b=lane<2?y:py+(lane==2?-116:116);
                    if(!StreetMap.Contains(n.Zone,a,b)) continue;
                    float score=Mathf.Abs(a-x)+Mathf.Abs(b-y)+(lane==0?0:lane==1?74:68);
                    for(int j=0;j<game.Count;j++) {
                        if(j==seat) continue;
                        var mate=game.Players[j];
                        bool old=returning || mate.MoveAt>joined;
                        int rx=a-(old?mate.StartX:mate.X),ry=b-(old?mate.StartY:mate.Y);
                        score+=Mathf.Max(0,132*132-rx*rx-ry*ry)*.04f;
                    }
                    if(score>=cost) continue;
                    cost=score;
                    best=new Vector2(a-x,b-y);
                }
                return best*weight;
            }
            return default;
        }

        void RoadFooting(ref Figure f,int seat)
        {
            var n=Trip;
            if(game.Phase==Phase.Draw) {
                float t=feedback==0 || n.CanReroll?1:Smooth((game.Age-seat*1.7f)/15f);
                f.Left=StreetMap.Reversed(n);
                f.Ground.x+=(f.Left?240:-240)*(1-t);
                if(t<1) {
                    f.Pose=1; f.Lift+=8*Mathf.Abs(Mathf.Sin(game.Age*.61f)); f.Tilt=-4;
                }
                return;
            }
            if(Replay && game.Enemy==0 && game.Age>13 && feedback>0) {
                f.Ground.x+=128*Smooth((game.Age-13)/15f);
                f.Pose=1; f.Lift+=Mathf.Abs(Mathf.Sin(game.Age*.65f))*9;
                f.Left=false;
                return;
            }
            if(f.Step==0 || f.StepAge>=7 || f.Step>4 || feedback==0) return;
            float hop=Hop(f.StepAge/7);
            switch(StreetMap.Floor(n.Zone)) {
                case StreetMap.Surface.Spring: f.Lift+=hop*35; break;
                case StreetMap.Surface.Ice: f.Tilt=(f.Left?1:-1)*hop*12; f.Lift*=.25f; break;
                case StreetMap.Surface.Wind: f.Tilt=-hop*13; break;
                case StreetMap.Surface.Belt: f.Lift*=.45f; break;
                case StreetMap.Surface.Drift: f.Lift+=hop*9; break;
            }
        }

        bool StreetWindup
        {
            get {
                if(!Street || game.Actor>=0) return true;
                int i=Trip.Pack.Acting;
                return i>=0 && (visibleUnits&(1<<i))!=0 && unitOpacity[i]>.6f && streetHP[i]>0;
            }
        }

        // Ground cues follow the player's real stride. No guessing a direction
        // while the relay is still choosing a destination.
        void StreetTracks()
        {
            if(feedback==0 || Replay) return;
            var floor=StreetMap.Floor(Trip.Zone);
            for(int i=0;i<game.Count;i++) {
                var p=game.Players[i];
                var f=cast[i];
                if(f.Step<1 || f.Step>4 || f.StepAge>=9) continue;
                Vector2 origin=new Vector2(p.StartX,p.StartY);
                var stride=f.Ground-origin;
                if(stride.sqrMagnitude<64) continue;
                Vector2 dir=stride.normalized,feet=f.Ground;
                float t=Mathf.Clamp01(f.StepAge/9),a=1-Smooth(t);
                switch(floor) {
                    case StreetMap.Surface.Drift:
                        ui.Oval(origin.x,origin.y,65+103*t,19+33*t,White,4,a);
                        ui.Oval(origin.x,origin.y,39+88*t,13+28*t,Aqua,3,a);
                        for(int j=0;j<5;j++) {
                            float x=(j-2)*(14+17*t),y=(j%2==0?32:57)*Hop(t);
                            ui.Oval(origin.x+x,origin.y-y,7,14,j%2==0?White:Aqua,0,a);
                        }
                        break;
                    case StreetMap.Surface.Spring:
                        float w=66+59*t;
                        for(int j=0;j<3;j++) {
                            float y=origin.y-(j+1)*(3+13*Hop(t));
                            ui.Oval(origin.x,y,w,17+6*t,j==1?White:Sun,4,a);
                        }
                        break;
                    case StreetMap.Surface.Belt:
                        var normal=Behind(dir);
                        for(int j=0;j<3;j++) {
                            var tip=origin+dir*(t*stride.magnitude*.56f-j*27);
                            ui.Line(tip-dir*14+normal*11,tip,6,Sun,a);
                            ui.Line(tip-dir*14-normal*11,tip,6,Sun,a);
                        }
                        break;
                    case StreetMap.Surface.Ice:
                        for(int j=-1;j<=1;j++) {
                            var offset=Behind(dir)*(j*8);
                            ui.Line(origin+offset,feet+offset,4,j==0?White:Aqua,a);
                        }
                        ui.Star(origin,24,80*t,a);
                        break;
                    case StreetMap.Surface.Wind:
                        for(int j=0;j<3;j++) {
                            var start=feet-dir*(63+j*17)-new Vector2(0,24+20*j);
                            ui.Stroke(start-dir*66,start+Vector2.up*21,start+dir*49,4,White,a);
                        }
                        break;
                    default:
                        for(int j=-1;j<=1;j++)
                            ui.Oval(origin.x-dir.x*33*t+j*21,origin.y-28*Hop(t)+j*9,24+11*t,17,Milk,0,a*.6f);
                        break;
                }
            }
        }

        // A tiny red strip is local to each body. A key is an objective, a
        // round red alert identifies the next attacker.
        void DrawStreetUnit(int i,HitBeat beat)
        {
            var n=Trip;
            var f=cast[BossSlot+i];
            float fade=unitOpacity[i];
            if(fade<=0) return;
            float x=f.Ground.x,y=f.Ground.y,w=f.Size;
            int hp=streetHP[i];
            ui.Oval(x,y+1,w*.91f,w*.17f,Ink,0,fade*.33f);
            if(hp>0 && n.Goal==StreetGoal.Burst)
                ui.Oval(x,y,w*.92f,w*.19f,0xff6b28,4,fade);
            ui.Rival(n.UnitArt(i),x,y-f.Lift,w*1.18f,w*(f.Pose==3?.91f:f.Pose==1?1.06f:1),!f.Left,fade,f.Tilt,f.Tint,1.9f,f.ResponseLean);
            if(n.Goal==StreetGoal.Cars && hp>0) ParadeCar(x,y,w,fade,beat);
            if(hp<=0 || beat.Prize==i) return;
            BandPatch(i,x,y-f.Lift,w,fade);
            if(n.Booth!=0) BoothMarker(i,x,y-f.Lift,w,fade,beat);
            if(n.Detour!=0) DetourMarker(i,x,y-f.Lift,w,fade);
            if((n.Marks&(1<<i))!=0) {
                var key=new Vector2(x,y-f.Lift-w-25);
                if(TicketPanel) {
                    var head=new Vector2(x,key.y+25);
                    key=PlaceSmallSign(key,head,60,38,true);
                    if(Mathf.Abs(key.x-x)>30) {
                        var edge=new Vector2(x+Mathf.Sign(key.x-x)*w*.35f,Mathf.Max(head.y+11,TicketBottom));
                        ui.Line(key,edge,6,Ink,fade);
                        ui.Line(key,edge,3,Sun,fade);
                    }
                } else ReserveSign(key.x,key.y,60,38,true);
                StreetKey(key.x,key.y,1,fade);
            }
        }

        // Keep the number on its own dark tab, even when a charge, foreground
        // rail or spotlight crosses a second unit. A/B match the hit log.
        void StreetLife(HitBeat beat)
        {
            PlaceGauges(beat);
            var n=Trip;
            for(int i=0;i<n.Units;i++) {
                if(unitBars[i].width<=0) continue;
                float fade=unitOpacity[i];
                int hp=streetHP[i],max=n.UnitHP(i);
                string letter=UnitLetter(i);
                var box=UnitGauge(i);
                float x=box.xMax-130,barY=box.y+7;
                const float span=86,thickness=18;
                ui.Box(box.x,box.y,box.width,box.height,Ink,6,fade);
                if(letter!="") ui.Words(letter,box.x+1,box.y-2,24,36,22,Sun,opacity:fade);
                ui.Box(x,barY,span,thickness,0x59273f,2,fade);
                if(beat.Landed && beat.BarTrail>0 && beat.Damaging) {
                    var c=n.Pack.Trail[beat.Index];
                    int loss=c.To==i?-c.MainChange(beat.Hit.Delta):(c.Spill&(1<<i))!=0?1:0;
                    if(loss>0) ui.Box(x,barY,span*Mathf.Min(1,(hp+loss*beat.BarTrail)/max),thickness,0xffce6a,2,fade);
                }
                float filled=span*hp/max;
                ui.Box(x,barY,filled,thickness,Chili,2,fade);
                ui.Box(x+1,barY,filled-1,3,0xff9895,1,fade*.84f);
                // At small window sizes avoid turning longer gauges into stripes.
                int step=max<=10?1:5;
                for(int j=step;j<max;j+=step)
                    ui.Box(x-1+span*j/max,barY,1.6f,thickness,Ink,1,fade*(j%5==0?.9f:.5f));
                ui.Words(hp.ToString(),box.xMax-44,box.y-3,43,37,27,hp*4<=max?Sun:White,opacity:fade);
            }
        }

        void StreetKey(float x,float y,float scale,float opacity=1)
        {
#if FESTIVAL_PROBE
            keysDrawn++;
#endif
            // Hand-built silhouette, readable without relying on a font glyph.
            for(int i=0;i<2;i++) {
                float pad=(1-i)*6*scale;
                int hue=i==0?Ink:Sun;
                ui.Oval(x-11*scale,y,24*scale+pad,24*scale+pad,hue,0,opacity);
                ui.Box(x-5*scale,y-5*scale-pad*.5f,28*scale+pad*.5f,10*scale+pad,hue,0,opacity);
                for(int j=0;j<2;j++) ui.Box(x+(6+10*j)*scale-pad*.5f,y,6*scale+pad,12*scale+pad*.5f,hue,0,opacity);
            }
            ui.Oval(x-11*scale,y,10*scale,10*scale,Ink,0,opacity);
        }

        void StreetEffects(HitBeat beat)
        {
            BandBurst();
            if(beat.Hit!=null) PopBalloons(beat);
            if(Trip.Parade!=0) ParadeHit(beat);
            if(Trip.Booth!=0) BoothHit(beat);
            var p=Trip.Pack;
            if(!Replay && (!TurnFight || visibleTurn.Preparing) && game.Actor<0 && StreetWindup) {
                var f=cast[BossSlot+p.Acting];
                float dx=(Trip.Marks&(1<<p.Acting))==0?0:f.Ground.x<102?-59:59;
                float x=f.Ground.x+dx,y=f.Ground.y-f.Size-f.Lift-30;
                var pos=PlaceSmallSign(new Vector2(x,y),new Vector2(f.Ground.x,y+30),48,48);
                x=pos.x; y=pos.y;
                ui.Oval(x,y,44,44,Ink);
                ui.Oval(x,y,36,36,Chili);
                ui.Words("!",x-22,y-23,44,43,30,White);
            }
            if(beat.Hit!=null && beat.Landed && beat.ContactAge<10) {
                var c=p.Trail[beat.Index];
                float t=Mathf.Clamp01(beat.Motion/8f);
                for(int i=0;i<p.Count;i++) if((c.Spill&(1<<i))!=0) {
                    var target=cast[BossSlot+i];
                    var at=target.Chest;
                    float fade=p.Down[i]==beat.Hit.At?1-Smooth((beat.ContactAge-3)/3):1-Smooth((beat.ContactAge-5)/5);
                    if(fade<=0) continue;
                    // Keep the gold key in place. Its splash number goes on
                    // the other side from the red attack warning.
                    bool marked=(Trip.Marks&(1<<i))!=0;
                    bool alert=!Replay && game.Actor<0 && p.Acting==i;
                    float dx=marked || alert?(at.x<102?66:-66):0;
                    float x=Mathf.Clamp(at.x+dx,36,1564);
                    float crown=target.Ground.y-target.Lift-target.Size;
                    float y=Mathf.Max(183,Mathf.Min(at.y-65,crown-25)-(feedback>0?24*t:0));
                    var pos=PlaceSmallSign(new Vector2(x,y),new Vector2(at.x,crown),65,52);
                    float press=feedback==2?1-Smooth(beat.Motion/3.6f):0;
                    ui.SplashStub(pos,press,fade);
                    ui.Words("−1",pos.x-32,pos.y-26,64,50,38,Ink,opacity:fade);
#if FESTIVAL_PROBE
                    splashStubs|=1<<i;
                    splashText[i]=ui.LastDropText;
#endif
                }
            }
        }
    }
}

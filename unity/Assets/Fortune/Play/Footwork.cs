using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        // Resolving a ticket clears the movement step. Follow the public hit
        // instead, including the exact pose hold and the slow finishing replay.
        void DrawTurnSteps(HitBeat beat)
        {
#if FESTIVAL_PROBE
            markedSteps=0;
#endif
            if(TurnFight && feedback==2 && localRehearsal.card>=0 && !ShowingHistory && !beat.Recap)
                DrawTicketMark(localRehearsal.card,localRehearsal.age);
            var h=beat.Hit;
            if(feedback==0 || ShowingHistory || game.Turn==null || game.Picking || h==null ||
                h.From<0 || h.Order!=0 || h.Cause==Technique.Overtime || beat.Age<=-HitBeat.Flight ||
                beat.Motion>=4.1f) return;
            TicketStep(beat,h.From,h.Verb,1);
            if(h.Partner>=0) TicketStep(beat,h.Partner,h.PartnerVerb,.72f);
        }

        // One mark under the local ticket. All four poses stay visible, and
        // the first real attack owns the floor as soon as the draw ends.
        void DrawTicketMark(int card,float age)
        {
            if(age<=2 || age>=(card==0?8:card==2?9:11) || TicketsCovered || PinnedReview || HoldingHands) return;
            var f=cast[me];
            float size=f.Size,side=f.Left?-1:1;
            var p=f.Ground;
            int color=StubColors[card];
            Vector2 At(float x,float y) => p+new Vector2(side*x,y)*size;
            void Brush(Vector2 a,Vector2 b,Vector2 c,float power)
            {
                ui.Stroke(a,b,c,18,Ink,power);
                ui.Stroke(a,b,c,12,color,power);
                ui.Stroke(a,b,c,3,White,power);
            }

            if(card==0) {
                // Pivot from the back heel and sweep across the toes.
                float t=Smooth((age-2)/2);
                var a=At(-.65f,-.24f);
                var b=At(-.19f,.46f);
                var c=At(.66f,-.18f);
                var pivot=Vector2.Lerp(a,b,t);
                Brush(a,pivot,Vector2.Lerp(pivot,Vector2.Lerp(b,c,t),t),Hop((age-2)/6));
            } else if(card==1 && age<8) {
                // The take-off strokes stop at the lifted shoes.
                float spring=Hop((age-2)/6);
                for(int i=-1;i<=1;i+=2)
                    Brush(At(i*.22f,0),At(i*.33f,-.08f),At(i*.24f,-f.Lift/size),spring);
            } else if(card==2) {
                // Two short scuffs stay behind the trailing foot.
                float lean=Smooth((age-2)/3);
                float power=Hop((age-2)/7);
                Brush(At(-.26f-.45f*lean,-.21f),At(-.40f,-.11f),At(-.09f,-.05f),power);
                Brush(At(-.31f-.36f*lean,.065f),At(-.35f,.105f),At(-.05f,.045f),power*.9f);
            } else {
                // The jump lands two ticks after the heavier downward hit.
                bool jump=card==1;
                float land=(age-(jump?8:6))/(jump?3:5);
                if(land<=0) return;
                float fade=1-Smooth(land),spread=1-fade;
                float wide=size*(1.05f+.35f*spread);
                ui.Oval(p.x,p.y,wide,wide*.235f,Ink,9,fade);
                ui.Oval(p.x,p.y,wide,wide*.235f,color,5,fade);
                if(!jump) for(int i=-1;i<=1;i+=2)
                    Brush(At(i*.32f,0),At(i*.51f,-.19f),At(i*(.61f+.08f*spread),-.32f-.06f*spread),fade);
            }
#if FESTIVAL_PROBE
            stampUnderFoot=card;
#endif
        }

        void TicketStep(HitBeat beat,int seat,int verb,float strength)
        {
            var f=cast[seat];
            if(seat==beat.Hit.To || verb<5 || verb>8 || (f.Pose!=2 && f.Pose!=4 && f.Pose!=5)) return;
            int hero=game.Players[seat].Hero;
            float side=f.Left?-1:1, size=f.Size;
            float t=beat.FlightProgress, motion=beat.Motion;
            float ink=strength*(feedback==1?.46f:1);
            var mark=Marks(hero,f.Drawing);
            var map=new PoseMap(f,hero);
            var rear=map.Offset(mark.Back);
            var toe=map.Offset(mark.Front);
            var sole=rear.y>=toe.y?rear:toe;
            var shoe=f.Ground+sole-new Vector2(0,f.Lift);
#if FESTIVAL_PROBE
            markedSteps|=1<<seat;
            stepAnchors[seat]=shoe;
#endif
            if(verb==8) {
                // At touchdown the shoe meets the floor. Keep the print where
                // it landed while the heel starts to withdraw.
                Vector2 foot=f.Ground+new Vector2(sole.x,0)+f.Stride*(t-beat.Thrust);
                float stamp=beat.Landed?.695f+.305f*(motion/4):.28f+.285f*t;
                SlamDust(f,hero,stamp,ink*.87f,foot);
                return;
            }
            float alpha=ink*t*(1-Smooth(motion/3.95f));
            if(verb==6) {
                // The jump leans away from the target. Leave a short spring
                // at the take-off shoe, not on the person about to be hit.
                var floor=f.Ground+new Vector2(side*size*.29f,0);
                var bow=floor+new Vector2(-side*size*.29f,-Mathf.Max(9,(floor.y-shoe.y)*.35f));
                ui.Stroke(floor,bow,shoe,14,Ink,alpha);
                ui.Stroke(floor,bow,shoe,9,Colors[hero],alpha);
                ui.Stroke(floor,bow,shoe,4,White,alpha);
                if(feedback==2) ui.Dust(floor.x,floor.y,side,size*.47f,size*.24f,alpha);
                return;
            }
            var footpad=f.Ground+new Vector2(rear.x,1);
            if(verb==7) {
                // Stop at the actual lunge distance; a dash arrested by
                // a nearby face should only scuff the ground.
                var travel=f.Stride*beat.Thrust;
                if(travel.sqrMagnitude>144) {
                    var drift=Vector2.ClampMagnitude(travel,1.65f*size);
                    var off=Behind(drift.normalized)*size*.055f;
                    var start=footpad-drift;
                    var bend=(start+footpad)*.5f+Vector2.down*size*.038f;
                    Slash(start,bend,footpad,22,hero,alpha);
                    if(feedback==2) {
                        ui.Stroke(start+drift*.22f+2*off,bend+off,footpad,5,Milk,alpha);
                        ui.Stroke(start+drift*.34f-2*off,bend-off,footpad,4,Spark[hero],alpha);
                    }
                }
            }
            float reach=verb==7?.79f:.57f;
            ui.Dust(footpad.x,footpad.y,-side,size*reach*(.78f+.10f*motion),size*.26f,alpha);
        }

        void DrawSkid(HitBeat beat,Vector2 push)
        {
#if FESTIVAL_PROBE
            skidAt=-1;
#endif
            if(feedback==0 || ShowingHistory || !beat.Braking) return;
            int seat=beat.Hit.To;
            if(seat<0 && Street && !CueUnit(contactUnit)) return;
            var f=Body(seat);
            // Undo only the slide since touchdown. The contact stays on
            // the moving floor while the recipient regains their stance.
            float power=beat.Power*(feedback==2?1:.57f);
            var contact=f.Ground+ShoveVector(beat,push)*(beat.Drag*power);
            // Pivoting about the sole moves the sprite centre, not its tread.
            contact.x-=f.HeelShift;
            float scale=Mathf.Clamp(f.Size/158,.7f,1.42f);
            int color=seat>=0?Colors[game.Players[seat].Hero]:OnNight?Sun:Spark[4+game.Stage];
            float t=beat.BrakeLife;
            bool sparks=beat.Heavy && feedback==2;
            float alpha=(feedback==2?.96f:.46f)*(1-Smooth((t-.4f)/.6f));
            ui.Skid(contact,scale,push.x,color,sparks,t,alpha);
#if FESTIVAL_PROBE
            skidAt=beat.Hit.At;
            skidSparks=sparks;
            skidOrigin=contact;
#endif
        }

        // These trails follow the player's visible pose. Only a landed HitBeat can draw a damage mark.
        void DrawFootwork(int seat)
        {
            var f=cast[seat];
            if(f.Step==0 || f.Step==5 || f.StepAge<0 || f.StepAge>=7) return;
            var p=game.Players[seat];
            float t=f.StepAge/7;
            float ink=seat==me?1:.79f;
            if(f.Step==7) { DashWake(f,p.Hero,t,ink); return; }
            if(f.Step==8) { SlamDust(f,p.Hero,t,ink); return; }
            // While a local online dodge is in flight, never draw the previous step's path.
            if(p.Verb!=f.Step) return;
            var start=new Vector2(p.StartX,p.StartY);
            Vector2 path=f.Ground-start;
            if(path.sqrMagnitude<20) return;
            bool dodge=f.Step==6;
            float side=path.x<0?1:-1;
            float fade=(1-Smooth(t))*ink;
            int dust=feedback==1?1:3;
            if(dodge && feedback==2) {
                ui.Dust(start.x+side*5,start.y+5,side,f.Size*(.28f+.40f*t),f.Size*.26f*Hop(t),fade);
                dust=0;
            }
            for(int k=0;k<dust;k++) {
                var p0=start+new Vector2(side*(k*12+10),-5-k*4);
                var p1=p0+new Vector2(side*(k+1)*11,-(4+k*7))*t;
                float r=(dodge?27:16)*(1-.19f*k)*(.55f+t);
                ui.Oval(p1.x,p1.y,r*1.45f,r,Milk,0,fade*.76f);
            }
            if(!dodge) return;
            var tip=f.Ground-new Vector2(0,f.Lift+f.Size*.08f);
            // A vertical jump needs a sideways bow or the ribbon collapses to a straight line.
            float vertical=1-Mathf.Clamp01(Mathf.Abs(path.x)/(f.Size*.67f));
            var bend=(start+tip)*.5f+new Vector2(-side*.63f*vertical,-.55f+.38f*vertical)*f.Size;
            float alpha=ink*(1-Smooth((t-.58f)/.42f));
            ui.Stroke(start,bend,tip,16,Ink,alpha);
            ui.Stroke(start,bend,tip,11,Colors[p.Hero],alpha);
            ui.Stroke(start,bend,tip,5,Milk,alpha);
            if(feedback<2) return;
            var off=new Vector2(side*21*vertical,14*(1-vertical));
            ui.Stroke(start+off*.2f,bend+off,tip+off,4,Milk,alpha);
        }

        // Q gets the longest horizontal brush. Keep the head of the stroke behind the hand.
        void DashWake(Figure f,int hero,float t,float ink)
        {
            float reach=Smooth((t-.13f)*3.7f);
            float fade=ink*(1-Smooth((t-.52f)*2.5f));
            if(reach<=0 || fade<=0) return;
            float side=f.Left?-1:1;
            Vector2 At(float dx,float dy) => f.Chest+new Vector2(side*dx,dy)*f.Size;
            int count=feedback==1?1:3;
            for(int k=0;k<count;k++) {
                float u=k==0?-.05f:k==1?.18f:-.22f;
                float span=reach*(k==0?1.27f:k==1?.99f:.84f);
                var start=At(-span-.12f,u+.04f);
                var end=At(.21f,u);
                var middle=(start+end)*.5f;
                float width=k==0?19:10;
                ui.Stroke(start,middle,end,width+5,Ink,fade);
                ui.Stroke(start,middle,end,width,Stain[hero],fade);
                ui.Stroke(start,middle,end,width*.55f,Spark[hero],fade);
                if(k==0) ui.Stroke(start,middle,end,width*.22f,White,fade);
            }
        }

        // E's downward brush meets the ground where the shoes land. Keep dust close to the feet.
        void SlamDust(Figure f,int hero,float t,float ink,Vector2? landing=null)
        {
            float drop=Smooth((t-.28f)/.29f);
            if(drop<=0) return;
            float rise=Mathf.Clamp01((t-.565f)/.435f);
            float side=f.Left?-1:1;
            var foot=landing??(f.Ground+new Vector2(side*f.Size*.23f,0));
            float streak=landing.HasValue && rise>0?0:ink*(1-Smooth(rise*1.75f));
            if(streak>0) {
                float heightAbove=landing.HasValue?.95f:1.29f-rise*.6f;
                var top=foot-new Vector2(side*.2f,heightAbove)*f.Size;
                var tip=foot+new Vector2(side*.2f,-.94f*(1-drop))*f.Size;
                var bend=(top+tip)*.5f+new Vector2(side*.28f*f.Size,0);
                ui.Stroke(top,bend,tip,23,Ink,streak*drop);
                ui.Stroke(top,bend,tip,17,Colors[hero],streak*drop);
                ui.Stroke(top,bend,tip,9,Spark[hero],streak*drop);
            }
            if(rise<=0) return;
            float sweep=1-(1-rise)*(1-rise);
            float width=f.Size*(.45f+sweep*1.19f);
            float fade=(1-Smooth((rise-.34f)/.66f))*ink;
            ui.Oval(foot.x,foot.y,width,width*.26f,Ink,8,fade);
            ui.Oval(foot.x,foot.y,width,width*.26f,Spark[hero],4,fade);
            if(feedback<2) return;
            float height=f.Size*(.11f+.24f*Hop(rise));
            for(int dir=-1;dir<=1;dir+=2) {
                ui.Dust(foot.x+dir*f.Size*.15f,foot.y+6,dir,f.Size*(.2f+.74f*sweep),height,fade);
                for(int i=0;i<2;i++) {
                    var chip=foot+new Vector2(dir*(.27f+(.98f-i*.42f)*sweep),-(.39f+i*.20f)*Hop(rise))*f.Size;
                    float turn=dir*(27+rise*81);
                    ui.Box(chip.x-6,chip.y-5,12,10,Ink,2,fade,turn);
                    ui.Box(chip.x-3,chip.y-2.5f,6,5,Sun,1,fade,turn);
                }
            }
        }
    }
}

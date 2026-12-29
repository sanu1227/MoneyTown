using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        // Allocate once. Map positions follow rendered feet after leaps, pushes,
        // camera nudges and the hand tray, not the server's next destination.
        readonly Rect[] unitBars=new Rect[6];
        readonly int[] barHold=new int[6];
        readonly bool[] barOver=new bool[6];
        int barKey=-1,lastBarTick;
        string barRun;

        void KeepCrewClear()
        {
            labelSpace.Reset();
            for(int i=0;i<game.Count;i++) labelSpace.Block(GaugeBody(i));
        }

        void KeepStreetClear(bool includeNumber)
        {
            KeepCrewClear();
            for(int i=0;i<Trip.Units;i++)
                if((visibleUnits&(1<<i))!=0 && unitOpacity[i]>.08f)
                    labelSpace.Block(GaugeBody(BossSlot+i));
            for(int i=0;i<roadSignCount;i++) labelSpace.Block(roadSigns[i]);
            labelSpace.Block(new Rect(0,GaugeLimit,1600,315));
            if(TicketPanel) labelSpace.Block(new Rect(0,0,1600,TicketBottom));
            if(includeNumber && numberRect.width>0) labelSpace.Block(numberRect);
            if(skyBounds.width>0) labelSpace.Block(skyBounds);
        }

        // The three little splash numbers and the next attack warning use
        // the same free space as the main impact and the yellow keys.
        Vector2 PlaceSmallSign(Vector2 desired,Vector2 crown,float width,float height,bool key=false)
        {
            KeepStreetClear(true);
            float top=TicketPanel?TicketBottom:Replay?242:194;
            float x=desired.x-width*.5f;
            float y=Mathf.Clamp(desired.y-height*.5f,top,GaugeLimit-height);
            labelSpace.Start(width,height,top);
            labelSpace.Offer(x,y,0,0);
            if(labelSpace.Cost>22) {
                float centered=crown.x-width*.5f;
                labelSpace.Offer(centered,y-height-3,0,29);
                labelSpace.Offer(x,y-height-3,0,38);
                labelSpace.Offer(centered,crown.y+2,0,40);
                labelSpace.Offer(centered,y+height+3,0,48);
            }
            var point=labelSpace.Take(desired.x,y).center;
            ReserveSign(point.x,point.y,width,height,key);
            return point;
        }

        readonly Vector2[] neighbors=new Vector2[2*BossSlot+6];
        bool KeepNumberBeside(int recipient,float digits,float limit,float reach,Rect spark,bool fresh,Vector2 compact)
        {
            var owner=Body(recipient).Chest;
            int count=0;
            for(int i=0;i<game.Count+Trip.Units;i++) {
                int unit=i-game.Count;
                if(unit>=0 && ((visibleUnits&(1<<unit))==0 || unitOpacity[unit]<=.08f)) continue;
                var chest=cast[unit<0?i:BossSlot+unit].Chest;
                float distance=(chest-owner).sqrMagnitude;
                // Even a shout near the rim stays within 260 of its owner.
                if(distance<=0 || distance>=520*520) continue;
                neighbors[count++]=chest;
                // A jumping attacker can land on the sign before it fades.
                // Check both poses at first contact, while either side is free.
                if(fresh && unit<0 && cast[i].Pose==2 && cast[i].Lift>24 && owner.y>chest.y)
                    neighbors[count++]=chest+Vector2.up*cast[i].Lift;
            }
            bool shrink=labelSpace.Beside(owner,neighbors,count,digits,limit,reach,spark,fresh,compact);
            if(!fresh && !smallAmount && !shrink)
                shrink=labelSpace.FollowHit(owner,owner+lastNumberOffset,neighbors,count,limit,reach,compact);
            // Check the final size. Beside may have dropped the extra caption.
            if(fresh && recipient<0 && GoalBesideEnemy && roadSignCount>0)
                shrink|=labelSpace.AllowRise(GaugeBody(BossSlot+contactUnit),owner,spark,shrink?compact.y*.5f:digits,
                    limit,reach,compact,neighbors,count);
            return shrink;
        }

        // A gap beside the recipient may close before a heal finishes rising.
        // On first contact reserve the moving teammate's remaining stride.
        // Later frames use the real bodies and the previous sign as usual.
        void ReserveIncomingCrew(int recipient)
        {
            for(int i=0;i<game.Count;i++) {
                var f=cast[i];
                if(i==recipient || f.Pose!=1 || f.Step<1 || f.Step>4 || f.StepAge>=7) continue;
                var p=game.Players[i];
                var body=GaugeBody(i);
                float x=p.X,y=TurnFight?LaneDepth(p.Y,Tray()):p.Y;
                float r=body.width*.5f;
                labelSpace.Block(Rect.MinMaxRect(Mathf.Min(body.xMin,x-r),Mathf.Min(body.yMin,y-body.height),
                    Mathf.Max(body.xMax,x+r),Mathf.Max(body.yMax,y+2)));
            }
        }

        // Clamp at the edge of the arena, then test the whole number and
        // subtitle. The same victim can move into it after the hit freeze.
        float lastNumberX,lastNumberRise;
        Vector2 lastNumberOffset;
        bool smallAmount;
        // Only keys and booth objectives need a column of their own.
        // A plain badge can sit over a lane another player is about to use.
        // On a save the helmet or heart travels just above the key.
        // Keep that route open and let the number use its usual shoulder.
        bool GoalBesideEnemy => Trip.Booth!=0 || (Trip.Marks&(1<<contactUnit))!=0 &&
            !(Trip.OnDuty && NightBand.Guards(game.Turn.Level) && Trip.Band.Matches(game.Latest));

        // Compact street hits have no caption or rotation.
        // Even at the top of the pop the digits, stroke and heal oval fit
        // in 64. A taller box can force the value under a nearby toy.
        float CompactHalfHeight(int recipient) => Street && (recipient>=0 || GoalBesideEnemy)?32:39;

        void PlaceImpactNumber(int recipient,bool fresh,bool shout,bool detail,bool neutral,float side,Rect spark,bool launch,
            Rect returnHead,ref float x,ref float y)
        {
            var target=Body(recipient);
            if(fresh) smallAmount=false;
            float smallTop=neutral?45:CompactHalfHeight(recipient);
            float smallW=neutral?144:114,smallH=neutral?87:smallTop*2;
            float w=smallAmount?smallW:detail?178:144,top=smallAmount?smallTop:shout?86:45;
            float h=smallAmount?smallH:top+(detail?69:42);
            float limit=Street?GaugeLimit:TurnFight?726:790;
            float lower=limit-h;
            float upper=Street?(Replay?243:195):OnNight?195:166;
            float origin=target.Ground.x;
            float prefer=x-.5f*w;
            float row=Mathf.Clamp(y-top,upper,lower);
            if(Street) {
                KeepStreetClear(false);
                if(fresh && !neutral && recipient>=0) ReserveIncomingCrew(recipient);
            } else {
                KeepCrewClear();
                labelSpace.Block(GaugeBody(BossSlot));
                labelSpace.Block(new Rect(0,limit,1600,310));
                // Exclude a temporary gap between the flyer and the rope.
                // The sign must still fit there at the end of the slide.
                if(fresh && launch && recipient>=0) {
                    var body=GaugeBody(recipient);
                    float clearance=body.width*.5f+w+8;
                    if(slideEndX<clearance && slideEndX<origin)
                        labelSpace.Block(Rect.MinMaxRect(0,body.yMin,body.xMax,body.yMax));
                    else if(1600-slideEndX<clearance && slideEndX>origin)
                        labelSpace.Block(Rect.MinMaxRect(body.xMin,body.yMin,1600,body.yMax));
                }
            }
            if(returnHead.width>0) {
                // Names are in screen space. The number moves with the camera.
                // Keep the arrow clear both during the kick and at rest.
                var shift=ui.ArenaOffset;
                labelSpace.Block(Rect.MinMaxRect(returnHead.xMin-Mathf.Max(0,shift.x),returnHead.yMin-Mathf.Max(0,shift.y),
                    returnHead.xMax-Mathf.Min(0,shift.x),returnHead.yMax-Mathf.Min(0,shift.y)));
            }
            labelSpace.Start(w,h,upper);
            // A launch or a passing coworker can close a gap within a tick.
            // Look for the nearest open shoulder from the previous label,
            // keeping the same side even when the initial spark is gone.
            if(!fresh) {
                float left=origin+lastNumberX-w*.5f;
                float next=Mathf.Clamp(row+lastNumberRise,upper,lower);
                if(Street) {
                    // Don't let rising digits drift into the top strip. A
                    // little inward bias also leaves room to slide around
                    // a running friend before switching shoulders.
                    Vector2 offset=new Vector2(left+w*.5f,next+h*.5f)-target.Chest;
                    var anchor=target.Chest+Vector2.ClampMagnitude(offset,146);
                    left=anchor.x-w*.5f;
                    next=Mathf.Clamp(anchor.y-h*.5f,upper,lower);
                }
                labelSpace.Offer(left,next,0,0,reach:8);
                if(labelSpace.Cost==float.MaxValue) {
                    Vector2 previous=new Vector2(left+w*.5f,next+h*.5f);
                    // If a running teammate pushed it away, favor a gap
                    // closer to the victim over one under the runner.
                    if(Street) previous=Vector2.Lerp(previous,target.Chest,.34f);
                    labelSpace.Nearest(previous,limit);
                    // Keep the signed value in a shrinking gap at the rail.
                    // A late duplicate caption can yield before the sign jumps.
                    if(!neutral && !smallAmount && labelSpace.Cost>90*90) {
                        labelSpace.Start(smallW,smallH,upper);
                        labelSpace.Nearest(previous,limit);
                        smallAmount=true;
                        top=smallTop;
                        row=Mathf.Clamp(y-top,upper,limit-smallH);
                    }
                }
            } else {
                labelSpace.Offer(prefer,row,0,0);
                if(labelSpace.Cost>0) {
                    float other=origin-side*(target.Size*.49f+w*.46f)-w*.5f;
                    labelSpace.Offer(other,row,0,38);
                    for(int i=1;i<=7;i++) {
                        float distance=i*34;
                        if(labelSpace.Cost<=distance) break;
                        float mid=origin-w*.5f;
                        float above=Mathf.Max(upper,row-distance);
                        float below=Mathf.Min(lower,row+distance);
                        labelSpace.Offer(prefer,above,0,distance);
                        labelSpace.Offer(prefer,below,0,distance+12);
                        labelSpace.Offer(mid,above,0,distance+24);
                        labelSpace.Offer(mid,below,0,distance+32);
                    }
                }
            }
            // If the only slot on this side is on another actor, put the
            // number beside the recipient. Drop the duplicate skill line
            // only as a last resort. A miss still needs its full emblem.
            float reach=fresh?(Street?198:211):234;
            if(labelSpace.Cost==float.MaxValue || (labelSpace.Best.center-target.Chest).sqrMagnitude>reach*reach) {
                labelSpace.Nearest(target.Chest,limit);
                if(!smallAmount && labelSpace.Cost>reach*reach && (!neutral || detail || shout)) {
                    labelSpace.Start(smallW,smallH,upper);
                    labelSpace.Nearest(target.Chest,limit);
                    smallAmount=true;
                    top=smallTop;
                    row=Mathf.Clamp(y-top,upper,limit-smallH);
                }
            }
            if(spark.width>0) labelSpace.AvoidBurst(target.Chest,spark,limit,reach);
            if(Street && !neutral && KeepNumberBeside(recipient,top,limit,reach,spark,fresh,new Vector2(smallW,smallH))) {
                smallAmount=true;
                top=smallTop;
                row=Mathf.Clamp(y-top,upper,limit-smallH);
            }
            var rect=labelSpace.Take(origin,row);
            x=rect.center.x;
            y=rect.y+top;
#if FESTIVAL_PROBE
            amountPoint=new Vector2(x,y);
#endif
            lastNumberX=x-origin;
            lastNumberRise=rect.y-row;
            lastNumberOffset=rect.center-target.Chest;
        }

        Rect UnitGauge(int i) => unitBars[i];

        Rect FootGauge(int i)
        {
            var p=cast[BossSlot+i].Ground;
            float width=UnitLetter(i)==""?135:155;
            return new Rect(p.x-width*.5f,p.y+4,width,32);
        }

        // Keep the full head and torso free while allowing a little room
        // around drifting wingtips and the shadow under each character.
        Rect GaugeBody(int slot)
        {
            var f=cast[slot];
            float r=f.Size*(slot<BossSlot?.38f:.46f);
            float bottom=f.Ground.y-f.Lift;
            return Rect.MinMaxRect(f.Ground.x-r,bottom-f.Size*1.01f,f.Ground.x+r,bottom+2);
        }

        float GaugeLimit => Mathf.Lerp(726,583,Tray());

        void PlaceGauges(HitBeat beat)
        {
            var n=Trip;
            bool reset=barRun!=n.Id || barKey!=n.Key || lastBarTick>game.Now;
            lastBarTick=game.Now; barRun=n.Id; barKey=n.Key;
            KeepStreetClear(true);
            // A bar snug against a shoe reads as that player's personal HP.
            // Keep only the strip below the shoes clear. Damage popups use
            // their own spacing, and may still appear beside an airborne pose.
            for(int seat=0;seat<game.Count;seat++) {
                var actor=cast[seat];
                float pad=actor.Size*.23f;
                labelSpace.Block(new Rect(actor.Ground.x-pad,actor.Ground.y-actor.Lift,pad*2,34));
            }
            for(int i=0;i<n.Units;i++) {
                unitBars[i]=default;
                if(reset) { barHold[i]=0; barOver[i]=false; }
                if(beat.Prize==i || (visibleUnits&(1<<i))==0 || streetHP[i]<=0 || unitOpacity[i]<=0) continue;
                var f=cast[BossSlot+i];
                if(f.Ground.x<0 || f.Ground.x>1600) continue;
                var home=FootGauge(i);
                float crown=f.Ground.y-f.Lift-f.Size*1.01f;
                float upper=crown-home.height-9;
                labelSpace.Start(home.width,home.height,Replay?244:201);
                // Pause before going back under a moving foot. A weapon or
                // wing grazing the boundary otherwise flips rows every frame.
                bool hold=barOver[i] && barHold[i]>game.Now;
                labelSpace.Offer(home.x,home.y,2,hold?65:0);
                if(labelSpace.Cost>40) {
                    labelSpace.Offer(home.x,upper,1,hold?0:40);
                    float stride=home.height+4;
                    labelSpace.Offer(home.x,home.y+stride,2,49);
                    labelSpace.Offer(home.x,upper-stride,1,68);
                    if(labelSpace.Cost>84) {
                        // Make room for a close pair straddling two rows.
                        labelSpace.Offer(home.x,home.y-stride,2,26);
                        labelSpace.Offer(home.x,upper+stride,1,62);
                        labelSpace.Offer(home.x,home.y+2*stride,2,80);
                        labelSpace.Offer(home.x,upper-2*stride,1,94);
                    }
                }
                var b=unitBars[i]=labelSpace.Take(home.center.x,home.y);
                barOver[i]=labelSpace.Kind==1;
                if(barOver[i] && !hold) barHold[i]=game.Now+6;
                if(!barOver[i] && Mathf.Abs(b.x-home.x)<12 && Mathf.Abs(b.y-home.y)<6) continue;
                // Small pointer if aligned. Attach the tab to the silhouette
                // only if it has been pushed past the edge of its own unit.
                float pin=Mathf.Clamp(f.Ground.x,b.x+9,b.xMax-9);
                float y=barOver[i]?b.yMax:b.y;
                float target=barOver[i]?crown:f.Ground.y+1;
                if(Mathf.Abs(pin-f.Ground.x)>4 || Mathf.Abs(y-target)>15) {
                    float endX=Mathf.MoveTowards(f.Ground.x,pin,f.Size*.32f);
                    Vector2 a=new Vector2(pin,y),z=new Vector2(endX,target);
                    ui.Line(a,z,5,Ink,unitOpacity[i]);
                    ui.Line(a,z,2,Milk,unitOpacity[i]);
                }
                if(unitOpacity[i]>.6f) ui.Pointer(pin,y+(barOver[i]?8:-8),17,10,Ink,!barOver[i]);
            }
        }
    }
}

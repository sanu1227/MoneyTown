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

        void KeepStreetClear(bool includeNumber)
        {
            labelSpace.Reset();
            for(int i=0;i<game.Count;i++) labelSpace.Block(GaugeBody(i));
            for(int i=0;i<Trip.Units;i++)
                if((visibleUnits&(1<<i))!=0 && unitOpacity[i]>.08f)
                    labelSpace.Block(GaugeBody(BossSlot+i));
            for(int i=0;i<roadSignCount;i++) labelSpace.Block(roadSigns[i]);
            labelSpace.Block(new Rect(0,GaugeLimit,1600,315));
            if(includeNumber && numberRect.width>0) labelSpace.Block(numberRect);
        }

        // The three little splash numbers and the next attack warning use
        // the same free space as the main impact and the yellow keys.
        Vector2 PlaceSmallSign(Vector2 desired,Vector2 crown,float width,float height)
        {
            KeepStreetClear(true);
            float top=Replay?242:194;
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
            ReserveSign(point.x,point.y,width,height);
            return point;
        }

        // Clamp at the edge of the arena, then test the whole number and
        // subtitle. The same victim can move into it after the hit freeze.
        float lastNumberX,lastNumberRise;
        void PlaceStreetNumber(Figure target,bool fresh,bool shout,bool detail,float side,
            ref float x,ref float y)
        {
            float w=detail?178:144,top=shout?86:45,h=top+(detail?69:42);
            float lower=GaugeLimit-h;
            float upper=Replay?243:195;
            float origin=target.Ground.x;
            float prefer=x-.5f*w;
            float row=Mathf.Clamp(y-top,upper,lower);
            KeepStreetClear(false);
            labelSpace.Start(w,h,upper);
            // Keep the incoming number on its chosen side while it fits.
            if(!fresh && Mathf.Abs(lastNumberX)<target.Size+95 && Mathf.Abs(lastNumberRise)<145)
                labelSpace.Offer(origin+lastNumberX-w*.5f,Mathf.Clamp(row+lastNumberRise,upper,lower),0,0,reach:16);
            float bonus=fresh?0:18;
            labelSpace.Offer(prefer,row,0,bonus);
            if(labelSpace.Cost>bonus) {
                float other=origin-side*(target.Size*.49f+w*.46f)-w*.5f;
                labelSpace.Offer(other,row,0,bonus+38);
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
            // In a tight corner the nearest space on a chosen side can
            // actually be closer to the next character. Search above and
            // below the victim as well before accepting that long a jump.
            if(labelSpace.Cost==float.MaxValue || (labelSpace.Best.center-target.Chest).sqrMagnitude>198*198) {
                bool found=labelSpace.Cost<float.MaxValue;
                var chosen=labelSpace.Best;
                labelSpace.Start(w,h,upper);
                for(int i=0;i<=11;i++) {
                    float delta=i*20;
                    if(labelSpace.Cost<=delta) break;
                    float mid=origin-w*.5f;
                    float center=target.Chest.y-h*.5f;
                    labelSpace.Offer(mid,Mathf.Clamp(center-delta,upper,lower),0,delta);
                    if(i>0) labelSpace.Offer(mid,Mathf.Clamp(center+delta,upper,lower),0,delta+3);
                }
                if(found && (labelSpace.Cost==float.MaxValue ||
                    (labelSpace.Best.center-target.Chest).sqrMagnitude>(chosen.center-target.Chest).sqrMagnitude))
                    labelSpace.Offer(chosen.x,chosen.y,0,0);
            }
            var rect=labelSpace.Take(origin,row);
            x=rect.center.x;
            y=rect.y+top;
            lastNumberX=x-origin;
            lastNumberRise=rect.y-row;
        }

        Rect UnitGauge(int i) => unitBars[i];

        Rect FootGauge(int i)
        {
            var p=cast[BossSlot+i].Ground;
            float width=UnitLetter(i)==""?125:145;
            return new Rect(p.x-width*.5f,p.y+4,width,26);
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
                    labelSpace.Offer(home.x,home.y+30,2,49);
                    labelSpace.Offer(home.x,upper-30,1,68);
                    if(labelSpace.Cost>84) {
                        // Make room for a close pair straddling two rows.
                        labelSpace.Offer(home.x,home.y-30,2,26);
                        labelSpace.Offer(home.x,upper+30,1,62);
                        labelSpace.Offer(home.x,home.y+60,2,80);
                        labelSpace.Offer(home.x,upper-60,1,94);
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

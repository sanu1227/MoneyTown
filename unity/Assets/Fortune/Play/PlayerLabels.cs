using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        // Work in the same 1600 x 900 space as the HUD. Try the preferred
        // location, then slide to the nearest free interval in the same row.
        // Reuse space for four speakers, growing for unusual combinations.
        sealed class LabelSpace
        {
            Rect[] occupied=new Rect[36];
            int count,bodies;
            float width,height,minY;
            public Rect Best { get; private set; }
            public int Kind { get; private set; }
            public float Cost { get; private set; }

            public void Reset() { count=bodies=0; }
            public void Body(Rect r) { Block(r); bodies++; }
            public void Block(Rect r) {
                if(count==occupied.Length) System.Array.Resize(ref occupied,count*2);
                occupied[count++]=r;
            }

            public void Start(float w,float h,float minimum=94)
            {
                width=w; height=h; minY=minimum; Cost=float.MaxValue;
            }

            // An available location near the name is better than moving it
            // across the ring. Keep text clear even if a sleeve is underneath.
            public void Offer(float x,float top,int kind,float cost,bool soft=false,float reach=1600,
                float minX=8,float maxX=1592)
            {
                if(cost>=Cost || top<minY || top+height>805) return;
                int first=soft?bodies:0;
                var test=new Rect(Mathf.Clamp(x,minX,maxX-width),top,width,height);
                float center=test.x;
                for(int dir=0;dir<=1;dir++) {
                    test.x=center;
                    // Every collision moves monotonically beyond that obstacle.
                    while(test.xMin>=minX && test.xMax<=maxX && Mathf.Abs(x-test.x)<=reach && cost+Mathf.Abs(x-test.x)<Cost) {
                        int j=first;
                        for(;j<count;j++) if(test.Overlaps(occupied[j])) break;
                        if(j==count) {
                            Best=test;
                            Kind=kind;
                            Cost=cost+Mathf.Abs(x-test.x);
                            break;
                        }
                        test.x=dir==0?occupied[j].xMin-width-2:occupied[j].xMax+2;
                    }
                    if(Cost<=cost+Mathf.Abs(x-center)) break;
                }
            }

            // At the front rail two neighbors can trap a speaker on both
            // sides. Leave room above them for their name and reaction.
            bool BoxedIn(float x,float y)
            {
                if(y+height+64<=805) return false;
                float center=x+width*.5f;
                bool left=false,right=false;
                for(int i=0;i<bodies;i++) {
                    var other=occupied[i];
                    float span=other.center.x-center;
                    if(other.yMax<y-56 || other.yMin>y+height || Mathf.Abs(span)>width+64) continue;
                    if(span<-64) left=true;
                    if(span>64) right=true;
                }
                return left && right;
            }

            // Under the feet is stable at the back rail, even during a jump.
            // A passing rival stays reserved even in the second row.
            public void Name(float x,float above,float below)
            {
                const float rise=30;
                if(BoxedIn(x,below)) {
                    Offer(x,above,1,0);
                    if(Cost==0) return;
                }
                Offer(x,below,2,0);
                if(Cost<=rise) return;
                Offer(x,above,1,rise);
                float row=height+2;
                if(Cost<=row) return;
                Offer(x,below+row,2,row);
                Offer(x,above-row,1,rise+row);
                if(Cost<=100) return;
                // A packed corner can leave only a side gap by the same player.
                Offer(x,below-height+6,2,38);
                Offer(x,above+height-6,1,38);
                Offer(x,below-height-38,2,66);
                Offer(x,above+height+38,1,66);
            }

            // The steps in Name can skip a slot that's only a few pixels
            // taller than the plate. Test the actual edges around its owner.
            public void FitName(float x,float above,float below,float shoulder,bool active)
            {
                for(int i=0;i<count;i++) {
                    var other=occupied[i];
                    if(other.xMax<x-132 || other.xMin>x+width+132) continue;
                    for(int j=0;j<2;j++) {
                        float row=j==0?other.yMax+2:other.yMin-height-2;
                        bool high=row<shoulder;
                        float dy=Mathf.Abs(row-(high?above:below));
                        if(dy>108) continue;
                        bool beside=Mathf.Abs(shoulder-row)<34;
                        Offer(x,row,beside?3:high?1:2,beside?12+Mathf.Abs(row-shoulder):dy+14,reach:184);
                    }
                }
                // If the crown, feet and both rows land beyond the rival,
                // the shoulder needs only the plate, with no pointer below.
                if(height!=52 || (Cost<float.MaxValue && Mathf.Abs(Best.x-x)<=212)) return;
                // The name is 29 units high. Only the active player has
                // an extra ink outline, so other names fit a 31-unit gap.
                height=active?36:31;
                Offer(x,shoulder,3,0,reach:210);
                for(int i=0;i<count;i++) {
                    var r=occupied[i];
                    for(int j=0;j<2;j++) {
                        float row=j==0?r.yMax:r.yMin-height;
                        float dy=Mathf.Abs(row-shoulder);
                        if(dy<=86) Offer(x,row,3,dy*.25f,reach:212);
                    }
                }
            }

            // A shoulder plate needs no arrow. The visible 29-unit name
            // and active outline can fit between a hit and a passing runner.
            public void SpeakingSide(float x,float edge,float top,bool held,Rect hit)
            {
                // Stay close to the shoulder. A marker can occupy the
                // lower gap, so slide along that row while it is in use.
                float room=Mathf.Max(0,210-Mathf.Abs(edge));
                float slide=held?room:Mathf.Min(52,room);
                float bias=held?-slide-3:0;
                Offer(x+edge,top,3,bias,reach:Mathf.Min(32,room));
                if(hit.width<=0 || hit.yMax<top || hit.yMax>top+48) return;
                float h=height;
                height=36;
                Offer(x+edge,hit.yMax+2,3,bias+2,reach:slide);
                height=h;
            }

            // When both sides are full, search nearby rows before covering
            // another speaker. Restrict the tail as well as the center gap.
            void Nearby(Rect tag,int range)
            {
                for(int dy=-range;dy<=range;dy+=6) {
                    float y=Mathf.Clamp(tag.center.y+dy-height*.5f,minY,805-height);
                    float distance=Mathf.Abs(y+height*.5f-tag.center.y);
                    if(distance>=Cost) continue;
                    const float reachLimit=232;
                    float reach=Mathf.Min((width+tag.width)*.5f+88,Mathf.Sqrt(reachLimit*reachLimit-distance*distance));
                    Offer(tag.center.x-width*.5f,y,0,distance,reach:reach);
                }
            }

            public Rect Speech(Rect tag,int side,bool echo,Rect prior)
            {
                for(int pass=0;pass<2;pass++) {
                    if(echo) Start(pass==0?64:52,pass==0?64:52,137);
                    else Start(pass==0?168:116,pass==0?84:57,137);
                    // Follow the speaker, even if their name has to move.
                    // Find the closest safe spot before swapping sides. Reject
                    // a long tail or a bubble pointing across the arena.
                    if(prior.width>0) {
                        var half=new Vector2((tag.width+width)*.5f,(tag.height+height)*.5f);
                        for(int step=0;step<2;step++) {
                            Vector2 aim=prior.center;
                            if(step==0) {
                                Offer(aim.x-width*.5f,aim.y-height*.5f,side,0,reach:1);
                                if(Cost>1) Nearest(aim,805);
                            } else {
                                // A name can switch from the feet to the crown.
                                // Search only places that can still point to it.
                                if(pass==0 && (aim-tag.center).sqrMagnitude>380*380) break;
                                Nearest(aim,805,tag);
                            }
                            // When a small bubble is already necessary, use the
                            // nearest valid position even if a jump is inevitable.
                            if(Cost<float.MaxValue && (pass>0 || (Best.center-prior.center).sqrMagnitude<=148*148)) {
                                Vector2 delta=Best.center-tag.center;
                                float gapX=Mathf.Max(0,Mathf.Abs(delta.x)-half.x);
                                float gapY=Mathf.Max(0,Mathf.Abs(delta.y)-half.y);
                                if(delta.sqrMagnitude<=219*219 && gapX*gapX+gapY*gapY<=48*48) {
                                    Kind=delta.x>20?1:delta.x< -20?-1:0;
                                    return Take(tag.center.x,tag.y);
                                }
                            }
                            Cost=float.MaxValue;
                        }
                    }
                    float right=tag.xMax+6,left=tag.xMin-width-6;
                    float top=Mathf.Clamp(tag.center.y-height*.5f,143,805-height);
                    float mid=tag.center.x-width*.5f;
                    float slide=tag.width*.5f+width*.25f;
                    Offer(side>0?right:left,top,side,0,reach:8);
                    Offer(side<0?right:left,top,-side,13,reach:8);
                    Offer(mid,tag.yMin-height-7,0,22,reach:slide);
                    Offer(mid,tag.yMax+7,0,35,reach:slide);
                    if(Cost>40) {
                        float rise=height*.5f;
                        Offer(right,top-rise,1,42,reach:12);
                        Offer(left,top-rise,-1,42,reach:12);
                        Offer(right,top+rise,1,43,reach:12);
                        Offer(left,top+rise,-1,43,reach:12);
                    }
                    // Near the broadcast at the back of the arena a wide
                    // warning may squeeze the speaker diagonally downwards.
                    if(pass==0 && Cost<float.MaxValue && ((Best.center-tag.center).sqrMagnitude>240*240 ||
                        prior.width>0 && (Best.center-prior.center).sqrMagnitude>160*160)) continue;
                    if(Cost<float.MaxValue) break;
                }
                if(Cost==float.MaxValue) {
                    Nearby(tag,144);
                    if(Cost==float.MaxValue) {
                        Nearby(tag,174);
                        // A corner can leave a slot just beyond the stepped
                        // search. Try its exact edges before covering a body.
                        if(Cost==float.MaxValue) {
                            Nearest(tag.center,805);
                            if(Cost>174*174) Cost=float.MaxValue;
                        }
                        if(Cost==float.MaxValue && !echo) {
                            Start(80,44,137);
                            Nearby(tag,174);
                        }
                    }
                }
                return Take(tag.center.x,tag.y);
            }

            // With horizontal sliding, the closest valid row is either
            // level with the target, at a limit or just past an obstacle.
            // Try those rows exactly, including gaps shorter than a step.
            public void Nearest(Vector2 at,float maxY,Rect speaker=default)
            {
                var best=Best;
                float distance=Cost==float.MaxValue?float.MaxValue:(best.center-at).sqrMagnitude;
                float x=at.x-width*.5f;
                bool tied=speaker.width>0;
                var half=new Vector2((speaker.width+width)*.5f,(speaker.height+height)*.5f);
                void Row(float top) {
                    top=Mathf.Clamp(top,minY,maxY-height);
                    float dy=top+height*.5f-at.y;
                    if(dy*dy>=distance) return;
                    float left=8,right=1592;
                    if(tied) {
                        // The free part of a row must also be within both
                        // the tail length and the name's reading radius.
                        float v=Mathf.Abs(top+height*.5f-speaker.center.y);
                        float gap=Mathf.Max(0,v-half.y);
                        if(gap>47) return;
                        float range=Mathf.Min(half.x+Mathf.Sqrt(47*47-gap*gap),Mathf.Sqrt(218*218-v*v));
                        left=Mathf.Max(left,speaker.center.x-range-width*.5f);
                        right=Mathf.Min(right,speaker.center.x+range+width*.5f);
                        if(right-left<width) return;
                    }
                    Cost=float.MaxValue;
                    Offer(x,top,0,0,minX:left,maxX:right);
                    if(Cost==float.MaxValue) return;
                    float d=(Best.center-at).sqrMagnitude;
                    if(d>=distance) return;
                    distance=d;
                    best=Best;
                }
                Row(at.y-height*.5f);
                if(tied) {
                    Vector2 d=at-speaker.center;
                    var edge=new Vector2(Mathf.Clamp(d.x,-half.x,half.x),Mathf.Clamp(d.y,-half.y,half.y));
                    Row(speaker.center.y+edge.y+Vector2.ClampMagnitude(d-edge,46).y-height*.5f);
                    Row(speaker.center.y-height*.5f);
                }
                for(int i=0;i<count;i++) {
                    Row(occupied[i].yMax+1);
                    Row(occupied[i].yMin-height-1);
                }
                Best=best;
                Cost=distance;
            }

            // At the first contact there is often a clear shoulder opposite
            // the spark. Use it only when it leaves the value near its owner.
            public void AvoidBurst(Vector2 chest,Rect spark,float maxY,float reach)
            {
                if(Cost==float.MaxValue || !Best.Overlaps(spark)) return;
                Rect previous=Best;
                float score=Cost;
                Block(spark);
                Cost=float.MaxValue;
                Nearest(chest,maxY);
                count--;
                if(Cost>reach*reach) {
                    Best=previous;
                    Cost=score;
                }
            }

            // A toy recoils while the number rises. In a narrow gap a
            // badge or another body can force it to change sides. Look
            // for a clear column before the number becomes visible.
            public bool AllowRise(Rect body,Vector2 chest,Rect burst,float digits,float limit,float reach,
                Vector2 compact,Vector2[] neighbors,int length)
            {
                if(Cost==float.MaxValue) return false;
                var travel=Best;
                travel.yMin-=37;
                travel.xMin-=40;
                travel.xMax+=40;
                bool tight=body.xMax>1530 || body.xMin<70;
                for(int i=0;i<count && !tight;i++)
                    tight=occupied[i]!=body && travel.Overlaps(occupied[i]);
                if(!tight) return false;

                bool Place(float w,float h,float top,bool below)
                {
                    float x=Mathf.Clamp(chest.x-w*.5f,8,1592-w);
                    var slot=new Rect(x,below?body.yMax+2:body.yMin-h-2,w,h);
                    // Leave room for a key and the flash at contact.
                    for(int pass=0;pass<3 && slot.y>=minY && slot.yMax<=limit;pass++) {
                        var point=new Vector2(slot.center.x,slot.y+top);
                        float distance=(point-chest).sqrMagnitude;
                        if(distance>reach*reach) break;
                        Rect block=burst;
                        if(block.width<=0 || !slot.Overlaps(block)) {
                            int i=0;
                            while(i<count && !slot.Overlaps(occupied[i])) i++;
                            if(i==count) {
                                for(int n=0;n<length;n++)
                                    if((point-neighbors[n]).sqrMagnitude<distance) return false;
                                Best=slot;
                                return true;
                            }
                            block=occupied[i];
                        }
                        slot.y=below?block.yMax+2:block.yMin-h-2;
                    }
                    return false;
                }
                if(Place(width,height,digits,true) || Place(width,height,digits,false)) return false;
                return width>compact.x && (Place(compact.x,compact.y,compact.y*.5f,true) ||
                    Place(compact.x,compact.y,compact.y*.5f,false));
            }

            // A free shoulder can read as a hit on a different character.
            // At each row the points nearer this owner than a neighbor form
            // one interval. Intersect those intervals before sliding past signs.
            public bool Beside(Vector2 owner,Vector2[] neighbors,int length,float digits,float maxY,
                float reach,Rect spark,bool fresh,Vector2 compact)
            {
                if(Cost==float.MaxValue || length==0) return false;
                var first=Best;
                var start=new Vector2(first.center.x,first.y+digits);
                float distance=(start-owner).sqrMagnitude;
                int i=0;
                while(i<length && (start-neighbors[i]).sqrMagnitude>=distance) i++;
                if(i==length) return false;

                bool clear=spark.width>0 && !first.Overlaps(spark);
                if(clear) Block(spark);
                float score=Cost;
                var pick=first;
                float best=float.MaxValue;
                // Preserve the shoulder while a nearby runner is passing.
                // If their movement trapped the number, try the open rows
                // along its path first, before permitting a longer slide.
                var aim=fresh?Vector2.Lerp(owner,start,.25f):start;
                float step=94;
                float half=width*.5f;
                void Row(float y)
                {
                    y=Mathf.Clamp(y,minY,maxY-height);
                    float dy=y+height*.5f-owner.y;
                    if(Mathf.Abs(dy)>=reach) return;
                    float span=Mathf.Sqrt(reach*reach-dy*dy);
                    float lo=Mathf.Max(8+half,owner.x-span);
                    float hi=Mathf.Min(1592-half,owner.x+span);
                    for(int n=0;n<length;n++) {
                        Vector2 d=neighbors[n]-owner;
                        float room=.475f*d.sqrMagnitude-d.y*(y+digits-owner.y);
                        if(d.x>.001f) hi=Mathf.Min(hi,owner.x+room/d.x);
                        else if(d.x<-.001f) lo=Mathf.Max(lo,owner.x+room/d.x);
                        else if(room<0) return;
                        if(lo>hi) return;
                    }
                    Cost=float.MaxValue;
                    Offer(aim.x-half,y,0,0,minX:lo-half,maxX:hi+half);
                    if(Cost==float.MaxValue) return;
                    var point=new Vector2(Best.center.x,y+digits);
                    float motion=(point-start).sqrMagnitude;
                    if(!fresh && motion>step*step) return;
                    float cost=(point-aim).sqrMagnitude;
                    if(cost>=best) return;
                    best=cost;
                    pick=Best;
                }
                void Search()
                {
                    Row(start.y-digits);
                    if(fresh) Row(aim.y-digits);
                    else {
                        Row(start.y-digits-45);
                        Row(start.y-digits+45);
                        Row(start.y-digits-90);
                        Row(start.y-digits+90);
                    }
                    for(int n=0;n<count;n++) {
                        Row(occupied[n].yMin-height-1);
                        Row(occupied[n].yMax+1);
                    }
                }
                Search();
                if(clear) {
                    count--;
                    // Ink is clipped around the printed value at impact.
                    if(best==float.MaxValue) Search();
                }
                bool shrink=false;
                if(best==float.MaxValue && width>compact.x) {
                    float w=width,h=height;
                    width=compact.x; height=compact.y;
                    half=width*.5f;
                    digits=height*.5f;
                    Search();
                    shrink=best<float.MaxValue;
                    if(!shrink) { width=w; height=h; }
                }
                if(!fresh && best==float.MaxValue) {
                    float span=Mathf.Max(0,Mathf.Sqrt(distance)-24);
                    for(int n=0;n<length;n++) if((start-neighbors[n]).sqrMagnitude<span*span) {
                        // Two adjacent co-workers can close the narrow slot
                        // between them. Check the space around the corner.
                        step=194;
                        digits=start.y-first.y;
                        half=width*.5f;
                        Search();
                        break;
                    }
                }
                Best=pick;
                Cost=score;
                return shrink;
            }

            // A high recoil may close the gap under the sign. Before
            // crossing to a new row, try the digits alone on the same
            // shoulder. Keep the full ticket if the short one travels farther.
            public bool FollowHit(Vector2 owner,Vector2 prior,Vector2[] neighbors,int length,
                float maxY,float reach,Vector2 compact)
            {
                if(Cost==float.MaxValue || (Best.center-prior).sqrMagnitude<=86*86) return false;
                var full=Best;
                float cost=Cost;
                int kind=Kind;
                Start(compact.x,compact.y,minY);
                Nearest(prior,maxY);
                if(Cost<float.MaxValue) {
                    Beside(owner,neighbors,length,compact.y*.5f,maxY,reach,default,false,compact);
                    if((Best.center-owner).sqrMagnitude<=reach*reach &&
                        (Best.center-prior).sqrMagnitude<(full.center-prior).sqrMagnitude) return true;
                }
                width=full.width; height=full.height;
                Best=full; Cost=cost; Kind=kind;
                return false;
            }

            public Rect Take(float center,float top)
            {
                if(Cost==float.MaxValue) Nearest(new Vector2(center,top+height*.5f),805);
                if(Cost==float.MaxValue) {
                    for(int y=150;y+height<=805;y+=34)
                        Offer(center-width/2,y,0,Mathf.Abs(top-y),true);
                }
                // At most 4 body labels and 4 cheers are reserved at once.
                Block(Best);
                return Best;
            }
        }

        readonly LabelSpace labelSpace=new LabelSpace();
        struct CueAnchor
        {
            public int At,Side;
            public bool Above,Shoulder;
            public Rect Relative;
        }
        readonly CueAnchor[] cueAnchors=new CueAnchor[4];

        Rect PlayerBounds(int i)
        {
            var p=spots[i];
            float size=sizes[i];
            return new Rect(p.x-size*.36f,p.y-lifts[i]-size*.89f,size*.72f,size*.88f);
        }

        Rect RivalBounds(int i)
        {
            if(Street && (visibleUnits&(1<<i))==0) return default;
            var body=cast[BossSlot+i];
            float top=body.Ground.y-body.Lift-body.Size*(Street?1.10f:.87f);
            return new Rect(body.Ground.x-body.Size*.46f,top,
                body.Size*.92f,Street?body.Ground.y+26-top:body.Size*.87f);
        }

        void PlayerLabels(bool chainVisible,float tick)
        {
            labelSpace.Reset();
            for(int i=0;i<game.Count;i++) labelSpace.Body(PlayerBounds(i));
            for(int i=0;i<(Street?Trip.Units:1);i++) {
                var rival=RivalBounds(i);
                if(rival.width>0) labelSpace.Block(rival);
            }
            if(TurnFight) {
                labelSpace.Block(new Rect(0,game.Picking?TrayTop-4:SimpleFight?798:728,1600,300));
                // A first hit has a headline too, even without a chain.
                // Reserve its full strip during wind-up so text stays put.
                labelSpace.Block(new Rect(0,0,1600,game.Picking?(SimpleFight?137:196):158));
            }
            if(TicketPanel) labelSpace.Block(new Rect(0,0,1600,TicketBottom));
            labelSpace.Block(new Rect(0,0,338,142));
            labelSpace.Block(new Rect(1102,0,498,165));
            labelSpace.Block(new Rect(1380,0,220,189));
            if(chainVisible || Replay) labelSpace.Block(new Rect(430,0,732,151));
            if(numberRect.width>0) labelSpace.Block(numberRect);
            if(contactPrint.width>0) labelSpace.Block(contactPrint);
            if(slashPrint.width>0) labelSpace.Block(slashPrint);
            if(TurnFight) for(int i=0;i<game.Count;i++)
                if(crewSignals[i].width>0) labelSpace.Block(crewSignals[i]);
            if(game.Phase!=Phase.Draw && leftSignal.width>0) {
                labelSpace.Block(leftSignal);
                labelSpace.Block(rightSignal);
            }
            if(Street) {
                if(skyBounds.width>0) labelSpace.Block(skyBounds);
                for(int i=0;i<roadSignCount;i++) labelSpace.Block(roadSigns[i]);
                for(int i=0;i<Trip.Units;i++)
                    if(game.Phase!=Phase.Draw && unitBars[i].width>0) labelSpace.Block(UnitGauge(i));
            }
            for(int i=0;i<game.Count;i++) {
                Tag(i,tick);
                balloons[i]=default;
            }
            if(!Replay && !Tutoring) for(int i=0;i<game.Count;i++) Reaction(i,tick);
        }

        void Tag(int i,float tick)
        {
            var p=spots[i];
            var speaker=game.Players[i];
            ref var cue=ref cueAnchors[i];
            bool wasAbove=cue.Above;
            bool actor=TurnLabels && visibleTurn.Active(i);
            if(Replay || speaker.Cheer==0 || cue.At!=speaker.CheerAt ||
                tick<cue.At || tick-cue.At>=Frame.CheerTicks) cue=default;
            int shade=Colors[game.Players[i].Hero];
            bool away=network && !room.Seats[i].Online;
            bool star=!Replay && game.Favorite==i;
            bool warning=!TurnFight && !Replay && game.Spotlight && (game.Actor==i || game.Partner==i) && game.TargetAt-game.PhaseTicks>6;
            string name=PlayerCaption(i,away,star);
            float w=Mathf.Clamp(26+name.Length*16,65,223);
            float left=p.x-w*.5f-5;
            float pad=warning?13:4;
            float crown=p.y-sizes[i]*.92f-lifts[i];
            float above=crown-46-pad;
            float underMark=TurnFight && crewSignals[i].width>0?crewSignals[i].yMax:0;
            float below=Mathf.Min(Mathf.Max(p.y+6,underMark),805-(pad+48));
            labelSpace.Start(w+(warning?44:10),pad+48);
            // Once the tray drops the front row steps into the space below
            // the rear pair. Prefer the free space overhead from the start.
            if(Street && TurnFight && !Replay && !InFrontRow(speaker) &&
                (game.Picking || game.Turn.Step==TurnStep.Spinning))
                labelSpace.Offer(left,above,1,0,reach:48);
            // A leaping back row shares the front row's feet on screen.
            // Pin its labels beside the shoulders instead of below the shadow.
            if(TicketPanel && p.y<570) {
                float dir=p.x<800?-1:1;
                float dx=(sizes[i]*.56f+.5f*w+6)*dir;
                float edge=Mathf.Max(TicketBottom,p.y-sizes[i]*.61f-lifts[i]*.55f-19);
                labelSpace.Offer(left+dx,edge,3,0,reach:16);
                if(labelSpace.Cost>0) labelSpace.Offer(left-dx,edge,3,0,reach:16);
            }
            // A short hop near the front rail can expose just enough
            // room below the feet for a frame. Keep the upper position
            // until the speaker moves out of the front row.
            bool keepHigh=wasAbove && TurnFight && !Replay && !game.Picking && p.y>=480;
            // As a speaking player passes a rival, let their name slide
            // along the same row before moving it from head to feet.
            bool speaking=TurnFight && cue.Relative.width>0 && !cue.Shoulder &&
                game.Turn.Step==TurnStep.Acting;
            float reach=speaking?116:TurnFight?78:62;
            if(!TicketPanel && (cue.Relative.width>0 || keepHigh)) {
                bool high=keepHigh || cue.Above;
                labelSpace.Offer(left,high?above:below,high?1:2,0,reach:reach);
                // A passing mark can cover a single edge of the name. Try a
                // small step on the same side before moving the whole bubble.
                if(TurnFight) {
                    for(int d=14;d<=(speaking?84:56) && labelSpace.Cost>d;d+=14)
                        labelSpace.Offer(left,high?above-d:below+d,high?1:2,d,reach:speaking?reach-d:42);
                    // On the way home, a passing teammate can push the name
                    // across its owner in a single frame. Keep the name on
                    // the speaking side while that shoulder is still free.
                    if(game.Turn.Step==TurnStep.Landing && cue.Relative.width>0) {
                        float anchor=cue.Relative.center.x;
                        bool squeezed=!high && labelSpace.Cost>26;
                        if(Mathf.Abs(anchor)>48 && (cue.Shoulder || squeezed)) {
                            float edge=(sizes[i]*.38f+w*.5f+8)*Mathf.Sign(anchor);
                            float top=p.y-lifts[i]-sizes[i]*.52f-18;
                            labelSpace.SpeakingSide(left,edge,top,cue.Shoulder,numberRect);
                        }
                    }
                } else if(high && labelSpace.Cost>24) labelSpace.Offer(left,above-22,1,23,reach:35);
            }
            if(labelSpace.Cost>reach)
                labelSpace.Name(left,TicketPanel?Mathf.Max(TicketBottom,above):above,below);
            // Even a legacy replay can squeeze a label between a strike
            // and the top rail. Don't draw a line through another actor.
            if(labelSpace.Cost>(TurnFight?reach:178)) {
                float shoulderY=p.y-lifts[i]-.52f*sizes[i]-18;
                labelSpace.Offer(left,shoulderY,3,8,reach:184);
                if(labelSpace.Cost>78) labelSpace.FitName(left,above,below,shoulderY,actor);
            }
            var plate=nameplates[i]=labelSpace.Take(p.x,above);
            cue.Above=labelSpace.Kind==1;
            bool under=labelSpace.Kind==2;
            bool shoulder=labelSpace.Kind==3;
            cue.Shoulder=shoulder;
            bool beside=shoulder || (under?plate.y<below-1:plate.y>above+1);
            if(shoulder && plate.height<=36) pad=actor?3:1;
            float x=plate.x+5+w*.5f,y=plate.y+(under?16:pad);
            float pin=Mathf.Clamp(p.x,x-w*.5f+11,x+w*.5f-11);
            if(beside || Mathf.Abs(pin-p.x)>4 || (!under && crown-y>55) || (under && y>p.y+31)) {
                var start=new Vector2(pin,beside?y+14:under?y+2:y+27);
                var end=shoulder?new Vector2(p.x+Mathf.Sign(x-p.x)*sizes[i]*.39f,
                    Mathf.Clamp(y+14,crown+15,p.y-lifts[i]-15)):
                    new Vector2(p.x,under?p.y+5:crown);
                ui.Line(start,end,7,Ink);
                ui.Line(start,end,3,shade);
            }
            if(!beside) {
                ui.Pointer(pin,under?y-14:y+43,25,17,Ink,under);
                ui.Pointer(pin,under?y-10:y+39,16,11,shade,under);
            }
            bool mine=i==me;
            if(mine || actor) ui.Box(x-w*.5f-3,y-3,w+6,36,mine && !actor?Sun:Ink,7);
            ui.Box(x-w*.5f,y,w,29,actor?Sun:Ink,6,actor?1:.93f);
            ui.Box(x-w*.5f+6,y+4,4,21,mine && !actor?Sun:shade,2);
            ui.Words(name,x-w*.5f+10,y-1,w-16,28,mine?21:18,actor?Ink:mine||star?Sun:White);
            if(warning) {
                int verb=game.Actor==i?game.Verb:game.PartnerVerb;
                string sign=verb==7?dashKey:verb==8?slamKey:"!";
                ui.Words(sign,x+w/2-2,y-16,38,55,sign=="!"?42:31,Sun,TextAnchor.MiddleCenter,3);
            }
        }

        readonly int[] lastChorus=new int[Roster.Cheers.Length];

        void ClearReactions()
        {
            System.Array.Clear(cueAnchors,0,cueAnchors.Length);
            for(int i=0;i<lastChorus.Length;i++) lastChorus[i]=-Frame.CheerTicks;
        }

        // A single chime for the group, including when several reports arrive
        // in a burst or an extra player joins a pair that's already ringing.
        void Chime(int cue,Chorus group,float tick)
        {
            int index=cue-1;
            if(group.Started-lastChorus[index]<Frame.CheerTicks) return;
            lastChorus[index]=group.Started;
            if(menu || tick-group.Started>=5) return;
            float sum=0;
            for(int j=0;j<game.Count;j++) if((group.Members&(1<<j))!=0) sum+=spots[j].x;
            Tone(FirstChime+index,.57f,1,PanAt(sum/group.Count));
        }

        static int ChorusPaper(int cue) => cue==1?0xffdf3f:cue==2?0xffb7b9:cue==3?0x80ffe3:0xd5bbff;
        void ChorusMark(Rect space,bool right,int count)
        {
            bool small=space.width<=116;
            float w=small?34:space.width*.305f,h=small?22:space.height*.315f;
            float x=right?space.xMax-w-1:space.x+1,y=space.y+2;
            ui.Box(x,y,w,h,Ink,6);
            ui.Words(count==2?"2명":count==3?"3명":"4명",x+2,y-1,w-4,h,small?17:19,White);
        }

        // A shared shout gets one caption. Every other speaker gets a
        // little face, readable without matching its colour to the leader.
        void EchoFace(Vector2 p,float size,int cue)
        {
            float u=size/52;
            Vector2 At(float x,float y) => p+new Vector2(x*u,y*u);
            void Pen(float x,float y,float endX,float endY,float width=4) =>
                ui.Line(At(x,y),At(endX,endY),width*u,Ink);
            if(cue==1 || cue==3) {
                ui.Oval(p.x,p.y+6*u,19*u,14*u,Ink);
                ui.Oval(p.x,p.y+9*u,12*u,5*u,0xff717b);
            }
            for(int side=-1;side<=1;side+=2) {
                float x=side*9;
                if(cue==1) {
                    Pen(13*side,-12,6*side,-6);
                    Pen(6*side,-6,14*side,-4);
                } else if(cue==2) {
                    Pen(14*side,-5,5*side,-11);
                    ui.Oval(p.x+x*u,p.y,5*u,7*u,Ink);
                    ui.Oval(p.x+13*side*u,p.y+6*u,5*u,10*u,0x297dd2);
                } else if(cue==3) {
                    Pen(x,-14,x,-2,5);
                    Pen(x-6,-8,x+6,-8,5);
                    ui.Oval(p.x+x*u,p.y-8*u,4*u,4*u,White);
                } else {
                    Pen(14*side,-11,4*side,-6);
                    ui.Oval(p.x+x*u,p.y-2*u,5*u,6*u,Ink);
                    ui.Oval(p.x+13*side*u,p.y+4*u,6*u,4*u,0xfd78ac);
                }
            }
            if(cue==2) {
                Pen(-6,10,0,6);
                Pen(0,6,6,10);
            } else if(cue==4) {
                ui.Oval(p.x,p.y+8*u,17*u,10*u,Ink);
                ui.Oval(p.x,p.y+7*u,12*u,3*u,White);
            }
        }

        void Reaction(int i,float tick)
        {
            var f=game.Players[i];
            float age=tick-f.CheerAt;
            if(f.Cheer==0 || age<0 || age>=Frame.CheerTicks) return;
            var tag=nameplates[i];
            float x=tag.center.x;
            ref var cue=ref cueAnchors[i];
            int side=cue.Side!=0?cue.Side:x<800?1:-1;
            var group=Chorus.Read(game,f.Cheer,tick);
            bool echo=group.Count>=2 && group.Leader!=i;
            var prior=cue.Relative;
            prior.position+=spots[i];
            var space=labelSpace.Speech(tag,side,echo,prior);
            var pos=space.center;
            cue.Side=labelSpace.Kind;
            cue.At=f.CheerAt;
            cue.Relative=new Rect(space.position-spots[i],space.size);
            bool together=group.Count>=2;
            if(together && group.Leader==i) Chime(f.Cheer,group,tick);
            float pop=together?tick-group.Started:age;
            // Keep the count even in the tight row by the lower rail.
            bool small=space.width<=116;
            bool shout=together && !small;
            float grow=feedback==0?1:1+(small?.04f:.12f)*Hop(pop/4);
            float w=space.width*(small?.92f:shout?.79f:.85f)*grow,h=space.height*(small?.9f:.81f)*grow;
            var box=new Rect(pos.x-w*.5f,pos.y-h*.5f,w,h);
            balloons[i]=together?space:box;
            var target=new Vector2(Mathf.Clamp(pos.x,tag.xMin,tag.xMax),Mathf.Clamp(pos.y,tag.yMin,tag.yMax-8));
            var d=target-pos;
            float radius=2*Mathf.Sqrt(d.x*d.x/(w*w)+d.y*d.y/(h*h));
            var tail=pos+d*Mathf.Min(1,1.8f/radius);
            ui.Balloon(box.x,box.y,w,h,tail.x,tail.y,shout,together?ChorusPaper(f.Cheer):0xfffef8);
            if(echo) { EchoFace(pos,Mathf.Min(w,h),f.Cheer); return; }
            if(together) {
                ChorusMark(space,pos.x>=x,group.Count);
                if(small) pos+=new Vector2(pos.x>=x?-6:6,5);
            }
            float inner=together?.36f:.43f;
            ui.Words(Roster.Cheers[f.Cheer-1],pos.x-w*inner,pos.y-h*inner,w*2*inner,h*2*inner,36,Ink,
                lettering:lettering,rotation:pos.x>x?4:-4);
        }
    }
}

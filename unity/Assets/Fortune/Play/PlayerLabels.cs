using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        // Work in the same 1600 x 900 space as the HUD. Try the preferred
        // location, then slide to the nearest free interval in the same row.
        // Four speakers fit in fixed storage, even with every warning visible.
        sealed class LabelSpace
        {
            readonly Rect[] occupied=new Rect[20];
            int count,bodies;
            float width,height,minY;
            public Rect Best { get; private set; }
            public int Kind { get; private set; }
            public float Cost { get; private set; }

            public void Reset() { count=bodies=0; }
            public void Body(Rect r) { occupied[count++]=r; bodies++; }
            public void Block(Rect r) { occupied[count++]=r; }

            public void Start(float w,float h,float minimum=94)
            {
                width=w; height=h; minY=minimum; Cost=float.MaxValue;
            }

            // An available location near the name is better than moving it
            // across the ring. Keep text clear even if a sleeve is underneath.
            public void Offer(float x,float top,int kind,float cost,bool soft=false,float reach=1600)
            {
                if(cost>=Cost || top<minY || top+height>805) return;
                int first=soft?bodies:0;
                var test=new Rect(Mathf.Clamp(x,8,1592-width),top,width,height);
                float center=test.x;
                for(int dir=0;dir<=1;dir++) {
                    test.x=center;
                    // Every collision moves monotonically beyond that obstacle.
                    while(test.xMin>=8 && test.xMax<=1592 && Mathf.Abs(x-test.x)<=reach && cost+Mathf.Abs(x-test.x)<Cost) {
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

            public Rect Speech(Rect tag,int side)
            {
                // Stay alongside this exact tag. Use a smaller balloon near the
                // boundary before allowing it to cover part of the costume.
                for(int pass=0;pass<3;pass++) {
                    bool soft=pass==2;
                    Start(pass==0?168:116,pass==0?84:57,137);
                    float right=tag.xMax+6,left=tag.xMin-width-6;
                    float top=Mathf.Clamp(tag.center.y-height*.5f,143,805-height);
                    float mid=tag.center.x-width*.5f;
                    float slide=tag.width*.5f+width*.25f;
                    Offer(side>0?right:left,top,side,0,soft,8);
                    Offer(side<0?right:left,top,-side,13,soft,8);
                    Offer(mid,tag.yMin-height-7,0,22,soft,slide);
                    Offer(mid,tag.yMax+7,0,35,soft,slide);
                    if(Cost>40) {
                        float rise=height*.5f;
                        Offer(right,top-rise,1,42,soft,12);
                        Offer(left,top-rise,-1,42,soft,12);
                        Offer(right,top+rise,1,43,soft,12);
                        Offer(left,top+rise,-1,43,soft,12);
                    }
                    // Near the broadcast at the back of the arena a wide
                    // warning may squeeze the speaker diagonally downwards.
                    if(pass==0 && Cost<float.MaxValue && (Best.center-tag.center).sqrMagnitude>240*240) continue;
                    if(Cost<float.MaxValue) break;
                }
                if(Cost==float.MaxValue) {
                    // Several tags can surround the same point during a shove.
                    Start(102,48,137);
                    for(int step=-5;step<=5;step++)
                        Offer(tag.center.x-51,tag.center.y-24+step*31,0,Mathf.Abs(step)*31,true);
                }
                return Take(tag.center.x,tag.y);
            }

            public Rect Take(float center,float top)
            {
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
        readonly int[] lastCueAt=new int[4],lastCueSide=new int[4];

        void PlayerLabels(bool chainVisible,float tick)
        {
            labelSpace.Reset();
            for(int i=0;i<game.Count;i++) {
                var p=spots[i];
                float size=sizes[i];
                labelSpace.Body(new Rect(p.x-size*.36f,p.y-lifts[i]-size*.89f,size*.72f,size*.88f));
            }
            var boss=cast[BossSlot];
            labelSpace.Body(new Rect(boss.Ground.x-boss.Size*.46f,boss.Ground.y-boss.Lift-boss.Size*.87f,
                boss.Size*.92f,boss.Size*.87f));
            labelSpace.Block(new Rect(0,0,338,142));
            labelSpace.Block(new Rect(1102,0,498,165));
            labelSpace.Block(new Rect(1380,0,220,189));
            if(chainVisible || Replay) labelSpace.Block(new Rect(430,0,732,151));
            if(numberRect.width>0) labelSpace.Block(numberRect);
            for(int i=0;i<game.Count;i++) {
                Tag(i);
                balloons[i]=default;
            }
            if(!Replay) for(int i=0;i<game.Count;i++) Reaction(i,tick);
        }

        void Tag(int i)
        {
            var p=spots[i];
            int shade=Colors[game.Players[i].Hero];
            bool away=network && !room.Seats[i].Online;
            bool star=!Replay && game.Favorite==i;
            bool warning=!Replay && game.Spotlight && (game.Actor==i || game.Partner==i) && game.TargetAt-game.PhaseTicks>6;
            string name=PlayerCaption(i,away,star);
            float w=Mathf.Clamp(26+name.Length*16,65,223);
            float left=p.x-w*.5f-5;
            float pad=warning?13:4;
            float crown=p.y-sizes[i]*.92f-lifts[i];
            float above=crown-46-pad;
            float below=Mathf.Min(p.y+11,805-(pad+48));
            labelSpace.Start(w+(warning?44:10),pad+48);
            labelSpace.Offer(left,above,1,0);
            if(labelSpace.Cost>0) {
                labelSpace.Offer(left,below,2,36);
                if(labelSpace.Cost>67) {
                    labelSpace.Offer(left,above-51,1,67);
                    labelSpace.Offer(left,below+48,2,89);
                    labelSpace.Offer(left,above,1,100,true);
                    labelSpace.Offer(left,below,2,129,true);
                }
            }
            var plate=nameplates[i]=labelSpace.Take(p.x,above);
            float x=plate.x+5+w*.5f,y=plate.y+pad;
            bool under=labelSpace.Kind==2;
            float pin=Mathf.Clamp(p.x,x-w*.5f+11,x+w*.5f-11);
            if(Mathf.Abs(pin-p.x)>4 || (!under && crown-y>55) || (under && y>p.y+31)) {
                var start=new Vector2(pin,under?y+2:y+27);
                var end=new Vector2(p.x,under?p.y+5:crown);
                ui.Line(start,end,7,Ink);
                ui.Line(start,end,3,shade);
            }
            if(!under) {
                ui.Pointer(pin,y+43,25,17,Ink);
                ui.Pointer(pin,y+39,16,11,shade);
            }
            ui.Box(x-w*.5f,y,w,29,Ink,6,.93f);
            ui.Box(x-w*.5f+6,y+4,4,21,shade,2);
            ui.Words(name,x-w*.5f+10,y-1,w-16,28,18,i==me||star?Sun:White);
            if(warning) {
                int verb=game.Actor==i?game.Verb:game.PartnerVerb;
                string sign=verb==7?dashKey:verb==8?slamKey:"!";
                ui.Words(sign,x+w/2-2,y-16,38,55,sign=="!"?42:31,Sun,TextAnchor.MiddleCenter,3);
            }
        }

        readonly int[] lastChorus=new int[Roster.Cheers.Length];

        void ClearReactions()
        {
            System.Array.Clear(lastCueSide,0,lastCueSide.Length);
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
            float w=space.width*.305f,h=space.height*.315f;
            float x=right?space.xMax-w-1:space.x+1,y=space.y+2;
            ui.Box(x,y,w,h,Ink,6);
            ui.Words(count==2?"2명":count==3?"3명":"4명",x+2,y-1,w-4,h,19,White);
        }

        void Reaction(int i,float tick)
        {
            var f=game.Players[i];
            float age=tick-f.CheerAt;
            if(f.Cheer==0 || age<0 || age>=Frame.CheerTicks) return;
            var tag=nameplates[i];
            float x=tag.center.x;
            int side=lastCueAt[i]==f.CheerAt && lastCueSide[i]!=0?lastCueSide[i]:x<800?1:-1;
            var space=labelSpace.Speech(tag,side);
            var pos=space.center;
            lastCueSide[i]=labelSpace.Kind;
            lastCueAt[i]=f.CheerAt;
            var group=Chorus.Read(game,f.Cheer,tick);
            bool together=group.Count>=2;
            if(together && group.Leader==i) Chime(f.Cheer,group,tick);
            float pop=together?tick-group.Started:age;
            float grow=feedback==0?1:1+.12f*Hop(pop/4);
            float w=space.width*(together?.79f:.85f)*grow,h=space.height*.81f*grow;
            var box=new Rect(pos.x-w*.5f,pos.y-h*.5f,w,h);
            balloons[i]=together?space:box;
            var target=new Vector2(Mathf.Clamp(pos.x,tag.xMin,tag.xMax),Mathf.Clamp(pos.y,tag.yMin,tag.yMax-8));
            var d=target-pos;
            float radius=2*Mathf.Sqrt(d.x*d.x/(w*w)+d.y*d.y/(h*h));
            var tail=pos+d*Mathf.Min(1,1.8f/radius);
            ui.Balloon(box.x,box.y,w,h,tail.x,tail.y,together,together?ChorusPaper(f.Cheer):0xfffef8);
            if(together) ChorusMark(space,pos.x>=x,group.Count);
            float inner=together?.36f:.43f;
            ui.Words(Roster.Cheers[f.Cheer-1],pos.x-w*inner,pos.y-h*inner,w*2*inner,h*2*inner,36,Ink,
                lettering:lettering,rotation:pos.x>x?4:-4);
        }
    }
}

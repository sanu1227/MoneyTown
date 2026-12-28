using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Sillyeok
{
    // 1600x900 design surface. Retained graphics are pooled; no object churn when a hit expires.
    public sealed partial class Board
    {
        readonly RectTransform paper;
        readonly Font font;
        readonly Dictionary<string,Texture2D> textures=new Dictionary<string,Texture2D>();
        readonly Dictionary<string,Vector2Int> boundsByName=new Dictionary<string,Vector2Int>();
        // Keep the render order local to each group. When a burst of sand fades,
        // labels and health bars in later groups stay in the same places in the pool.
        sealed class Group
        {
            public readonly RectTransform Root;
            public readonly List<InkShape> Plates=new List<InkShape>();
            public readonly List<SparkShow> Sparks=new List<SparkShow>();
            public readonly List<RawImage> Drawings=new List<RawImage>();
            public readonly List<RawImage> Stickers=new List<RawImage>();
            public readonly List<Text> Labels=new List<Text>();
            public readonly List<Outline> Borders=new List<Outline>();
            public int ShapeCount,SparkCount,ImageCount,StickerCount,TextCount,Order;

            public Group(RectTransform parent)
            {
                Root=new GameObject("Layer",typeof(RectTransform)).GetComponent<RectTransform>();
                Root.SetParent(parent,false);
                Root.anchorMin=Vector2.zero;
                Root.anchorMax=Vector2.one;
                Root.sizeDelta=Vector2.zero;
            }

            public void Reset() => ShapeCount=SparkCount=ImageCount=StickerCount=TextCount=Order=0;
            public void End()
            {
                Hide(Plates,ShapeCount);
                Hide(Sparks,SparkCount);
                Hide(Drawings,ImageCount);
                Hide(Stickers,StickerCount);
                Hide(Labels,TextCount);
            }
        }
        readonly List<Group> groups=new List<Group>(6);
        Group active;
        int used;
        public float Scale {get; private set;}
        public Vector2 ArenaOffset {get;set;}
        public const int Ink=0x13132a, Milk=0xfff6df, Aqua=0x67f5ec, Sun=0xffdb36, White=0xffffff,
            Chili=0xf12e49, Indigo=0x25245b, Slate=0xb5c6ea;
        public static readonly int[] Colors={0xff3a45,0x2787ff,0xffbc00,0xbe54ff};

        readonly bool fixedSize;
        public Board(Transform parent,FestivalGame game,Camera printCamera=null)
        {
            fixedSize=printCamera!=null;
            for(int i=0;i<game.atlas.Length;i++) {
                var t=game.atlas[i];
                textures.Add(t.name,t);
                var size=game.visiblePixels?.Length==game.atlas.Length?game.visiblePixels[i]:new Vector2Int(t.width,t.height);
                if(size.x<=0 || size.y<=0 || t.width-size.x<0 || t.height-size.y<0 ||
                    t.width-size.x>=4 || t.height-size.y>=4)
                    throw new InvalidOperationException(t.name+" · 그림 표시 범위 오류");
                boundsByName.Add(t.name,size);
            }
            font=Resources.Load<Font>("KoreanFont");
            if(!font) throw new InvalidOperationException("KoreanFont missing");
            var canvas=new GameObject("파도랜드",typeof(Canvas)).GetComponent<Canvas>();
            canvas.transform.SetParent(parent,false);
            canvas.renderMode=RenderMode.ScreenSpaceCamera;
            canvas.worldCamera=fixedSize?printCamera:Camera.main;
            canvas.planeDistance=1;
            paper=new GameObject("16x9",typeof(RectTransform),typeof(RectMask2D)).GetComponent<RectTransform>();
            paper.SetParent(canvas.transform,false);
            paper.sizeDelta=new Vector2(1600,900);
            Resize();
        }

        public void Resize()
        {
            float next=fixedSize?1:Mathf.Min(Screen.width/1600f,Screen.height/900f);
            if(Scale==next) return;
            if(!fixedSize) ParkCamera.Configure(Camera.main);
            Scale=next;
            paper.localScale=Vector3.one*Scale;
        }
        public Vector2 Pointer()
        {
            Vector3 pos=Input.mousePosition;
            return new Vector2(800+(pos.x-Screen.width*.5f)/Scale,450-(pos.y-Screen.height*.5f)/Scale);
        }
        public void Begin()
        {
            Resize();
            ResetStage();
            ArenaOffset=Vector2.zero;
            flight=null;
            used=0;
            NextGroup();
        }
        public void NextGroup()
        {
            if(used==groups.Count) groups.Add(new Group(paper));
            active=groups[used++];
            active.Reset();
        }
        public void End()
        {
            for(int i=0;i<groups.Count;i++) {
                if(i>=used) groups[i].Reset();
                groups[i].End();
            }
        }
        static void Hide<T>(List<T> list,int start) where T:Graphic
        {
            // A pool has a contiguous enabled prefix. Stop at the first spare.
            for(int i=start;i<list.Count && list[i].enabled;i++) list[i].enabled=false;
        }
        T Take<T>(List<T> list, ref int index,float x,float y,float w,float h,int rgb,float alpha,float rotation) where T:Graphic
        {
            if(index==list.Count) {
                var g=new GameObject(typeof(T).Name,typeof(RectTransform),typeof(CanvasRenderer),typeof(T)).GetComponent<T>();
                g.transform.SetParent(active.Root,false);
                g.raycastTarget=false;
                g.rectTransform.anchorMin=g.rectTransform.anchorMax=Vector2.up;
                list.Add(g);
                if(g is Text t) {
                    t.supportRichText=false;
                    t.horizontalOverflow=HorizontalWrapMode.Wrap;
                    t.verticalOverflow=VerticalWrapMode.Truncate;
                    t.resizeTextForBestFit=true;
                    t.resizeTextMinSize=10;
                    var outline=t.gameObject.AddComponent<Outline>();
                    outline.effectColor=new Color32(15,10,32,255);
                    active.Borders.Add(outline);
                }
            }
            T graphic=list[index++];
            var rt=graphic.rectTransform;
            if(!graphic.enabled) graphic.enabled=true;
            if(rt.GetSiblingIndex()!=active.Order) rt.SetSiblingIndex(active.Order);
            active.Order++;
            var size=new Vector2(w,h);
            if(rt.sizeDelta!=size) rt.sizeDelta=size;
            var pos=new Vector2(x+w/2+ArenaOffset.x,-y-h/2-ArenaOffset.y);
            if(rt.anchoredPosition!=pos) rt.anchoredPosition=pos;
            var angle=Quaternion.Euler(0,0,rotation);
            if(rt.localRotation!=angle) rt.localRotation=angle;
            graphic.color=new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,(byte)Mathf.RoundToInt(255*Mathf.Clamp01(alpha)));
            return graphic;
        }

        public void Box(float x,float y,float w,float h,int c,float skew=0,float opacity=1,float rotation=0)
        {
            if(w<.1f || h<.1f) return;
            Take(active.Plates,ref active.ShapeCount,x,y,w,h,c,opacity,rotation).Set(0,skew);
        }
        public void Badge(float x,float y,float w,float h,int color,float slant=15)
        {
            Box(x+2,y+5,w,h,Ink,slant);
            Box(x,y,w,h,Ink,slant);
            Box(x+4,y+4,w-8,h-8,color,slant);
        }
        public void Oval(float cx,float cy,float w,float h,int c,float line=0,float opacity=1)
        {
            Take(active.Plates,ref active.ShapeCount,cx-w/2,cy-h/2,w,h,c,opacity,0).Set(1,line);
        }
        public void Pointer(float x,float y,float w,float h,int c,bool up=false)
        {
            Take(active.Plates,ref active.ShapeCount,x-w/2,up?y:y-h,w,h,c,1,up?180:0).Set(2,0);
        }
        public void Line(Vector2 a,Vector2 b,float width,int c,float opacity=1)
        {
            Vector2 d=b-a;
            Box((a.x+b.x-d.magnitude)/2,(a.y+b.y-width)/2,d.magnitude+1,width,c,0,opacity,-Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg);
        }
        internal InkShape Prize(float time)
        {
            var shape=Take(active.Plates,ref active.ShapeCount,380,163,156,234,Sun,1,0);
            shape.Prize(time);
            return shape;
        }

#if FESTIVAL_PROBE
        internal Text LastDropText => active.Labels[active.TextCount-1];
        // Only inspect live labels in the strip below the objective. A
        // matching floating value or a receipt is not a headline.
        internal bool HasStrikeText(string value)
        {
            for(int i=0;i<used;i++) {
                var group=groups[i];
                for(int j=0;j<group.TextCount;j++) {
                    var t=group.Labels[j];
                    Vector2 p=t.rectTransform.anchoredPosition;
                    if(p.x<350 || p.x>1195 || p.y> -87 || p.y< -190 || !t.isActiveAndEnabled || t.color.a<.5f) continue;
                    int index=t.text.IndexOf(value,StringComparison.Ordinal);
                    if(index<0) continue;
                    int end=index+value.Length;
                    if(end<t.text.Length && char.IsDigit(t.text[end])) continue;
                    if(t.cachedTextGenerator.characterCountVisible>=end) return true;
                }
            }
            return false;
        }
        internal bool LastActorMatches(string sheet,int cell,bool flip)
        {
            var actual=active.Drawings[active.ImageCount-1];
            var tex=textures[sheet];
            var bounds=PoseFrame.At(sheet,cell);
            var uv=actual.uvRect;
            return actual.texture==tex &&
                Mathf.Abs(uv.x*tex.width-(flip?bounds.Right:bounds.Left))<.01f &&
                Mathf.Abs(uv.y*tex.height-(tex.height-bounds.Bottom))<.01f &&
                Mathf.Abs(uv.width*tex.width-(flip?-1:1)*(bounds.Right-bounds.Left))<.01f &&
                Mathf.Abs(uv.height*tex.height-(bounds.Bottom-bounds.Top))<.01f;
        }
        internal float ActorClearance(bool outlined)
        {
            var image=outlined && StreetInkReady?active.Stickers[active.StickerCount-1]:active.Drawings[active.ImageCount-1];
            var rt=image.rectTransform;
            var r=rt.rect;
            float space=800;
            for(int corner=0;corner<4;corner++) {
                var point=new Vector3((corner&1)==0?r.xMin:r.xMax,corner<2?r.yMin:r.yMax);
                float x=rt.anchoredPosition.x+(rt.localRotation*point).x;
                space=Mathf.Min(space,Mathf.Min(x,1600-x));
            }
            return space;
        }
#endif
        internal void FootLight(float x,float y,float width,float height,float opacity)
        {
            Take(active.Plates,ref active.ShapeCount,x-width/2,y-height,width,height,0xfff5b2,opacity,0).Set(23,0);
        }
        internal void Surf(float centre,float time,float lift)
        {
            Take(active.Plates,ref active.ShapeCount,135,centre-93,1330,186,White,1,0).Surf(time,lift);
        }
        internal void MoveStamp(int id,float x,float y,float size,float tilt=0,float opacity=1)
        {
            if((uint)id>=RivalInkData.Count) return;
            Take(active.Plates,ref active.ShapeCount,x-size/2,y-size/2,size,size,White,opacity,tilt).Set(30,id);
        }
        internal void RepairUnit(int machine,float x,float y,float size,float tilt=0,float opacity=1)
        {
            if((uint)machine>=NightCatalog.Machine.Length) return;
            Take(active.Plates,ref active.ShapeCount,x-size/2,y-size/2,size,size,White,opacity,tilt).Set(35,machine);
        }
        internal void KickBoot(int id,float x,float y,float size,float tilt=0,float opacity=1)
        {
            if((uint)id>=NightKick.Count) return;
            Take(active.Plates,ref active.ShapeCount,x-size/2,y-size/2,size,size,White,opacity,tilt).Set(33,id);
        }
        internal void Globe(float x,float y,float size,float tilt)
        {
            Take(active.Plates,ref active.ShapeCount,x-size/2,y-size/2,size,size,White,1,tilt).Set(34,0);
        }
        internal void SkyBall(bool moon,float x,float y,float size,float tilt,float opacity)
        {
            Take(active.Plates,ref active.ShapeCount,x-size/2,y-size/2,size,size,White,opacity,tilt).Set(32,moon?1:0);
        }
        internal void CourtBall(int id,float x,float y,float size,float tilt=0,float opacity=1,float squeeze=0)
        {
            if((uint)id>=NightDodge.Count) return;
            float sx=size*(1+squeeze),sy=size*(1-squeeze);
            Take(active.Plates,ref active.ShapeCount,x-sx/2,y-sy/2,sx,sy,White,opacity,tilt).Set(31,id);
        }
        internal void SodaCup(int id,float x,float y,float size,float pop=0,float tilt=0,float opacity=1)
        {
            Take(active.Plates,ref active.ShapeCount,x-size/2,y-size/2,size,size,White,opacity,tilt)
                .Set(29,id*128+Mathf.RoundToInt(Mathf.Clamp01(pop)*100));
        }
        internal void RescueRing(int id,float x,float y,float size,float pop=0,float tilt=0,float opacity=1,bool showWeapon=true)
        {
            if(!showWeapon) id+=NightRescue.Count;
            Take(active.Plates,ref active.ShapeCount,x-size/2,y-size/2,size,size,White,opacity,tilt)
                .Set(28,id*128+Mathf.RoundToInt(Mathf.Clamp01(pop)*100));
        }
        internal void ParadeIcon(int id,float x,float y,float size,float lift=0,float tilt=0,float opacity=1)
        {
            Take(active.Plates,ref active.ShapeCount,x-size/2,y-size/2,size,size,White,opacity,tilt)
                .Set(26,id*128+Mathf.RoundToInt(Mathf.Clamp01(lift)*100));
        }
        internal void LuckyBag(int id,float x,float y,float size,float open=0,float tilt=0,float opacity=1)
        {
            Take(active.Plates,ref active.ShapeCount,x-size/2,y-size/2,size,size,White,opacity,tilt)
                .Set(25,id*128+Mathf.RoundToInt(Mathf.Clamp01(open)*100));
        }
        internal void Clapper(int id,float x,float y,float size,float open=0,float tilt=0,float opacity=1)
        {
            Take(active.Plates,ref active.ShapeCount,x-size/2,y-size/2,size,size,White,opacity,tilt)
                .Set(24,id*128+Mathf.RoundToInt(Mathf.Clamp01(open)*100));
        }
        internal void TapeIcon(int result,float x,float y,float size,float alpha=1,float rotation=0)
        {
            Take(active.Plates,ref active.ShapeCount,x-size/2,y-size/2,size,size,White,alpha,rotation).Set(22,result);
        }
        internal void ChanceIcon(int index,float x,float y,float size)
        {
            Take(active.Plates,ref active.ShapeCount,x-size/2,y-size/2,size,size,White,1,0).Set(21,index);
        }
        internal void RouteSign(RouteStamp state,float x,float y)
        {
            Take(active.Plates,ref active.ShapeCount,x-32,y-24,64,48,White,1,0).Set(20,(int)state);
        }
        internal void FloorMark(FloorSignal signal,float x,float y,float width)
        {
            float h=width*.35f;
            Take(active.Plates,ref active.ShapeCount,x-width*.5f,y-h*.5f,width,h,White,1,0).Set(19,(int)signal);
        }
        internal void StaffPhoto(int hero,float x,float y,float w,float h,bool chosen,bool empty=false)
        {
            Take(active.Plates,ref active.ShapeCount,x,y,w,h,White,1,0).Set(17,hero+(empty?4:chosen?8:0));
        }
        internal void StaffPin(int hero,float x,float y,float size,float angle=0)
        {
            Take(active.Plates,ref active.ShapeCount,x-size/2,y-size/2,size,size,White,1,angle).Set(18,hero);
        }

        internal void RidePass(int stage,float press)
        {
            const int x=62,y=10;
            Take(active.Plates,ref active.ShapeCount,x,y,DuoArt.PassWidth,DuoArt.PassHeight,White,1,0)
                .RidePass(stage,press);
            for(int i=0;i<3;i++) {
                int left=x+i*DuoArt.Pitch;
                int top=y+(i==stage?12:16);
                Words(DuoArt.StopNumbers[i],left+10,top,50,55,25,i==stage?Sun:i<stage?Aqua:Slate);
                Words(Roster.Streets[i],left+74,top,109,55,24,i<=stage?Ink:Slate);
            }
        }

        internal void TitleLights(float seconds,int feedback)
        {
            if(feedback<=0) return;
            bool full=feedback>1;
            Take(active.Plates,ref active.ShapeCount,0,0,1600,900,White,full?1f:.34f,0)
                .Set(11,full?Mathf.Repeat(seconds,8):.72f);
        }
        internal void Ruling(int verdict,Vector2 p,float scale,float phase,float tilt)
        {
            if(scale<=0) return;
            Take(active.Plates,ref active.ShapeCount,p.x-200,p.y-175,400,350,White,1,0)
                .Ruling(verdict,scale,phase,tilt);
        }
        internal void Foil(int ticket,float x,float y,float scale,float age)
        {
            Take(active.Plates,ref active.ShapeCount,x-150,y-150,300,300,White,1,0).Foil(ticket,scale,age);
        }
        internal void Midway(RideMotion motion,bool front=false)
        {
            Take(active.Plates,ref active.ShapeCount,-24,-13.5f,1648,927,White,1,0).Midway(motion,front);
        }

        internal void Lights(PierCue cue)
        {
            if(!cue.Visible) return;
            Take(active.Plates,ref active.ShapeCount,-24,-13.5f,1648,927,White,1,0).Lights(cue);
        }
        public void Crest(Vector2 p,float size,int kind,float angle=0,float opacity=1)
        {
            if((uint)kind>=Duo.Count || opacity<=0) return;
            Take(active.Plates,ref active.ShapeCount,p.x-size/2,p.y-size/2,size,size,White,opacity,angle).Set(9,kind);
        }
        internal void Seal(int id,Vector2 p,float size,float tilt=0,float opacity=1)
        {
            if(Technique.IsSeal(id)) Prop((ParkProp)((int)ParkProp.Mirror+id),p,size,size,tilt,opacity);
        }

        internal void Prop(ParkProp prop,Vector2 p,float width,float height,float angle=0,float opacity=1)
        {
            if(width<=0 || height<=0 || opacity<=0) return;
            Take(active.Plates,ref active.ShapeCount,p.x-width/2,p.y-height/2,width,height,White,opacity,angle).Set(9,(int)prop);
        }
        public void Star(Vector2 p,float size,float angle,float opacity)
        {
            Take(active.Plates,ref active.ShapeCount,p.x-size/2,p.y-size/2,size,size,Sun,opacity,angle).Set(8,0);
        }
        public void Dust(float tail,float ground,float side,float width,float height,float opacity)
        {
            if(width<4 || height<4 || opacity<=0) return;
            Take(active.Plates,ref active.ShapeCount,side<0?tail-width:tail,ground-height,width,height,Ink,opacity,0).Set(7,side);
        }
        internal void Contact(int style,Vector2 origin,Vector2 direction,float scale,float t,float alpha,bool front,Vector2 faceEdge,int verb)
        {
            if(t>=1 || scale<=0 || alpha<=0) return;
            float r=scale*220;
            Take(active.Plates,ref active.ShapeCount,origin.x-r,origin.y-r,2*r,2*r,White,alpha,0)
                .Contact(style,direction,t,front,faceEdge,verb);
        }

        internal void ToyBreak(MaterialHit kind,Vector2 p,float side,float t,bool splash,float alpha)
        {
            float r=splash?122:180;
            Take(active.Plates,ref active.ShapeCount,p.x-r,p.y-r,r*2,r*2,White,alpha,0)
                .ToyBreak(kind,side,t,splash);
        }

        internal void SplashFan(Vector2 point,Vector2 away,float size,float age,float alpha)
        {
            float r=Mathf.Min(134,size);
            float angle=-Mathf.Atan2(away.y,away.x)*Mathf.Rad2Deg;
            Take(active.Plates,ref active.ShapeCount,point.x-r,point.y-r,2*r,2*r,White,alpha,angle).Set(55,age);
        }

        internal void HitStub(float x,float y,int trim,float release,float angle,float opacity) =>
            Take(active.Plates,ref active.ShapeCount,x-68,y-38,136,76,White,opacity,angle)
                .HitStub(trim,release);

        internal void SplashStub(Vector2 point,float press,float fade) =>
            Take(active.Plates,ref active.ShapeCount,point.x-32.5f,point.y-26,65,52,White,fade,0)
                .Set(56,press);

        internal void Plunger(float phase) =>
            Take(active.Plates,ref active.ShapeCount,881,92,DuoArt.PlungerWidth,DuoArt.PlungerHeight,White,1,0)
                .Set(52,phase);

        internal void PropCue(Vector2 point,float scale,int hero,float side,float tilt,float t,float alpha,bool loose=false)
        {
            float r=80*scale;
            Take(active.Plates,ref active.ShapeCount,point.x-r,point.y-r,r*2,r*2,White,alpha,tilt)
                .PropCue(hero,side,t,loose);
        }

        internal void Skid(Vector2 point,float scale,float side,int tint,bool sparks,float life,float alpha)
        {
            if(alpha<=0 || scale<=0 || life>=1) return;
            float w=480*scale,h=192*scale;
            Take(active.Plates,ref active.ShapeCount,point.x-w*.5f,point.y-h*.5f,w,h,White,alpha,0)
                .Skid(side,tint,sparks,life);
        }

        internal void LandingPrint(int style,Vector2 p,float scale,float t,float alpha)
        {
            if(alpha<=0 || scale<=0 || t>=1) return;
            float half=380*scale;
            Take(active.Plates,ref active.ShapeCount,p.x-half,p.y-half,2*half,2*half,White,alpha,0)
                .LandingPrint(style,t);
        }

        internal void FullHeart(Vector2 center,float hop,float alpha)
        {
            Take(active.Plates,ref active.ShapeCount,center.x-32,center.y-44,64,88,White,alpha,0).Set(50,hop);
        }

        internal void Bumper(Vector2 center,float size,float side,float bounce,float gap,float alpha)
        {
            float r=size*.5f;
            Take(active.Plates,ref active.ShapeCount,center.x-r,center.y-r,size,size,White,alpha,0)
                .Bumper(side,bounce,gap);
        }

        internal void MistakeMark(Slip slip,Vector2 center,bool left,float size,float age,float alpha)
        {
            float r=size*.5f;
            Take(active.Plates,ref active.ShapeCount,center.x-r,center.y-r,size,size,White,alpha,0)
                .MistakeMark(slip,left,age);
        }

        internal void RivalMissile(MaterialHit material,Vector2 center,Vector2 heading,float size,float age,float alpha)
        {
            if(alpha<=0) return;
            float r=size*.5f;
            Take(active.Plates,ref active.ShapeCount,center.x-r,center.y-r,size,size,White,alpha,0)
                .Missile((int)material,heading,age);
        }

        internal void PressStrip(float x,float y,int holes,float seconds)
        {
            const float w=DuoArt.PressWidth,h=DuoArt.PressHeight;
            Take(active.Plates,ref active.ShapeCount,x-w/2,y-h/2,w,h,White,1,0).PressStrip(holes,seconds);
        }

        internal void TicketBorder(int stub,float age,int tint,float alpha)
        {
            if(alpha<=0) return;
            Take(active.Plates,ref active.ShapeCount,0,100,1600,620,White,alpha,0)
                .TicketBorder(stub,age,tint);
        }

        // Reserve the layer behind the actors now. Set its paths after the
        // damage number has found a free spot between the moving shoulders.
        internal InkShape ReserveTicket(Vector2 focus,float time)
        {
            const float span=DuoArt.SplitSize;
            float fade=1-Mathf.SmoothStep(0,1,(time-.54f)/.46f);
            return Take(active.Plates,ref active.ShapeCount,focus.x-span*.5f,focus.y-span*.5f,span,span,White,fade,0);
        }

        internal SparkShow ReserveSparks()
        {
            var graphic=Take(active.Sparks,ref active.SparkCount,-24,-13.5f,1648,927,White,1,0);
            if(paperShader && paperShader.isSupported) {
                if(neonPaper==null) neonPaper=new Material(paperShader);
                graphic.material=neonPaper;
            }
            return graphic;
        }

        internal void LastStrike(Vector2 focus,float progress,int style)
        {
            if(progress>=1) return;
            Take(active.Plates,ref active.ShapeCount,-24,-13.5f,1648,927,Ink,1-progress,0)
                .FinalPrint(new Vector2(focus.x-800,450-focus.y),progress,style);
        }
        public void Rays(Vector2 focus,float progress,float opacity)
        {
            if(opacity<=0 || progress>=1) return;
            Take(active.Plates,ref active.ShapeCount,-24,-13.5f,1648,927,Ink,opacity,0)
                .Rays(new Vector2(focus.x-800,450-focus.y),progress);
        }
        // Only the flight pass participates. Keep foot dust, scenery and
        // the separate impact burst intact when a line crosses a number.
        Group flight;
        int firstTrail,endTrail;
        public void StartTrail()
        {
            flight=active;
            firstTrail=endTrail=active.ShapeCount;
        }
        public void EndTrail() => endTrail=active.ShapeCount;
#if FESTIVAL_PROBE
        internal int CheckTrails(VertexHelper mesh,List<UIVertex> vertices)
        {
            int result=0;
            if(flight!=null) for(int i=firstTrail;i<endTrail;i++)
                result|=flight.Plates[i].CheckLettering(mesh,vertices);
            return result;
        }
#endif
        public void ProtectNumber(Rect label)
        {
            if(flight==null) return;
            for(int i=firstTrail;i<endTrail;i++) flight.Plates[i].LeaveSpace(label,ArenaOffset);
        }

        public void Stroke(Vector2 a,Vector2 bend,Vector2 b,float width,int c,float opacity=1)
        {
            if(width<=.05f || opacity<=0 || (b-a).sqrMagnitude<1) return;
            var min=Vector2.Min(a,Vector2.Min(bend,b))-Vector2.one*width;
            var max=Vector2.Max(a,Vector2.Max(bend,b))+Vector2.one*width;
            var center=(min+max)*.5f;
            var shape=Take(active.Plates,ref active.ShapeCount,min.x,min.y,max.x-min.x,max.y-min.y,c,opacity,0);
            Vector2 Local(Vector2 p) => new Vector2(p.x-center.x,center.y-p.y);
            shape.Brush(Local(a),Local(bend),Local(b),width);
        }
        public void Words(string value,float x,float y,float w,float h,int size,int rgb=White,
            TextAnchor anchor=TextAnchor.MiddleCenter,int border=0,float opacity=1,bool bold=true,
            Font lettering=null,float rotation=0)
        {
            if(string.IsNullOrEmpty(value)) return;
            var text=Take(active.Labels,ref active.TextCount,x,y,w,h,rgb,opacity,rotation);
            // Labels are shared between scenes. Reset typography even when the previous line was a shout.
            text.font=lettering?lettering:font;
            text.lineSpacing=lettering ? .86f : 1f;
            text.fontStyle=bold && !lettering?FontStyle.Bold:FontStyle.Normal;
            text.fontSize=size;
            text.resizeTextMaxSize=size;
            text.alignment=anchor;
            var edge=active.Borders[active.TextCount-1];
            edge.enabled=border!=0;
            if(border!=0) edge.effectDistance=new Vector2(border,-border);
            if(text.text!=value) text.text=value;
        }
        public void Balloon(float x,float y,float w,float h,float tailX,float tailY,bool shout=false,int paper=0xfffef8)
        {
            var shape=Take(active.Plates,ref active.ShapeCount,x,y,w,h,0x211b1a,1,0);
            shape.Balloon(new Vector2(tailX-x-w/2,y+h/2-tailY),shout,paper);
        }
        public void Print(Texture2D image,float x,float y,float w,float h)
        {
            var rect=Take(active.Drawings,ref active.ImageCount,x,y,w,h,White,1,0);
            rect.texture=image;
            rect.uvRect=new Rect(0,0,1,1);
        }
        // The importer's alignment extends only the right and bottom edges.
        // Pixel-based sprite frames already divide by the full texture size.
        internal Rect ContentUV(string name,Rect uv)
        {
            var t=textures[name];
            var size=boundsByName[name];
            float u=(float)size.x/t.width,v=(float)size.y/t.height;
            return new Rect(uv.x*u,1-(1-uv.y)*v,uv.width*u,uv.height*v);
        }

        public void Panorama(string name,float progress,float x=-24,float y=-13.5f,float w=1648,float h=927)
        {
            var art=textures[name];
            var image=Take(active.Drawings,ref active.ImageCount,x,y,w,h,White,1,0);
            var content=boundsByName[name];
            float visible=Mathf.Min(1,w*content.y/(h*content.x));
            image.texture=art;
            image.uvRect=ContentUV(name,new Rect(Mathf.Clamp01(progress)*(1-visible),0,visible,1));
        }

        public void Art(string name,int cell,float x,float y,float width,float height,
            bool flip=false,float opacity=1,float rotation=0,int tint=White)
        {
            var image=Take(active.Drawings,ref active.ImageCount,x,y,width,height,tint,opacity,rotation);
            var atlas=textures[name];
            image.texture=atlas;
            int count=name=="Keepsakes"?3:2;
            float unit=1f/count;
            Rect uv=cell<0?new Rect(0,0,1,1):new Rect(cell%count*unit,(count-1-cell/count)*unit,unit,unit);
            if(flip) { uv.x+=uv.width; uv.width=-uv.width; }
            image.uvRect=ContentUV(name,uv);
        }

        // Keep a narrow inset so adjacent strips never bleed into a postcard.
        public void Postcard(string sheet,int index,float x,float y,float width,float height)
        {
            var image=Take(active.Drawings,ref active.ImageCount,x,y,width,height,White,1,0);
            image.texture=textures[sheet];
            const float margin=.005f, side=.5f-2*margin;
            image.uvRect=ContentUV(sheet,new Rect((index%2)*.5f+margin,(1-index/2)*.5f+margin,side,side));
        }

        // Only small street sprites need separation from the painted road.
        // This pool never hands a custom material to a portrait or a boss.
        readonly Shader streetInk=Resources.Load<Shader>("StreetInk");
        public bool StreetInkReady => streetInk!=null && streetInk.isSupported;
        static readonly int CellBounds=Shader.PropertyToID("_Bounds");
        static readonly int StrokeSize=Shader.PropertyToID("_Reach");
        static readonly int StrokeColor=Shader.PropertyToID("_Ink");

        public void Release()
        {
            ReleaseStage();
            foreach(var g in groups)
                foreach(var image in g.Stickers)
                    if(image!=null && image.material!=image.defaultMaterial)
                        UnityEngine.Object.Destroy(image.material);
        }

        void Print(Texture2D atlas,Rect uv,float x,float y,float w,float h,int tint,float opacity,
            float rotation,float rim,bool mine=false)
        {
            if(rim<=0 || !StreetInkReady) {
                var image=Take(active.Drawings,ref active.ImageCount,x,y,w,h,tint,opacity,rotation);
                image.texture=atlas;
                image.uvRect=uv;
                if(LightingCast && lampPower>0 && StreetInkReady) LightBody(image,uv,x,y,w,h,rotation);
                return;
            }
            const float pad=5;
            var sprite=Take(active.Stickers,ref active.StickerCount,x-pad,y-pad,w+2*pad,h+2*pad,tint,opacity,rotation);
            float u=uv.width/w,v=uv.height/h;
            sprite.texture=atlas;
            sprite.uvRect=new Rect(uv.x-u*pad,uv.y-v*pad,uv.width+2*u*pad,uv.height+2*v*pad);
            if(sprite.material==sprite.defaultMaterial) sprite.material=new Material(streetInk);
            var material=sprite.material;
            material.SetVector(CellBounds,new Vector4(Mathf.Min(uv.x,uv.xMax),Mathf.Min(uv.y,uv.yMax),
                Mathf.Max(uv.x,uv.xMax),Mathf.Max(uv.y,uv.yMax)));
            material.SetVector(StrokeSize,new Vector4(rim*Mathf.Abs(u),rim*Mathf.Abs(v),0,0));
            material.SetColor(StrokeColor,mine?new Color32(255,222,62,255):new Color32(255,250,225,239));
            ApplyLamp(material,uv,x,y,w,h,rotation);
        }

        // Preserve the already animated base of a toy as it braces or nods.
        internal static Vector2 BaseOffset(float height,float rotation,float baseLean)
        {
            float before=rotation*Mathf.Deg2Rad,after=(rotation+baseLean)*Mathf.Deg2Rad;
            return new Vector2(Mathf.Sin(before)-Mathf.Sin(after),
                Mathf.Cos(before)-Mathf.Cos(after))*(height*.5f);
        }

        public void Rival(int id,float centerX,float bottom,float width,float height,
            bool flip=false,float opacity=1,float rotation=0,int tint=White,float rim=0,float baseLean=0)
        {
            var atlas=textures[NightCast.Sheets[id/20]];
            var bounds=NightCast.Pixels(id);
            float scale=Mathf.Min(width/bounds.width,height/bounds.height);
            float w=bounds.width*scale,h=bounds.height*scale;
            if(baseLean!=0) {
                var shift=BaseOffset(h,rotation,baseLean);
                centerX+=shift.x;
                bottom+=shift.y;
                rotation+=baseLean;
            }
            var uv=new Rect((flip?bounds.xMax:bounds.x)/atlas.width,
                1-bounds.yMax/atlas.height,(flip?-1:1)*bounds.width/atlas.width,bounds.height/atlas.height);
            Print(atlas,uv,centerX-w*.5f,bottom-h,w,h,tint,opacity,rotation,rim);
        }

        public void Item(int id,float cx,float cy,float size,float opacity=1,float angle=0,int tint=White)
        {
            if(NightRecipe.Is(id)) {
                int recipe=id-NightRecipe.Start;
                float dx=size*.185f,dy=size*.145f;
                // Keep the ingredients readable from the original skill illustrations.
                Item(NightRecipe.First(recipe),cx-dx,cy-dy,size*.73f,opacity,angle-13,tint);
                Item(NightRecipe.Second(recipe),cx+dx,cy+dy,size*.74f,opacity,angle+11,tint);
                return;
            }
            var atlas=textures[NightItems.Sheets[NightItems.Sheet(id)]];
            var r=NightItems.Pixels(id);
            float scale=size/Mathf.Max(r.width,r.height);
            float w=r.width*scale,h=r.height*scale;
            var image=Take(active.Drawings,ref active.ImageCount,cx-w*.5f,cy-h*.5f,w,h,tint,opacity,angle);
            image.texture=atlas;
            const float source=NightItems.SourceSide;
            image.uvRect=new Rect(r.x/source,1-r.yMax/source,r.width/source,r.height/source);
        }

        // Use the transparent seams in the original sheet. The checkered
        // flag extends to x=497, but the express nose reaches back to x=482.
        // Split only those two cells and rotate about the combined center.
        internal void Tram(int id,float cx,float cy,float side,float tilt=0,float opacity=1)
        {
            void Piece(float left,float top,float right,float bottom,float center,float extent)
            {
                float factor=side/extent,w=(right-left)*factor,h=(bottom-top)*factor;
                var offset=new Vector2((left+right)*.5f-center,(id<3?256:768)-(top+bottom)*.5f)*factor;
                var delta=Quaternion.Euler(0,0,tilt)*offset;
                var uv=new Rect(left/1536,(1024-bottom)/1024,(right-left)/1536,(bottom-top)/1024);
                Print(textures["Transfers"],uv,cx+delta.x-w*.5f,cy-delta.y-h*.5f,w,h,White,opacity,tilt,0);
            }
            switch(id) {
                case 0: Piece(8,0,518,512,264,512); break;
                case 1: Piece(518,0,1012,512,765,512); break;
                case 2: Piece(1012,0,1536,512,1274,524); break;
                case 3: Piece(0,512,524,726,241,520); Piece(0,726,474,1024,241,520); break;
                case 4: Piece(524,512,1028,726,752,554); Piece(474,726,1028,1024,752,554); break;
                case 5: Piece(1028,512,1536,1024,1279,512); break;
            }
        }

        internal void BoothImage(int id,float cx,float cy,float side,float tilt,float opacity)
        {
            // All gutters are transparent. Center the horizontal seam in
            // the empty space between the kiosk and the dartboard.
            int height=id<3?522:502;
            float factor=side/Mathf.Max(512,height),w=512*factor,h=height*factor;
            var uv=new Rect(id%3/3f,id<3?502/1024f:0,1f/3,height/1024f);
            Print(textures["Booths"],uv,cx-w*.5f,cy-h*.5f,w,h,White,opacity,tilt,0);
        }

        public void DetourIcon(int sign,float cx,float cy,float side,float tilt=0,float opacity=1)
        {
            // Real transparent gap at 505 px, just above the gauge's red sparks.
            int height=sign<3?505:519;
            float k=side/Mathf.Max(512,height),w=k*512,h=k*height;
            var uv=new Rect(sign%3/3f,sign<3?519/1024f:0,1f/3,height/1024f);
            Print(textures["Detours"],uv,cx-w*.5f,cy-h*.5f,w,h,White,opacity,tilt,0);
        }

        public void HabitPin(int kind,float cx,float cy,float side,float tilt=0,float opacity=1)
        {
            var uv=new Rect(kind%3/3f,kind<3?.5f:0,1f/3,.5f);
            Print(textures["Habits"],uv,cx-side*.5f,cy-side*.5f,side,side,White,opacity,tilt,0);
        }

        // The poodle leans into the nominal 512px boundary. Use the actual
        // transparent gutters. A square on screen must not stretch the face.
        public void Visitor(int guest,float x,float y,float side,float tilt=0,float opacity=1)
        {
            int column=guest%3;
            float left=column==0?0:column==1?496:1020;
            float right=column==0?496:column==1?1020:1536;
            float width=right-left, height=guest<3?509:515;
            var uv=new Rect(left/1536,guest<3?515/1024f:0,width/1536,height/1024);
            float scale=side/Mathf.Max(width,height);
            float w=width*scale,h=height*scale;
            Print(textures["Visitors"],uv,x+(side-w)*.5f,y+(side-h)*.5f,w,h,White,opacity,tilt,0);
        }

        public void Portrait(bool happy,int hero,float x,float y,float side,bool flip)
        {
            string name=happy?"GroupWin":"GroupLoss";
            if(hero>=2) {
                Art(name,hero,x,y,side,side,flip);
                return;
            }
            // Haena's hair reaches left above Gunwoo's wide shoulders.
            // The split follows the gap in the ink without resizing either face.
            const int cell=PoseFrame.Cell;
            var sheet=textures[name];
            float unit=side/cell;
            void Band(int top,int bottom,int seam)
            {
                int left=hero==0?0:seam,right=hero==0?seam:cell*2;
                int start=flip?(hero+1)*cell-right:left-hero*cell;
                var image=Take(active.Drawings,ref active.ImageCount,x+start*unit,y+top*unit,
                    (right-left)*unit,(bottom-top)*unit,White,1,0);
                image.texture=sheet;
                image.uvRect=new Rect((float)(flip?right:left)/sheet.width,1-(float)bottom/sheet.height,
                    (float)(flip?left-right:right-left)/sheet.width,(float)(bottom-top)/sheet.height);
            }
            Band(0,PoseFrame.Shoulders,PoseFrame.HairSplit);
            Band(PoseFrame.Shoulders,cell,PoseFrame.ShoulderSplit);
        }

        // Clip to the lower part of the existing employee pose. The rental
        // shell overlaps the seam so even the widest suits keep their feet.
        public void CostumeFeet(int hero,float cx,float feet,float size,bool left,float tilt,int tint,bool mine)
        {
            const int pose=0;
            string name=PoseFrame.CrewSheet(hero,pose);
            bool flip=hero==3?!left:left;
            var frame=PoseFrame.At(name,PoseFrame.CrewCell(hero,pose));
            var atlas=textures[name];
            float top=frame.Ground-.255f*PoseFrame.Cell;
            float w=frame.Right-frame.Left,h=frame.Bottom-top,unit=size/PoseFrame.Cell;
            var uv=new Rect((float)(flip?frame.Right:frame.Left)/atlas.width,
                1-(float)frame.Bottom/atlas.height,(flip?-w:w)/atlas.width,h/atlas.height);
            Print(atlas,uv,cx-w*unit*.5f,feet-(frame.Ground-top)*unit,w*unit,h*unit,tint,1,tilt,2,mine);
        }

        public void Crew(int hero,int pose,float cx,float feet,float size,bool left=false,float lift=0,
            float tilt=0,int tint=White,float opacity=1,float rim=0,bool mine=false)
        {
            string sheet=PoseFrame.CrewSheet(hero,pose);
            bool flip=PoseFrame.CrewFlip(hero,pose,left);
            Actor(sheet,PoseFrame.CrewCell(hero,pose),cx,feet,size,flip,lift,tilt,tint,opacity,rim,mine);
        }

        static Rect FrameUV(PoseFrame frame,Texture2D atlas,bool flip) =>
            new Rect((float)(flip?frame.Right:frame.Left)/atlas.width,
                1-(float)frame.Bottom/atlas.height,(flip?-1f:1f)*(frame.Right-frame.Left)/atlas.width,
                (float)(frame.Bottom-frame.Top)/atlas.height);

        public void Actor(string name,int cell,float cx,float feet,float size,bool flip=false,float lift=0,
            float tilt=0,int tint=White,float opacity=1,float rim=0,bool mine=false)
        {
            var frame=PoseFrame.At(name,cell);
            var atlas=textures[name];
            float w=frame.Right-frame.Left,h=frame.Bottom-frame.Top;
            float unit=size/PoseFrame.Cell;
            var uv=FrameUV(frame,atlas,flip);
            Print(atlas,uv,cx-w*unit*.5f,feet-lift-(frame.Ground-frame.Top)*unit,
                w*unit,h*unit,tint,opacity,tilt,rim,mine);
        }
        public void Backdrop()
        {
            Art("GrandPrize",-1,0,0,1600,900);
            Box(0,0,1600,900,0x14143b,0,.81f);
        }
    }
}

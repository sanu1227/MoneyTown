using UnityEngine;
using B=Sillyeok.NightBand;
using static Sillyeok.Board;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        static void BandItem(Board b,Vector2 at,float size,int level,int face,float alpha)
        {
            float k=size/100f;
            void Disc(float x,float y,float w,float h,int c) =>
                b.Oval(at.x+k*x,at.y+k*y,k*w,k*h,c,0,alpha);
            void Box(float x,float y,float w,float h,int c) =>
                b.Box(at.x+k*x,at.y+k*y,k*w,k*h,c,0,alpha);
            if(level==B.Inferno && face==B.Cake) {
                // A small frosted sponge with a single candle. The silhouette
                // also reads when the receipt is printed without its pop-up.
                Disc(0,29,104,35,Ink); Disc(0,26,94,27,White);
                Box(-42,-4,84,33,Ink); Disc(0,23,84,31,Ink);
                Box(-37,-4,74,26,0xd84455); Disc(0,20,74,26,0xfbac38);
                Disc(0,12,74,22,0xf75169); Disc(0,7,74,21,Milk);
                Disc(0,-4,84,34,Ink); Disc(0,-5,75,26,Milk);
                for(int i=-1;i<=1;i++) {
                    Disc(i*23,5+(i==0?3:0),14,i==0?24:13,Milk);
                    Disc(i*24,-6,12,12,0xd21c4d);
                    Disc(i*24-2,-8,4,4,White);
                }
                Box(-7,-34,14,30,Ink); Box(-3,-30,6,23,Aqua);
                Disc(0,-43,18,24,Ink); Disc(0,-43,11,16,Sun); Disc(0,-40,6,9,White);
            } else if(level==B.Late) {
                // The foreman reaches over with a yellow hard hat.
                Disc(0,0,85,77,Ink); Disc(0,-1,75,66,Sun);
                Disc(-24,-8,12,23,Milk); Box(-8,-43,20,49,Ink); Box(-4,-38,12,44,0xff8a20);
                Box(-51,5,102,23,Ink); Box(-46,9,92,13,Sun); Box(-41,18,82,4,0xf99112);
                Box(-10,-11,23,24,White); Box(-3,-9,8,20,0x00926a); Box(-8,-3,18,8,0x00926a);
            } else if(level==B.Inferno && face>B.Blast) {
                b.Prop(ParkProp.Kernel,at,size*.95f,size*.92f,-7,alpha);
                for(int i=0;i<5;i++) {
                    float angle=i*1.26f;
                    Disc(47*Mathf.Cos(angle),46*Mathf.Sin(angle),10,12,i%2==0?Chili:Aqua);
                }
            } else {
                var p=level==B.Picnic?ParkProp.Apple:level==B.Stroll?ParkProp.Lightning:
                    level==B.Overnight?ParkProp.Hearts:ParkProp.Gift;
                b.Prop(p,at,size,size,-8,alpha);
            }
        }
        void BandPatch(int unit,float x,float y,float width,float fade)
        {
            var n=Trip;
            if(!n.OnDuty || n.Band.Unit!=unit) return;
            bool off=n.Band.Used && Present>=n.Band.At+HitBeat.Flight;
            int level=game.Turn.Level;
            float dir=x<800?-1:1;
            var p=new Vector2(x+dir*width*.42f,y-width*.45f);
            int color=off?Slate:BandColors[level];
            float size=Mathf.Clamp(width*.43f,42,55);
            float wave=feedback==0?0:Mathf.Sin(Present*.24f);
            float alpha=off?.55f*fade:fade;
            ui.Line(p+new Vector2(-size*.24f,5),p+new Vector2(-size*.32f,size*.61f+wave*2),size*.31f,Ink,alpha);
            ui.Line(p+new Vector2(size*.13f,5),p+new Vector2(size*.25f,size*.59f+wave*2),size*.33f,Ink,alpha);
            ui.Line(p+new Vector2(-size*.24f,5),p+new Vector2(-size*.31f,size*.57f+wave*2),size*.16f,Chili,alpha);
            ui.Line(p+new Vector2(size*.13f,5),p+new Vector2(size*.24f,size*.55f+wave*2),size*.18f,Chili,alpha);
            ui.Oval(p.x,p.y,size,size,Ink,0,alpha);
            ui.Oval(p.x,p.y,size-7,size-7,color,0,alpha);
            if(!off) BandItem(ui,p,size*.7f,level,0,alpha);
            else ui.Words("끝",p.x-18,p.y-18,36,35,18,Ink,opacity:fade);
            ReserveSign(p.x,p.y,size,size+8);
        }

        void BandForecast()
        {
            int level=game.Turn.Level;
            var n=Trip;
            if(!n.OnDuty) return;
            bool hot=Area("turnBands",95,697,1410,67);
            int color=BandColors[level];
            ui.Badge(95,697,1410,67,hot?color:Ink,12);
            ui.Box(104,704,270,53,hot?Ink:color,8);
            ui.Words("F4   "+Shift.Names[level]+"  ·  "+B.Jobs[level],110,702,262,56,21,hot?color:Ink);
            ui.Words(StreetTarget(n.Band.Unit)+"   /   "+(level==B.Inferno?
                "폭탄 192 · 꽃가루 63 · 완치 1   /   폭탄은 최대 체력 25% 감소, 최소 1":B.Orders[level]),
                391,699,1088,60,23,hot?Ink:Milk);
        }

        void BandHint()
        {
            int level=game.Turn.Level,color=BandColors[level];
            bool hot=Area("turnBands",408,149,787,45);
            ui.Box(408,149,787,45,hot?Sun:Ink,8,.97f);
            ui.Words("F4   "+StreetTarget(Trip.Band.Unit)+" 완장   /   "+B.Rules[level],417,148,770,45,21,hot?Ink:color);
        }

        Vector2 GuardPoint(Figure guard,Figure recipient,float amount,float diameter)
        {
            // Leave the keys and the three small damage stubs above the
            // foreman. Carry the helmet or heart over to the protected head.
            float inward=guard.Ground.x<800?1:-1;
            float side=guard.Ground.x<recipient.Ground.x?1:-1;
            if(Mathf.Abs(guard.Ground.x-recipient.Ground.x)<145) side=inward;
            var start=guard.Chest+new Vector2(side*(guard.Size*.53f+diameter*.5f+9),-guard.Size*.45f);
            var band=Trip.Band;
            // A self-save already starts at its destination. Crossing the
            // foreman's own key would make the heart switch sides mid-hit.
            if(band.Unit==band.To) amount=1;
            bool marked=(Trip.Marks&(1<<band.To))!=0;
            var head=recipient.Chest-Vector2.up*(recipient.Size*.61f+diameter*.5f+(marked?54:8));
            var desired=Vector2.Lerp(start,head,amount);
            desired.y-=4*amount*(1-amount)*66;
            KeepStreetClear(true);
            labelSpace.Start(diameter,diameter,Replay?244:201);
            labelSpace.Nearest(desired,GaugeLimit);
            var safe=labelSpace.Take(desired.x,desired.y-diameter*.5f);
#if FESTIVAL_PROBE
            guardStamp=safe;
            guardCorrection=safe.center-desired;
#endif
            return safe.center;
        }

        void BandBurst()
        {
#if FESTIVAL_PROBE
            guardStamp=default;
#endif
            if(!Trip.OnDuty || !Trip.Band.Used) return;
            var b=Trip.Band;
            float age=Present-b.At-HitBeat.Flight;
            if(age<0 || age>=18) return;
            int level=game.Turn.Level,color=BandColors[level];
            bool helped=B.Guards(level);
            var actor=cast[BossSlot+b.Unit]; var other=cast[BossSlot+b.To];
            Vector2 origin=actor.Chest;
            float move=feedback==0?0:Smooth((age-1)/10);
            Vector2 arriving;
            float fade=1-Smooth((age-12)/6);
            if(feedback!=0) {
                int bits=feedback==1?4:11;
                for(int i=0;i<bits;i++) {
                    float theta=i*6.2832f/bits+b.Unit;
                    var v=new Vector2(Mathf.Cos(theta),Mathf.Sin(theta));
                    float dist=39+age*(4+i%3);
                    var p=origin+v*dist+Vector2.up*(-9*age+.75f*age*age);
                    ui.Line(p,p+v*12,6,i%3==0?White:i%3==1?color:Sun,fade*.95f);
                }
            }
            float r;
            if(helped) {
                r=48+(feedback==2?19*Mathf.Sin(Mathf.Clamp01(age/12)*Mathf.PI):0);
                arriving=GuardPoint(actor,other,feedback==2?move:1,r+14);
            } else {
                r=feedback==0?60:59+39*Mathf.Sin(Mathf.Clamp01(age/12)*Mathf.PI);
                var goal=new Vector2(level==B.Stroll?242:115,773);
                arriving=Vector2.Lerp(origin,goal,move);
                arriving.y-=4*move*(1-move)*178;
                // The travelling stamp expands as it crosses the marked units.
                // Ease underneath their keys before the two silhouettes touch.
                float half=(r+14)*.5f;
                for(int i=0;i<keyCount;i++) {
                    var key=roadSigns[i];
                    float gap=Mathf.Abs(arriving.x-key.center.x)-key.width*.5f-half;
                    if(gap>=36 || arriving.y+half<key.yMin-12) continue;
                    float floor=key.yMax+half+5;
                    if(arriving.y<floor) arriving.y=Mathf.Lerp(floor,arriving.y,Smooth(gap/36));
                }
            }
            ui.Oval(arriving.x,arriving.y,r+14,r+14,Ink,0,.92f*fade);
            ui.Oval(arriving.x,arriving.y,r+7,r+7,color,0,fade);
            BandItem(ui,arriving,r*.86f,level,b.Face,fade);
            ReserveSign(arriving.x,arriving.y,r+14,r+14);
            if(helped && feedback!=0 && age<10)
                ui.Oval(other.Chest.x,other.Chest.y,other.Size+24+age*4,other.Size+31+age*4,color,6,1-age/10);
        }

        bool BandBanner(HitBeat beat)
        {
            if(!Trip.OnDuty || !Trip.Band.Used || beat.Hit==null) return false;
            var b=Trip.Band; int level=game.Turn.Level;
            if(!b.Matches(beat.Hit) || !beat.Landed || !Replay && beat.Age>14) return false;
            int color=BandColors[level];
            if(Replay && beat.Age>=5) {
                ui.Box(510,239,572,55,Ink,9,.96f);
                ui.Words(B.Outcome(level,b.Face)+"    /    "+BandEffectText(level,b),522,238,550,54,23,color);
                return true;
            }
            ui.Badge(410,88,777,68,Ink,10);
            ui.Box(420,94,243,55,color,7);
            ui.Words(B.Outcome(level,b.Face),426,92,232,56,25,Ink);
            // The shift badge replaces HitHeadline. Keep its guard result
            // and the total from the other targets in the same banner.
            int spill=B.Guards(level) && beat.Hit.To<0?Trip.Pack.Trail[beat.Index].Spill:0;
            ui.Words(BandEffectText(level,b),674,91,spill==0?481:288,57,27,White);
            if(spill!=0) {
                string total=(NightCatalog.Bits(spill)+1)+"마리   총 "+Plus(beat.Hit.Delta);
                ui.Words(total,966,91,200,57,25,Sun);
#if FESTIVAL_PROBE
                bandSpread=ui.LastDropText;
#endif
            }
            return true;
        }
    }
}

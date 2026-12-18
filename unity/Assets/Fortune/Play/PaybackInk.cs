using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        // The two tickets are spent when the first actual hit is shown.
        // A room snapshot can arrive while the source is still in flight.
        int VisibleReturns(HitBeat beat)
        {
            int mask=game.Repaid;
            if(!beat.Landed && game.Cause==Technique.Payback)
                mask&=~Technique.PaybackKind(beat.Hit);
            return mask;
        }

        void PaybackTitle(HitBeat beat)
        {
            int used=VisibleReturns(beat);
            ui.Words("되갚기",41,18,90,55,24,Sun);
            for(int i=0;i<2;i++) {
                int kind=i==0?Technique.ReturnDamage:Technique.ReturnHeal;
                bool spent=(used&kind)!=0;
                float x=135+81*i;
                int dye=i==0?0xff8d79:0x91ffc6;
                ui.Box(x,28,79,36,spent?Indigo:dye,8);
                ui.Words(i==0?"오발":"회복",x,26,79,39,20,spent?Slate:Ink);
                if(spent) ui.Box(x+8,45,63,3,dye,rotation:13);
            }
        }

        // A double-headed hand drum with a painted return arrow. The two
        // clappers spin freely. Its position gives no hint of the next target.
        Rect drumRect;
        Vector2 drumAt;
        int drumStep=-100,drumRoll=-1;

        Vector2 ReturnHand(Figure source,float t)
        {
            float side=source.Ground.x>800?-1:1;
            float height=feedback>0?Hop(t):.5f;
            var p=source.Chest+new Vector2(side*(source.Size*.43f+40),-6-height*28);
            return new Vector2(Mathf.Clamp(p.x,63,1537),Mathf.Clamp(p.y,202,749));
        }

        bool RecentDrum(int roll) => drumRoll==roll && game.Now>=drumStep && game.Now-drumStep<=8;

        // Place the waiting drum beside the injured player or the general
        // after the previous amount, names and cheers have claimed their space.
        void HoldReturn(HitBeat beat,float wind)
        {
            if(Replay || game.Cause!=Technique.Payback || !beat.Landed || beat.Age<4) return;
            var source=Body(game.Actor);
            float t=1-Mathf.Clamp01(wind/Technique.Windup(Technique.Payback,false));
            var p=ReturnHand(source,t);
            bool same=RecentDrum(game.Roll);
            float right=source.Chest.x+source.Size*.43f-13;
            float left=source.Chest.x-source.Size*.43f-95;
            float y=p.y-54;
            bool preferLeft=source.Ground.x>800;
            if(same) preferLeft=drumAt.x<source.Chest.x;
            else if(numberRect.width>0) preferLeft=numberRect.center.x>=source.Chest.x;
            labelSpace.Start(108,108,142);
            for(int row=0;row<5;row++) {
                float top=y+(row%2==0?-1:1)*((row+1)/2)*62;
                float cost=row*24;
                labelSpace.Offer(preferLeft?left:right,top,0,cost);
                labelSpace.Offer(preferLeft?right:left,top,0,cost+(same?85:14));
            }
            if(labelSpace.Cost==float.MaxValue) labelSpace.Offer(p.x-54,y,0,0,true);
            if(labelSpace.Cost==float.MaxValue) return;
            drumRect=labelSpace.Best;
            drumAt=drumRect.center;
            drumStep=game.Now;
            drumRoll=game.Roll;
            ReturnDrum(drumAt,game.Healing,t,.78f+.22f*Smooth(3*t));
        }

        void ReturnDrum(Vector2 p,bool medicine,float t,float scale)
        {
            int rim=medicine?0x0a826e:0xb21137;
            int color=medicine?0x84ffcd:0xff7861;
            float angle=feedback>0?Mathf.PI*(.22f+2.15f*t):.36f;
            var arm=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*scale;
            Vector2 Pt(float x,float y) => p+new Vector2(x,y)*scale;
            void Bead(Vector2 at,float w,int dye) => ui.Oval(at.x,at.y,w*scale,w*scale,dye);
            for(int sign=-1;sign<=1;sign+=2) {
                var tip=p+arm*(sign*44);
                var elbow=p+arm*(sign*28)-Behind(arm)*(sign*10);
                ui.Stroke(p,elbow,tip,7*scale,Ink);
                ui.Stroke(p,elbow,tip,3*scale,Sun);
                Bead(tip,16,Ink);
                Bead(tip,10,color);
            }
            Bead(p,68,Ink);
            Bead(p,61,rim);
            Bead(Pt(0,-2),52,Sun);
            Bead(Pt(0,-2),45,Ink);
            Bead(Pt(0,-2),40,Milk);
            var turn=Pt(5,-10);
            ui.Stroke(Pt(-10,10),Pt(20,10),turn,6*scale,rim);
            ui.Box(p.x-8*scale,p.y-13*scale,16*scale,6*scale,rim);
            for(int sign=-1;sign<=1;sign+=2)
                ui.Box(p.x-15*scale,p.y+(-13+sign*4)*scale,13*scale,6*scale,rim,rotation:-sign*42);
        }

        void SendReturn(HitBeat beat,Figure source,Vector2 target)
        {
            float t=beat.FlightProgress;
            var from=!beat.Recap && RecentDrum(beat.Hit.Root)?drumAt:ReturnHand(source,1);
            var end=Vector2.Lerp(from,target,t);
            if(feedback>0) {
                float arc=Mathf.Min(108,Mathf.Max(0,Mathf.Min(from.y,target.y)-148));
                end.y-=arc*Hop(t);
                float u=Mathf.Max(0,t-.30f);
                var tail=Vector2.Lerp(from,target,u);
                tail.y-=arc*Hop(u);
                var mid=Vector2.Lerp(from,target,(u+t)*.5f);
                mid.y-=arc*(Hop((u+t)*.5f)+(t-u)*(t-u));
                ui.Stroke(tail,mid,end,15,Ink,.81f);
                ui.Stroke(tail,mid,end,10,beat.Damaging?0xff806c:0x8fffc0);
                ui.Stroke(tail,mid,end,4,Milk);
            }
            ReturnDrum(end,!beat.Damaging,1+t,1+.19f*Hop(t));
        }
    }
}

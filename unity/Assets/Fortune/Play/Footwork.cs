using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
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
        void SlamDust(Figure f,int hero,float t,float ink)
        {
            float drop=Smooth((t-.28f)/.29f);
            if(drop<=0) return;
            float rise=Mathf.Clamp01((t-.565f)/.435f);
            float side=f.Left?-1:1;
            var foot=f.Ground+new Vector2(side*f.Size*.23f,0);
            float streak=ink*(1-Smooth(rise*1.75f));
            if(streak>0) {
                var top=foot-new Vector2(side*.2f,1.29f-rise*.6f)*f.Size;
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

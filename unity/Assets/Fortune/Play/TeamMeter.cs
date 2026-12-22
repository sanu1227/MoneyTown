using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        // The colour trail follows health. Its symbol gets a fixed place
        // beside the number so neither crosses the other at half health.
        void MeterMark(float x,float y,float height,HitBeat beat,int delta,float fade)
        {
            float lift=feedback==2?Hop(beat.ContactAge/5):0;
            float half=(height-14)*.5f+4*lift;
            float center=y+height*.5f;
            var a=new Vector2(x-5,center+half);
            var b=new Vector2(x+5,center-half);
            ui.Line(a,b,10,Ink,fade);
            ui.Line(a,b,5,delta<0?Sun:White,fade);
            if(delta>0) {
                // Cross the slash to distinguish recovery without colour.
                var right=new Vector2(11+lift*3,3);
                var at=new Vector2(x,center);
                ui.Line(at-right,at+right,10,Ink,fade);
                ui.Line(at-right,at+right,5,White,fade);
                ui.Line(a,b,5,White,fade);
            } else if(feedback==2) {
                float split=5+lift*(beat.Heavy?9:5);
                ui.Line(b+new Vector2(split,0),b+new Vector2(split*.65f,9),4,Milk,fade);
                ui.Line(a-new Vector2(split,0),a-new Vector2(split*.65f,9),4,Milk,fade);
            }
        }

        // The simulation can already be preparing the next action. Let the
        // name and both seat marks follow the pair currently on screen.
        bool TeamMeter(HitBeat beat)
        {
            bool ready=beat.Charge==game.Capacity;
            bool linked=ready && visibleTurn.Actor>=0 && visibleTurn.Partner>=0 &&
                (visibleTurn.Preparing?game.Cause==Technique.Duet:!beat.Landed && beat.Hit?.Partner>=0);
#if FESTIVAL_PROBE
            shownMeterPair=-1;
            linkedSeats=0;
#endif
            if(ready) ui.Box(20,857,216,34,Sun,8);
            if(linked) {
                int pair=DuoId(visibleTurn.Actor,visibleTurn.Partner);
                ui.Crest(new Vector2(45,874),43,pair,-6);
                ui.Words(Duo.Name(pair),68,853,162,40,22,Ink);
#if FESTIVAL_PROBE
                shownMeterPair=pair;
                readyCaption=ui.LastDropText;
#endif
                return true;
            }
            ui.Words(ready?"자동 합동기":"합동기",26,855,ready?126:75,38,ready?21:19,
                ready?Ink:Aqua,ready?TextAnchor.MiddleCenter:Left);
#if FESTIVAL_PROBE
            readyCaption=ui.LastDropText;
#endif
            float start=ready?157:104;
            float step=(236-start)/game.Capacity;
            float pop=feedback==2 && beat.Caption?Hop(beat.ContactAge/5):0;
            for(int i=0;i<game.Capacity;i++) {
                bool on=i<beat.Charge;
                float rise=on && pop>0 && i>=beat.Hit.ChargeBefore?pop*(ready?3:5):0;
                float width=step-5;
                ui.Box(start+i*step,866-rise,width,16+rise*2,on?ready?Ink:Sun:Indigo,4);
                if(on && !ready) ui.Box(start+i*step+3,867-rise,width-4,4,Milk,1,.65f);
            }
            return false;
        }
    }
}

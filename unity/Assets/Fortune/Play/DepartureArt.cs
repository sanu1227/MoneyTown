using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        void BoardingTab(string key,string text,float x,float width,bool selected,int color)
        {
            bool active=Area(key,x,35,width,70);
            float y=active?32:35;
            if(active) ui.Box(x-5,y-5,width+10,83,Aqua,12);
            ui.Badge(x,y,width,70,selected?color:active?Milk:Ink,10);
            if(selected) {
                ui.Line(new Vector2(x+21,y+35),new Vector2(x+29,y+44),5,Ink);
                ui.Line(new Vector2(x+29,y+44),new Vector2(x+46,y+24),5,Ink);
            }
            float inset=selected?42:12;
            ui.Words(text,x+inset,y,width-11-inset,68,26,selected || active?Ink:Milk);
        }

        // The same bus collects tickets, hosts a broadcast or stamps a contract.
        // Keep its free glove in the same place so the prop reads in every mode.
        void DepartureArt(int accent)
        {
            string stage=waiverTour?"RefundDesk":specialShow?"Concert":"Daybreak";
            ui.Art(stage,-1,0,0,1600,900);
            ui.Box(0,0,1600,900,waiverTour?0x5b174e:specialShow?Ink:0x502348,0,specialShow?.25f:.15f);
            ui.Box(0,0,1600,10,accent);
            float time=feedback==0?0:Clock;
            float strength=feedback==2?1:feedback==1?.45f:0;
            float spring=strength*Mathf.Sin(time*3.1f);
            float bounce=7*spring;
            ui.Oval(1164,594,587-spring*12,73,Ink,0,.26f);
            ui.Art("Coach",-1,825,116+bounce,694,520,false,1,-2+spring);
            if(waiverTour) {
                ui.Box(777,490,166,89,Ink,9);
                ui.Box(781,494,158,81,Milk,8);
                ui.Box(794,514,61,7,Indigo,2);
                ui.Box(794,534,46,5,Indigo,1,.74f);
                float cycle=time%3.6f;
                float down=feedback==0?0:Smooth((cycle-2.55f)/.19f)*(1-Smooth((cycle-2.82f)/.27f));
                float ink=feedback==0?1:cycle<2.74f?1-Smooth((cycle-2.06f)/.3f):1;
                var seal=new Vector2(891,541);
                Seal(ui,seal,66,"접수",-12,ink);
                RubberStamp(ui,new Vector2(seal.x,Mathf.Lerp(392+bounce,491,down)),154,Berry);
            } else if(specialShow) {
                Microphone(869,333+bounce,1.12f,.35f+spring*.04f,true);
                for(int i=0;i<3;i++) {
                    float wide=64+i*12;
                    var a=new Vector2(864,330+bounce);
                    ui.Line(a+new Vector2(-49+i*25,-44),a+new Vector2(-wide+i*46,-57-i*7),6,i==1?Milk:Sun);
                }
            } else {
                ui.Prop(ParkProp.GoldenTicket,new Vector2(872,382+bounce),162,144,-13+spring*4);
                ui.Star(new Vector2(802,329+bounce),36+spring*5,6,1);
                ui.Star(new Vector2(934,304+bounce),24-spring*4,32,1);
            }
            ui.Balloon(792,143,320,112,1016,276,true);
            ui.Words(waiverTour?"여기 꾹!":specialShow?"생방송입니다!":"손님, 표는요?",
                805,148,290,88,42,Ink,lettering:lettering,rotation:3);

            void Run(int hero,int pose,float cx,float feet,float size,bool left)
            {
                float pulse=strength*Hop(Mathf.Clamp01(((time+hero*.12f)%3.3f)/.47f));
                ui.Oval(cx,feet+3,128-13*pulse,24,Ink,0,.33f);
                ui.Crew(hero,pose,cx,feet,size,left,pulse*17,0,White,1,1.6f);
            }
            Run(3,1,1438,793,201,true);
            Run(1,2,1250,815,212,true);
            Run(2,5,1076,793,199,false);
            Run(0,1,874,818,211,false);
        }
    }
}

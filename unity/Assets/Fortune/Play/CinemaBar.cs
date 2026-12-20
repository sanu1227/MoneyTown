using System;
using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        static readonly int[] SectionHue={Sun,0xff9789,Aqua,0xceaaff};

        void RememberReel()
        {
            int which=CurrentReel.Section;
            sections[which]=Array.IndexOf(SceneRack.Groups[which],reel);
            reelArea[(int)reel]=district;
        }

        void SwitchReel(Reel next)
        {
            reel=next;
            district=reelArea[(int)next];
            RememberReel();
            focus=0;
            ClearChoices(options);
        }

        bool SectionKey(Func<KeyCode,bool> down)
        {
            for(int i=0;i<SceneRack.Groups.Length;i++) {
                if(!down(KeyCode.Alpha1+i) && !down(KeyCode.Keypad1+i)) continue;
                Activate("turnFilmGroup"+i);
                return true;
            }
            return false;
        }

        void ReelBar()
        {
            int which=CurrentReel.Section,accent=SectionHue[which];
            ui.Words("사건 시연",45,15,210,65,44,Sun,Left);
            ui.Words("전체 "+TurnSample.Total+"편  ·  기록 제외",46,77,217,40,19,Milk,Left);
            for(int i=0;i<SceneRack.Titles.Length;i++) {
                float x=262+i*263;
                int tint=SectionHue[i];
                bool on=which==i,hot=Area("turnFilmGroup"+i,x,14,250,51);
                if(hot) ui.Box(x-5,10,260,60,White,9);
                ui.Badge(x,14,250,51,on?tint:Indigo,9);
                ui.Oval(x+30,40,33,33,on?Ink:tint);
                ui.Words((i+1).ToString(),x+8,18,44,41,21,on?tint:Ink);
                ui.Words(SceneRack.Titles[i],x+50,14,126,49,26,on?Ink:White);
                ui.Words(SceneRack.Totals[i]+"편",x+172,16,67,46,19,on?Ink:Slate);
            }
            var group=SceneRack.Groups[which];
            float step=1052f/group.Length;
            for(int i=0;i<group.Length;i++) {
                var part=SceneRack.Get(group[i]);
                float x=262+step*i,width=step-13;
                bool chosen=group[i]==reel,hot=Area(part.Id,x,72,width,51);
                if(hot) ui.Box(x-5,68,width+10,59,White,9);
                ui.Badge(x,72,width,51,chosen?Milk:Indigo,8);
                if(chosen) ui.Box(x+12,117,width-24,6,accent,1);
                float start=12;
                if(part.Key.Length!=0) {
                    float keyWidth=part.Key.Length>1?46:35;
                    ui.Box(x+12,81,keyWidth,33,chosen?Ink:0x141536,4);
                    ui.Words(part.Key,x+12,78,keyWidth,39,19,accent);
                    start+=keyWidth+4;
                }
                ui.Words(part.Title,x+start,72,width-start-45,46,group.Length>4?23:25,chosen?Ink:White);
                ui.Words(part.Count.ToString(),x+width-44,73,35,45,20,chosen?Indigo:Slate);
            }
            Button("turnFilmLuck","R   한 편 뽑기",1331,14,222,51,Aqua,23);
            Button("turnFilmBack","Esc   뒤로",1331,72,222,51,Milk,22);
        }
    }
}

using System;
using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        static readonly int[] SectionHue={Sun,0xff9789,Aqua,0xceaaff,0xa9ec71};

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
            Button("turnFilmFind","/    "+TurnSample.Total+"편 검색",44,73,199,49,Aqua,22);
            for(int i=0;i<SceneRack.Titles.Length;i++) {
                float x=262+i*210;
                int tint=SectionHue[i];
                bool on=which==i,hot=Area("turnFilmGroup"+i,x,14,199,51);
                if(hot) ui.Box(x-5,10,209,60,White,9);
                ui.Badge(x,14,199,51,on?tint:Indigo,9);
                ui.Oval(x+24,40,33,33,on?Ink:tint);
                ui.Words((i+1).ToString(),x+2,18,44,41,21,on?tint:Ink);
                ui.Words(SceneRack.Titles[i],x+45,14,92,49,23,on?Ink:White);
                ui.Words(SceneRack.Totals[i]+"편",x+138,16,53,46,18,on?Ink:Slate);
            }
            var group=SceneRack.Groups[which];
            float step=1052f/group.Length;
            for(int i=0;i<group.Length;i++) {
                var part=SceneRack.Get(group[i]);
                bool dense=group.Length>=6;
                float x=262+step*i,width=step-(dense?9:13);
                bool chosen=group[i]==reel,hot=Area(part.Id,x,72,width,51);
                if(hot) ui.Box(x-5,68,width+10,59,White,9);
                ui.Badge(x,72,width,51,chosen?Milk:Indigo,8);
                if(chosen) ui.Box(x+12,117,width-24,6,accent,1);
                float start=dense?8:12;
                if(part.Key.Length!=0) {
                    float keyWidth=part.Key.Length>1?(dense?39:46):dense?27:35;
                    ui.Box(x+start,81,keyWidth,33,chosen?Ink:0x141536,4);
                    ui.Words(part.Key,x+start,78,keyWidth,39,dense?17:19,accent);
                    start+=keyWidth+4;
                }
                if(group.Length>6) {
                    ui.Words(part.Title,x+start,72,width-start-5,46,21,chosen?Ink:White);
                    continue;
                }
                ui.Words(part.Title,x+start,72,width-start-(dense?35:45),46,dense?21:group.Length>4?23:25,chosen?Ink:White);
                ui.Words(part.Count.ToString(),x+width-(dense?36:44),73,dense?30:35,45,dense?17:20,chosen?Indigo:Slate);
            }
            Button("turnFilmLuck","R   한 편 뽑기",1331,14,222,51,Aqua,23);
            Button("turnFilmBack","Esc   뒤로",1331,72,222,51,Milk,22);
        }
    }
}

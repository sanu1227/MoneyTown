using System;
using UnityEngine;
using static Sillyeok.Board;
using C=Sillyeok.NightCatalog;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        // Preview one kit at a time. Selecting a player still opens the full sheet.
        void FinalBuilds()
        {
            var n=Trip;
            ui.Words(n.IsRehearsal?"연습 전용   /   기록과 보상은 남지 않아":"마지막 경기   /   12칸 모두 장착!",
                452,377,744,59,29,White,Left,2);
            ui.Words("가리켜 장비 보기  ·  눌러서 상세",1185,383,360,47,21,Aqua,Right,2);
            float step=1114f/game.Count;
            for(int i=0;i<game.Count;i++) {
                float x=444+i*step,w=step-12;
                var k=n.Kits[i];
                bool hot=Area("nightSeat"+i,x,443,w,294);
                Paper(x,443,w,294,hot?Sun:i==me?0xfff5ce:Milk,8);
                ui.Box(x+7,450,w-14,57,Ink,6);
                ui.Portrait(true,game.Players[i].Hero,x+12,448,60,i>1);
                string player=(i==me?"나 · ":"")+NameOf(i);
                bool ready=network && Readers.Ready(i);
                ui.Words(player,x+79,450,w-(ready?145:94),54,24,i==me?Sun:White,Left);
                if(ready) ui.Words("확인",x+w-65,451,54,52,18,Aqua);
                int focus=k.Form>=0?C.FormBase+k.Form:k.Items[1];
                string gear=HasMix?GearLine(k):k.Pieces>=2?C.Suit[k.Suit]+" "+k.Pieces+"세트":C.Family[k.Main]+"  ·  "+C.Family[k.Support];
                if(!hot) {
                    ItemIcon(focus,x+w*.5f,564,92,false,-6);
                    ui.Words(C.Label(focus),x+12,614,w-24,49,26,Berry);
                    ui.Words(gear,x+12,666,w-24,42,21,DeepSea);
                    continue;
                }
                ItemIcon(focus,x+w*.5f-83,556,70,false,-6);
                ui.Words(C.Label(focus),x+w*.5f-41,513,157,45,22,Berry,Left);
                ui.Words(gear,x+w*.5f-41,559,159,35,18,DeepSea,Left);
                float cell=Mathf.Min(50,(w-27)/6);
                for(int j=0;j<12;j++) {
                    float px=x+w*.5f+cell*(j%6-2.5f),py=632+49*(j/6);
                    ui.Box(px-cell*.48f,py-22,cell*.96f,44,White,3,.89f);
                    ui.Box(px-cell*.45f,py+20,cell*.90f,4,Tints[k.Items[j]/14]);
                    ItemIcon(k.Items[j],px,py-1,Mathf.Min(40,cell-3));
                }
            }
        }

        void TrialFinish()
        {
            var k=Trip.Kits[me];
            int seen=0;
            for(int j=0;j<12;j++) if(k.FiredSlot(j) || k.FormSlot==j && (k.Fired&NightKit.FormFlag)!=0) seen++;
            var form=k.Form>=0 && (k.Fired&NightKit.FormFlag)!=0;
            ui.Words("내 장비와 기술   "+seen+" / 12칸 발동",93,480,516,71,25,Ink);
            Dashes(88,555,536,Ink);
            string highlight=k.MixCount>0?GearLine(k)+"  "+k.MixCount+"회 발동":form?C.Form[k.Form]+" 발동":(k.Fired&NightKit.PairFlag)!=0?
                C.Suit[k.Suit]+" 세트 발동":C.Part[k.Items[1]]+"   /   "+C.Part[k.Items[10]];
            ui.Words(highlight,86,565,531,64,26,Berry);
            ui.Words("연습은 근무 수첩에 기록되지 않아.",90,633,518,60,22,DeepSea);
        }
    }
}

using System;
using UnityEngine;
using static Sillyeok.Board;
using C=Sillyeok.NightCatalog;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        const TextAnchor Left=TextAnchor.MiddleLeft, Right=TextAnchor.MiddleRight;
        const int Berry=0xc12550, DeepSea=0x095664, StampBlue=0x2943b1;
        internal static readonly int[] Tints={0xff6756,0x7de6fc,0xffbb56,0xfc6095,0xf65c4b,0xc197ff,0xffe457,0x9cebc2,
            0x74e9ab,0xfc94d4,0xffd739,0x65dcf0,0x90edff,0xff716d,0xeaa3ff,0xffad4a};
        static readonly string[] StationNames={"정문","물가","직원 구역","소등 점검","공연","퇴근길"};
        static string No(int number) => number.ToString("00");
        static string Plus(int v) => v>0?"+"+v:v.ToString();
        static string Arrival(int step) => (step/4+1)+"구역 "+(step%4==3?"보스전":"입장");
        static string Shorten(string text,int max=7) => text.Length>max?text.Substring(0,max-1)+"…":text;
        static string RuleName(int rule) => rule==MarketRule.Knot?"꼬인 끈":rule==MarketRule.Clinic?"사탕 두 배":"평소대로";
        void Paper(float x,float y,float w,float h,int color,float slope=12)
        {
            ui.Box(x+2,y+7,w,h,Ink,slope);
            ui.Box(x,y,w,h,Ink,slope);
            ui.Box(x+5,y+5,w-10,h-10,color,Mathf.Max(0,slope-1));
        }
        void Dashes(float x,float y,float width,int color,float alpha=.4f)
        {
            for(float d=0;d<width-8;d+=19) ui.Box(x+d,y,11,2,color,0,alpha);
        }
        void ItemIcon(int code,float cx,float cy,float size,bool dim=false,float angle=0)
        {
            if(code<0) return;
            float alpha=dim?.47f:1;
            int tint=dim?Slate:White;
            if(IsMachineCode(code)) ui.RepairUnit(NightTune.Is(code)?Trip.Machine:code-C.MachineBase,cx,cy,size,angle,alpha);
            else if(NightKick.Is(code)) ui.KickBoot(code-NightKick.Start,cx,cy,size,angle,alpha);
            else if(NightDodge.Is(code)) ui.CourtBall(code-NightDodge.Start,cx,cy,size,angle,alpha);
            else if(NightCharm.Is(code)) CharmPin(code-NightCharm.Start,cx,cy,size,angle,alpha);
            else if(NightFizz.Is(code)) ui.SodaCup(code-NightFizz.Start,cx,cy,size,0,angle,alpha);
            else if(NightRescue.Is(code)) ui.RescueRing(code-NightRescue.Start,cx,cy,size,0,angle,alpha);
            else if(NightBonus.Is(code)) ui.LuckyBag(code-NightBonus.Start,cx,cy,size,0,angle,alpha);
            else if(NightTransfer.Is(code)) ui.Tram(code-NightTransfer.Start+NightTransfer.Eject,cx,cy,size,angle,alpha);
            else if(code<C.SuitBase || NightRecipe.Is(code)) ui.Item(code,cx,cy,size,alpha,angle,tint);
            else if(code<C.MachineBase) {
                int head=(code-C.SuitBase)/2*14+9;
                bool three=(code-C.SuitBase)%2==1;
                ui.Item(head+1,cx-size*.13f,cy+size*.10f,size*.76f,alpha,angle-7,tint);
                ui.Item(head,cx+size*.19f,cy-size*.26f,size*.55f,alpha,angle+7,tint);
                if(three) ui.Item(head+2,cx+size*.24f,cy+size*.24f,size*.59f,alpha,angle+14,tint);
            }
        }
        void Departure()
        {
            int accent=waiverTour?0xffae74:specialShow?Aqua:Sun;
            DepartureArt(accent);

            bool guest=waiverTour || specialShow;
            Paper(44,59,706,homeExtras?774:632,Milk,14);
            const int y=96;
            ui.Words("모험",91,y,332,99,73,Ink,Left);
            ui.Words(waiverTour?"보스마다 새로운 규칙이 적용됩니다.":specialShow?"각 구역의 첫 전투와 보스전에 방송 사고가 일어납니다.":
                "여섯 구역을 지나 마지막 보스를 쓰러뜨리세요.",96,y+120,602,65,27,Ink,Left);
            ui.Words(guest?AdventureWarning:"난이도 랜덤",96,y+187,600,51,25,guest?Berry:Indigo,Left);
            Dashes(86,y+273,622,Ink);
            ui.Oval(55,y+273,30,30,Ink);
            ui.Oval(741,y+273,30,30,Ink);
            Button("nightSolo","솔로 플레이",84,y+321,300,89,Sun,31);
            Button("nightInvite","멀티 플레이",403,y+321,300,89,White,31);
            if(homeExtras) {
                Button("nightPickRoad","구역 연습",82,y+558,198,66,White,24);
                Button("nightTrial","보스 연습",292,y+558,195,66,White,24);
                Button("turnFilm","F2   사건 도감",499,y+558,201,66,White,22);
            }
            Button("homeMore",homeExtras?"접기":"연습",82,y+447,203,67,Indigo,24);
            Button("nightJournal","모험 기록",299,y+447,226,67,White,24);
            Button("nightLeave","뒤로",539,y+447,164,67,Indigo,24);
            ShiftButton(439,y+17,264,65);
            if(!journal.Writable) {
                ui.Box(801,798,741,76,Ink,11);
                ui.Words(SaveWarning(),815,798,709,73,23,Sun);
            }
        }

        string SaveWarning() => journal.State==NightFile.Newer?"더 새 버전의 수첩이 있어. 이번 기록은 저장되지 않아.":
            journal.State==NightFile.Busy?"다른 창이 저장 중이야. 잠시 뒤 다시 열어 줘.":
            "수첩 두 사본을 읽을 수 없어. 기존 파일을 그대로 뒀어.";

        void SaveNotice()
        {
            ui.Box(194,774,1212,76,Ink,12);
            ui.Words(SaveWarning(),211,775,1178,72,25,Sun);
        }
        void NightTop(string sub,string label,int width=762)
        {
            ui.Box(0,0,1600,100,Ink);
            ui.Box(0,0,1600,7,Sun);
            ui.Badge(42,24,224,58,Sun);
            ui.Words(sub,51,24,201,55,24,Ink);
            ui.Words(label,291,16,width,70,36,White,Left);
        }
    }
}

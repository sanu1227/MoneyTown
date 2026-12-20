using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using static Sillyeok.Board;
using C=Sillyeok.NightCatalog;
using M=Sillyeok.MaskTicket;
using R=Sillyeok.NightRibbon;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        // A player can open as many previews as they like. Save once per
        // recorded panel until another paid expedition, or the file is moved.
        readonly Dictionary<int,string> souvenirFiles=new Dictionary<int,string>();
        bool CanPrintSouvenir => page==Page.Journal && journalTab==7 &&
            (journalPage==4 && Discoveries.HasFit(journalItem,chosenFit) ||
             journalPage==5 && Discoveries.HasRibbon(journalItem) ||
             journalPage>=6 && Discoveries.Crew(journalPage,journalItem).Seen);
        int SouvenirKey => journalPage>=6?1000+100*journalPage+journalItem:
            journalPage==4?journalItem*M.Fits+chosenFit:M.Count+journalItem;
        string SouvenirFilename => souvenirFiles.TryGetValue(SouvenirKey,out var file)?file:null;

        void OpenSouvenir()
        {
            if(news || !CanPrintSouvenir) return;
            if(SouvenirFilename!=null && !File.Exists(Path.Combine(PrintDirectory,SouvenirFilename)))
                souvenirFiles.Remove(SouvenirKey);
            try {
                news=NewsPrint.Render(this,b=>{
                    b.Begin();
                    int id=journalItem;
                    if(journalPage==4) CostumeCard(b,id,chosenFit);
                    else if(journalPage==5) ParcelCard(b,id,Discoveries.Ribbon(id));
                    else CrewCard(b,journalPage,id,Discoveries.Crew(journalPage,id));
                    b.End();
                });
                printError=null;
                focus=0;
                ClearChoices(options);
            } catch(Exception error) {
                Debug.LogWarning("Journal print "+error.GetType().Name);
                printError="한 컷을 그리지 못했어.";
            }
        }

        void CardMasthead(Board b,string series,int id,string title,int hue,string where)
        {
            b.Box(0,0,1600,900,Ink);
            b.Box(0,0,1600,11,hue);
            b.Box(48,40,361,71,hue,13);
            b.Words("실력겜  /  사고첩    "+series+" "+(id+1).ToString("00"),64,39,329,70,28,Ink);
            b.Words(title,451,23,650,96,64,Milk,Left,lettering:lettering);
            b.Words("파도랜드   /   "+where,1094,44,450,62,29,hue,Right);
        }

        static void CardRays(Board b,Vector2 p,float rx,float ry,int color)
        {
            for(int i=0;i<40;i++) {
                float a=(i*9f+2f)*Mathf.Deg2Rad;
                var v=new Vector2(Mathf.Sin(a)*rx,Mathf.Cos(a)*ry);
                b.Line(p+v*(i%3==0?.49f:.72f),p+v,i%3==0?11:5,color,.62f);
            }
        }

        static readonly string[] FittingRoom={
            "잠깐, 나 이거 잘 어울리는데?", "누가 여기다 벽을 세웠어?",
            "공기 그만 넣어! 그만!", "내일도 이거 입고 오래.", "퇴근하려면 가위가 필요해."
        };
        static readonly string[] CostumeNoises={"착!", "휙!", "빵!", "합격!", "끼익!"};

        void CostumeCard(Board b,int id,int fit)
        {
            int hue=ParkTints[id/M.PerGroup];
            bool backward=fit==M.Backwards;
            CardMasthead(b,"탈",id,M.Title(id)+" 탈",hue,C.Zone[id]);
            b.Box(35,132,1530,728,Milk,9);
            b.Panorama(NightGrounds[id],.52f,52,147,790,699);
            b.Box(52,147,790,699,Ink,0,.19f);
            b.Oval(451,490,632,622,Ink);
            b.Oval(451,490,612,602,hue);
            CardRays(b,new Vector2(451,490),291,286,White);
            b.Oval(453,737,551,78,Ink,0,.45f);
            float w=fit==M.Giant?761:675;
            b.Rival(M.Boss(id),452,762,w,551,backward,rotation:backward?13:-4,rim:5);
            b.Star(new Vector2(181,267),184,14,1);
            b.Words(CostumeNoises[fit],75,206,210,116,71,Milk,border:5,lettering:lettering,rotation:11);
            b.Badge(172,737,563,81,Ink);
            b.Words(C.Family[M.Family[id]]+"    /    "+M.Acts[id],192,737,520,78,37,White);

            b.Box(842,147,10,699,Ink);
            b.Box(890,182,621,76,hue,11);
            b.Words("착용 결과     "+(fit+1)+"  /  5",899,182,600,73,29,Ink);
            b.Words(M.Modes[fit],888,270,625,115,81,fit==M.Jammed?Berry:Ink,lettering:lettering);
            b.Words("“"+FittingRoom[fit]+"”",888,389,626,79,34,Indigo);
            b.Box(901,483,597,5,Ink);
            b.Words("원래 기술",903,497,161,49,24,DeepSea,Left);
            b.Words(M.Rules[id],903,538,600,65,28,Ink,Left);
            b.Words("착용 효과",903,612,170,48,24,Berry,Left);
            b.Words(M.Effects[fit],903,652,600,65,28,Ink,Left);
            b.Box(893,740,614,77,Ink,9);
            b.Words("이 탈을 뽑으면 "+M.Odds[fit]+"    /    매 턴 "+M.Rates[fit],899,740,600,74,25,hue);
        }

        static string ParcelTwist(RibbonMemory a)
        {
            if(a.Route==1) return "누가 저 자석 좀 떼 줘!";
            if(a.Route==2 || a.Route==3) return "그걸 왜 네가 맞아?!";
            if(a.Route>=4) return "회복도 돌려 쓸 수 있어?";
            if(a.Delta==0) return "분명 뭔가 맞긴 했는데…";
            if(a.Result==R.DayOff) return "유급 휴가 한 장이요!";
            if(a.Result==R.Overtime) return "나 주말에 약속 있는데!";
            if(a.Result==R.Reversed) return "아, 리본이 거꾸로였네.";
            if(a.To<0) return a.Delta>0?"보스한테 줄 거였어?!":"포장까지 뜯어 드렸습니다!";
            return a.Delta>0?"다음에도 이걸로 부탁해!":"선물에 영수증 있지?";
        }

        void ParcelCard(Board b,int id,RibbonMemory a)
        {
            int hue=RibbonHue(id),ultimate=RibbonMemory.Ultimate(id);
            bool enemy=a.To<0,happy=a.Delta>0;
            int hit=a.Delta==0?Milk:enemy!=happy?Aqua:0xff8774;
            string ground=NightGrounds[a.Zone];
            CardMasthead(b,"리본",id,R.Names[id],hue,C.Zone[a.Zone]);
            b.Box(34,132,1532,555,Milk,10);
            b.Panorama(ground,.03f,51,146,423,527);
            b.Box(51,146,423,527,Ink,0,.25f);
            b.Box(483,146,578,527,RibbonFold[id%R.Colors]);
            b.Panorama(ground,.96f,1070,146,477,527);
            b.Box(1070,146,477,527,Ink,0,.24f);
            CardRays(b,new Vector2(771,388),270,218,Milk);
            b.Portrait(true,a.Giver,60,190,403,false);
            b.Portrait(a.Result!=R.Overtime && a.Result!=R.Reversed,a.Receiver,545,164,451,true);
            if(enemy) b.Rival(M.Boss(a.Zone),1310,585,441,384,rim:4);
            else b.Portrait(happy,a.To,1097,178,429,true);

            b.Oval(355,491,191,191,Ink);
            b.Oval(355,491,173,173,Milk);
            b.Item(a.Gift,355,491,158,angle:-10);
            b.Oval(581,483,159,159,Ink);
            b.Oval(581,483,144,144,Milk);
            b.Item(ultimate,581,483,128,angle:8);
            DrawBow(b,id,934,484,196);
            b.Badge(1105,165,403,72,hue);
            b.Words(R.Events[a.Result]+"   "+R.Rates[a.Result],1112,164,384,70,31,Ink);
            b.Words(Plus(a.Delta),1210,398,329,172,120,hit,border:6,rotation:8);
            void Label(int x,int w,string value) {
                b.Box(x,590,w,83,Ink);
                b.Words(value,x+12,589,w-24,80,30,White);
            }
            Label(51,423,Roster.Names[a.Giver]+"의 "+C.Part[a.Gift]);
            Label(483,578,Roster.Names[a.Receiver]+"의 "+C.Part[ultimate]);
            Label(1070,477,WhoInPhoto(a.To,a.Zone)+"   "+(a.Delta==0?"변화 없음":happy?"회복":"피해"));
            b.Words("“"+ParcelTwist(a)+"”",49,709,895,128,53,Milk,Left,lettering:lettering);
            b.Box(948,714,605,136,hue,13);
            b.Words("첫 표적   "+WhoInPhoto(a.Aim,a.Zone)+"    "+Plus(a.Raw)+"   ›   "+Plus(a.Amount(id)),
                969,723,558,58,28,Ink);
            b.Words((a.Route!=0?RibbonStops[a.Route]:"최종 적용")+"   ›   "+WhoInPhoto(a.To,a.Zone)+"   "+Plus(a.Delta),
                969,780,558,59,28,Ink);
        }
    }
}

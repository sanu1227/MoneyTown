using System;
using UnityEngine;
using static Sillyeok.Board;
using H=Sillyeok.NightHighlight;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        // Four possible layouts per crew member, kept only until the next shift.
        int printedPeaks;
        int PeakBit => 1<<(peakSeat*4+(peakGood==H.Damage?0:2)+(peakBad==H.Friendly?0:1));
        bool PeakPrinted => (printedPeaks&PeakBit)!=0;

        void PrintPeaks()
        {
            if(PeakPrinted) {
                printError=null;
                OpenPrintDirectory();
                if(printError!=null) Say(printError);
                return;
            }
            Texture2D photo=null;
            try {
                photo=NewsPrint.Render(this,PeakPage);
                NewsPrint.Save(photo,PrintDirectory,highlights:true);
                printedPeaks|=PeakBit;
                Tone(5,.53f);
                Say("캐릭터 이름으로 저장했어.   P   폴더 열기");
            } catch(Exception ex) {
                Debug.LogWarning("Highlight save "+ex.GetType().Name);
                Say("사진을 저장하지 못했어. 폴더 권한과 남은 공간을 확인해 줘.");
            } finally {
                if(photo) Destroy(photo);
                ClearChoices(options);
            }
        }

        // Read only the selected pair of results. Use the cast everywhere,
        // including the target's name and a duet partner in a scene caption.
        void PeakPage(Board b)
        {
            b.Begin();
            var n=Trip;
            int hero=game.Players[peakSeat].Hero;
            b.Box(0,0,1600,900,Ink);
            b.Box(0,0,1600,9,Sun);
            b.Badge(52,32,327,67,Sun,11);
            b.Words("실력겜    /    막차 원정",59,31,308,64,28,Ink);
            b.Words(Roster.Names[hero]+"의 한 방",410,15,552,97,53,Milk,Left,lettering:lettering);
            b.Words(n.Played+"전   "+NightCatalog.Bits(n.Victories)+"승     /     "+(game.Won?"막차 탑승":"막차 놓침"),
                1003,24,537,73,32,game.Won?Aqua:Coral,Right);
            for(int side=0;side<2;side++) {
                float x=side==0?51:813;
                int col=side==0?peakGood:peakBad;
                int accent=side==0?Aqua:Coral;
                b.Box(x,122,734,590,Milk);
                b.Box(x+8,130,718,78,Indigo);
                b.Badge(x+15,137,161,64,accent,8);
                b.Words(side==0?"활약":"사고",x+22,136,143,60,30,Ink);
                b.Words(PeakLabels[col],x+203,132,255,72,35,White,Left);
                b.Words("총 "+game.Players[peakSeat].Stat(col),x+456,132,238,72,34,accent,Right);
                PeakScene(b,x,col,accent,2,true);
            }
            var good=n.Highlight(peakSeat,peakGood);
            var bad=n.Highlight(peakSeat,peakBad);
            int other=bad.Seen && bad.To>=0 && bad.To!=peakSeat?bad.To:
                good.Seen && good.To>=0 && good.To!=peakSeat?good.To:(peakSeat+1)%game.Count;
            var punch=PeakJoke(hero,good,bad,peakBad);
            b.Portrait(true,hero,41,741,153,false);
            b.Portrait(false,game.Players[other].Hero,1406,741,153,true);
            b.Balloon(202,743,574,127,176,836,false);
            b.Balloon(822,743,571,127,1422,836,true);
            b.Words(punch.line,226,753,523,105,36,Ink,lettering:lettering);
            b.Words(punch.reply,849,753,510,105,36,Ink,lettering:lettering);
            b.End();
        }

        (string line,string reply) PeakJoke(int hero,H good,H bad,int cause)
        {
            if(!bad.Seen) return cause==H.EnemyHeal?
                ("봐. 쟤한텐 한 개도 안 줬어.","우리 거 몇 개 남았는데?"):
                ("오늘은 우리 편 안 때렸어.","오늘은?");
            if(cause==H.EnemyHeal) {
                if(good.To<0 && good.Key==bad.Key && good.Unit==bad.Unit) {
                    if(good.Value==bad.Value) return ("다시 처음부터 해 볼까?","그래서 체력을 돌려줬어?");
                    if(bad.At>good.At) return ("조금 아파 보이길래.","네가 때렸잖아!");
                }
                if(hero==0) return ("고장 났길래 좀 고쳤지.","다시 움직이잖아!");
                if(hero==1) return ("한 번 더 해 달래.","쟤가 앙코르를 왜 해!");
                if(hero==2) return ("그거 시식용인데.","통째로 줬잖아!");
                return ("환자 한 명 살렸습니다.","쟤 때문에 환자 또 생겼어.");
            }
            if(bad.To==peakSeat) {
                if(hero==0) return ("반창고 하나만 더.","붙일 데가 없는데?");
                if(hero==1) return ("헤드폰 빼니까 안 울려.","그거 네 머리에서 난 소리야.");
                if(hero==2) return ("팝콘이 왜 짜지?","너 울잖아.");
                return ("안전 점검 끝.","안전요원이 쓰러졌는데?");
            }
            if(good.Seen && good.To==bad.To) {
                if(good.At<bad.At) return ("아까 미리 치료했잖아.","그래서 때린 거야?");
                return ("이제 덜 아프지?","이제 손부터 놔 봐.");
            }
            if(hero==0) return ("살짝 두드렸는데?","나사 풀리는 소리 났어.");
            if(hero==1) return ("이 박자 기억해 둬.","멍이 박자대로 들었어.");
            if(hero==2) return ("몇 개 맞았어?","세다가 하나 더 맞았어!");
            return ("거기 서면 위험합니다.","맞기 전에 좀 불어!");
        }
    }
}

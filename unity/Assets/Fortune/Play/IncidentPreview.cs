using UnityEngine;
using static Sillyeok.Board;
using B=Sillyeok.NightKick;
using C=Sillyeok.NightCatalog;
using D=Sillyeok.NightDodge;
using F=Sillyeok.NightFizz;
using Ch=Sillyeok.NightCharm;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        // A preview is a view of a public deal. It never requests a roll.
        bool comparing;
        enum Incident { None, Cup, Court, Boot, Pin }
        Incident CurrentIncident {
            get {
                if(!HasMix || !CanRead) return Incident.None;
                if(Trip.Boss) return HavePendants?Incident.Pin:Incident.None;
                if(ShoeStreet) return Incident.Boot;
                if(CourtStreet) return Incident.Court;
                return Trip.Drinks && Trip.Leg<F.Legs?Incident.Cup:Incident.None;
            }
        }
        bool IncidentLeft => Trip.HasCup || Trip.HasBall || Trip.HasKick || Trip.HasCharm;
        static string IncidentTitle(Incident kind) => kind==Incident.Cup?"리필 컵":
            kind==Incident.Court?D.Title:kind==Incident.Boot?B.Title:Ch.Title;

        void ReadingLink(string id,string title,float x,float y,float w,float h)
        {
            bool hot=Area(id,x,y,w,h);
            if(hot) ui.Box(x,y,w,h,Sun,7);
            ui.Words(title,x+6,y-1,w-12,h,22,hot?Ink:Milk);
        }

        void ReadingKey(string id,string key,string title,int x,int w)
        {
            bool hot=Area(id,x,808,w,65);
            if(hot) ui.Box(x,808,w,65,Sun,7);
            int cap=key.Length==1?37:key.Length==2?48:59;
            ui.Box(x+14,822,cap,37,hot?Ink:Indigo,4);
            ui.Words(key,x+16,820,cap-4,39,22,hot?Sun:Aqua);
            ui.Words(title,x+cap+25,807,w-cap-30,65,23,hot?Ink:Milk,Left);
        }

        // Keep one row on the ordinary preview. Comparison and team details
        // reuse the space below the notes, leaving the action odds in place.
        bool ReadingExtras => nightMore || comparing || (OpeningHand && teamGear);

        void ReadingButtons()
        {
            ui.Box(269,805,3,73,Indigo);
            ReadingKey("nightSheet","Tab","장비",282,184);
            if(game.Turn==null) ReadingLink("nightChances","조합 보기",476,808,197,65);
            else if(!CanFoldPreview) ReadingKey("turnGuide","F2","전투 정보",476,197);
            if(OwnGear) return;
            ReadingKey("nightMore","P",nightMore?"돌아가기":"더 보기",CanFoldPreview?476:683,194);
            if(!ReadingExtras || game.Turn==null) return;
            var kind=CurrentIncident;
            ui.Box(0,744,1600,46,Ink,0,.96f);
            if(kind!=Incident.None)
                ReadingLink("nightCompare","N   "+(comparing?"돌아가기":IncidentLeft?IncidentTitle(kind):"사고 기록"),
                    47,744,345,45);
            ReadingLink("nightChances","조합 보기   ›",432,744,255,45);
            if(HasWork) ReadingLink("nightWork","F6   "+JobStatus()+"   ›",812,744,724,45);
        }

        bool compareFromDetails;
        string readingFocus, sheetCaller;
        void ChangePreview(bool inspect,string control)
        {
            // Hold a human's local draw at its exact frame. The online
            // countdown and everyone's existing ready votes remain live.
            if(inspect && !network) {
                studyOdds=true;
                carry=0;
            }
            readingFocus=control;
            focus=0;
            ClearChoices(options);
        }

        void RestoreReadingFocus()
        {
            string control=readingFocus;
            readingFocus=null;
            if(focusMouse || menu || turnGuide) return;
            bool preview=CanRead && OnNight && !ReadingNight;
            bool join=page==Page.Connect && !shiftOpen && (control=="join" || control=="open");
            if(!preview && !join && (page!=Page.Game || game?.Phase!=Phase.Result)) return;
            for(int i=0;i<pending.Count;i++) {
                if(!pending[i].Active) continue;
                if(pending[i].Id==control) { focus=i; return; }
                if(preview && pending[i].Id=="nightMore") focus=i;
            }
        }

        void ToggleCompare()
        {
            if(CurrentIncident==Incident.None) return;
            if(!IncidentLeft) {
                NightSheet(true); nightTab=6;
                if(drinkPanel) { cupLeg=Trip.Leg; nightSeat=OpenDrink(cupLeg).Owner; }
                else if(dodgePanel) CourtFocus();
                else if(kickPanel) KickFocus();
                return;
            }
            if(!comparing) compareFromDetails=nightMore;
            comparing=!comparing;
            nightMore=!comparing && compareFromDetails;
            ChangePreview(comparing,ReadingExtras?"nightCompare":"nightMore");
        }

        void InspectComparison(string value)
        {
            if(!comparing || !CanRead || !IncidentLeft || !int.TryParse(value,out int index) || index<0) return;
            int owner=index%4, sender=index/4;
            if(owner>=game.Count || (CourtStreet?(sender==owner || sender>=game.Count):sender!=0)) return;
            NightSheet(true);
            nightTab=6;
            nightSeat=owner;
            if(dodgePanel) pitcherSeat=sender;
        }

        void CompareFriends()
        {
            var kind=CurrentIncident;
            bool pin=kind==Incident.Pin, court=kind==Incident.Court;
            int zone=pin?Trip.Zones[Trip.Leg-1]:0;
            string condition=kind==Incident.Cup?"단독 기본 회복이 전부 넘치면":
                court?"단독 기본기가 친구에게 가면 받아칠 확률":
                pin?"야간 할증으로 체력이 깎이면":"단독 기본기로 적을 잡고 다른 적이 남으면";
            ui.Box(445,376,1107,360,Ink,8);
            ui.Badge(456,386,188,47,Sun,7);
            ui.Words(IncidentTitle(kind),461,385,178,46,25,Ink);
            ui.Words("보통 턴   ·   "+condition,669,381,598,53,23,White,Left);
            if(pin && HaveTools) Button("nightTune","F   야매 수리   ›",1297,386,232,46,Aqua,21);
            else ui.Words(court?"같은 부서 80%   ·   눌러서 상세":"발동 후 확률   ·   눌러서 상세",1257,382,273,50,19,Aqua,Right);
            if(court) { CompareThrows(); return; }
            if(pin) {
                bool won=PreviousWin(Trip.Leg);
                CharmPin(zone,486,465,57,6);
                ui.Words(Ch.Names[zone]+"   /   "+Ch.Effects[zone],529,440,573,45,21,White,Left);
                ui.Words("정방향 "+Ch.Rate(won,Ch.Forward)+"    뒤집힘 "+Ch.Rate(won,Ch.Reverse)+"    ·    각인 적용",1105,441,425,43,21,Sun,Right);
            } else if(kind==Incident.Cup) {
                CompareLabel("회복한 사람",463,203);
                CompareLabel("기본 맛   "+F.Rate(F.Regular),681,521);
                CompareLabel("뚜껑 효과   "+F.Rate(F.Lid),1227,284);
            } else {
                CompareLabel("슛을 찬 사람",463,201);
                CompareLabel("신발",673,236);
                CompareLabel("적 피해",910,126);
                CompareLabel("내 발등",1038,124);
                CompareLabel("동료 회복",1164,135);
                CompareLabel("1 km   "+B.Rate(B.Id(Trip.Kits[0]),B.Office),1308,212);
            }
            float step=243f/game.Count;
            for(int i=0;i<game.Count;i++) {
                float y=489+i*step,h=step-5,cy=y+h*.5f;
                var kit=Trip.Kits[i];
                bool hot=Area("nightPair"+i,458,y,1080,h);
                ui.Box(458,y,1080,h,hot?Sun:i==me?0xfff5ce:Milk,5);
                CompareName(i,cy,197);
                float size=Mathf.Min(h+4,95);
                ui.Box(661,y+6,2,h-12,Ink,0,.16f);
                if(pin) {
                    int ring=Ch.Ring(kit);
                    if(ring>=0) ItemIcon(kit.Items[4],725,cy,size-6);
                    ui.Words(ring<0?"첫 특성 대기":C.Label(kit.Items[4]),792,y,258,h,24,Ink,Left);
                    ui.Words(ring<0?"각인 없음":Ch.Engravings[ring],1064,y,422,h,24,DeepSea,Left);
                } else if(kind==Incident.Cup) {
                    int id=F.Id(kit);
                    ui.SodaCup(id,714,cy,size,0,-6);
                    ui.Words(F.Label(id),771,y,151,h,22,Ink,Left);
                    ui.Words(F.Detail(id),923,y,298,h,20,DeepSea,Left);
                    ui.Box(1221,y+6,2,h-12,Ink,0,.16f);
                    ui.Words(F.Rule(id,F.Lid),1242,y,246,h,22,Berry,Left);
                } else {
                    int id=B.Id(kit);
                    ui.KickBoot(id,706,cy,Mathf.Min(84,size+13),-10);
                    ui.Words(B.Label(id),758,y,154,h,22,Ink,Left);
                    ui.Words(B.Rate(id,B.Aisle),910,y,126,h,25,DeepSea);
                    ui.Words(B.Rate(id,B.Toe),1038,y,124,h,25,Berry);
                    ui.Words(B.Rate(id,B.Store),1164,y,135,h,25,DeepSea);
                    ui.Words(B.Outcome(id,B.Office),1309,y,195,h,22,Ink);
                }
                ui.Words("›",1498,y,36,h,30,Ink);
            }
        }

        void CompareLabel(string text,float x,float w) => ui.Words(text,x,439,w,45,21,Milk);

        void CompareName(int seat,float cy,float w)
        {
            int hero=game.Players[seat].Hero;
            ui.Box(465,cy-21,6,42,Colors[hero],3);
            ui.Portrait(true,hero,474,cy-28,56,false);
            ui.Words((seat+1)+"  "+(seat==me?"나":Shorten(NameOf(seat),6)),533,cy-25,w-80,50,22,Ink,Left);
        }

        void CompareTwoFriends()
        {
            CompareLabel("던지는 사람",466,185);
            CompareLabel("스킬 2",687,260);
            CompareLabel("받는 사람",1015,187);
            CompareLabel("작업복",1216,173);
            CompareLabel("확률",1394,117);
            for(int i=0;i<2;i++) {
                int target=1-i;
                int id=D.Id(Trip.Kits[i],Trip.Kits[target]);
                bool pair=D.Match(id);
                float y=489+i*122,cy=y+58;
                bool hot=Area("nightPair"+(i*4+target),458,y,1080,116);
                ui.Box(458,y,1080,116,hot?Sun:Milk,5);
                CompareName(i,cy,192);
                ui.CourtBall(id,724,cy,90,-9);
                ui.Words(D.Label(id),791,y,147,115,23,Ink,Left);
                ui.Words("→",954,y,57,115,32,DeepSea);
                ui.Portrait(true,game.Players[target].Hero,1027,cy-30,60,false);
                ui.Words((target+1)+"  "+(target==me?"나":Shorten(NameOf(target),6)),1093,y,113,115,22,Ink,Left);
                ui.Words(D.Throws[D.Coat(id)],1216,y,172,115,23,DeepSea);
                ui.Badge(1399,cy-32,115,64,pair?Aqua:Ink,7);
                ui.Words(D.Rate(D.Return,pair),1399,cy-32,115,64,28,pair?Ink:Milk);
            }
        }

        void CompareThrows()
        {
            int count=game.Count;
            float width=835f/count,step=243f/count;
            if(count==2) { CompareTwoFriends(); return; }
            CompareLabel("던짐 ↓   받음 →",464,224);
            for(int owner=0;owner<count;owner++) {
                float x=707+owner*width;
                int coat=NightWork.Department(Trip.Kits[owner].Items[8]/C.PerFamily);
                ui.Words((owner+1)+" "+(owner==me?"나":Shorten(NameOf(owner),5))+"   ·   "+D.Throws[coat],x,439,width-10,45,22,owner==me?Sun:White);
            }
            for(int sender=0;sender<count;sender++) {
                float y=489+sender*step,h=step-5,cy=y+h*.5f;
                ui.Box(458,y,241,h,sender==me?0xfff5ce:Milk,5);
                CompareName(sender,cy,174);
                int ball=D.Id(Trip.Kits[sender],Trip.Kits[(sender+1)%count]);
                ui.CourtBall(ball,661,cy,Mathf.Min(h,72),-7);
                for(int owner=0;owner<count;owner++) {
                    float x=707+owner*width,w=width-6;
                    if(owner==sender) {
                        ui.Box(x,y,w,h,Indigo,4);
                        ui.Words("—",x,y,w,h,21,Slate);
                        continue;
                    }
                    int id=D.Id(Trip.Kits[sender],Trip.Kits[owner]);
                    bool paired=D.Match(id);
                    bool hot=Area("nightPair"+(sender*4+owner),x,y,w,h);
                    ui.Box(x,y,w,h,hot?Sun:paired?Aqua:Milk,5);
                    if(paired) CheckMark(x+w*.22f,cy,22,Ink);
                    ui.Words(D.Rate(D.Return,paired),x,y,w,h,28,Ink);
                    ui.Words("›",x+w-41,y,30,h,23,Indigo);
                }
            }
        }
    }
}

using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        static readonly string[] FriendPictureIds={"turnPhotoSeat0","turnPhotoSeat1","turnPhotoSeat2","turnPhotoSeat3"};

        // Only the pinned review borrows the nameplates. In normal play a
        // click still opens the employee's kit, even under a hovering list.
        void PictureSeat(int i,int hero,float x,float step)
        {
            var book=turnJournal;
            int count=book.SeatCount(i);
            bool chosen=i==book.FocusSeat;
            bool hot=Area(FriendPictureIds[i],x,805,step-6,91,count>0);
            int paper=chosen?Sun:hot?Milk:Ink;
            int ink=chosen || hot?Ink:Milk;
            int label=chosen || hot?Indigo:count==0?Slate:Aqua;
            ui.Box(x,806,step-7,89,paper,6);
            ui.Box(x+4,810,7,79,Colors[hero],2);
            ui.Oval(x+52,850,66,66,chosen || hot?Ink:Colors[hero]);
            ui.Portrait(true,hero,x+18,816,68,false);
            if(i==me) {
                ui.Box(x+13,867,34,25,Ink,3);
                ui.Box(x+15,869,30,21,Sun,3);
                ui.Words("나",x+17,866,26,26,16,Ink);
            }
            float left=x+94,width=step-113;
            string name=turnName[i];
            if(name.Length*21>width-64) name=smallName[i];
            ui.Words(name,left,807,width-64,40,23,ink,Left);
            if(count>0) {
                ui.Box(left+width-61,813,61,32,chosen || hot?Ink:Indigo,5);
                ui.Words(count+"장",left+width-61,811,61,34,19,chosen?Sun:Aqua);
            }
            ui.Words(chosen?"선택 해제   ›":count==0?"받은 장면 없음":"모아 보기   ›",left,849,width,37,21,label,Left);
        }

        string FocusRole(Impact hit,int seat)
        {
            if(hit.From==seat && hit.To==seat) return hit.Delta<0?"자폭":"자신에게";
            if(hit.Partner==seat) return "합동기";
            if(hit.From==seat) return hit.Order>0?"연쇄 발동":"행동";
            return hit.Delta<0?"피격":hit.Delta>0?"회복 받음":"변화 없음";
        }

        void PictureHeading(TurnJournal book,Impact h,int turn,int index,string headline)
        {
            int seat=book.FocusSeat;
            if(book.ChainOnly) {
                ui.Words(turn+"턴   "+ShareName(book.ChainOwner)+" 차례",430,142,259,42,21,Sun,Left);
                ui.Words((index-book.ChainFirst+1)+" / "+book.ChainCount+"타",690,142,126,42,21,Aqua);
                bool all=Area("turnPhotoAll",826,140,174,49);
                ui.Box(831,145,165,37,all?Aqua:Sun,7);
                ui.Words("전체 "+book.Count+"타   ›",833,144,159,38,20,Ink);
            } else if(seat<0) {
                ui.Words(turn+"턴   "+headline,429,142,267,42,21,White,Left);
#if FESTIVAL_PROBE
                pictureCaption=ui.LastDropText;
#endif
                ui.Words("장면  "+(index+1)+" / "+book.Count,694,142,171,42,21,Aqua);
                ui.Words("PgUp·Dn  인물",860,142,144,42,18,Slate);
            } else {
                int total=book.SeatCount(seat);
                string who=turnName[seat].Length>6?smallName[seat]:turnName[seat];
                ui.Words(turn+"턴   "+who+"   ·   "+FocusRole(h,seat),430,142,292,42,21,Sun,Left);
                ui.Words(book.SeatCount(seat,index)+" / "+total,724,142,110,42,21,Aqua);
                bool all=Area("turnPhotoAll",851,140,149,49);
                ui.Box(856,145,139,37,all?Aqua:Sun,7);
                ui.Words("인물 해제",858,144,135,38,20,Ink);
            }
        }
    }
}

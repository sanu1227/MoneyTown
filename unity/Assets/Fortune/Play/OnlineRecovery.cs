using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        readonly Rejoin recovery=new Rejoin();
        float reportAt,recoveredUntil;
        bool SlowRoom => network && link!=null && InFight && Clock-reportAt>=1.5f;

        void CancelRecovery()
        {
            recovery.Cancel();
            problem="자동 복귀를 멈췄어. 자리가 남아 있으면 직접 돌아갈 수 있어.";
            focus=0;
            ClearChoices(options);
        }

        static string ReturnPlace(Frame state)
        {
            var n=state.Night;
            if(n==null) return Roster.Rounds[state.Stage];
            return (n.Leg+1)+"구간 "+(n.Boss?n.Final?"막차":"보스":(n.Round+1)+"길");
        }

        void ReturnPanel()
        {
            bool wait=page==Page.Waiting;
            bool retry=recovery.Queued;
            int count=recovery.Attempts+(retry?1:0);
            string title=wait?"원래 자리로 돌아가는 중":retry?"연결이 잠깐 끊겼어":"연결이 끊겼어";
            string caption=retry?"경기는 계속 진행돼. 중계소에 다시 연결할게.":wait?"자리와 지난 경기 기록을 확인하고 있어.":problem;
            Title(internet?"친구랑 한판":"중계석",title,caption);
            var s=room.State;
            var p=room.Seats[room.Self];
            ui.Box(310,315,980,319,Ink,27,.93f);
            ui.Art("Broadcast",0,329,326,298,301);
            ui.Words("마지막으로 받은 소식",672,333,542,53,24,Aqua,TextAnchor.MiddleLeft);
            ui.Words(p.Name+"   /   "+ReturnPlace(s),670,389,530,70,40,White,TextAnchor.MiddleLeft);
            ui.Words(s.Phase==Phase.Result?"경기 종료  ·  결산으로 복귀":"팀 체력  "+s.Team+" / "+s.MaxTeam,
                674,462,522,48,27,Milk,TextAnchor.MiddleLeft);
            string info=retry?Mathf.Max(1,Mathf.CeilToInt(recovery.Due-Clock))+"초 뒤 자동 복귀":
                wait?(recovery.Dialing?"자동으로 연결 중":"복귀 중"):"직접 복귀할 수 있어";
            if(retry || recovery.Dialing) info+="     "+count+" / "+Rejoin.Limit;
            ui.Badge(649,536,547,65,Sun);
            ui.Words(info,668,538,508,59,29,Ink);
            if(wait) Button("exit","복귀 취소    Esc",609,701,382,86,White,28);
            else if(retry) {
                Button("resume","지금 복귀",268,701,339,86,Aqua,30);
                Button("cancelRecovery","자동 복귀 끄기    Esc",621,701,389,86,White,25);
                Button("exit","처음으로",1026,701,303,86,White,26);
            } else {
                Button("resume","원래 자리로 복귀",439,701,391,86,Sun,28);
                Button("exit","처음으로",851,701,303,86,White,26);
            }
        }

        void RoomStatus()
        {
            if(!network || room==null || page!=Page.Game || menu || albumOpen || film!=null ||
                ShowingHistory || ComicOpen || turnGuide || ReadingNight || game.Phase!=Phase.Fight ||
                (!SlowRoom && Clock>=recoveredUntil)) return;
            // The impact starts at x=350, the receipt at x=288. The short
            // view only needs the connection state, clear of either panel.
            bool simple=SimpleFight,slow=SlowRoom;
            bool belowCut=game.Picking && game.Turn.CutCount>0;
            float y=simple?(PinnedReview?18:98):belowCut?200:133;
            float width=simple?234:310;
            int ink=slow?Sun:Aqua;
            ui.Badge(23,y,width,47,Ink,9);
            for(int i=0;i<3;i++) {
                float h=11+i*8;
                ui.Box(42+i*10,y+36-h,7,h,slow && i>0?Indigo:ink,1);
            }
            string label=simple?(slow?"연결 지연":"다시 연결됨"):
                slow?"중계가 늦어지고 있어…":"다시 연결됨   /   "+ReturnPlace(game);
            ui.Words(label,79,y-1,width-74,47,simple?23:21,ink);
#if FESTIVAL_PROBE
            roomStatusBounds=new Rect(23,y,width,47);
#endif
        }
    }
}

using System;
using System.Globalization;
using System.IO;
using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        const int PerLeaf=6;
        ClipShelf shelf;
        int shelfPage,shelfIndex;
        Page shelfOrigin;
        bool confirmingErase,resumeAfterPrompt;
        SavedPlay swapPlay;
        int swapIndex;
        float shelfNoteUntil;
        string shelfNote;
        string[] ticketDates;
        string[] ticketCaptions;

        static string ReadWarning(ShelfState state)
        {
            switch(state) {
                case ShelfState.Newer: return "더 새 버전에서 만든 보관함이야. 게임을 업데이트해 줘.";
                case ShelfState.Unreadable: return "원본과 백업을 읽지 못했어. 파일은 그대로 뒀어.";
                case ShelfState.Busy: return "보관함을 열 수 없어. 다른 창을 닫고 다시 열어 줘.";
                case ShelfState.Recovered: return "백업에서 불러왔어. 가장 최근 변경은 빠졌을 수 있어.";
                default: return null;
            }
        }

        void LoadShelf()
        {
            string root=Application.persistentDataPath;
#if FESTIVAL_PROBE
            // The album probe is a completely new process reading the solo
            // probe's saves. A room never shares a file between different PCs.
            if(!string.IsNullOrEmpty(folder)) root=Path.Combine(folder,kind=="album"?"solo":kind);
#endif
            if(shelf==null) shelf=new ClipShelf(Path.Combine(root,"Replays"));
            else shelf.Reload();
        }

        void ShelfMessage(string text)
        {
            shelfNote=text;
            shelfNoteUntil=Clock+3.2f;
        }

        string WriteMessage(ShelfWrite result)
        {
            switch(result) {
                case ShelfWrite.Already: return "이미 보관한 장면이야.";
                case ShelfWrite.Full: return "보관함이 꽉 찼어.";
                case ShelfWrite.Changed: return "다른 창에서 보관함이 바뀌었어. 목록을 새로 읽었어.";
                case ShelfWrite.Blocked: return ReadWarning(shelf.State);
                case ShelfWrite.Invalid: return "이 장면을 확인할 수 없어. 저장을 멈췄어.";
                default: return "저장하지 못했어. 남은 공간과 파일 사용 여부를 확인해 줘.";
            }
        }

        int CutMark => pausedAt>=0?FilmIndex:markedHit;

        void StoreFilm()
        {
            if(page!=Page.Game || session?.Phase!=Phase.Result || film==null || Watching) return;
            LoadShelf();
            int mark=CutMark;
            bool recovered=shelf.State==ShelfState.Recovered;
            var chosen=SavedPlay.Take(session,me,film,mark);
            var result=shelf.Add(chosen);
            if(result==ShelfWrite.Full) {
                swapPlay=chosen;
                swapIndex=shelf.Count-1;
                RefreshTickets();
                PauseForPrompt();
                return;
            }
            ShelfMessage(result==ShelfWrite.Ok?
                (recovered?"백업 복구  ·  ":"")+(mark<0?"명장면":(mark+1)+"타 표시")+" 보관 완료    "+shelf.Count+" / "+ClipShelf.Limit:
                WriteMessage(result));
        }

        void ShelfFilmButton()
        {
            if(page==Page.Shelf) Button("askErase","Del   장면 삭제",230,96,209,49,Indigo,20);
            else Button("storeFilm",CutMark<0?"F   장면 보관":"F   "+(CutMark+1)+"타 보관",230,96,209,49,Milk,21);
            if(Clock<shelfNoteUntil) {
                ui.Box(412,159,776,54,Ink,12,.98f);
                ui.Words(shelfNote,428,158,744,54,23,Aqua);
            }
        }

        void BrowseShelf()
        {
            if((page!=Page.Home && page!=Page.Book) || albumOpen || menu || network) return;
            LoadShelf();
            shelfOrigin=page;
            Go(Page.Shelf);
            shelfPage=0;
            RefreshTickets();
        }

        void RefreshTickets()
        {
            ticketDates=new string[shelf.Count];
            ticketCaptions=new string[shelf.Count];
            for(int i=0;i<shelf.Count;i++) {
                var rec=shelf[i];
                ticketDates[i]=new DateTime(rec.UtcTicks,DateTimeKind.Utc).ToLocalTime()
                    .ToString("yyyy.MM.dd   HH:mm",CultureInfo.InvariantCulture);
                var scene=rec.Scene;
                var hit=rec.Mark<0?scene.Headline:scene.Hits[rec.Mark];
                string Actor(int who) => who<0?Roster.Beasts[scene.Stage]:Roster.Names[rec.Heroes[who]];
                ticketCaptions[i]=Roster.Describe(hit,Actor(hit.From),Actor(hit.To),hit.Partner<0?null:Actor(hit.Partner));
            }
            FlipShelf(shelfPage);
        }

        void FlipShelf(int target)
        {
            shelfPage=Mathf.Clamp(target,0,Math.Max(0,(shelf.Count-1)/PerLeaf));
            focus=0;
            ClearChoices(options);
        }

        void PlaySaved(int slot)
        {
            int index=shelfPage*PerLeaf+slot;
            if(page!=Page.Shelf || film!=null || (uint)slot>=PerLeaf || index>=shelf.Count) return;
            shelfIndex=index;
            var item=shelf[index];
            me=item.Seat;
            StartFilm(item.Scene,-1,item.Mark);
            if(item.Mark>=0) SeekFilm(item.Mark);
        }

        void PauseForPrompt()
        {
            resumeAfterPrompt=pausedAt<0 && FilmProgress<1;
            if(resumeAfterPrompt) ToggleFilm();
            focus=0;
            focusMouse=false;
            ClearChoices(options);
        }

        void SwapSelection(int offset)
        {
            swapIndex=(swapIndex+offset+shelf.Count)%shelf.Count;
        }

        void AnswerSwap(bool replace)
        {
            if(swapPlay==null || film==null || page!=Page.Game) return;
            var pendingClip=swapPlay;
            swapPlay=null;
            focus=0;
            ClearChoices(options);
            if(resumeAfterPrompt) ToggleFilm();
            if(!replace) return;
            var result=shelf.Add(pendingClip,swapIndex);
            ShelfMessage(result==ShelfWrite.Ok?"선택한 장면을 빼고 새 장면을 보관했어.":WriteMessage(result));
        }

        void DrawSwap()
        {
            ClearChoices(pending);
            ui.Box(0,0,1600,900,Ink,0,.75f);
            ui.Box(257,184,1086,539,Sun,24);
            ui.Box(264,191,1072,525,Ink,21);
            ui.Words("보관함이 꽉 찼어!",350,217,899,78,44,Sun);
            ui.Words("새 장면을 넣을 자리를 골라 줘. 교체하면 아래 장면은 사라져.",305,292,990,58,25,Milk);
            var item=shelf[swapIndex];
            ui.Box(437,365,726,211,Indigo,16);
            ui.Words((swapIndex+1)+"번    /    "+Roster.Rounds[item.Scene.Stage]+"    /    "+ticketDates[swapIndex],
                459,383,682,50,24,Aqua);
            ui.Words(ticketCaptions[swapIndex],453,435,694,73,36,White);
            ui.Words(item.Mark<0?"장면 전체":(item.Mark+1)+"타 표시",454,508,692,47,23,Milk);
            Button("cancelSwap","취소    Esc",448,605,331,78,Aqua,26);
            Button("prevSwap","‹  이전",294,430,130,75,Milk,23);
            Button("nextSwap","다음  ›",1176,430,130,75,Milk,23);
            Button("confirmSwap",(swapIndex+1)+"번 교체",821,605,331,78,Chili,26);
        }

        void AskErase()
        {
            if(page!=Page.Shelf || film==null || confirmingErase) return;
            confirmingErase=true;
            PauseForPrompt();
        }

        void AnswerErase(bool erase)
        {
            if(page!=Page.Shelf || !confirmingErase) return;
            confirmingErase=false;
            focus=0;
            ClearChoices(options);
            if(!erase) {
                if(resumeAfterPrompt) ToggleFilm();
                return;
            }
            var result=shelf.Remove(shelfIndex);
            CloseFilm();
            RefreshTickets();
            ShelfMessage(result==ShelfWrite.Ok?"장면을 지웠어.":WriteMessage(result));
        }

        void DrawErase()
        {
            ClearChoices(pending);
            ui.Box(0,0,1600,900,Ink,0,.78f);
            ui.Box(419,291,762,318,Chili,21);
            ui.Box(426,298,748,304,Ink,19);
            ui.Words("이 장면을 지울까?",463,320,674,74,40,White);
            ui.Words(ticketCaptions[shelfIndex]+"    /    "+ticketDates[shelfIndex],457,403,686,54,24,Milk);
            Button("keepFilm","취소    Esc",486,491,299,72,Aqua,25);
            Button("eraseFilm","장면 삭제",809,491,299,72,Chili,25);
        }

        void DrawShelf()
        {
            if(film!=null) {
                DrawFilm();
                if(confirmingErase) DrawErase();
                return;
            }
            ui.Backdrop();
            ui.Box(0,0,1600,9,Aqua);
            ui.Badge(70,41,293,64,Sun,16);
            ui.Words("까랑의 보관함",78,39,274,64,27,Ink);
            ui.Words("우리 팀 명장면",390,26,840,86,49,White,TextAnchor.MiddleLeft,2);
            ui.Box(1247,38,273,68,Ink,14);
            ui.Words("보관     "+shelf.Count+" / "+ClipShelf.Limit,1254,36,258,68,28,Aqua);
            string warning=ReadWarning(shelf.State);
            string help=shelf.Count==0?"결산에서 다시 보고 싶은 장면을 남겨 봐.":"숫자 1~6으로 바로 재생    /    빨간 밑줄은 보관한 한 타야.";
            ui.Words(Clock<shelfNoteUntil?shelfNote:warning??help,75,114,1440,55,25,
                warning==null?Milk:Sun,TextAnchor.MiddleLeft);
            if(shelf.Count==0) {
                ui.Box(78,214,1440,467,Ink,25,.90f);
                ui.Art("Broadcast",0,110,266,396,390);
                ui.Words(shelf.Writable?"아직 남겨 둔 장면이 없어.":"파일을 보호하고 있어.",559,261,865,88,43,Sun,TextAnchor.MiddleLeft);
                ui.Words("1   결산에서 명장면이나 빙고 칸을 골라.",560,385,895,67,28,White,TextAnchor.MiddleLeft);
                ui.Words("2   재생 중 F를 누르면 한 장면이 남아.",560,462,895,67,28,White,TextAnchor.MiddleLeft);
                ui.Words("3   한 타를 찍으려면 ← → 로 멈추고 F!",560,539,895,67,28,Aqua,TextAnchor.MiddleLeft);
            }
            for(int i=0;i<PerLeaf && i+shelfPage*PerLeaf<shelf.Count;i++) DrawTicket(i);
            if(shelf.Count>PerLeaf) {
                Button("prevShelf","이전",74,775,184,74,Milk,26,shelfPage>0);
                ui.Words((shelfPage+1)+" / 2",264,775,135,74,27,White);
                Button("nextShelf","다음",403,775,184,74,Milk,26,shelfPage==0);
            }
            ui.Words("이 PC에만 저장   ·   닉네임은 캐릭터 이름으로 표시",shelf.Count>PerLeaf?624:74,777,612,65,21,
                Slate,TextAnchor.MiddleLeft);
            Button("leaveShelf",shelfOrigin==Page.Book?"수첩   Esc":"처음으로   Esc",1247,775,274,74,Sun,26);
        }

        void DrawTicket(int slot)
        {
            int index=shelfPage*PerLeaf+slot;
            var item=shelf[index];
            var scene=item.Scene;
            var hit=item.Mark<0?scene.Headline:scene.Hits[item.Mark];
            float x=72+(slot%2)*741,y=190+(slot/2)*188;
            bool hot=Area("saved"+slot,x,y,707,167);
            if(hot) y-=4;
            int actor=hit.From<0?-1:item.Heroes[hit.From];
            int shade=actor<0?Sun:Colors[actor];
            ui.Box(x+4,y+6,707,167,Ink,17);
            ui.Box(x,y,707,167,hot?Aqua:Milk,17);
            ui.Box(x+5,y+5,697,157,Ink,14);
            ui.Box(x+6,y+5,176,157,shade,13);
            if(actor<0) ui.Actor(scene.Stage==2?"Tiger":"Rivals",scene.Stage==2?1:scene.Stage*2+1,x+92,y+151,140);
            else ui.Actor(Roster.Art[actor],2,x+98,y+154,144);
            ui.Box(x+13,y+9,40,38,Ink,5);
            ui.Words((slot+1).ToString(),x+14,y+7,38,40,23,White);
            ui.Words(Roster.Rounds[scene.Stage]+"  /  "+Roster.Beasts[scene.Stage],x+202,y+11,247,42,21,Sun,TextAnchor.MiddleLeft);
            ui.Words(ticketDates[index],x+442,y+11,233,42,20,Slate,TextAnchor.MiddleRight);
            ui.Words(ticketCaptions[index],x+201,y+48,461,62,30,White,TextAnchor.MiddleLeft);
            ui.Words("나  "+Roster.Names[item.Heroes[item.Seat]]+"    ·    "+item.Heroes.Length+"인",x+203,y+104,198,46,21,Slate,TextAnchor.MiddleLeft);
            string mark=item.Mark<0?"전체 재생":(item.Mark+1)+"타 표시";
            ui.Box(x+411,y+107,248,40,hot?Aqua:Milk,8);
            ui.Words(scene.Hits.Count+"타    /    "+mark,x+416,y+104,236,42,20,Ink);
            if(item.Mark>=0) ui.Box(x+536,y+141,97,5,Chili,2);
            ui.Words("›",x+655,y+42,38,80,40,hot?Aqua:Sun);
        }
    }
}

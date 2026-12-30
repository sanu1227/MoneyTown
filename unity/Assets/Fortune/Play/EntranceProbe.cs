#if FESTIVAL_PROBE
using System.Collections;
using UnityEngine;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        void CheckInviteButton(string expected)
        {
            var texts=GetComponentsInChildren<UnityEngine.UI.Text>();
            var label=System.Array.Find(texts,c=>c.isActiveAndEnabled && c.text==expected);
            CheckThat(label!=null && label.cachedTextGenerator.lineCount==1 &&
                label.cachedTextGenerator.characterCountVisible>=expected.Length &&
                label.cachedTextGenerator.fontSizeUsedForBestFit>=28,"invitation action "+expected);
            if(!Wire.IsInvite(code))
                CheckThat(!System.Array.Exists(texts,c=>c.isActiveAndEnabled && c.text=="친구 방 참가하기"),
                    "no early join prompt");
        }

        IEnumerator CheckDirectInvite()
        {
            var end=new WaitForEndOfFrame();
            CheckThat(internet && code=="" && edit=="" && link==null &&
                !DirectInvite(" -\r\b\t"),"navigation keys do not start typing");
            CheckThat(DirectInvite("m") && code=="M" && edit=="code" && inviteCursor==1 &&
                !DirectInvite("m"),"capture one initial letter");
            yield return end;
            CheckInviteButton("11자리 더 입력하기");
            WriteInvite("bcd-23");
            yield return end;
            CheckThat(code=="MBCD23","partial grouped entry");
            Shot("direct-part");
            edit="";
            CheckThat(DirectInvite("45 wxyz") && !inviteSelected && inviteCursor==Wire.InviteLength &&
                code=="MBCD2345WXYZ" && link==null,"resume typing from previous position");
            yield return end;
            CheckInviteButton("친구 방 참가하기");
            VisibleLines("Enter로 참가   ·   글자를 눌러 수정");
            Shot("direct-ready");
            // No clipboard or network access. Incorrect input must leave the
            // old text intact without arming Enter for an unintended request.
            PasteInternet("wrong");
            yield return end;
            CheckThat(edit=="" && !focusMouse && options[focus].Id=="paste" && !DirectInvite("q") &&
                code=="MBCD2345WXYZ" && link==null,"bad paste never reuses previous code");
            VisibleLines("글자를 눌러 수정할 수 있어.");
            CheckThat(SelectAllInvite() && edit=="code" && replace,"select pasted code without a click");
            WriteInvite("abc");
            CheckThat(code=="ABC" && !replace && !inviteSelected && inviteCursor==3,"replace selected code");
            SimpleClick("nick");
            yield return end;
            CheckThat(edit=="nick" && !DirectInvite("m") && !SelectAllInvite() && code=="ABC","nickname has priority");
            code="";
            edit="";
            PasteInternet("ABCD23");
            yield return end;
            CheckThat(options[focus].Id=="paste" && link==null && code=="","six letters cannot open a new room");
            CheckThat(DirectInvite("0") && code=="0","keep mistyped first character");
            yield return end;
            CheckInviteButton("1번째 글자 고치기");
            EraseInvite(true);
            yield return end;
            CheckThat(code=="" && !inviteSelected && page==Page.Connect && link==null,"direct input cleared");
            Debug.Log("FESTIVAL_DIRECT_INVITE_OK first=1 resume=1 pasteErrors=2 requests=0");
        }

        IEnumerator CheckInviteButtons()
        {
            const string sample="ABCD2345WXYZ";
            var end=new WaitForEndOfFrame();
            var button=options.Find(c=>c.Id=="join" && c.Active).Bounds.center;
            CheckThat(code.Length==0,"blank invitation");
            for(int i=0;i<sample.Length;i++) {
                CheckInviteButton(i==0?"방 코드 입력하기":(sample.Length-i)+"자리 더 입력하기");
                CheckThat(ClickOption(button) && edit=="code" && inviteCursor==i && !inviteSelected &&
                    link==null && page==Page.Connect,"focus first blank "+i);
                if(i==6) Shot("partial");
                WriteInvite(sample.Substring(i,1));
                yield return end;
            }
            CheckInviteButton("친구 방 참가하기");
            for(int i=0;i<sample.Length;i++) {
                SelectInvite(i);
                WriteInvite("01IO".Substring(i%4,1));
                yield return end;
                CheckInviteButton((i+1)+"번째 글자 고치기");
                if(i==6) Shot("invalid");
                if(i%2==0) Select("join");
                else CheckThat(ClickOption(button),"click correction");
                yield return end;
                CheckThat(edit=="code" && inviteCursor==i && inviteSelected && InvalidDigit(code)==i &&
                    link==null && page==Page.Connect,"focus mistyped cell "+i);
                if(i==6) Shot("correct");
                WriteInvite(sample.Substring(i,1));
                CheckThat(code==sample,"restore single digit "+i);
            }
            yield return end;
            CheckInviteButton("친구 방 참가하기");
            Debug.Log("FESTIVAL_INVITE_BUTTON_OK missing=12 typos=12 typed=1 corrected=1");
        }

        // Read labels from the completed canvas, including the final fitted
        // font size. The same pooled Text may hold a different string next frame.
        Vector2 EntryLabel(string text,int minimum,string action=null)
        {
            var line=System.Array.Find(GetComponentsInChildren<UnityEngine.UI.Text>(),
                t=>t.isActiveAndEnabled && t.color.a>=.5f && t.text==text);
            CheckStripLabel(line,text);
            int size=line.cachedTextGenerator.fontSizeUsedForBestFit;
            CheckThat(size>=minimum,page+" text "+text+" size="+size);
            var point=line.rectTransform.anchoredPosition;
            point.y=-point.y;
            if(action!=null) CheckThat(SimpleTarget(action).Contains(point),text+" outside "+action);
            return point;
        }

        void EntryControls(params string[] ids)
        {
            CheckThat(options.Count==ids.Length,page+" actions "+options.Count+" expected "+ids.Length);
            for(int i=0;i<ids.Length;i++) {
                var item=options[i];
                CheckThat(item.Id==ids[i],page+" action "+i+" expected "+ids[i]+" got "+item.Id);
                var b=item.Bounds;
                CheckThat(b.xMin>=0 && b.xMax<=1600 && b.yMin>=0 && b.yMax<=900 &&
                    b.width>=52 && b.height>=52,page+" bounds "+item.Id);
                for(int j=0;j<i;j++)
                    CheckThat(!b.Overlaps(options[j].Bounds),page+" overlap "+item.Id+" and "+options[j].Id);
            }
            CheckThat((uint)focus<options.Count && options[focus].Active,page+" active focus "+focus);
        }

        Rect[] EntryLayout(string[] ids) => System.Array.ConvertAll(ids,SimpleTarget);

        void UnmovedEntries(string[] ids,Rect[] layout)
        {
            for(int i=0;i<ids.Length;i++)
                CheckThat(SimpleTarget(ids[i])==layout[i],page+" moved "+ids[i]);
        }

        void CheckHomeLabels(bool first)
        {
            CheckThat(page==Page.Home && FirstShift==first && !homeExtras && focus==0 && !focusMouse,
                "solo focused on "+(first?"first":"returning")+" visit");
            EntryControls("solo","multi","tutorial","homeMore","settings","pause");
            Activate("shiftMenu");
            CheckThat(!shiftOpen,"adventure options are unavailable on the main menu");
            CheckThat(VisibleLines()==9,"two play choices, tutorial and three home actions");
            EntryLabel("튜토리얼",27,"tutorial");
            EntryLabel("T",22,"tutorial");
            var solo=SimpleTarget("solo");
            var multi=SimpleTarget("multi");
            var one=EntryLabel("1",24,"solo");
            var two=EntryLabel("2",24,"multi");
            var a=EntryLabel("솔로 플레이",32,"solo");
            var b=EntryLabel("멀티 플레이",32,"multi");
            CheckThat(solo.size==multi.size && solo.yMax<multi.yMin && one.x<a.x && two.x<b.x &&
                Vector2.Distance(a-solo.center,b-multi.center)<1 &&
                Vector2.Distance(one-solo.center,two-multi.center)<1,"play button alignment");
            EntryLabel("더 보기",20,"homeMore");
            EntryLabel("F1    설정",20,"settings");
            EntryLabel("종료",20,"pause");
        }

        IEnumerator CheckHomeExtras()
        {
            var end=new WaitForEndOfFrame();
            CheckHomeLabels(false);
            Shot("home");
            bool guide=coaching;
            readStory=false;
            coaching=true;
            Go(Page.Home);
            yield return end;
            CheckHomeLabels(true);
            readStory=true;
            coaching=guide;
            Go(Page.Home);
            yield return end;
            CheckHomeLabels(false);
            Debug.Log("FESTIVAL_HOME_MENU_OK primary=2 visits=2");

            string[] main={"solo","multi","tutorial","homeMore","settings","pause"};
            var layout=EntryLayout(main);
            SimpleClick("homeMore");
            CheckThat(options.Count==0,"retire folded targets");
            yield return end;
            EntryControls("solo","multi","tutorial","book","shelf","turnFilm","nightHome","homeMore","settings","pause");
            CheckThat(homeExtras && options[focus].Id=="book","keyboard reaches first extra");
            UnmovedEntries(main,layout);
            EntryLabel("3   캐릭터 도감",18,"book");
            EntryLabel("F   저장한 장면",18,"shelf");
            EntryLabel("F2   사건 도감",18,"turnFilm");
            EntryLabel("N   모험 · 연습",18,"nightHome");
            EntryLabel("접기",20,"homeMore");
            Shot("home-more");
            var hidden=EntryLayout(new[]{"book","shelf","turnFilm","nightHome"});
            SimpleClick("homeMore");
            yield return end;
            EntryControls(main);
            CheckThat(!homeExtras && options[focus].Id=="homeMore","fold and restore focus");
            foreach(var bounds in hidden)
                CheckThat(!ClickOption(bounds.center) && page==Page.Home,"no invisible extra action");
            Debug.Log("FESTIVAL_HOME_EXTRAS_OK fixed=6 folded=4");
        }

        void CheckDraftTabs(int crew,bool adventure)
        {
            CheckThat(page==Page.Draft && nightMode==adventure && !homeExtras && !shiftOpen &&
                selected==crew && focus==crew && options[focus].Id=="hero"+crew,"mode switch keeps character "+crew);
            EntryControls("hero0","hero1","hero2","hero3","start","back","draftCurrent","nightSwitch","homeMore");
            if(!adventure) {
                Activate("shiftMenu");
                CheckThat(!shiftOpen,"normal draft ignores adventure menu shortcut");
            }
            EntryLabel("캐릭터 선택",36);
            if(!adventure) EntryLabel("3연승하면 우승  ·  남은 팀 체력으로 다음 라운드 진행    ·    난이도 랜덤",21);
            EntryLabel("Enter   게임 시작",26,"start");
            var normal=EntryLabel("일반전",24);
            var tour=EntryLabel("모험",24);
            var tab=SimpleTarget("nightSwitch");
            CheckThat(normal.x<tour.x && Mathf.Abs(normal.y-tour.y)<1 &&
                tab.Contains(normal)==adventure && tab.Contains(tour)!=adventure,"only the other mode is selectable");
            CheckThat(ClickOption(adventure?tour:normal) && selected==crew && focus==crew && nightMode==adventure && page==Page.Draft,
                "confirming the current mode returns to the same character");
        }

        IEnumerator CheckStaffExtras()
        {
            var end=new WaitForEndOfFrame();
            string[] fixedIds={"hero0","hero1","hero2","hero3","start","back","draftCurrent","nightSwitch","homeMore"};
            int crew=selected;
            bool adventure=nightMode;
            CheckDraftTabs(crew,adventure);
            var bounds=EntryLayout(fixedIds);
            SimpleClick("homeMore");
            CheckThat(options.Count==0,"remove old staff controls");
            yield return end;
            if(adventure)
                EntryControls("hero0","hero1","hero2","hero3","start","back","draftCurrent","nightSwitch","coach","origin","shiftMenu","homeMore");
            else EntryControls("hero0","hero1","hero2","hero3","start","back","draftCurrent","nightSwitch","coach","origin","homeMore");
            CheckThat(homeExtras && options[focus].Id=="coach" && selected==crew,"first extra is the guide");
            EntryLabel("게임 시작",26,"start");
            EntryLabel("오프닝 다시 보기",19,"origin");
            var guide=SimpleTarget("coach");
            UnmovedEntries(fixedIds,bounds);
            Shot(adventure?"draft-adventure-options":"draft-options");
            if(adventure) {
                yield return CheckAdventureMenu("shiftBroadcast");
                CheckThat(selected==crew && homeExtras && ShowEnabled && !WaiverOn,"broadcast keeps character");
                yield return CheckAdventureMenu("shiftRegular");
            }
            SimpleClick("homeMore");
            yield return end;
            EntryControls(fixedIds);
            CheckThat(!homeExtras && options[focus].Id=="homeMore" && !ClickOption(guide.center),
                "no invisible guide button");
            SimpleClick("hero"+crew);
            yield return end;
            CheckDraftTabs(crew,adventure);
            Debug.Log("FESTIVAL_DRAFT_MENU_OK mode="+(adventure?"adventure":"normal")+" fixed=9 folded="+(adventure?3:2));
        }

        IEnumerator CheckAdventureMenu(string next)
        {
            var end=new WaitForEndOfFrame();
            int crew=selected;
            focusMouse=false;
            focus=options.FindIndex(c=>c.Id=="shiftMenu");
            SimpleClick("shiftMenu");
            yield return end;
            EntryControls("shiftRegular","shiftBroadcast","shiftWaiver","shiftMenu");
            CheckThat(shiftOpen && !StaffKeys(k=>true) && !HomeNumber(k=>true) &&
                !DirectInvite("m"),"modal owns keys on "+page);
            CheckThat(options[focus].Id==(WaiverOn?"shiftWaiver":ShowEnabled?"shiftBroadcast":"shiftRegular"),
                "current adventure mode focused");
            EntryLabel("특수 규칙",38);
            EntryLabel("기본",24,"shiftRegular");
            EntryLabel("방송 사고",24,"shiftBroadcast");
            EntryLabel("보스 규칙",24,"shiftWaiver");
            EntryLabel("Esc   닫기",19,"shiftMenu");
            for(int i=0;i<options.Count;i++) MoveChoice(1);
            CheckThat(selected==crew,"menu navigation leaves character alone");
            if(page==Page.NightHome && next=="shiftBroadcast") Shot("adventure-settings");
            SimpleClick(next);
            yield return end;
            CheckThat(shiftOpen && ShowEnabled==(next=="shiftBroadcast") && WaiverOn==(next=="shiftWaiver"),
                "mutually exclusive adventure rules "+next);
            SimpleClick(next);
            yield return end;
            CheckThat(shiftOpen && ShowEnabled==(next=="shiftBroadcast") && WaiverOn==(next=="shiftWaiver"),
                "confirming the current rule keeps it "+next);
            SimpleClick("shiftMenu");
            yield return end;
            CheckThat(!shiftOpen && options[focus].Id=="shiftMenu" && selected==crew,
                "close settings back to caller on "+page);
        }

        void CheckDepartureLabels()
        {
            EntryControls("nightSolo","nightInvite","homeMore","nightJournal","nightLeave","shiftMenu");
            EntryLabel("모험",50);
            EntryLabel("솔로 플레이",26,"nightSolo");
            EntryLabel("멀티 플레이",26,"nightInvite");
            EntryLabel("모험 기록",19,"nightJournal");
            EntryLabel("연습",19,"homeMore");
            EntryLabel("뒤로",19,"nightLeave");
            EntryLabel(ShowEnabled || WaiverOn?(WaiverOn?"보스 규칙":"방송 사고")+"    ·    기록·보상 없음":"난이도 랜덤",21);
            EntryLabel("F4   특수 규칙",18,"shiftMenu");
            var solo=SimpleTarget("nightSolo");
            var multi=SimpleTarget("nightInvite");
            CheckThat(solo.size==multi.size && solo.y==multi.y && solo.xMax<multi.xMin,
                "adventure play buttons aligned");
        }

        IEnumerator CheckDeparture()
        {
            var end=new WaitForEndOfFrame();
            SimpleClick("homeMore"); yield return end;
            SimpleClick("nightHome"); yield return end;
            CheckThat(page==Page.NightHome && !homeExtras && focus==0,"adventure opens on solo");
            CheckDepartureLabels();
            string[] main={"nightSolo","nightInvite","homeMore","nightJournal","nightLeave","shiftMenu"};
            var layout=EntryLayout(main);
            Shot("departure");
            SimpleClick("homeMore"); yield return end;
            EntryControls("nightSolo","nightInvite","nightPickRoad","nightTrial","turnFilm",
                "homeMore","nightJournal","nightLeave","shiftMenu");
            CheckThat(homeExtras && options[focus].Id=="nightPickRoad","first practice action focused");
            UnmovedEntries(main,layout);
            EntryLabel("구역 연습",20,"nightPickRoad");
            EntryLabel("보스 연습",20,"nightTrial");
            EntryLabel("F2   사건 도감",18,"turnFilm");
            var practice=SimpleTarget("nightTrial");
            Shot("departure-more");
            SimpleClick("homeMore"); yield return end;
            CheckThat(!homeExtras && options[focus].Id=="homeMore" && !ClickOption(practice.center) &&
                page==Page.NightHome,"no invisible practice action");
            UnmovedEntries(main,layout);
            foreach(string mode in new[]{"shiftBroadcast","shiftWaiver","shiftRegular"}) {
                yield return CheckAdventureMenu(mode);
                CheckDepartureLabels();
                if(mode!="shiftRegular") Shot("departure-"+mode);
            }
            SimpleClick("homeMore"); yield return end;
            SimpleClick("nightTrial"); yield return end;
            CheckThat(page==Page.Draft && bossTrial && !homeExtras && focus==selected,"boss practice keeps selection");
            EntryControls("hero0","hero1","hero2","hero3","start","back","homeMore");
            EntryLabel("보스 연습",20);
            SimpleClick("homeMore"); yield return end;
            EntryControls("hero0","hero1","hero2","hero3","start","back","coach","homeMore");
            CheckThat(options[focus].Id=="coach","practice offers just the guide");
            SimpleClick("homeMore"); yield return end;
            SimpleClick("back"); yield return end;
            CheckThat(page==Page.NightHome && !bossTrial && !homeExtras,"back from boss practice");
            SimpleClick("nightSolo"); yield return end;
            CheckThat(StaffKeys(k=>k==KeyCode.Keypad3),"adventure character by keypad");
            pickedAt=-1;
            yield return end;
            CheckDraftTabs(2,true);
            Shot("nightDraft");
            yield return CheckStaffExtras();
            SimpleClick("nightSwitch"); yield return end;
            CheckDraftTabs(2,false);
            SimpleClick("back"); yield return end;
            CheckThat(page==Page.NightHome,"return to adventure menu after switching to normal mode");
            SimpleClick("nightLeave"); yield return end;
            CheckThat(page==Page.Home && !nightMode && !network && game==null,"return to poster");
            Debug.Log("FESTIVAL_TICKET_OK modes=3 fixed=6 folded=3");
        }

        void CheckHostModes(bool adventure)
        {
            if(adventure)
                EntryControls("nick","open","nightSwitch","hostCurrent","shiftMenu","code","paste","join","mode","back");
            else {
                EntryControls("nick","open","hostCurrent","nightSwitch","code","paste","join","mode","back");
                Activate("shiftMenu");
            }
            CheckThat(page==Page.Connect && internet && nightMode==adventure && !shiftOpen &&
                options[focus].Id=="open",
                "host mode and keyboard focus");
            EntryLabel("멀티 플레이",36);
            EntryLabel("게임 모드",27);
            EntryLabel("방 만들기",26,"open");
            var normal=EntryLabel("일반전",23);
            var tour=EntryLabel("모험",23);
            var tab=SimpleTarget("nightSwitch");
            CheckThat(normal.x<tour.x && Mathf.Abs(normal.y-tour.y)<1 &&
                tab.Contains(normal)==adventure && tab.Contains(tour)!=adventure,"host mode tabs aligned");
            EntryLabel("최대 3라운드",18);
            EntryLabel("6개 구역",18);
            EntryLabel("난이도 랜덤",20);
            CheckThat(SimpleTarget("open").y==SimpleTarget("join").y,"create and join aligned");
        }

        IEnumerator CheckHostEntry()
        {
            var end=new WaitForEndOfFrame();
            CheckThat(!StaffKeys(k=>true),"typing a code does not select a character");
            CheckHostModes(false);
            Shot("connect");
            SimpleClick("nightSwitch"); yield return end;
            CheckHostModes(true);
            Shot("invite");
            yield return CheckAdventureMenu("shiftBroadcast");
            EntryLabel("방송 사고    ·    기록·보상 없음",20);
            Shot("invite-show");
            yield return CheckAdventureMenu("shiftRegular");
            yield return CheckDirectInvite();
            yield return CheckInviteButtons();
            PasteInternet("abcd 2345-wxyz");
            yield return end;
            CheckThat(code=="ABCD2345WXYZ" && InvalidDigit(code)<0 && focus>=0 &&
                options[focus].Id=="join" && link==null,"paste regrouping with explicit join");
            CheckInviteButton("친구 방 참가하기");
            Shot("filled");
            SimpleClick("nightSwitch"); yield return end;
            CheckHostModes(false);
            CheckThat(code=="ABCD2345WXYZ" && link==null,"selection leaves code alone");
            SimpleClick("mode"); yield return end;
            CheckThat(!internet && options.Exists(c=>c.Id=="lan") && !DirectInvite("m"),"local mode available");
            Shot("local");
            SimpleClick("mode"); yield return end;
        }

        IEnumerator CheckTitlePaste()
        {
            var end=new WaitForEndOfFrame();
            int reads=0;
            string value="abcd 2345-wxyz";
            string Read() { reads++; return value; }
            bool Paste(bool right=false) => TitlePaste(k=>k==KeyCode.V,
                k=>k==(right?KeyCode.RightControl:KeyCode.LeftControl),Read);
            CheckThat(!TitlePaste(k=>k==KeyCode.V,k=>false,Read) &&
                !TitlePaste(k=>k==KeyCode.V,k=>k==KeyCode.LeftControl || k==KeyCode.RightAlt,Read) &&
                !TitlePaste(k=>false,k=>true,Read) && reads==0,"no title clipboard polling");
            SimpleClick("settings");
            yield return end;
            CheckThat(menu && !Paste() && reads==0,"settings owns the input");
            SimpleClick("pause");
            yield return end;
            focus=options.FindIndex(c=>c.Id=="multi");
            focusMouse=false;
            yield return end;
            VisibleLines("Ctrl+V   방 코드 붙여넣기");
            Shot("poster-paste");
            focus=options.FindIndex(c=>c.Id=="pause");
            value="abcd23";
            CheckThat(Paste() && reads==1 && page==Page.Home && !network && link==null,
                "six characters stay local on the poster");
            CheckThat(!focusMouse && options[focus].Id=="multi","invalid paste cannot focus quit");
            focus=options.FindIndex(c=>c.Id=="solo");
            value="ABCD-2345-WXY0";
            CheckThat(Paste() && reads==2 && page==Page.Home && !network && link==null,
                "invalid digit never arms join");
            CheckThat(!focusMouse && options[focus].Id=="multi","invalid paste cannot start solo play");
            for(int n=0;n<2;n++) {
                if(n==1) {
                    SimpleClick("homeMore");
                    yield return end;
                    SimpleClick("nightHome");
                    yield return end;
                }
                value=n==0?"abcd-2345-wxyz":"  abcd 2345 wxyz ";
                CheckThat(Paste(n==1) && reads==n+3,"explicit title paste");
                yield return end;
                CheckThat(internet && network && page==Page.Connect && nightMode==(n==1) &&
                    !focusMouse && options[focus].Id=="join" && edit=="" && code=="ABCD2345WXYZ" &&
                    link==null && room==null && !Paste() && reads==n+3,"no request until confirmation");
                VisibleLines("Enter로 참가   ·   글자를 눌러 수정");
                if(n==0) Shot("poster-join");
                SimpleClick("back");
                yield return end;
                CheckThat(page==(n==0?Page.Home:Page.NightHome) && code=="" && !network && link==null,
                    "back clears invitation and returns to its source");
            }
            SimpleClick("nightLeave");
            yield return end;
            CheckThat(page==Page.Home && !nightMode && !network,"exit adventure menu after paste");
            Debug.Log("FESTIVAL_TITLE_PASTE_OK modes=2 invalid=2 reads="+reads+" requests=0");
        }

        IEnumerator CheckEntrance()
        {
            var end=new WaitForEndOfFrame();
            // Keep unrelated desktop motion from moving the keyboard focus.
            var pointer=ticketPointer;
            ticketPointer=previousMouse;
            PracticeRate=0;
            yield return CheckHomeExtras();
            yield return CheckLobbyTickets();
            MoveChoice(1);
            yield return end;
            CheckThat(options[focus].Id=="multi","keyboard advances to multiplayer");
            Select("settings"); yield return end;
            CheckThat(menu && !HomeNumber(k=>true),"no shortcuts under settings");
            CheckMenuTargets();
            Shot("settings");
            Select("pause"); yield return end;
            CheckThat(!menu && options[focus].Id=="multi","settings restores home focus");
            for(int bank=0;bank<2;bank++) {
                for(int key=0;key<3;key++) {
                    KeyCode shortcut=(bank==0?KeyCode.Alpha1:KeyCode.Keypad1)+key;
                    CheckThat(page==Page.Home && HomeNumber(k=>k==shortcut),"home shortcut "+shortcut);
                    yield return end;
                    CheckThat(page==(key==0?Page.Draft:key==1?Page.Connect:Page.Book) &&
                        !HomeNumber(k=>true),"shortcut target "+shortcut);
                    if(key==0) {
                        for(int i=0;i<4;i++) {
                            feedback=i==3?0:2;
                            focusMouse=true;
                            KeyCode number=(bank==0?KeyCode.Alpha1:KeyCode.Keypad1)+i;
                            CheckThat(StaffKeys(k=>k==number) && !focusMouse,"staff keyboard "+number);
                            pickedAt=-1;
                            yield return end;
                            CheckThat(selected==i && options.Exists(c=>c.Id=="start" && c.Active),"staff pass "+i);
                            CheckThat(focus==i && options[focus].Id=="hero"+i,"keep selection under a parked mouse");
                            EntryLabel("Enter   게임 시작",26,"start");
                            if(bank==0) Shot("draft"+i);
                        }
                        feedback=2;
                        CheckThat(StaffKeys(k=>k==KeyCode.RightArrow),"after last employee");
                        yield return end;
                        CheckThat(selected==0 && focus==0 && StaffKeys(k=>k==KeyCode.LeftArrow),"before first employee");
                        yield return end;
                        CheckThat(selected==3 && focus==3,"wrap inside employee row");
                        CheckThat(StaffKeys(k=>k==KeyCode.UpArrow) && options[focus].Id=="draftCurrent" &&
                            selected==3,"up to the current mode leaves the character alone");
                        yield return end;
                        EntryLabel("← →   모드 선택       Enter   확정",24);
                        CheckThat(StaffKeys(k=>k==KeyCode.RightArrow) && options[focus].Id=="nightSwitch" &&
                            !nightMode && selected==3,"right highlights adventure without starting");
                        yield return end;
                        EntryLabel("모험    ·    6개 구역 · 마지막 보스 처치    ·    난이도 랜덤",21);
                        if(bank==0) Shot("draft-mode");
                        Confirm(options[focus].Id); yield return end;
                        CheckDraftTabs(3,true);
                        CheckThat(StaffKeys(k=>k==KeyCode.UpArrow) && StaffKeys(k=>k==KeyCode.LeftArrow) &&
                            options[focus].Id=="nightSwitch" && StaffKeys(k=>k==KeyCode.RightArrow) &&
                            options[focus].Id=="draftCurrent" && StaffKeys(k=>k==KeyCode.LeftArrow) &&
                            options[focus].Id=="nightSwitch","move between mode tabs, not into extras");
                        yield return end;
                        EntryLabel("일반전    ·    3연승하면 우승  ·  남은 팀 체력으로 다음 라운드 진행    ·    난이도 랜덤",21);
                        Confirm(options[focus].Id); yield return end;
                        CheckDraftTabs(3,false);
                        CheckThat(StaffKeys(k=>k==KeyCode.UpArrow),"return to tabs");
                        CheckThat(StaffKeys(k=>k==KeyCode.DownArrow) && focus==3 && selected==3,"back to my character");
                        CheckThat(StaffKeys(k=>k==KeyCode.DownArrow) && options[focus].Id=="start" && selected==3,
                            "down straight to start");
                        MoveChoice(1);
                        yield return end;
                        CheckThat(options[focus].Id=="back" && !StaffKeys(k=>k==KeyCode.LeftArrow),"leave other buttons navigable");
                        EntryLabel("게임 시작",26,"start");
                        Select("hero3"); yield return end;
                        if(bank==0) {
                            yield return CheckStaffExtras();
                            // Switching mode from the open drawer must fold it.
                            SimpleClick("homeMore"); yield return end;
                            SimpleClick("nightSwitch"); yield return end;
                            CheckDraftTabs(3,true);
                        }
                    }
                    if(key==1 && bank==0) yield return CheckHostEntry();
                    if(key==2 && bank==0) Shot("book");
                    Select("back"); yield return end;
                    CheckThat(page==Page.Home && !network && !nightMode && !homeExtras,
                        "return to main menu after "+shortcut);
                }
            }
            yield return CheckDeparture();
            yield return CheckTitlePaste();
            ticketPointer=pointer;
            Debug.Log("FESTIVAL_ENTRANCE_OK shortcuts=6 passes=4 lobbies=8 staffKeys=9 wraps=4");
        }
    }
}
#endif

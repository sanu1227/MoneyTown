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

        void CheckSurveyText()
        {
            CheckThat(CanSurvey && shiftOpen,"survey visible");
            var labels=GetComponentsInChildren<UnityEngine.UI.Text>();
            foreach(int level in Shift.Order) {
                var cell=new ShiftSurvey(SurveyMode,SurveySeats,level);
                string rate=(cell.Wins*.01).ToString("F2",System.Globalization.CultureInfo.InvariantCulture)+"%";
                string time=cell.Seconds<60?cell.Seconds+"초":cell.Seconds/60+"분 "+(cell.Seconds%60).ToString("00")+"초";
                foreach(string expected in new[]{rate,time}) {
                    var label=System.Array.Find(labels,c=>c.isActiveAndEnabled && c.text==expected);
                    CheckThat(label!=null && label.cachedTextGenerator.lineCount==1 &&
                        label.cachedTextGenerator.fontSizeUsedForBestFit>=20,"visible survey value "+expected);
                }
            }
        }

        void CheckTravelRange(SurveyRoute route)
        {
            // Read the survey independently. A new combat rule can move the
            // four-seat average over a half-minute boundary.
            int before=shiftLevel;
            try {
                foreach(int level in Shift.Order) {
                    shiftLevel=level;
                    int Minutes(int seats) => (int)System.Math.Round(
                        new ShiftSurvey(route,seats,level).Seconds/60d,System.MidpointRounding.AwayFromZero);
                    int from=Minutes(2),to=Minutes(4),middle=Minutes(3);
                    CheckThat(from>0 && from<=middle && middle<=to,"survey duration by party size "+route+" / "+level);
                    string span=from==to?from.ToString():from+"~"+to;
                    string actual=TravelRange(route!=SurveyRoute.Quick);
                    CheckThat(actual=="약 "+span+"분","invitation duration "+route+" / "+level+" expected "+span+" got "+actual);
                }
            } finally { shiftLevel=before; }
        }

        IEnumerator CheckSurveyCards()
        {
            var end=new WaitForEndOfFrame();
            int before=CurrentShift;
            for(int mode=0;mode<2;mode++) {
                for(int seats=2;seats<=4;seats++) {
                    Select("shiftParty"+seats); yield return end;
                    CheckThat(SurveySeats==seats && (int)SurveyMode==mode &&
                        CurrentShift==before && !nightMode && !network,"preview only "+mode+" / "+seats);
                    CheckSurveyText();
                    Shot("survey-"+mode+"-"+seats);
                }
                Select("shiftRoute"); yield return end;
            }
        }

        IEnumerator CheckDeparture()
        {
            var end=new WaitForEndOfFrame();
            int was=shiftLevel;
            var labels=new[]{"정규 원정","특집 방송","약관 체험"};
            var modes=new[]{SurveyRoute.Regular,SurveyRoute.Broadcast,SurveyRoute.Contract};
            for(int i=0;i<modes.Length;i++) {
                if(i!=0) { Select(i==1?"shiftBroadcast":"shiftWaiver"); yield return end; }
                foreach(int level in Shift.Order) {
                    Select("shiftMenu"); yield return end;
                    Select("shift"+level); yield return end;
                    CheckThat(page==Page.NightHome && !shiftOpen && ChosenTour==modes[i] && CurrentShift==level,
                        "ticket rule "+modes[i]+" / "+level);
                    var stats=new ShiftSurvey(modes[i],4,level);
                    var texts=GetComponentsInChildren<UnityEngine.UI.Text>();
                    string risk=(stats.Wins/100m).ToString("F2",System.Globalization.CultureInfo.InvariantCulture)+"%";
                    string clock=(stats.Seconds/60)+"분 "+(stats.Seconds%60).ToString("00")+"초";
                    foreach(var value in new[]{risk,clock,labels[i],"막차 원정"}) {
                        var line=System.Array.Find(texts,c=>c.isActiveAndEnabled && c.text.Contains(value));
                        CheckThat(line!=null && line.cachedTextGenerator.lineCount==1 &&
                            line.cachedTextGenerator.fontSizeUsedForBestFit>=(value==clock || value==risk?37:22),
                            "visible departure "+value);
                    }
                    foreach(var l in texts) {
                        if(!l.isActiveAndEnabled || string.IsNullOrEmpty(l.text)) continue;
                        CheckThat(l.cachedTextGenerator.lineCount==1 &&
                            l.cachedTextGenerator.characterCountVisible>=l.text.Length &&
                            l.cachedTextGenerator.fontSizeUsedForBestFit>=18,
                            "ticket line "+l.text+" / "+l.cachedTextGenerator.fontSizeUsedForBestFit);
                    }
                    bool skip=System.Array.Exists(texts,c=>c.isActiveAndEnabled && c.text.Contains("기록 · 보상 제외"));
                    CheckThat(skip==(i!=0) && options[0].Id=="nightInvite","expedition score and default focus");
                    for(int a=0;a<options.Count;a++) {
                        var rect=options[a].Bounds;
                        CheckThat(rect.xMin>=0 && rect.yMin>=0 && rect.xMax<=1600 && rect.yMax<=900,"on ticket "+options[a].Id);
                        for(int b=0;b<a;b++) CheckThat(!rect.Overlaps(options[b].Bounds),"ticket buttons "+options[a].Id+" "+options[b].Id);
                    }
                    if(level==0) Shot("ticket-"+i);
                }
            }
            int motion=feedback;
            feedback=0; yield return end;
            Shot("ticket-still");
            feedback=motion;
            Select("shiftRegular"); yield return end;
            Select("shiftMenu"); yield return end;
            Select("shift"+was); yield return end;
            CheckThat(ChosenTour==SurveyRoute.Regular && CurrentShift==was,"return to ordinary route");
            Debug.Log("FESTIVAL_TICKET_OK routes=3 levels=6 buttons="+options.Count);
        }

        UnityEngine.UI.Text homeTourName;
        readonly UnityEngine.UI.Text[] homeCaptions=new UnityEngine.UI.Text[3],
            homeDurations=new UnityEngine.UI.Text[3];

        IEnumerator CheckHomeTimes()
        {
            int initial=shiftLevel,speed=soloSpeed;
            bool wasSpecial=specialShow,wasWaiver=waiverTour;
            int labels=0,minimum=99;
            var end=new WaitForEndOfFrame();
            try {
                foreach(var route in new[]{SurveyRoute.Regular,SurveyRoute.Broadcast,SurveyRoute.Contract}) {
                    specialShow=route==SurveyRoute.Broadcast;
                    waiverTour=route==SurveyRoute.Contract;
                    foreach(int level in Shift.Order) {
                        shiftLevel=level;
                        soloSpeed=level==0?0:1+level%2;
                        yield return end;
                        string mode=route==SurveyRoute.Regular?"장비 모으기":route==SurveyRoute.Broadcast?"특집 방송":"약관 체험";
                        CheckThat(homeTourName.text==mode && homeTourName.cachedTextGenerator.lineCount==1 &&
                            homeTourName.cachedTextGenerator.fontSizeUsedForBestFit>=18,"tour preview "+mode);
                        int Minutes(SurveyRoute mode,int seats) => (new ShiftSurvey(mode,seats,level).Seconds+30)/60;
                        string Expected(SurveyRoute mode) {
                            int a=Minutes(mode,2),b=Minutes(mode,4);
                            return "약 "+a+(a==b?"":"~"+b)+"분";
                        }
                        string[] expected={Expected(route),"약 "+Minutes(SurveyRoute.Quick,4)+"분",Expected(SurveyRoute.Quick)};
                        for(int row=0;row<3;row++) {
                            CheckThat(homeDurations[row].text==expected[row],"home time "+level+" "+row);
                            foreach(var label in new[]{homeCaptions[row],homeDurations[row]}) {
                                var generator=label.cachedTextGenerator;
                                int size=generator.fontSizeUsedForBestFit;
                                CheckThat(label.isActiveAndEnabled && generator.lineCount==1 &&
                                    generator.characterCountVisible>=label.text.Length && size>=18,
                                    "home caption "+label.text+" size="+size);
                                minimum=Mathf.Min(minimum,size);
                                labels++;
                            }
                        }
                        if(route==SurveyRoute.Regular && level==0) Shot("poster-clock");
                        if(route==SurveyRoute.Broadcast && level==2) Shot("poster-fast");
                    }
                }
            } finally {
                shiftLevel=initial; specialShow=wasSpecial; waiverTour=wasWaiver; soloSpeed=speed;
            }
            yield return end;
            Debug.Log("FESTIVAL_HOME_CLOCK_OK labels="+labels+" minimum="+minimum);
        }

        void CheckDraftStart(string expected)
        {
            var texts=GetComponentsInChildren<UnityEngine.UI.Text>();
            var action=System.Array.Find(texts,x=>x.isActiveAndEnabled && x.text==expected);
            CheckThat(action!=null && action.cachedTextGenerator.lineCount==1 &&
                action.cachedTextGenerator.characterCountVisible>=expected.Length &&
                action.cachedTextGenerator.fontSizeUsedForBestFit>=26,"draft start label "+expected);
        }

        IEnumerator CheckStaffExtras()
        {
            var end=new WaitForEndOfFrame();
            string[] fixedIds={"hero0","hero1","hero2","hero3","start","back","homeMore"};
            int crew=selected;
            bool story=!nightMode;
            var bounds=new Rect[fixedIds.Length];
            CheckThat(!homeExtras && options.Count==bounds.Length,"staff first actions");
            for(int i=0;i<fixedIds.Length;i++) bounds[i]=SimpleTarget(fixedIds[i]);
            focusMouse=false;
            SimpleClick("homeMore");
            CheckThat(options.Count==0,"remove old staff controls");
            yield return end;
            CheckThat(homeExtras && options.Count==(story?10:9) && options[focus].Id=="shiftMenu" &&
                options.Exists(c=>c.Id=="origin")==story && selected==crew,"optional staff controls");
            var coach=SimpleTarget("coach");
            for(int i=0;i<fixedIds.Length;i++)
                CheckThat(SimpleTarget(fixedIds[i])==bounds[i],"keep staff selection in place "+i);
            foreach(var c in options)
                CheckThat(!options.Exists(o=>o.Id!=c.Id && c.Bounds.Overlaps(o.Bounds)),"staff overlap "+c.Id);
            if(story) Shot("draft-options");
            SimpleClick("shiftMenu");
            yield return end;
            CheckThat(shiftOpen && !StaffKeys(k=>true),"difficulty covers crew");
            Select("shiftMenu"); yield return end;
            CheckThat(homeExtras && options[focus].Id=="shiftMenu" && selected==crew,"back from difficulty");
            SimpleClick("homeMore"); yield return end;
            CheckThat(!homeExtras && options[focus].Id=="homeMore" && !ClickOption(coach.center),
                "no invisible setting");
            SimpleClick("hero"+crew); yield return end;
            CheckThat(selected==crew && focus==crew,"start still targets chosen employee");
            Debug.Log("FESTIVAL_DRAFT_MENU_OK fixed=7 folded="+(story?3:2)+" hero="+crew);
        }

        IEnumerator CheckHomeExtras()
        {
            var end=new WaitForEndOfFrame();
            string[] more={"book","shelf","turnFilm","shiftMenu"};
            string[] main={"nightHome","solo","multi","homeMore","settings","pause"};
            var layout=new Rect[main.Length];
            for(int i=0;i<main.Length;i++) layout[i]=SimpleTarget(main[i]);
            CheckThat(!homeExtras && options.Count==main.Length,"only play and essentials on arrival");
            focusMouse=false;
            SimpleClick("homeMore");
            CheckThat(options.Count==0,"retire folded targets");
            yield return end;
            CheckThat(homeExtras && options[focus].Id=="book","keyboard reaches first extra");
            for(int i=0;i<main.Length;i++)
                CheckThat(SimpleTarget(main[i])==layout[i],"stable home control "+main[i]);
            foreach(string action in more) {
                var bounds=SimpleTarget(action);
                CheckThat(!options.Exists(c=>c.Id!=action && c.Bounds.Overlaps(bounds)),"extra control "+action);
            }
            Shot("home-more");
            var before=SimpleTarget("book");
            SimpleClick("homeMore");
            yield return end;
            CheckThat(!homeExtras && options[focus].Id=="homeMore" && options.Count==main.Length,"fold and restore focus");
            CheckThat(!ClickOption(before.center) && page==Page.Home,"no invisible notebook");
            Debug.Log("FESTIVAL_HOME_EXTRAS_OK fixed=6 folded=4");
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
            VisibleLines("Ctrl+V   방 코드 붙이기");
            Shot("poster-paste");
            value="abcd23";
            CheckThat(Paste() && reads==1 && page==Page.Home && !network && link==null,
                "six characters stay local on the poster");
            value="ABCD-2345-WXY0";
            CheckThat(Paste() && reads==2 && page==Page.Home && !network && link==null,
                "invalid digit never arms join");
            for(int n=0;n<2;n++) {
                if(n==1) {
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
                CheckThat(page==Page.Home && code=="" && !network && link==null,"back clears invitation");
            }
            Debug.Log("FESTIVAL_TITLE_PASTE_OK modes=2 invalid=2 reads="+reads+" requests=0");
        }

        IEnumerator CheckEntrance()
        {
            var end=new WaitForEndOfFrame();
            PracticeRate=0;
            CheckThat(!FirstShift && options[focus].Id=="nightHome","returning home focus");
            for(int i=0;i<options.Count;i++) {
                var bounds=options[i].Bounds;
                CheckThat(bounds.xMin>=0 && bounds.xMax<=1600 && bounds.yMin>=0 && bounds.yMax<=900,
                    "home bounds "+options[i].Id);
                for(int j=0;j<i;j++) CheckThat(!bounds.Overlaps(options[j].Bounds),"home overlap "+options[i].Id);
            }
            Shot("home");
            yield return CheckHomeExtras();
            yield return CheckHomeTimes();
            yield return CheckLobbyTickets();
            Select("settings"); yield return end;
            CheckThat(menu && !HomeNumber(k=>true),"no shortcuts under settings");
            CheckMenuTargets();
            Shot("settings");
            Select("pause"); yield return end;
            Select("shiftMenu"); yield return end;
            CheckThat(shiftOpen && !HomeNumber(k=>true),"no shortcuts under difficulty");
            Shot("levels");
            yield return CheckSurveyCards();
            Select("shift0"); yield return end;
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
                            CheckDraftStart("Enter   "+Roster.Names[i]+"로 시작");
                            if(bank==0) Shot("draft"+i);
                        }
                        feedback=2;
                        CheckThat(StaffKeys(k=>k==KeyCode.RightArrow),"after last employee");
                        yield return end;
                        CheckThat(selected==0 && focus==0 && StaffKeys(k=>k==KeyCode.LeftArrow),"before first employee");
                        yield return end;
                        CheckThat(selected==3 && focus==3,"wrap inside employee row");
                        MoveChoice(1); MoveChoice(1);
                        yield return end;
                        CheckThat(options[focus].Id=="back" && !StaffKeys(k=>k==KeyCode.LeftArrow),"leave other buttons navigable");
                        CheckDraftStart("시후로 시작");
                        Select("hero3"); yield return end;
                        if(bank==0) yield return CheckStaffExtras();
                        int crew=selected;
                        // F4 goes directly to difficulty while the choices are folded.
                        Activate("shiftMenu"); yield return end;
                        CheckThat(SurveySeats==4 && SurveyMode==SurveyRoute.Quick && !StaffKeys(k=>true),"solo survey keeps staff");
                        for(int i=0;i<options.Count;i++) MoveChoice(1);
                        CheckThat(selected==crew && focus==2,"no switching employees behind the survey");
                        Select("shiftMenu"); yield return end;
                        MoveChoice(-1); yield return end;
                        CheckThat(crew==3 && selected==2,"employee arrows after closing");
                        Select("hero3"); yield return end;
                    }
                    if(key==1 && bank==0) {
                        CheckThat(!StaffKeys(k=>true),"typing a code does not select an employee");
                        Shot("connect");
                        Select("shiftMenu"); yield return end;
                        CheckThat(SurveySeats==2 && SurveyMode==SurveyRoute.Quick && !DirectInvite("m"),"pre-room sample");
                        Select("shiftMenu"); yield return end;
                        Select("nightSwitch"); yield return end;
                        CheckThat(nightMode,"connect can select expedition");
                        Shot("invite");
                        Select("shiftMenu"); yield return end;
                        Select("shiftBroadcast"); yield return end;
                        Select("shiftMenu"); yield return end;
                        CheckThat(ShowEnabled && ChosenTour==SurveyRoute.Broadcast,"broadcast invitation");
                        CheckTravelRange(SurveyRoute.Broadcast);
                        Shot("invite-show");
                        Select("shiftMenu"); yield return end;
                        Select("shiftBroadcast"); yield return end;
                        Select("shiftMenu"); yield return end;
                        yield return CheckDirectInvite();
                        yield return CheckInviteButtons();
                        PasteInternet("abcd 2345-wxyz");
                        yield return end;
                        CheckThat(code=="ABCD2345WXYZ" && InvalidDigit(code)<0 && focus>=0 &&
                            options[focus].Id=="join" && link==null,"paste regrouping with explicit join");
                        CheckInviteButton("친구 방 참가하기");
                        Shot("filled");
                        Select("nightSwitch"); yield return end;
                        CheckThat(code=="ABCD2345WXYZ" && !nightMode,"selection leaves code alone");
                        Select("mode"); yield return end;
                        CheckThat(!internet && options.Exists(c=>c.Id=="lan") && !DirectInvite("m"),"local mode available");
                        Shot("local");
                        Select("mode"); yield return end;
                    }
                    if(key==2 && bank==0) Shot("book");
                    Select("back"); yield return end;
                }
            }
            Select("nightHome"); yield return end;
            Shot("departure");
            CheckThat(!homeExtras && options.Count==6 && options[0].Id=="nightInvite","simple departure");
            var solo=SimpleTarget("nightSolo");
            SimpleClick("homeMore"); yield return end;
            CheckThat(homeExtras && options.Count==12 && SimpleTarget("nightSolo")==solo,"practice and special routes");
            var practice=SimpleTarget("nightTrial");
            Shot("departure-more");
            SimpleClick("homeMore"); yield return end;
            CheckThat(!ClickOption(practice.center) && page==Page.NightHome,"no invisible practice");
            yield return CheckDeparture();
            CheckTravelRange(SurveyRoute.Regular);
            CheckTravelRange(SurveyRoute.Quick);
            Select("shiftMenu"); yield return end;
            CheckThat(SurveySeats==4 && SurveyMode==SurveyRoute.Regular,"night default");
            Select("shiftBroadcast"); yield return end;
            CheckThat(SurveyMode==SurveyRoute.Broadcast && ShowEnabled && !WaiverOn,"broadcast stats");
            CheckSurveyText();
            Shot("survey-show");
            Select("shiftWaiver"); yield return end;
            CheckThat(SurveyMode==SurveyRoute.Contract && WaiverOn && !ShowEnabled,"contract stats");
            CheckSurveyText();
            CheckTravelRange(SurveyRoute.Contract);
            Shot("survey-waiver");
            Select("shiftWaiver"); yield return end;
            Select("shiftMenu"); yield return end;
            Select("nightSolo"); yield return end;
            CheckThat(page==Page.Draft && nightMode,"expedition draft");
            CheckThat(StaffKeys(k=>k==KeyCode.Keypad3),"night employee by keypad");
            pickedAt=-1;
            yield return end;
            CheckThat(selected==2 && focus==2,"night employee retained");
            CheckDraftStart("Enter   원정 출발");
            Shot("nightDraft");
            yield return CheckStaffExtras();
            bossTrial=true;
            Select("shiftMenu"); yield return end;
            CheckThat(!CanSurvey && !options.Exists(c=>c.Id=="shiftParty4"),"no guide rates for practice");
            Shot("survey-practice");
            Select("shiftMenu"); yield return end;
            bossTrial=false;
            Select("back"); yield return end;
            Select("nightLeave"); yield return end;
            CheckThat(page==Page.Home && !nightMode && !network && game==null,"back to poster");
            yield return CheckTitlePaste();
            Debug.Log("FESTIVAL_ENTRANCE_OK shortcuts=6 passes=4 lobbies=8 staffKeys=9 wraps=4");
        }
    }
}
#endif

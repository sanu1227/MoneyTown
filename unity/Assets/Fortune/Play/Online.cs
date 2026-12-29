using System;
using System.IO;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        IRoomLink link;
        Report room;
        string address=Wire.Local,code="",problem="",invite="";
        string nickname="";
        const int MaxNickname=6;
        float launchingUntil,retryAt;
        bool startingRelay,resuming,replace,creating;
        bool internet=true;
        float waitingSince,closeUntil;
        bool Hosting => network && internet && room!=null && room.Self==0;
        string ExitLabel => Hosting?(Clock<closeUntil?"정말 닫기":"방 닫기"):"방 나가기";
        string RelayPath => Path.GetFullPath(Path.Combine(Application.dataPath,"..","Relay","FortuneRelay.exe"));

        string DisplayInvite(string value)
        {
#if FESTIVAL_PROBE
            // Keep short-lived test credentials out of captured screens.
            if(!string.IsNullOrEmpty(kind) && Wire.IsInvite(value)) return "ABCD-2345-WXYZ";
#endif
            return Wire.ShowInvite(value);
        }

        void RoomBrowser(bool online)
        {
            network=true;
            internet=online;
            code=invite=problem="";
            closeUntil=0;
            Go(Page.Connect);
            focus=1;
        }

        void RetryConnection()
        {
            Go(Page.Connect);
            readingFocus=creating?"open":"join";
        }

        static string ThisHost()
        {
            string local=Wire.Local;
            try {
                foreach(var nic in NetworkInterface.GetAllNetworkInterfaces()) {
                    if(nic.OperationalStatus!=OperationalStatus.Up || nic.NetworkInterfaceType==NetworkInterfaceType.Loopback) continue;
                    var properties=nic.GetIPProperties();
                    foreach(var u in properties.UnicastAddresses) {
                        var ip=u.Address;
                        if(ip.AddressFamily!=AddressFamily.InterNetwork) continue;
                        var bytes=ip.GetAddressBytes();
                        if(bytes[0]==10 || (bytes[0]==192 && bytes[1]==168) || (bytes[0]==172 && bytes[1]>=16 && bytes[1]<=31)) {
                            string candidate=ip+":"+Wire.Port;
                            if(local==Wire.Local) local=candidate;
                            foreach(var gateway in properties.GatewayAddresses)
                                if(gateway.Address.AddressFamily==AddressFamily.InterNetwork && !gateway.Address.Equals(System.Net.IPAddress.Any))
                                    return candidate;
                        }
                    }
                }
            } catch(Exception) { }
            return local;
        }

        static string InviteAddress(string input,Func<string> local)
        {
            if(!Wire.TryAddress(input,out Uri endpoint) || !endpoint.IsLoopback) return input;
            if(!Wire.TryAddress(local(),out Uri host) || host.IsLoopback) return input;
            string address=host.Host+":"+endpoint.Port;
            return endpoint.Scheme=="ws"?address:"wss://"+address;
        }

        void BeginLink(string operation)
        {
            if(operation=="resume" && (room==null || Hosting || link!=null)) return;
            if(operation!="resume") recovery.Reset();
            Uri uri=null;
            if(!internet && !Wire.TryAddress(address,out uri)) { Say("중계소 주소를 확인해 줘."); return; }
            if(operation=="join" && !(internet?Wire.IsInvite(code):Wire.IsCode(code))) {
                if(internet) InviteFocus();
                else Say("LAN 방 코드 6자리를 확인해 줘.");
                return;
            }
            if(internet && (!File.Exists(RelayPath) || !File.Exists(Path.Combine(Path.GetDirectoryName(RelayPath),"FestivalTransit.exe")))) {
                Say("연결 파일이 없어. 압축을 폴더째 풀고 실행해 줘.");
                return;
            }
            resuming=operation=="resume";
            creating=operation=="create";
            waitingSince=Clock;
            noticeUntil=0;
            link?.Dispose();
            var request=Request.Opening(operation,creating?null:code,resuming?room.Ticket:null,nickname,selected);
            request.Party=creating && nightMode && specialShow;
            request.Waiver=creating && nightMode && waiverTour;
            request.Value=Request.RandomDifficulty;
            request.Expedition=creating && nightMode;
            request.Shelf=journal.Book.Shelf;
            request.Pin=journal.Book.Pin;
            request.Veteran=journal.Book.Shifts>=72;
#if FESTIVAL_PROBE
            if(kind=="guest" && Arg("result-gap")=="yes") {
                int bytes=Wire.Utf8.GetByteCount(Wire.Encode(request));
                CheckThat(nickname==LongGuest && nickname.Length==MaxNickname && bytes<=1024,"long name in room request");
                if(resuming) Debug.Log("FESTIVAL_LONG_RETURN chars="+nickname.Length+" bytes="+bytes);
            }
#endif
            if(internet) link=new FriendsLink(RelayPath,request);
            else link=new RoomLink(uri,request);
            Go(Page.Waiting);
        }

        void StartLocalRelay()
        {
            string exe=RelayPath;
            if(!File.Exists(exe)) { Say("중계소 폴더가 없어. 주소로 접속하거나 PC 빌드를 사용해 줘."); return; }
            address=Wire.Local;
            try {
                // Only started after a deliberate LAN-host button press. It exits when all rooms close.
                var args=new System.Diagnostics.ProcessStartInfo(exe,"--urls http://0.0.0.0:"+Wire.Port+" --temporary") {
                    CreateNoWindow=true,UseShellExecute=false,WindowStyle=System.Diagnostics.ProcessWindowStyle.Hidden,
                    WorkingDirectory=Path.GetDirectoryName(exe)
                };
                using(var proc=System.Diagnostics.Process.Start(args)) { }
                launchingUntil=Clock+20;
                retryAt=Clock+.65f;
                startingRelay=true;
                Go(Page.Waiting);
            } catch(Exception) { Say("중계소를 열 수 없어. 주소와 실행 파일을 확인해 줘."); }
        }

#if FESTIVAL_PROBE
        // Only report timing and public phase counters. Room identity, names
        // and tickets stay out of logs, even in a failed Internet check.
        float nextPulse;
        int pulsePhase=-1;
        void TracePulse(Report view,int length)
        {
            var s=view?.State;
            if(!internet || !view.Playing || s?.Night?.Key!=23) return;
            float age=Clock-reportAt;
            if(Clock<nextPulse && age<2 && pulsePhase==(int)s.Phase) return;
            nextPulse=Clock+3;
            pulsePhase=(int)s.Phase;
            int online=Array.FindAll(view.Seats,p=>p.Online).Length;
            Debug.Log("FESTIVAL_PULSE utc="+(int)DateTime.UtcNow.TimeOfDay.TotalMilliseconds+" tick="+s.Now+
                " phase="+s.Phase+" age="+(int)(age*1000)+" bytes="+length+" online="+online+" hold="+view.ReturnSeconds);
        }
#endif
        Func<string,string,bool> chooseLaunch;

        bool EarlierFlight(string first,string last)
        {
#if FESTIVAL_PROBE
            launchCandidates++;
#endif
            // Rare burst only. Decode on the Unity thread, outside the inbox
            // lock. If either message is unusable the normal latest path wins.
            try {
                var next=Wire.Decode<Report>(last);
                var hit=next?.State?.Latest;
                if(hit==null || hit.Delta>=0 || hit.At==game.Latest?.At || next.State.Now<hit.At+HitBeat.Flight)
                    return false;
                var start=Wire.Decode<Report>(first);
                if(!ReportInbox.FlightPair(room,start,next,Present,HitBeat.Flight) || !start.IsValid() || !next.IsValid())
                    return false;
#if FESTIVAL_PROBE
                splitLaunch++;
                if(launchCandidates==2) thirdLaunch++;
                if(start.State.Phase==Phase.Replay) splitFinish++;
#endif
                return true;
            } catch(Exception) { return false; }
        }

        // Local presentation only. A real earlier packet always wins.
        // Never hold up input, rejoin, or a slow renderer for a cosmetic pose.
        float arrivalFlight;
        float FirstReportTick(Report next,float delta)
        {
            if(feedback==0 || resuming || delta>1f/Frame.Rate || !next.Playing ||
                room.Run!=next.Run || room.Self!=next.Self || room.Code!=next.Code ||
                room.Ticket!=next.Ticket || room.Pace!=next.Pace || room.Show!=null || next.Show!=null)
                return 0;
            return RoomContact.FirstFlight(game,next.State,Present,Clock-reportAt);
        }

        void UpdateLink()
        {
            arrivalFlight=0;
            if(page==Page.Lost && room!=null && recovery.BeginIfDue(Clock)) {
                BeginLink("resume");
                if(link==null) recovery.Cancel();
            }
            if(startingRelay && link==null && Clock>=retryAt) BeginLink("create");
            if(link==null) return;
            if(chooseLaunch==null) chooseLaunch=EarlierFlight;
            bool live=InFight && room?.State==game && game.Turn!=null && !game.Picking && !ShowingHistory &&
                !resuming && !link.Closed && !menu && screenView==null;
#if FESTIVAL_PROBE
            launchCandidates=0;
#endif
            string raw=link.Take(live?chooseLaunch:null);
#if FESTIVAL_PROBE
            // Deliberately drop reports so the real heartbeat timeout and
            // automatic return path are exercised, not a mock room.
            if(silenceReports && page==Page.Game && !Hosting) raw=null;
#endif
            if(raw!=null) {
                try {
                    var report=Wire.Decode<Report>(raw);
                    if(report!=null && report.Protocol!=Wire.Protocol) {
                        Lost(Wire.VersionError,false);
                        return;
                    }
                    if(report==null || !report.IsValid() || internet!=Wire.IsInvite(report.Code)) {
                        Lost(string.IsNullOrEmpty(report?.Error)?"중계소 응답을 읽지 못했어.":report.Error,
                            internet && resuming && report?.Retry==true);
                        return;
                    }
                    if(creating && nightMode && !report.Expedition) {
                        Lost("이 서버에서는 모험을 플레이할 수 없습니다.",false);
                        return;
                    }
                    if(room==null && creating && nightMode && (waiverTour && !report.Waiver || specialShow && !report.Party)) {
                        Lost("이 중계소에선 선택한 체험을 열 수 없어. 새 중계소로 열어 줘.",false);
                        return;
                    }
                    if(resuming && !Rejoin.SameSeat(room,report)) {
                        Lost("원래 자리를 확인하지 못했어. 방장에게 새 코드를 받아 줘.",false);
                        return;
                    }
#if FESTIVAL_PROBE
                    TracePulse(report,Wire.Utf8.GetByteCount(raw));
                    TrackStrikeReport(report,resuming);
#endif
                    float flight=live?FirstReportTick(report,Time.unscaledDeltaTime):0;
                    reportAt=Clock;
                    recovery.Received(Clock);
                    if(resuming) recoveredUntil=Clock+2.4f;
                    startingRelay=false;
                    bool returned=resuming, resumeAuto=returned && automatic;
                    resuming=false;
                    if(room==null) {
                        if(internet) invite=Wire.ShowInvite(report.Code);
                        else {
                            string host=InviteAddress(address,ThisHost);
                            invite=host+"#"+report.Code;
                        }
                    }
                    if(page==Page.Lobby && room!=null && !report.Playing && !room.Playing &&
                        RandomRoom!=(report.RandomLevel && report.NewRules))
                        Say(report.NewRules?"난이도가 다시 무작위로 정해집니다. 다시 준비해 주세요.":
                            "이전 버전 참가자가 있어 보통으로 고정됐습니다. 다시 준비해 주세요.");
                    else if(page==Page.Lobby && room!=null && room.Pace!=report.Pace && !report.Playing)
                        Say(report.PaceRules?"동작 속도   "+PaceLabel(report.Pace)+"   /   다시 준비해 주세요.":
                            "이전 버전 참가자가 있어 속도를 1배로 변경했습니다. 다시 준비해 주세요.");
                    else if(page==Page.Lobby && room!=null && room.Level!=report.Level && !report.Playing)
                        Say("난이도 변경   ·   "+Shift.Names[report.Level]+"   /   다시 준비해 주세요.");
                    else if(page==Page.Lobby && room!=null && !report.Playing &&
                        (room.Waiver!=report.Waiver || room.Party!=report.Party))
                        Say((report.Waiver?"보스 규칙":report.Party?"방송 사고":"기본 모험")+" 변경   /   다시 준비해 주세요.");
                    code=report.Code;
                    room=report;
                    nightMode=room.Expedition;
                    selected=room.Seats[room.Self].Hero;
                    me=room.Self;
                    float shown=page==Page.Game && sentRun==room.Run?Present:0;
#if FESTIVAL_PROBE
                    if(shown>0 && room.Playing && screenView==null) CheckRoomFlight(room.State,shown);
#endif
                    displayAt=Clock;
                    if(!room.Playing) {
                        if(page!=Page.Lobby) {
                            if(game!=null) { game=null; ClearOdds(); }
                            Go(Page.Lobby);
                        }
                    } else {
                        if(page!=Page.Game || sentRun!=room.Run) {
                            if(sentRun!=room.Run) ClearOdds();
                            sentRun=room.Run;
                            lastPhase=lastShot=-1;
                            Go(Page.Game);
                            automatic=resumeAuto;
                        }
                        game=room.State;
                        if(returned) SyncReturnContact();
                        arrivalFlight=flight;
                        // A packet one tick behind the fractional view must not replay contact.
                        displayAt-=Mathf.Clamp(shown-game.Now,0,ReportWindow*DisplayRate)/(Frame.Rate*DisplayRate);
                    }
                } catch(Exception) { Lost("중계 자료 형식이 달라. 같은 버전인지 확인해 줘.",false); return; }
            }
            if(link!=null && internet && page==Page.Waiting && Clock-waitingSince>32) {
                Lost("연결이 오래 걸려. 인터넷 상태를 확인하고 다시 시도해 줘.",true);
                return;
            }
            // Internet guests receive a heartbeat at least every 1.5 s, even
            // at results. An open pipe alone doesn't mean the room is alive.
            if(link!=null && internet && !Hosting && page==Page.Game && Clock-reportAt>=8) {
                Lost("중계 소식이 멈췄어. 연결을 다시 확인해 줘.",true);
                return;
            }
            if(link!=null && link.Closed) {
                if(startingRelay && Clock<launchingUntil) {
                    link.Dispose();
                    link=null;
                    retryAt=Clock+.65f;
                } else if(internet) {
                    Lost(Hosting?"인터넷 연결이 끊겨 방이 닫혔어. 새 방을 만들어 줘.":
                        room!=null?"방장과 연결이 끊겼어. 인터넷 연결을 확인해 줘.":"인터넷 방에 연결할 수 없어. 다시 시도해 줘.",true);
                } else Lost(room!=null?"중계가 끊겼어. 다시 접속해 봐.":"연결 실패. 주소와 중계소 실행을 확인해 줘.",true);
            }
        }

        void Lost(string why,bool canReturn)
        {
#if FESTIVAL_PROBE
            if(room?.State?.Night?.Key==23 && internet)
                Debug.Log("FESTIVAL_REPORT_STOP utc="+(int)DateTime.UtcNow.TimeOfDay.TotalMilliseconds+" phase="+
                    room.State.Phase+" tick="+room.State.Now+" closed="+link?.Closed+" age="+(int)((Clock-reportAt)*1000));
#endif
            bool retry=page==Page.Game || recovery.Dialing;
            startingRelay=false;
            link?.Dispose();
            link=null;
            if(!canReturn || room==null || !room.Playing || Hosting) {
                room=null;
                if(internet && creating) code="";
            }
            if(room==null) recovery.Reset();
            else if(retry) recovery.Queue(Clock);
            else recovery.Cancel();
            resuming=false;
            recoveredUntil=0;
            problem=why;
            Go(Page.Lost);
        }

        void RequestExit()
        {
            if(page==Page.Waiting) {
                if(resuming) {
                    recovery.Cancel();
                    Lost("복귀를 취소했어. 경기 중에 다시 시도할 수 있어.",true);
                    return;
                }
                link?.Dispose();
                link=null;
                startingRelay=false;
                RetryConnection();
                return;
            }
            if(Hosting && room.Seats.Length>1 && Clock>=closeUntil) {
                closeUntil=Clock+3;
                Say("친구들도 나가게 돼. 닫으려면 한 번 더 눌러 줘.");
                return;
            }
            ExitRoom();
        }

        void ExitRoom()
        {
            recovery.Reset();
            resuming=false;
            recoveredUntil=0;
            closeUntil=noticeUntil=0;
            code=invite="";
            if(link!=null) _=link.Leave();
            link=null;
            room=null;
            game=null;
            local=null;
            startingRelay=false;
            network=false;
            sentRun=0;
            ClearOdds();
            Go(fromAdventureMenu && page==Page.Connect?Page.NightHome:Page.Home);
        }

        // A report can arrive after the last paint but before a button click.
        // Never use that click to approve rules the player could not yet see.
        int visibleRun=-1,visibleRules;
        bool visibleReady;
        int CurrentRules => Shift.Confirmation(room.Level,room.Party,room.Waiver,room.Pace,RandomRoom);
        bool RandomRoom => room.RandomLevel && room.NewRules;
        bool LobbyApprovalCurrent => page==Page.Lobby && room!=null && visibleRun==room.Run &&
            visibleRules==CurrentRules && visibleReady==room.Seats[me].Ready;

        void Ready(bool lobby=false)
        {
            if(room==null || link==null) return;
            if(page==Page.Lobby && !LobbyApprovalCurrent) {
                Say("방 설정이 바뀌었습니다. 다시 확인해 주세요.");
                return;
            }
            var mine=room.Seats[me];
            if(room.Expedition && (room.Shelf&journal.Book.Shelf)!=journal.Book.Shelf)
                _=link.Command("restock",journal.Book.Shelf,room.Run);
            if(room.CanRegroup) {
                bool undo=lobby?mine.Lobby:mine.Ready;
                _=link.Command("next",undo?0:lobby?2:1,room.Run);
            } else if(!lobby) _=link.Command("ready",mine.Ready?0:1,room.Run,CurrentRules);
        }

        void OnlineAction(string id)
        {
            switch(id) {
                case "mode": RoomBrowser(!internet); break;
                case "open": BeginLink("create"); break;
                case "join": BeginLink("join"); break;
                case "lan": StartLocalRelay(); break;
                case "ready": Ready(); break;
                case "roomSpeed":
                    if(page==Page.Lobby && room!=null && me==0 && room.PaceRules && link!=null)
                        _=link.Command("pace",(room.Pace+1)%3,room.Run);
                    break;
                case "regroup": Ready(true); break;
                case "copy":
                    CopyInvitation(value=>GUIUtility.systemCopyBuffer=value); break;
                case "copyCode":
                    GUIUtility.systemCopyBuffer=code;
                    Say("방 코드 여섯 자리를 복사했어."); break;
                case "resume": recovery.Cancel(); BeginLink("resume"); break;
                case "cancelRecovery": CancelRecovery(); break;
                case "retry": RetryConnection(); break;
                case "code":
                    if(internet) InviteFocus();
                    else { edit=id; replace=true; }
                    break;
                case "host": case "nick": edit=id; replace=true; nicknameComposing=false; break;
                case "paste":
                    var clip=(GUIUtility.systemCopyBuffer??"").Trim();
                    if(internet) { PasteInternet(clip); break; }
                    PasteLan(clip);
                    break;
            }
        }

        void PasteLan(string text)
        {
            edit="";
            focusMouse=false;
            int split=text.LastIndexOf('#');
            string key=split<0?text:text.Substring(split+1);
            string host=split<0?address:text.Substring(0,split);
            if(!Wire.IsCode(key) || !Wire.TryAddress(host,out _)) {
                focus=Mathf.Max(0,options.FindIndex(c=>c.Id=="paste"));
                Say("중계소 주소와 방 코드 6자리를 확인하세요.");
                return;
            }
            address=host;
            code=key.ToUpperInvariant();
            focus=Mathf.Max(0,options.FindIndex(c=>c.Id=="join"));
            noticeUntil=0;
        }

        // A paste is an explicit gesture. Don't even inspect the clipboard
        // on focus, launch, invalid chords, or while another panel owns input.
        bool TitlePaste(Func<KeyCode,bool> down,Func<KeyCode,bool> held,Func<string> read)
        {
            if((page!=Page.Home && page!=Page.NightHome) || menu || shiftOpen || keyEditor ||
                film!=null || albumOpen || link!=null || room!=null || edit!="" ||
                !down(KeyCode.V) || !(held(KeyCode.LeftControl) || held(KeyCode.RightControl)) ||
                held(KeyCode.LeftAlt) || held(KeyCode.RightAlt)) return false;
            if(!Wire.ReadInvite(read(),out string key)) {
                string multi=page==Page.NightHome?"nightInvite":"multi";
                focusMouse=false;
                focus=Mathf.Max(0,options.FindIndex(c=>c.Id==multi));
                Say("방 코드 12자리를 확인하세요.");
                return true;
            }
            nightMode=page==Page.NightHome;
            RoomBrowser(true);
            code=key;
            readingFocus="join";
            noticeUntil=0;
            return true;
        }

        void PasteInternet(string text)
        {
            if(!Wire.ReadInvite(text,out var key)) {
                // Enter after a failed paste must never create a room or
                // submit the previous code while the user reads the notice.
                edit="";
                focus=Mathf.Max(0,options.FindIndex(c=>c.Id=="paste"));
                focusMouse=false;
                Say(Wire.IsCode(text)?"6자리 코드는 LAN에서 사용하세요.":"방 코드 12자리를 복사하세요.");
                return;
            }
            code=key;
            edit="";
            focus=options.FindIndex(c=>c.Id=="join");
            if(focus<0) focus=0;
            focusMouse=false;
            noticeUntil=0;
        }

        bool nicknameComposing;
        void NicknameInput(string typed,string composition,bool backspace,bool enter,bool paste)
        {
            bool wasComposing=nicknameComposing;
            nicknameComposing=!string.IsNullOrEmpty(composition);
            if(backspace && !wasComposing && !nicknameComposing) {
                nickname=replace || nickname.Length==0?"":nickname.Substring(0,nickname.Length-1);
                replace=false;
            }
            // A committed syllable and Return can arrive in the same frame.
            EnterNickname(typed,paste);
            if(enter && !nicknameComposing) edit="";
        }

        void Typing()
        {
            bool host=edit=="host";
            bool enter=Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
            bool paste=Input.GetKeyDown(KeyCode.V) && (Input.GetKey(KeyCode.LeftControl)||Input.GetKey(KeyCode.RightControl));
            string typed=paste?(GUIUtility.systemCopyBuffer??"").Trim():Input.inputString;
            if(edit=="nick") {
                NicknameInput(typed,Input.compositionString,Input.GetKeyDown(KeyCode.Backspace),enter,paste);
                return;
            }
            if(paste && !host) { OnlineAction("paste"); return; }
            if(!host && internet) {
                InviteKeys();
                if(enter) BeginLink("join");
                return;
            }
            string value=host?address:code;
            if(Input.GetKeyDown(KeyCode.Backspace)) {
                value=replace || value.Length<1 ? "" : value.Substring(0,value.Length-1);
                replace=false;
            }
            foreach(char c in typed) {
                if(c>126 || !(char.IsLetterOrDigit(c) || (host && ":./[]-_".Contains(c.ToString())))) continue;
                if(replace || paste) { value="";replace=false;paste=false; }
                if(value.Length<(host?128:6)) value+=c;
            }
            if(host) address=value; else code=value.ToUpperInvariant();
            if(enter) {
                if(host) edit="";
                else BeginLink("join");
            }
        }

        void EnterNickname(string text,bool pasted)
        {
            if(pasted && (!Wire.IsName(text) || text.Length>MaxNickname)) {
                Say("별명은 최대 6자입니다. 문자, 숫자, _와 -를 쓸 수 있습니다.");
                return;
            }
            foreach(char c in text) {
                if(!char.IsLetterOrDigit(c) && c!='-' && c!='_') continue;
                if(replace || pasted) { nickname=""; replace=pasted=false; }
                if(nickname.Length<MaxNickname) nickname+=c;
            }
        }

        void Field(string id,string text,string hint,float x,float y,float width)
        {
            bool active=Area(id,x,y,width,72) || edit==id;
            ui.Box(x,y,width,72,active?Sun:Slate,9);
            ui.Box(x+4,y+4,width-8,64,Ink,9);
            string suffix=edit==id && Clock%1<.55f?"|":"";
            string painted=string.IsNullOrEmpty(text)?hint:text;
            ui.Words(painted+suffix,x+20,y+1,width-40,68,26,string.IsNullOrEmpty(text)?Slate:White,TextAnchor.MiddleLeft);
        }

        void Connect()
        {
            Title(internet?"인터넷  /  2~4인":"LAN  /  직접 연결","멀티 플레이",
                internet?"":"중계소 주소와 방 코드 6자리를 입력하세요.");
            ui.Words("내 별명",913,106,137,65,25,Aqua);
            string composing=edit=="nick"?Input.compositionString:"";
            Field("nick",replace && !string.IsNullOrEmpty(composing)?composing:nickname+composing,"최대 6자 · 비우면 캐릭터 이름",1059,102,452);
            if(internet) InternetPanel();
            else {
                LocalPanel();
                Button("nightSwitch",nightMode?"모험   ›   일반전으로":"일반전   ›   모험으로",1154,198,358,59,nightMode?Sun:Milk,22);
                ShiftButton(784,198,343,59);
            }
            Button("mode",internet?"LAN · 직접 연결":"인터넷 방으로",79,768,268,67,Indigo,22);
            if(internet) ui.Words("v"+Application.version,384,769,871,63,22,Milk);
            BackButton("back");
        }

        void LocalPanel()
        {
            ui.Box(73,283,1452,397,Ink,14,.90f);
            ui.Words("중계소 주소",115,311,611,54,28,Aqua,TextAnchor.MiddleLeft);
            Field("host",address,"주소:포트 또는 wss://주소",111,384,700);
            Button("open","이 주소에 방 만들기",116,489,360,72,Sun,27);
            Button("lan","내 PC에 LAN 방 열기",490,489,326,72,White,24);
            ui.Words("이 PC에서 중계소를 실행합니다. 신뢰할 수 있는 네트워크에서만 여세요.",116,576,695,76,21,Milk,TextAnchor.MiddleLeft);
            ui.Box(855,324,3,306,Slate);
            ui.Words("초대받은 방",914,311,482,54,28,Aqua,TextAnchor.MiddleLeft);
            Field("code",code,"6자리 코드",912,384,322);
            Button("paste","초대 붙여넣기",1256,385,220,68,White,23);
            Button("join","참가하기",913,489,557,72,Sun);
            ui.Words("다른 PC에서 접속할 때는 주소도 붙여넣으세요.",918,576,548,76,21,Milk,TextAnchor.MiddleLeft);
        }

        void BackButton(string id) { Button(id,"뒤로",1318,768,205,67,White,24); }

        void Signal()
        {
            if(room!=null) { ReturnPanel(); return; }
            bool wait=page==Page.Waiting;
            string progress=internet?(creating?"방을 여는 중":"친구 방을 찾는 중"):
                startingRelay?"내 PC에서 중계소 여는 중":"중계소에 연결 중";
            string sub=internet?"iroh 공개 중계망에 연결하고 있어. 잠시만 기다려 줘.":address;
            Title(internet?"멀티 플레이":"직접 연결",wait?progress+new string('.',1+(int)(Clock*3)%3):"입장 안내",
                wait?sub:problem);
            ui.Art("Broadcast",0,625,282,350,350);
            if(!wait) Button("retry",internet?"인터넷 방으로":"주소 다시 입력",493,705,377,79,Sun);
            Button("exit",wait?"연결 취소":"처음으로",wait?631:901,705,313,79,White);
        }

        void ChooseHero(int hero)
        {
            if(page!=Page.Lobby || room==null || link==null || room.Seats[me].Ready) return;
            if(Array.Exists(room.Seats,p=>p.Hero==hero && p.Ready)) { Say("이미 준비를 마친 직원이야."); return; }
            _=link.Command("choose",hero);
        }

        int shownReady=-1;
        readonly float[] punchedAt={-1,-1,-1,-1};

        // Reports replace the seats array. Animate a new ready mark on the
        // printed hero number, never on the order that friends joined in.
        void ObserveReady(int mask,int total)
        {
            if(shownReady==mask) return;
            int fresh=shownReady<0 || menu || shiftOpen?0:mask & ~shownReady;
            for(int i=0;i<4;i++) {
                int bit=1<<i;
                if((fresh & bit)!=0) punchedAt[i]=Clock;
                else if(shownReady<0 || (mask & bit)==0) punchedAt[i]=-1;
            }
            shownReady=mask;
            if(fresh!=0) Tone(PunchCue,.42f,.94f+.045f*total);
        }

        static int ReadyPose(bool ready,float age,int effects,out float lift)
        {
            lift=0;
            if(!ready) return 0;
            if(effects<2 || age<0 || age>=.38f) return 2;
            lift=age<.26f?Hop(age/.26f)*14:Hop((age-.26f)/.12f)*3;
            return CardPose(age,effects);
        }

        void SeatTicket(float x,int number,bool ready,float lift=0)
        {
            const int w=216;
            float y=577+lift*.38f;
            int paper=ready?Aqua:Sun;
            ui.Box(x,y,w,49,paper);
            for(int i=0;i<=1;i++) ui.Oval(x+i*w,y+24,15,15,Ink);
            for(int i=0;i<4;i++) ui.Box(x+55,y+4+i*11,3,7,Ink);
            if(ready) {
                var mid=new Vector2(x+29,y+32);
                ui.Line(new Vector2(x+20,y+23),mid,6,Ink);
                ui.Line(mid,new Vector2(x+43,y+15),6,Ink);
            } else {
                ui.Words(number.ToString(),x+11,y-1,40,48,28,Ink);
            }
            ui.Words(ready?"준비 완료":"교환 수락",x+59,y-1,w-68,48,24,Ink);
        }

        // Requests are attached to the character numbers printed on the cards.
        // A friend's join order can be different after a trade or a rematch.
        static string TradeName(Seat owner)
        {
            string hero=Roster.Names[owner.Hero];
            return string.IsNullOrEmpty(owner.Name) || owner.Name==hero ? hero : hero+"("+owner.Name+")";
        }

        static string PaceLabel(int pace) => pace==1?"1.5배":pace==2?"2배":"1배";

        bool RoomSpeedButton(float x,float width)
        {
            bool owner=me==0 && room.PaceRules;
            bool hot=Area("roomSpeed",x,746,width,80,owner);
            if(hot) ui.Box(x-6,741,width+12,93,Aqua,14);
            int y=hot?743:746;
            int paper=hot?Sun:owner?room.Pace==0?Milk:Aqua:Indigo;
            ui.Badge(x,y,width,80,paper,13);
            string text=(room.PaceRules?"동작 속도  ":"구버전  ")+PaceLabel(room.Pace);
            ui.Words(text,x+8,y,width-16,78,25,owner?Ink:room.Pace>0?Aqua:Milk);
            return hot || (!owner && focusMouse && new Rect(x,746,width,80).Contains(previousMouse));
        }

        float copiedCodeUntil;
        bool CanCopyRoom => internet && page==Page.Lobby && !menu && !shiftOpen && Wire.IsInvite(room?.Code);

        bool CopyChord(Func<KeyCode,bool> down,Func<KeyCode,bool> held) =>
            CanCopyRoom && down(KeyCode.C) && (held(KeyCode.LeftControl) || held(KeyCode.RightControl));

        // Keyboard and the full ticket share the same explicit copy action.
        void CopyInvitation(Action<string> write)
        {
            if(page!=Page.Lobby || menu || shiftOpen) return;
            if(internet) {
                if(!CanCopyRoom) return;
                write(Wire.ShowInvite(room.Code));
                copiedCodeUntil=Clock+2.7f;
            } else {
                write(invite);
                Say("중계소 주소와 방 코드를 복사했어.");
            }
        }

        string WaitingName(int seat)
        {
            var guest=room.Seats[seat];
            bool ambiguous=RoleName(guest.Name);
            for(int i=0;i<room.Seats.Length;i++)
                if(i!=seat && room.Seats[i].Name==guest.Name) ambiguous=true;
            if(!ambiguous) return guest.Name;

            // Lobby numbers select costumes. In combat the same player has
            // a seat number, even after a costume swap.
            return (page==Page.Lobby?(guest.Hero+1)+"번 ":(seat+1)+"P ")+Roster.Names[guest.Hero];
        }

        string LobbyPrompt(int ready,int last)
        {
            string next=room.Seats.Length==1?"친구에게 방 코드를 보내세요. 2명부터 시작할 수 있습니다.":
                last<0?"전원 준비 완료":
                ready+1<room.Seats.Length?"모두 준비하면 시작합니다.":
                last==me?"나만 준비하면 시작합니다.":WaitingName(last)+" 준비 대기 중";
            return next+"     ·     방장이 나가면 방이 닫힙니다.";
        }

        void LobbyCode()
        {
            bool valid=Wire.IsInvite(room.Code),done=Clock<copiedCodeUntil;
            bool hot=Area("copy",78,119,1026,83,valid);
            if(hot) ui.Box(71,112,1040,99,Aqua,16);
            ui.Box(78,126,1026,82,Ink,13);
            ui.Box(78,119,1026,82,hot?Sun:Milk,13);
            ui.Words("방 코드",92,120,157,78,33,Ink);
            for(int y=128;y<195;y+=14) ui.Box(254,y,3,8,Ink,0,.48f);
            ui.Oval(255,119,18,18,Ink);
            ui.Oval(255,201,18,18,Ink);
            ui.Words(valid?DisplayInvite(room.Code):"연결 중",271,117,581,82,51,Ink);
#if FESTIVAL_PROBE
            roomCodeLabel=ui.LastDropText;
#endif
            ui.Box(870,128,218,63,done?PrintGreen:Ink,9);
            ui.Words(done?"복사 완료":"Ctrl+C   복사",874,127,210,62,25,done?White:hot?Sun:Aqua);
#if FESTIVAL_PROBE
            copyLabel=ui.LastDropText;
#endif
        }

        void Lobby()
        {
            var mine=room.Seats[me];
            int ready=0,last=-1,mask=0;
            for(int i=0;i<room.Seats.Length;i++) {
                if(room.Seats[i].Ready) { ready++; mask|=1<<room.Seats[i].Hero; }
                else last=i;
            }
            ObserveReady(mask,ready);
            visibleRun=room.Run;
            visibleRules=CurrentRules;
            visibleReady=mine.Ready;
            Title(room.Expedition?"모험  /  대기실":"일반전  /  대기실",
                internet?null:"방 코드   "+room.Code,internet?LobbyPrompt(ready,last):"초대 주소    "+invite);
#if FESTIVAL_PROBE
            roomPromptLabel=ui.LastDropText;
#endif
            ui.Words(RandomRoom?"난이도 랜덤":"난이도 고정  ·  "+Shift.Names[room.Level],390,52,405,57,25,Milk,Left);
            if(room.Party || room.Waiver)
                ui.Words(AdventureWarning,841,52,669,57,26,Sun,Right);
            ui.Badge(1135,119,387,81,Ink);
            ui.Words("준비   "+ready+" / "+room.Seats.Length+"명",1143,120,367,77,32,Aqua);
#if FESTIVAL_PROBE
            roomReadyLabel=ui.LastDropText;
#endif
            Button("ready",mine.Ready?"준비 취소":"준비 완료",84,746,internet?406:290,80,Sun);
            if(internet) LobbyCode();
            string requests=null;
            int single=0;
            for(int hero=0;hero<4;hero++) {
                float x=78+hero*368;
                Seat owner=null;
                foreach(var candidate in room.Seats) if(candidate.Hero==hero) owner=candidate;
                bool self=owner==mine,offer=owner!=null && owner.Want==mine.Hero+1;
                bool free=owner==null,asked=mine.Want==hero+1;
                bool hot=Area("pick"+hero,x,281,333,366,!mine.Ready && (free || !owner.Ready));
                int edge=offer || hot?Aqua:self || asked?Sun:Ink;
                ui.Box(x+2,288,333,366,Ink,15);
                ui.Box(x,281,333,366,edge,15);
                ui.Box(x+6,287,321,354,Ink,12);
                ui.StaffPhoto(hero,x+7,289,319,226,self || !free && owner.Ready,free);
                float age=punchedAt[hero]<0?-1:Clock-punchedAt[hero];
                int pose=ReadyPose(!free && owner.Ready,age,feedback,out float lift);
                ui.Oval(x+168,511,184-2*lift,19,Ink,0,.18f);
                ui.Crew(hero,pose,x+168,519,202,hero>1,lift,opacity:free?.52f:1);
                ui.Box(x+8,289,117,34,Ink,7);
                ui.Words((hero+1)+"    "+Roster.Names[hero],x+11,288,110,34,20,White);
                if(internet && owner==room.Seats[0]) {
                    ui.Box(x+235,289,84,34,Ink,7);
                    ui.Words("방장",x+235,288,84,34,20,Sun);
                }
                if(!free && room.Expedition && owner.Pin>0) {
                    ui.Badge(x+31,470,272,43,owner.Veteran?Sun:Milk,9);
                    ui.Words(NightCatalog.Badge[owner.Pin-1],x+41,470,252,40,21,Ink);
                }
                string who=free?"빈자리":(self?"나  /  ":"")+owner.Name;
                ui.StaffPin(hero,x+40,548,59,-7-lift);
                ui.Words(who,x+76,516,232,61,28,self?Sun:White);
                if(!free && owner.Ready) {
                    SeatTicket(x+58,hero+1,true,lift);
                } else if(offer && !mine.Ready) {
                    SeatTicket(x+58,hero+1,false);
                    single=requests==null?hero+1:0;
                    if(requests!=null) requests+="    ·    ";
                    requests+=(hero+1)+"  "+TradeName(owner);
                } else {
                    string status=free?(mine.Ready?"참가 가능":"선택하기"):
                        asked?"요청 취소":self?"내 캐릭터":mine.Ready?"준비 대기":"교환 요청";
                    ui.Words(status,x+12,576,304,48,23,asked?Sun:Slate);
                }
            }
            string hint=mine.Ready?"준비를 취소하면 캐릭터를 바꿀 수 있습니다.":
                requests!=null?"받은 요청     "+requests+"        "+(single>0?single+"번으로 교환 수락":"교환할 캐릭터 번호를 누르세요."):
                mine.Want>0?Roster.Names[mine.Want-1]+" 교환 요청 중    ·    "+mine.Want+"번으로 취소":
                "1~4   캐릭터 선택     ·     다른 사람의 캐릭터를 선택해 교환 요청";
            if(!internet) {
                Button("copy","초대 복사",396,746,213,80,Aqua,26);
                Button("copyCode","코드만 복사",632,746,192,80,White,24);
            }
            if(RoomSpeedButton(internet?519:847,internet?268:186))
                hint=!room.PaceRules?"최신 버전에서만 속도를 바꿀 수 있습니다.":
                    (me==0?"변경 시 전원 준비 취소":"방장만 변경 가능")+"     선택 시간과 다시 보기 속도는 유지됩니다.";
            if(Clock<noticeUntil) {
                ui.Badge(244,664,1112,60,Sun,14);
                ui.Words(notice,270,665,1060,56,25,Ink);
            } else ui.Words(hint,77,667,1442,53,23,requests!=null || mine.Want>0?Sun:Milk);
            ShiftButton(internet?814:1056,746,internet?365:238,80);
            Button("exit",ExitLabel,internet?1208:1317,746,internet?310:201,80,Clock<closeUntil?Chili:White,26);
        }
    }
}

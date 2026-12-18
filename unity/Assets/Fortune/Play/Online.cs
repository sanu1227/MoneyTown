using System;
using System.IO;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        RoomLink link;
        Report room;
        string address=Wire.Local,code="",problem="",invite="";
        string nickname="";
        const int MaxNickname=6;
        float launchingUntil,retryAt;
        bool startingRelay,resuming,replace;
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

        void BeginLink(string operation)
        {
            if(!Wire.TryAddress(address,out Uri uri)) { Say("중계소 주소를 확인해 줘."); return; }
            if(operation=="join" && !Wire.IsCode(code)) { Say("6자리 방 코드를 확인해 줘. 0, 1, I, O는 쓰지 않아."); return; }
            resuming=operation=="resume";
            link?.Dispose();
            link=new RoomLink(uri,new Request {
                Protocol=Wire.Protocol,Op=operation,Code=code,Hero=selected,Name=nickname,Ticket=resuming?room.Ticket:null
            });
            Go(Page.Waiting);
        }

        void StartLocalRelay()
        {
            string exe=Path.GetFullPath(Path.Combine(Application.dataPath,"..","Relay","FortuneRelay.exe"));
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

        void UpdateLink()
        {
            if(startingRelay && link==null && Clock>=retryAt) BeginLink("create");
            if(link==null) return;
            string raw=link.Take();
            if(raw!=null) {
                try {
                    var report=Wire.Decode<Report>(raw);
                    if(report!=null && report.Protocol!=Wire.Protocol) {
                        Lost(Wire.VersionError,false);
                        return;
                    }
                    if(report==null || !report.IsValid()) {
                        Lost(string.IsNullOrEmpty(report?.Error)?"중계소 응답을 읽지 못했어.":report.Error,false);
                        return;
                    }
                    startingRelay=false;
                    if(room==null) {
                        string host=(address==Wire.Local || address=="localhost") ? ThisHost() : address;
                        invite=host+"#"+report.Code;
                    }
                    code=report.Code;
                    room=report;
                    selected=room.Seats[room.Self].Hero;
                    me=room.Self;
                    float shown=page==Page.Game && sentRun==room.Run?Present:0;
                    displayAt=Clock;
                    if(!room.Playing) {
                        if(page!=Page.Lobby) Go(Page.Lobby);
                    } else {
                        if(page!=Page.Game || sentRun!=room.Run) {
                            sentRun=room.Run;
                            lastPhase=lastShot=-1;
                            Go(Page.Game);
                        }
                        game=room.State;
                        // A packet one tick behind the fractional view must not replay contact.
                        displayAt-=Mathf.Clamp(shown-game.Now,0,1.5f)/Frame.Rate;
                    }
                } catch(Exception) { Lost("중계 자료 형식이 달라. 같은 버전인지 확인해 줘.",false); return; }
            }
            if(link!=null && link.Closed) {
                if(startingRelay && Clock<launchingUntil) {
                    link.Dispose();
                    link=null;
                    retryAt=Clock+.65f;
                } else Lost(room!=null?"중계가 끊겼어. 다시 접속해 봐.":"연결 실패. 주소와 중계소 실행을 확인해 줘.",true);
            }
        }

        void Lost(string why,bool canReturn)
        {
            startingRelay=false;
            link?.Dispose();
            link=null;
            if(!canReturn || room==null || !room.Playing) room=null;
            problem=why;
            Go(Page.Lost);
        }

        void ExitRoom()
        {
            if(link!=null) _=link.Leave();
            link=null;
            room=null;
            game=null;
            local=null;
            startingRelay=false;
            network=false;
            sentRun=0;
            Go(Page.Home);
        }

        void Ready()
        {
            if(room==null || link==null) return;
            _=link.Command("ready",room.Seats[me].Ready?0:1);
        }

        void OnlineAction(string id)
        {
            switch(id) {
                case "open": BeginLink("create"); break;
                case "join": BeginLink("join"); break;
                case "lan": StartLocalRelay(); break;
                case "ready": Ready(); break;
                case "copy":
                    GUIUtility.systemCopyBuffer=invite;
                    Say("중계소 주소와 방 코드를 복사했어."); break;
                case "copyCode":
                    GUIUtility.systemCopyBuffer=code;
                    Say("방 코드 여섯 자리를 복사했어."); break;
                case "resume": BeginLink("resume"); break;
                case "retry": Go(Page.Connect); break;
                case "code": case "host": case "nick": edit=id; replace=true; break;
                case "paste":
                    var clip=GUIUtility.systemCopyBuffer.Trim();
                    int split=clip.LastIndexOf('#');
                    string key=split<0?clip:clip.Substring(split+1);
                    if(!Wire.IsCode(key)) { Say("복사한 초대 정보가 올바르지 않아."); break; }
                    if(split>0) {
                        var addr=clip.Substring(0,split);
                        if(!Wire.TryAddress(addr,out _)) { Say("중계소 주소를 확인해 줘."); break; }
                        address=addr;
                    }
                    code=key.ToUpperInvariant();
                    edit="";
                    Say("초대 정보가 들어왔어. 주소를 확인하고 참가해 줘.");
                    break;
            }
        }

        void Typing()
        {
            bool host=edit=="host";
            if(edit=="nick") {
                if(Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.KeypadEnter)) { edit=""; return; }
                bool clip=Input.GetKeyDown(KeyCode.V) && (Input.GetKey(KeyCode.LeftControl)||Input.GetKey(KeyCode.RightControl));
                if(Input.GetKeyDown(KeyCode.Backspace) && string.IsNullOrEmpty(Input.compositionString))
                    nickname=replace || nickname.Length==0?"":nickname.Substring(0,nickname.Length-1);
                EnterNickname(clip?GUIUtility.systemCopyBuffer.Trim():Input.inputString,clip);
                return;
            }
            string value=host?address:code;
            if(Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.KeypadEnter)) { edit="";return; }
            bool paste=Input.GetKeyDown(KeyCode.V) && (Input.GetKey(KeyCode.LeftControl)||Input.GetKey(KeyCode.RightControl));
            if(paste && !host) { OnlineAction("paste"); return; }
            if(Input.GetKeyDown(KeyCode.Backspace)) {
                value=replace || value.Length<1 ? "" : value.Substring(0,value.Length-1);
                replace=false;
            }
            string typed=paste?GUIUtility.systemCopyBuffer.Trim():Input.inputString;
            foreach(char c in typed) {
                if(c>126 || !(char.IsLetterOrDigit(c) || (host && ":./[]-_".Contains(c.ToString())))) continue;
                if(replace || paste) { value="";replace=false;paste=false; }
                if(value.Length<(host?128:6)) value+=c;
            }
            if(host) address=value; else code=value.ToUpperInvariant();
        }

        void EnterNickname(string text,bool pasted)
        {
            if(pasted && (!Wire.IsName(text) || text.Length>MaxNickname)) {
                Say("별명은 글자와 숫자, 밑줄과 붙임표로 여섯 자까지 써 줘.");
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
            Title("친구랑 한판","어디서 만날까?","같은 중계소에 접속하고 6자리 방 코드를 나누면 돼. 친구와 같은 버전으로 시작해 줘.");
            ui.Words("내 별명",913,106,137,65,25,Aqua);
            string composing=edit=="nick"?Input.compositionString:"";
            Field("nick",replace && !string.IsNullOrEmpty(composing)?composing:nickname+composing,"비우면 선수 이름  ·  최대 6자",1059,102,452);
            ui.Box(73,283,1452,397,Ink,14,.90f);
            ui.Words("중계소 주소",115,311,611,54,28,Aqua,TextAnchor.MiddleLeft);
            Field("host",address,"주소:포트 또는 wss://주소",111,384,700);
            Button("open","이 주소에 방 만들기",116,489,360,72,Sun,27);
            Button("lan","내 PC에 LAN 방 열기",490,489,326,72,White,24);
            ui.Words("LAN 방은 내 PC에서 중계소를 실행해. 신뢰하는 내부망에서만 열어 줘.",116,576,695,76,21,Milk,TextAnchor.MiddleLeft);
            ui.Box(855,324,3,306,Slate);
            ui.Words("초대받은 방",914,311,482,54,28,Aqua,TextAnchor.MiddleLeft);
            Field("code",code,"6자리 코드",912,384,322);
            Button("paste","초대 붙여넣기",1256,385,220,68,White,23);
            Button("join","참가하기",913,489,557,72,Sun);
            ui.Words("다른 PC라면 초대 주소까지 붙여넣어 줘.",918,576,548,76,21,Milk,TextAnchor.MiddleLeft);
            BackButton("back");
        }

        void BackButton(string id) { Button(id,"뒤로",1318,768,205,67,White,24); }

        void Signal()
        {
            bool wait=page==Page.Waiting;
            Title("중계석",wait?(startingRelay?"내 PC에서 중계소 여는 중":resuming?"원래 자리로 돌아가는 중":"중계소에 연결 중"):"잠시 중계가 끊겼어",
                wait?address:problem);
            ui.Art("Broadcast",0,625,282,350,350);
            if(!wait) Button(room!=null?"resume":"retry",room!=null?"원래 자리로 복귀":"주소 다시 입력",493,705,377,79,Sun);
            Button("exit",wait?"연결 취소":"처음으로",wait?631:901,705,313,79,White);
        }

        void ChooseHero(int hero)
        {
            if(page!=Page.Lobby || room==null || link==null || room.Seats[me].Ready) return;
            if(Array.Exists(room.Seats,p=>p.Hero==hero && p.Ready)) { Say("이미 준비를 마친 선수야."); return; }
            _=link.Command("choose",hero);
        }

        void Lobby()
        {
            var mine=room.Seats[me];
            Title("대기실  /  끈 하나","방 코드   "+room.Code,
                "2명 이상 모두 준비하면 출발!    "+invite);
            int ready=0;
            foreach(var p in room.Seats) if(p.Ready) ready++;
            ui.Badge(1166,98,347,73,Ink);
            ui.Words("준비   "+ready+" / "+room.Seats.Length+"명",1175,100,323,64,31,Aqua);
            Button("ready",mine.Ready?"준비 취소":"준비 완료",84,746,290,80,Sun);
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
                ui.Box(x+7,289,319,226,free?Indigo:Colors[hero],12);
                ui.Actor(Roster.Art[hero],!free && owner.Ready?2:0,x+168,519,225,hero>1,opacity:free?.52f:1);
                ui.Box(x+8,294,124,44,Ink,7);
                ui.Words((hero+1)+"    "+Roster.Names[hero],x+11,293,117,43,20,White);
                string who=free?"빈자리":(self?"나  /  ":"")+owner.Name;
                ui.Words(who,x+15,516,300,61,29,self?Sun:White);
                string status=free?(mine.Ready?"참가 가능":"선택하기"):owner.Ready?"준비 완료":
                    offer?"교환 수락":asked?"요청 취소":self?"내 선수":mine.Ready?"준비 중":"교환 요청";
                ui.Words(status,x+12,576,304,48,23,asked?Sun:offer || (!free && owner.Ready)?Aqua:Slate);
            }
            string hint=mine.Ready?"준비를 취소하면 선수를 바꿀 수 있어.":mine.Want>0?
                Roster.Names[mine.Want-1]+" 선수에게 교환 요청을 보냈어. 준비하면 요청이 취소돼.":
                "숫자 1~4 또는 클릭으로 선수 선택    ·    서로의 선수를 고르면 자리가 바뀌어.";
            ui.Words(hint,77,667,1442,53,23,mine.Want>0?Sun:Milk);
            Button("copy","초대 복사",399,746,252,80,Aqua,26);
            Button("copyCode","코드만 복사",676,746,244,80,White,24);
            Button("exit","나가기",1285,746,233,80,White,26);
        }
    }
}

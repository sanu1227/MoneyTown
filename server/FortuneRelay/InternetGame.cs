using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;
using Sillyeok;

namespace FestivalRelay;

// A single room lives in the hosting player's game process tree. The helper
// transports only game frames. Neither child needs an HTTP or LAN listener.
internal static class InternetGame
{
    const string Offline="인터넷 중계망에 연결하지 못했어. 연결을 확인하고 다시 시도해 줘.";
    const string NoRoom="방을 찾을 수 없어. 코드가 맞는지, 방장이 아직 기다리고 있는지 확인해 줘.";
    const string Closed="방장이 방을 닫았어. 새 방 코드를 받아서 다시 만나자.";
    const string Invalid="방 정보가 맞지 않아. 모두 같은 버전으로 다시 접속해 줘.";
    const string Missing="인터넷 연결 파일이 없어. 게임 압축을 폴더째 다시 풀어 줘.";
    const string Unavailable="인터넷 연결을 시작하지 못했어. 게임 폴더와 인터넷 연결을 확인해 줘.";

    // The internet room runs on this single loop. Its Hit list rotates after
    // twelve entries, but every new contact has its own Impact instance.
    internal struct GuestUpdates
    {
        Impact previous;
        bool next;

        internal bool Due(Rooms.Client host,bool input)
        {
            var hit=host.Room.Session?.State.Latest;
            bool launch=hit!=null && hit!=previous;
            previous=hit;
            // Skip one quiet tick after any send. At 2x that one tick is the
            // entire flight, so never defer a new action or an input.
            bool send=input || launch || next;
            next=!send;
            return send;
        }
    }

    static string Fail(string reason) => Wire.Encode(new Report {
        Protocol=Wire.Protocol,Error=reason,Retry=reason is Offline or Unavailable or NoRoom
    });

    static string NewCode() => new(Enumerable.Range(0,Wire.InviteLength)
        .Select(_=>Wire.Alphabet[RandomNumberGenerator.GetInt32(Wire.Alphabet.Length)]).ToArray());

    // Two routing bits tell guests which relay to use. The other 58 random
    // bits form a bearer invitation. Never reuse this identity across rooms.
    static int Region(string code) => Wire.Alphabet.IndexOf(code[0])/8;
    static string Via(string code,int region) =>
        Wire.Alphabet[region*8+(Wire.Alphabet.IndexOf(code[0])%8)] + code.Substring(1);

    static string OpenTransport(bool host,string code)
    {
        byte[] key=Rfc2898DeriveBytes.Pbkdf2(Via(code,0),"Sillyeok/Friends/v1"u8,150000,HashAlgorithmName.SHA256,32);
        var mode=host?"host":"guest"+Region(code);
        return mode+" "+Convert.ToHexString(key);
    }

    static Request Decode(string text)
    {
        if(string.IsNullOrEmpty(text) || text.Length>1024) return null;
        try { return Wire.Decode<Request>(text); }
        catch(JsonException) { return null; }
    }

    public static async Task Run()
    {
        if(!Console.IsInputRedirected || !Console.IsOutputRedirected) return;
        Console.InputEncoding=Console.OutputEncoding=Wire.Utf8;
        using var input=new StreamReader(Console.OpenStandardInput(),Wire.Utf8);
        try {
            var hello=Decode(await input.ReadLineAsync().WaitAsync(TimeSpan.FromSeconds(10)));
            if(hello?.Protocol!=Wire.Protocol) { Console.WriteLine(Fail(Wire.VersionError)); return; }
            bool host=hello.Op=="create";
            if(!host && (hello.Op is not ("join" or "resume") || !Wire.IsInvite(hello.Code))) {
                Console.WriteLine(Fail("인터넷 방 코드 12자리를 확인해 줘."));
                return;
            }

            var binary=Path.Combine(AppContext.BaseDirectory,"FestivalTransit.exe");
            if(!File.Exists(binary)) { Console.WriteLine(Fail(Missing)); return; }
            using var transit=new Process { StartInfo=new ProcessStartInfo(binary) {
                UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=AppContext.BaseDirectory,
                RedirectStandardInput=true,RedirectStandardOutput=true,
                StandardInputEncoding=Wire.Utf8,StandardOutputEncoding=Wire.Utf8
            }};
            if(!transit.Start()) { Console.WriteLine(Fail(Unavailable)); return; }
            try {
                var code=host?NewCode():hello.Code;
                var pipe=transit.StandardInput;
                pipe.AutoFlush=true;
                await pipe.WriteLineAsync(OpenTransport(host,code));
                var local=input.ReadLineAsync();
                var ready=transit.StandardOutput.ReadLineAsync().WaitAsync(TimeSpan.FromSeconds(23));
                if(await Task.WhenAny(ready,local)==local) return;
                var ack=await ready;
                if(ack==null || !ack.StartsWith("READY ",StringComparison.Ordinal) ||
                    !int.TryParse(ack.AsSpan(6),out int region) || (uint)region>=4) {
                    Console.WriteLine(Fail(ack=="NO_ROOM"?NoRoom:Offline));
                    return;
                }
                if(host) await Host(hello,Via(code,region),transit,input,local);
                else await Guest(hello,transit,input,local);
            } finally {
                try { transit.StandardInput.Close(); } catch(IOException) { }
                try { await transit.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(3)); }
                catch(TimeoutException) { if(!transit.HasExited) transit.Kill(); }
            }
        } catch(Exception e) when(e is IOException or ObjectDisposedException) {
            // A closed parent pipe also ends the room. No packet data in logs.
        } catch(Exception e) when(e is ArgumentException or TimeoutException or InvalidOperationException or
            System.ComponentModel.Win32Exception or UnauthorizedAccessException or JsonException) {
            try { Console.WriteLine(Fail(e is TimeoutException?Offline:Unavailable)); } catch(IOException) { }
        }
    }

    static async Task Host(Request hello,string code,Process transit,StreamReader input,Task<string> local)
    {
        var rooms=new Rooms(invite:code);
        var owner=rooms.Enter(hello);
        if(owner.error!=null) { Console.WriteLine(Fail(owner.error)); return; }
        var self=new Peer(owner.player,owner.id);
        var friends=new Dictionary<int,Peer>();
        var pipe=transit.StandardInput;
        bool changed=false;
        Console.WriteLine(self.Snapshot(rooms));

        void Remove(int index,bool close)
        {
            if(friends.Remove(index,out var p)) rooms.Exit(p.Player,p.Id);
            if(close) pipe.WriteLine(index+" -");
        }

        void Handle(int index,string text)
        {
            if(text=="-") { Remove(index,false); return; }
            var packet=Decode(text);
            if(friends.TryGetValue(index,out var seat)) {
                if(packet==null || !rooms.Receive(seat.Player,seat.Id,packet)) Remove(index,true);
                else if(packet.Op!="ping") changed=true;
                return;
            }
            if(packet==null || packet.Op is not ("join" or "resume") || packet.Code!=code) {
                Remove(index,true);
                return;
            }
            var joined=rooms.Enter(packet);
            if(joined.error!=null) {
                pipe.WriteLine(index+" "+Fail(joined.error));
                Remove(index,true);
                return;
            }
            var friend=new Peer(joined.player,joined.id,packet.SupportsPatches);
            friends.Add(index,friend);
            pipe.WriteLine(index+" "+friend.Snapshot(rooms));
        }

        using var timer=new PeriodicTimer(TimeSpan.FromMilliseconds(1000/Frame.Rate));
        var tick=timer.WaitForNextTickAsync().AsTask();
        var incoming=transit.StandardOutput.ReadLineAsync();
        var updates=new GuestUpdates();
        while(true) {
            await Task.WhenAny(local,incoming,tick);
            if(local.IsCompleted) {
                var request=Decode(await local);
                if(request==null || request.Op=="leave" || !rooms.Receive(self.Player,self.Id,request)) break;
                changed=true;
                local=input.ReadLineAsync();
            }
            if(incoming.IsCompleted) {
                var line=await incoming;
                if(!Split(line,out int index,out string text)) { Console.WriteLine(Fail(Offline)); return; }
                Handle(index,text);
                incoming=transit.StandardOutput.ReadLineAsync();
            }
            if(tick.IsCompleted) {
                if(!await tick) break;
                tick=timer.WaitForNextTickAsync().AsTask();
                rooms.Tick();
                var mine=self.Snapshot(rooms);
                if(!string.IsNullOrEmpty(mine)) Console.WriteLine(mine);
                if(!updates.Due(self.Player,changed)) continue;
                changed=false;
                foreach(var (index,p) in friends.ToArray()) {
                    var snapshot=p.Snapshot(rooms);
                    if(snapshot==null) Remove(index,true);
                    else if(snapshot!="") pipe.WriteLine(index+" "+snapshot);
                }
            }
        }
        foreach(int index in friends.Keys) pipe.WriteLine(index+" "+Fail(Closed));
    }

    static bool Split(string line,out int index,out string text)
    {
        index=0;
        text=null;
        if(string.IsNullOrEmpty(line) || line.Length>32792) return false;
        int space=line.IndexOf(' ');
        if(space<=0 || !int.TryParse(line.AsSpan(0,space),out index) || index<=0) return false;
        text=line.Substring(space+1);
        return true;
    }

    internal static string GuestInput(Request input)
    {
        var command=input.GuestCommand();
        // Wire ignores read-only properties. Serialize this narrow anonymous
        // type directly so even a zero-valued cancellation reaches the host.
        return command==null?null:JsonSerializer.Serialize(new {
            command.Op,command.Value,command.Run,command.Screen
        });
    }

    static async Task Guest(Request hello,Process transit,StreamReader input,Task<string> local)
    {
        var pipe=transit.StandardInput;
        // Old hosts ignore the extra flag. Only this ordered helper stream
        // carries patches. Unity still receives ordinary verified reports.
        hello.SupportsPatches=true;
        pipe.WriteLine("1 "+Wire.Encode(hello));
        string previous=null;
        using var timer=new PeriodicTimer(TimeSpan.FromSeconds(2));
        var ping=timer.WaitForNextTickAsync().AsTask();
        var incoming=transit.StandardOutput.ReadLineAsync();
        bool joined=false;
        while(true) {
            await Task.WhenAny(local,incoming,ping);
            if(local.IsCompleted) {
                var request=Decode(await local);
                if(request==null) return;
                var command=GuestInput(request);
                if(command!=null) pipe.WriteLine("1 "+command);
                if(request.Op=="leave") return;
                local=input.ReadLineAsync();
            }
            if(incoming.IsCompleted) {
                if(!Split(await incoming,out int id,out string text) || id!=1 || text=="-") {
                    if(!joined) Console.WriteLine(Fail(NoRoom));
                    return;
                }
                string expanded=ReportStream.Read(previous,text);
                var report=Wire.Decode<Report>(expanded);
                if(report?.Protocol!=Wire.Protocol) { Console.WriteLine(Fail(Wire.VersionError)); return; }
                if(!string.IsNullOrEmpty(report.Error)) {
                    var reason=report.Error;
                    Console.WriteLine(Fail(reason.Length<=96 && !reason.Any(char.IsControl) && !reason.Contains('<')?reason:Invalid));
                    return;
                }
                if(!report.IsValid() || report.Code!=hello.Code || report.Self==0) {
                    Console.WriteLine(Fail(Invalid));
                    return;
                }
                joined=true;
                previous=expanded;
                Console.WriteLine(Wire.Encode(report));
                incoming=transit.StandardOutput.ReadLineAsync();
            }
            if(ping.IsCompleted) {
                if(!await ping) return;
                pipe.WriteLine("1 {\"Op\":\"ping\"}");
                ping=timer.WaitForNextTickAsync().AsTask();
            }
        }
    }
}

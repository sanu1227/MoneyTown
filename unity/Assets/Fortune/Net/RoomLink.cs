using System;
using System.Net.WebSockets;
using System.Threading;
using System.Threading.Tasks;

namespace Sillyeok
{
    public interface IRoomLink : IDisposable
    {
        bool Closed { get; }
        string Failure { get; }
        string Take(Func<string,string,bool> showEarlier=null);
        Task Command(string op,int value=0,int run=0,int screen=0);
        Task Leave();
    }

    // A launch and the first damage can both arrive between two draws.
    // Keep at most three reports. When launch, contact and follow-through
    // arrive together, draw one matching launch and then the latest state.
    // Decoding remains outside the socket lock.
    internal sealed class ReportInbox
    {
        readonly object gate=new object();
        string latest,previous,third,held;
        int latestAt,previousAt,thirdAt;

        // Both reports must describe the same new hit. Never leave an older
        // health bar on screen across a turn boundary, a return or a rematch.
        internal static bool FlightPair(Report live,Report first,Report last,float shown,float flight)
        {
            if(live==null || first==null || last==null || !live.Playing || !first.Playing || !last.Playing ||
                first.Code!=live.Code || last.Code!=live.Code || first.Self!=live.Self || last.Self!=live.Self ||
                first.Ticket!=live.Ticket || last.Ticket!=live.Ticket || first.Run!=live.Run || last.Run!=live.Run ||
                first.Protocol!=Wire.Protocol || last.Protocol!=Wire.Protocol) return false;
            var before=live.State;
            var a=first.State;
            var b=last.State;
            if(before?.Phase!=Phase.Fight || a==null || b==null || a.Phase!=b.Phase ||
                before.Turn==null || a.Turn==null || b.Turn==null || a.Turn.Id!=before.Turn.Id || b.Turn.Id!=a.Turn.Id ||
                before.RoundKey!=a.RoundKey || a.RoundKey!=b.RoundKey || before.Picking || a.Picking || b.Picking ||
                a.Now<before.Now || b.Now<=a.Now) return false;
            var launch=a.Latest;
            var hit=b.Latest;
            // A decisive strike changes the phase at launch. The first
            // few ticks still belong to live combat, before the highlight.
            if(a.Phase!=Phase.Fight && (a.Phase!=Phase.Replay || hit==null ||
                a.Since!=hit.At || b.Since!=a.Since || a.Team!=b.Team || a.Enemy!=b.Enemy ||
                a.Team!=0 && a.Enemy!=0)) return false;
            // At double pace, the last two reports can both show contact.
            // Stay within one fresh pose and never extend a replay.
            int window=BattlePace.Rate(b,last.Pace)==2?5:3;
            return launch!=null && hit!=null && hit.Delta<0 && hit.Cause!=Technique.Overtime &&
                before.Latest?.At!=hit.At && launch.At==hit.At && launch.Root==hit.Root && launch.Order==hit.Order &&
                launch.From==hit.From && launch.To==hit.To && launch.Delta==hit.Delta && launch.Cause==hit.Cause &&
                a.Now>=hit.At && a.Now<hit.At+flight && shown<hit.At+flight &&
                b.Now>=hit.At+flight && b.Now<=hit.At+flight+window;
        }

        internal void Put(string raw,int at)
        {
            lock(gate) {
                third=previous; thirdAt=previousAt;
                previous=latest; previousAt=latestAt;
                latest=raw; latestAt=at;
            }
        }

        // Single consumer. A newer report always supersedes the held result.
        internal string Take(Func<string,string,bool> showEarlier,int now)
        {
            string first,second,last;
            lock(gate) {
                first=unchecked((uint)(now-thirdAt))<=65?third:null;
                second=unchecked((uint)(now-previousAt))<=65?previous:null;
                last=latest;
                third=previous=latest=null;
            }
            last=last??held;
            held=null;
            if(showEarlier==null || second==null) return last;
            if(showEarlier(second,last)) {
                held=last;
                return second;
            }
            if(first!=null && showEarlier(first,last)) {
                held=last;
                return first;
            }
            return last;
        }
    }

    // Socket I/O stays off the game thread.
    public sealed class RoomLink : IRoomLink
    {
        readonly ClientWebSocket channel=new ClientWebSocket();
        readonly CancellationTokenSource stop=new CancellationTokenSource();
        readonly SemaphoreSlim serial=new SemaphoreSlim(1,1);
        readonly ReportInbox inbox=new ReportInbox();
        volatile bool closed;
        volatile bool leaving;
        volatile string failure;
        public bool Closed { get { return closed; } }
        public string Failure { get { return failure; } }
        public string Take(Func<string,string,bool> showEarlier=null) => inbox.Take(showEarlier,Environment.TickCount);

        public RoomLink(Uri uri,Request hello)
        {
            var opening=Wire.Encode(hello);
            Task.Run(()=>Read(uri,opening));
        }

        async Task Read(Uri address,string hello)
        {
            try {
                channel.Options.KeepAliveInterval=TimeSpan.FromSeconds(6);
                stop.CancelAfter(8000);
                await channel.ConnectAsync(address,stop.Token).ConfigureAwait(false);
                await Write(hello).ConfigureAwait(false);
                byte[] bytes=new byte[32768];
                while(!stop.IsCancellationRequested) {
                    int offset=0;
                    WebSocketReceiveResult part;
                    stop.CancelAfter(8000);
                    do {
                        if(offset>=bytes.Length) throw new InvalidOperationException();
                        part=await channel.ReceiveAsync(new ArraySegment<byte>(bytes,offset,bytes.Length-offset),stop.Token).ConfigureAwait(false);
                        if(part.MessageType!=WebSocketMessageType.Text) return;
                        offset+=part.Count;
                    } while(!part.EndOfMessage);
                    inbox.Put(Wire.Utf8.GetString(bytes,0,offset),Environment.TickCount);
                }
            } catch(Exception e) {
                if(!leaving) failure=e.GetType().Name;
            } finally {
                closed=true;
                channel.Dispose();
            }
        }

        async Task Write(string text)
        {
            await serial.WaitAsync(stop.Token).ConfigureAwait(false);
            try {
                await channel.SendAsync(new ArraySegment<byte>(Wire.Utf8.GetBytes(text)),
                    WebSocketMessageType.Text,true,stop.Token).ConfigureAwait(false);
            } finally { serial.Release(); }
        }

        public Task Command(string op,int value=0,int run=0,int screen=0)
        {
            if(closed || leaving) return Task.CompletedTask;
            return Send(Wire.Encode(new Request { Op=op, Value=value, Run=run, Screen=screen }));
        }

        async Task Send(string text)
        {
            try { await Write(text).ConfigureAwait(false); }
            catch(Exception) { stop.Cancel(); }
        }

        public async Task Leave()
        {
            if(leaving) return;
            leaving=true;
            if(!closed && channel.State==WebSocketState.Open)
                await Send(Wire.Encode(new Request { Op="leave" })).ConfigureAwait(false);
            Dispose();
        }

        public void Dispose()
        {
            leaving=true;
            stop.Cancel();
        }
    }
}

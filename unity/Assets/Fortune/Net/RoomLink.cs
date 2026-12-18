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
        string Take();
        Task Command(string op,int value=0,int run=0,int screen=0);
        Task Leave();
    }

    // Socket I/O runs off the game thread. The main thread only reads the latest complete snapshot.
    public sealed class RoomLink : IRoomLink
    {
        readonly ClientWebSocket channel=new ClientWebSocket();
        readonly CancellationTokenSource stop=new CancellationTokenSource();
        readonly SemaphoreSlim serial=new SemaphoreSlim(1,1);
        string inbox;
        volatile bool closed;
        volatile bool leaving;
        volatile string failure;
        public bool Closed { get { return closed; } }
        public string Failure { get { return failure; } }
        public string Take() { return Interlocked.Exchange(ref inbox,null); }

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
                    Interlocked.Exchange(ref inbox,Wire.Utf8.GetString(bytes,0,offset));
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

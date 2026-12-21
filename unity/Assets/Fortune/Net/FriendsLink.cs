using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace Sillyeok
{
    // Start a private game relay with anonymous pipes, including for guests.
    // No arguments contain the invite, nickname or resume ticket.
    public sealed class FriendsLink : IRoomLink
    {
        readonly BlockingCollection<string> outbox=new BlockingCollection<string>(32);
        readonly TaskCompletionSource<bool> done=new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        readonly ReportInbox inbox=new ReportInbox();
        volatile bool closed;
        volatile string failure;

        public bool Closed => closed;
        public string Failure => failure;
        public string Take(Func<string,string,bool> showEarlier=null) => inbox.Take(showEarlier,Environment.TickCount);

        public FriendsLink(string exe,Request hello)
        {
            // Unity's JsonUtility is only used by the caller, never from these threads.
            string opening=Wire.Encode(hello);
            new Thread(()=>Run(exe,opening)) { IsBackground=true,Name="Friends reports" }.Start();
        }

        void Run(string exe,string opening)
        {
            try {
                if(closed) return;
                var start=new ProcessStartInfo(exe,"--friends") {
                    CreateNoWindow=true,UseShellExecute=false,WorkingDirectory=Path.GetDirectoryName(exe),
                    RedirectStandardInput=true,RedirectStandardOutput=true,StandardOutputEncoding=Wire.Utf8,
                    WindowStyle=ProcessWindowStyle.Hidden
                };
                using(var child=Process.Start(start)) {
                    var sender=new Thread(()=>Send(child,opening)) { IsBackground=true,Name="Friends input" };
                    sender.Start();
                    try {
                        string line;
                        while((line=child.StandardOutput.ReadLine())!=null) {
                            if(line.Length>32768) throw new InvalidDataException();
                            inbox.Put(line,Environment.TickCount);
                        }
                    } finally {
                        closed=true;
                        outbox.CompleteAdding();
                        sender.Join(4500);
                    }
                }
            } catch(Exception ex) {
                failure=ex.GetType().Name;
            } finally {
                closed=true;
                outbox.CompleteAdding();
                done.TrySetResult(true);
            }
        }

        void Send(Process child,string opening)
        {
            try {
                // Mono's default console encoding may be a Windows code page.
                using(var pipe=new StreamWriter(child.StandardInput.BaseStream,Wire.Utf8) { AutoFlush=true }) {
                    pipe.WriteLine(opening);
                    foreach(var entry in outbox.GetConsumingEnumerable()) pipe.WriteLine(entry);
                }
            } catch(Exception ex) {
                if(!closed) failure=ex.GetType().Name;
            } finally {
                // Closing stdin releases the room, even when cancellation happened mid-dial.
                try { if(!child.WaitForExit(4000)) child.Kill(); }
                catch(InvalidOperationException) { }
                catch(System.ComponentModel.Win32Exception) { }
            }
        }

        public Task Command(string op,int value=0,int run=0,int screen=0)
        {
            if(!closed) {
                try { outbox.TryAdd(Wire.Encode(new Request { Op=op,Value=value,Run=run,Screen=screen })); }
                catch(InvalidOperationException) { }
            }
            return Task.CompletedTask;
        }

        public Task Leave()
        {
            Command("leave");
            Dispose();
            return done.Task;
        }

        public void Dispose()
        {
            closed=true;
            outbox.CompleteAdding();
        }
    }
}

using System;
using System.IO;

namespace Sillyeok
{
    public enum NightFile { Ready, Backup, Busy, Damaged, Newer }
    public sealed class NightArchive
    {
        const int Limit=32768;
        public const string Name="last-bus-v1.json";
        readonly string path;
        public NightBook Book { get; private set; }=NightBook.Blank();
        public NightFile State { get; private set; }
        public bool Writable => State==NightFile.Ready || State==NightFile.Backup;
        public NightArchive(string directory)
        {
            path=Path.Combine(directory,Name);
            Reload();
        }

        static NightFile Read(string file,out NightBook book)
        {
            book=null;
            try {
                using(var stream=new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.Read|FileShare.Delete)) {
                    if(stream.Length<2 || stream.Length>Limit) return NightFile.Damaged;
                    var bytes=new byte[(int)stream.Length];
                    int offset=0;
                    while(offset<bytes.Length) {
                        int got=stream.Read(bytes,offset,bytes.Length-offset);
                        if(got<=0) return NightFile.Damaged;
                        offset+=got;
                    }
                    var data=Wire.Decode<NightBook>(Wire.Utf8.GetString(bytes));
                    if(data==null) return NightFile.Damaged;
                    if(data.Version>NightBook.Schema) return NightFile.Newer;
                    if(!data.Upgrade()) return NightFile.Damaged;
                    book=data;
                    return NightFile.Ready;
                }
            } catch(FileNotFoundException) { return NightFile.Ready; }
              catch(DirectoryNotFoundException) { return NightFile.Ready; }
              catch(UnauthorizedAccessException) { return NightFile.Busy; }
              catch(IOException) { return NightFile.Busy; }
              catch(ArgumentException) { return NightFile.Damaged; }
#if !UNITY_5_3_OR_NEWER
              catch(System.Text.Json.JsonException) { return NightFile.Damaged; }
#endif
        }

        public void Reload()
        {
            State=Read(path,out var data);
            if(data!=null) { Book=data; return; }
            if(State==NightFile.Newer || State==NightFile.Busy) return;
            var backup=Read(path+".bak",out var previous);
            if(previous!=null) { Book=previous; State=NightFile.Backup; return; }
            if(backup!=NightFile.Ready) State=backup;
            if(State==NightFile.Ready) Book=NightBook.Blank();
        }
        public bool SetPin(int pin)
        {
            if((uint)pin>16) return false;
            return Commit(data=>{
                if(pin>0 && (data.Badges&(1<<(pin-1)))==0) return false;
                data.Pin=pin; return true;
            });
        }
        public bool SetTitle(int title)
        {
            return Commit(data=>{
                if(!data.Stamps.MayWear(title)) return false;
                data.Stamps.Title=title;
                return true;
            });
        }
        public bool Settle(Frame frame,int seat) => Settle(frame,seat,out _);
        public bool Settle(Frame frame,int seat,out NightBook previous)
        {
            previous=null;
            if(frame?.Night==null || !frame.Night.Scored || !frame.Night.Valid(frame) || (uint)seat>=frame.Count ||
                frame.Night.Settled==0) return false;
            NightBook prior=null;
            bool ok=Commit(data=>{
                prior=Book; // Refreshed under the lock, before applying this receipt.
                return data.Record(frame,seat,BitConverter.ToUInt32(Guid.NewGuid().ToByteArray(),0));
            });
            if(ok) previous=prior;
            return ok;
        }

        // Keep a one-time copy of the exact pre-migration bytes. Unlike the
        // normal rotating backup, it must survive all later writes.
        bool KeepLegacy()
        {
            if(Book.LegacyVersion==0) return true;
            string keep=path+".v"+Book.LegacyVersion+".bak";
            if(File.Exists(keep)) return true;
            string staging=keep+".tmp";
            File.Copy(State==NightFile.Backup?path+".bak":path,staging,true);
            if(Read(staging,out var old)!=NightFile.Ready || old==null || old.LegacyVersion!=Book.LegacyVersion ||
                Wire.Encode(old)!=Wire.Encode(Book)) return false;
            File.Move(staging,keep);
            return true;
        }

        bool Commit(Func<NightBook,bool> change)
        {
            try {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                // Re-read under the lock so two game windows cannot lose a delivery.
                using(var gate=new FileStream(path+".lock",FileMode.OpenOrCreate,FileAccess.Write,FileShare.None)) {
                    Reload();
                    if(!Writable) return false;
                    var data=Wire.Decode<NightBook>(Wire.Encode(Book));
                    if(!change(data) || !data.Valid()) return false;
                    byte[] bytes=Wire.Utf8.GetBytes(Wire.Encode(data.StorageCopy()));
                    if(bytes.Length>Limit || !KeepLegacy()) return false;
                    string temp=path+".tmp";
                    using(var stream=new FileStream(temp,FileMode.Create,FileAccess.Write,FileShare.None)) {
                        stream.Write(bytes,0,bytes.Length);
                        stream.Flush(true);
                    }
                    if(Read(temp,out var check)!=NightFile.Ready || check==null ||
                        Wire.Encode(check)!=Wire.Encode(data)) return false;
                    if(File.Exists(path)) File.Replace(temp,path,State==NightFile.Backup?null:path+".bak");
                    else File.Move(temp,path);
                    Book=check;
                    State=NightFile.Ready;
                    return true;
                }
            } catch(UnauthorizedAccessException) { State=NightFile.Busy; return false; }
              catch(IOException) { State=NightFile.Busy; return false; }
              catch(NotSupportedException) { State=NightFile.Busy; return false; }
        }
    }
}

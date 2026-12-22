using System;
using System.IO;
using System.Text;

namespace Sillyeok
{
    // A local, single-chain keepsake. Never serialize a room, a Frame, a
    // player name or a link. An imported film is never sent to the relay.
    [Serializable]
    public sealed class SavedPlay
    {
        public long UtcTicks;
        public int Seat, Mark;
        // Zero remains valid for clips saved before the ruling was recorded.
        public int Verdict;
        public int[] Heroes, Stamps;
        public Moment Scene;

        public static SavedPlay Take(Frame result,int seat,Moment scene,int mark)
        {
            if(result?.Phase!=Phase.Result || !RoundStart.Valid(result) || scene==null ||
                scene.Stage<0 || scene.Stage>result.Stage || result.Starts[scene.Stage].Rule!=scene.Rule) return null;
            var stamps=new int[(scene.Stage+1)*result.Count];
            for(int i=0;i<=scene.Stage;i++) result.Starts[i].Stamps.CopyTo(stamps,i*result.Count);
            var clip=new SavedPlay {
                UtcTicks=DateTime.UtcNow.Ticks, Seat=seat, Mark=mark, Stamps=stamps,
                Verdict=scene.Hits!=null && scene.Hits.Count==1?Moment.Verdict(result,scene.Hits[0]):0,
                Heroes=Array.ConvertAll(result.Players,p=>p.Hero),
                Scene=Wire.Decode<Moment>(Wire.Encode(scene))
            };
            return clip.Valid()?clip:null;
        }

        public Fighter[] Cast() => Array.ConvertAll(Heroes,h=>new Fighter {Hero=h});

        public bool Valid()
        {
            if(UtcTicks<new DateTime(1970,1,1).Ticks || UtcTicks>DateTime.MaxValue.Ticks-TimeSpan.TicksPerDay ||
                Scene==null || (uint)Scene.Stage>2 || Heroes==null || Heroes.Length<2 || Heroes.Length>4 ||
                (uint)Seat>=Heroes.Length || Stamps==null || Stamps.Length!=(Scene.Stage+1)*Heroes.Length ||
                Scene.Hits==null || Mark< -1 || Mark>=Scene.Hits.Count) return false;
            if(Verdict!=0) {
                if(Scene.Hits.Count!=1 || Scene.Hits[0]?.Cause!=Technique.Overtime) return false;
                bool wins=Scene.Hits[0].To<0;
                if((wins?Scene.Enemy:Scene.Team)!=0 || Verdict!=Moment.Timeout &&
                    Verdict!=(wins?BlackTicket.Finish:BlackTicket.Fired)) return false;
            }
            int seen=0;
            var actors=Cast();
            for(int seat=0;seat<actors.Length;seat++) {
                int hero=actors[seat].Hero;
                if((uint)hero>=Roster.Names.Length || (seen&(1<<hero))!=0) return false;
                seen|=1<<hero;
                for(int j=seat;j<Stamps.Length;j+=actors.Length) {
                    int seal=Stamps[j];
                    if((uint)seal>=Roster.Seals.Length || actors[seat].Has(seal)) return false;
                    actors[seat].Seals|=1<<seal;
                    actors[seat].LastSeal=seal;
                }
            }
            return Report.ValidRecording(Scene,actors);
        }

        public bool SameCut(SavedPlay other)
        {
            if(Seat!=other.Seat || Mark!=other.Mark || Verdict!=other.Verdict || Heroes.Length!=other.Heroes.Length) return false;
            for(int i=0;i<Heroes.Length;i++) if(Heroes[i]!=other.Heroes[i]) return false;
            return Wire.Encode(Scene)==Wire.Encode(other.Scene);
        }
    }

    public enum ShelfState { Ready, Recovered, Newer, Unreadable, Busy }
    public enum ShelfWrite { Ok, Already, Full, Invalid, Changed, Blocked, Failed }

    public sealed class ClipShelf
    {
        public const int Limit=12, MaxBytes=96*1024;
        const int Version=1;
        static readonly UTF8Encoding Utf8=new UTF8Encoding(false,true);

        [Serializable]
        sealed class Index
        {
            public int Version;
            public SavedPlay[] Items;
        }

        readonly string path;
        Index content;
        string source;
        public ShelfState State { get; private set; }
        public bool Writable => State==ShelfState.Ready || State==ShelfState.Recovered;
        public int Count => content.Items.Length;
        public SavedPlay this[int i] => content.Items[i];

        public ClipShelf(string folder)
        {
            path=Path.Combine(folder,"plays.json");
            Reload();
        }

        // A newer file always wins over an older backup. A broken file with
        // no valid backup is left alone, even if the user tries to save.
        enum ReadState { Missing, Good, Invalid, Newer, Busy }
        static ReadState Read(string name,out Index data)
        {
            data=null;
            byte[] buffer;
            try {
                using(var file=new FileStream(name,FileMode.Open,FileAccess.Read,FileShare.Read|FileShare.Delete)) {
                    if(file.Length<2 || file.Length>MaxBytes) return ReadState.Invalid;
                    buffer=new byte[(int)file.Length];
                    int n=0;
                    while(n<buffer.Length) {
                        int read=file.Read(buffer,n,buffer.Length-n);
                        if(read==0) return ReadState.Invalid;
                        n+=read;
                    }
                }
            } catch(FileNotFoundException) { return ReadState.Missing; }
            catch(DirectoryNotFoundException) { return ReadState.Missing; }
            catch(IOException) { return ReadState.Busy; }
            catch(UnauthorizedAccessException) { return ReadState.Busy; }
            try {
                var decoded=Wire.Decode<Index>(Utf8.GetString(buffer));
                if(decoded==null) return ReadState.Invalid;
                if(decoded.Version>Version) return ReadState.Newer;
                if(decoded.Version!=Version || decoded.Items==null || decoded.Items.Length>Limit) return ReadState.Invalid;
                foreach(var item in decoded.Items) if(item==null || !item.Valid()) return ReadState.Invalid;
                data=decoded;
                return ReadState.Good;
            } catch(ArgumentException) { return ReadState.Invalid; }
#if !UNITY_5_3_OR_NEWER
            catch(System.Text.Json.JsonException) { return ReadState.Invalid; }
#endif
        }

        public void Reload()
        {
            content=new Index { Version=Version, Items=Array.Empty<SavedPlay>() };
            var main=Read(path,out var data);
            if(main==ReadState.Good) {
                content=data;
                State=ShelfState.Ready;
            } else if(main==ReadState.Newer) State=ShelfState.Newer;
            else if(main==ReadState.Busy) State=ShelfState.Busy;
            else {
                var copy=Read(path+".bak",out data);
                if(copy==ReadState.Good) {
                    content=data;
                    State=ShelfState.Recovered;
                } else if(copy==ReadState.Newer) State=ShelfState.Newer;
                else if(copy==ReadState.Busy) State=ShelfState.Busy;
                else State=(main==ReadState.Missing && copy==ReadState.Missing)?ShelfState.Ready:ShelfState.Unreadable;
            }
            source=Wire.Encode(content);
        }

        public ShelfWrite Add(SavedPlay item,int replaceIndex=-1)
        {
            if(!Writable) return ShelfWrite.Blocked;
            if(item==null || !item.Valid()) return ShelfWrite.Invalid;
            if(replaceIndex!= -1 && (Count!=Limit || (uint)replaceIndex>=Count)) return ShelfWrite.Invalid;
            foreach(var old in content.Items) if(old.SameCut(item)) return ShelfWrite.Already;
            if(Count>=Limit && replaceIndex<0) return ShelfWrite.Full;
            var next=new SavedPlay[replaceIndex<0?Count+1:Count];
            next[0]=item;
            for(int i=0,j=1;i<Count;i++) if(i!=replaceIndex) next[j++]=content.Items[i];
            return Store(next);
        }

        public ShelfWrite Remove(int index)
        {
            if(!Writable) return ShelfWrite.Blocked;
            if((uint)index>=Count) return ShelfWrite.Invalid;
            var next=new SavedPlay[Count-1];
            Array.Copy(content.Items,next,index);
            Array.Copy(content.Items,index+1,next,index,next.Length-index);
            return Store(next);
        }

        ShelfWrite Store(SavedPlay[] next)
        {
            try {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                // Serialize local writers. A second instance can't overwrite
                // a newer list or delete the wrong scene by its old index.
                using(var gate=new FileStream(path+".lock",FileMode.OpenOrCreate,FileAccess.Write,FileShare.None)) {
                    string before=source;
                    Reload();
                    if(!Writable) return ShelfWrite.Blocked;
                    if(source!=before) return ShelfWrite.Changed;
                    byte[] bytes=Utf8.GetBytes(Wire.Encode(new Index {Version=Version,Items=next}));
                    if(bytes.Length>MaxBytes) return ShelfWrite.Failed;
                    string temp=path+".tmp";
                    using(var output=new FileStream(temp,FileMode.Create,FileAccess.Write,FileShare.None)) {
                        output.Write(bytes,0,bytes.Length);
                        output.Flush(true);
                    }
                    if(Read(temp,out var checkedData)!=ReadState.Good || checkedData.Items.Length!=next.Length)
                        return ShelfWrite.Failed;
                    // After recovery the backup is the only good copy. Avoid
                    // replacing it with a corrupt primary during the repair.
                    if(File.Exists(path)) File.Replace(temp,path,State==ShelfState.Recovered?null:path+".bak");
                    else File.Move(temp,path);
                    content=checkedData;
                    source=Wire.Encode(checkedData);
                    State=ShelfState.Ready;
                    return ShelfWrite.Ok;
                }
            } catch(IOException) { return ShelfWrite.Failed; }
            catch(UnauthorizedAccessException) { return ShelfWrite.Failed; }
            catch(NotSupportedException) { return ShelfWrite.Failed; }
        }
    }
}

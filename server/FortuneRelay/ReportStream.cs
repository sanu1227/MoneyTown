using Sillyeok;
using System.Text.Json;

namespace FestivalRelay;

// One history per ordered peer stream. A new or reconnected seat always
// receives a complete report. No packet, including a keepalive, is dropped.
internal static class ReportStream
{
    internal const int Max=32768;
    const string Header="{\"delta\":";
    sealed class Change
    {
        public int delta;
        public int tail;
        public string text;
    }

    public static string Pack(string before,string next)
    {
        if(before==null || next.Length<256) return next;
        int head=0,tail=0,n=Math.Min(before.Length,next.Length);
        while(head<n && next[head]==before[head]) head++;
        while(tail<n-head && before[^(tail+1)]==next[^(tail+1)]) tail++;
        if(head+tail<80) return next;
        string patch=Wire.Encode(new Change { delta=head, tail=tail, text=next.Substring(head,next.Length-head-tail) });
        return patch.Length<next.Length ? patch : next;
    }

    public static string Read(string before,string data)
    {
        if(data.Length>Max) throw new JsonException();
        if(!data.StartsWith(Header,StringComparison.Ordinal)) return data;
        if(before==null) throw new JsonException();
        var patch=Wire.Decode<Change>(data);
        if(patch.text==null || (uint)patch.delta>before.Length || (uint)patch.tail>before.Length-patch.delta ||
            patch.delta+patch.tail+patch.text.Length>Max) throw new JsonException();
        string result=string.Concat(before.AsSpan(0,patch.delta),patch.text.AsSpan(),before.AsSpan(before.Length-patch.tail));
        if(Wire.Utf8.GetByteCount(result)>Max) throw new JsonException();
        return result;
    }
}

using System;
using System.Text;
using System.Globalization;

namespace Sillyeok
{
    internal sealed class SceneSearch
    {
        const string Initials="ㄱㄲㄴㄷㄸㄹㅁㅂㅃㅅㅆㅇㅈㅉㅊㅋㅌㅍㅎ";
        const int MaxLetters=24;
        internal const int PageSize=8;
        readonly SceneCaption[] captions=new SceneCaption[TurnSample.Total];
        readonly string[] titles=new string[TurnSample.Total],labels=new string[TurnSample.Total];
        readonly decimal[] rates=new decimal[TurnSample.Total];
        readonly string[] odds=new string[TurnSample.Total],frequencies=new string[TurnSample.Total];
        readonly int[] hits=new int[TurnSample.Total],scores=new int[TurnSample.Total];
        internal int Count { get; private set; }
        internal int Cursor { get; private set; }
        internal int Page => Count==0?0:Cursor/PageSize;
        internal int Pages => (Count+PageSize-1)/PageSize;
        internal int Selected => Count>0?hits[Cursor]:-1;
        internal int Index(int row) => (uint)row<Count?hits[row]:-1;
        internal SceneCaption Caption(int index) => captions[index];
        internal string Odds(int index) => odds[index];
        internal string OneIn(int index) => frequencies[index];
        internal string Query { get; private set; }
        internal bool FilteredByRate { get; private set; }

        internal SceneSearch()
        {
            for(int i=0;i<hits.Length;i++) {
                var part=SceneRack.Get(SceneRack.At(i));
                var card=captions[i]=SceneCaption.At(i);
                int zone=TurnSample.Venue(i),who=TurnSample.Performer(i);
                string worker=who>=0?Roster.Names[who]:"";
                string oddsLine=odds[i]=card.Odds(i);
                string rate=oddsLine.Substring(oddsLine.LastIndexOf(' ')+1);
                rates[i]=ReadRate(rate,out decimal percent)?percent:-1;
                frequencies[i]=Frequency(rates[i]);
                titles[i]=Fold(card.Title);
                labels[i]=Fold(string.Join("|",card.Title,card.Line,card.Words,part.Title,SceneRack.Titles[part.Section],
                    NightCatalog.Zone[zone],NightCatalog.Section[zone/5],worker,oddsLine));
            }
            Find("");
        }

        // Keep the editable text independent from the matching form. Korean
        // IMEs can send canonical initials in addition to compatibility jamo.
        internal static string Clean(string input)
        {
            if(string.IsNullOrEmpty(input)) return "";
            var text=new StringBuilder(MaxLetters);
            for(int i=0;i<input.Length && text.Length<MaxLetters;i++) {
                char c=input[i];
                if(c>='\u1100' && c<='\u1112') c=Initials[c-'\u1100'];
                if(char.IsWhiteSpace(c)) {
                    if(text.Length!=0 && text[text.Length-1]!=' ') text.Append(' ');
                } else if(c>='가' && c<='힣' || c>='ㄱ' && c<='ㅣ' ||
                    c>='a' && c<='z' || c>='A' && c<='Z' || c>='0' && c<='9' ||
                    "#+-.%/×".IndexOf(c)>=0) text.Append(c);
            }
            return text.ToString();
        }

        static string Fold(string raw)
        {
            var text=new StringBuilder(raw.Length);
            foreach(char c in raw)
                if(c=='|' || char.IsLetterOrDigit(c) || "+.%/×".IndexOf(c)>=0)
                    text.Append(char.ToUpperInvariant(c));
            return text.ToString();
        }

        internal static char Initial(char c) => c>='가' && c<='힣'?Initials[(c-'가')/588]:c;

        // One initial stands for one syllable. Mixed strings such as 보스ㅋㄹ
        // also work. The separators prevent matches spanning unrelated fields.
        static bool Contains(string value,string word)
        {
            if(value.IndexOf(word,StringComparison.Ordinal)>=0) return true;
            if(word.IndexOfAny(InitialChars)<0) return false;
            for(int start=0;start<=value.Length-word.Length;start++) {
                int i=0;
                while(i<word.Length) {
                    char c=value[start+i],test=word[i];
                    if(c!=test && Initial(c)!=test) break;
                    i++;
                }
                if(i==word.Length) return true;
            }
            return false;
        }
        static readonly char[] InitialChars=Initials.ToCharArray();

        // Compare the probability printed on this card, not the last few
        // digits of a different percentage in its title or explanation.
        static bool ReadRate(string text,out decimal percent)
        {
            percent=-1;
            if(text.EndsWith("%",StringComparison.Ordinal))
                return decimal.TryParse(text.Substring(0,text.Length-1),NumberStyles.AllowDecimalPoint,
                    CultureInfo.InvariantCulture,out percent);
            string n;
            if(text.StartsWith("1/",StringComparison.Ordinal)) n=text.Substring(2);
            else if(text.EndsWith("분의1",StringComparison.Ordinal)) n=text.Substring(0,text.Length-3);
            else return false;
            int scale=1;
            if(n.EndsWith("만",StringComparison.Ordinal) || n.EndsWith("억",StringComparison.Ordinal)) {
                scale=n[n.Length-1]=='만'?10000:100000000;
                n=n.Substring(0,n.Length-1) switch {
                    "" or "일"=>"1", "십"=>"10", "백"=>"100", "천" or "1천"=>"1000",
                    var head=>head
                };
            }
            if(!int.TryParse(n,NumberStyles.None,CultureInfo.InvariantCulture,out int value) ||
                value<=0 || value>1000000000/scale) return false;
            percent=100m/(scale*value);
            return true;
        }

        // Only print a reciprocal when exact. 0.00998% must never be
        // rounded into a one-in-ten-thousand event.
        static string Frequency(decimal percent)
        {
            if(percent<=0 || percent>.01m || 100m%percent!=0) return "";
            decimal count=100m/percent;
            string suffix="";
            if(count%100000000==0) { count/=100000000; suffix="억"; }
            else if(count%10000==0) { count/=10000; suffix="만"; }
            return count.ToString("N0",CultureInfo.InvariantCulture)+suffix+" 분의 1";
        }

        internal void Find(string input)
        {
            string clean=Clean(input);
            if(Query==clean) return;
            Query=clean;
            FilteredByRate=false;
            Cursor=Count=0;
            string line=clean.Trim();
            if(line.StartsWith("#",StringComparison.Ordinal)) {
                if(int.TryParse(line.Substring(1),out int n) && n>0 && n<=hits.Length)
                    hits[Count++]=n-1;
                return;
            }
            string exact=Fold(line);
            string normalized=line.Replace(" 분의","분의").Replace("분의 1","분의1");
            var tokens=Array.ConvertAll(normalized.Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries),Fold);
            decimal filter=-1;
            for(int i=0;i<tokens.Length;i++) {
                if(!ReadRate(tokens[i],out decimal target)) continue;
                FilteredByRate=true;
                if(filter>=0 && filter!=target) return;
                filter=target;
                tokens[i]="";
            }
            bool titleOnly=exact.Length>=3;
            foreach(char c in exact) if(Initials.IndexOf(c)<0) { titleOnly=false; break; }
            int exactInitials=0;
            for(int i=0;i<titles.Length;i++) {
                if(filter>=0 && rates[i]!=filter) continue;
                int rank=0;
                if(exact.Length!=0 && titles[i]!=exact) {
                    rank=Contains(titles[i],exact)?1:2;
                    if(titleOnly && rank==1 && titles[i].Length==exact.Length) {
                        exactInitials++;
                        rank=0;
                    }
                    foreach(string token in tokens) {
                        if(token.Length==0 || Contains(titles[i],token)) continue;
                        if(!Contains(labels[i],token)) { rank=-1; break; }
                        rank=3;
                    }
                }
                if(rank<0) continue;
                scores[Count]=rank*hits.Length+i;
                hits[Count++]=i;
            }
            if(exact.Length>0) Array.Sort(scores,hits,0,Count);
            // Prefer a full title for long initial-only queries. For example
            // ㅈㅇㅇㄱ otherwise also occurs inside dozens of 직원에게 rules.
            if(exactInitials!=0) Count=exactInitials;
        }

        internal int Position(int index) => Array.IndexOf(hits,index,0,Count);
        internal bool Select(int position)
        {
            if((uint)position>=Count) return false;
            Cursor=position;
            return true;
        }
        internal void Move(int delta)
        {
            if(Count>0) Cursor=(Cursor+Count+delta%Count)%Count;
        }
        internal void Flip(int delta)
        {
            if(Pages<2) return;
            int next=(Page+Pages+delta%Pages)%Pages;
            Cursor=Math.Min(Count-1,next*PageSize+Cursor%PageSize);
        }
    }
}

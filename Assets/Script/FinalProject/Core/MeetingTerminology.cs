using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace FP2.Captions
{
    // Immutable local terminology. Suggestions never replace or reconstruct the utterance.
    public sealed class MeetingTerminology
    {
        public const int MaxTerms=8,MaxHintCharacters=1536;
        public sealed class Entry
        {
            public string Chinese {get;}
            public string English {get;}
            public string Note {get;}
            public string Category {get;}
            internal readonly string[] ChineseForms,EnglishForms;
            internal Entry(string[] columns)
            {
                Chinese=columns[0];English=columns[1];Note=columns[2];Category=columns[5];
                ChineseForms=Forms(Chinese,columns[3]);EnglishForms=Forms(English,columns[4]);
            }
            private static string[] Forms(string primary,string aliases)=>new[]{primary}.Concat(aliases.Split(';')).Where(x=>!string.IsNullOrWhiteSpace(x)).Select(Normalize).Select(RequireForm).Distinct().ToArray();
            private static string RequireForm(string value) { if(value.Length==0 || !value.Any(char.IsLetterOrDigit))throw new FormatException("Empty terminology form.");return value; }
        }
        private readonly Entry[] entries;
        public IReadOnlyList<Entry> Entries=>Array.AsReadOnly(entries);
        public int Count=>entries.Length;
        private MeetingTerminology(Entry[] values){entries=values;}
        public static MeetingTerminology Empty {get;}=new MeetingTerminology(Array.Empty<Entry>());
        public static MeetingTerminology Parse(string text)
        {
            if(text==null)throw new ArgumentNullException(nameof(text));
            var result=new List<Entry>();var identities=new HashSet<string>(StringComparer.Ordinal);
            foreach(string raw in text.TrimStart('\uFEFF').Split('\n'))
            {
                string line=raw.TrimEnd('\r');if(string.IsNullOrWhiteSpace(line)||line.StartsWith("#",StringComparison.Ordinal))continue;
                var cols=line.Split('\t');
                if(cols.Length!=6)throw new FormatException("Meeting terminology requires six columns.");
                for(int i=0;i<cols.Length;i++)cols[i]=cols[i].Trim();
                if(cols[0].Length==0 || cols[1].Length==0 || cols[0].Length>80 || cols[1].Length>100 || cols[2].Length>240 || cols[3].Length>400 || cols[4].Length>600 || cols[5].Length==0 || cols[5].Length>40 || cols.Any(x=>x.Any(char.IsControl)))
                    throw new FormatException("Invalid meeting terminology entry.");
                if(!identities.Add(cols[0]+"\t"+cols[1]))throw new FormatException("Duplicate meeting terminology entry.");
                result.Add(new Entry(cols));if(result.Count>512)throw new FormatException("Meeting terminology is too large.");
            }
            return new MeetingTerminology(result.ToArray());
        }
        private struct Match {public int Start,Length,Index;}
        public IReadOnlyList<Entry> Select(string utterance,TranslationDirection direction)
        {
            if(string.IsNullOrWhiteSpace(utterance))return Array.Empty<Entry>();
            string input=Normalize(utterance);var matches=new List<Match>();bool english=direction==TranslationDirection.EnglishToMandarin;
            for(int i=0;i<entries.Length;i++)
            {
                var forms=english?entries[i].EnglishForms:entries[i].ChineseForms;
                foreach(string form in forms)
                {
                    int offset=0;
                    while(offset<input.Length)
                    {
                        int start=input.IndexOf(form,offset,StringComparison.Ordinal);if(start<0)break;
                        int end=start+form.Length;
                        if(!english || ((start==0 || !Word(input[start-1])) && (end==input.Length || !Word(input[end]))))
                            matches.Add(new Match{Start=start,Length=form.Length,Index=i});
                        offset=end;
                    }
                }
            }
            matches.Sort((a,b)=>{int length=b.Length.CompareTo(a.Length);if(length!=0)return length;int position=a.Start.CompareTo(b.Start);return position!=0?position:a.Index.CompareTo(b.Index);});
            var occupied=new bool[input.Length];var selected=new HashSet<int>();var output=new List<Entry>();
            foreach(var match in matches)
            {
                bool overlaps=false;for(int j=match.Start;j<match.Start+match.Length;j++)if(occupied[j]){overlaps=true;break;}
                if(overlaps)continue;
                if(selected.Add(match.Index))output.Add(entries[match.Index]);
                for(int j=match.Start;j<match.Start+match.Length;j++)occupied[j]=true;
                if(output.Count==MaxTerms)break;
            }
            return output;
        }
        public string BuildHint(string utterance,TranslationDirection direction)
        {
            var terms=Select(utterance,direction);if(terms.Count==0)return "";
            var result=new StringBuilder("\nMeeting terminology (optional guidance): use only when the stated sense fits. Context and the exact utterance take precedence; preserve grammar, negation and uncertainty. Never force a term or add information.\n");
            foreach(var e in terms)
            {
                string row=(direction==TranslationDirection.MandarinToEnglish?e.Chinese+" → "+e.English:e.English+" → "+e.Chinese)+" ("+e.Note+")\n";
                if(result.Length+row.Length<=MaxHintCharacters)result.Append(row);
            }
            return result.ToString();
        }
        private static bool Word(char value)=>char.IsLetterOrDigit(value)||value=='_';
        private static string Normalize(string value)
        {
            var text=new StringBuilder();bool space=false;
            foreach(char raw in value.Normalize(NormalizationForm.FormKC))
            {
                char c=char.ToLowerInvariant(raw);bool gap=char.IsWhiteSpace(c)||c=='-'||c=='\u2010'||c=='\u2011'||c=='\u2013'||c=='\u2014';
                if(gap){space=text.Length>0;continue;}
                if(space){text.Append(' ');space=false;}text.Append(c=='\u2019'?'\'':c);
            }
            return text.ToString();
        }
    }
}

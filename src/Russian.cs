using System;
using System.IO;
using System.IO.Compression;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Globalization;
using System.Text;

namespace NimaRU {
  // Managed code only. No Unity dependencies and no file writes inside the game.
  public static class Russian {
    sealed class Entry {
      internal ulong Fingerprint;
      internal string Value;
    }
    struct Change {
      internal int Offset, Length;
      internal string Text;
    }
    static readonly Dictionary<long,Entry> table = new Dictionary<long,Entry>();
    static readonly Dictionary<string,string> labels = new Dictionary<string,string>(StringComparer.Ordinal);
    static readonly Dictionary<string,string> search = new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
    static readonly Dictionary<long,string> verified = new Dictionary<long,string>();
    static readonly CompareInfo alphabet = CultureInfo.GetCultureInfo("ru-RU").CompareInfo;
    static readonly byte[] storyHash;
    static readonly Change[] changes;
    static bool enabled = true;
    internal static bool Enabled {get {return enabled;}}

    static string Read(BinaryReader br) {
      return Encoding.UTF8.GetString(br.ReadBytes(br.ReadInt32()));
    }
    static Russian() {
      using (Stream data = typeof(Russian).Assembly.GetManifestResourceStream("ru.gz"))
      using (BinaryReader br = new BinaryReader(new GZipStream(data, CompressionMode.Decompress))) {
        int n=br.ReadInt32();
        for(int i=0;i<n;i++) {
          long id=br.ReadInt64();
          table.Add(id,new Entry { Fingerprint=br.ReadUInt64(), Value=Read(br) });
        }
        n=br.ReadInt32();
        for(int i=0;i<n;i++) {
          string key=Read(br), value=Read(br);
          labels[key]=value;
          search[key]=Fold(value);
        }
        storyHash=br.ReadBytes(32);
        changes=new Change[br.ReadInt32()];
        for(int i=0;i<changes.Length;i++) {
          changes[i]=new Change { Offset=br.ReadInt32(), Length=br.ReadInt32(), Text=Read(br) };
        }
      }
    }
    static byte[] Hash(string s) {
      using (SHA256 h=SHA256.Create()) return h.ComputeHash(Encoding.UTF8.GetBytes(s));
    }
    public static void SetLocale(string code) {
      enabled=code=="en" || (code!=null && code.StartsWith("en-",StringComparison.OrdinalIgnoreCase));
    }
    internal static string Page(long id) {
      Entry entry;
      return enabled && table.TryGetValue(id,out entry) ? entry.Value : null;
    }
    public static string Table(string original,long key) {
      if(String.IsNullOrEmpty(original)) return original;
      Entry e;
      if(!table.TryGetValue(key,out e)) return original;
      // The Japanese locale shares numeric IDs with English.
      lock(verified) {
        string previous;
        if(!verified.TryGetValue(key,out previous) || previous!=original) {
          if(BitConverter.ToUInt64(Hash(original),0)!=e.Fingerprint) return original;
          verified[key]=original;
        }
      }
      return e.Value;
    }
    public static string Story(string s) {
      if(!enabled || String.IsNullOrEmpty(s))return s;
      byte[] actual=Hash(s);
      for(int i=0;i<actual.Length;i++) if(actual[i]!=storyHash[i])return s;
      StringBuilder b=new StringBuilder(s.Length+10000);
      int pos=0;
      foreach(Change c in changes) {
        b.Append(s,pos,c.Offset-pos);
        b.Append(c.Text);
        pos=c.Offset+c.Length;
      }
      return b.Append(s,pos,s.Length-pos).ToString();
    }
    static string Fold(string s) {
      return s.ToUpperInvariant().Replace('Ё','Е');
    }
    public static bool Match(string word,string query) {
      string name;
      return enabled && !String.IsNullOrEmpty(word) && !String.IsNullOrEmpty(query) &&
        search.TryGetValue(word.Trim(),out name) && name.Contains(Fold(query));
    }
    public static int Compare(string a,string b) {
      if(!enabled) return String.Compare(a,b,StringComparison.CurrentCulture);
      return alphabet.Compare(Label(a),Label(b),CompareOptions.IgnoreCase);
    }
    // The scene serializes "Last save: " while the component defaults to "Last Save: ".
    // Translate the completed status so the no-save case has no dangling prefix.
    static string SaveStatus(string value) {
      value=value.Trim();
      if(value.Length==0)return "Последнее сохранение";
      if(value=="No save file found.")return "Нет сохранений.";
      if(value=="0 mins ago")return "Сохранено только что";
      return "Сохранено "+value.Replace(" mins ago"," мин. назад")
        .Replace(" hours ago"," ч. назад").Replace(" days ago"," дн. назад");
    }
    static string One(string s) {
      string t=s.Trim(),v;
      if(labels.TryGetValue(t,out v))return v;
      if(t.StartsWith("Loop ",StringComparison.Ordinal))return "Цикл "+t.Substring(5);
      if(t.StartsWith("NO. ",StringComparison.Ordinal))return "№ "+t.Substring(4);
      const string save="Last save:";
      if(t.StartsWith(save,StringComparison.OrdinalIgnoreCase))return SaveStatus(t.Substring(save.Length));
      if(t.StartsWith("last autosave: ",StringComparison.Ordinal))return "Автосохранение: "+t.Substring(15);
      return s;
    }
    public static string Label(string s) {
      if(String.IsNullOrEmpty(s))return s;
      if(s=="English" || s.StartsWith("English (",StringComparison.Ordinal))return "Русский";
      if(!enabled || s.Length>4096)return s;
      string t=s;
      const string prefix="<noparse></noparse>";
      while(t.StartsWith(prefix,StringComparison.Ordinal))t=t.Substring(prefix.Length);
      string mapped=One(t);
      if(mapped!=t)return mapped;
      if(t.IndexOf('\n')<0)return s;
      string[] parts=t.Replace("\r\n","\n").Split('\n');
      bool touched=false;
      for(int i=0;i<parts.Length;i++) {
        string v=One(parts[i]);
        if(v!=parts[i]) { touched=true; parts[i]=v; }
      }
      return touched?String.Join("\n",parts):s;
    }
  }
}

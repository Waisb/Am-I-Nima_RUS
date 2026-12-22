using System;
using System.IO;
using System.Reflection;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Windows.Forms;
using System.Text;
using System.Linq;
using System.Collections.Generic;
using System.Threading;

[assembly: AssemblyTitle("Am I Nima RU")]
[assembly: AssemblyVersion("1.0.3.0")]

static partial class Installer {
  const string Title="Am I Nima";
  const string Helper="NimaRU.dll";
  static readonly Dictionary<string,string> Clean = new Dictionary<string,string> {
    {"Assembly-CSharp.dll","484939087AFC25E790065FB04B4A6346931F160F489DBB5622295C3E21CA41F1"},
    {"Unity.Localization.dll","8FB76CF735E5D07421B8993FAB7894219AEAFE46D3CBC2A4297A4D12AE0BD918"},
    {"Unity.TextMeshPro.dll","E5D432DA65B497B57777984EE5F5F4CDBF051A39BF9D8418D7EB82AF4FD00936"}
  };
  static byte[] Resource(string name) {
    using(var s=Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
    using(var data=new MemoryStream()) {s.CopyTo(data);return data.ToArray();}
  }
  static string Fingerprint(Stream s) {
    using(SHA256 h=SHA256.Create())return BitConverter.ToString(h.ComputeHash(s)).Replace("-","");
  }
  static string Hash(byte[] bytes) {using(var s=new MemoryStream(bytes))return Fingerprint(s);}
  static string Hash(string path) {
    if(!File.Exists(path))return "";
    using(var s=File.OpenRead(path))return Fingerprint(s);
  }
  static void Require(bool ok,string message) {
    if(!ok)throw new InvalidOperationException(message);
  }
  static void Atomic(string path,byte[] content) {
    if(content==null){File.Delete(path);return;}
    string tmp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
    try {
      File.WriteAllBytes(tmp,content);
      if(File.Exists(path))File.Replace(tmp,path,null);
      else File.Move(tmp,path);
    } finally { if(File.Exists(tmp))File.Delete(tmp); }
  }
  static bool Game(string root) {return File.Exists(Path.Combine(root,"Am I Nima.exe"));}
  // A partial installation must be removable, even after Steam replaces some DLLs.
  sealed class GameState {
    public string Data, Managed, Backup, Manifest, Runtime, RuntimeHash;
    public readonly Dictionary<string,string> Hashes=new Dictionary<string,string>();
    public int Replaced;
    public bool CanRemove {get {return Replaced!=0 || RuntimeHash!="";}}
    public bool Complete {get {return Replaced==Clean.Count && RuntimeHash!="";}}

    public void VerifyData() {
      Require(Hash(Path.Combine(Data,"data.unity3d"))=="18046A4F07DE35D912E1841314FE12215807C77F10ECBD47A1ACDAD5F0666EF5" &&
        Hash(Path.Combine(Data,@"StreamingAssets\aa\StandaloneWindows64\localization-string-tables-english(en)_assets_all.bundle"))=="24F02552692CD1535E500AFC1AB68E369AF946E3B2DCA93F2B7771BD1DD0C0BE",
        "Нужна сборка Steam 27469930 для Windows.");
    }
  }

  static GameState Inspect(string root) {
    Require(Game(root),"В этой папке нет Am I Nima.exe.");
    var game=new GameState();
    game.Data=Path.Combine(root,"Am I Nima_Data");
    game.Managed=Path.Combine(game.Data,"Managed");
    game.Backup=Path.Combine(game.Data,"NimaRU.Backup");
    game.Manifest=Path.Combine(game.Backup,"installed.sha256");
    game.Runtime=Path.Combine(game.Managed,Helper);
    var known=new Dictionary<string,string>();
    if(File.Exists(game.Manifest))foreach(string line in File.ReadAllLines(game.Manifest)) {
      string[] pair=line.Split('|');
      if(pair.Length==2)known[pair[0]]=pair[1];
    }
    foreach(var item in Clean) {
      string now=Hash(Path.Combine(game.Managed,item.Key));
      game.Hashes.Add(item.Key,now);
      bool clean=now==item.Value;
      Require(clean || (known.ContainsKey(item.Key) && now==known[item.Key] && now.Length==64),
        "Не удалось проверить "+item.Key+". Проверьте целостность файлов в Steam.");
      if(!clean)game.Replaced++;
      string orig=Path.Combine(game.Backup,item.Key+".original");
      if(!clean || File.Exists(orig))Require(Hash(orig)==item.Value,"Повреждена резервная копия "+item.Key+".");
    }
    game.RuntimeHash=Hash(game.Runtime);
    Require(game.RuntimeHash=="" || (known.ContainsKey(Helper) && game.RuntimeHash==known[Helper]),
      "В папке Managed уже есть другой файл NimaRU.dll.");
    return game;
  }

  static string Change(string root,string mode) {
    bool remove=mode=="--remove", check=mode=="--check";
    if(!check)Require(Process.GetProcessesByName("Am I Nima").Length==0,"Сначала закройте игру.");
    var game=Inspect(root);
    if(!remove)game.VerifyData();
    byte[] helper=Resource(Helper);
    if(check) {
      Require(!game.CanRemove || (game.Complete && game.RuntimeHash==Hash(helper)),
        "Установлена другая версия перевода или часть файлов отсутствует.");
      return game.CanRemove?"Перевод установлен. Файлы проверены.":"Перевод не установлен. Версия игры подходит.";
    }

    string managed=game.Managed, backup=game.Backup, manifest=game.Manifest, runtime=game.Runtime;
    var originals=new Dictionary<string,byte[]>();
    var changes=new Dictionary<string,byte[]>();
    var hashes=new List<string>();
    foreach(var item in Clean) {
      string path=Path.Combine(managed,item.Key), orig=Path.Combine(backup,item.Key+".original");
      string now=game.Hashes[item.Key];
      byte[] bytes=File.ReadAllBytes(now==item.Value?path:orig);
      Require(Hash(bytes)==item.Value,"Файл "+item.Key+" изменился. Повторите попытку.");
      originals.Add(orig,bytes);
      byte[] next=remove?bytes:Rewrite.Patch(item.Key,bytes,helper,managed);
      string nextHash=Hash(next);
      if(!remove)hashes.Add(item.Key+"|"+nextHash);
      if(now!=nextHash)changes[path]=next;
    }
    if(!remove) {
      Directory.CreateDirectory(backup);
      foreach(var orig in originals) {
        if(!File.Exists(orig.Key))Atomic(orig.Key,orig.Value);
        Require(Hash(orig.Key)==Hash(orig.Value),"Ошибка записи резервной копии.");
      }
      hashes.Add(Helper+"|"+Hash(helper));
      changes[manifest]=Encoding.ASCII.GetBytes(String.Join("\r\n",hashes));
      changes[runtime]=helper;
    } else {
      if(File.Exists(runtime))changes[runtime]=null;
      if(File.Exists(manifest))changes[manifest]=null;
    }
    var undo=new Stack<KeyValuePair<string,byte[]>>();
    try {
      // The records exist before the first DLL is replaced. A failed write is rolled back.
      foreach(var pair in changes.OrderBy(p=> !remove && p.Key==manifest ? 0 : (!remove && p.Key==runtime?1:2))) {
        var old=File.Exists(pair.Key)?File.ReadAllBytes(pair.Key):null;
        Atomic(pair.Key,pair.Value);
        undo.Push(new KeyValuePair<string,byte[]>(pair.Key,old));
        Require(Hash(pair.Key)==(pair.Value==null?"":Hash(pair.Value)),"Ошибка проверки записи "+Path.GetFileName(pair.Key));
      }
    } catch {
      while(undo.Count>0) {
        var old=undo.Pop();
        try {Atomic(old.Key,old.Value);} catch(Exception e){Console.Error.WriteLine(e.Message);}
      }
      throw;
    }
    if(remove) {
      foreach(string orig in originals.Keys)if(File.Exists(orig))File.Delete(orig);
      if(Directory.Exists(backup) && Directory.GetFileSystemEntries(backup).Length==0)Directory.Delete(backup);
      return "Перевод удалён.";
    }
    return "Перевод установлен.";
  }
  static string Find() {
    var candidates=new List<string>();
    foreach(string start in new[]{AppDomain.CurrentDomain.BaseDirectory,Environment.CurrentDirectory}) {
      var dir=new DirectoryInfo(start);
      for(int i=0;dir!=null && i<4;i++,dir=dir.Parent) {
        candidates.Add(dir.FullName);
        candidates.Add(Path.Combine(dir.FullName,"Am I Nima"));
      }
    }
    var steam=Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam","SteamPath",null) as string;
    if(!String.IsNullOrEmpty(steam)){
      candidates.Add(Path.Combine(steam,@"steamapps\common\Am I Nima"));
      string libs=Path.Combine(steam,@"steamapps\libraryfolders.vdf");
      if(File.Exists(libs))foreach(string l in File.ReadLines(libs)) {
        var p=l.Split('"');
        if(p.Length>3 && p[1]=="path")candidates.Add(Path.Combine(p[3].Replace(@"\\",@"\"),@"steamapps\common\Am I Nima"));
      }
    }
    return candidates.FirstOrDefault(Game)??"";
  }
  [STAThread]
  static int Main(string[] args) {
    AppDomain.CurrentDomain.AssemblyResolve+=delegate(object sender,ResolveEventArgs e) {
      return new AssemblyName(e.Name).Name=="Mono.Cecil"?Assembly.Load(Resource("Mono.Cecil.dll")):null;
    };
    bool first;
    using(var mutex=new Mutex(true,"Local\\NimaRU_3224600_Installer",out first)) {
      if(!first){if(args.Length==0)MessageBox.Show("Установщик уже открыт.",Title);return 2;}
      try {
        if(args.Length==0){Window();return 0;}
        Require(args.Length==2 && new[]{"--check","--install","--remove"}.Contains(args[0]),"Usage: AmINima-RU.exe --check|--install|--remove <game directory>");
        Console.SetOut(new StreamWriter(Console.OpenStandardOutput(),new UTF8Encoding(false)){AutoFlush=true});
        Console.SetError(new StreamWriter(Console.OpenStandardError(),new UTF8Encoding(false)){AutoFlush=true});
        Console.WriteLine(Change(Path.GetFullPath(args[1]),args[0]));
        return 0;
      } catch(Exception e){if(args.Length==0)MessageBox.Show(e.Message,Title);else Console.Error.WriteLine(e);return 1;}
    }
  }
}

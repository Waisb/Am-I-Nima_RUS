using System;
using System.IO;
using System.Collections.Generic;
using System.Text;
using NimaRU;
using Ink.Runtime;

class Test {
  static void Assert(bool value,string name){if(!value)throw new InvalidDataException(name);}
  static void Main(string[] args) {
    Console.OutputEncoding=Encoding.UTF8;
    var source=File.ReadAllText(args[0]);
    var localized=Russian.Story(source);
    Assert(localized==File.ReadAllText(args[1]),"story map mismatch");
    Assert(localized.Contains("Он бежит в уголок и ложится спать.") && !localized.Contains("семенит"),"Whiskers");
    Assert(Russian.Label("Back")=="Назад" && Russian.Label("Go Back")=="Назад","other back buttons");
    Assert(Russian.Match("Confusion","растер") && Russian.Match("Fruit Fly Boy","мушка"),"updated keyword search");
    Assert(Russian.Label("New Game")=="Новая игра","title");
    Assert(Russian.Label("<noparse></noparse>Click to Start")=="Нажми, чтобы начать","intro");
    Assert(Russian.Label("Settings\n")=="Настройки","settings");
    Assert(Russian.Label("Search...")=="Поиск…","search");
    Assert(Russian.Label("Last save: 0 mins ago")=="Сохранено только что","recent save");
    Assert(Russian.Label("Last save: 59 mins ago")=="Сохранено 59 мин. назад","minutes");
    Assert(Russian.Label("Last Save: 12 hours ago")=="Сохранено 12 ч. назад","hours");
    Assert(Russian.Label("Last save: 10 days ago")=="Сохранено 10 дн. назад","days");
    Assert(Russian.Label("Last save: No save file found.")=="Нет сохранений.","no save");
    Assert(Russian.Label("Quit without saving?")=="Выйти из игры?","exit");
    Assert(Russian.Label("Go back to main menu?")=="Вернуться в меню?","back to title");
    Assert(Russian.Label("Unsaved progress will be lost.")=="Прогресс не сохранится.","warning");
    Assert(Russian.Match("Pearl","перл") && Russian.Match("Mom","ма") && Russian.Match("Fossil","кам"),"Russian search");
    Assert(Russian.Compare("Guilt","Anger")<0,"alphabet");
    Assert(Russian.Label("NIMA")=="НИМА","names");
    Assert(Russian.Story(source+" ")==source+" ","guard");
    if(args.Length>2){
      int n=0;
      foreach(var line in File.ReadAllLines(args[2])) {
        var a=line.Split('|');
        var actual=Russian.Table(Encoding.UTF8.GetString(Convert.FromBase64String(a[1])),long.Parse(a[0]));
        Assert(actual==Encoding.UTF8.GetString(Convert.FromBase64String(a[2])),"table "+a[0]);
        n++;
      }
      Console.WriteLine("Tables checked: "+n);
    }
    var en=new Story(source);
    var ru=new Story(localized);
    for(int i=0;i<24 && en.canContinue;i++) {
      var a=en.Continue();
      Assert(ru.canContinue,"navigation");
      var b=ru.Continue();
      Assert(en.currentTags.Count==ru.currentTags.Count,"metadata");
      Assert(en.currentChoices.Count==ru.currentChoices.Count,"choice count");
      if(i<10)Console.WriteLine(b.Trim());
    }
    var saved=ru.state.ToJson();
    var restored=new Story(localized);
    restored.state.LoadJson(saved);
    Assert(restored.currentChoices.Count==ru.currentChoices.Count,"save");
    Russian.SetLocale("ja");
    Assert(Russian.Label("Last save: 12 hours ago")=="Last save: 12 hours ago","save status locale");
    Assert(Russian.Story(source)==source && Russian.Label("New Game")=="New Game","Japanese");
    Console.WriteLine("OK");
  }
}

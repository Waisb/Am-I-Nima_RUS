using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using NimaRU;

// Runs before the first scene in a disposable copy, using level2's UI dimensions.
public class LayoutQA {
  static TMP_FontAsset regular,bold;
  static string log;
  static void Say(string msg) { File.AppendAllText(log,msg+"\n"); }
  static void Require(bool ok,string msg) { if(!ok)throw new Exception(msg); }
  static RectTransform Box(Transform parent,string name,float w,float h,float x=0) {
    var shape=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
    if(parent!=null)shape.SetParent(parent,false);
    shape.sizeDelta=new Vector2(w,h);
    shape.anchoredPosition=new Vector2(x,0);
    return shape;
  }
  static TextMeshProUGUI Label(Transform box,float w,float h,float pt,bool isButton) {
    var rt=Box(box,"Text (TMP)",w,h);
    var label=rt.gameObject.AddComponent<TextMeshProUGUI>();
    label.font=pt>21?bold:regular;
    label.alignment=isButton?TextAlignmentOptions.Center:TextAlignmentOptions.Top;
    label.enableAutoSizing=false;
    label.fontSize=pt;
    label.characterSpacing=isButton?5:0;
    label.wordSpacing=isButton?-6:0;
    label.fontStyle=isButton?FontStyles.UpperCase:FontStyles.Normal;
    label.enableWordWrapping=true;
    return label;
  }
  static Bounds Render(TextMeshProUGUI t,string original){
    t.text=original;
    t.ForceMeshUpdate(true,true);
    var info=t.textInfo;
    var text=String.Concat(info.characterInfo.Take(info.characterCount).Select(c=>c.character).ToArray());
    var b=t.textBounds;
    Say(original+" => "+text+" width "+b.size.x+" lines "+info.lineCount);
    Require(text.Length>0 && info.lineCount==1 && b.size.x>1f && b.size.x<t.rectTransform.rect.width-5,"wrap or overflow "+original);
    if(Russian.Label(original)!=original)Require(text.ToUpperInvariant()==Russian.Label(original).ToUpperInvariant(),"wrong text "+text);
    return b;
  }
  // The two history panels use different typography from the pause menu.
  static void TestHistory(RectTransform canvas) {
    foreach(bool words in new[]{true,false}) {
      var panel=Box(canvas,words?"Combine History Menu Canvas (Disable)":"Conversation History Menu Canvas",1920,1080);
      var button=Box(panel,"UI Button",405.36f,125.53f);
      var back=Label(button,209.22f,68.88f,67,true);
      back.characterSpacing=back.wordSpacing=0;
      back.text="BACK";
      back.ForceMeshUpdate(true,true);
      var info=back.textInfo;
      var text=String.Concat(info.characterInfo.Take(info.characterCount).Select(c=>c.character).ToArray());
      Say(panel.name+" "+text+" width "+back.textBounds.size.x+" lines "+info.lineCount);
      Require(text=="НАЗАД" && info.lineCount==1 && back.textBounds.size.x<=204f,"history back button");
      Require(Math.Abs(back.textBounds.center.x)<1f,"back button alignment");

      var title=Label(panel,words?635.59f:635f,526.7f,134,false);
      title.name="Text Title";
      title.fontStyle=FontStyles.UpperCase;
      title.alignment=TextAlignmentOptions.TopLeft;
      title.fontSizeMin=words?100f:100.5f;
      title.fontSizeMax=134;
      title.enableAutoSizing=true;
      title.lineSpacing=-56;
      title.text=words?"Word\nHistory":"Dialogue\nHistory";
      title.ForceMeshUpdate(true,true);
      info=title.textInfo;
      text=String.Concat(info.characterInfo.Take(info.characterCount).Select(c=>c.character).ToArray());
      float step=info.lineInfo[0].baseline-info.lineInfo[1].baseline;
      Say("History title "+text.Replace("\n","/")+" width "+title.textBounds.size.x+" lines "+info.lineCount+" step "+step);
      Require(text==(words?"ИСТОРИЯ\nСЛОВ":"ИСТОРИЯ\nДИАЛОГОВ"),"history heading text");
      Require(info.lineCount==2 && step>=86 && step<=120 && title.textBounds.size.x<=631,"history heading layout");
    }
  }
  static void TestDialogueSkip(RectTransform canvas) {
    var group=Box(canvas,"Story Control Buttons",319.79f,20);
    var layout=group.gameObject.AddComponent<VerticalLayoutGroup>();
    layout.childControlWidth=false;
    layout.childControlHeight=true;
    layout.childForceExpandWidth=false;
    var button=Box(group,"Button Skip",50.97f,20,25.48f);
    var t=Label(button,0,0,20,false);
    t.rectTransform.anchorMin=Vector2.zero;
    t.rectTransform.anchorMax=Vector2.one;
    t.alignment=TextAlignmentOptions.Center;
    t.text="SKIP";
    LayoutRebuilder.ForceRebuildLayoutImmediate(group);
    t.ForceMeshUpdate(true,true);
    var info=t.textInfo;
    var text=String.Concat(info.characterInfo.Take(info.characterCount).Select(c=>c.character).ToArray());
    var b=t.textBounds;
    var rect=t.rectTransform.rect;
    Say("Dialogue "+text+" size "+b.size+" button "+rect.size+" lines "+info.lineCount);
    Require(text=="ПРОПУСК" && info.lineCount==1,"dialogue skip wrap");
    Require(b.min.x>=rect.xMin+2 && b.max.x<=rect.xMax-2 && b.min.y>=rect.yMin && b.max.y<=rect.yMax,"dialogue skip bounds");
    Require(Math.Abs(b.center.x)<1 && Math.Abs(button.anchoredPosition.x-rect.width/2)<0.1f,"dialogue skip alignment");
  }
  static void Test() {
    var fonts=Resources.LoadAll<TMP_FontAsset>("");
    Say(String.Join(";",fonts.Select(f=>f.name).ToArray()));
    bold=fonts.First(f=>f.name.StartsWith("MontserratBold-"));
    regular=fonts.First(f=>f.name.StartsWith("MontserratRegular-"));
    var canvas=Box(null,"Anchor",800,450);
    canvas.gameObject.AddComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;
    TestHistory(canvas);
    TestDialogueSkip(canvas);
    var group=Box(canvas,"Options",640,360);
    var b=Box(group,"Resume",640,60);
    var l=Box(b,"Tail",45,45,-95);
    var r=Box(b,"Head",45,45,95);
    var t=Label(b,640,60,28.63f,true);
    foreach(var key in new[]{"Resume","Settings","Save","Load","How To Play","Main Menu","Quit Game","Debug Save","Resume"}){
      var bounds=Render(t,key);
      float gapLeft=bounds.min.x-l.anchoredPosition.x-22.5f;
      float gapRight=r.anchoredPosition.x-bounds.max.x-22.5f;
      Say("  gaps "+gapLeft+" "+gapRight);
      Require(gapLeft>=8.99 && gapRight>=8.99 && r.anchoredPosition.x<=297.5f,"decorations overlap "+key);
    }
    Russian.SetLocale("ja");
    Render(t,"Save");
    Require(l.anchoredPosition.x==-95f && r.anchoredPosition.x==95f,"restore");
    Russian.SetLocale("en");
    var dialog=Box(canvas,"Overwrite",420,189.5f);
    var title=Label(dialog,420,51.3f,32,false);
    var warning=Label(dialog,420,51.3f,20,false);
    var last=Label(dialog,420,31.8f,20,false);
    var warnBounds=Render(warning,"Unsaved progress will be lost.");
    foreach(string heading in new[]{"Quit without saving?","Go back to main menu?"}){
      var hb=Render(title,heading);
      float gap=(hb.min.y-29.18f)-(warnBounds.max.y-76.3f);
      Say("  title margin "+(420-hb.size.x)/2+" warning gap "+gap);
      Require(gap>0,"header overlaps warning");
    }
    foreach(string message in new[]{"Last save: 0 mins ago","Last save: 59 mins ago","Last save: 23 hours ago","Last save: 12345 days ago","Last save: No save file found."}){
      var sb=Render(last,message);
      float gap=(warnBounds.min.y-76.3f)-(sb.max.y-93.9f);
      Say("  save margin "+(420-sb.size.x)/2+" warning gap "+gap);
      Require(gap>0,"save overlaps warning");
    }
  }
  public static void Run() {
    log=Path.Combine(Application.dataPath,"../LayoutQA.log");
    File.WriteAllText(log,"LayoutQA\n");
    try { Test(); Say("OK"); }
    catch(Exception e) { Say(e.ToString()); }
    finally { Application.Quit(); }
  }
}

using UnityEngine;

namespace NimaRU {
  // A transcription on demand leaves the original hand-drawn spread visible.
  public static class Diary {
    static GUIStyle body, head, hint;
    static GUIStyle Style(TextAnchor alignment, bool bold) {
      var style=new GUIStyle(GUI.skin.label);
      style.alignment=alignment;
      style.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;
      style.wordWrap=true;
      style.richText=false;
      style.padding=new RectOffset(0,0,0,0);
      style.normal.textColor=Color.white;
      return style;
    }
    static void Fill(Rect area,Color c) {
      GUI.color=c;
      GUI.DrawTexture(area,Texture2D.whiteTexture);
    }
    public static void Draw(SpriteRenderer pages) {
      if(!pages || !pages.enabled || !pages.gameObject.activeInHierarchy ||
         pages.color.a<0.92f || !pages.isVisible || Event.current.type!=EventType.Repaint)return;
      string left=Russian.Page(5742043830665216L);
      if(left==null)return;
      Render(left,Input.GetKey(KeyCode.F2));
    }
    static void Render(string left,bool reading) {
      if(body==null) {
        body=Style(TextAnchor.UpperLeft,false);
        head=Style(TextAnchor.MiddleCenter,true);
        hint=Style(TextAnchor.MiddleCenter,false);
      }
      float w=Screen.width,h=Screen.height;
      float unit=Mathf.Min(w/1280f,h/720f);
      Color saved=GUI.color;
      int oldDepth=GUI.depth;
      try {
        GUI.depth=-110;
        if(!reading) {
          var area=new Rect(w/2-196*unit,17*unit,392*unit,33*unit);
          Fill(area,new Color(.06f,.08f,.1f,.91f));
          hint.fontSize=Mathf.RoundToInt(17*unit);
          GUI.color=new Color(.97f,.92f,.65f);
          GUI.Label(area,"Удерживай F2, чтобы прочесть дневник",hint);
          return;
        }
        var a=new GUIContent(left+"\n\n— Классные Броксы!\n— Спасибо!\n\n(Пёрл, прости меня, пожалуйста.)");
        var b=new GUIContent(Russian.Page(5742009873580032L));
        float x=w/2-550*unit, y=h/2-302*unit;
        float width=493*unit,height=446*unit;
        body.fontSize=Mathf.RoundToInt(21*unit);
        while(body.fontSize>9 && Mathf.Max(body.CalcHeight(a,width),body.CalcHeight(b,width))>height)
          body.fontSize--;
        head.fontSize=Mathf.RoundToInt(27*unit);
        Fill(new Rect(0,0,w,h),new Color(.025f,.03f,.05f,.82f));
        Fill(new Rect(x,y,1100*unit,604*unit),new Color(1f,.964f,.785f));
        Fill(new Rect(x+549*unit,y+96*unit,2*unit,height),new Color(.70f,.63f,.44f));
        GUI.color=new Color(.47f,.055f,.06f);
        GUI.Label(new Rect(x,y+21*unit,1100*unit,54*unit),"НЕ ВЕРЬ ЭТОЙ ЖЕНЩИНЕ. УБЕЙ ЕЁ.",head);
        GUI.color=new Color(.105f,.125f,.15f);
        GUI.Label(new Rect(x+32*unit,y+96*unit,width,height),a,body);
        GUI.Label(new Rect(x+575*unit,y+96*unit,width,height),b,body);
        hint.fontSize=Mathf.RoundToInt(16*unit);
        GUI.Label(new Rect(x,y+554*unit,1100*unit,31*unit),"Отпусти F2, чтобы вернуться к рисунку",hint);
      } finally { GUI.color=saved; GUI.depth=oldDepth; }
    }
  }
}

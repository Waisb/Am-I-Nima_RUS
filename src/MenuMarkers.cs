using UnityEngine;

namespace NimaRU {
  // Pause buttons use two animated Images at fixed positions around the English label.
  // Cache only those pairs. The animator owns their colour, we only change their X.
  public sealed class MenuMarkers {
    const float Gap=9f;
    readonly RectTransform left,right;
    readonly float originalLeft,originalRight;

    MenuMarkers(RectTransform left,RectTransform right) {
      this.left=left;
      this.right=right;
      originalLeft=left.anchoredPosition.x;
      originalRight=right.anchoredPosition.x;
    }

    public static MenuMarkers Bind(Component label) {
      if(label.name!="Text (TMP)")return null;
      var button=label.transform.parent;
      if(!button || !button.parent)return null;
      var group=button.parent;
      // The dialogue row keeps the button's left edge fixed and uses its own width.
      // Widen the hit area along with the stretched text. Credits use a different button.
      if(button.name=="Button Skip" && group.name=="Story Control Buttons") {
        var rect=button as RectTransform;
        if(Russian.Enabled && rect && rect.rect.width<92f)
          rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,92f);
        return null;
      }
      bool pause=group.name=="Options" && group.parent && group.parent.name=="Anchor";
      bool credits=group.name=="Credit Canvas" && button.name=="Skip Button";
      if(!pause && !credits)return null;
      var tail=button.Find("Tail") as RectTransform;
      var head=button.Find("Head") as RectTransform;
      if(!tail || !head)return null;
      return new MenuMarkers(tail,head);
    }

    static void SetX(RectTransform marker,float x) {
      var p=marker.anchoredPosition;
      if(Mathf.Abs(p.x-x)<0.01f)return;
      p.x=x;
      marker.anchoredPosition=p;
    }

    // TMP textBounds and both centred markers share the button's local units.
    // Wait until TMP has applied capitalization, fallback fonts and character spacing.
    public void Place(Bounds bounds) {
      if(!left || !right)return;
      if(!Russian.Enabled) {
        SetX(left,originalLeft);
        SetX(right,originalRight);
        return;
      }
      if(!(bounds.size.x>0f))return;
      SetX(left,bounds.min.x-Gap-left.rect.width*0.5f);
      SetX(right,bounds.max.x+Gap+right.rect.width*0.5f);
    }
  }
}

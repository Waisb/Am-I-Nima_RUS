using System;
using System.IO;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using System.Collections.Generic;

internal static class Rewrite {
  const string Tables="UnityEngine.Localization.Tables.";
  const string L10n="UnityEngine.Localization.";
  static MethodDefinition Method(ModuleDefinition mod,string type,string name,params string[] parameters) {
    return mod.GetType(type).Methods.Single(m => m.Name==name &&
      m.Parameters.Select(p=>p.ParameterType.FullName).SequenceEqual(parameters));
  }
  static void Prepend(MethodDefinition m,params Instruction[] prefix) {
    var il=m.Body.GetILProcessor();
    var start=m.Body.Instructions[0];
    foreach(var i in prefix)il.InsertBefore(start,i);
  }
  static void HookMenuMarkers(ModuleDefinition mod,ModuleDefinition ru) {
    const string ui="TMPro.TextMeshProUGUI", markers="NimaRU.MenuMarkers";
    var field=new FieldDefinition("nimaRuMarkers",FieldAttributes.Private|FieldAttributes.NotSerialized,
      mod.ImportReference(ru.GetType(markers)));
    mod.GetType(ui).Fields.Add(field);
    var bind=mod.ImportReference(Method(ru,markers,"Bind","UnityEngine.Component"));
    var place=mod.ImportReference(Method(ru,markers,"Place","UnityEngine.Bounds"));
    Prepend(Method(mod,ui,"Awake"),Instruction.Create(OpCodes.Ldarg_0),
      Instruction.Create(OpCodes.Ldarg_0),Instruction.Create(OpCodes.Call,bind),Instruction.Create(OpCodes.Stfld,field));

    // Use the finished glyph positions only for marked labels, never during TMP measurement.
    var mesh=Method(mod,ui,"GenerateTextMesh");
    var end=mesh.Body.Instructions.Last();
    if(end.OpCode!=OpCodes.Ret)throw new InvalidDataException(mesh.FullName);
    var il=mesh.Body.GetILProcessor();
    il.InsertBefore(end,Instruction.Create(OpCodes.Ldarg_0));
    il.InsertBefore(end,Instruction.Create(OpCodes.Ldfld,field));
    il.InsertBefore(end,Instruction.Create(OpCodes.Brfalse_S,end));
    il.InsertBefore(end,Instruction.Create(OpCodes.Ldarg_0));
    il.InsertBefore(end,Instruction.Create(OpCodes.Ldfld,field));
    il.InsertBefore(end,Instruction.Create(OpCodes.Ldarg_0));
    il.InsertBefore(end,Instruction.Create(OpCodes.Call,Method(mod,"TMPro.TMP_Text","get_textBounds")));
    il.InsertBefore(end,Instruction.Create(OpCodes.Callvirt,place));
  }
  internal static byte[] Patch(string name,byte[] original,byte[] helper,string managed) {
    using(var resolver=new DefaultAssemblyResolver()) {
      resolver.AddSearchDirectory(managed);
      using(var src=new MemoryStream(original))
      using(var dll=new MemoryStream(helper))
      using(var mod=ModuleDefinition.ReadModule(src,new ReaderParameters{AssemblyResolver=resolver}))
      using(var ru=ModuleDefinition.ReadModule(dll))
      using(var result=new MemoryStream()) {
        Func<string,MethodReference> hook = id => mod.ImportReference(
          ru.GetType("NimaRU.Russian").Methods.Single(m=>m.Name==id));
        if(name=="Assembly-CSharp.dll") {
          var start=Method(mod,"BasicInkExample","StartStory");
          var diary=mod.GetType("DiaryController");
          var draw=new MethodDefinition("OnGUI",MethodAttributes.Private | MethodAttributes.HideBySig,mod.TypeSystem.Void);
          diary.Methods.Add(draw);
          var gui=draw.Body.GetILProcessor();
          gui.Emit(OpCodes.Ldarg_0);
          gui.Emit(OpCodes.Ldfld,diary.Fields.Single(f=>f.Name=="diary"));
          gui.Emit(OpCodes.Call,mod.ImportReference(Method(ru,"NimaRU.Diary","Draw","UnityEngine.SpriteRenderer")));
          gui.Emit(OpCodes.Ret);
          var entry=start.Body.Instructions.Single(i=>i.OpCode==OpCodes.Newobj &&
            ((MethodReference)i.Operand).DeclaringType.FullName=="Ink.Runtime.Story");
          start.Body.GetILProcessor().InsertBefore(entry,Instruction.Create(OpCodes.Call,hook("Story")));
          var match=Method(mod,"ConceptSearchTermsManager","IsMatch","System.String","System.String");
          if(!match.IsStatic)throw new InvalidDataException("IsMatch");
          Prepend(match,Instruction.Create(OpCodes.Ldarg_0),Instruction.Create(OpCodes.Ldarg_1),
            Instruction.Create(OpCodes.Call,hook("Match")),Instruction.Create(OpCodes.Brfalse,match.Body.Instructions[0]),
            Instruction.Create(OpCodes.Ldc_I4_1),Instruction.Create(OpCodes.Ret));
          foreach(string sort in new[]{"SortByAlpha","SortByAlphaReverse"}) {
            var method=Method(mod,"WordBank",sort,"ConceptWord","ConceptWord");
            var cmp=method.Body.Instructions.Single(i=>i.OpCode==OpCodes.Callvirt && ((MethodReference)i.Operand).Name=="CompareTo");
            cmp.OpCode=OpCodes.Call; cmp.Operand=hook("Compare");
          }
          var lang=Method(mod,"LanguageLocaleSetting","PopulateDropdown");
          var call=lang.Body.Instructions.Single(i=>i.OpCode==OpCodes.Call && ((MethodReference)i.Operand).Name=="GetLocaleDisplayName");
          lang.Body.GetILProcessor().InsertAfter(call,Instruction.Create(OpCodes.Call,hook("Label")));
        } else if(name=="Unity.Localization.dll") {
          var get=Method(mod,Tables+"TableEntryData","get_Localized");
          var il=get.Body.GetILProcessor();
          var ret=get.Body.Instructions.Last();
          il.InsertBefore(ret,Instruction.Create(OpCodes.Ldarg_0));
          il.InsertBefore(ret,Instruction.Create(OpCodes.Call,Method(mod,Tables+"TableEntryData","get_Id")));
          il.InsertBefore(ret,Instruction.Create(OpCodes.Call,hook("Table")));
          var set=Method(mod,L10n+"Settings.LocalizationSettings","SetSelectedLocale",L10n+"Locale");
          var id=new VariableDefinition(mod.GetType(L10n+"LocaleIdentifier"));
          set.Body.Variables.Add(id);
          Prepend(set,Instruction.Create(OpCodes.Ldarg_1),Instruction.Create(OpCodes.Brfalse,set.Body.Instructions[0]),
            Instruction.Create(OpCodes.Ldarg_1),Instruction.Create(OpCodes.Callvirt,Method(mod,L10n+"Locale","get_Identifier")),
            Instruction.Create(OpCodes.Stloc,id),Instruction.Create(OpCodes.Ldloca,id),
            Instruction.Create(OpCodes.Call,Method(mod,L10n+"LocaleIdentifier","get_Code")),
            Instruction.Create(OpCodes.Call,hook("SetLocale")));
        } else if(name=="Unity.TextMeshPro.dll") {
          HookMenuMarkers(mod,ru);
          // A single font atlas fills up before all Russian glyphs fit.
          var readFont=Method(mod,"TMPro.TMP_FontAsset","ReadFontAssetDefinition");
          Prepend(readFont,Instruction.Create(OpCodes.Ldarg_0),Instruction.Create(OpCodes.Ldc_I4_1),
            Instruction.Create(OpCodes.Call,Method(mod,"TMPro.TMP_FontAsset","set_isMultiAtlasTexturesEnabled","System.Boolean")));
          // Localize serialized labels at display time. Keep internal strings used in comparisons intact.
          foreach(var m in new[]{Method(mod,"TMPro.TMP_Text","PopulateTextBackingArray","System.String"),
                                  Method(mod,"TMPro.TMP_Text","SetText","System.String","System.Boolean")}) {
            Prepend(m,Instruction.Create(OpCodes.Ldarg_1),Instruction.Create(OpCodes.Call,hook("Label")),
              Instruction.Create(OpCodes.Starg,m.Parameters[0]));
          }
        } else throw new InvalidDataException(name);
        mod.Write(result);
        var bytes=result.ToArray();
        using(var check=ModuleDefinition.ReadModule(new MemoryStream(bytes))) {
          if(!check.AssemblyReferences.Any(r=>r.Name=="NimaRU"))throw new InvalidDataException(name);
        }
        return bytes;
      }
    }
  }
}

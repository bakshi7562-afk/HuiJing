using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows.Forms;
using D=System.Collections.Generic.Dictionary<string,object>;

partial class Studio {
 void testRC24(){
  var log24=new List<string>();
  Action<bool,string> ok=(v,s)=>log24.Add((v?"PASS ":"FAIL ")+s);
  try{
   previewing=true;
   ok(adult24&&dir==Path.Combine(common24,"Private24")&&Text.Contains("18+"),"adult session title and private folder");
   ok(!enable12&&!learn10,"private learning off by default");
   ok(dual17&&skeleton24,"review enabled by default");
   ok(root7==Path.Combine(dir,"works"),"independent gallery");
   ok(new[]{prefs10,path12,fav10,preferences17,preferences20}.All(p=>Path.GetDirectoryName(p)==dir),"independent personal settings");
   var parent=Path.Combine(common24,"extensions17.json");
   Directory.CreateDirectory(common24);
   File.WriteAllText(parent,J().Serialize(new D{{"model","parent.onnx"},{"csv","private.csv"},{"dual",false},{"percent",36},{"pair24",60}}));
   string before=File.ReadAllText(parent);
   init17();
   ok(dual17&&wdPath17=="parent.onnx"&&csv17==""&&threshold17==36,"only inherit model settings");
   ok(readConfig24(fav10)==fav10&&readConfig24(path12)==path12,"no fallback to ordinary terms");
   ok(pair24==20&&pose24==25&&face24==25,"separate default cutoffs");
   readLimits24(new D{{"face24",101},{"pose24",4},{"pair24","bad"}});
   ok(pair24==20&&pose24==25&&face24==25,"invalid values reset");
   pair24=32;pose24=23;face24=27;skeleton24=false;
   save17(up17,"ad.onnx","ad.csv",39);pair24=20;init17();
   ok(pair24==32&&pose24==23&&face24==27&&!skeleton24&&threshold17==39&&csv17=="ad.csv","round trip private settings");
   ok(File.ReadAllText(parent)==before,"common config unchanged");
   var result=new D{{"ratings24",new D{{"general",.8},{"explicit",.12}}},{"pose24",new D{{"count",1},{"note","test"}}}};
   string report=summary24(result,2);
   ok(report.Contains("80.0")&&report.Contains("—")&&report.Contains("12.0"),"missing score not zero");
   ok(report.Contains("不一致")&&!summary24(result,1).Contains("不一致")&&!summary24(result,-1).Contains("不一致"),"mismatch only for known counts");
   var bank=new Dictionary<string,Word17>();var chosen=new HashSet<string>();var ordered=new List<string>();
   Func<string,string,D> make=(tag,g)=>new D{{"tag",tag},{"score",.30},{"group24",g}};
   add17(bank,"standing","TXT",-1);
   refreshTags24(bank,new[]{make("standing","pose"),make("holding_hands","pair"),make("smile","face"),make("general","rating")},chosen,ordered);
   ok(bank.Count==3&&bank[norm("holding_hands")].group24=="pair","only allowed groups");
   ok(chosen.Count==0&&ordered.Count==0,"no automatic selection");
   ordered.AddRange(bank.Keys);chosen.UnionWith(ordered);
   int removed=refreshTags24(bank,new[]{make("smile","face")},chosen,ordered);
   ok(removed==1&&chosen.Count==2&&!chosen.Contains(norm("holding_hands")),"stale WD tags removed");
   ok(bank["standing"].score<0&&bank["standing"].source=="TXT"&&chosen.Contains("standing"),"TXT survives WD rescore");
   var arranged=motionOrder24(new[]{"standing","both people holding hands","holding hands","(holding hands:1.2)","person on the left extends arm"});
   ok(arranged.Length==4&&arranged[0]=="holding hands"&&arranged.Contains("(holding hands:1.2)")&&arranged.Last().Contains("left"),"WAI order and narrow duplicate removal");
   ok(motionClass24("side by side")=="互动"&&motionClass24("touching shoulder")=="接触"&&motionClass24("person on the left")=="方位"&&motionClass24("kneeling")=="姿势","motion review groups");
   refEn[1]="standing face to face, holding hands";refEn[4]="soft light";custom.Text="(blue sky:1.2)";
   smart=true;pref4="SDXL";string wai=positive();
   ok(wai.Contains("holding hands")&&wai.Contains("(blue sky:1.2)")&&!wai.Contains("Preserve the visible"),"WAI tag and weight");
   pref4=turbo4;string k=positive();
   ok(k.Contains("Preserve the visible")&&k.Contains("holding hands")&&k.Contains("soft light")&&k.Contains("(blue sky:1.2)"),"KREA2 grouped instructions");
   ok(!k.Contains("explicit")&&!k.Contains("18+")&&!wai.Contains("explicit"),"no invented rating tags");
   pref4="SDXL";refEn[8]="full body";refEn[13]="foreground, medium shot";
   ok(positive().Contains("full body")&&!positive().Contains("medium shot")&&positive().Contains("foreground"),"legacy conflicting layer ignored");
   refEn[8]="medium shot";ok(positive().Contains("medium shot"),"real medium shot preserved");
   smart=false;ok(positive()==original6(),"original text bypass");
   smart=true;locked19["positive"]="  city, city, (red:1.2)  ";locked19["detail"]="x\r\ny";
   ok(positive()=="  city, city, (red:1.2)  "&&krea()=="x\r\ny","locked text byte identical");
   locked19.Clear();csv17="";
   var extracted=decode18(new D{{"scene",new[]{"ballroom","formal attire","evening gowns","white dress","chandeliers"}}});
   ok(extracted[0][1]=="ballroom, chandeliers","reference clothing cannot enter scene");
   ok(extracted[0][0]=="舞厅, 枝形吊灯"&&referenceLabel24("looking_at_another")=="看向另一人","quick scene and WD Chinese labels");
   const string pairText24="review11|visual|1\nverify|pose|两人面对面站立|standing face to face\nscene|大型舞厅|grand ballroom\n";
   var pairTerms24=match7(pairText24+"check8|pose|Y|standing face to face\ncheck8|scene|Y|grand ballroom");
   ok(pairTerms24.Any(a=>a.pick&&a.zh=="面对面站立"&&a.en=="standing face to face")&&pairTerms24.Any(a=>a.pick&&a.zh=="大型舞厅"),"exact phrase before isolated body fragments");
   ok(!match7(pairText24+"check8|pose|N|standing face to face").Any(a=>a.pick),"no automatic use of rejected or unchecked new phrases");
   ok(peopleFrom24("palette|主色|red\r\npeople23|2|ok\n")==2&&peopleFrom24("people23|0|ok")==0&&peopleFrom24("people23|eight|ok")==-1,"cached Qwen count restored for WD review");
   string[] c24=new string[15],e24=new string[15];
   var choose24=Enumerable.Repeat(true,15).ToArray();
   refEn[0]="previous scene";refZh[0]="原场景";refEn[1]="sitting";refEn[8]="full body";
   e24[1]="  holding hands ";c24[1]="牵手";e24[8]="close-up";choose24[8]=false;
   applyFields24(true,choose24,c24,e24);
   ok(refEn[0]=="previous scene"&&refZh[0]=="原场景"&&refEn[8]=="full body","merge preserves empty and unchecked groups");
   ok(refEn[1]=="holding hands"&&refZh[1]=="牵手","merge updates chosen fields as a pair");
   applyFields24(false,choose24,c24,e24);
   ok(refEn[0]==""&&refZh[0]==""&&refEn[8]==""&&refEn[1]=="holding hands","full apply still replaces groups");
   var stop24=new System.Threading.CancellationTokenSource();
   stop24.Cancel();bool cancelled=false;
   try{readVision18("fixture.png",false,false,null,false,stop24.Token,null,true);}
   catch(OperationCanceledException){cancelled=true;}finally{stop24.Dispose();}
   ok(cancelled,"cancelled vision cannot start Qwen");
   custom.Clear();pref4="SDXL";refEn[8]="full body";refEn[13]="foreground, medium shot";
   adult24=false;
   try{
    ok(!positive().Contains("medium shot")&&positive().Contains("full body"),"normal workspace legacy depth conflict");
    ok(!J().Serialize(graph4(1536,864,0,8,1,81)).Contains("HJPrivate24"),"normal KREA2 output");
   }finally{adult24=true;}
   ok(J().Serialize(graph4(1536,864,0,8,1,81)).Contains("HJPrivate24"),"private KREA2 output");
   ok(graph("sample.png",.25,1536,864,91).Split(new[]{"HJPrivate24"},StringSplitOptions.None).Length==3,"both private Canny outputs");
   var originalCulture=System.Threading.Thread.CurrentThread.CurrentCulture;
   try{
    System.Threading.Thread.CurrentThread.CurrentCulture=System.Globalization.CultureInfo.GetCultureInfo("de-DE");
    decimal value;
    ok(weight24("0.9")=="0.9"&&weight24("0,85")=="0.85"&&weight24("-0.5")=="-0.5","LoRA decimal separator independent of Windows locale");
    ok(!parseWeight24("0,9.8",out value)&&!parseWeight24("NaN",out value),"bad weight cannot be interpreted as a grouped number");
    var plan=J().Deserialize<string[]>(snapshot10());var values=J().Deserialize<string[]>(plan[4]);
    values[32]="0,75";values[33]="0.85";plan[4]=J().Serialize(values);load6(plan);
    ok(strength=="0.75"&&clipWeight=="0.85","legacy comma-decimal plan normalized");
    string beforePlan=snapshot10();plan[2]="unwanted change";values[33]="12..0";plan[4]=J().Serialize(values);
    bool badWeight=false;try{load6(plan);}catch(InvalidDataException){badWeight=true;}
    ok(badWeight&&beforePlan==snapshot10(),"invalid weight rejected before draft changes");
    values[33]="0.9";values[31]="18446744073709551616";plan[4]=J().Serialize(values);
    bool badSeed=false;try{load6(plan);}catch(InvalidDataException){badSeed=true;}
    ok(badSeed&&beforePlan==snapshot10(),"seed overflow rejected before draft changes");
    string priorRole=role;refEn[7]="white dress";
    store83("bad",new[]{"alias","invalid","0.9",""});
    try{load83(new Model{path="bad"},new[]{"new_role","",""},0);}catch(InvalidDataException){}
    ok(role==priorRole&&refEn[7]=="white dress","failed LoRA profile preserves reference clothing");
   }finally{System.Threading.Thread.CurrentThread.CurrentCulture=originalCulture;}
   tagsDialog17(this,"fixture24.png","standing",(i,s)=>{},true);
   ok(File.Exists("tags24.png"),"adult review dialog rendered");
  }catch(Exception ex){log24.Add("FAIL "+ex);}
  File.WriteAllLines("testRC24.log",log24);Environment.ExitCode=log24.Any(x=>x.StartsWith("FAIL"))?1:0;
 }
}

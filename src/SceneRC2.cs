using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Drawing;
using System.Security.Cryptography;
partial class Studio {
 static void clausesRC(string[] f,List<string> notes){
  var map=new Dictionary<string,string>{{"面向左侧","facing left"},{"面向右侧","facing right"},{"面向左","facing left"},{"面向右","facing right"},{"面向镜头","facing camera"},{"微笑","slight smile"},{"平视","eye level"},{"头部微向左倾","head tilted slightly left"},{"头部微向右倾","head tilted slightly right"}};
  for(int i=0;i<f.Length;i++){
   var list=new List<string>();
   foreach(string part in Regex.Split(f[i],@"[,，;；\r\n]+")){
    string t=part.Trim();if(t=="")continue;
    if((i==3||i==13)&&rx(id6(t),@"^no (?:foreground hand|shel(?:f|ves)|tray|tongs|display case)(?: or (?:trays?|shelves|tongs))?(?: visible| present)?[.]?$")){
     notes.Add("已略过无关物件的否定描述 · "+t);continue;
    }
    foreach(var p in map)t=t.Replace(p.Key,p.Value);
    if(rx(t,@"[\u4e00-\u9fff]"))notes.Add("英文栏仍有中文，请核对 · "+t);
    if(i==10&&id6(t)=="three-quarter")t="three-quarter view";
    if(i==3||i==13){
     t=Regex.Replace(t,@"(?i)^(foreground|midground|background)\s*[:：]\s*(.+)$","$2 in the $1");
     t=Regex.Replace(t,@"(?i)^((?:left|right|upper|lower|top|bottom|middle)(?: side)? (?:tray|table|display case|shelf|counter))\s*[:：]\s*(.+)$","$2 on the $1");
    }
    list.Add(t);
   }
   f[i]=string.Join(", ",list);
  }
  var pose=split(f[1]).ToList();
  var props=split(f[3]).ToList();
  // Bind a direction only if the named target itself has a single explicit location.
  for(int i=0;i<pose.Count;i++){
   string k=id6(pose[i]);
   if(!pointing83(k)||rx(k,@"\b(?:pointing|points) (?:toward[s]? |to |at )?(?:the )?(?:left|right)\b"))continue;
   string target=new[]{"display","shelf","book","cup","screen","table","window","cake","piano","sign"}.FirstOrDefault(x=>Regex.IsMatch(k,@"\b"+x+@"\b"));
   if(target==null)continue;
   var locations=props.Where(x=>rx(id6(x),@"\b"+target+@"\b")).Select(id6).ToArray();
   bool l=locations.Any(x=>rx(x,@"\bleft\b")),r=locations.Any(x=>rx(x,@"\bright\b"));
   if(l==r||rx(k,@"\b(pointing|points)\b.*\b(left|right|upwards?|downwards?)\b"))continue;
   pose[i]=Regex.Replace(pose[i],@"(?i)\b(pointing|points)\b","$1 "+(l?"left":"right"));
   notes.Add("已按目标位置补充指向 · "+pose[i]);
  }
  var all=pose.Concat(props).Concat(split(f[13])).Select(id6).ToList();
  foreach(string obj in new[]{"tray","cup","book","plate","basket","phone","umbrella","bag"}){
   string item=@"\b"+obj+@"\b";
   var owner=all.FirstOrDefault(x=>pov83(x)&&rx(x,item)&&rx(x,@"\b(holding|held|carrying|supporting|supported|gripping|holds)\b"));
   if(owner==null)continue;
   bool changed=false;
   foreach(var group in new[]{pose,props}){
    for(int n=group.Count-1;n>=0;n--){
     var k=id6(group[n]);if(!rx(k,item))continue;
     if(pov83(k)&&rx(k,@"\b(holding|held|carrying|supporting|supported|gripping|holds)\b")){
      var m=Regex.Match(k,@"\bfrom (?:the )?((?:bottom |upper |lower )?(?:left|right)(?: edge)?|bottom edge)\b");
      if(rx(k,@"^(?:the )?"+obj+@" (?:being )?(held|supported) by (?:another |a foreground )?hand(?: from .+)?$"))
       group[n]="foreground hand"+(m.Success?" from "+m.Groups[1].Value:"")+" supporting the "+obj;
     }else if(rx(k,@"^(?:(?:left|right) hand )?(?:holding|carrying|gripping) (?:the |a )?"+obj+@"$|^"+obj+@" (?:held|supported) by (?:a )?hand from (?:left|right)$")){
      group.RemoveAt(n);changed=true;
     }
    }
   }
   if(changed)notes.Add("已保留前景手和物品描述，移除重复持物动作 · "+obj);
  }
  f[1]=string.Join(", ",pose);f[3]=string.Join(", ",props);
 }


 static string[] correctRC(string[] raw,List<string> notes){
  var f=raw.Select(x=>x??"").ToArray();
  clausesRC(f,notes);
  string visible=f[11].ToLowerInvariant();
  bool upper=rx(visible,@"\b(upper body|shoulders?|face|chest|torso|head)\b")&&!rx(visible,@"\b(no|not|hidden|invisible|cropped out|outside|out of frame)\b");
  if(upper){
   foreach(int i in new[]{8,5}){
    var keep=new List<string>();
    foreach(string t in split(f[i])){
     var v=Regex.Replace(t,@"(?i)\b(?:only (?:the )?lower body(?: is)?(?: visible| shown)?|lower body only|only (?:the )?(?:legs|waist down)(?: visible)?|lower body (?:is )?only visible|waist down only|only below (?:the )?waist(?: visible)?)\b","").Trim(' ','-',';',':');
     if(v!=t){notes.Add("可见上身与下半身限定冲突，已移除限定 · "+t);if(rx(v,@"^(and|with|showing|of)$"))v="";}
     if(v!="")keep.Add(v);
    }
    f[i]=string.Join(", ",keep);
   }
   if(f[8]==""&&visible.Contains("upper body"))f[8]="upper body";
  }
  var layers=new List<string>();
  foreach(var t in split(f[13])){
   if(norm(t)=="medium shot"&&split(f[8]).Any(x=>shot9(x)&&id6(x)!="medium shot")){
    notes.Add("景别栏优先 · 暂停层次栏内冲突的 medium shot");continue;
   }
   if(layers.Count>0&&pov83(id6(layers.Last()))&&rx(id6(t),@"^(holding|gripping|supporting|carrying)\b")&&!grip83(id6(layers.Last()))){
    layers[layers.Count-1]+=" "+t;notes.Add("前景手与持物动作已合并，请核对持物者");
   }else layers.Add(t);
  }
  f[13]=string.Join(", ",layers);
  string all=string.Join(", ",f).ToLowerInvariant();
  if(pointing83(all)&&rx(all,@"hands? (?:not visible|hidden|out of frame)"))notes.Add("请确认哪只手可见，写清指尖朝向和目标");
  if(pointing83(all)&&!rx(f[1].ToLowerInvariant(),@"\b(left|right|upward|downward|above|below)\b"))notes.Add("指向缺少画面方向，请在姿势动作里补上方向与目标");
  if(rx(all,@"\b(bakery|bakeries|patisserie|pastries|croissants?)\b")&&rx(all,@"display|shel(?:f|ves)|counter")&&
    Regex.Matches(all,@"\b(?:croissant|tart|cake|muffin|baguette|bun|loaf|bread|roll|pretzel|danish|donut|doughnut|eclair|cookie|pie|macaron|sandwich)s?\b").Cast<Match>().Select(x=>x.Value.TrimEnd('s')).Distinct().Count()<2)
   notes.Add("陈列品种不明确 · 如原图有多种糕点，在物品位置分别写明上层、中层、下层和托盘内容。不要只写多个糕点");
  if(pov83(all)&&grip83(all)&&rx(all,@"tray with .*tongs")&&rx(all,@"holding .*tray and tongs"))notes.Add("请核实夹子是放在盘上还是手持，避免重复");
  return f;
 }
 static string digestRC(string path){
  if(!Regex.IsMatch(path??"",@"^[A-Za-z]:[\\/]")||new DriveInfo(path.Substring(0,1)).DriveType!=DriveType.Fixed||!File.Exists(path))throw new IOException("局部换角需要本机原图，请检查路径");
  using(var s=File.OpenRead(path))using(var sha=SHA256.Create())return Convert.ToBase64String(sha.ComputeHash(s));
 }
 string exportRC(){
  var data=snapshot10();
  if(mask84==""||ref84!=sourceImage)return data;
  var a=J().Deserialize<string[]>(data);var z=J().Deserialize<string[]>(a[4]);
  requireSource11(source84,maskKey19);checkMask19(mask84,false);
  a[4]=J().Serialize(packMask19(z).Concat(new[]{"maskRC2",mask84,source84,digestRC(source84)}).ToArray());return J().Serialize(a);
 }
 void importRC(string[] a){
  a=restoreMask19(a);
  string mask="",path="";
  if(a.Length>=5&&a[3]=="@05"){
   var z=J().Deserialize<string[]>(a[4]);
   if(z.Length>43&&(z[42]==turbo4||z[42]=="SDXL"))z=z.Take(42).Concat(z.Skip(43)).ToArray();
   if(z.Length>42&&z[42]!=null&&z[42].StartsWith(mark14))z=z.Take(42).Concat(z.Skip(43)).ToArray();
   if(z.Length>42&&z[42]!=null&&z[42].StartsWith(extraTag18,StringComparison.Ordinal))z=z.Take(42).Concat(z.Skip(43)).ToArray();
   if(z.Skip(42).Contains("maskRC2")&&z[42]!="maskRC2")throw new InvalidDataException("无法识别蒙版前的扩展设置，已停止载入。");
   if(z.Length>42&&z[42]=="maskRC2"){
    if(z.Length!=46||z[43].Length>8000000||digestRC(z[44])!=z[45])throw new IOException("原图已变化或蒙版不完整，已停止载入");
    using(var s=new MemoryStream(Convert.FromBase64String(z[43])))using(var m=new Bitmap(s)){
     if((long)m.Width*m.Height>5000000||m.RawFormat.Guid!=System.Drawing.Imaging.ImageFormat.Png.Guid)throw new IOException("蒙版无效");
    }
    checkMask19(z[43],false);mask=z[43];path=z[44];
   }
  }
  load6(a);mask84=mask;source84=path;maskKey19=sourceKey9(path);ref84=sourceImage;render();
 }
 void testRC(){
  var log=new List<string>();
  Action<bool,string> check=(ok,msg)=>log.Add((ok?"PASS ":"FAIL ")+msg);
  try{
   var raw=new string[15];raw[11]="upper body, shoulders";raw[8]="low angle shot, only lower body visible";
   raw[0]="bakery";raw[1]="pointing at pastries";raw[3]="display case with pastries, tray with croissant";raw[13]="Foreground hand enters from bottom edge, holding tray";
   var notes=new List<string>();var f=correctRC(raw,notes);
   check(f[8]=="low angle shot"&&raw[8].Contains("only"),"shot conflict, non destructive");
   check(f[13].Contains("edge holding tray"),"hand owner");
   check(notes.Any(x=>x.Contains("品种"))&&notes.Any(x=>x.Contains("方向")),"inventory and direction");
   raw[11]="legs";raw[3]+=", strawberry tarts";notes.Clear();f=correctRC(raw,notes);
   check(f[8]==raw[8]&&!notes.Any(x=>x.Contains("品种")),"valid crop and variety");
   raw=new string[15];raw[1]="right index finger pointing toward pastry display, left hand holding tray, tray being supported by another hand from right";raw[3]="left display case: strawberry cream rolls, almond cookies, butter croissants; right tray: croissant with metal tongs; tray held by hand from right";raw[10]="three-quarter, 面向左侧";
   refEn=raw;smart=true;role="test_role, blue eyes";protectedWords="test_role";
   string text=positive();check(text.Contains("metal tongs")&&text.Contains("butter croissants")&&krea().Contains("metal tongs"),"preserve prop clauses");
   check(text.Contains("pointing left")&&text.Contains("foreground hand from right")&&!text.Contains("left hand holding tray"),"target and owner");
   check(text.Contains("facing left")&&!text.Contains("面向"),"bilingual direction");
   raw[1]="pointing at book, holding cup, another hand holding cup";raw[3]="right table: open book; left shelf: flowers";
   check(positive().Contains("pointing right")&&positive().Contains("flowers")&&positive().Contains("another hand holding cup"),"book and cup");
   raw[3]="right table: open book; left shelf: book";check(!positive().Contains("pointing right"),"ambiguous side");
   raw[1]="playing piano";raw[3]="piano keys";raw[10]="";role="robin_test, purple hair";protectedWords="robin_test";check(positive().Contains("robin_test")&&!positive().Contains("test_role")&&positive().Contains("playing piano"),"role isolation");
   raw[1]="index finger touching lips";raw[3]="window, no shelves or trays visible.";raw[13]="No foreground hand visible, pillow";check(!interaction81()&&!positive().Contains("trays")&&positive().Contains("pillow"),"negative context");raw[3]="holding tray";check(interaction81(),"positive context");string p=Environment.GetEnvironmentVariable("HJ_TEST_PLAN");
   if(!string.IsNullOrEmpty(p)){
    importRC(J().Deserialize<string[]>(File.ReadAllText(p)));var saved=exportRC();
    string pos=positive();check(pos.Contains("strawberry")&&pos.Contains("jinhsi")&&!pos.Contains("lower body")&&krea().Contains("croissant"),"scene + target + refinement");
    string m=mask84;importRC(J().Deserialize<string[]>(snapshot10()));check(mask84=="","clear stale mask");
    importRC(J().Deserialize<string[]>(saved));check(mask84==m&&m!=""&&ref84==sourceImage,"mask roundtrip");
    File.WriteAllText("scene-preview.log",pos+"\r\n"+krea());
   }
  }catch(Exception ex){log.Add("FAIL "+ex);}
  File.WriteAllLines("testRC.log",log);
 }
}


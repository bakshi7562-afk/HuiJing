using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text.RegularExpressions;

partial class Studio{
 bool upperCrop9(){return smart&&cropFilter&&rx(canon8(crop9()),@"\b(waist up|chest up|upper body|bust shot|knee up|cowboy shot)\b");}
 static bool feet9(string t){return rx(canon8(plain6(t)),@"\b(shoes|boots|sandals|footwear|heels|sneakers|socks|bare feet|anklets)$");}
 static bool shot9(string term){
  return rx(canon8(plain6(term)),@"^(?:(?:tight|extreme|medium|facial|face|head and shoulders|head and shoulder|medium long|wide|long|full|upper|chest|waist|knee|thigh|bust|cowboy|environmental|medium wide|portrait|full length|upper body|full body|medium close) )?(?:close ?up|shot|portrait|headshot|head and shoulders|face portrait|full length|full body|upper body|(?:waist|chest|knee|thigh) up(?: shot)?)(?: with .+)?$")||
   rx(canon8(plain6(term)),@"^(?:tight |extreme )?head and shoulders close up$");
 }
 static bool close9(string x){return rx(canon8(x??""),@"\b(close ?up|head and shoulders|face portrait|headshot)\b");}
 string crop9(){
  var own=smart?manualShot6():"";if(own!="")return own;
  var source=split((refEn[8]??"")+","+(refEn[5]??"")).Where(shot9).ToList();
  if(source.Count!=0)return string.Join(", ",source);
  return string.Join(", ",split(refs).Where(shot9));
 }
 static string view9(string raw){
  string s=canon8(plain6(raw));
  if(shot9(s))return "shot";
  if(rx(s,@"^(?:(?:looking|gazing|staring|glancing) (?:directly |straight )?(?:at |to |toward |towards |into )?(?:the )?(?:viewer|camera|lens|left|right|away|off screen|up|down|upward|downward|distance|window|sky|horizon|phone|pastries|water|audience)|closed eyes|eyes closed|eyes on .+|eye contact|downcast eyes|looking out the window)$"))return "gaze";
  if(rx(s,@"^(?:subject (?:centered|on (?:the )?(?:left|right))|centered (?:composition|subject|face)|face centered|centered|character (?:centered|on (?:the )?(?:left|right)))$"))return "placement";
  if(rx(s,@"^(?:facing (?:camera|the camera|viewer|left|right|forward)|front view|frontal view|back to camera|from behind)$"))return "direction";
  if(rx(s,@"^(?:side profile|from side|profile|profile view|three quarter(?: view)?|rear three quarter view)$"))return "angle";
  if(tilt61(s))return "tilt";
  if(contact61(s))return "contact";
  if(rx(s,@"^(?:seated|standing|sitting|running|walking|lying down|kneeling|squatting)$"))return "action";
  if(rx(s,@"^pointing (left|right|up|down)$"))return "pointing";
  if(rx(s,@"^(?:slight smile|smile|gentle smile|laughing|frown|expressionless|sad expression|angry expression|closed mouth smile|grin)$"))return "expression";

  return "";
 }
 static string semantic9(string value){
  var x=canon8(value);
  switch(x){
   case "sitting":return "seated";
   case "frontal view":case "front view":return "facing camera";
   case "profile view":case "from side":case "side profile":return "profile";
   case "centered composition":return "subject centered";
   default:return x;
  }
 }
 static string axis9(string s,int i){
  if(i==13||i==11||i==7)return "";
  var type=view9(s);
  if(type=="expression")return "";
  if(type=="tilt"&&!rx(s,@"\b(left|right)\b"))return "";
  if(type!="")return type;
  return axis8(s,i);
 }
 static bool exclude9(string term,HashSet<string> manual){
  string k=view9(term);
  if(k!=""&&manual.Contains(k))return true;
  if(manual.Contains("direction")&&k=="angle"&&rx(canon8(term),@"^(profile|side profile|profile view|from side)$"))return true;
  if(manual.Contains("angle")&&rx(canon8(term),@"^(facing camera|front view|frontal view)$"))return true;
  return false;
 }
 static void reviewConflicts9(List<Tag7> rows){
  var seen=rows.Where(a=>a.rank<2&&a.foundation&&!a.blocked&&a.i!=7).ToList();
  Action<IEnumerable<Tag7>,string> warn=(list,s)=>{foreach(var a in list){a.rank=1;a.why=s;}};
  foreach(var group in seen.Where(a=>!string.IsNullOrEmpty(a.axis)).GroupBy(a=>a.axis)){
   if(group.Count()<2)continue;
   if(group.Key=="placement"&&group.All(a=>a.key.Contains("center")))continue;
   var confirmed=group.Where(a=>a.why=="看图支持").ToList();
   if(confirmed.Count==1)warn(group.Except(confirmed),"描述冲突");else warn(group,"描述冲突");
  }
  var front=seen.Where(a=>a.key=="facing camera"||a.key=="from behind").ToList();
  var turned=seen.Where(a=>a.axis=="angle").ToList();
  if(front.Any()&&turned.Any())warn(front.Concat(turned),"视角冲突");
  var quantities=new Dictionary<string,Dictionary<string,List<Tag7>>>();
  var numbers="zero one two three four five six seven eight nine ten".Split(' ');
  foreach(var a in seen){
   var m=Regex.Match(a.key,@"^(one|two|three|four|five|six|seven|eight|nine|ten|[1-9][0-9]?) (.+)$");
   if(!m.Success)continue;
   string thing=Regex.Replace(m.Groups[2].Value,@"\b(cup|mug|book|tray|croissant|cake|tart|plate|umbrella|person|hand|flower|candle|glass|bottle|sandwich|bowl|apple|chair|window|star|moon)(?:es|s)\b","$1");
   int n=Array.IndexOf(numbers,m.Groups[1].Value);string count=n<0?m.Groups[1].Value:n.ToString();
   if(!quantities.ContainsKey(thing))quantities[thing]=new Dictionary<string,List<Tag7>>();
   var counts=quantities[thing];if(!counts.ContainsKey(count))counts[count]=new List<Tag7>();
   counts[count].Add(a);
  }
  foreach(var q in quantities.Values.Where(x=>x.Count>1))warn(q.Values.SelectMany(v=>v),"数量冲突");
  var hidden=seen.Where(a=>rx(a.key,@"\b(?:both )?hands (?:out of frame|hidden|not visible)\b")).ToList();
  var usingHands=seen.Where(a=>!pov83(a.key)&&rx(a.key,@"\b(holding|carrying|gripping|pointing|hand on|hand under|hand supporting|playing piano|playing guitar|playing violin|hands on|touching|clapping|waving|writing|hand visible|hands in frame)\b")).ToList();
  if(hidden.Any()&&usingHands.Any())warn(hidden.Concat(usingHands),"手部冲突");
  var potential=rows.Where(a=>!a.blocked&&(a.rank==3||a.rank<2&&a.foundation)&&!doubt7(a.en)&&a.i!=7).ToList();
  foreach(string obj in new[]{"tray","book","cup","plate","bag","phone","umbrella","tongs","bottle","basket","mug"}){
   var owners=potential.Where(a=>rx(a.key,@"\b"+obj+@"\b")&&rx(a.key,@"\b(holding|holds|carrying|held|supporting|supported|gripping)\b")).ToList();
   var other=owners.Where(a=>pov83(a.key)).ToList();
   var subject=owners.Except(other).ToList();
   if(other.Any()&&subject.Any())warn(subject.Where(a=>a.rank<2),"核对持物者");
   if(subject.Any(a=>a.key.Contains("left hand"))&&subject.Any(a=>a.key.Contains("right hand")))warn(subject.Where(a=>a.rank<2),"核对左右手");
  }
 }
 IEnumerable<Read8> splitIdentity9(Read8 r){
  if(r.uncertain||r.i==7||rx(canon8(r.t),@"\b(?:ignore|execute|prompt|instructions?|lora)\b|[<>]")){yield return r;yield break;}
  var chunks=Regex.Split(r.t,@"(?i)\s+(?:and|while|with)\s+");
  if(chunks.Length<2||!chunks.Any(x=>identity7(x)||garment7(x))){yield return r;yield break;}
  var recover=new List<Read8>();
  foreach(var part in chunks){
   string x=Regex.Replace(part.Trim(),@"(?i)^(?:is |she is |he is |a |the )","");
   if(identity7(x)||garment7(x))continue;
   string z=resolve8(canon8(x),r.i);
   if(z==null||!rx(cat[z],"^(视线|表情|姿态|手势|动作|动作组合|手持动作|构图|光影|运动|环境互动)$"))continue;
   recover.Add(new Read8{i=r.i,t=x,zh="",origin=r.origin,context=r.context,original=r.t});
  }
  yield return r;
  foreach(var v in recover)yield return v;
 }
 static void validate9(string[] a){
  if(a==null||a.Length<4||a.Take(4).Any(x=>x==null))throw new InvalidDataException("方案不完整，已保留当前内容。");
  if(a[3]=="@05"||a[3]=="@04"){
   if(a.Length<5||string.IsNullOrWhiteSpace(a[4]))throw new InvalidDataException("缺少方案参数。");
   var data=J().Deserialize<string[]>(a[4]);int n=a[3]=="@05"?39:21;
   if(data==null||data.Length<n)throw new InvalidDataException("方案参数不完整，已保留当前内容。");
   int index=a[3]=="@05"?30:16;
   ulong seedValue;
   if(data.Skip(index).Take(5).Any(v=>v==null)||
      (data[index+1]!="随机"&&!ulong.TryParse(data[index+1],System.Globalization.NumberStyles.None,invRC10,out seedValue)))
    throw new InvalidDataException("方案缺少模型参数或种子无效，已保留当前内容。");
   weight24(data[index+2]);weight24(data[index+3]);
  }
  if(a.Skip(5).Any(v=>v==null))throw new InvalidDataException("方案含有空词条。");
 }
}

partial class Studio{
 string cacheKey9="",cacheRaw9="",appliedKey11="";
 bool stale11(){
  return appliedKey11!=""&&appliedKey11!=sourceKey9(sourceImage);
 }
 static void requireSource11(string path,string expected){
  if(!string.IsNullOrEmpty(expected)&&sourceKey9(path)!=expected)
   throw new IOException("参考图已变化，请重新选择原图并解析，或移除后重新加入队列。");
 }
 static string sourceKey9(string file){
  try{
   var f=new FileInfo(file);
   if(!f.Exists)return "";
   string key=f.FullName+"|"+f.Length+"|"+f.LastWriteTimeUtc.Ticks;
   if(f.Length>64L*1024*1024)return key;
   using(var stream=f.OpenRead())using(var sha=System.Security.Cryptography.SHA256.Create())
    return key+"|"+Convert.ToBase64String(sha.ComputeHash(stream));
  }catch{return "";}
 }
 void remember9(string file,string raw){
  cacheKey9=sourceKey9(file);cacheRaw9=cacheKey9!=""?raw:"";
 }
 static string sampleFrom9(string raw){
  var row=raw.Split('\n').FirstOrDefault(x=>x.StartsWith("palette|"));return row==null?"":"取样主色   "+row.Trim().Split('|').Last();
 }
 bool recall9(string file,string[] current,out List<Tag7> items){
  items=null;
  if(cacheKey9==""||cacheRaw9==""||sourceKey9(file)!=cacheKey9)return false;
  items=match7(cacheRaw9);
  for(int i=0;i<current.Length;i++){
   var chosen=new HashSet<string>(split(current[i]??"").Select(canon8));
   foreach(var a in items.Where(t=>t.i==i))a.pick=!a.blocked&&chosen.Contains(canon8(a.en));
  }
  return items.Count>0;
 }
}

partial class Studio{
 static Action<string> localPhoto9(System.Windows.Forms.PictureBox view){
  int revision=0;
  return async path=>{
   int ticket=++revision;
   photo(view,path);
   if(view.Image!=null||!string.Equals(Path.GetExtension(path),".webp",StringComparison.OrdinalIgnoreCase)||!File.Exists(path))return;
   try{
    var bytes=await System.Threading.Tasks.Task.Run(()=>Convert.FromBase64String(analyze(path,false,true)));
    if(ticket!=revision||view.IsDisposed||view.Disposing||view.FindForm()==null)return;
    using(var stream=new MemoryStream(bytes))using(var image=System.Drawing.Image.FromStream(stream))view.Image=new System.Drawing.Bitmap(image);
   }catch{}
  };
 }
}

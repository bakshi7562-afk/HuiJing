using System;
using System.Linq;
using System.Drawing;
using System.IO;
using System.Collections.Generic;
using System.Windows.Forms;
using D=System.Collections.Generic.Dictionary<string,object>;

partial class Studio{
 bool lock26;
 int redraw26=76,eyes26,light26;
 bool fixed26(){return lock26&&mask84!=""&&ref84==sourceImage&&source84!="";}
 bool hints26(){return fixed26()&&smart&&!adult24&&locked19.Count==0;}
 static bool eyeWord26(string token){
  return rx(id6(token).Replace('_',' '),@"\b(?:wide[- ]eyed|wide[- ]open eyes|eyes wide open|eyes? (?:shut|closed|open)|(?:open|closed|half[- ]closed|half[- ]open|wide|narrowed|half[- ]lidded|shut|sleepy) eyes?|squinting|winking|wink|blinking|asleep|sleeping)\b");
 }
 static bool lightWord26(string token){
  return rx(id6(token),@"\b(?:daylight|sunny|sunlight|backlight(?:ing)?|pastel colors?|bright(?:ly)? (?:room|interior|lit|light)|morning light|natural light|soft shadows|window light|daytime)\b");
 }
 string revise26(string s,bool refine){
  if(!hints26())return s;
  var manual=new HashSet<string>(protected34().Select(id6));
  var parts=new List<string>();
  var face=intent34();
  bool candle=light26==1&&!manual.Any(lightWord26);
  foreach(string term in split(s)){
   if(!manual.Contains(id6(term))){
    if(face.replaces(term))continue;
    if(candle&&(lightWord26(term)||rx(id6(term),@"^(?:soft side light|front lighting|frontal light|frontal lighting|soft side lighting)$")))continue;
    if(rx(id6(term),@"^(?:left hand|right hand|hand|midground|foreground|background|subject centered|centered face)$"))continue;
    if(rx(id6(term),@"^(?:wide shot|long shot|full body)$")&&split(s).Any(v=>rx(id6(v),@"\bhands? on table\b")))continue;
   }
   parts.Add(term);
  }
  int start=parts.FindIndex(t=>manual.Contains(id6(t)));start=start<0?0:start;
  parts.InsertRange(start,face.prompt(refine));
  if(candle){
   parts.Insert(start,refine?"dim ambient light":"(dim room:1.15)");
   parts.Insert(start,refine?"warm candlelight illuminating the face from below":"(warm candlelight from below:1.25)");
   parts.Insert(start+2,"deep cast shadows");
  }
  if(priority28())return string.Join(", ",refine28(parts,refine));
  return string.Join(", ",parts.Distinct(StringComparer.OrdinalIgnoreCase));
 }
 string negative26(string raw){
  if(!hints26())return raw;
  var terms=split(raw).ToList();
  var face=intent34();
  var customNeg=new HashSet<string>(selected.Where(x=>cat[x]=="负面").Select(x=>id6(en[x])));
  terms.RemoveAll(t=>!customNeg.Contains(id6(t))&&face.replaces(t));
  terms.AddRange(face.negatives());
  if(light26==1&&!split(manual6()).Concat(split(active)).Any(lightWord26))terms.AddRange(new[]{"daylight","bright room"});
  if(priority28())neg28(terms);
  return string.Join(", ",terms.Distinct(StringComparer.OrdinalIgnoreCase));
 }
 static void validate26(D v){
  valid28(v);valid29(v);valid34(v);
  int n;
  foreach(string k in new[]{"redraw26","eyes26","light26"})
   if(!v.ContainsKey(k)||!(v[k] is int)||!int.TryParse(get(v,k),out n)||n<(k=="redraw26"?45:0)||n>(k=="redraw26"?92:k=="eyes26"?4:1))
    throw new InvalidDataException("原图换角参数不完整或超出范围。");
 }
 void stamp26(D task){
  if(!fixed26())return;
  if(priority28())save28(task);
  save29(task);save34(task,true);
  if(task.ContainsKey("feature54")&&feature54==3){
   if(points34==null)throw new InvalidDataException("立绘引导需要原图的五官定位。");
   var bound=profile55(true);task["identity55"]=bound;
   if(focus56&&accent56){
    var acc=localAccent56(bound,true);
    if(acc==null)throw new InvalidDataException("配饰档案与当前立绘不匹配，请重新打开身份选项。");
    task["accent56"]=acc;
   }
  }
  if(task.ContainsKey("feature54")&&feature54==2){
   var target=featureSet54(true);
   if(target.crest!="")task["crest54"]=target.crest;
  }
  task["lock26"]=true;task["redraw26"]=redraw26/100m;task["eyes26"]=eyes26;task["light26"]=light26;
 }
 void save26(D v){
  if(!fixed26())return;
  save28(v);save29(v);save34(v,false);
  v["redraw26"]=redraw26;v["eyes26"]=eyes26;v["light26"]=light26;
 }
 void read26(D v){
  read28(v);read29(v);read34(v);
  lock26=v!=null&&v.ContainsKey("redraw26");redraw26=76;eyes26=light26=0;
  if(lock26){validate26(v);redraw26=(int)v["redraw26"];eyes26=(int)v["eyes26"];light26=(int)v["light26"];}
 }
 static void guard26(bool enabled,bool turbo,int control){
  if(!enabled)return;
  if(turbo||control<1||control>3)throw new InvalidDataException("原图换角需要 SDXL 底模和轻、中或强轮廓。KREA2 可在选好底图后做细化。");
 }
 static void loadSelection26(Surface84 surface,string file){
  if(surface.mask==null)throw new InvalidDataException("请先选择原图。");
  if(new FileInfo(file).Length>12000000)throw new IOException("蒙版文件过大。");
  using(var src=new Bitmap(file)){
   if(src.RawFormat.Guid!=System.Drawing.Imaging.ImageFormat.Png.Guid||(long)src.Width*src.Height>5000000||
    Math.Abs((double)src.Width*surface.mask.Height/src.Height/surface.mask.Width-1)>.005)
     throw new InvalidDataException("请导入和原图比例一致的黑白 PNG 蒙版。");
   bool white=false,black=false;
   for(int y=0;y<src.Height;y++)for(int x=0;x<src.Width;x++){
    Color c=src.GetPixel(x,y);
    if(c.A!=255||c.R!=c.G||c.R!=c.B)throw new InvalidDataException("蒙版须为不透明灰度 PNG，白色重绘，黑色保留。");
    if(c.R>=128)white=true;else black=true;
   }
   if(!white||!black)throw new InvalidDataException("蒙版需同时包含重绘区和保留区。");
   surface.set(src,true);
  }
 }

 D anchors26;
 string anchorKey26="";
 static D extract26(string raw){
  if(string.IsNullOrEmpty(raw)||raw.StartsWith("partial18|"))return null;
  const string mark="anchors26|1|";
  var lines=raw.Split('\n').Where(s=>s.StartsWith(mark)).ToArray();
  if(lines.Length!=1||lines[0].Length>512||peopleFrom24(raw)!=1)return null;
  try{return J().Deserialize<D>(lines[0].Substring(mark.Length));}catch{return null;}
 }
 static int[] item26(D d){
  if(d==null||!d.ContainsKey("foreground"))return null;
  var list=d["foreground"] as System.Collections.IList;
  if(list==null||list.Count!=4)return null;
  var a=list.OfType<int>().ToArray();
  if(a.Length!=4||a.Any(v=>v<0||v>1000)||a[2]-a[0]<40||a[3]-a[1]<45||a[1]<210||a[3]<480||(a[2]-a[0])*(a[3]-a[1])>310000||a[2]-a[0]>800)return null;
  return a;
 }
 static void review26(List<Tag7> items,string raw){
  var hint=extract26(raw);if(hint==null)return;
  review34(items,hint);
  bool light=get(hint,"candle")=="True";
  if(light){
   foreach(var t in items.Where(a=>a.i==4&&lightWord26(a.en)&&a.rank==0)){
    t.rank=1;t.why="烛光方向待核对";
   }
  }
 }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Windows.Forms;
using System.Drawing;
using System.Text.RegularExpressions;
partial class Studio { string locked83="";
 static bool pov83(string s){return rx(s,@"\b(pov hand|viewer['’]?s? hand|foreground hand|another (person['’]s )?hand|hand entering|hand from (the )?(bottom|lower))\b");}
 static bool back83(string s){return rx(s,@"\b(backlit|backlighting|backlight|back lighting|light from behind)\b");}
 static bool crop83(string s){return rx(s,@"\b(cropped above (the )?chest|chest[- ]up|headshot|close[- ]up)\b");}
 static bool lower83(string s){return rx(s,@"\b(skirt|knees?|legs?|shoes|full body|waist[- ]up|hips?)\b");}
 static bool grip83(string s){return rx(s,@"\b(holding|holds|carrying|gripping|supporting)\b.*\btray\b|tray (held|supported) by");}
 static bool pointing83(string s){return rx(s,@"\b(pointing|points)\b");}
 static string[] warnings83(string raw){
  string a=raw.ToLowerInvariant();var r=new List<string>();
  if(crop83(a)&&lower83(a))r.Add("景别冲突 · 胸部以上裁切与下半身描述并存，请核对取景。");
  if(back83(a)&&rx(a,"front(al)? lighting"))r.Add("光源 · 同时出现逆光和正面光，请核对主光与补光。");
  if(pointing83(a)&&grip83(a)&&!pov83(a))r.Add("动作 · 检查托盘由人物还是画面外的人拿着，注意同一只手不能同时完成两种动作。");
  if(rx(a,"from side|side profile")&&rx(a,"facing (left|right) foreground|both eyes visible|three.quarter"))r.Add("朝向 · 侧脸与斜向镜头并存，请核对是否为四分之三侧脸。");
  if(rx(a,"(hands? (hidden|not visible|out of frame))")&&pointing83(a))r.Add("动作 · 手不可见与指向动作并存。");
  if(rx(a,"centered")&&rx(a,"subject (on|at) (the )?(left|right)|off.center"))r.Add("位置 · 同时检测到居中与偏侧构图。");
  return r.ToArray();
 }
 string filter83(string k,string a){
  if(crop83(k)&&!tight&&rx(a,"medium shot|waist.up")&&lower83(a)&&k.StartsWith("cropped above"))return "中景优先";
  if((tight||crop83(manual6().ToLowerInvariant()))&&cropFilter&&lower83(k)&&!k.Contains("hand"))return "画外部位";
  if(k=="face asymmetrically centered"||k=="asymmetrically centered")return "位置含糊";
  if(rx(k,@"^(front|frontal) lighting$")&&back83(a)&&!a.Contains("fill light"))return "逆光优先";
  if(grip83(k)&&!pov83(k)&&!rx(k,@"\b(with|containing|on|beside|near|under|above|and)\b")){
   if(pov83(a)&&split(a).Any(x=>pov83(x)&&x.Contains("tray")))return "前景手已托盘";
   if(pointing83(a)&&rx(k,"^tray supported by (right|left) hand from side$")&&a.Contains("hand holding tray"))return "托盘归属不明";
  }
  if(rx(k,"^facing (left|right) foreground$")&&rx(a,"from side|side profile"))return "侧面方向含糊";
  if(rx(k,@"^(~|approx(imately)? )\d+ (signs|pastries)\b"))return "估计数量";
  return "";
 }
 string[] profile83(string key){
  string f=Path.Combine(dir,"profiles83.json");
  if(File.Exists(f)){
   var all=J().Deserialize<Dictionary<string,string[]>>(File.ReadAllText(f));
   string[] p;if(all.TryGetValue(key,out p)&&p.Length>=4){
    string path=Path.Combine(dir,"standards10.json");
    string[] extra;if(File.Exists(path)&&J().Deserialize<Dictionary<string,string[]>>(File.ReadAllText(path)).TryGetValue(key,out extra))return p.Take(4).Concat(extra.Take(3)).ToArray();
    return p;
   }
  }
  return new[]{"","0.9","0.9",""};
 }
 void store83(string key,string[] values){
  Directory.CreateDirectory(dir);
  string f=Path.Combine(dir,"profiles83.json"),tmp=f+"."+Guid.NewGuid().ToString("N");
  var all=File.Exists(f)?J().Deserialize<Dictionary<string,string[]>>(File.ReadAllText(f)):new Dictionary<string,string[]>();
  string path=Path.Combine(dir,"standards10.json");
  var extra=File.Exists(path)?J().Deserialize<Dictionary<string,string[]>>(File.ReadAllText(path)):new Dictionary<string,string[]>();
  extra[key]=values.Skip(4).Take(3).ToArray();all[key]=values.Take(4).ToArray();
  try{File.WriteAllText(tmp,J().Serialize(all));if(File.Exists(f))File.Replace(tmp,f,f+".bak");else File.Move(tmp,f);}
  finally{if(File.Exists(tmp))File.Delete(tmp);}
  write10(path,extra);
 }
 void editor83(Form parent,Model model,TextBox tr,TextBox look){
  if(model==null){MessageBox.Show(parent,"请先选择角色");return;}
  try{
   var a=profile83(model.path);
   using(var w=new Form{Text="角色档案  ·  "+model,Font=Font,BackColor=bg,StartPosition=FormStartPosition.CenterParent,Size=new Size(px(720),px(540)),MinimumSize=new Size(px(570),px(465))}){
    var g=grid(w,new float[]{28,72},new float[]{-49,-49,-49,40,60,-48,-54});
    label(g,"角色 / 版本");var alias=box(g);alias.Text=a[0]==""?model.ToString():a[0];
    label(g,"Model 权重");var mw=box(g);mw.Text=a[1];
    label(g,"CLIP 权重");var cw=box(g);cw.Text=a[2];
    label(g,"触发词 · 只读");var identity=box(g,true);identity.ReadOnly=true;identity.Text=tr.Text;
    label(g,"锁定外貌\n逗号分隔");var fixed83=box(g,true);fixed83.Text=a[3];
    string[] pics10=a.Skip(4).ToArray();
    var clearPics=btn(g,"清空标准图",()=>{});
    var choosePics=btn(g,"标准图  "+pics10.Length+" / 3  ·  选择同一角色不同角度",()=>{});
    clearPics.Click+=(o,e)=>{pics10=new string[0];choosePics.Text="选择 1 至 3 张标准图";};
    choosePics.Click+=(o,e)=>{using(var dlg=new OpenFileDialog{Multiselect=true,Filter="角色标准图|*.png;*.jpg;*.jpeg;*.webp"}){
     if(dlg.ShowDialog(w)!=DialogResult.OK)return;
     if(dlg.FileNames.Length>3){MessageBox.Show(w,"最多 3 张");return;}
     pics10=dlg.FileNames;choosePics.Text="已选 "+pics10.Length+" 张 · "+Path.GetFileName(pics10[0]);}};
    btn(g,"从外貌填入",()=>fixed83.Text=string.Join(", ",split(fixed83.Text+","+look.Text)));
    btn(g,"保存档案  ·  载入角色时生效",()=>{
     decimal x,y;if(!parseWeight24(mw.Text,out x)||!parseWeight24(cw.Text,out y)||x<0||x>2||y<0||y>2){MessageBox.Show(w,"权重范围 0 至 2");return;}
     try{store83(model.path,new[]{alias.Text.Trim(),x.ToString(invRC10),y.ToString(invRC10),string.Join(", ",split(fixed83.Text))}.Concat(pics10).ToArray());w.Close();}
     catch(Exception ex){MessageBox.Show(w,ex.Message);}
    },true);w.ShowDialog(parent);
   }
  }catch(Exception ex){MessageBox.Show(parent,"档案读取失败  "+ex.Message);}
 }
 void load83(Model m,string[] a,int mode){
  var p=profile83(m.path);
  if(a==null||a.Length<3||a.Take(3).Any(s=>s==null)||p.Take(4).Any(s=>s==null))throw new InvalidDataException("角色档案不完整，请核对后重新保存。");
  p[1]=weight24(p[1]);p[2]=weight24(p[2]);
  for(int i=0;i<15;i++){
   var old=split(refEn[i]??"");var kept=old.Where(t=>!identity7(t)&&!(i==7&&mode==0)).ToArray();
   if(old.Length!=kept.Length){refEn[i]=string.Join(", ",kept);refZh[i]=string.Join("，",kept.Select(cn));}
  }
  if(modelFile!=m.path||protectedWords!=a[0]){hairOwner28="";hair28=0;}
  name=p[0]==""?m.ToString():p[0];modelFile=m.path;restore10="";pref4="自动";cachedPath4="";strength=p[1];clipWeight=p[2];protectedWords=a[0];
  var locked=mode==2?new string[0]:split(p[3]);
  locked83=string.Join(", ",locked);var reserved=new HashSet<string>(locked.Select(slot).Where(s=>s!=""));
  var free=split(role81(a,mode)).Where(t=>!reserved.Contains(slot(t)));
  role=string.Join(", ",split(a[0]).Concat(locked).Concat(free).GroupBy(key81).Select(x=>x.First()));
  if(locked.Length!=0)protectedWords=string.Join(", ",split(a[0]+","+p[3]));
 }
}


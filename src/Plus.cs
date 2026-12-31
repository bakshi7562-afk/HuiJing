using System;
using System.Linq;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Drawing;
using System.Windows.Forms;
using System.Threading.Tasks;
using D=System.Collections.Generic.Dictionary<string,object>;
partial class Studio{
 static string label51(string file){
  var d=new DirectoryInfo(Path.GetDirectoryName(file));
  return (d.Parent!=null&&d.Name.StartsWith("role")&&File.Exists(Path.Combine(d.Parent.FullName,"series51.json"))?d.Parent.Name+" / ":"")+d.Name+" / "+Path.GetFileName(file);
 }
 static string[] files48(string root,string search){
 if(!Directory.Exists(root))return new string[0];
 return Directory.GetDirectories(root).Where(s=>!new DirectoryInfo(s).Attributes.HasFlag(FileAttributes.ReparsePoint))
 .OrderByDescending(x=>x).Take(240).SelectMany(x=>Directory.GetFiles(x,"*.png").Concat(File.Exists(Path.Combine(x,"series51.json"))?Directory.GetDirectories(x,"role??").Where(y=>!new DirectoryInfo(y).Attributes.HasFlag(FileAttributes.ReparsePoint)).SelectMany(y=>Directory.GetFiles(y,"draft_*.png")):new string[0]))
 .Where(x=>rx(Path.GetFileName(x),@"(?i)^(draft_\d+|wai2|wai3|final|up|repair|detail|result|fix_\d+|repaired_\d+)\.png$")&&(label51(x)).IndexOf(search,StringComparison.OrdinalIgnoreCase)>=0)
 .OrderByDescending(x=>File.GetLastWriteTimeUtc(x)).Take(400).ToArray();
 }
 void history48(Form parent,Action<string> show){
 using(var w=new Form{Text="历史作品   /   最近 240 个任务目录",BackColor=bg,Font=Font,Width=px(1050),Height=px(680),StartPosition=FormStartPosition.CenterParent}){
 var body=grid(w,new float[]{37,63},new float[]{100});
 var left=grid(body,new float[]{100},new float[]{-40,-44,100,-49});
 label(left,"按日期、任务编号或阶段名筛选");var query=box(left);
 var list=put(left,new ListBox{HorizontalScrollbar=true,IntegralHeight=false,BackColor=bg,ForeColor=Color.Gainsboro});
 var pv=put(body,new PictureBox{BackColor=Color.Black,SizeMode=PictureBoxSizeMode.Zoom});
 var rows=files48(root7,"");var current=rows;
 Action refresh=()=>{current=rows.Where(x=>(label51(x)).IndexOf(query.Text.Trim(),StringComparison.OrdinalIgnoreCase)>=0).ToArray();
 list.Items.Clear();foreach(string f in current)list.Items.Add(label51(f));
 if(current.Length>0)list.SelectedIndex=0;else photo(pv,"");};
 query.TextChanged+=(o,e)=>refresh();
 list.SelectedIndexChanged+=(o,e)=>{if(list.SelectedIndex>=0)photo(pv,current[list.SelectedIndex]);};
 Action apply=()=>{if(list.SelectedIndex>=0){show(current[list.SelectedIndex]);w.Close();}};
 btn(left,"回到画廊继续",apply,true);list.DoubleClick+=(o,e)=>apply();
 try{refresh();w.ShowDialog(parent);}finally{photo(pv,"");}
 }
 }
 Action backup47(){
 string[] old={name,role,modelFile,protectedWords,locked83,strength,clipWeight,pref4,hairOwner28,restore10,owner39,must39,ban39};
 string[] en47=refEn.ToArray(),zh47=refZh.ToArray();int hair=hair28;
 return ()=>{name=old[0];role=old[1];modelFile=old[2];protectedWords=old[3];locked83=old[4];strength=old[5];clipWeight=old[6];pref4=old[7];hairOwner28=old[8];restore10=old[9];owner39=old[10];must39=old[11];ban39=old[12];hair28=hair;cachedPath4=groupKey28="";refEn=en47.ToArray();refZh=zh47.ToArray();};
 }
 void setRole47(string file,string[] words){
 if(!File.Exists(file))throw new IOException("角色文件已移动，请重新扫描。");
 owner39="";load83(new Model{path=file},words,0);
 var setting=profile39(file);
 if(File.Exists(setting)&&priority28()){
 var a=J().Deserialize<string[]>(File.ReadAllText(setting));
 if(a==null||a.Length!=5)throw new InvalidDataException("角色校准信息不完整");
 hair28=int.Parse(a[4]);if(hair28<0||hair28>=hairNames28.Length)throw new InvalidDataException("发色记录无效");
 owner39=hairOwner28=file;must39=a[0];ban39=a[1];strength=weight24(a[2]);clipWeight=weight24(a[3]);
 }
 }
 Dictionary<string,string[]> select47(Form parent,bool fast=false){
 var f=Path.Combine(dir,"roles.json");
 if(!fast&&!File.Exists(f))throw new IOException("先在 LoRA 库保存角色触发词和外貌。");
 var rows=File.Exists(f)?J().Deserialize<Dictionary<string,string[]>>(File.ReadAllText(f)):new Dictionary<string,string[]>();
 string folder51=Path.GetFullPath(Path.Combine(home,@"models\loras"))+Path.DirectorySeparatorChar;
 var keys=rows.Keys.Where(k=>k.StartsWith(Path.Combine(home,@"models\loras") + "\\",StringComparison.OrdinalIgnoreCase)&&File.Exists(k)&&rows[k]!=null&&rows[k].Length>=3).OrderBy(Path.GetFileName).ToList();
 using(var w=new Form{Text="同场景批量换角",Width=px(735),Height=px(590),Font=Font,BackColor=bg,StartPosition=FormStartPosition.CenterParent}){
 var g=grid(w,new float[]{100},fast?new float[]{-66,100,-46,-48}:new float[]{-66,100,-48});
 label(g,fast?"同图快测 · 每个角色生成一张图，不运行已有队列。仅使用本地 SDXL。\n使用当前红区、首轮种子和采样参数，不执行评分和后期。":"使用已保存的本地角色、独立权重和同一颗种子。每个角色单独检查后进入队列。\n请先清除手填的旧角色特征，保持相同底模。已保存的角色校准会随角色载入。");
 var list=put(g,new CheckedListBox{CheckOnClick=true,HorizontalScrollbar=true,IntegralHeight=false,BackColor=bg,ForeColor=Color.WhiteSmoke});
 foreach(var k in keys)list.Items.Add(Path.GetFileName(k)+"    "+rows[k][0]+"     "+Path.GetDirectoryName(k));
 if(fast){
  var local=grid(g,new float[]{28,22,50},new float[]{100});
  var add51=btn(local,"添加本地 LoRA",()=>{});
  label(local,"本次触发词");
  var edit51=box(local);edit51.Enabled=false;
  list.SelectedIndexChanged+=(o,e)=>{
   int k=list.SelectedIndex;edit51.Enabled=k>=0;edit51.Text=k>=0?rows[keys[k]][0]:"";
  };
  edit51.TextChanged+=(o,e)=>{if(list.SelectedIndex>=0)rows[keys[list.SelectedIndex]][0]=edit51.Text.Trim();};
  tip.SetToolTip(edit51,"选中角色后可以在这里核对或更正触发词，仅用于本批次。已有的外观和校准仍按原档案读取。");
  add51.Click+=(o,e)=>{
   using(var pick=new OpenFileDialog{InitialDirectory=folder51,Multiselect=true,Filter="本地 SDXL LoRA|*.safetensors"}){
    if(pick.ShowDialog(w)!=DialogResult.OK)return;
    foreach(var path in pick.FileNames){
     var file=Path.GetFullPath(path);
     if(!file.StartsWith(folder51,StringComparison.OrdinalIgnoreCase)||!File.Exists(file)){MessageBox.Show(w,"只接受当前 models\\loras 目录中的模型。");continue;}
     int k=keys.FindIndex(p=>String.Equals(p,file,StringComparison.OrdinalIgnoreCase));
     if(k<0){
      var model=new Model{path=file};model.read();
      if(family4(model.info)=="KREA2"||family4(file)=="KREA2"){MessageBox.Show(w,Path.GetFileName(file)+" 不是 SDXL 角色，已跳过。");continue;}
      string words=draft81(model,"");
      rows[file]=new[]{words,"",""};keys.Add(file);
      k=list.Items.Add(Path.GetFileName(file)+"    临时 · "+model.basis19+"    "+Path.GetDirectoryName(file));
     }
     list.SetItemChecked(k,true);list.SelectedIndex=k;
    }
   }
  };
 }
 var bar=grid(g,new float[]{60,40},new float[]{100});var msg=label(bar,fast?"可多选，临时修改不写回角色库 · 最多 16 个":keys.Count+" 个角色可选 · 最多 16 个");
 btn(bar,fast?"仅运行所选 · 各一张":"加入并运行全部队列",()=>{if(list.CheckedIndices.Count<1||list.CheckedIndices.Count>(fast?16:Math.Min(16,128-jobs10.Count))){msg.Text="请选择角色并检查队列余量。";return;}
 if(fast)foreach(int k in list.CheckedIndices){
  if(rows[keys[k]].Take(3).All(String.IsNullOrWhiteSpace)){
   list.SelectedIndex=k;msg.Text="这个角色缺少触发词，请补充后继续。";return;
  }
 }
 w.DialogResult=DialogResult.OK;},true);
 return w.ShowDialog(parent)==DialogResult.OK?list.CheckedIndices.Cast<int>().ToDictionary(i=>keys[i],i=>rows[keys[i]]):null;
 }
 }
 static bool find46(Model m,string text){
 string all=m.path+" "+m.info+" "+m.title+" "+m.trigger+" "+m.basis19+" "+string.Join(" ",m.tags);
 return text.Split(new[]{' ','　'},StringSplitOptions.RemoveEmptyEntries).All(x=>x.StartsWith("-")&&x.Length>1?all.IndexOf(x.Substring(1),StringComparison.OrdinalIgnoreCase)<0:all.IndexOf(x,StringComparison.OrdinalIgnoreCase)>=0);
 }
 static HashSet<string> duplicates46(IEnumerable<Model> models){
 var dup=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
 var groups=models.Where(x=>File.Exists(x.path)).GroupBy(x=>new FileInfo(x.path).Length).Where(g=>g.Count()>1);
 foreach(var group in groups){
 var matches=group.GroupBy(x=>{using(var h=System.Security.Cryptography.SHA256.Create())using(var f=File.OpenRead(x.path))return Convert.ToBase64String(h.ComputeHash(f));});
 foreach(var block in matches.Where(g=>g.Count()>1))foreach(var m in block)dup.Add(m.path);
 }
 return dup;
 }
 static int rank46(Model m,IEnumerable<string> wanted){
 var tags=new HashSet<string>(m.tags.Select(id6));
 return wanted.Where(t=>t.Length>2&&!rx(t,@"^(1girl|solo|looking at viewer|smile)$")).Distinct().Count(tags.Contains);
 }
 static readonly string[] looks44={
 "Fine East Asian ink illustration on pale rice paper. Dry tapered brush strokes in indigo and charcoal, ink pooling in the folds of the garment, subtle mineral blue washes, soft broken edges, sharply defined silhouette. Keep the original costume details.",
 "Hand drawn dry pastel on coarse tooth paper. Clearly visible broken crosshatched strokes of lavender, cobalt and warm peach chalk follow the curves of the sleeves. Dusty grain, tiny paper flecks and matte soft transitions, no glossy highlights. Preserve silhouette, face and hair color.",
 "Make a premium midnight-blue and gold foil print. Add fine metallic champagne gold highlights to existing trims and jewelry and a rich indigo velvet finish on the blue sleeves. Retain the original palette elsewhere."};
 static D tune44(D plan,int percent){
 if(percent<50||percent>140)throw new InvalidDataException("局部强度越界");
 foreach(D v in ((D)plan["layers"]).Values)v["noise"]=Math.Max(1,Math.Min(100,(int)Math.Round((int)v["noise"]*percent/100.0)));
 return plan;
 }
 static string[] validate44(string[] data){
 int kind,noise,local;
 if(data==null||data.Length!=10||data.Any(x=>x==null)||!int.TryParse(data[0],out kind)||kind<0||kind>7||!int.TryParse(data[1],out noise)||noise<1||noise>100||!int.TryParse(data[2],out local)||local<50||local>140||data[3].Length>1000||data.Skip(4).Any(x=>x!="0"&&x!="1")||kind==7&&data[3].Trim()=="")throw new InvalidDataException("预设内容无效");
 return data;
 }
 static D recipe43(bool small,bool strict){
 var p=defaults27(small);
 p["noise2"]=strict?18:30;p["noise3"]=strict?10:18;
 p["steps2"]=strict?16:22;p["steps3"]=strict?12:16;return p;
 }
 static string prior43(string file){
 if(String.IsNullOrEmpty(file))return "";
 var path=Path.GetDirectoryName(file);string second=Path.Combine(path,"wai2.png");
 if(Path.GetFileName(file)=="wai3.png"&&File.Exists(second))return second;
 string record=Path.Combine(path,"job.json");
 if(!File.Exists(record)||new FileInfo(record).Length>32000000)return "";
 var data=J().Deserialize<D>(File.ReadAllText(record));
 string src=get(data,"source");return !String.IsNullOrEmpty(src)&&src.Length>3&&src[1]==':'&&File.Exists(src)?src:"";
 }
 static string warning42(IEnumerable<Tag7> items){
 string val=string.Join(", ",items.Where(q=>q.pick&&!q.blocked).Select(q=>id6(q.en??""))).ToLowerInvariant();
 string[][] axes={new[]{"睁眼与闭眼",@"\b(?:open eyes|wide-eyed|half-lidded eyes)\b",@"\bclosed eyes\b"},
 new[]{"视线方向",@"\blooking (?:to the )?left\b",@"\blooking (?:to the )?right\b"},
 new[]{"手部接触",@"\b(?:hand on cheek|chin on hand|resting.*?on (?:hand|palm))\b",@"\bboth hands on (?:the )?table\b"},
 new[]{"光源",@"\b(?:candlelight|dark room|dim room)\b",@"\b(?:sunny|daylight|bright room)\b"},
 new[]{"镜头",@"\b(?:close-up|close up)\b",@"\bfull body\b"}};
 return string.Join("、",axes.Where(x=>rx(val,x[1])&&rx(val,x[2])).Select(x=>x[0]));
 }
 static bool drop42(Tag7 t){
 if(t.i==7)return true;
 if(t.i==3||t.i==13||t.i==0||t.i==4)return false;
 var word=id6(t.en??"");
 return hairColor28(word)||rx(word,@"^(?:long hair|short hair|twintails|braid|hair flower|hair ornament|(?:blue|red|green|pink|purple|grey|brown|golden) eyes)$");
 }
 void structure42(Form parent,List<Tag7> items,Action refresh){
 using(var w=new Form{Text="反推结构核对   /   只处理当前勾选词",BackColor=bg,Font=Font,Width=px(850),Height=px(690),StartPosition=FormStartPosition.CenterParent}){
 var layout=grid(w,new float[]{100},new float[]{-54,100,-51});
 var danger=label(layout,"");var text=box(layout,true);text.ReadOnly=true;text.ScrollBars=ScrollBars.Vertical;
 var bar=grid(layout,new float[]{34,23,21,22},new float[]{100});
 var before=items.Select(x=>x.pick).ToArray();
 Action update=()=>{
 var conflict=warning42(items);
 danger.Text=conflict==""?"未发现常见矛盾，请核对空缺项":"请复核   "+conflict;
 text.Text=string.Join("\r\n\r\n",new[]{5,8,9,10,1,11,2,0,4,3,13,12,6,14,7}.Select(i=>{
 var list=items.Where(t=>t.i==i&&t.pick&&!t.blocked).ToArray();
 return "【"+labels[i]+"】  "+(list.Length==0?"未选或未识别":string.Join("，",list.Select(x=>x.zh)))+"\r\n"+string.Join("  ·  ",list.Select(t=>t.en+" ["+(t.verdict=="Y"?"看图支持":"待核对")+"]"));}));
 };
 btn(bar,"去除原角色外观与服装",()=>{foreach(var t in items.Where(drop42))t.pick=false;update();});
 btn(bar,"还原勾选",()=>{for(int i=0;i<items.Count;i++)items[i].pick=before[i];update();});
 btn(bar,"复制清单",()=>{try{Clipboard.SetText(text.Text);}catch(Exception ex){danger.Text=ex.Message;}});
 btn(bar,"应用并返回",()=>{w.DialogResult=DialogResult.OK;w.Close();},true);
 update();if(w.ShowDialog(parent)!=DialogResult.OK)for(int i=0;i<items.Count;i++)items[i].pick=before[i];refresh();
 }
 }
 string owner39="",must39="",ban39="";
 static List<string> clean39(List<string> items,string inc,string exc,IEnumerable<string> locked){
 var keep=new HashSet<string>(locked.Select(id6));
 var ban=new HashSet<string>(split(exc).Select(id6));
 var extra=split(inc).Where(x=>!ban.Contains(id6(x))&&!keep.Contains(id6(x))).ToArray();
 Func<string,bool> omit=x=>!keep.Contains(id6(x))&&(ban.Contains(id6(x))||(keep.Any(hairColor28)||extra.Any(hairColor28))&&hairColor28(x));
 if(keep.Any(hairColor28))extra=extra.Where(x=>!hairColor28(x)).ToArray();
 return extra.Concat(items.Where(x=>!omit(x))).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
 }
 static string profile39(string file){
 if(!File.Exists(file))throw new IOException("先载入角色 LoRA。");
 var key=Path.GetFullPath(file).ToUpperInvariant()+"|"+new FileInfo(file).Length+"|"+File.GetLastWriteTimeUtc(file).Ticks;
 using(var h=System.Security.Cryptography.SHA256.Create())return Path.Combine(dir,"role39",BitConverter.ToString(h.ComputeHash(Encoding.UTF8.GetBytes(key)))+".json");
 }
 void role39(Form owner,ComboBox color){
 try{
 string file=profile39(modelFile);
 string[] prefs=owner39==modelFile?new[]{must39,ban39,strength,clipWeight,color.SelectedIndex.ToString()}:File.Exists(file)?J().Deserialize<string[]>(File.ReadAllText(file)):new[]{"","",strength,clipWeight,color.SelectedIndex.ToString()};
 using(var w=new Form{Text="角色校准   /   "+Path.GetFileName(modelFile),Font=Font,BackColor=bg,Width=px(670),Height=px(470),StartPosition=FormStartPosition.CenterParent}){
 var g=grid(w,new float[]{100},new float[]{-44,100,-44,100,-42,-45,-50});
 label(g,"补入角色专属词 · 英文逗号分隔，手填和锁定词优先");var inc=box(g,true);inc.Text=prefs[0];
 label(g,"移除误带的自动词 · 例如 pink hair, hair flower");var exc=box(g,true);exc.Text=prefs[1];
 label(g,"分别设置模型和 CLIP 权重。点击应用后生效，保存时也会记住发色。");
 var row=grid(g,new float[]{18,17,15,17,33},new float[]{100});
 label(row,"Model");var a=box(row);a.Text=prefs[2];label(row,"CLIP");var b=box(row);b.Text=prefs[3];
 var hair=put(row,new SoftCombo{DropDownStyle=ComboBoxStyle.DropDownList});hair.Items.AddRange(hairNames28);hair.SelectedIndex=int.Parse(prefs[4]);
 var actions=grid(g,new float[]{50,25,25},new float[]{100});var note=label(actions,"只在角色优先时调整自动词");
 Action<bool> apply=save=>{try{
 decimal val;if(!parseWeight24(a.Text,out val)||!parseWeight24(b.Text,out val))throw new Exception("权重超出范围");
 if(split(inc.Text).Select(id6).Intersect(split(exc.Text).Select(id6)).Any())throw new Exception("补入和排除有同名词");
 if(save){Directory.CreateDirectory(Path.GetDirectoryName(file));write10(file,new[]{inc.Text,exc.Text,a.Text,b.Text,hair.SelectedIndex.ToString()});}
 owner39=modelFile;must39=inc.Text;ban39=exc.Text;strength=weight24(a.Text);clipWeight=weight24(b.Text);color.SelectedIndex=hair.SelectedIndex;w.Close();
 }catch(Exception ex){note.Text=ex.Message;}};
 btn(actions,"本次应用",()=>apply(false));btn(actions,"保存并应用",()=>apply(true),true);w.ShowDialog(owner);
 }
 }catch(Exception ex){MessageBox.Show(owner,ex.Message);}
 }
 static string pick37(string path){
 using(var f=new OpenFileDialog{Filter="本机图片|*.png;*.webp;*.jpg;*.jpeg;*.bmp"})return f.ShowDialog()==DialogResult.OK?f.FileName:path;
 }
 void lab37(Form owner,string src,string candidate,string mask,Action<string> use){
 using(var w=new Form{Text="绘境   /   还原台",Font=Font,BackColor=bg,Width=px(1100),Height=px(745),StartPosition=FormStartPosition.CenterParent}){
 var g=grid(w,new float[]{100},new float[]{-43,-43,-43,100,-45,-48});
 Func<string,string,TextBox> path=(title,file)=>{
 var row=grid(g,new float[]{15,85},new float[]{100});
 TextBox t=null;btn(row,title,()=>t.Text=pick37(t.Text));t=box(row);t.Text=file??"";return t;};
 var a=path("参考图",src);var b=path("成图",candidate);var m=path("可改蒙版",mask);
 if(mask!=""){
  var wall=Path.Combine(Path.GetDirectoryName(candidate),"swap84",Path.GetFileNameWithoutExtension(candidate)+"_wall.png");
  if(File.Exists(wall))a.Text=wall;
 }
 var middle=grid(g,new float[]{64,36},new float[]{100});
 var pv=put(middle,new PictureBox{SizeMode=PictureBoxSizeMode.Zoom,BackColor=Color.FromArgb(15,17,24)});
 var report=box(middle,true);report.ReadOnly=true;report.ScrollBars=ScrollBars.Vertical;
 report.Text="选择两张图片。同画幅可缩放比较，像素核验须同尺寸。可选蒙版中黑色或全透明区必须原样保留，白色为可改区。\r\n\r\n默认启用本机姿势检查，未识别的关键点不计分。";
  Action<string> view=f=>{if(!File.Exists(f))return;try{using(var pic=load16(f)){var old=pv.Image;pv.Image=new Bitmap(pic);if(old!=null)old.Dispose();}}catch(Exception ex){report.Text=ex.Message;}};
 var extra=grid(g,new float[]{24,26,25,25},new float[]{100});string[] group=null;
 var compare=btn(extra,"多图初筛",()=>{});var repair=btn(extra,"还原黑区 · 另存",()=>{});
 string best="",lastDir="";
 btn(extra,"查看首选或修复图",()=>{if(best!="")view(best);});
 btn(extra,"载入画廊",()=>{if(File.Exists(best)){use(best);w.Close();}});
 var bar=grid(g,new float[]{17,16,16,16,16,19},new float[]{100});
 var pose=put(bar,new Tick{Text="姿势检测",Checked=true});
 string dir="";bool running=false;

 var start=btn(bar,"开始检查",()=>{},true);
 btn(bar,"差异热图",()=>{if(dir!="")view(Path.Combine(dir,"delta.png"));});
 btn(bar,"轮廓重合",()=>{if(dir!="")view(Path.Combine(dir,"edge.png"));});
 btn(bar,"原图对照",()=>{try{wipeDialog16(w,a.Text,b.Text);}catch(Exception ex){report.Text=ex.Message;}});
 btn(bar,"检查目录",()=>{if(Directory.Exists(lastDir))System.Diagnostics.Process.Start(lastDir);});
 w.FormClosing+=(o,e)=>e.Cancel=running;
 w.FormClosed+=(o,e)=>{if(pv.Image!=null)pv.Image.Dispose();};
 compare.Click+=(o,e)=>{using(var f=new OpenFileDialog{Multiselect=true,Filter="候选图|*.png;*.webp;*.jpg;*.jpeg"}){if(f.ShowDialog(w)==DialogResult.OK){group=f.FileNames;b.Text=group[0];start.PerformClick();}}};
 bool fix=false;repair.Click+=(o,e)=>{fix=true;start.PerformClick();};
 start.Click+=async(o,e)=>{
 if(running)return;
 try{
 if(!File.Exists(a.Text)||!File.Exists(b.Text))throw new IOException("请先选好参考图和成图。");
 var data=new D{{"mode","lab37"},{"source",a.Text},{"target",b.Text},{"allow",m.Text.Trim()},{"pose37",pose.Checked}};
 if(group!=null)data["group45"]=group;
 if(fix)data["restore45"]=true;best="";
 dir=new7(root7);lastDir=dir;running=true;extra.Enabled=bar.Enabled=a.Enabled=b.Enabled=m.Enabled=false;report.Text="正在检查…";
 int code=await Task.Run(()=>execute7(dir,data,x=>{}));
 string txt=Path.Combine(dir,code==0?"report.txt":"run.log");
 report.Text=File.ReadAllText(txt,Encoding.UTF8).Replace("\r","").Replace("\n","\r\n");
 if(code==0){
 if(group!=null){var rows=J().Deserialize<D[]>(File.ReadAllText(Path.Combine(dir,"ranking.json")));best=group[(int)rows[0]["index"]];dir=Path.Combine(dir,"best");}
 else best=fix?Path.Combine(dir,"repair.png"):b.Text;
 view(Path.Combine(dir,"delta.png"));
 }
 }catch(Exception ex){report.Text=ex.Message;}finally{running=false;group=null;fix=false;extra.Enabled=bar.Enabled=a.Enabled=b.Enabled=m.Enabled=true;}
 };
 if(mask!="")report.Text="已带入任务蒙版和合成底图。若启用投影，合成底图已含墙面调整。要核对投影，请改用原始参考图。";
 view(candidate);w.ShowDialog(owner);
 }
 }
}

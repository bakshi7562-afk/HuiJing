using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Diagnostics;
using D=System.Collections.Generic.Dictionary<string,object>;

partial class Studio {
 static readonly string[] upModels17={"4x-UltraSharp.pth","RealESRGAN_x4plus_anime_6B.pth"};
 string up17=upModels17[0],wdPath17="",csv17="",warn17="";
 int threshold17=35;
 bool dual17=false;
 string preferences17{get{return Path.Combine(dir,"extensions17.json");}}
 void init17(){
  try{
   string input24=readConfig24(preferences17);
   if(!File.Exists(input24))return;
   var p=J().Deserialize<D>(File.ReadAllText(input24));
   if(upModels17.Contains(get(p,"up")))up17=get(p,"up");
   wdPath17=get(p,"model");
   if(input24==preferences17){dual17=get(p,"dual")=="True";csv17=get(p,"csv");readLimits24(p);}
   int n;if(int.TryParse(get(p,"percent"),out n)&&n>=5&&n<=100)threshold17=n;
  }catch{warn17="未能读取扩展配置，已采用默认值。";}
 }
 void save17(string up,string path,string csv,int pct){
  if(!upModels17.Contains(up)||pct<5||pct>100)throw new InvalidDataException("扩展配置异常");
  write10(preferences17,new D{{"dual",dual17},{"up",up},{"model",path},{"csv",csv},{"percent",pct},{"pose24",pose24},{"pair24",pair24},{"face24",face24},{"skeleton24",skeleton24}});
  up17=up;wdPath17=path;csv17=csv;threshold17=pct;warn17="";
 }
 static void metadata17(Model model){
  try{
   string file=Path.ChangeExtension(model.path,"metadata.json");
   if(!File.Exists(file))return;
   if(new FileInfo(file).Length>8000000)throw new InvalidDataException();
   var d=J().Deserialize<D>(File.ReadAllText(file));
   var meta=d.ContainsKey("civitai")?d["civitai"] as D:null;
   if(meta==null)meta=new D();
   string name17=get(d,"file_name");
   if(name17!=""&&!string.Equals(name17,Path.GetFileNameWithoutExtension(model.path),StringComparison.OrdinalIgnoreCase)&&
      !string.Equals(name17,Path.GetFileName(model.path),StringComparison.OrdinalIgnoreCase)){
    model.note+="LoRA Manager 文件名不符，已跳过  ";return;
   }
   string family=get(d,"base_model");if(family=="")family=get(meta,"baseModel");
   if(family4(model.info)!=""&&family4(family)!=""&&family4(model.info)!=family4(family)){
    model.note+="LoRA Manager 底模冲突，已跳过  ";return;
   }
   if(string.IsNullOrWhiteSpace(model.title))model.title=get(d,"model_name");
   if(family4(model.info)==""&&family.Length<=120)model.info+=" "+family;
   if(string.IsNullOrWhiteSpace(model.trigger)){
    object raw;
    if(meta.TryGetValue("trainedWords",out raw)||d.TryGetValue("trainedWords",out raw)){
     var words=raw as System.Collections.IList;
     var lines=words!=null?words.OfType<string>():new[]{raw as string??""};
     model.trigger=string.Join(", ",lines.SelectMany(split).Where(t=>t.Length<=160&&!t.Any(char.IsControl)&&!rx(t,@"[<>{}\[\]|]")).Distinct(StringComparer.OrdinalIgnoreCase).Take(64));
    }
   }
   model.note+="LoRA Manager  ";
  }catch{model.note+="LoRA Manager 配套档案无效  ";}
 }
 static string paired17(string model){
  if(string.IsNullOrWhiteSpace(model)||!model.EndsWith(".onnx",StringComparison.OrdinalIgnoreCase)||!File.Exists(model))return "";
  var folder=Path.GetDirectoryName(model);
  var csv=Path.Combine(folder,"selected_tags.csv");
  var same=Path.ChangeExtension(model,"csv");
  if(Path.GetFileName(model).ToLowerInvariant()!="model.onnx"&&File.Exists(same))return same;
  return File.Exists(csv)?csv:File.Exists(same)?same:"";
 }
 static string cache17{get{return Path.Combine(dir,"models","wd14");}}
 string find17(){
  if(wdPath17!="")return wdPath17;
  var folders=new List<string>{cache17,Path.Combine(home,@"models\wd14"),Path.Combine(AppDomain.CurrentDomain.BaseDirectory,@"models\wd14")};
  if(adult24)folders.Add(Path.Combine(common24,@"models\wd14"));
  string addons=Path.Combine(home,"custom_nodes");
  try{foreach(string f in Directory.GetDirectories(addons,"*wd14*"))folders.Add(Path.Combine(f,"models"));}catch{}
  var hits=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
  foreach(var parent in folders)try{
   if(!Directory.Exists(parent))continue;
   foreach(string f in new[]{parent}.Concat(Directory.EnumerateDirectories(parent).Where(x=>!Path.GetFileName(x).StartsWith("."))))
    foreach(string file in Directory.EnumerateFiles(f,"*.onnx"))if(paired17(file)!="")hits.Add(file);
  }catch{}
  return hits.Count==1?hits.First():"";
 }
 static D bridge17(D request,bool install){
  string sub=Path.Combine(Path.GetTempPath(),"HuijingWD-"+Guid.NewGuid().ToString("N"));
  string script=Path.Combine(sub,"wd17.py"),job=Path.Combine(sub,"input.json"),reply=Path.Combine(sub,"result.json");
  Directory.CreateDirectory(sub);
  try{
   if(install)request=new D{{"action","install-v3"},{"folder",cache17}};
   else if(request.ContainsKey("action"))throw new InvalidDataException("请求不允许联网");
   File.WriteAllText(job,J().Serialize(request));
   using(var resource=typeof(Studio).Assembly.GetManifestResourceStream("wd17"))
   using(var f=File.Create(script))resource.CopyTo(f);
   var info=new ProcessStartInfo(python20,"-I -B -X utf8 wd17.py input.json result.json"){UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=sub};
   process20(info);
   using(var proc=Process.Start(info)){
    if(!proc.WaitForExit(install?1200000:150000)){proc.Kill();throw new Exception("WD 操作超时，请检查资源或改选本地文件。");}
   }
   if(!File.Exists(reply))throw new IOException("WD 未返回结果。请检查 ComfyUI 的 Python、Pillow、numpy 和 onnxruntime。");
   var d=J().Deserialize<D>(File.ReadAllText(reply));
   if(d.ContainsKey("error"))throw new InvalidDataException(get(d,"error"));
   return d;
  }finally{try{File.Delete(script);File.Delete(job);File.Delete(reply);Directory.Delete(sub);}catch{}}
 }
 Form form17(string caption,int width,int height){
  var screen=Screen.FromControl(this).WorkingArea;
  return new Form{Text="绘境    /    "+caption,Font=Font,BackColor=bg,StartPosition=FormStartPosition.CenterParent,
   Size=new Size(Math.Min(screen.Width,px(width)),Math.Min(screen.Height,px(height))),
   MinimumSize=new Size(Math.Min(screen.Width,px(Math.Min(width,810))),Math.Min(screen.Height,px(Math.Min(height,560))))};
 }
 void hintFor17(Button button){
  button.Text=up17==upModels17[0]?"清晰 4×":"动漫 4×";tip.SetToolTip(button,"切换放大模型   "+up17);
 }
 void upDialog17(Form parent){
  using(var w=form17("放大模型",630,270)){
   var p=grid(w,new float[]{100},new float[]{-45,-46,100,-52});
   label(p,"仅影响新任务的放大步骤，已排队任务保留原设置。");
   var c=put(p,new SoftCombo{DropDownStyle=ComboBoxStyle.DropDownList});
   c.Items.AddRange(upModels17);c.SelectedItem=up17;
   var info=label(p,"");
   Action show=()=>info.Text=File.Exists(Path.Combine(home,@"models\upscale_models",c.Text))?"  已找到文件，执行前还会向 ComfyUI 核对。":"  本机未找到该模型，请检查服务端模型清单。";
   c.SelectedIndexChanged+=(o,e)=>show();show();
   var bar=grid(p,new float[]{50,50},new float[]{100});btn(bar,"取消",w.Close);
   btn(bar,"使用所选模型",()=>{try{save17(c.Text,wdPath17,csv17,threshold17);w.Close();}catch(Exception ex){info.Text=ex.Message;}},true);
   w.ShowDialog(parent);
  }
 }
 static void bind17(D data,D terms){
  if(terms.Count==0)return;
  if(!data.ContainsKey("zones15"))throw new InvalidDataException("需要选择 SDXL 特写分区");
  if(terms.ContainsKey("hand")&&!data.ContainsKey("hand15"))throw new InvalidDataException("请先在面部核对框选手部，或清空手部提示。");
  data["regions17"]=new D(terms);
 }
 static string suggest17(D target,params string[] keys){
  var terms=new List<string>();foreach(var key in keys){
   var row=exact14(key,get(target,key));if(row!=null)terms.Add(row[2]);
  }
  return string.Join(", ",terms);
 }
 void regional17(Form parent,D terms){
  using(var w=form17("特写分区   /   局部提示",820,580)){
   var p=grid(w,new float[]{100},new float[]{-47,100,-47,-54});
   label(p,"在原正向词上叠加局部条件。仅供 SDXL 特写分区。同步方案后可保存，留空即关闭。");
   var rows=grid(p,new float[]{-109,100},new float[]{33,33,34});
   var boxes=new List<TextBox>();var keys=new[]{"face","hand","background"};
   var examples=new[]{"open eyes, looking at viewer, slight smile","one hand lightly touching cheek, relaxed fingers","starry night, crescent moon, stone pillars"};
   for(int i=0;i<3;i++){
    label(rows,new[]{"面部","单手框","外侧背景"}[i]);var field=box(rows,true);field.MaxLength=600;
    field.Text=get(terms,keys[i]);cue(field,examples[i]);boxes.Add(field);
   }
   var feedback=label(p,"「填入参考词」只补空栏。保留区优先，示例可修改。请先清理冲突的正向词。");
   var bar=grid(p,new float[]{25,25,20,30},new float[]{100});
   btn(bar,"填入参考词",()=>{
    if(!ready15()){feedback.Text="请先核对面部与单手框，应用参考图，再填入分区词。";return;}
    var target=targets14();
    string[] suggestions={suggest17(target,"eyes","gaze","mouth"),get(target,"hands")=="1"?suggest17(target,"hands","contact","side"):"",refEn[0]};
    for(int i=0;i<3;i++)if(string.IsNullOrWhiteSpace(boxes[i].Text)&&suggestions[i].Length<=600)boxes[i].Text=suggestions[i];
    feedback.Text="已按面部核对和场景词补入空栏。未确认的部分留空，核对后点击应用。";
   });
   btn(bar,"清空输入",()=>boxes.ForEach(x=>x.Clear()));btn(bar,"取消",w.Close);
   btn(bar,"应用到本次绘图",()=>{terms.Clear();for(int i=0;i<3;i++)if(!string.IsNullOrWhiteSpace(boxes[i].Text))terms[keys[i]]=boxes[i].Text;w.Close();},true);
   w.ShowDialog(parent);
  }
 }


 void extensions17(Form parent,bool preview=false){
  using(var w=form17("扩展工具   ·   RC18",930,648)){
   var page=grid(w,new float[]{100},new float[]{-56,-45,-45,-50,-52,-47,-47,-47,100,-54});
   var top=grid(page,new float[]{52,24,24},new float[]{100});
   title8(top,"本地创作扩展",14,false);
   btn(top,"提示词快照",()=>history17(w));
   btn(top,"标签与别名",()=>tagsDialog17(w,null,custom.Text,(i,v)=>{custom.Text=append17(custom.Text,v);render();}),true);
   var pair=grid(page,new float[]{44,56},new float[]{100});
   var dual=put(pair,new Tick{Text="Qwen 解析后自动运行 WD 复核",Checked=dual17});
   label(pair,"也可在参考图点「标签复核」。默认不勾选候选词。");
   var line=grid(page,new float[]{-133,100,-110,-96},new float[]{100});
   label(line,"WD14 模型");var model=box(line);model.ReadOnly=true;
   var choose=btn(line,"选择文件",()=>{});var reset=btn(line,"自动找",()=>{});
   var wd=grid(page,new float[]{-133,-100,100,-198},new float[]{100});
   label(wd,"门槛  %");var threshold=put(wd,new NumericUpDown{Minimum=5,Maximum=100,Value=threshold17});
   var state=label(wd,"");var install=btn(wd,"下载 WD ViT v3",()=>{});
   var drive=grid(page,new float[]{-133,100,-110,-96},new float[]{100});
   label(drive,"外部词库");var table=box(drive);table.ReadOnly=true;
   var load=btn(drive,"选 CSV",()=>{});var clearCSV=btn(drive,"移除",()=>{});
   var scale=grid(page,new float[]{-133,100,-145},new float[]{100});label(scale,"放大模型");
   var showModel=label(scale,"");var setModel=btn(scale,"切换模型",()=>upDialog17(w));
   var impact=grid(page,new float[]{-133,100},new float[]{100});
   label(impact,"手脸细修");
   bool ready=new[]{@"custom_nodes\ComfyUI-Impact-Pack\__init__.py",@"custom_nodes\ComfyUI-Impact-Subpack\__init__.py",@"models\ultralytics\bbox\face_yolov8m.pt",@"models\ultralytics\bbox\hand_yolov8s.pt"}.All(x=>File.Exists(Path.Combine(home,x)));
   label(impact,ready?"已找到 Impact 组件与手脸模型。绘图时选「仅连接 8188」再用「手脸细修」。":"需要 Impact Pack、Subpack 和检测模型。框选修手可以单独使用。");
   var lora=grid(page,new float[]{-133,100},new float[]{100});label(lora,"LoRA 档案");label(lora,"扫描角色库时自动读取同名 .metadata.json，保留手工档案和已有触发词。");
   var help=box(page,true);help.ReadOnly=true;
   var footer=grid(page,new float[]{100,-127},new float[]{100});label(footer,"设置自动保存。新任务使用当前放大模型，已有队列保留原设置。");btn(footer,"完成",w.Close,true);
   Action refresh=()=>{
    string f=find17();model.Text=f==""?"尚未选定模型，仍可使用 Qwen 和 TXT":f;model.SelectionStart=0;tip.SetToolTip(model,model.Text);
    state.Text=f==""?"  请选择模型，或按需下载":paired17(f)==""?"  模型或配套 CSV 不完整":"  已找到模型和标签表";
    table.Text=csv17==""?"内置词库  ·  可同时选择标签表与翻译表":string.Join("  +  ",csv17.Split('|').Select(Path.GetFileName));
    tip.SetToolTip(table,csv17);
    showModel.Text="  "+up17+(File.Exists(Path.Combine(home,@"models\upscale_models",up17))?"    ·    本地已找到":"    ·    待核对");
    help.Text=warn17!=""?warn17:"特写换角建议先在「面部核对」标双眼、下巴和单手框。再去本地绘图选择「特写分区 · SDXL」，用「分区词」补充表情、手势与背景。保留区优先。\r\nWD、词库和快照均保存在本机。只加载可信来源的模型。";
   };
   Action<string,string,int> apply=(f,c,n)=>{try{save17(up17,f,c,n);refresh();}catch(Exception ex){help.Text=ex.Message;}};
   choose.Click+=(o,e)=>{using(var d=new OpenFileDialog{Filter="本地 WD14 模型|*.onnx"})if(d.ShowDialog(w)==DialogResult.OK){
     if(paired17(d.FileName)==""){help.Text="请将同版本 selected_tags.csv 或同名 CSV 放在模型旁边。";return;}
     apply(d.FileName,csv17,threshold17);}};
   dual.CheckedChanged+=(o,e)=>{
    if(dual17==dual.Checked)return;
    if(dual.Checked&&paired17(find17())==""){dual.Checked=false;help.Text="请先下载或选取配套模型，再开启双引擎复核。";return;}
    dual17=dual.Checked;
    try{save17(up17,wdPath17,csv17,threshold17);refresh();}catch(Exception ex){dual17=!dual17;dual.Checked=dual17;help.Text=ex.Message;}
   };
   threshold.ValueChanged+=(o,e)=>apply(wdPath17,csv17,(int)threshold.Value);
   reset.Click+=(o,e)=>apply("",csv17,threshold17);
   clearCSV.Click+=(o,e)=>apply(wdPath17,"",threshold17);
   bool working=false;
   load.Click+=async(o,e)=>{using(var d=new OpenFileDialog{Multiselect=true,Filter="Tag Autocomplete 或英中对照表|*.csv"})if(d.ShowDialog(w)==DialogResult.OK){
    try{var path=string.Join("|",d.FileNames);working=true;page.Enabled=false;help.Text="正在核对本地 CSV…";var count=await Task.Run(()=>external17(path).Count);apply(wdPath17,path,threshold17);if(path==csv17)help.Text="已关联 "+count+" 条有效记录。点击「标签与别名」检索。原 CSV 保留在原位置。";}
    catch(Exception ex){help.Text=ex.Message;}finally{working=false;page.Enabled=true;}}};
   setModel.Click+=(o,e)=>refresh();
   w.FormClosing+=(o,e)=>{if(working)e.Cancel=true;};
   install.Click+=async(o,e)=>{
    if(working||MessageBox.Show(w,"通过 HTTPS 从 Hugging Face 下载 SmilingWolf/wd-vit-tagger-v3 和配套标签表，约 379 MB。将检查模型 SHA-256。不会上传图片或提示词。\r\n\r\n保存到  "+cache17,"确认联网下载",MessageBoxButtons.OKCancel,MessageBoxIcon.Information)!=DialogResult.OK)return;
    try{
     working=true;page.Enabled=false;help.Text="下载和校验中，完成后自动选用。连接失败可手动选择已下载的 ONNX。";
     var res=await Task.Run(()=>bridge17(null,true));apply(get(res,"model"),csv17,threshold17);
    }catch(Exception ex){help.Text="安装未完成。可手动选择 ONNX 和同目录的标签表。\r\n"+ex.Message;}
    finally{working=false;page.Enabled=true;}
   };
   refresh();if(preview)capture17(w,page,"extensions17.png");w.ShowDialog(parent);
  }
 }
 void history17(Form parent){
  string file=Path.Combine(dir,"snippets17.json");
  try{
   var items=File.Exists(file)?J().Deserialize<List<string>>(File.ReadAllText(file)):new List<string>();
   using(var w=form17("提示词快照   /   最近 40 条",875,530)){
    var page=grid(w,new float[]{100},new float[]{-46,100,-52});
    label(page,"只保存手动记录的正向词。选中记录即可编辑，点击「追加补充词」才会写入当前草稿。");
    var body=grid(page,new float[]{38,62},new float[]{100});var ls=list(body);var note=box(body,true);note.Text=positive();
    ls.SelectedIndexChanged+=(o,e)=>{if(ls.SelectedIndex>=0)note.Text=items[ls.SelectedIndex];};
    Action reload=()=>{ls.Items.Clear();foreach(var v in items)ls.Items.Add(v.Substring(0,Math.Min(v.Length,85)));};
    reload();var bar=grid(page,new float[]{25,25,25,25},new float[]{100});
    btn(bar,"保存右侧文本",()=>{try{string v=note.Text.Trim();if(v==""||v.Length>12000)throw new Exception("请填写 1 至 12000 个字符");
      var data=new[]{v}.Concat(items).Distinct().Take(40).ToList();write10(file,data);items=data;reload();ls.SelectedIndex=0;}catch(Exception ex){MessageBox.Show(ex.Message);}});
    btn(bar,"移除所选",()=>{if(ls.SelectedIndex>=0&&MessageBox.Show(w,"移除这条快照？","本地记录",MessageBoxButtons.YesNo)==DialogResult.Yes){
      try{var data=new List<string>(items);data.RemoveAt(ls.SelectedIndex);write10(file,data);items=data;reload();note.Clear();}catch(Exception ex){MessageBox.Show(ex.Message);}}});
    btn(bar,"取消",w.Close);btn(bar,"追加补充词",()=>{custom.Text=append17(custom.Text,note.Text);render();w.Close();},true);
    w.ShowDialog(parent);
   }
  }catch(Exception ex){MessageBox.Show(parent,ex.Message);}
 }
}


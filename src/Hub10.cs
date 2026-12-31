using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Diagnostics;
using D=System.Collections.Generic.Dictionary<string,object>;
partial class Studio{
 string prefs10{get{return Path.Combine(dir,"preferences10.json");}}
 string fav10{get{return Path.Combine(dir,"stars10.json");}}
 bool learn10=true;
 HashSet<string> stars10=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
 Dictionary<string,int> terms10=new Dictionary<string,int>();
 void write10(string path,object obj){
  Directory.CreateDirectory(dir);var temp=path+"."+Guid.NewGuid().ToString("N");
  try{
    File.WriteAllText(temp,J().Serialize(obj));
    if(File.Exists(path)){
     try{if(J().DeserializeObject(File.ReadAllText(path))==null)throw new InvalidDataException();}
     catch(Exception err){throw new InvalidDataException("原配置无法解析，已保留原件和已有备份。请检查 "+path+" 和同名 .bak 文件。",err);}
     File.Replace(temp,path,path+".bak");
    }else File.Move(temp,path);
   }
  finally{if(File.Exists(temp))File.Delete(temp);}
 }
 void init10(){
  try{if(File.Exists(prefs10)){var a=J().Deserialize<D>(File.ReadAllText(prefs10));roleMin13=gate13(a,"roleMin",7);frameMin13=gate13(a,"frameMin",6);actionMin13=gate13(a,"actionMin",6);threshold10=Math.Min(100,Math.Max(0,Convert.ToInt32(a["threshold"])));retry10=Math.Min(2,Math.Max(0,Convert.ToInt32(a["retry"])));learn10=Convert.ToBoolean(a["learn"]);enable12=!a.ContainsKey("autoLexicon")||Convert.ToBoolean(a["autoLexicon"]);finish10=Convert.ToBoolean(a["finish"]);}}
  catch{threshold10=72;retry10=1;roleMin13=7;frameMin13=actionMin13=6;}
  try{if(File.Exists(fav10))stars10.UnionWith(J().Deserialize<string[]>(File.ReadAllText(fav10)));}catch{}
  try{var path=Path.Combine(dir,"terms10.json");if(File.Exists(path))terms10=J().Deserialize<Dictionary<string,int>>(File.ReadAllText(path))??terms10;}catch{}
 }
 void learnFrom10(List<D> items){
  terms10=items.Where(a=>stars10.Contains(get(a,"file"))).SelectMany(a=>split(get(a,"positive")).Select(t=>cn(plain6(t))).Distinct()).Where(t=>cat.ContainsKey(t)&&cat[t]!="负面").GroupBy(x=>x).ToDictionary(g=>g.Key,g=>g.Count());
  write10(Path.Combine(dir,"terms10.json"),terms10);
 }
 Form panel10(string title){return new Form{Text="绘境    /    "+title,BackColor=bg,Font=Font,Size=Size,MinimumSize=new Size(px(870),px(610)),StartPosition=FormStartPosition.CenterParent};}
 void home10(){
  Action next=null;
  using(var w=panel10("创作首页")){
   w.Height=Math.Min(w.Height,px(630));
   var grid10=grid(w,new float[]{100},new float[]{-68,-58,100,-56,-58});grid10.Padding=new Padding(px(16));
   title8(grid10,"绘境    /    创作首页",16,false);
   label(grid10,"当前角色   "+(name==""?"未选择":name)+"       收藏   "+stars10.Count+"       队列   "+jobs10.Count);
   var cards=grid(grid10,new float[]{1,1,1},new float[]{100});
   var files=Directory.Exists(root7)?Directory.GetDirectories(root7).OrderByDescending(x=>x).Select(x=>Path.Combine(x,"final.png")).Where(File.Exists).Take(3).ToArray():new string[0];
   foreach(var path in files){var p=put(cards,new PictureBox{SizeMode=PictureBoxSizeMode.Zoom,Cursor=Cursors.Hand});photo(p,path);p.Disposed+=(o,e)=>{if(p.Image!=null)p.Image.Dispose();};p.Click+=(o,e)=>{next=gallery10;w.Close();};}
   if(files.Length==0)label(cards,"完成细化后，这里会显示最近成品。");
   label(grid10,"最近成品    ·    进入作品库查看参数与评分，或从参考图开始新的创作");
   var b=grid(grid10,new float[]{1,1,1,1,1,1},new float[]{100});
   Action<string,Action> add=(s,a)=>btn(b,s,()=>{next=a;w.Close();});
   add("快速创作",quick10);add("角色库",library);add("参考图",()=>reference(null));add("本地绘图",()=>drawing7(false));add("作品库",gallery10);add("模型与设置",settings10);
   w.ShowDialog(this);
  }if(next!=null)next();
 }
 string inventory10(){
  var info=new List<string>{"本地组件   ·   仅核对文件，不加载权重","ComfyUI    "+home,"绘图记录    "+root7,""};
  info.Add("程序    "+code20+"\r\nPython    "+python20+"\r\n"+shortDevice20()+"\r\n"+problem20);
  foreach(string s in new[]{@"custom_nodes\ComfyUI-Krea2-Ostris-Edit\__init__.py",@"custom_nodes\comfyui-krea2edit\__init__.py",@"models\loras\krea2\krea2_turbo_openpose_controlnet.safetensors",@"models\loras\krea2_general_edit_v2_r128.safetensors",@"models\checkpoints\waiIllustriousSDXL_v170.safetensors",@"models\text_encoders\qwen3vl_4b_fp8_scaled.safetensors",@"models\unet\krea2_turbo_fp8_scaled.safetensors",@"models\vae\qwen_image_vae.safetensors",@"models\upscale_models\4x-UltraSharp.pth",@"models\upscale_models\RealESRGAN_x4plus_anime_6B.pth",@"models\ultralytics\bbox\face_yolov8m.pt",@"models\ultralytics\bbox\hand_yolov8s.pt",@"models\ultralytics\segm\person_yolov8m-seg.pt",@"models\controlnet\controlnet-canny-sdxl-1.0-fp16.safetensors",@"models\controlnet\controlnet-openpose-sdxl-fp16.safetensors",@"custom_nodes\comfyui_controlnet_aux\ckpts\yzd-v\DWPose\yolox_l.onnx",@"custom_nodes\comfyui_controlnet_aux\ckpts\yzd-v\DWPose\dw-ll_ucoco_384.onnx"}){
   bool ok=File.Exists(Path.Combine(home,s))||File.Exists(Path.Combine(home,s.Replace(@"\unet\",@"\diffusion_models\")));
   info.Add((ok?"已找到    ":"待补充    ")+s);
  }
  foreach(string path in new[]{"checkpoints","controlnet","loras","ipadapter","clip_vision"}){
   var p=Path.Combine(home,"models",path);var files=Directory.Exists(p)?Directory.GetFiles(p,"*.safetensors",SearchOption.AllDirectories):new string[0];
   info.Add("\r\n"+path+"   ·   "+files.Length);info.AddRange(files.Select(x=>"    "+Path.GetFileName(x)));
  }return string.Join("\r\n",info);
 }
 void settings10(){
  using(var w=panel10("模型与设置")){
   var g=grid(w,new float[]{100},new float[]{-53,100,-54,-48,-50,-48,-48,-54});
   var top20=grid(g,new float[]{100,-158},new float[]{100});label(top20,"本地模型清单   /   点击设备与路径可切换安装和显存策略");
   var deviceButton20=btn(top20,"设备与路径",()=>{},true);
   var b=box(g,true);b.ReadOnly=true;b.TabStop=false;try{b.Text=inventory10();}catch(Exception e){b.Text=e.Message;}
   deviceButton20.Click+=(o,e)=>{devices20(w);try{b.Text=inventory10();}catch(Exception ex){b.Text=ex.Message;}};
   var row=grid(g,new float[]{30,20,30,20},new float[]{100});
   label(row,"最低总分（满分 100）");var t=put(row,new NumericUpDown{Maximum=100,Value=threshold10});
   label(row,"追加批次上限");var r=put(row,new NumericUpDown{Maximum=2,Value=retry10});
   var limits=controls13(g);
   var f=put(g,new Tick{Text="自动队列在通过评估后继续放大和细化",Checked=finish10});
   var l=put(g,new Tick{Text="将收藏作品中的高频词优先显示在搭配建议中，不自动选中",Checked=learn10});
   var auto=put(g,new Tick{Text="自动收录看图支持且译文复核通过的新词，未核对项保留供手选",Checked=enable12});
   var bar=grid(g,new float[]{1,1,1,1},new float[]{100});
   btn(bar,"管理自动词库",()=>manage12(w));
   btn(bar,"打开模型目录",()=>{if(Directory.Exists(home+@"\models"))Process.Start("explorer.exe",home+@"\models");});
   btn(bar,"打开作品目录",()=>{Directory.CreateDirectory(root7);Process.Start("explorer.exe","\""+root7+"\"");});
   btn(bar,"保存偏好",()=>{try{write10(prefs10,new{threshold=t.Value,roleMin=limits[0].Value,frameMin=limits[1].Value,actionMin=limits[2].Value,retry=r.Value,learn=l.Checked,autoLexicon=auto.Checked,finish=f.Checked});init10();render();w.Close();}catch(Exception e){MessageBox.Show(w,e.Message);}},true);
   w.ShowDialog(this);
  }
 }
 void replay10(D row){
  string path=get(row,"job");
  if(path==""){external19(row,available19(row).Keys.ToArray());return;}
  var d=J().Deserialize<D>(File.ReadAllText(path));var a=J().Deserialize<string[]>(get(d,"plan10"));
  var pre=J().Deserialize<string[]>(get(d,"preset10"));if(pre.Length!=8||a.Length<5)throw new Exception("旧记录格式不完整");
  pre[7]=get(row,"seed");pre[3]="1";var overrides=new D();restorePost19(row,pre,overrides);checkedLock19(overrides);string raw=J().Serialize(pre);checkedRC10(raw);
  D regions=d.ContainsKey("regions17")?validatedRegions18(d["regions17"]):null;
  string scale=get(row,"scale18");if(scale=="")scale=get(d,"upscale17");
  if(scale!=""&&!upModels17.Contains(scale))throw new InvalidDataException("历史放大模型不兼容");
  load6(a);
  if(regions!=null)regions18=regions;
  if(scale!="")up17=scale;
  syncRC10(raw);mask84=get(d,"mask84");lock26=mask84!=""&&get(d,"lock26")=="True";
  read28(lock26?d:null);read29(lock26?d:null);read34(lock26?d:null);
  if(lock26){
   double power26;
   if(!double.TryParse(get(d,"redraw26").Replace(',','.'),System.Globalization.NumberStyles.AllowDecimalPoint,invRC10,out power26)||power26<.45||power26>.92)power26=.76;
   redraw26=(int)Math.Round(power26*100);
   if(!int.TryParse(get(d,"eyes26"),out eyes26)||eyes26<0||eyes26>4)eyes26=0;
   light26=get(d,"light26")=="1"?1:0;
  }
  source84=mask84==""?"":get(d,"source");maskKey19=sourceKey9(source84);ref84=sourceImage;if(overrides.Count>0){var current=new D(locked19);foreach(var k in overrides)current[k.Key]=k.Value;lock19(current);}render();
 }
 void gallery10(){
  bool replay=false;
  using(var w=panel10("作品库")){
   var g=grid(w,new float[]{100},new float[]{-49,-42,100,-54});
   var bar=grid(g,new float[]{41,17,14,14,14},new float[]{100});
   var query=box(bar);tip.SetToolTip(query,"输入日期、角色、LoRA、模型名、提示词，空格分隔");
   var stage=put(bar,new SoftCombo{DropDownStyle=ComboBoxStyle.DropDownList});stage.Items.AddRange(new[]{"全部阶段","成品","底图","放大","细修","ComfyUI"});stage.SelectedIndex=0;
   var fav=put(bar,new Tick{Text="仅收藏"});var min=put(bar,new NumericUpDown{Maximum=100});tip.SetToolTip(min,"最低评分，0 包含未评分");
   var sort=put(bar,new Tick{Text="按评分"});
   var state=label(g,"正在读取绘境与 ComfyUI 的本地记录…");
   var body=grid(g,new float[]{47,53},new float[]{100});
   var cards=grid(body,new float[]{1,1},new float[]{1,1,1});
   var side=grid(body,new float[]{100},new float[]{62,-45,38});
   var pic=put(side,new PictureBox{SizeMode=PictureBoxSizeMode.Zoom});var switcher=grid(side,new float[]{1,1,1,1},new float[]{100});
   var meta=box(side,true);meta.ReadOnly=true;
   var bottom=grid(g,new float[]{12,12,19,17,19,21},new float[]{100});
   List<D> all=new List<D>();D current=null;int page=0;string indexDir=null;
   Func<D,double> score=a=>{double n;return double.TryParse(get(a,"score"),System.Globalization.NumberStyles.Any,System.Globalization.CultureInfo.InvariantCulture,out n)?n:-1;};
   var star=btn(bottom,"上一页",()=>{});var forward=btn(bottom,"下一页",()=>{});var toggle=btn(bottom,"收藏 / 取消",()=>{});
   var reveal=btn(bottom,"打开目录",()=>{});var reuse=btn(bottom,"复用参数",()=>{},true);var bind=btn(bottom,"加入角色标准图",()=>{});
   Action<string> display=path=>{if(File.Exists(path))photo(pic,path);else state.Text="该阶段图片不可用";};
   Action<D> select=a=>{current=a;var path=get(a,"file");display(path);toggle.Text=stars10.Contains(path)?"取消收藏":"收藏";
    meta.Text=get(a,"time")+"    "+get(a,"stage")+"    "+get(a,"alias")+"    "+get(a,"score")+"\r\n"+path+"\r\n"+replayInfo19(a);};
   foreach(var n in new[]{"原图","底图","放大","成品"})btn(switcher,n,()=>{if(current==null)return;var path=get(current,"file");if(n=="成品"&&get(current,"stage")=="ComfyUI"){display(path);return;}
    if((get(current,"stage")=="底图"||get(current,"stage")=="细修")&&(n=="放大"||n=="成品")&&get(current,n=="成品"?"final10":"up10")==""){
     string key=n=="成品"?"成品":"放大";
     var target=all.FirstOrDefault(x=>get(x,"stage")==key&&get(x,"draft")==path);
     display(target==null?"":get(target,"file"));return;
    }
    display(n=="放大"&&get(current,"up10")!=""?get(current,"up10"):n=="成品"&&get(current,"final10")!=""?get(current,"final10"):n=="原图"?get(current,"origin"):n=="底图"?get(current,"draft"):Path.Combine(Path.GetDirectoryName(path),n=="放大"?"up.png":"final.png"));});
   Action draw=()=>{
    var terms=query.Text.ToLowerInvariant().Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries);
    var q=all.Where(x=>(!fav.Checked||stars10.Contains(get(x,"file")))&&(min.Value==0||score(x)>=(int)min.Value)&&(stage.SelectedIndex==0||stage.Text==get(x,"stage"))&&terms.All(t=>string.Join(" ",x.Values).ToLowerInvariant().Contains(t)));
    var results=(sort.Checked?q.OrderByDescending(score):q).ToList();
    page=Math.Max(0,Math.Min(page,(results.Count-1)/6));state.Text=results.Count+" 张    ·    第 "+(page+1)+" 页    ·    搜索角色、日期、底模或提示词，数字框设置最低评分";
    cards.SuspendLayout();while(cards.Controls.Count>0)cards.Controls[0].Dispose();
    current=null;photo(pic,"");meta.Clear();
    foreach(var a in results.Skip(page*6).Take(6)){
     var card=grid(cards,new float[]{100},new float[]{100,-34});var image=put(card,new PictureBox{SizeMode=PictureBoxSizeMode.Zoom,Cursor=Cursors.Hand});photo(image,get(a,"file"));image.Disposed+=(o,e)=>photo(image,"");image.Click+=(o,e)=>select(a);
     btn(card,(stars10.Contains(get(a,"file"))?"★ ":"")+get(a,"stage")+"  "+get(a,"alias")+" "+get(a,"score"),()=>select(a));
     if(current==null)select(a);
    }cards.ResumeLayout();
   };
   EventHandler filter=(o,e)=>{page=0;draw();};query.TextChanged+=filter;stage.SelectedIndexChanged+=filter;min.ValueChanged+=filter;fav.CheckedChanged+=filter;sort.CheckedChanged+=filter;
   star.Click+=(o,e)=>{page--;draw();};forward.Click+=(o,e)=>{page++;draw();};
   toggle.Click+=(o,e)=>{if(current==null)return;try{var a=current;string path=get(a,"file");if(!stars10.Remove(path))stars10.Add(path);write10(fav10,stars10.ToArray());learnFrom10(all);draw();if(!fav.Checked||stars10.Contains(path))select(a);render();}catch(Exception ex){MessageBox.Show(w,ex.Message);}};
   reveal.Click+=(o,e)=>{if(current!=null)Process.Start("explorer.exe","/select,\""+get(current,"file")+"\"");};
   reuse.Click+=(o,e)=>{if(current==null)return;try{if(!confirmReplay19(w,current))return;replay=true;w.Close();}catch(Exception ex){MessageBox.Show(w,ex.Message);}};
   bind.Click+=(o,e)=>{if(current==null)return;try{if(modelFile==""||name=="")throw new Exception("先载入需要绑定的目标角色");var a=profile83(modelFile);string file=get(current,"file");if(a.Skip(4).Count()>=3)throw new Exception("标准图已满，请在角色档案调整");if(MessageBox.Show(w,"加入 "+name+" 的标准图？","标准图",MessageBoxButtons.OKCancel)==DialogResult.OK){store83(modelFile,a.Take(4).Concat(a.Skip(4).Concat(new[]{file}).Distinct()).ToArray());state.Text="已绑定到 "+name;}}catch(Exception ex){MessageBox.Show(w,ex.Message);}};
   w.Shown+=async(o,e)=>{try{indexDir=new7(Path.Combine(dir,"indices"));var cfg=new D{{"mode","catalog"},{"library",root7},{"includeOutput",!adult24}};
    int code=await Task.Run(()=>execute7(indexDir,cfg,s=>{}));if(w.IsDisposed)return;if(code!=0)throw new Exception("读取作品失败 · "+indexDir);
    all=File.ReadLines(Path.Combine(indexDir,"index.jsonl")).Select(s=>J().Deserialize<D>(s)).ToList();draw();
   }catch(Exception ex){if(!w.IsDisposed)state.Text=ex.Message;}};
   w.FormClosing+=(o,e)=>{if(indexDir!=null&&Directory.Exists(indexDir))try{File.WriteAllText(Path.Combine(indexDir,"stop"),"");}catch{}};
   w.ShowDialog(this);photo(pic,"");
   if(indexDir!=null){try{File.Delete(Path.Combine(indexDir,"index.jsonl"));}catch{}}
  }if(replay)drawing7(false);
 }
}

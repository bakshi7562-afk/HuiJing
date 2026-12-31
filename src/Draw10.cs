using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using System.Diagnostics;
using System.Threading.Tasks;
using D=System.Collections.Generic.Dictionary<string,object>;
partial class Studio{
static string root7=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures),"Huijing");
static string new7(string parent){
 string dir=Path.Combine(parent,DateTime.Now.ToString("yyyyMMdd_HHmmss_")+Guid.NewGuid().ToString("N").Substring(0,6));Directory.CreateDirectory(dir);return dir;
}
static int execute7(string dir,D data,Action<string> log){
 bool scoring=(string)data["mode"]=="judge";string file=Path.Combine(dir,scoring?"judge8.py":"local7.py"),job=Path.Combine(dir,"job.json");
 using(var r=typeof(Studio).Assembly.GetManifestResourceStream(scoring?"judge8":"local7"))
 using(var f=File.Create(file))r.CopyTo(f);
 using(var r=typeof(Studio).Assembly.GetManifestResourceStream("score13"))
  using(var f=File.Create(Path.Combine(dir,"score13.py")))r.CopyTo(f);
 module14(dir);
 if(!scoring){resource18(dir,"stability22");resource18(dir,"selective29");resource18(dir,"style35");resource18(dir,"plus");}
 if(data.ContainsKey("wai27"))resource18(dir,"multipass27");
 if((string)data["mode"]=="catalog")resource18(dir,"history81");
 if(data.ContainsKey("zones15"))resource18(dir,"quick18");
 if(data.ContainsKey("direct18"))resource18(dir,"engine18");
 File.WriteAllText(job,J().Serialize(data),Encoding.UTF8);
 if((string)data["mode"]=="auto")using(var src=typeof(Studio).Assembly.GetManifestResourceStream("judge8"))using(var f=File.Create(Path.Combine(dir,"judge10.py")))src.CopyTo(f);
 var start=new ProcessStartInfo(python20,"-I -B -X utf8 \""+file+"\" \""+job+"\""){WorkingDirectory=dir,UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true,StandardOutputEncoding=Encoding.UTF8,StandardErrorEncoding=Encoding.UTF8};
 process20(start);
 if(scoring||data.ContainsKey("direct18"))localEnv18(start);
 using(var p=Process.Start(start)){
 var err=p.StandardError.ReadToEndAsync();
 using(var trace=new StreamWriter(Path.Combine(dir,"run.log"),false,Encoding.UTF8)){
 trace.AutoFlush=true;string line;
 while((line=p.StandardOutput.ReadLine())!=null){trace.WriteLine(line);log(line);}
 p.WaitForExit();if(err.Result!=""){trace.WriteLine(err.Result);log(err.Result);}
 return p.ExitCode;}
 }
}
void drawing7(bool test,bool shortcut53=false){
 using(var w=new Form{Text="绘境   ·   本地绘图     1.0.6",Font=Font,BackColor=bg,Width=px(1260),Height=px(825),StartPosition=FormStartPosition.CenterScreen}){
 var area=Screen.FromControl(this).WorkingArea;w.Size=new Size(Math.Min(area.Width,w.Width),Math.Min(area.Height,w.Height));
 var host=grid(w,new float[]{-356,100},new float[]{100});
 var left=grid(host,new float[]{100},new float[]{-38,-44,-43,-43,-43,-43,-43,-43,-43,-43,-43,-43,-45,-46,100});
 var heading=grid(left,new float[]{34,33,33},new float[]{100});
 label(heading,name==""?"使用当前提示词":"角色  "+name);
 var rt17=new D(regions18);
 var areas17=btn(heading,rt17.Count>0?"分区词 · "+rt17.Count:"分区词",()=>{});
 areas17.Click+=(o,e)=>{regional17(w,rt17);areas17.Text=rt17.Count>0?"分区词 · "+rt17.Count:"分区词";};
 var applyRC10=btn(heading,"同步方案",()=>{},true);
 Func<string,TableLayoutPanel> row=t=>{var r=grid(left,new float[]{-120,100},new float[]{100});label(r,t);return r;};
 Func<string,string[],int,ComboBox> combo=(s,items,n)=>{var c=put(row(s),new SoftCombo{DropDownStyle=ComboBoxStyle.DropDownList});c.Items.AddRange(items);c.SelectedIndex=n;return c;};
 var presets=grid(left,new float[]{34,33,33},new float[]{100});
 var service=combo("服务",new[]{"自动连接或启动","仅连接 8188","离线直绘 · SDXL"},1);
 tip.SetToolTip(service,"直绘只使用本机 ComfyUI 内置节点，无需启动 8188。支持 SDXL 草图、轮廓和特写分区。");
 var ck=put(row("底模"),new SoftCombo{DropDownStyle=ComboBoxStyle.DropDownList,DropDownWidth=px(450)});
 string folder=Path.Combine(home,@"models\checkpoints");
 if(Directory.Exists(folder))foreach(var path in Directory.EnumerateFiles(folder,"*.safetensors",SearchOption.AllDirectories))ck.Items.Add(path.Substring(folder.Length+1));
 string wai=waiRC10;
 if(!ck.Items.Contains(wai))ck.Items.Insert(0,wai);ck.Items.Insert(0,turbo4);ck.SelectedItem=wai;
 var dim=combo("底图尺寸",sizesRC10,test?0:size20(0));
 var can=combo("结构控制",new[]{"关闭","轻  0.25","中  0.45","强  0.65","姿势  0.70","姿势 + 轻轮廓","深度  0.55","风格  IP-Adapter","分区轮廓 · 换角","特写分区 · SDXL"},0);
 bool zoneRC=zoneDefault22();
 int suggestRC=ready15()?9:zoneRC?8:advice6()+1;
 if(refs!="")can.Items[suggestRC]=can.Items[suggestRC]+"  推荐";
 Func<string,int,int,int,NumericUpDown> num=(s,min,max,v)=>put(row(s),new NumericUpDown{Minimum=min,Maximum=max,Value=v});
 var count=num("候选数量",1,16,1);var steps=num("底图步数",1,100,30);
 var cfg=num("底图 CFG",1,20,4);cfg.DecimalPlaces=1;cfg.Increment=0.5m;
 var den=num("原降噪 %",1,100,23);tip.SetToolTip(den,"沿用主界面时的降噪。点击细化后可选择独立画风和降噪，或直接用此值。");
 var sd=box(row("起始种子"));sd.Text=seed;
 var actions=grid(left,new float[]{31,31,38},new float[]{100});
 var skeleton=btn(actions,"看骨架",()=>{});var check=btn(actions,"检测模型",()=>{});var make=btn(actions,"生成候选图",()=>{},true);
 Action syncRC=()=>{skeleton.Text=can.SelectedIndex>=8?"看分区":"看骨架";};
 can.SelectedIndexChanged+=(o,e)=>syncRC();syncRC();
 var more=grid(left,new float[]{30,25,45},new float[]{100});
 var setUp=btn(more,"放大模型",()=>{});
 setUp.Click+=(o,e)=>{upDialog17(w);hintFor17(setUp);};hintFor17(setUp);
 var enlarge=btn(more,"仅放大",()=>{});var finish=btn(more,"放大 + KREA2",()=>{},true);
 var swapMenu=grid(left,new float[]{32,32,36},new float[]{100});
 var resume=btn(swapMenu,"仅 KREA2",()=>{});
 tip.SetToolTip(finish,"先选画风和保护范围，再放大并细化。");tip.SetToolTip(resume,"为所选图选择画风，原尺寸细化。");
 if(mask84!=""&&ref84!=sourceImage)mask84=source84="";
 if(!test&&mask84!=""&&restore10=="")count.Value=1;
 var fix=btn(swapMenu,"手脸细修",()=>{});
 var edit=btn(swapMenu,mask84==""?"原图换角":"改蒙版",()=>{},true);
 tip.SetToolTip(edit,"原图作为底片，只重绘红色区域。支持自动选人、保留双手和导入蒙版。");
 var hintRow=grid(left,new float[]{100},postSeed19()==""?new float[]{-41,100}:new float[]{-40,-34,100});
 var rankRow=grid(hintRow,new float[]{43,57},new float[]{100});
 var lastRank=btn(rankRow,"最近评分",()=>{});
 var adjust=put(rankRow,new Tick{Text="重试加强轮廓",Checked=autoFace14(),Enabled=autoFace14()});
 tip.SetToolTip(adjust,"只在自动队列已有重试额度内，面部核对偏差明确时，将 SDXL 普通轮廓或特写分区加强一档，至多 0.65。");lastRank.Enabled=false;string report10="";
 Tick separate19=null;
 if(postSeed19()!=""){
  separate19=put(hintRow,new Tick{Text="细化用 "+postSeed19(),Checked=true});
  tip.SetToolTip(separate19,"仅本窗口。取消勾选可改用当前种子，永久修改请回到原文直通。");
 }
 var hint=box(hintRow,true);hint.ReadOnly=true;hint.Text="选图后点「放大 + KREA2」或「仅 KREA2」选择画风与保护区，也可在 WAI 加采后细化。";
 var normalItems=can.Items.Cast<object>().ToArray();string normalHint=hint.Text;
 Func<bool> turbo=()=>ck.Text==turbo4;
 Func<int> control=()=>turbo()?new[]{0,4,9}[can.SelectedIndex]:can.SelectedIndex==9?10:can.SelectedIndex;
 Action baseChanged=()=>{
  bool k=turbo();can.Items.Clear();can.Items.AddRange(k?new object[]{"自由创作","姿势 · KREA2","参考编辑 · KREA2"}:normalItems);
  var basic22=defaults22(k);
  can.SelectedIndex=basic22[2]=="10"?9:int.Parse(basic22[2],invRC10);
  steps.Value=int.Parse(basic22[4],invRC10);cfg.Value=decimal.Parse(basic22[5],invRC10);
  hint.Text=k?"KREA2 Turbo · Euler / simple，LoRA 仅用 Model 权重。CFG 1 时负向通常不生效。参考编辑会额外载入 general_edit，姿势使用 KREA2 专用控制。":normalHint;
 };
 ck.SelectedIndexChanged+=(o,e)=>baseChanged();

 Func<string> snapshot=()=>J().Serialize(new[]{ck.Text,dim.Text,control().ToString(),count.Value.ToString("0"),steps.Value.ToString("0"),cfg.Value.ToString(System.Globalization.CultureInfo.InvariantCulture),den.Value.ToString("0"),sd.Text.Trim()==""?"随机":sd.Text.Trim()});
 Action<string> restore=raw=>{
 var a=checkedRC10(raw);
 if(a==null||a.Length!=8||!ck.Items.Contains(a[0])||!dim.Items.Contains(a[1]))throw new Exception("预设缺少底模或尺寸不兼容");
 int ci=int.Parse(a[2]),cnt=int.Parse(a[3]),st=int.Parse(a[4]),dn=int.Parse(a[6]);decimal cf=decimal.Parse(a[5],System.Globalization.CultureInfo.InvariantCulture);
 ck.SelectedItem=a[0];dim.SelectedItem=a[1];can.SelectedIndex=turbo()?Array.IndexOf(new[]{0,4,9},ci):ci==10?9:ci;count.Value=cnt;steps.Value=st;cfg.Value=cf;den.Value=dn;sd.Text=a[7];};
 if(!test){try{
  var par53=parametersRC10();
  if(!shortcut53||par53[0]!=turbo4)restore(J().Serialize(par53));
  if(shortcut53&&fixed26()){
   dim.SelectedIndex=fit53(source84);can.SelectedIndex=3;count.Value=1;service.SelectedIndex=2;
  }
 }catch(Exception ex){MessageBox.Show(ex.Message+"。已暂停打开绘图页，请检查模型，或在任务参数中切换底模类型重置预设。");return;}}
 Action sync26=()=>{
  if(!fixed26()||turbo())return;
  if(can.SelectedIndex<1||can.SelectedIndex>3)can.SelectedIndex=3;
  if(preferDirect18)service.SelectedIndex=2;
 };
 sync26();
 edit.Click+=(o,e)=>{
  string previousMask=mask84;
  edit84(w,!turbo());render();edit.Text=mask84==""?"原图换角":"改蒙版";
  if(fixed26()){
   sync26();
   if(previousMask==""){can.SelectedIndex=3;count.Value=1;den.Value=16;if(pose53)dim.SelectedIndex=fit53(source84);}
   hint.Text=(pose53&&priority28()?"动作优先 · "+guideHair53(hairOwner28==modelFile?hair28:0)+"\r\n":priority28()?"角色优先 · "+hairNames28[hair28]+(group28?" · "+variant28().label():"")+"\r\n":"")+"原图换角已开启 · 只重绘选区 "+redraw26+"%。蒙版外在底图、放大和 KREA2 细化后均还原。";
  }else if(previousMask!="")hint.Text="已切换换角设置，请核对结构控制。";
 };
 Action serviceHint18=()=>{
  if(service.SelectedIndex==2){
   hint.Text="离线直绘使用本机 ComfyUI 内置节点，支持 SDXL 一采和 WAI 二采、三采。支持原图换角、轮廓和特写分区。放大、KREA2、姿势与自动队列请切换到 8188。";
   check.Text="直绘检查";
  }else{
   check.Text="检测模型";
   hint.Text=turbo()?"KREA2 Turbo · Euler / simple，LoRA 仅使用 Model 权重。":normalHint;
  }
 };
 service.SelectedIndexChanged+=(o,e)=>serviceHint18();
 ck.SelectedIndexChanged+=(o,e)=>{if(service.SelectedIndex==2)serviceHint18();};
 if(!test&&!quickStart10&&preferDirect18&&!turbo()&&mask84==""&&(control()<=3||control()==10))service.SelectedIndex=2;
 applyRC10.Click+=(o,e)=>{try{
  compatible4(turbo());syncRC10(snapshot());regions18=new D(rt17);preferDirect18=service.SelectedIndex==2;render();
  hint.Text="已同步到当前方案和 DeepSeek 任务。保存方案即可保留。"+Environment.NewLine+ck.Text+"  ·  "+dim.Text+"  ·  "+count.Value+" 张";
 }catch(Exception ex){MessageBox.Show(w,ex.Message);}};
 tip.SetToolTip(applyRC10,"同步到主界面、DeepSeek 任务和待保存方案，不提交出图。生成候选图或入队时也会同步。");
 tip.SetToolTip(btn(presets,"单图试跑",()=>{count.Value=1;hint.Text="数量已改为 1。保留当前步数、CFG、种子和细化降噪。";}),"只将候选数设为 1，其他参数保持不变。");
 btn(presets,"存预设",()=>{try{using(var d=new SaveFileDialog{Filter="绘境绘图预设|*.hjdraw",FileName=(turbo()?"KREA2-":"SDXL-")+DateTime.Now.ToString("MMdd-HHmm")})if(d.ShowDialog(w)==DialogResult.OK)File.WriteAllText(d.FileName,snapshot(),Encoding.UTF8);}catch(Exception ex){MessageBox.Show(ex.Message);}});
 btn(presets,"读预设",()=>{try{using(var d=new OpenFileDialog{Filter="绘境绘图预设|*.hjdraw"})if(d.ShowDialog(w)==DialogResult.OK)restore(File.ReadAllText(d.FileName));}catch(Exception ex){MessageBox.Show(ex.Message);}});

 var right=grid(host,new float[]{100},new float[]{-46,63,-42,37,-27,-40,-76});
 var top=grid(right,new float[]{14,14,16,16,12,14,14},new float[]{100});
 var open=btn(top,"导入图片",()=>{});var recent=btn(top,"最近出图",()=>{});var pathBtn=btn(top,"打开任务目录",()=>{});var stop=btn(top,"停止后续任务",()=>{});stop.Enabled=false;
 var view=put(right,new PictureBox{SizeMode=PictureBoxSizeMode.Zoom});var inspector16=grid(right,new float[]{30,22,16,16,16},new float[]{100});
 var current=label(inspector16,"生成后点击下方缩略图");
 var pass27=btn(inspector16,"WAI 二/三采",()=>{},true);
 tip.SetToolTip(pass27,"先选中一张候选图，再用 WAI V17 进行二采、三采，可继续用 KREA2 细化。每轮单独保存。");
 var align16=btn(inspector16,"特写对齐",()=>{});
 tip.SetToolTip(align16,"仅调整当前画幅和结构控制，保留种子、模型、提示词和步数。不会提交出图。");
 var wipe16=btn(inspector16,"原图对照",()=>{});
 var pin16=btn(inspector16,"复用种子",()=>{});
 wipe16.Enabled=pin16.Enabled=false;
 tip.SetToolTip(wipe16,"左右滑动，可用滚轮放大。也可双击上方大图。");
 tip.SetToolTip(pin16,"只将这张图在 ComfyUI 实际使用的种子填到左侧，不改提示词和模型。");
 var thumbs=flow(right);thumbs.WrapContents=false;thumbs.FlowDirection=FlowDirection.LeftToRight;
 var list=new ListBox();
 var meter=put(right,new SoftMeter());
 
 var status7=label(right,shortDevice20());tip.SetToolTip(status7,"只连接本机。任务保存在图片目录下的 Huijing 文件夹。");
 var trace=box(right,true);trace.ReadOnly=true;
 string dir=root7,chosen="";bool busy=false;
 align16.Click+=(sender,e)=>{
  if(busy)return;
  if(turbo()){status7.Text="特写分区需要 SDXL，请先切换底模和适配的 LoRA";return;}
  if(!ready15()){status7.Text="请先应用面部特写，核对双眼、下巴、手数与单手框，并关闭换角蒙版";return;}
  dim.SelectedIndex=size20(bestSize14());can.SelectedIndex=9;
  status7.Text="已选特写分区 · "+dim.Text+"。建议先看分区，再单图试跑";
 };
 Action compare16=()=>{
  if(busy||chosen=="")return;
  try{wipeDialog16(w,mask84!=""?source84:sourceImage,chosen);}catch(Exception ex){status7.Text=ex.Message;}
 };
 wipe16.Click+=(o,e)=>compare16();
 view.DoubleClick+=(o,e)=>compare16();
 pin16.Click+=(o,e)=>{
  if(busy)return;
  string actual=savedSeed16(chosen);
  if(actual==""){status7.Text="未找到本图对应的单个采样种子";return;}
  if(separate19!=null)separate19.Checked=false;sd.Text=actual;status7.Text="已填入种子 "+actual+"，未修改其他参数";
 };
 Action<string> log=s=>{
 if(s.StartsWith("STEP ")){
 var parts=s.Split(' ');int step=int.Parse(parts[1]),total=int.Parse(parts[2]);
 meter.Value=total<=0?0:(int)Math.Max(0,Math.Min(100,100.0*step/total));
 if(total>0)status7.Text="采样   "+step+" / "+total+" 步     "+meter.Value+"%    ·    当前阶段";
 return;}
 trace.AppendText(s+"\r\n");status7.Text=s;};
 if(!test&&fixed26()&&pose53&&priority28()){
  photo(view,source84);
  current.Text="换角原图 · 核对后生成";
  if(feature54>0){
   var id54=featureSet54(feature54>=2);
   log("角色特征 · "+id54.note+" · "+(id54.add.Count==0?"沿用现有词":String.Join(", ",id54.add))+
    (feature54==3?(focus56?(accent56?" · 精细定位与配饰复原":" · 精细定位"):" · 已选本地立绘"):feature54==2&&id54.crest!=""?(id54.crest=="hat"?" · 白帽定位":" · 双角定位"):""));
  }
  log("已载入换角原图 · "+guideHair53(hairOwner28==modelFile?hair28:0)+" · "+(shadow29&&!side51?"投影允许修改墙面":"红区外保留原图"));
  hint.Text="动作优先 · 红区重绘 "+redraw26+"%。点击「生成候选图」，出图后用「原图对照」比较。";
 }
 if(!test&&turbo())log("KREA2 Turbo · 仅加载 Model 权重，首轮 Euler / simple");
 if(!test&&sourceImage!=""&&appliedKey11==""&&mask84=="")log("旧方案没有原图校验记录，使用结构控制前请重新选择并应用参考图。");
 if(!test&&smart&&refs!=""){
  can.SelectedIndexChanged+=(o,e)=>{if(can.SelectedIndex==8)log("点看分区核对手和道具。大尾巴、翅膀或帽檐仍可能带入，必要时用局部换角涂掉。");};
  if(can.SelectedIndex==8)log("点看分区核对手和道具。大尾巴、翅膀或帽檐仍可能带入，必要时用局部换角涂掉。");
  if(!turbo()&&can.SelectedIndex==2&&autoStill25())log("静物构图 · 中轮廓 0.45 保留物件摆放。只想使用提示词时，可将「结构控制」切换为「关闭」。");
  if(autoFace14()){
   Action zoneInfo=()=>{if(can.SelectedIndex==9)log("特写分区 · 点看分区核对范围。薄荷绿保留手，蓝色保留外景，金色引导脸部，紫色重绘发饰等。");};
   can.SelectedIndexChanged+=(o,e)=>zoneInfo();zoneInfo();
   log("面部核对 · "+measureLabel14(marks14));
   if(redraw18(marks14).Length>0)log("手绘重绘区 "+redraw18(marks14).Length+" 个 · 亮紫区域减弱旧轮廓，点看分区检查范围。");
   if(regions16(marks14).Length>0)log("原图保留区 "+regions16(marks14).Length+" 个 · 特写分区底图启用，放大和细化可继承红区。");
   if(!turbo()&&can.SelectedIndex==0)log("预设关闭了结构控制，建议手动选中轮廓 0.45。");
   if(!turbo()&&can.SelectedIndex==2)log("已选中轮廓 0.45 · 可能带入原发型。手动候选不自动重画，自动队列按设置重试。");
  }
  var auditRC=new System.Collections.Generic.List<string>();correctRC(refEn,auditRC);
  foreach(var msg in auditRC.Distinct())log("参考核对 · "+msg);
  if(mask84!="")log(fixed26()?"原图换角 · 保留原图构图，重绘 "+redraw26+"% · 已启用选区外还原":"局部换角已开启 · 蒙版外保留原图，点编辑查看选区");
  else if(can.SelectedIndex==0&&File.Exists(sourceImage))log(turbo()?"自由创作只使用文字。想保留原图构图，可选参考编辑。":"当前只用提示词重画。若需保留原柜台、手势或背景，请开启局部换角");
 }
 list.SelectedIndexChanged+=(o,e)=>{
 if(list.SelectedIndex<0)return;
 try{var file=(string)list.SelectedItem;
 using(var image=load16(file)){var copy16=new Bitmap(image);if(view.Image!=null)view.Image.Dispose();view.Image=copy16;chosen=file;string seed16=savedSeed16(file);
 wipe16.Enabled=true;pin16.Enabled=seed16!="";
 current.Text="  "+Path.GetFileName(file)+"   ·   "+image.Width+" × "+image.Height+(seed16==""?"":"   ·   "+seed16);
 tip.SetToolTip(current,file+"\r\n"+(seed16==""?"未读取到采样种子":"种子 "+seed16));}}
 catch(Exception ex){chosen="";wipe16.Enabled=pin16.Enabled=false;if(view.Image!=null){view.Image.Dispose();view.Image=null;}current.Text="图片读取失败";log(ex.Message);}
 };
  var cards=new System.Collections.Generic.Dictionary<string,Button>(StringComparer.OrdinalIgnoreCase);
 Action<string> insert=f=>{
 if(cards.ContainsKey(f))return;
 try{
 int h=Math.Max(40,Math.Min(px(100),thumbs.ClientSize.Height-SystemInformation.HorizontalScrollBarHeight-px(46)));
 int ww=(int)(h*1.78);var thumb=new Bitmap(ww,h);
 using(var src=Image.FromFile(f))using(var graphics=Graphics.FromImage(thumb)){
 orient16(src);graphics.Clear(bg);double scale=Math.Min((double)ww/src.Width,(double)h/src.Height);
 int tw=Math.Max(1,(int)(scale*src.Width)),th=Math.Max(1,(int)(scale*src.Height));
 graphics.DrawImage(src,(ww-tw)/2,(h-th)/2,tw,th);}
 var b=new Button{Image=thumb,Width=ww+px(14),Height=h+px(32),Text=Path.GetFileNameWithoutExtension(f),TextImageRelation=TextImageRelation.ImageAboveText,AutoEllipsis=true,FlatStyle=FlatStyle.Flat,ForeColor=Color.WhiteSmoke,BackColor=panel,Cursor=Cursors.Hand,UseMnemonic=false};
 b.Click+=(o,e)=>list.SelectedItem=f;b.Disposed+=(o,e)=>thumb.Dispose();cards[f]=b;thumbs.Controls.Add(b);list.Items.Add(f);
 }catch(Exception ex){log("读取缩略图失败  "+ex.Message);}
 };
 list.SelectedIndexChanged+=(o,e)=>{foreach(var pair in cards)pair.Value.BackColor=pair.Key==chosen?accent:panel;if(cards.ContainsKey(chosen))thumbs.ScrollControlIntoView(cards[chosen]);};
 Action<string> show=f=>{insert(f);if(cards.ContainsKey(f))list.SelectedItem=f;};

 var stepMenu=new ContextMenuStrip();
 stepMenu.Items.Add("对比上一阶段",null,(o,e)=>{try{var prior=prior43(chosen);if(prior=="")throw new IOException("找不到上一阶段底图");wipeDialog16(w,prior,chosen);}catch(Exception ex){log(ex.Message);}});
 stepMenu.Items.Add("回到上一阶段继续 · 保留成图",null,(o,e)=>{if(busy)return;try{var prior=prior43(chosen);if(prior!="")show(prior);else log("找不到上一阶段底图");}catch(Exception ex){log(ex.Message);}});
 pass27.ContextMenuStrip=stepMenu;w.FormClosed+=(o,e)=>stepMenu.Dispose();
 tip.SetToolTip(pass27,"左键设置二采或三采。右键对比或切回上一步。");
 var archive48=new ContextMenuStrip();archive48.Items.Add("按日期或阶段查找历史作品",null,(o,e)=>{if(!busy)try{history48(w,show);}catch(Exception ex){log(ex.Message);}});
 recent.ContextMenuStrip=archive48;w.FormClosed+=(o,e)=>archive48.Dispose();tip.SetToolTip(recent,"左键载入最近作品，右键打开历史检索。");
 recent.Click+=(o,e)=>{
 try{
 if(!Directory.Exists(root7)){log("尚无历史任务");return;}
 var files=Directory.GetDirectories(root7).OrderByDescending(s=>s).Take(60).SelectMany(s=>Directory.GetFiles(s,"*.png")).Where(s=>!Path.GetFileName(s).StartsWith("HJ7_")&&!rx(Path.GetFileName(s),@"^(pose|edge|delta|auto|allowed31|after31|before31)\.png$")).OrderByDescending(s=>File.GetLastWriteTimeUtc(s)).Take(40).ToArray();
 foreach(var f in files)if(!list.Items.Contains(f))insert(f);
 if(files.Length>0)list.SelectedItem=files[0];log("最近出图  "+files.Length+" 张   ·   点击细化选择画风和保护范围");
 }catch(Exception ex){log(ex.Message);}};
 var rank8=btn(top,"AI 评估",()=>{},true);
 var auto10=btn(top,"自动队列",()=>{},true);
 var lab=btn(top,"还原台",()=>{
 if(busy)return;
 try{
 string labSrc=mask84!=""?source84:sourceImage,labMask="";
 if(File.Exists(chosen)){
  var swapFolder50=Path.Combine(Path.GetDirectoryName(chosen),"swap84");var keep=Path.Combine(swapFolder50,"mask.png");
  var original=Path.Combine(swapFolder50,"base.png");
  if(File.Exists(keep)&&File.Exists(original)&&File.Exists(Path.Combine(swapFolder50,Path.GetFileName(chosen)+".ok"))){
   using(var stencil50=load16(keep))if(view.Image!=null&&view.Image.Size==stencil50.Size){labSrc=original;labMask=keep;}
  }
 }
 lab37(w,labSrc,chosen,labMask,show);
 }catch(Exception ex){log(ex.Message);}
 });
 tip.SetToolTip(lab,"对比参考图和当前底图，查看边缘、保护区与差异热图。");
 Action<string> results8=reportFolder=>{
 var report=Path.Combine(reportFolder,"report.txt");
 if(!File.Exists(report)){log("未生成评估报告，请查看任务日志");return;}
 var rows=J().Deserialize<D[]>(File.ReadAllText(Path.Combine(reportFolder,"scores.json")));
 using(var result=new Form{Text="候选图排名  /  点击列表对比，手动确定选图",Width=px(1090),Height=px(715),BackColor=bg,Font=Font,StartPosition=FormStartPosition.CenterParent}){
 var layout=grid(result,new float[]{35,65},new float[]{100});
 var l=grid(layout,new float[]{100},new float[]{-45,100,-50});
 label(l,"本组优先列出达标图片，均可手选");
 var names8=put(l,new ListBox{HorizontalScrollbar=true,IntegralHeight=false});
 var r=grid(layout,new float[]{100},new float[]{54,46,-48});
 var pic=put(r,new PictureBox{SizeMode=PictureBoxSizeMode.Zoom});
 var details=box(r,true);details.ReadOnly=true;
 var txt=File.ReadAllText(report);
 var blocks=txt.Replace("\r","").Split(new[]{"\n\n"},StringSplitOptions.None);
 var controls=grid(r,new float[]{29,22,26,23},new float[]{100});
 var overlay=put(controls,new Tick{Text="显示手部框",Checked=false});
 tip.SetToolTip(overlay,"绿色为视觉模型的手部估计，金色为独立手部检测。空白表示缺少手框。");
 overlay.CheckedChanged+=(o,e)=>pic.Invalidate();
 pic.Paint+=(o,e)=>{
  if(!overlay.Checked||pic.Image==null||names8.SelectedIndex<0)return;
  var row15=rows[names8.SelectedIndex];
  var rect15=fit15(pic.ClientSize,pic.Image.Size);
  Action<int[],Color> outline15=(v,c)=>{
   if(v==null)return;
   using(var border15=new Pen(c,2))e.Graphics.DrawRectangle(border15,rect15.Left+rect15.Width*v[0]/1000,rect15.Top+rect15.Height*v[1]/1000,rect15.Width*(v[2]-v[0])/1000,rect15.Height*(v[3]-v[1])/1000);
  };
  object raw15;if(row15.TryGetValue("observed14",out raw15))outline15(box15(raw15 as D),mint);
  if(!row15.TryGetValue("detect15",out raw15))return;
  var detected15=raw15 as D;
  if(detected15==null||!detected15.TryGetValue("boxes",out raw15)||!(raw15 is System.Collections.IList))return;
  foreach(var obj15 in (System.Collections.IList)raw15){
   var proposal15=obj15 as D;
   if(proposal15!=null&&proposal15.ContainsKey("rect"))outline15(box15(new D{{"hand15",proposal15["rect"]}}),Color.Gold);
  }
 };
 btn(controls,"原图对照",()=>{
  if(names8.SelectedIndex<0)return;
  try{var config=J().Deserialize<D>(File.ReadAllText(Path.Combine(reportFolder,"job.json")));
   wipeDialog16(result,get(config,"reference"),get(rows[names8.SelectedIndex],"file"));
  }catch(Exception ex){details.AppendText(Environment.NewLine+ex.Message);}
 });
 btn(controls,"完整报告",()=>Process.Start("notepad.exe","\""+report+"\""));
 btn(controls,"保留原选图",()=>result.Close());
 foreach(var a in rows)names8.Items.Add((a.ContainsKey("eligible")?((bool)a["eligible"]? "达标 · ":get(a,"decision19")=="待核对"?"待核对 · ":"手选 · "):"")+(a.ContainsKey("score")&&a["score"]!=null?a["score"].ToString()+" 分":"未排名")+"   "+Path.GetFileName((string)a["file"]));
 names8.SelectedIndexChanged+=(o,e)=>{
 int index=names8.SelectedIndex;if(index<0)return;
 if(pic.Image!=null){pic.Image.Dispose();pic.Image=null;}
 details.Text=(blocks.Length>index+1?blocks[index+1]:txt).Replace("\n","\r\n");
 try{pic.Image=load16((string)rows[index]["file"]);}catch(Exception ex){details.AppendText(ex.Message);}
 };
 btn(l,"使用这张图",()=>{if(names8.SelectedIndex>=0&&pic.Image!=null){show((string)rows[names8.SelectedIndex]["file"]);result.Close();}},true);
 if(rows.Length>0)names8.SelectedIndex=0;
 if(test){result.Opacity=0;result.ShowInTaskbar=false;result.Shown+=(a,b)=>{File.WriteAllText(Path.Combine(reportFolder,"rankui.log"),names8.Items.Count+" "+(pic.Image!=null)+" "+details.Text.Length);result.Close();};}result.ShowDialog(w);if(pic.Image!=null)pic.Image.Dispose();
 }};
 lastRank.Click+=(o,e)=>{try{if(!busy&&File.Exists(Path.Combine(report10,"scores.json")))results8(report10);}catch(Exception ex){log(ex.Message);}};
 rank8.Click+=async(o,e)=>{
 if(busy)return;
 if(cards.Count==0){log("请先导入图片或生成候选图");return;}
 using(var pick=new Form{Text="本地评估   /   Qwen3-VL",Font=Font,Width=px(875),Height=px(675),StartPosition=FormStartPosition.CenterParent,BackColor=bg}){
 var layout=grid(pick,new float[]{100},new float[]{-39,-44,-40,-66,-40,100,-45,-50});
 label(layout,"构图参考图   ·   可更换或清空。缺少参考图时只评估角色、肢体、整洁度。");
 var h=grid(layout,new float[]{65,22,13},new float[]{100});
 var rf=box(h);rf.Text=mask84!=""?source84:File.Exists(sourceImage)?sourceImage:"";
 btn(h,"另选参考图",()=>{using(var dlg=new OpenFileDialog{Filter="参考图|*.png;*.jpg;*.jpeg;*.webp;*.bmp"})if(dlg.ShowDialog(pick)==DialogResult.OK)rf.Text=dlg.FileName;});
 btn(h,"清空",()=>rf.Clear());
 label(layout,"新角色可见特征   ·   角色档案有标准图时优先对照标准图");
 var features=box(layout,true);features.Text=roleEvidence21();
 label(layout,"选择 1 至 16 张候选图   ·   默认只勾选当前图。单击条目切换。");
 var choices=put(layout,new CheckedListBox{CheckOnClick=true,HorizontalScrollbar=true,IntegralHeight=false});
 foreach(string f in list.Items)choices.Items.Add(f,f==chosen);
 label(layout,"本地运行，建议预留 5.7 GB 显存。高级绘图服务若占用显存，可先释放模型。");
 var actions8=grid(layout,new float[]{25,25,50},new float[]{100});
 btn(actions8,"同目录底图",()=>{for(int z=0;z<choices.Items.Count;z++){
 string f=(string)choices.Items[z];choices.SetItemChecked(z,Path.GetDirectoryName(f)==Path.GetDirectoryName(chosen)&&Path.GetFileName(f).StartsWith("draft_"));}});
 btn(actions8,"清空勾选",()=>{for(int z=0;z<choices.Items.Count;z++)choices.SetItemChecked(z,false);});
 btn(actions8,"开始本地评估",()=>{
 if(choices.CheckedItems.Count<1||choices.CheckedItems.Count>16){MessageBox.Show("请选择 1 至 16 张图片");return;}
 if(rf.Text.Trim()!=""&&!File.Exists(rf.Text.Trim())){MessageBox.Show("参考图路径无效");return;}
 if(choices.CheckedItems.Cast<string>().Any(f=>string.Equals(f,rf.Text.Trim(),StringComparison.OrdinalIgnoreCase))){MessageBox.Show("请从候选中取消参考原图");return;}
 pick.DialogResult=DialogResult.OK;},true);
 if(pick.ShowDialog(w)!=DialogResult.OK)return;
 string[] files=choices.CheckedItems.Cast<string>().ToArray();
 try{
 var data=new D{{"mode","judge"},{"standards",standards10(modelFile)},{"reference",rf.Text.Trim()},{"role",features.Text.Trim()},{"files",files}};applyGates13(data);data["name10"]=name;data["inspect14"]=smart&&guard14&&rf.Text.Trim()!=sourceImage;attach14(data,false);
 dir=new7(root7);busy=true;rank8.Enabled=false;stop.Enabled=true;left.Enabled=false;open.Enabled=false;recent.Enabled=false;rank8.Enabled=false;meter.Value=0;
 log("正在加载本地视觉模型 …");
 var updates=new Progress<string>(s=>{if(w.IsDisposed)return;log(s);if(s.StartsWith("评估 ")){int n;if(int.TryParse(s.Split(' ')[1],out n))meter.Value=100*(n-1)/files.Length;}});
 int code=await Task.Run(()=>execute7(dir,data,s=>((IProgress<string>)updates).Report(s)));
 if(code==0){meter.Value=100;lastRank.Enabled=true;report10=dir;log("评估报告已保存到任务目录");results8(dir);}
 else log("评估未完成，请查看上方日志。");
 }catch(Exception ex){log(ex.Message);}
 finally{busy=false;rank8.Enabled=true;stop.Enabled=false;left.Enabled=true;open.Enabled=true;recent.Enabled=true;}
 }};



 open.Click+=(o,e)=>{using(var d=new OpenFileDialog{Filter="图片|*.png;*.jpg;*.jpeg;*.bmp",Multiselect=true})if(d.ShowDialog()==DialogResult.OK)foreach(var f in d.FileNames)show(f);};
 pathBtn.Click+=(o,e)=>{Directory.CreateDirectory(dir);Process.Start("explorer.exe","\""+dir+"\"");};
 stop.Click+=(o,e)=>{if(busy){File.WriteAllText(Path.Combine(dir,"stop"),"");log(service.SelectedIndex==2?"已请求停止直绘，将在下一节点或采样步停止。":"当前评估完成后停止，外部绘图服务已接收的任务不受影响。");}};
 w.FormClosing+=(o,e)=>{if(busy){e.Cancel=true;log("请等待任务结束或点击停止后续任务");}};
 bool cancel10=false;
 stop.Click+=(o,e)=>cancel10=true;
 var elapsed10=new Stopwatch();var clock10=new System.Windows.Forms.Timer{Interval=1000};
 clock10.Tick+=(o,e)=>{if(!busy){elapsed10.Reset();w.Text="绘境   ·   本地绘图     1.0.6";return;}
 elapsed10.Start();double seconds=elapsed10.Elapsed.TotalSeconds;w.Text="绘境   ·   已用 "+(int)seconds+" 秒"+(meter.Value>0&&meter.Value<100?"   ·   粗估剩余 "+(int)(seconds*(100-meter.Value)/meter.Value)+" 秒":"");};
 clock10.Start();w.FormClosed+=(o,e)=>clock10.Dispose();
 Func<Task> drain10=async ()=>{
 if(busy||jobs10.Count==0)return;
 cancel10=false;busy=true;left.Enabled=open.Enabled=recent.Enabled=rank8.Enabled=auto10.Enabled=false;stop.Enabled=true;
 try{
 while(jobs10.Count>0&&!cancel10){
  var item=jobs10[0];guardRC10(item);
  var attempt22=confirmedJob22(item,w);
  if(attempt22==null){log("未重复提交，原任务仍在队列中。");break;}
  dir=new7(root7);string where=dir;meter.Value=0;log("队列剩余 "+jobs10.Count+" 项 · "+describe10(item));
  var progress=new Progress<string>(s=>{if(w.IsDisposed)return;if(s.StartsWith("RANK10 ")){report10=Path.Combine(root7,Path.GetFileName(s.Substring(7)));lastRank.Enabled=true;return;}if(s.StartsWith("FILE ")){string file=Path.GetFullPath(Path.Combine(root7,s.Substring(5)));if(file.StartsWith(root7+@"\",StringComparison.OrdinalIgnoreCase))show(file);}else log(s);});
  int code=await Task.Run(()=>execute7(where,attempt22,s=>((IProgress<string>)progress).Report(s)));
  if(code!=0){
   string stateFile=Path.Combine(where,"progress.json");
   if(File.Exists(stateFile)){
    var checkpoint=J().Deserialize<D>(File.ReadAllText(stateFile));
    log(get(checkpoint,"stage"));
    if(checkpoint.ContainsKey("pending")||checkpoint.ContainsKey("selected")||checkpoint.ContainsKey("partial20")||checkpoint.ContainsKey("uncertain22")||
       new[]{"draft0","draft1","draft2","wai","final"}.Any(x=>File.Exists(Path.Combine(where+"_"+x,"inflight22.json"))))item["resume10"]=where;
    if(checkpoint.ContainsKey("memory20"))log("显存不足。请释放其他模型后续跑。降低分辨率需另建任务。");
   }
   try{
    string snap20=Path.Combine(where,"paused.hjqueue");
    saveQueue16(snap20,jobs10);
    log("队列已暂停并保存到当前任务目录的 paused.hjqueue，可用读取队列恢复。");
   }catch(Exception err20){log("队列已暂停，自动保存失败，请手动保存。"+err20.Message);}
   break;
  }
  jobs10.RemoveAt(0);meter.Value=100;log("本项已完成 · "+Path.GetFileName(where));
 }
 }catch(Exception ex){log(ex.Message);}
 finally{busy=false;left.Enabled=open.Enabled=recent.Enabled=rank8.Enabled=auto10.Enabled=true;stop.Enabled=false;}
 };
 List<D> offline51=null;
 D style47=null;int noise47=0;bool batch47=false,firstPrompt47=true;
 Func<string,Task> run=async mode=>{
 if(busy)return;
 try{
 bool multi27=mode=="wai27",repairing=mode=="repair15";
 D plan27=null;
 string after27="none";int fine27=(int)den.Value;
 if(multi27){
  if(chosen==""||view.Image==null)throw new InvalidDataException("请先生成一张候选图，或选择需要继续采样的图片。");
  validate27(defaults27(false),ck.Text,false);compatible4(false);
  if(positive().Trim()=="")throw new InvalidDataException("请先在主界面加载目标角色或填写正向提示词。");
  plan27=dialog27(w,lastWai27,chosen,service.SelectedIndex==2,(int)den.Value,(v,d)=>{after27=v;fine27=d;});
  if(plan27==null)return;
  lastWai27=new D(plan27);
 }
 if(mode=="auto"&&queueWai27!=null)validate27(queueWai27,ck.Text,true);
 D repair=null;
 if(repairing){
  if(chosen==""||view.Image==null)throw new Exception("请先选择候选或导入底图。");
  if(turbo())throw new Exception("手脸细修请切换到 SDXL 底模。");
  compatible4(false);
  if(positive()=="")throw new Exception("请先载入角色或填写提示词。");
  repair=repairDialog15(w,view.Image);if(repair==null)return;
  if(get(repair,"action").EndsWith("17")&&service.SelectedIndex!=1)throw new Exception("Impact 自动细修需先将服务切到「仅连接 8188」。");
 }
 if(fixed26()&&(mode=="draft"||mode=="check"||mode=="auto"))guard26(true,turbo(),control());
 if(service.SelectedIndex==2&&!multi27)directGuard18(mode,control(),turbo(),mask84!=""&&!fixed26());
 bool first=mode=="draft"||mode=="check"||mode=="auto";
 if(first){
  compatible4(turbo());
  if(name!=""&&detect4()==""){
   var inferred=family4(modelFile);
   if(!test&&inferred!=""&&inferred!=(turbo()?"KREA2":"SDXL")&&MessageBox.Show(w,"模型没有声明底模。文件名提示 "+inferred+"，当前选择 "+ck.Text+"。仍按当前设置继续吗？","核对 LoRA",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
   log("LoRA 未声明明确底模，请核对兼容性 · "+ck.Text);
  }
  if(turbo()&&mask84!=""&&control()==9)throw new Exception("参考编辑和局部换角请只选一种。使用局部蒙版时选择自由创作或姿势。");
 }
 if(first&&control()!=10&&(regions16(marks14).Length>0||redraw18(marks14).Length>0)&&mode!="check"&&
    MessageBox.Show(w,"已标注保留或重绘范围，当前模式不会使用。继续按当前设置生成吗？","核对保留区",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
 if(first&&control()==10&&!ready15())throw new Exception("特写分区需要面部定位和相符的可见手数。请先解析参考图，在面部核对确认画面方位和单手框，或改用中轮廓。");
 if(first&&positive()==""&&mode!="check")throw new Exception("请返回主界面添加提示词");
 if(!first&&chosen=="")throw new Exception("请先选择底图或导入图片");
 if(first&&mask84==""&&(can.SelectedIndex>0||mode=="auto")){
  if(!test&&sourceImage!=""&&appliedKey11=="")throw new IOException("旧方案缺少原图校验，请重新选择并应用参考图。");
  requireSource11(sourceImage,appliedKey11);
 }
 if(first&&(can.SelectedIndex>0||mask84!="")&&!File.Exists(mask84!=""?source84:sourceImage))throw new Exception("使用轮廓控制前请应用参考图");
 ulong n;if(sd.Text.Trim()=="随机"||sd.Text.Trim()=="")n=BitConverter.ToUInt64(Guid.NewGuid().ToByteArray(),0)%9007199254740991UL;
 else if(!ulong.TryParse(sd.Text.Trim(),System.Globalization.NumberStyles.None,invRC10,out n))throw new Exception("种子需要填写随机或非负整数");
 if(multi27){
  string stageSeed=savedSeed16(chosen);
  if(stageSeed!="")n=ulong.Parse(stageSeed,invRC10);
  log("从 "+Path.GetFileName(chosen)+" 开始 · "+caption27(plan27)+" · "+(stageSeed!=""?"原图种子 ":"当前种子 ")+n);
 }
 var wh=dim.Text.Split('×');int width=int.Parse(wh[0]),height=int.Parse(wh[1]);
 var data=new D();
 if(repairing){data["repair15"]=repair;width=view.Image.Width;height=view.Image.Height;}
 if(first||repairing||multi27){
 if(turbo()){
  data["turbo4"]=true;data["graph"]=graph4(width,height,control(),(int)steps.Value,cfg.Value,n);
  data["pose83"]=control()==4?"krea":"";data["edit4"]=control()==9;
 }else{
 var graph7=J().Deserialize<D>(graph("ref.png",new[]{0.0,0.25,0.45,0.65,0.0,0.25,0.55,0.0,0.64,0.48}[can.SelectedIndex],width,height,n));
 Func<string,D> input=k=>(D)((D)graph7[k])["inputs"];
 input("1")["ckpt_name"]=ck.Text;input("11")["steps"]=(int)steps.Value;input("11")["cfg"]=cfg.Value;
 data["graph"]=graph7;data["pose83"]=can.SelectedIndex==5?"both":can.SelectedIndex==4?"pose":"";}
 }else{
 double scale=2560.0/Math.Max(view.Image.Width,view.Image.Height);
 width=Math.Max(16,16*(int)Math.Round(scale*view.Image.Width/16));height=Math.Max(16,16*(int)Math.Round(scale*view.Image.Height/16));
 if(mode=="resume"&&(view.Image.Width%16!=0||view.Image.Height%16!=0))throw new Exception("仅 KREA2 需宽高为 16 的倍数，可改用「放大 + KREA2」");
 }
 data["mode"]=mode;data["seed"]=n;data["count"]=(int)count.Value;data["canny"]=can.SelectedIndex>0&&can.SelectedIndex!=7;data["external"]=service.SelectedIndex!=0;
 if(service.SelectedIndex==2)data["direct18"]=true;
 if(separate19!=null&&separate19.Checked&&postSeed19()!=""){
  data["postSeed19"]=postSeed19();
  if(mode=="final"||mode=="resume")data["seed"]=ulong.Parse(postSeed19(),invRC10);
 }
 data["detail"]=krea();data["neg"]=refineNeg61();data["denoise"]=den.Value/100m;
 data["width"]=width;data["height"]=height;data["source"]=first?(mask84!=""?source84:sourceImage):chosen;
 if(first&&mask84!=""){
  if(mode!="check"&&string.IsNullOrEmpty(modelFile))throw new Exception("局部换角请先载入目标角色 LoRA");
  requireSource11(source84,maskKey19);data["mask84"]=mask84;stamp26(data);
 }
 data["adaptive"]=first&&can.SelectedIndex==8;data["depth10"]=first&&can.SelectedIndex==6;data["adapter10"]=first&&can.SelectedIndex==7;
 if(first&&(can.SelectedIndex==6||can.SelectedIndex==7)&&service.SelectedIndex!=1)throw new Exception("扩展控制仅使用已开启的本机 8188 服务");
 var drawPreset=snapshot();
 bool chooseStyle35=mode=="final"||mode=="resume"||multi27&&(after27=="krea"||after27=="upkrea")||mode=="auto"&&finish10;
 if(multi27)data["denoise"]=fine27/100m;
 if(!test&&chooseStyle35){
  if(batch47&&style47!=null)apply35(data,style47,noise47);
  else{
   if(!dialog35(w,data,chosen,view.Image,mode=="auto",multi27))return;
   if(batch47){style47=(D)data["style35"];noise47=(int)Math.Round(100m*(decimal)data["denoise"]);}
  }
  var actual35=checkedRC10(drawPreset);
  actual35[6]=Math.Round(100m*(decimal)data["denoise"]).ToString(invRC10);
  drawPreset=J().Serialize(actual35);
  var selected35=(D)data["style35"];log("KREA2 · "+get(selected35,"name")+" · 降噪 "+actual35[6]+"%");
 }
 if(offline51==null&&!test&&service.SelectedIndex==0&&(!batch47||firstPrompt47)&&MessageBox.Show(w,"8188 不可用时将启动本机 ComfyUI，使用独立目录并在任务结束后关闭。第三方组件可能产生诊断流量。继续吗？","启动选项",MessageBoxButtons.OKCancel)!=DialogResult.OK)return;
 if(offline51!=null){
  if(rt17.Count>0)throw new InvalidDataException("请先清空分区提示词。同图快测仅使用原图换角。");
  if(mode!="draft"||!fixed26()||turbo()||!data.ContainsKey("mask84")||!((D)data["graph"]).ContainsKey("2"))throw new InvalidDataException("同图快测需要 SDXL、角色模型和原图换角。");
  data["external"]=false;data["direct18"]=true;data["count"]=1;
  data.Remove("mask84");data.Remove("source");offline51.Add(data);return;
 }
 enrich10(data,drawPreset,rt17);
 if(multi27)assign27(data,plan27,ck.Text,after27,false);
 if(mode=="auto"&&queueWai27!=null)assign27(data,queueWai27,ck.Text,"none",true);
 if(first)attach14(data,adjust.Checked);
 if(first&&control()==10){enable15(data);bind17(data,rt17);}
 if(first&&control()!=10&&rt17.Count>0)throw new Exception("本次有分区提示词。请选择「特写分区 · SDXL」或清空分区词后再继续。");
 if(repairing&&(bool)repair["reference"]){
  if(string.Equals(chosen,sourceImage,StringComparison.OrdinalIgnoreCase))throw new Exception("参考图和当前底图相同，请改用普通去手。");
  requireSource11(sourceImage,appliedKey11);
 }
 if(repairing){data["canny"]=(bool)repair["reference"];data["pose83"]="";data["count"]=repair["count"];}
 if(mode=="auto"){
  if(name!=""&&get(data,"role").Trim()==""&&((string[])data["standards"]).Length==0)
   throw new Exception("请在角色档案补充可见特征或标准图，再加入自动队列。也可以手动生成候选图。");
  guardMask19(data);
  var files=((string[])data["standards"]).Concat(new[]{modelFile,get(data,"reference")});
  data["filesRC10"]=stampsRC10(files);
  var imageKey=sourceKey9(get(data,"reference"));
  if(imageKey!="")data["refKey11"]=imageKey;
 }
 if(!test&&!batch47&&first&&mode!="check"){syncRC10(drawPreset);regions18=new D(rt17);preferDirect18=service.SelectedIndex==2;render();}
 if(mode=="auto"){if(jobs10.Count>=128)throw new InvalidDataException("单个暂停队列最多保存 128 项，请分批处理。");jobs10.Add(data);log("已加入队列 · "+describe10(data));return;}
 if(test){File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,(turbo()?"offline_k"+control()+"_":"offline_")+mode+".json"),J().Serialize(data));return;}
 dir=new7(root7);
 busy=true;left.Enabled=false;stop.Enabled=true;open.Enabled=false;recent.Enabled=false;rank8.Enabled=false;meter.Value=0;
 log(data.ContainsKey("direct18")?"正在加载本机 ComfyUI 节点 …":"正在连接本地 ComfyUI …");
 var currentDir=dir;var progress=new Progress<string>(s=>{if(w.IsDisposed)return;if(s.StartsWith("FILE "))show(Path.Combine(currentDir,s.Substring(5)));else log(s);});
 int code=await Task.Run(()=>execute7(dir,data,s=>((IProgress<string>)progress).Report(s)));
 if(code!=0){
 string file5=Path.Combine(dir,"run.log");
 string last5=File.Exists(file5)?File.ReadLines(file5,Encoding.UTF8).LastOrDefault(t=>!String.IsNullOrWhiteSpace(t)):"";
 log(String.IsNullOrWhiteSpace(last5)?"未完成 · "+file5:last5);
 tip.SetToolTip(status7,last5+"\r\n"+file5);
 }
 else {meter.Value=100;log((File.Exists(Path.Combine(dir,"fallback.txt"))?"完成 · 已改用中轮廓 0.45 · ":"完成   ·   ")+Path.GetFileName(dir));}
 }catch(Exception ex){log(ex.Message);}
 finally{busy=false;left.Enabled=true;stop.Enabled=false;open.Enabled=true;recent.Enabled=true;rank8.Enabled=true;list.Enabled=true;}
 };
 fix.Click+=async(o,e)=>await run("repair15");
 skeleton.Click+=async(o,e)=>{
  if(busy)return;
  if(!File.Exists(mask84!=""?source84:sourceImage)){MessageBox.Show(w,"请先应用参考图。");return;}
  try{
   var wh=dim.Text.Split('×');var data83=new D{{"adaptive",can.SelectedIndex==8},{"pad84",mask84!=""},{"mode","skeleton"},{"source",mask84!=""?source84:sourceImage},{"width",int.Parse(wh[0])},{"height",int.Parse(wh[1])}};
   if(control()==10){
    if(mask84!="")throw new Exception("请先关闭局部换角，再使用特写分区。");
    data83["canny"]=true;data83["reference"]=sourceImage;data83["role"]=active;
    data83["graph"]=J().Deserialize<D>(graph("ref.png",.48,(int)data83["width"],(int)data83["height"],1));
    attach14(data83,false);enable15(data83);bind17(data83,rt17);
   }
   dir=new7(root7);busy=true;left.Enabled=false;rank8.Enabled=false;stop.Enabled=false;
   var msg=new Progress<string>(s=>{if(!w.IsDisposed)log(s);});log("结构预览 · 本地 CPU，无需连接绘图服务");
   int exit83=await Task.Run(()=>execute7(dir,data83,s=>((IProgress<string>)msg).Report(s)));
   if(exit83==0&&!w.IsDisposed){
    using(var preview83=new Form{Text=control()==10?"特写分区预览 · 绿 手部 / 蓝 外景 / 金 面部 / 紫 角色重绘 / 红 原图保留":can.SelectedIndex==8?"分区轮廓预览 · 检查手指和道具是否完整，头部应较暗":"姿势预览  ·  核对肩、肘、腕与手指，缺失时可切换为轮廓控制",BackColor=bg,StartPosition=FormStartPosition.CenterParent,Size=w.Size}){
     var pair=grid(preview83,new float[]{50,50},new float[]{100});
     var orig=put(pair,new PictureBox{SizeMode=PictureBoxSizeMode.Zoom});
     var pose=put(pair,new PictureBox{SizeMode=PictureBoxSizeMode.Zoom});
     photo(orig,mask84!=""?Path.Combine(dir,"swap84","preview.png"):sourceImage);photo(pose,control()==10?Path.Combine(dir,"zones15","preview.png"):Path.Combine(dir,can.SelectedIndex==8?"edges.png":"pose.png"));
     preview83.ShowDialog(w);photo(orig,"");photo(pose,"");
    }
   }
  }catch(Exception ex){log(ex.Message);}
  finally{busy=false;if(!w.IsDisposed){left.Enabled=true;rank8.Enabled=true;}}
 };
 auto10.Click+=async(o,e)=>{if(busy)return;int n=queue10(w);if(n==0)return;
 try{
  if(n==5){
  string previousSeed51=sd.Text;var reset51=backup47();
  try{
   if(!fixed26()||turbo()||locked19.Count!=0)throw new InvalidDataException("请启用 SDXL 原图换角并解锁整段提示词。");
   var selected51=select47(w,true);if(selected51==null)return;
   if(sd.Text.Trim()=="随机"||sd.Text.Trim()=="")sd.Text=(BitConverter.ToUInt64(Guid.NewGuid().ToByteArray(),0)%9007199254740991UL).ToString(invRC10);
   offline51=new List<D>();batch47=true;
   foreach(var pair51 in selected51){
    reset51();setRole47(pair51.Key,pair51.Value);int prior51=offline51.Count;
    await run("draft");if(offline51.Count==prior51)throw new InvalidDataException("快测准备中止，未提交该批次。");
   }
   var group51=new D{{"mode","series51"},{"direct18",true},{"tasks51",offline51.ToArray()},{"source",source84},{"mask84",mask84}};
   reset51();sd.Text=previousSeed51;offline51=null;batch47=false;
   dir=new7(root7);string where51=dir;busy=true;left.Enabled=open.Enabled=recent.Enabled=rank8.Enabled=auto10.Enabled=false;stop.Enabled=true;meter.Value=0;
   var progress51=new Progress<string>(v=>{if(w.IsDisposed)return;if(v.StartsWith("FILE ")){show(Path.Combine(where51,v.Substring(5)));meter.Value=Math.Min(100,meter.Value+100/selected51.Count);}else log(v);});
   int exit51=await Task.Run(()=>execute7(where51,group51,v=>((IProgress<string>)progress51).Report(v)));
   if(exit51==0){meter.Value=100;log("同图快测完成 · "+selected51.Count+" 个角色");}
   else log("快测已停止。已完成图片和批次记录保留在当前目录。");
  }catch(Exception ex){log(ex.Message);}
  finally{
   reset51();sd.Text=previousSeed51;offline51=null;batch47=false;
   busy=false;left.Enabled=open.Enabled=recent.Enabled=rank8.Enabled=auto10.Enabled=true;stop.Enabled=false;
  }
  return;
 }
 if(n==4){
  int start47=jobs10.Count;var reset47=backup47();string lastSeed=sd.Text;
  try{
   if(locked19.Count!=0)throw new InvalidDataException("多角色任务需要解锁原角色整段提示词。");
   var selected=select47(w);if(selected==null)return;
   batch47=true;style47=null;firstPrompt47=true;
   if(sd.Text.Trim()=="随机"||sd.Text.Trim()=="")sd.Text=(BitConverter.ToUInt64(Guid.NewGuid().ToByteArray(),0)%9007199254740991UL).ToString(invRC10);
   foreach(var entry47 in selected){
    reset47();setRole47(entry47.Key,entry47.Value);int prior=jobs10.Count;
    await run("auto");if(jobs10.Count==prior)throw new InvalidDataException("已取消批量添加。原队列保持不变。");
    firstPrompt47=false;
   }
  }catch(Exception ex){if(jobs10.Count>start47)jobs10.RemoveRange(start47,jobs10.Count-start47);log(ex.Message);return;}
  finally{reset47();batch47=false;style47=null;sd.Text=lastSeed;}
  await drain10();return;
 }
 int before=jobs10.Count;if(n==1||n==3){await run("auto");if(jobs10.Count==before)return;}
  if(n==2||n==3)await drain10();
 }finally{free10=false;foreach(var queued22 in jobs10)queued22["release10"]=false;}};
 pass27.Click+=async(o,e)=>await run("wai27");
 check.Click+=async(o,e)=>await run("check");make.Click+=async(o,e)=>await run("draft");
 enlarge.Click+=async(o,e)=>await run("up");finish.Click+=async(o,e)=>await run("final");resume.Click+=async(o,e)=>await run("resume");
 if(quickStart10&&!test){
  quickStart10=false;count.Value=4;can.SelectedIndex=quickControl10;dim.SelectedIndex=quickSize10;
  w.Shown+=async(o,e)=>{
   int prior16=jobs10.Count;
   if(prior16>0&&MessageBox.Show(w,"当前已有 "+prior16+" 个排队任务。继续会连同本次设置按顺序运行，是否继续？","核对队列",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
   await run("auto");if(jobs10.Count==prior16+1)await drain10();
  };
 }
 if(test)w.Shown+=async(o,e)=>{
 role="";protectedWords="";name="";custom.Text="night sky, moon";sd.Text="31415";count.Value=2;
 await run("draft");can.SelectedIndex=2;sourceImage=Application.ExecutablePath;await run("check");
 var sdPreset=snapshot();ck.SelectedItem=turbo4;
 if(steps.Value!=8||cfg.Value!=1||can.Items.Count!=3)throw new Exception("KREA2 defaults");
 foreach(int id in new[]{0,1,2}){
  can.SelectedIndex=id;var kPreset=snapshot();restore(sdPreset);restore(kPreset);
  if(!turbo()||can.SelectedIndex!=id)throw new Exception("KREA2 preset");
  await run("draft");
 }
 restore(sdPreset);
 using(var bm=new Bitmap(256,144)){var f=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"demo7.png");bm.Save(f,System.Drawing.Imaging.ImageFormat.Png);show(f);}
 await run("final");await run("resume");await run("up");
 var home8=AppDomain.CurrentDomain.BaseDirectory;
 var ui8=Path.Combine(home8,"testview8");Directory.CreateDirectory(ui8);
 File.WriteAllText(Path.Combine(ui8,"scores.json"),J().Serialize(new[]{new{score=80.5,file=chosen}}));
 File.WriteAllText(Path.Combine(ui8,"report.txt"),"test\n\npreview");
 results8(ui8);var saved=snapshot();count.Value=7;restore(saved);log("STEP 3 10");
 if(count.Value!=2||thumbs.Controls.Count!=1||meter.Value!=30||chosen=="")throw new Exception("gallery test");
 File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"pass72.log"),"PASS gallery / preset / progress");
 File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"ui7.log"),ck.Text+" "+dim.Text+" "+count.Value+" "+view.Width+" "+view.Height+" "+resume.Height);w.Close();};
 if(test){w.Opacity=0;w.ShowInTaskbar=false;}w.ShowDialog(this);if(view.Image!=null)view.Image.Dispose();list.Dispose();
 }}
}



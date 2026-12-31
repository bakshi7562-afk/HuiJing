using System;
using System.Linq;
using System.IO;
using System.Windows.Forms;
using System.Drawing;
using System.Collections.Generic;
using System.Threading.Tasks;
using D=System.Collections.Generic.Dictionary<string,object>;

partial class Studio{
 static int[] box35(Point a,Point b,Rectangle fit,int mode){
  if(!fit.Contains(a)||Math.Abs(a.X-b.X)<4||Math.Abs(a.Y-b.Y)<4)return null;
  Func<int,int,int,int> scale=(v,start,n)=>Math.Min(10000,Math.Max(0,(int)Math.Round(10000.0*(v-start)/n)));
  return new[]{mode,scale(Math.Min(a.X,b.X),fit.Left,fit.Width),scale(Math.Min(a.Y,b.Y),fit.Top,fit.Height),
    scale(Math.Max(a.X,b.X),fit.Left,fit.Width),scale(Math.Max(a.Y,b.Y),fit.Top,fit.Height)};
 }
 static Rectangle rect35(int[] a,Rectangle r){
  return Rectangle.FromLTRB(r.Left+r.Width*a[1]/10000,r.Top+r.Height*a[2]/10000,r.Left+r.Width*a[3]/10000,r.Top+r.Height*a[4]/10000);
 }
 static string label35(int mode){return mode==-2?"原样保留":mode==-1?"主画风":styles35[mode];}
 static void draw35(Graphics g,Rectangle bounds,int[] box,Font font,bool preview=false){
  if(box==null)return;
  var target=rect35(box,bounds);
  Color color=box[0]==-2?Color.LightPink:box[0]==-1?Color.Aquamarine:Color.Orange;
  using(var brush=new SolidBrush(Color.FromArgb(43,color)))
  using(var pen=new Pen(color,2))
  using(var tag=new SolidBrush(Color.FromArgb(223,22,29,34)))
  using(var text=new SolidBrush(color)){
   if(!preview||box[0]==-2)g.FillRectangle(brush,target);
   g.DrawRectangle(pen,target);
   string name=label35(box[0]);var size=g.MeasureString(name,font);
   float y=Math.Max(bounds.Top,target.Top-size.Height),x=Math.Max(bounds.Left,Math.Min(target.Left,bounds.Right-size.Width-5));
   g.FillRectangle(tag,x,y,size.Width+5,size.Height);g.DrawString(name,font,text,x+2,y);
  }
 }
 bool dialog35(Form parent,D job,string path,Image picture,bool queue,bool afterWai,bool test=false){
  // Source-specific marks are intentionally scoped to this invocation.
  bool locked=locked19.ContainsKey("detail");
  int saved=(int)Math.Round(Convert.ToDouble(job["denoise"])*100);
  string sourceHash=queue?"":sha27(path);
  using(var win=new Form{Text="KREA2  ·  细化方向与区域保护",Font=Font,BackColor=bg,MinimumSize=new Size(px(890),px(590)),
   Size=new Size(Math.Min(px(1160),Screen.FromControl(parent).WorkingArea.Width),Math.Min(px(728),Screen.FromControl(parent).WorkingArea.Height)),
   StartPosition=FormStartPosition.CenterParent}){
   var panel35=grid(win,new float[]{100},new float[]{-45,100,-56,-52});
   var title=label(panel35,queue?"自动队列  /  对入选图重新识别人脸与背景，任务之间独立保存。":
     Path.GetFileName(path)+"   /   "+(afterWai?"以当前底图定位，按加采结果重新识别。":"以所选成图为准。")+
     (protected27(path)?" 已继承原保护区。":"")+"   细化不重复加载角色 LoRA。");
   tip.SetToolTip(title,title.Text);
   var body=grid(panel35,new float[]{56,44},new float[]{100});
   var left=grid(body,new float[]{100},new float[]{-44,100,-45,-53});
   var tools=grid(left,new float[]{49,24,27},new float[]{100});
   var mode=put(tools,new SoftCombo{DropDownStyle=ComboBoxStyle.DropDownList,DropDownWidth=px(250)});
   mode.Items.Add("保护框 · 文字 / 小物件");mode.Items.Add("主画风 · 加入细化区");
   foreach(string n in styles35.Take(7))mode.Items.Add("局部 · "+n);
   mode.SelectedIndex=0;
   var undo=btn(tools,"撤销框选",()=>{});
   var clear=btn(tools,"清空",()=>{});
   var canvas=put(left,new PictureBox{SizeMode=PictureBoxSizeMode.Zoom,Image=queue?null:picture,Cursor=queue?Cursors.Default:Cursors.Cross});
   var bottom=grid(left,new float[]{52,48},new float[]{100});
   var only=put(bottom,new Tick{Text="仅细化框内",Checked=false});
   var preview=btn(bottom,"预览保护范围",()=>{});
   var help=label(left,queue?"队列按最终入选图自动检测。如需指定文字保护框或局部画风，请选中成图后单独细化。":
    "左键拖框，右键撤销。粉色保护，绿色主画风，橙色局部画风。");
   tip.SetToolTip(help,help.Text);
   var right=grid(body,new float[]{100},new float[]{-42,-40,-42,-39,-41,-41,-42,-36,100});
   var choose=grid(right,new float[]{32,68},new float[]{100});
   label(choose,"细化方向");
   var kind=put(choose,new SoftCombo{DropDownStyle=ComboBoxStyle.DropDownList,DropDownWidth=px(215)});
   kind.Items.AddRange(styles35);
   kind.SelectedIndex=locked?8:3;kind.Enabled=!locked;
   var info=label(right,"");
   var tune=grid(right,new float[]{32,28,40},new float[]{100});
   label(tune,"降噪 %");
   var noise=put(tune,new NumericUpDown{Minimum=1,Maximum=100,Value=locked?saved:strengths35[3],Increment=1});
   var keepNoise=btn(tune,"用原值 "+saved+"%",()=>{noise.Value=saved;});
   tip.SetToolTip(keepNoise,"恢复主界面或 WAI 加采选项中的细化降噪。每个画风另有试用起点。");
   var brushRow=grid(right,new float[]{40,60},new float[]{100});
   var brush=put(brushRow,new Tick{Text="画风 LoRA",Checked=true});
   var brushInfo=label(brushRow,"");
   tip.SetToolTip(brush,"仅给厚涂和水彩分支加载已安装的本地画风 LoRA。可单独关掉，不加载角色 LoRA。");
   bool preferBrush=true,refreshBrush=false;
   var guards=grid(right,new float[]{36,32,32},new float[]{100});
   var face=put(guards,new Tick{Text="面部保真",Checked=!locked});
   var background=put(guards,new Tick{Text="背景保护",Checked=!locked});
   var cake51=put(guards,new Tick{Text="护蛋糕"});
   tip.SetToolTip(cake51,"适合单人、双手分列、浅色奶油配红色装饰的蛋糕。须有本地脸和手检测。锁定优先于画风框，请先预览，遗漏处用保护框补齐。");
   var second=grid(right,new float[]{33,37,30},new float[]{100});
   var hands=put(second,new Tick{Text="保护手部",Checked=false});
   var ornaments=put(second,new Tick{Text="保护小饰物",Checked=false});
   bool editedGuard=false,editedHands=false,loadingGuard=false;
   tip.SetToolTip(ornaments,"根据密集线条和转角保护小饰物，可能连同附近的水果和图案一起保留。用主画风或局部画风框可重新纳入细化。请先预览。");
   var restore=btn(second,"重置方向",()=>{});
   tip.SetToolTip(face,"以本次输入的人脸区域为准，保留眼睛、嘴角和面部原像素。未识别到脸时停止，不擅自改脸。");
   tip.SetToolTip(background,"只细化自动检出的人物和手动加入的区域，原图换角蒙版或保留区始终优先。");
   tip.SetToolTip(hands,"保护检测到的手部。遮挡、手套、小人偶可能误判，请查看预览或手动画保护框。");
   var extra44=grid(right,new float[]{28,26,23,23},new float[]{100});
   var presets=btn(extra44,"更多画风",()=>{});presets.Enabled=!locked;
   label(extra44,"局部倍率 %");
   var factor=put(extra44,new NumericUpDown{Minimum=50,Maximum=140,Increment=5,Value=100});
   tip.SetToolTip(factor,"仅调整橙色区域独立画风的降噪。100% 使用该画风原值。");
   var save44=btn(extra44,"存预设",()=>{});save44.Enabled=!locked;
   var promptTitle=label(right,"");
   var text=box(right,true);text.MaxLength=1000;text.ScrollBars=ScrollBars.Vertical;
   var status=label(panel35,"");
   var footer=grid(panel35,new float[]{46,20,34},new float[]{100});
   var cost=label(footer,"");
   var cancel=btn(footer,"取消",()=>win.Close());win.CancelButton=cancel;
   var accept=btn(footer,queue?"确认并加入队列":afterWai?"开始加采与细化":"开始细化",()=>{},true);
   var boxes=new List<int[]>();Point? start=null;Point last=Point.Empty;
   bool working=false;Bitmap overlay=null;string custom="";
   Action forget=()=>{if(overlay!=null){canvas.Image=picture;overlay.Dispose();overlay=null;preview.Text="预览保护范围";}canvas.Invalidate();};
   Action describe=()=>{
    int k=kind.SelectedIndex;
    int extra=boxes.Where(a=>a[0]>=0&&a[0]!=k).Select(a=>a[0]).Distinct().Count();
    cost.Text=boxes.Count+" 个框   /   "+(1+extra)+" 轮 KREA2   ·   "+noise.Value+"%";
    string note=locked?"细化原文已锁定，保留锁定内容。":info35[k];
    info.Text=note;tip.SetToolTip(info,note);
    var brushIds=brushIds36(k,boxes);
    var installed=brushIds.Where(available36).ToArray();
    refreshBrush=true;
    brush.Enabled=installed.Length!=0;
    brush.Checked=brush.Enabled&&preferBrush;
    refreshBrush=false;
    brushInfo.Text=brushIds.Length==0?"适用于厚涂 / 水彩":installed.Length==0?"未安装，使用提示词":
       !preferBrush?"已关闭，使用提示词":string.Join(" · ",brushIds.Select(id=>
        (id==2?"厚涂":"水彩")+(installed.Contains(id)?(id==2?" 0.65":" 0.88"):"未安装")));
    tip.SetToolTip(brushInfo,brushIds.Length==0?"主画风和局部画风分别计算。":string.Join("\n",brushIds.Select(id=>
       brushes36[id]+(installed.Contains(id)?(preferBrush?"  已选":"  已关闭"):"  缺失，使用提示词"))));
    if(k!=7)text.Text=k==8?get(job,"detail"):text35(k,"",face.Checked,hands.Checked,background.Checked&&!only.Checked);
    promptTitle.Text=k==7?"自定义画风  ·  最多 1000 字":"细化正向  ·  "+(k==8?"沿用当前提示词":"以本轮图片为准");
    status.Text=extra>0?"每种局部画风将多采样一次，采用对应的推荐降噪。重叠框以后画的为准，保护框始终优先。":
      noise.Value>30?"降噪较高，保护区以外的细节可能改变。请核对眼神、手指与文字。":
      "自动检测有误时可改用手动画框。预览只显示范围，不生成新图。";
    if(k==5)status.Text=face.Checked?"面部保真已开，脸部仍是原画。若要尝试真人化，请取消「面部原画保真」并预览。":
        "允许重画五官。摄影转绘可能改变身份、眼神和手部细节，建议单独保留此候选。";
    if(!queue&&protected27(path))status.Text+=" 原保护区不能被框选解除。";
    tip.SetToolTip(status,status.Text);
    undo.Enabled=clear.Enabled=boxes.Count>0;
   };
   Action change=()=>{forget();describe();};
   Action loadStyle=()=>{
    int k=kind.SelectedIndex;
    loadingGuard=true;
    if(!editedGuard)ornaments.Checked=guard36(k);
    if(!editedHands)hands.Checked=preferHands36(k);
    loadingGuard=false;
    text.ReadOnly=k!=7;
    if(k==7)text.Text=custom;
    noise.Value=k==8?saved:strength36(k,face.Checked);
    change();
   };
   text.TextChanged+=(s,e)=>{if(kind.SelectedIndex==7)custom=text.Text;};
   kind.SelectedIndexChanged+=(s,e)=>loadStyle();
   cake51.CheckedChanged+=(s,e)=>change();
   ornaments.CheckedChanged+=(s,e)=>{if(!loadingGuard){editedGuard=true;change();}};
   brush.CheckedChanged+=(s,e)=>{if(!refreshBrush){preferBrush=brush.Checked;describe();}};
   noise.ValueChanged+=(s,e)=>describe();
   face.CheckedChanged+=(s,e)=>{
    if(kind.SelectedIndex==5&&noise.Value==strength36(5,!face.Checked))noise.Value=strength36(5,face.Checked);
    change();
   };
   hands.CheckedChanged+=(s,e)=>{if(!loadingGuard){editedHands=true;change();}};
   foreach(var c in new[]{background,only})c.CheckedChanged+=(s,e)=>{cake51.Enabled=background.Enabled=ornaments.Enabled=!only.Checked;change();};
   restore.Click+=(s,e)=>{factor.Value=100;preferBrush=true;editedGuard=editedHands=false;kind.SelectedIndex=locked?8:3;face.Checked=background.Checked=!locked;only.Checked=cake51.Checked=false;loadStyle();};
   tools.Enabled=only.Enabled=preview.Enabled=!queue;
   if(locked)while(mode.Items.Count>2)mode.Items.RemoveAt(mode.Items.Count-1);
   undo.Click+=(s,e)=>{if(boxes.Count>0)boxes.RemoveAt(boxes.Count-1);change();};
   clear.Click+=(s,e)=>{boxes.Clear();change();};
   Func<Rectangle> fit=()=>canvas.Image==null?Rectangle.Empty:fit34(canvas.Image.Size,canvas.ClientSize);
   canvas.Paint+=(s,e)=>{
    if(queue){
     TextRenderer.DrawText(e.Graphics,"按入选图自动识别\n\n"+styles35[kind.SelectedIndex],Font,canvas.ClientRectangle,tone(212),
       TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.WordBreak);
     return;
    }
    var r=fit();foreach(var b in boxes)draw35(e.Graphics,r,b,Font,overlay!=null);
    if(start.HasValue)draw35(e.Graphics,r,box35(start.Value,last,r,mode.SelectedIndex-2),Font);
   };
   canvas.MouseDown+=(s,e)=>{
    if(queue||working)return;
    if(e.Button==MouseButtons.Right){undo.PerformClick();return;}
    if(e.Button!=MouseButtons.Left||!fit().Contains(e.Location))return;
    if(boxes.Count>=32){status.Text="最多可标记 32 个区域。";return;}
    start=last=e.Location;canvas.Capture=true;
   };
   canvas.MouseMove+=(s,e)=>{if(start.HasValue){last=e.Location;canvas.Invalidate();}};
   canvas.MouseUp+=(s,e)=>{
    if(!start.HasValue)return;
    var b=box35(start.Value,e.Location,fit(),mode.SelectedIndex-2);
    start=null;canvas.Capture=false;if(b!=null)boxes.Add(b);change();
   };
   canvas.MouseCaptureChanged+=(s,e)=>{if(!canvas.Capture){start=null;canvas.Invalidate();}};
   var menu44=new ContextMenuStrip();win.FormClosed+=(o,e)=>menu44.Dispose();
   presets.Click+=(s,e)=>menu44.Show(presets,new Point(0,presets.Height));
   var names44=new[]{"青墨国风","柔彩粉画","深蓝烫金"};
   for(int i=0;i<names44.Length;i++){
    int id=i;menu44.Items.Add(names44[i],null,(s,e)=>{kind.SelectedIndex=7;text.Text=looks44[id];noise.Value=48;if(id<2&&!editedHands){loadingGuard=true;hands.Checked=true;loadingGuard=false;change();}status.Text=names44[id]+" · 可在自定义文字中微调";});
   }
   menu44.Items.Add("读取预设…",null,(s,e)=>{
    try{using(var f=new OpenFileDialog{Filter="绘境画风|*.json"}){
     if(f.ShowDialog(win)!=DialogResult.OK)return;
     if(new FileInfo(f.FileName).Length>16384)throw new IOException("预设过大");
     var a=validate44(J().Deserialize<string[]>(File.ReadAllText(f.FileName)));
     editedHands=editedGuard=true;preferBrush=a[8]=="1";
     kind.SelectedIndex=int.Parse(a[0]);face.Checked=a[4]=="1";hands.Checked=a[5]=="1";background.Checked=a[6]=="1";ornaments.Checked=a[7]=="1";cake51.Checked=a[9]=="1";
     if(kind.SelectedIndex==7)text.Text=a[3];
     noise.Value=int.Parse(a[1]);factor.Value=int.Parse(a[2]);change();
     status.Text="已读取风格参数。沿用当前图片的选框和区域模式。";
    }}catch(Exception ex){status.Text=ex.Message;}
   });
   save44.Click+=(s,e)=>{
    try{using(var f=new SaveFileDialog{Filter="绘境画风|*.json",DefaultExt="json",FileName="绘境画风.json"}){
     if(kind.SelectedIndex==8)throw new InvalidDataException("沿用主界面会随任务变化，请先选定方向。");
     var a=validate44(new[]{kind.SelectedIndex.ToString(),noise.Value.ToString(),factor.Value.ToString(),kind.SelectedIndex==7?custom:"",face.Checked?"1":"0",hands.Checked?"1":"0",background.Checked?"1":"0",ornaments.Checked?"1":"0",preferBrush?"1":"0",cake51.Checked?"1":"0"});
     if(f.ShowDialog(win)==DialogResult.OK){File.WriteAllText(f.FileName,J().Serialize(a));status.Text="已保存画风和保护开关，不含本图选框。";}
    }}catch(Exception ex){status.Text=ex.Message;}
   };
   Func<D> plan=()=>{var p51=tune44(plan35(kind.SelectedIndex,custom,face.Checked,hands.Checked,background.Checked&&!only.Checked,only.Checked,boxes,brush.Checked,ornaments.Checked),(int)factor.Value);if(cake51.Checked&&!only.Checked)p51["prop51"]=true;return p51;};
   win.FormClosing+=(s,e)=>{if(working)e.Cancel=true;};
   preview.Click+=async(s,e)=>{
    if(queue||working)return;
    if(overlay!=null){change();return;}
    string tmp=null;
    try{
     var q=new D{{"mode","preview35"},{"source",path},{"source35",sourceHash},{"style35",plan()}};
     working=true;body.Enabled=footer.Enabled=false;
     forget();status.Text="正在本机核对人物和保护区域…";
     tmp=new7(Path.GetTempPath());
     string msg="";
     var code=await Task.Run(()=>execute7(tmp,q,t=>{if(t.StartsWith("失败")||msg=="")msg=t;}));
     if(code!=0)throw new InvalidDataException(msg);
     using(var image=new Bitmap(Path.Combine(tmp,"preview.png")))overlay=new Bitmap(image);
     canvas.Image=overlay;preview.Text="返回底图";
     status.Text=File.ReadAllText(Path.Combine(tmp,"note.txt"))+"。绿色为主画风，橙色为局部画风，其余保持原样。";tip.SetToolTip(status,status.Text);
    }catch(Exception err){status.Text=err.Message;tip.SetToolTip(status,status.Text);}
    finally{
     working=false;body.Enabled=footer.Enabled=true;
     if(tmp!=null)try{
      var d=new DirectoryInfo(tmp);
      if(d.Exists&&d.Parent!=null&&d.Parent.FullName.TrimEnd('\\').Equals(Path.GetFullPath(Path.GetTempPath()).TrimEnd('\\'),StringComparison.OrdinalIgnoreCase)
          &&System.Text.RegularExpressions.Regex.IsMatch(d.Name,@"^\d{8}_\d{6}_[a-f0-9]{6}$")&&(d.Attributes&FileAttributes.ReparsePoint)==0)
       d.Delete(true);
     }catch(IOException){}catch(UnauthorizedAccessException){}
    }
   };
   accept.Click+=(s,e)=>{
    if(working)return;
    try{
     var p=plan();
     if(!queue&&sha27(path)!=sourceHash)throw new InvalidDataException("底图已变化，请取消并重新选择。");
     apply35(job,p,(int)noise.Value);
     if(!queue)job["source35"]=sourceHash;
     win.DialogResult=DialogResult.OK;win.Close();
    }catch(Exception err){status.Text=err.Message;tip.SetToolTip(status,status.Text);}
   };
   loadStyle();
   if(test){win.Opacity=0;win.ShowInTaskbar=false;win.Shown+=(s,e)=>{accept.PerformClick();if(win.Visible)win.Close();};}
   try{return win.ShowDialog(parent)==DialogResult.OK;}
   finally{canvas.Image=null;if(overlay!=null)overlay.Dispose();}
  }
 }
}

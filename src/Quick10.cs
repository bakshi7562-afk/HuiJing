using System;
using System.IO;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using System.Threading.Tasks;
partial class Studio{
 bool quickStart10;
 int quickControl10;
 int quickSize10;
 void parse10(string file,string raw,Form parent=null,string expected11=null){
  var en10=new string[15];var zh10=new string[15];string sample="";
  if(expected11!=null&&(expected11==""||sourceKey9(file)!=expected11))throw new IOException("参考图已变化，请重新选择后再试。");
  var all12=match7(raw);collect12(all12);
  var items=all12.Where(a=>a.i!=7).ToList();
  if(parent!=null&&all12.Count>0&&all12[0].notice12!="")MessageBox.Show(parent,all12[0].notice12,"自动词库");
  foreach(var line in raw.Split('\n'))if(line.StartsWith("palette|"))sample="取样主色   "+line.Split('|').Last();
  compose7(items,zh10,en10);
  if(parent!=null&&items.Count!=0&&(en10.Count(x=>x!="")<6||en10[0]==""||en10[8]==""||items.Any(a=>!a.pick&&!a.blocked&&a.source!="片段"&&(a.i==1||a.i==2||a.i==3||a.i==8||a.i==9||a.i==10)))){
   if(!review7(parent,items))throw new Exception("已取消核对，未提交绘图。");
   compose7(items,zh10,en10);
  }
  if(en10.Count(x=>!string.IsNullOrWhiteSpace(x))<6||string.IsNullOrWhiteSpace(en10[0])||string.IsNullOrWhiteSpace(en10[8]))throw new Exception("参考分析缺少场景、景别或有效项过少，自动绘图已暂停，请用参考图页面手动核对。");
  if(expected11!=null&&(expected11==""||sourceKey9(file)!=expected11))throw new IOException("参考图已变化，请重新选择后再试。");
  if(!string.Equals(file,sourceImage,StringComparison.OrdinalIgnoreCase)||appliedKey11==""||stale11())regions18.Clear();
  remember9(file,raw);anchors26=extract26(raw);anchorKey26=expected11??cacheKey9;marks14=measurement14(read14(raw));refEn=en10;refZh=zh10;sourceImage=file;appliedKey11=expected11??cacheKey9;palette=sample;useColors=false;smart=true;
  mask84=source84=ref84=maskKey19=restore10="";custom.Clear();selected.RemoveAll(x=>cat[x]!="负面");render();
 }
 void quick10(){
  if(jobs10.Count!=0){MessageBox.Show("请先在本地绘图的自动队列处理待运行项，避免一并提交。");return;}
  using(var w=panel10("快速创作")){
   w.Size=new Size(Math.Min(Width,px(850)),Math.Min(Height,px(680)));
   var g=grid(w,new float[]{100},new float[]{-52,100,-49,-50,-51,-54,-54});
   var top=grid(g,new float[]{25,75},new float[]{100});var pick=btn(top,"选择参考图",()=>{});
   var path=box(top);path.ReadOnly=true;path.Text=sourceImage;string seen11=sourceKey9(path.Text);
   var view=put(g,new PictureBox{SizeMode=PictureBoxSizeMode.Zoom});var preview9=localPhoto9(view);preview9(path.Text);
   pick.Click+=(o,e)=>{using(var d=new OpenFileDialog{Filter="图片|*.png;*.jpg;*.jpeg;*.webp;*.bmp"})if(d.ShowDialog(w)==DialogResult.OK){path.Text=d.FileName;seen11=sourceKey9(path.Text);preview9(path.Text);}};
   var second=grid(g,new float[]{25,75},new float[]{100});var choose=btn(second,"选择角色",()=>{});var current=label(second,name);
   choose.Click+=(o,e)=>{library();current.Text=name;};
   var row=grid(g,new float[]{25,40,35},new float[]{100});label(row,"结构和比例");
   var control=put(row,new SoftCombo{DropDownStyle=ComboBoxStyle.DropDownList});control.Items.AddRange(new[]{"自由创作","轻轮廓","中轮廓","强轮廓","姿势","姿势 + 轻轮廓","深度（需模型）","风格（需模型）","分区轮廓 · 换角","自动 · 特写优先"});control.SelectedIndex=9;
   var oldModes=control.Items.Cast<object>().ToArray();
   Action sync4=()=>{control.Items.Clear();control.Items.AddRange(want4()?new object[]{"KREA2 · 自由创作","KREA2 · 姿势","KREA2 · 参考编辑"}:oldModes);control.SelectedIndex=want4()?0:9;};
   sync4();choose.Click+=(o,e)=>sync4();
   var size=put(row,new SoftCombo{DropDownStyle=ComboBoxStyle.DropDownList});size.Items.AddRange(sizesRC10);size.SelectedIndex=size20(0);bool sizeChosen14=false;size.SelectionChangeCommitted+=(o,e)=>sizeChosen14=true;
   label(g,"重新解析场景并替换当前正向草稿，沿用手选负向词。仅连接本机 8188，默认绘制 4 张。");
   var status=label(g,"总分 ≥ "+threshold10+"   ·   角色 ≥ "+roleMin13+"   ·   构图 ≥ "+frameMin13+"   ·   动作 ≥ "+actionMin13+"   ·   最多追加 "+retry10+" 批，"+(finish10?"通过后放大并细化。":"仅自动择优。"));
   var go=btn(g,"解析并开始自动创作",()=>{},true);
   bool busy=false;w.FormClosing+=(o,e)=>{if(busy)e.Cancel=true;};
   go.Click+=async(o,e)=>{
    if(!File.Exists(path.Text)||name==""||!File.Exists(modelFile)){status.Text="请先选好参考图并载入角色";return;}
    try{compatible4(want4());}catch(Exception ex){status.Text=ex.Message;return;}
    string file=path.Text;busy=true;go.Enabled=top.Enabled=second.Enabled=row.Enabled=false;status.Text="正在本地解析，请稍候…";
    try{
     if(seen11==""||sourceKey9(file)!=seen11)throw new IOException("参考图已变化，请重新选择后再试。");
     var terms=snapshot12();string json=await Task.Run(()=>analyze(file,false,false,terms));parse10(file,json,w,seen11);
     seed="随机";quickControl10=control.SelectedIndex==9?(ready15()?9:autoFace14()?2:1):control.SelectedIndex;quickSize10=!sizeChosen14&&(control.SelectedIndex==9||want4())?size20(bestSize14()):size.SelectedIndex;quickStart10=true;
     busy=false;w.Close();
    }catch(Exception ex){status.Text=ex.Message;}
    finally{busy=false;go.Enabled=top.Enabled=second.Enabled=row.Enabled=true;}
   };
   w.ShowDialog(this);preview9("");
  }
  if(quickStart10)drawing7(false);
 }
}

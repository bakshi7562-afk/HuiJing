using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using System.Collections.Generic;
using D=System.Collections.Generic.Dictionary<string,object>;

partial class Studio{
 D lastWai27,queueWai27;
 static D defaults27(bool small){
  return new D{{"start",2},{"last",2},{"long2",small?1536:1920},{"long3",small?1792:2304},
               {"steps2",18},{"steps3",12},{"noise2",26},{"noise3",16}};
 }
 static string caption27(D p){
  if(p==null)return "不加采";
  return get(p,"start")=="3"?"仅三采":get(p,"last")=="3"?"二采 + 三采":"仅二采";
 }
 static void validate27(D p,string model,bool queue){
  if(!String.Equals(Path.GetFileName(model),waiRC10,StringComparison.OrdinalIgnoreCase))
   throw new InvalidDataException("请在「底模」选择 "+waiRC10+"，并使用 SDXL 角色 LoRA。");
  foreach(string k in new[]{"start","last","steps2","steps3","noise2","noise3","long2","long3"}){
   int min=k.StartsWith("long")?512:k=="start"||k=="last"?2:1;
   int max=k.StartsWith("long")?2560:k=="start"||k=="last"?3:60;
   if(p==null||!p.ContainsKey(k)||!(p[k] is int)||(int)p[k]<min||(int)p[k]>max)
    throw new InvalidDataException("WAI 采样设置不完整或超出范围 · "+k);
  }
  if((int)p["start"]>(int)p["last"]||queue&&(int)p["start"]!=2)
   throw new InvalidDataException("请从二采开始。");
  if((int)p["start"]==2&&(int)p["last"]==3&&(int)p["long3"]<(int)p["long2"])
   throw new InvalidDataException("三采长边不能小于二采长边。");
 }
 static string sha27(string file){
  using(var stream=File.OpenRead(file))using(var sha=System.Security.Cryptography.SHA256.Create())
   return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-","").ToLowerInvariant();
 }
 static bool protected27(string file){
  var root=Path.GetDirectoryName(file);
  return File.Exists(Path.Combine(root,"swap84",Path.GetFileName(file)+".ok"))||
         File.Exists(Path.Combine(root,"zones15",Path.GetFileName(file)+".keep16"));
 }
 static void assign27(D job,D plan,string model,string post,bool queue){
  validate27(plan,model,queue);
  if(post!="none"&&post!="krea"&&post!="upkrea"&&post!="up")throw new InvalidDataException("请核对细化选项。");
  if(get(job,"direct18")=="True"&&post!="none")throw new InvalidDataException("放大或 KREA2 细化请先切换到本机 8188 服务。");
  job["wai27"]=new D(plan);
  if(queue)return;
  var src=get(job,"source");
  job["post27"]=post;job["count"]=1;job["canny"]=false;job["pose83"]="";
  job["hash27"]=sha27(src);job["protected27"]=protected27(src);
 }
 // Only start a postprocess from the chosen gallery image, never from the original reference.
 D dialog27(Form parent,D previous,string source,bool direct,int den,Action<string,int> setPost,bool testing=false){
  bool queue=source==null;
  var settings=previous==null?defaults27(compact20):new D(previous);
  bool third=!queue&&Path.GetFileName(source).Equals("wai2.png",StringComparison.OrdinalIgnoreCase);
  D result=null;
  using(var w=new Form{Text="WAI V17  ·  二采与三采",Font=Font,BackColor=bg,Size=new Size(px(690),px(532)),MinimumSize=new Size(px(610),px(488)),StartPosition=FormStartPosition.CenterParent}){
   var g=grid(w,new float[]{100},new float[]{-41,-42,-36,-44,-44,-44,-45,100,-51});
   var intro=label(g,queue?"仅对每个任务的达标图加采，队列内已保存的项目不受影响。":
     Path.GetFileName(source)+"   ·   "+(protected27(source)?"继承原图保护区":"整张图参与采样")+"   ·   角色 "+(name==""?"未载入 LoRA":name));
   tip.SetToolTip(intro,queue?intro.Text:source);
   var pick=grid(g,new float[]{24,76},new float[]{100});label(pick,"采样顺序");
   var seq=put(pick,new SoftCombo{DropDownStyle=ComboBoxStyle.DropDownList});
   seq.Items.AddRange(queue?new[]{"只选图，不加采","一采 → 二采","一采 → 二采 → 三采"}:
                            new[]{"当前图 → 二采","当前图 → 二采 → 三采","已有二采图 → 仅补三采"});
   seq.SelectedIndex=queue?(previous==null?0:(int)settings["last"]-1):third?2:(int)settings["last"]-2;
   var columns=new float[]{24,24,24,28};
   var head=grid(g,columns,new float[]{100});
   foreach(string title in new[]{"阶段","采样步数","降噪 %","目标长边 px"})label(head,title);
   var numbers=new Dictionary<string,NumericUpDown>();
   var rows=new List<Control>();
   for(int i=2;i<=3;i++){
    var row=grid(g,columns,new float[]{100});rows.Add(row);label(row,i==2?"二采 · 补细节":"三采 · 修纹理");
    foreach(string key in new[]{"steps","noise","long"}){
     bool edge=key=="long";
     numbers[key+i]=put(row,new NumericUpDown{Minimum=edge?512:1,Maximum=edge?2560:60,Increment=edge?128:1,Value=(int)settings[key+i]});
    }
   }
   var tail=grid(g,queue||direct?new float[]{24,76}:new float[]{24,44,18,14},new float[]{100});label(tail,"WAI 之后");
   var post=put(tail,new SoftCombo{DropDownStyle=ComboBoxStyle.DropDownList});
   if(queue)post.Items.Add("按队列的「放大并用 KREA2 细化」选项执行");
   else{
    post.Items.Add("先看 WAI 结果，暂不细化");
    if(!direct)post.Items.AddRange(new[]{"仅 4× 放大","原尺寸接 KREA2","4× 放大后接 KREA2"});
   }
   post.SelectedIndex=0;post.Enabled=!direct&&!queue;
   NumericUpDown fine=null;
   if(!queue&&!direct){
    label(tail,"降噪 %");
    fine=put(tail,new NumericUpDown{Minimum=1,Maximum=100,Value=Math.Min(den,10),Enabled=false});
    tip.SetToolTip(fine,"原降噪仅用于本次加采后的 KREA2。下一步选择画风时，可点「用原值」恢复这里的数字。");
    post.SelectedIndexChanged+=(o,e)=>fine.Enabled=post.SelectedIndex>=2;
   }
   var note=label(g,"");
   var help=box(g,true);help.ReadOnly=true;
   help.Text=(queue?"使用当次入队的提示词、LoRA 和 CFG。":"沿用当前正负提示词、LoRA 和 CFG。优先使用所选图片的种子。")+
    (direct?"离线直绘可完成 WAI 各轮。如需放大或接 KREA2，请先把服务切到「自动连接或启动」或「仅连接 8188」。":"每轮单独保存 PNG 和参数。担心眼神变化时先试二采。")+
    " 长边按比例取整至 16 倍数，大画幅约限 400 万像素。";
   Action update=()=>{
    int order=seq.SelectedIndex-(queue?1:0);
    rows[0].Enabled=order==0||order==1;rows[1].Enabled=order>0;
    note.Text=order<0?"  保持原有流程。":order==1&&numbers["long3"].Value<numbers["long2"].Value?"  请提高三采长边，或降低二采长边。":
     "  "+(order==2?"仅补三采，输入应为已有二采图。":"优先保留构图，降噪越高改动越大。")+(order==1?"三采衔接二采成图。":"");
   };
   seq.SelectedIndexChanged+=(o,e)=>update();foreach(var n in numbers.Values)n.ValueChanged+=(o,e)=>update();update();
   var buttons=grid(g,new float[]{19,19,18,15,29},new float[]{100});
   Action<bool> preset=strict=>{var values=recipe43(compact20,strict);foreach(var v in numbers)v.Value.Value=(int)values[v.Key];};
   btn(buttons,"保构图",()=>preset(true));btn(buttons,"补纹理",()=>preset(false));
   btn(buttons,"恢复推荐值",()=>{var def=defaults27(compact20);foreach(var v in numbers)v.Value.Value=(int)def[v.Key];});
   var cancel=btn(buttons,"取消",()=>w.Close());w.CancelButton=cancel;
   var confirm=btn(buttons,queue?"保存设置":"开始采样",()=>{
    int order=seq.SelectedIndex-(queue?1:0);
    foreach(var n in numbers)settings[n.Key]=(int)n.Value.Value;
    settings["start"]=order==2?3:2;settings["last"]=order>0?3:2;
    if(order>=0)try{validate27(settings,waiRC10,queue);}catch(InvalidDataException ex){note.Text=ex.Message;return;}
    result=order<0?new D():settings;
    setPost(new[]{"none","up","krea","upkrea"}[post.SelectedIndex],fine==null?den:(int)fine.Value);
    w.DialogResult=DialogResult.OK;w.Close();
   },true);
   if(testing){w.ShowInTaskbar=false;w.Opacity=0;w.Shown+=(o,e)=>{confirm.PerformClick();if(!w.IsDisposed)w.Close();};}
   w.ShowDialog(parent);
  }
  return result;
 }
}

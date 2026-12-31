using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using D=System.Collections.Generic.Dictionary<string,object>;
partial class Studio{
 List<D> jobs10=new List<D>();
 bool finish10=true,free10=false;
 int threshold10=72,retry10=1;
 int roleMin13=7,frameMin13=6,actionMin13=6;
 static int gate13(D a,string key,int fallback){
  int v;return int.TryParse(get(a,key),out v)&&v>=5&&v<=10?v:fallback;
 }
 void applyGates13(D d){
  d["threshold"]=threshold10;d["roleMin"]=roleMin13;d["frameMin"]=frameMin13;d["actionMin"]=actionMin13;
 }
 NumericUpDown[] controls13(Control host){
  var r=grid(host,new float[]{22,12,21,12,21,12},new float[]{100});
  var limits=new[]{roleMin13,frameMin13,actionMin13};
  return new[]{"角色最低分","构图最低分","动作最低分"}.Select((text,i)=>{
   label(r,text);return put(r,new NumericUpDown{Minimum=5,Maximum=10,Value=limits[i]});
  }).ToArray();
 }
 string restore10="";
 string[] standards10(string m){
  if(string.IsNullOrEmpty(m))return new string[0];
  var a=profile83(m);return a.Skip(4).Where(x=>!string.IsNullOrWhiteSpace(x)).Take(3).ToArray();
 }
 // Share the character evidence between manual review and the automatic queue.
 string roleEvidence21(){
  var traits=split(active).Except(split(protectedWords)).Concat(split(locked83)).Where(x=>!x.Contains("_")).Distinct().ToList();
  if(priority28()){
   if(group28){
    var v=variant28();
    traits.RemoveAll(t=>v.exclude.Contains(id6(t))&&!split(manual6()).Any(s=>id6(s)==id6(t)));
    traits.AddRange(v.add);
   }
   if(hairOwner28==modelFile&&hair28>0&&!split(manual6()+","+locked83+","+protectedWords).Any(hairColor28)){
    traits.RemoveAll(hairColor28);traits.Add(colors28[hair28]+" hair");
   }
   if(owner39!=""&&owner39==modelFile)traits=clean39(traits,must39,ban39,split(manual6()+","+protectedWords+","+locked83));
  }
  return string.Join(", ",traits.Distinct());
 }
 void enrich10(D data,string preset,D terms18=null){
  var actual=checkedRC10(preset);
  ulong n;
  if(ulong.TryParse(get(data,"seed"),out n))actual[7]=n.ToString(invRC10);
  string recorded=J().Serialize(actual);
  data["upscale17"]=up17;data["plan10"]=snapshot10(recorded,terms18,get(data,"direct18")=="True",data.ContainsKey("postSeed19"));data["preset10"]=recorded;data["name10"]=name;
  data["role"]=roleEvidence21();
  data["standards"]=standards10(modelFile);data["reference"]=mask84!=""?source84:File.Exists(sourceImage)?sourceImage:"";
  data["retry"]=retry10;applyGates13(data);data["autoFinish"]=finish10;data["release10"]=get(data,"mode")=="auto"?free10:manualRelease20;
 }
 static string describe10(D d){
  return (d.ContainsKey("style35")&&d["style35"] is D?get((D)d["style35"],"name")+" · ":"")+(d.ContainsKey("wai27")?"WAI "+caption27((D)d["wai27"])+" · ":"")+(d.ContainsKey("regions17")?"局部词 · ":"")+(get(d,"upscale17")==upModels17[1]&&get(d,"autoFinish")=="True"?"动漫放大 · ":"")+(get(d,"turbo4")=="True"?"KREA2 · ":"")+(d.ContainsKey("resume10")?"续跑  ":"")+(get(d,"name10")==""?"自由创作":get(d,"name10"))+"  ·  "+get(d,"width")+"×"+get(d,"height")+"  ·  "+get(d,"count")+" 张  ·  "+get(d,"threshold")+" 分  ·  角色/构图/动作 "+get(d,"roleMin")+"/"+get(d,"frameMin")+"/"+get(d,"actionMin")+"  ·  重试 "+get(d,"retry")+"  ·  "+(get(d,"autoFinish")=="True"?"放大 + KREA2":d.ContainsKey("wai27")?"保留 WAI 成图":"只选图")+"  ·  "+get(d,"seed");
 }
 int queue10(Form parent){
  using(var w=new Form{Text="自动创作  /  本地队列",BackColor=bg,Font=Font,Size=new Size(px(900),px(650)),StartPosition=FormStartPosition.CenterParent}){
   var g=grid(w,new float[]{100},new float[]{-48,-50,-46,-45,-48,-48,100,-50,-55,-48});
   label(g,"任务会记录角色、提示词、控制和种子。退出前可保存队列，下次在当前 Windows 账户中读取。");
   var row=grid(g,new float[]{28,18,36,18},new float[]{100});
   label(row,"最低总分");var t=put(row,new NumericUpDown{Maximum=100,Value=threshold10});
   label(row,"最多追加批次（0 至 2）");var r=put(row,new NumericUpDown{Maximum=2,Value=retry10});
   var limits=controls13(g);
   var opts=grid(g,new float[]{35,65},new float[]{100});
   var setting=queueWai27;
   var passes=btn(opts,"WAI V17 · "+caption27(setting),()=>{});
   passes.Click+=(o,e)=>{
    var value=dialog27(w,setting,null,false,0,(v,d)=>{});
    if(value==null)return;
    setting=value.Count==0?null:value;passes.Text="WAI V17 · "+caption27(setting);
   };
   var f=put(opts,new Tick{Text="选图或加采后，放大并用 KREA2 细化",Checked=finish10});
   var release=put(g,new Tick{Text="独占 8188 时允许在队列空闲后卸载模型，给评图和细化腾出显存",Checked=free10});
   label(g,"卸载许可应用于本次运行的队列，其他设置只影响新任务。分项满分 10，肢体和整洁均须 ≥ 5。无参考图时跳过构图、动作和环境。");
   var list10=put(g,new ListBox{HorizontalScrollbar=true,IntegralHeight=false});
   Action refresh=()=>{list10.Items.Clear();foreach(var j in jobs10)list10.Items.Add(describe10(j));if(jobs10.Count>0)list10.SelectedIndex=0;};refresh();
   queueFiles16(w,grid(g,new float[]{18,18,32,32},new float[]{100}),refresh,list10,()=>{release.Checked=false;free10=false;});
   int result=0;var buttons=grid(g,new float[]{14,17,17,18,17,17},new float[]{100});
   Action<int> choose=n=>{if(n==5){result=n;w.Close();return;}queueWai27=setting;roleMin13=(int)limits[0].Value;frameMin13=(int)limits[1].Value;actionMin13=(int)limits[2].Value;threshold10=(int)t.Value;retry10=(int)r.Value;finish10=f.Checked;free10=(n==2||n==3)&&release.Checked;if(n==2||n==3)foreach(var task20 in jobs10)task20["release10"]=free10;result=n;w.Close();};
   btn(buttons,"移除选中",()=>{if(list10.SelectedIndex>=0){jobs10.RemoveAt(list10.SelectedIndex);refresh();}});
   btn(buttons,"加入当前设置",()=>choose(1));
   btn(buttons,"运行已有队列",()=>{if(jobs10.Count>0)choose(2);});
   btn(buttons,"加入并全部运行",()=>choose(3),true);
   btn(buttons,"多角色批量",()=>choose(4));
   var fast51=btn(buttons,"同图快测",()=>choose(5),true);tip.SetToolTip(fast51,"本机 SDXL 原图换角，每个角色出一张图，原队列保持不变。不会评图、加采或细化。");
   label(g,"按顺序执行。异常时暂停，当前项保留。标有续跑的任务沿用已保存的阶段。任务失败时另存暂停队列，原快照不变。");
   w.ShowDialog(parent);return result;
  }
 }
}


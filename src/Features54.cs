using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using System.Drawing;
using D=System.Collections.Generic.Dictionary<string,object>;

partial class Studio{
 // 0 = original prompts, 1 = verified training attributes, 2 = user-enabled local guidance.
 int feature54;
 string headerKey54="";
 D frequency54;
 static string tag54(string raw){return id6(raw.Replace('_',' ').Replace(@"\(","(").Replace(@"\)",")"));}
 static Dictionary<string,int> profile54(D groups,string trigger){
  var empty=new Dictionary<string,int>();
  if(groups==null||groups.Count==0)return empty;
  var names=new HashSet<string>(split(trigger).Select(tag54).Where(x=>x.Length>=2&&!rx(x,@"^(?:1girl|1boy|solo|girl|boy|character|portrait|anime|masterpiece|best quality|.* (?:hair|eyes|style|dress|shirt|jacket|gloves|horns|ears))$")));
  var candidates=new List<Dictionary<string,int>>();
  foreach(var row in groups.Values.OfType<D>()){
   var counts=new Dictionary<string,int>();
   foreach(var kv in row){
    int n;string k=tag54(kv.Key);
    if(!int.TryParse(Convert.ToString(kv.Value),out n)||n<=0||n>10000000)continue;
    if(!counts.ContainsKey(k)||n>counts[k])counts[k]=n;
   }
   int peak=counts.Values.DefaultIfEmpty(0).Max();
   if(peak<20||!counts.Any(x=>names.Contains(x.Key)&&x.Value>=peak*.80))continue;
   candidates.Add(counts);
  }
  // Never pool costumes, styles or unrelated identities into one profile.
  return candidates.Count==1?candidates[0]:empty;
 }
 Dictionary<string,int> trained54(){
  try{
   if(File.Exists(modelFile)){
    var f=new FileInfo(modelFile);
    var key=f.FullName+"|"+f.Length+"|"+f.LastWriteTimeUtc.Ticks;
    if(headerKey54!=key){
     frequency54=null;headerKey54=key;
     using(var rd=new BinaryReader(File.OpenRead(modelFile))){
      long len=rd.ReadInt64();
      if(len<2||len>16000000||len>f.Length-8)return new Dictionary<string,int>();
      var header=J().Deserialize<D>(Encoding.UTF8.GetString(rd.ReadBytes((int)len)));
      if(header.ContainsKey("__metadata__")){
       var raw=get((D)header["__metadata__"],"ss_tag_frequency");
       if(!String.IsNullOrWhiteSpace(raw))frequency54=J().Deserialize<D>(raw);
      }
     }
    }
    return profile54(frequency54,protectedWords);
   }
  }catch{frequency54=null;}
  return new Dictionary<string,int>();
 }
 sealed class FeatureSet54{
  public string crest="";
  public List<string> add=new List<string>();
  public string note="";
 }
 static FeatureSet54 propose54(Dictionary<string,int> tags,string all,string banned,bool shape){
  var result=new FeatureSet54();
  var words=new HashSet<string>(split(all).Select(tag54));
  var denied=new HashSet<string>(split(banned).Select(tag54));
  foreach(var t in words.Where(v=>v.StartsWith("no ")||v.StartsWith("without ")))denied.Add(t.Substring(t.IndexOf(" ")+1));
  double total=tags.Values.DefaultIfEmpty(0).Max();
  Func<string,double> ratio=k=>total>=20&&tags.ContainsKey(k)?tags[k]/total:0;
  Func<string,bool> blocked=k=>denied.Contains(k)||denied.Any(t=>k.EndsWith(" "+t,StringComparison.Ordinal));
  Action<string> add=k=>{
   var id=tag54(k);
   if(!words.Contains(id)&&!blocked(id)&&!result.add.Any(t=>tag54(t)==id)&&result.add.Count<6)result.add.Add(k);
  };
  bool hat=words.Any(k=>rx(k,@"^(?:(?:large|small|wide[- ]brimmed|witch|white|red|black|blue|straw|wizard) )*hat$"));
  bool horns=words.Any(k=>rx(k,@"^(?:(?:large|curved|eastern|dragon|black|white|red|demon|multicolored) )*horns$"));
  bool noHorns=blocked("horns")||blocked("dragon horns")||words.Any(k=>rx(k,@"\b(?:hornless|single horn|one horn|broken horn|unicorn horn|antlers|without horns|no horns)\b"));
  bool noHat=blocked("hat")||blocked("white hat")||blocked("white headwear")||words.Any(k=>rx(k,@"\b(?:hatless|bareheaded|no headwear|without a hat|no hat|no headgear)\b"));
  if(words.Any(k=>rx(k,@"\b(?:white|blue|red|pink|gold|golden|green|orange|light|silver|yellow|purple|crystal) horns\b")))noHorns=true;
  bool hasHat=!noHat&&(hat||ratio("hat")>=.87&&!horns);
  bool hasHorns=!noHorns&&(horns||ratio("horns")>=.87&&!hat);
  if(hasHorns&&!hasHat){
   if(ratio("horns")>=.87)add("(horns:1.35)");
   if(ratio("dragon horns")>=.55&&!blocked("dragon horns")){
    if(ratio("eastern dragon horns")>=.45)add("eastern dragon horns");
    if(ratio("dragon girl")>=.55&&!words.Contains("1boy"))add("dragon girl");
    add("dragon horns");
   }
   if(ratio("black horns")>=.86&&!words.Any(x=>rx(x,@"\b(?:red|white|blue|green|golden) horns$")))add("black horns");
   if(ratio("multicolored horns")>=.88)add("(multicolored horns:1.2)");
   if(!blocked("dragon horns")&&words.Concat(result.add).Select(tag54).Any(x=>rx(x,@"^(?:horns|dragon horns|eastern dragon horns|black horns|multicolored horns|curved horns)$")))result.crest="horns";
  }
  bool otherHat=words.Any(x=>rx(x,@"\b(?:small|tiny|black|brown|red|purple|blue|green|straw|mini|witch|top|pink) (?:hat|headwear)$"));
  if(hasHat&&!hasHorns){
   if(ratio("hat")>=.87)add("(hat:1.3)");
   if(!otherHat&&ratio("white headwear")>=.80&&!blocked("white hat"))add("white headwear");
   if(!otherHat&&!blocked("white hat")&&!blocked("white headwear")&&!blocked("wide brim")&&words.Concat(result.add).Select(tag54).Any(k=>k=="white headwear"||k=="white hat"))result.crest="hat";
  }
  if(!words.Any(k=>rx(k,@"\b(?:short|long|medium|bob|cropped|shoulder[- ]length) (?:\w+ )?hair\b"))&&ratio("long hair")>=.85)add("long hair");
  if(shape&&result.crest=="hat")add("(wide brim:1.15)");
  if(!words.Any(k=>rx(k,@"\b(?:bun|braid|twintails|ponytails?|short hair|hair down|bob cut|single braid|twin braids)\b"))){
   if(ratio("twin ponytails")>=.88)add("twin ponytails");
   else if(ratio("twintails")>=.80)add("twintails");
  }
  foreach(var k in new[]{"pointy ears","ahoge","hair ribbon","hair ornament","earrings","hair flower","glasses","eyepatch","cat ears","fox ears","halo"}){
   if(ratio(k)<.82)continue;
   if(k.EndsWith(" ears")&&words.Concat(result.add).Any(w=>w.EndsWith(" ears")))continue;
   if((k=="hair flower"||k=="hair ribbon")&&blocked("hair ornament"))continue;
   add(k);
  }
  if(!words.Contains("closed eyes")&&!words.Any(x=>rx(x,@"\b(?:eyes|heterochromia|eyepatch)\b")&&!rx(x,@"^(?:closed|half-closed|half-lidded|open|wide|narrowed|smiling) eyes$"))){
   var eyes=new[]{"red","blue","pink","purple","brown","green","golden","grey","gray","yellow","black"}.Select(x=>x+" eyes").Where(t=>ratio(t)>=.8).ToArray();
   if(eyes.Length==1)add(eyes[0]);
  }
  result.note=total>0?"已匹配当前 LoRA 的单一训练分组":"无唯一训练分组，沿用角色词";
  return result;
 }
 FeatureSet54 featureSet54(bool shape,string extra=""){
  string all=String.Join(", ",active,protectedWords,manual6(),locked83,owner39==modelFile?must39:"",extra);
  string banned=(owner39==modelFile?ban39:"")+","+String.Join(",",selected.Where(x=>cat[x]=="负面").Select(x=>en[x]));
  return propose54(trained54(),all,banned,shape);
 }
 static bool inherited54(string term){
  return rx(tag54(term),@"^(?:(?:red|blue|green|brown|pink|purple|yellow|violet|silver|golden|gold|grey|gray|black|aqua|white|lavender|teal) eyes|(?:(?:black|white|brown|red|blue|dragon|eastern|pointy|cat|fox|large|small|wide[- ]brimmed|curved|demon|animal) )*(?:horns?|ears|hat|headwear)|(?:long|short|medium|very long) hair|twintails|twin ponytails|ponytail|hair ribbon|hair ornament|hair flower|hair bow|ahoge|halo|eyepatch|earrings|glasses)$");
 }

 int choose54(Form parent,int current,string source,ref string clean,ref bool refine,ref bool extras){
  int choice=-1;string pending=clean;
  var simple=featureSet54(false);var guided=featureSet54(true);
  using(var w=new Form{Text="身份特征   /   "+name,BackColor=bg,Font=Font,Size=new Size(px(795),px(603)),StartPosition=FormStartPosition.CenterParent,MinimumSize=new Size(px(650),px(526))}){
   var layout=grid(w,new float[]{100},new float[]{-48,-46,100,-65,-43,-46,-49,-62,-52});
   var modes=put(layout,new SoftCombo{DropDownStyle=ComboBoxStyle.DropDownList});
   modes.Items.AddRange(new[]{"关闭 · 沿用 1.0.3 角色词","训练词 · 仅补入当前角色的高频特征"});
   if(guided.crest!="")modes.Items.Add(guided.crest=="hat"?"角帽定位 · 白色宽檐帽":"角帽定位 · 深色双角");
   var head=label(layout,"");var terms=box(layout,true);terms.ReadOnly=true;
   var note=label(layout,"");
   modes.Items.Add("立绘引导 · 使用当前角色的本地档案");
   int index=modes.Items.Count-1;
   var summary=label(layout,"");
   var opts=grid(layout,new float[]{51,49},new float[]{100});
   var precision=put(opts,new Tick{Text="精细定位 · 角帽适配与局部修整",Checked=refine});
   var accents=put(opts,new Tick{Text="菲比 · 复原发夹和丝带",Checked=extras});
   bool found=false;
   var sample=example55();
   var pic=grid(layout,sample==null?new float[]{24,25,25,26}:new float[]{19,20,20,21,20},new float[]{100});
   var state=label(layout,"");
   Action sync=()=>{
    found=false;
    try{var d=profile55(false);var detail=localAccent56(d,false);
     if(detail!=null&&File.Exists(get(detail,"file"))&&hash55(get(detail,"file"))==get(detail,"sha256"))found=true;
     summary.Text="已绑定 · "+caption55(get(d,"kind"))+" · "+Path.GetFileName(get(d,"file"));}
    catch(Exception ex){summary.Text=ex.Message;}
    accents.Enabled=found&&precision.Checked&&modes.SelectedIndex==index;
    accents.Text=found?"菲比 · 复原发夹和丝带":"未匹配专属配饰素材";
   };
   Action<string,bool> bind=(path,edit)=>{
    try{
     if(bind55(w,path,edit)){sync();modes.SelectedIndex=index;state.Text="已单独保存，原图换角时将使用此档案。";}
    }catch(Exception ex){state.Text=ex.Message;}
   };
   btn(pic,"绑定本地图",()=>{
    using(var fd=new OpenFileDialog{Title="选择已授权的正面立绘，保留完整发顶",Filter="本地图片|*.png;*.jpg;*.jpeg;*.bmp"}){
     if(fd.ShowDialog(w)==DialogResult.OK)bind(fd.FileName,false);
    }
   });
   btn(pic,"从标准图选择",()=>{
    string[] files=standards10(modelFile).Where(File.Exists).ToArray();
    if(files.Length==0){state.Text="当前角色没有可用的标准图。请用左侧按钮选择本地图片。";return;}
    var menu=new ContextMenuStrip();
    foreach(var path in files){string copy=path;menu.Items.Add(Path.GetFileName(copy),null,(o,e)=>bind(copy,false));}
    menu.Closed+=(o,e)=>menu.Dispose();menu.Show(pic,0,pic.Height);
   });
   btn(pic,"修改立绘选区",()=>{try{bind(get(profile55(true),"file"),true);}catch(Exception ex){state.Text=ex.Message;}});
   var erase=btn(pic,pending==""?"标记原图旧饰":"修改旧饰标记",()=>{});
   erase.Click+=(o,e)=>{
    try{if(bind55(w,source,false,pending,x=>pending=x)){
     modes.SelectedIndex=index;erase.Text=pending==""?"标记原图旧饰":"修改旧饰标记";
     state.Text=pending==""?"已清空旧饰标记。":"仅本次原图 · 只在人物红区内弱化旧饰，手和背景保护不变。";
    }}catch(Exception ex){state.Text=ex.Message;}
   };
   if(sample!=null){
    var use=btn(pic,"本机样例",()=>{
     try{if(File.Exists(key55())){profile55(true);sync();modes.SelectedIndex=index;state.Text="已选用此角色现有档案，未覆盖。需要更换请点绑定本地图。";return;}
      applyExample55();sync();modes.SelectedIndex=index;state.Text="已绑定本机历史生成图，可点修改立绘选区查看。样例不代表官方设定。";}
     catch(Exception ex){state.Text=ex.Message;}
    });
    tip.SetToolTip(use,"本机历史生成图 · "+Path.GetFileName(get(sample,"file"))+"。核对 LoRA、触发词和图片后才会绑定。");
   }
   sync();
   var buttons=grid(layout,new float[]{35,30,35},new float[]{100});
   Action refresh=()=>{
    int i=modes.SelectedIndex==index?3:modes.SelectedIndex;
    var v=i>=2?guided:simple;
    head.Text=i==0?"关闭本版身份增强，保留原有发色判断":v.note+"  ·  将补入的英文词";
    terms.Text=i==0?"保持现有词":v.add.Count==0?"没有需要补入的标签。":String.Join(", ",v.add);
    state.Text=sample!=null&&!File.Exists(key55())?"可点本机样例，使用已标记的历史生成图。仅本机文件校验一致时启用。":"首次使用请在立绘上标记双眼和嘴，再涂选头饰。档案按角色和触发词分开保存。";
    precision.Enabled=i==3;accents.Enabled=i==3&&precision.Checked&&found;
    note.Text=i==3?(precision.Checked?"只在人物红区修整旧饰和旧耳轮廓，另存修整前图。勾选配饰复原时，使用本机历史图的发夹和丝带局部。":"沿用 1.0.5 的立绘引导。只影响采样，不做生成后的配饰复原。"):i==2?"按双眼和嘴部位置引导生成。请确认红区覆盖发顶。轮廓是通用形状，可能改变发型。":
       guided.crest==""?"仅在检测到成对角或白帽特征时提供定位。可在角色校准里补入或排除外貌词。":"选择定位后可以标记双眼和嘴部。双角、白帽只在红区内引导。保留原形时选训练词。";
   };
   btn(buttons,"角色校准",()=>{choice=-2;w.Close();});
   w.CancelButton=btn(buttons,"取消",()=>w.Close());
   btn(buttons,"应用本次",()=>{if(modes.SelectedIndex==index){
     try{profile55(true);}catch(Exception ex){state.Text=ex.Message;return;}choice=3;
    }else choice=modes.SelectedIndex;
    w.Close();},true);
   precision.CheckedChanged+=(o,e)=>refresh();
   modes.SelectedIndexChanged+=(o,e)=>refresh();
   modes.SelectedIndex=current==3?index:Math.Min(current,index-1);refresh();w.ShowDialog(parent);
   if(choice==3){refine=precision.Checked;extras=accents.Enabled&&accents.Checked;}
  }
  if(choice==3)clean=pending;
  return choice;
 }
}

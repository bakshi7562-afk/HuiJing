using System;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using System.Drawing;
using System.IO;
using D=System.Collections.Generic.Dictionary<string,object>;
partial class Studio {
 static readonly string[] countNouns19={"moon","cup","book","tray","cake","bread","plate"};
 static readonly string[] countNames19={"月亮","杯子","书本","托盘","蛋糕","面包","盘子"};
 static readonly string[] digits19={"","one","two","three","four","five","six"};
 static string qtyTerm19(string noun,int n){
  if(noun=="bread")return digits19[n]+(n==1?" loaf":" loaves")+" of bread";
  return digits19[n]+" "+noun+(n==1?"":"s");
 }
 static D parseCounts19(string text){
  var counts=new D();var conflict=new System.Collections.Generic.HashSet<string>();
  foreach(string raw in split(text??"")){
   string t=plain6(raw).ToLowerInvariant().Trim();
   if(t=="moon"||t=="crescent moon"||t=="full moon")t="one "+t;
   var m=Regex.Match(t,@"^(?:only |exactly )?(one|two|three|four|five|six|single|[1-6]) (?:[a-z]+ ){0,4}(moon|cup|book|tray|cake|bread|plate)s?(?:$| (?:on|in|at|to|above|near|under|with|beside) )");
   if(!m.Success)continue;
   string num=m.Groups[1].Value,key=m.Groups[2].Value;
   int n=num=="single"?1:num.Length==1?int.Parse(num):Array.IndexOf(digits19,num);
   if(counts.ContainsKey(key)&&(int)counts[key]!=n)conflict.Add(key);
   counts[key]=n;
  }
  foreach(string k in conflict)counts.Remove(k);
  return counts;
 }
 D countTargets19(){
  var v=parseCounts19(string.Join(", ",refEn[0],refEn[12],refEn[13]));
  foreach(var p in parseCounts19(refEn[3]))v[p.Key]=p.Value;
  foreach(var p in parseCounts19(manual6()))v[p.Key]=p.Value;
  return v;
 }
 void quantities19(Form parent,TextBox zh,TextBox en,CheckBox check){
  using(var form=new Form{Text="物件数量 · 识别与评图",Font=Font,BackColor=bg,StartPosition=FormStartPosition.CenterParent,Size=new Size(px(465),px(537))}){
   var root=grid(form,new float[]{100},new float[]{-65,100,-52});
   label(root,"选择数量后添加到物品栏。留空保留原词。请确认画面中实际可数的物件，评图时会逐项核对。");
   var panel19=grid(root,new float[]{40,60},Enumerable.Repeat(1f,7).ToArray());
   var nums=new SoftCombo[7];
   for(int i=0;i<7;i++){
    label(panel19,countNames19[i]);nums[i]=put(panel19,new SoftCombo{DropDownStyle=ComboBoxStyle.DropDownList});
    nums[i].Items.AddRange(new[]{"保留原词","1","2","3","4","5","6"});nums[i].SelectedIndex=0;
   }
   var actions=grid(root,new float[]{50,50},new float[]{100});btn(actions,"取消",form.Close);
   btn(actions,"写入物品栏",()=>{
    for(int i=0;i<7;i++){
     int n=nums[i].SelectedIndex;if(n<=0)continue;
     string key=countNouns19[i];
     en.Text=append17(string.Join(", ",split(en.Text).Where(t=>!Enumerable.Range(1,6).Any(v=>qtyTerm19(key,v)==t))),qtyTerm19(key,n));
     zh.Text=append17(string.Join(", ",split(zh.Text).Where(t=>!Enumerable.Range(1,6).Any(v=>t==countNames19[i]+" × "+v))),countNames19[i]+" × "+n);
     check.Checked=true;
    }form.Close();
   },true);
   form.ShowDialog(parent);
  }
 }
 D locked19=new D();
 string origin19="";
 static readonly string[] promptKeys19={"positive","negative","detail","neg"};
 string stamp19(){
  return J().Serialize(new object[]{name,modelFile,role,protectedWords,locked83,sourceImage,appliedKey11,refEn,selected,weights,custom.Text,smart,useColors,cropFilter,guard14,marks14});
 }
 static D checkedLock19(object options){
  var d=options as D;ulong n;
  if(d==null||d.Any(k=>!promptKeys19.Contains(k.Key)&&k.Key!="postSeed"||!(k.Value is string)||((string)k.Value).Length>16000||((string)k.Value).Contains('\0'))||
    d.ContainsKey("positive")&&string.IsNullOrWhiteSpace((string)d["positive"])||
    d.ContainsKey("postSeed")&&!ulong.TryParse(get(d,"postSeed"),System.Globalization.NumberStyles.None,invRC10,out n))
   throw new InvalidDataException("原文或细化种子无效，每栏最多 16000 字。");
  return new D(d);
 }
 void lock19(D entries){
  locked19=checkedLock19(entries);origin19=locked19.Count==0?"":stamp19();
 }
 string postSeed19(){return get(locked19,"postSeed");}
 void unlockChanged19(){
  if(locked19.Count!=0&&origin19!=stamp19())lock19(new D());
 }
 void originalEditor19(){
  using(var form=new Form{Text="原文直通 · 交给本机工作流的文本",Font=Font,BackColor=bg,StartPosition=FormStartPosition.CenterParent,Size=new Size(px(985),px(755)),MinimumSize=new Size(px(740),px(560))}){
   var g=grid(form,new float[]{100},new float[]{-60,-34,100,-34,100,-49,-54});
   label(g,"左侧是当前方案自动组装的内容，右侧可编辑。应用后保留重复词、空格和权重。修改角色、参考或词条会退出直通并取消独立细化种子。");
   var h=grid(g,new float[]{50,50},new float[]{100});
   label(h,"自动组装 · 只读");label(h,"原文直通 · 按右侧提交");
   var body=grid(g,new float[]{-90,50,50},new float[]{60,40});
   var inputs=new TextBox[4];var titles=new[]{"底图正向","底图负向","细化正向","细化负向"};
   var original=locked19;string[] automatic;
   try{locked19=new D();automatic=new[]{positive(),negative(),krea(),refineNeg61()};}finally{locked19=original;}
   for(int i=0;i<4;i++){
    if(i==2){label(g,"细化阶段 · KREA2 Turbo");body=grid(g,new float[]{-90,50,50},new float[]{60,40});}
    label(body,titles[i]);var readOnly=box(body,true);readOnly.ReadOnly=true;readOnly.Text=automatic[i];
    inputs[i]=box(body,true);inputs[i].MaxLength=16000;inputs[i].Text=original.ContainsKey(promptKeys19[i])?(string)original[promptKeys19[i]]:automatic[i];
   }
   var seedBar=grid(g,new float[]{-145,100,50},new float[]{100});
   label(seedBar,"独立细化种子");var value=box(seedBar,false);value.Text=postSeed19();label(seedBar,"留空跟随底图");
   var actions=grid(g,new float[]{35,30,35},new float[]{100});
   btn(actions,"恢复自动组装",()=>{lock19(new D());render();form.Close();});
   btn(actions,"取消",form.Close);
   btn(actions,"应用右侧原文",()=>{
    try{
     var d=new D();for(int i=0;i<4;i++)d[promptKeys19[i]]=inputs[i].Text;
     if(value.Text.Trim()!="")d["postSeed"]=value.Text.Trim();
     lock19(d);render();form.Close();
    }catch(Exception ex){MessageBox.Show(form,ex.Message);}
   },true);
   form.ShowDialog(this);
  }
 }
 static string installed19(string folder,string relative){
  if(string.IsNullOrEmpty(relative)||relative.Length>512||Path.IsPathRooted(relative)||!relative.EndsWith(".safetensors",StringComparison.OrdinalIgnoreCase))return "";
  if(relative.Split('\\','/').Any(p=>p.Trim()!=p||p==""||p==".."||p=="."||p.IndexOfAny(Path.GetInvalidFileNameChars())>=0))return "";
  string file=Path.Combine(home,"models",folder,relative.Replace('/','\\'));return File.Exists(file)?file:"";
 }
 static string replayInfo19(D a){
  string ck=get(a,"ckpt_name"),s=get(a,"stage");
  string baseTitle=s=="ComfyUI"?"PNG 中的采样参数":"底图";
  string note=baseTitle+"  "+ck+"   "+get(a,"lora_name")+"\r\nSeed "+get(a,"seed")+"   Steps "+get(a,"steps")+"   CFG "+get(a,"cfg")+"   降噪 "+get(a,"denoise")+"   "+get(a,"sampler_name")+" / "+get(a,"scheduler");
  if(s=="成品"){
   if(get(a,"post19_from")=="")note+="\r\n细化记录缺失，只可复用底图。";
   else note+="\r\n细化  "+get(a,"post19_ckpt_name")+"  ·  "+get(a,"post19_from")+"\r\nSeed "+get(a,"post19_seed")+"   Steps "+get(a,"post19_steps")+"   CFG "+get(a,"post19_cfg")+"   降噪 "+get(a,"post19_denoise")+"   "+get(a,"post19_sampler_name")+" / "+get(a,"post19_scheduler");
  }
  if(get(a,"extensions17")!="")note+="\r\n"+get(a,"extensions17");
  note+="\r\n正向  "+get(a,"positive")+"\r\n负向  "+get(a,"negative");
  if(a.ContainsKey("post19_positive"))note+="\r\n细化正向  "+get(a,"post19_positive")+"\r\n细化负向  "+get(a,"post19_negative");
  return note;
 }
 static bool supportsPost19(D row){
  decimal dn;ulong n;
  return get(row,"post19_from")=="final.json"&&get(row,"post19_ckpt_name")==unet4&&get(row,"post19_steps")=="10"&&
   new[]{"1.0","1"}.Contains(get(row,"post19_cfg"))&&get(row,"post19_sampler_name")=="euler"&&get(row,"post19_scheduler")=="simple"&&
   decimal.TryParse(get(row,"post19_denoise"),System.Globalization.NumberStyles.AllowDecimalPoint,invRC10,out dn)&&dn>=.01m&&dn<=1m&&dn*100m==Math.Floor(dn*100m)&&
   ulong.TryParse(get(row,"post19_seed"),System.Globalization.NumberStyles.None,invRC10,out n)&&row.ContainsKey("post19_positive")&&row.ContainsKey("post19_negative");
 }
 static void restorePost19(D row,string[] preset,D options){
  if(!supportsPost19(row))return;
  preset[6]=(decimal.Parse(get(row,"post19_denoise"),invRC10)*100m).ToString("0",invRC10);
  options["postSeed"]=get(row,"post19_seed");options["detail"]=get(row,"post19_positive");options["neg"]=get(row,"post19_negative");
 }
 static bool number19(string s,out decimal d){return decimal.TryParse(s,System.Globalization.NumberStyles.AllowDecimalPoint,invRC10,out d);}
 static D available19(D row){
  var result=new D();
  string ck=get(row,"base19"),lo=get(row,"lora19");ulong n;decimal d,c;int steps;
  bool turbo=get(row,"krea19")=="1"&&get(row,"ckpt_name")==unet4&&(installed19("diffusion_models",unet4)!=""||installed19("unet",unet4)!="");
  if(turbo)result["krea"]="底模  "+turbo4;
  if(installed19("checkpoints",ck)!=""&&family4(ck)!="KREA2")result["ckpt"]="底模  "+ck;
  if(installed19("loras",lo)!=""&&number19(get(row,"weight19"),out d)&&number19(get(row,"clip19"),out c)&&d>=0&&d<=2&&c>=0&&c<=2&&(turbo?family4(lo)!="SDXL":family4(lo)!="KREA2"))
   result["lora"]="LoRA  "+lo+"   Model "+d+(turbo?"":" / CLIP "+c);
  if(sizesRC10.Contains(get(row,"resolution19")))result["size"]="尺寸  "+get(row,"resolution19");
  if(int.TryParse(get(row,"steps"),out steps)&&steps>0&&steps<=100)result["steps"]="步数  "+steps;
  if(number19(get(row,"cfg"),out d)&&d>=1&&d<=20&&d*10==decimal.Truncate(d*10))result["cfg"]="CFG  "+d;
  if(ulong.TryParse(get(row,"seed"),System.Globalization.NumberStyles.None,invRC10,out n))result["seed"]="种子  "+n;
  if(supportsPost19(row))result["post"]="细化种子、降噪和原文  ·  "+get(row,"post19_seed");
  if(!string.IsNullOrWhiteSpace(get(row,"positive")))result["positive"]="正向原文";
  if(row.ContainsKey("negative"))result["negative"]="负向原文";
  return result;
 }
 bool confirmReplay19(Form parent,D row){
  if(get(row,"job")!=""){
   string message="恢复底图方案和底图种子，数量设为 1。";
   if(get(row,"stage")=="成品")message+=supportsPost19(row)?"\r\n同时恢复细化种子、降噪和两栏细化原文。可在原文直通中修改。":"\r\n细化记录缺失或与本版不兼容，将沿用底图方案中的细化设置。";
   if(MessageBox.Show(parent,message+"\r\n替换当前草稿吗？","复用参数",MessageBoxButtons.OKCancel)!=DialogResult.OK)return false;
   replay10(row);return true;
  }
  var available=available19(row);
  if(available.Count==0){MessageBox.Show(parent,"没有可明确复用的单一采样器参数。");return false;}
  using(var form=new Form{Text="PNG 参数 · 选择可恢复的字段",Font=Font,BackColor=bg,Size=new Size(px(740),px(630)),StartPosition=FormStartPosition.CenterParent}){
   var root=grid(form,new float[]{100},new float[]{-94,54,46,-53});
   string warn19=(available.ContainsKey("ckpt")||available.ContainsKey("krea")?"":"原底模不可复用，默认 WAI v170。")+(get(row,"lora_name")!=""&&!available.ContainsKey("lora")?"原 LoRA 不可复用。":"");
   label(root,warn19+"只用勾选值替换草稿。未选项采用默认值。原图控制与输入图不迁移。底图降噪 1。"+(available.ContainsKey("krea")?"勾选 KREA2 时用 euler / simple。":"SDXL 用 dpmpp_2m / karras。"));
   var fields=grid(root,new float[]{100},Enumerable.Repeat(1f,available.Count).ToArray());
   var checks=available.ToDictionary(k=>k.Key,k=>put(fields,new Tick{Text=k.Value.ToString(),Checked=true}));
   foreach(var t in checks.Values)tip.SetToolTip(t,t.Text);
   var note=box(root,true);note.ReadOnly=true;note.Text=replayInfo19(row);
   var buttons=grid(root,new float[]{50,50},new float[]{100});
   btn(buttons,"取消",form.Close);btn(buttons,"复用选中参数",()=>{
    var keys=checks.Where(k=>k.Value.Checked).Select(k=>k.Key).ToArray();
    if(keys.Length==0)return;
    try{external19(row,keys);form.DialogResult=DialogResult.OK;}catch(Exception ex){MessageBox.Show(form,ex.Message);}
   },true);
   return form.ShowDialog(parent)==DialogResult.OK;
  }
 }
 void external19(D row,string[] fields){
  var choices=available19(row);
  if(fields.Length==0||fields.Any(k=>!choices.ContainsKey(k)))throw new InvalidDataException("模型文件或参数已改变，请刷新作品库。");
  if(choices.ContainsKey("krea")&&fields.Contains("lora")&&!fields.Contains("krea"))throw new InvalidDataException("复用 KREA2 角色时请同时选择 KREA2 底模。");
  bool turbo=fields.Contains("krea");
  var a=new[]{turbo?turbo4:fields.Contains("ckpt")?get(row,"base19").Replace('/','\\'):waiRC10,fields.Contains("size")?get(row,"resolution19"):sizesRC10[0],"0","1",fields.Contains("steps")?get(row,"steps"):turbo?"8":"30",fields.Contains("cfg")?get(row,"cfg"):turbo?"1":"4","23",fields.Contains("seed")?get(row,"seed"):"随机"};
  var entries=checkedLock19(fields.Where(k=>k=="positive"||k=="negative").ToDictionary(k=>k,k=>(object)get(row,k)));
  if(fields.Contains("post"))restorePost19(row,a,entries);
  string raw=J().Serialize(a);checkedRC10(raw);checkedLock19(entries);
  load6(new[]{"","","",""});mask84=source84=ref84=maskKey19="";syncRC10(raw);
  if(fields.Contains("lora")){
   modelFile=installed19("loras",get(row,"lora19"));name=Path.GetFileNameWithoutExtension(modelFile);
   strength=weight24(get(row,"weight19"));clipWeight=weight24(get(row,"clip19"));
  }
  lock19(entries);render();
 }


}

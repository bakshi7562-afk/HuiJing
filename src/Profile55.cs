using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Drawing;
using System.Windows.Forms;
using System.Security.Cryptography;
using System.Collections.Generic;
using D=System.Collections.Generic.Dictionary<string,object>;

partial class Studio{
 static string hex55(byte[] h){return BitConverter.ToString(h).Replace("-","").ToLowerInvariant();}
 static string hash55(string path){
  if(String.IsNullOrEmpty(path)||!Path.IsPathRooted(path)||path.StartsWith(@"\\")||path.StartsWith("//")||!File.Exists(path))
   throw new InvalidDataException("角色或立绘文件不可用。请用本机文件重新绑定。");
  using(var s=File.OpenRead(path))using(var sha=SHA256.Create())return hex55(sha.ComputeHash(s));
 }
 string key55(){
  if(!File.Exists(modelFile)||String.IsNullOrWhiteSpace(protectedWords))throw new InvalidDataException("请先选择角色 LoRA 并确认触发词。");
  using(var sha=SHA256.Create()){
   string key=Path.GetFullPath(modelFile).ToUpperInvariant()+"\n"+protectedWords.Trim();
   return Path.Combine(dir,"identity55",hex55(sha.ComputeHash(Encoding.UTF8.GetBytes(key)))+".json");
  }
 }
 // Only coordinates and the hand-painted matte are embedded. Use a local
 // historical picture after matching the stored digest of both files.
 D example55(){
  string token=Path.GetFileName(modelFile)=="endfield_si.safetensors"?"si55":Path.GetFileName(modelFile)=="wuwa_phoebe.safetensors"?"phoebe55":"";
  if(token=="")return null;
  using(var f=typeof(Studio).Assembly.GetManifestResourceStream(token)){
   if(f==null)return null;
   using(var reader=new StreamReader(f)){
    var data=J().Deserialize<D>(reader.ReadToEnd());
    if(get(data,"trigger")!=protectedWords.Trim())return null;
    data["file"]=Path.Combine(home,"input",Path.GetFileName(get(data,"file")));
    return data;
   }
  }
 }
 void applyExample55(){
  var d=example55();
  if(d==null||hash55(modelFile)!=get(d,"modelHash")||hash55(get(d,"file"))!=get(d,"sha256"))
   throw new InvalidDataException("本地图片或角色不匹配，请绑定自己的立绘。");
  if(File.Exists(key55()))throw new InvalidDataException("已有档案。请用修改立绘选区或绑定本地图，样例不会覆盖已有档案。");
  write55(get(d,"file"),J().Deserialize<int[]>(J().Serialize(d["points"])),get(d,"kind"),Convert.FromBase64String(get(d,"mask")),get(d,"sha256"));
 }
 D profile55(bool verify){
  var path=key55();
  if(!File.Exists(path))throw new InvalidDataException("此角色尚未绑定立绘。请先选择本地图片。");
  var d=J().Deserialize<D>(File.ReadAllText(path,Encoding.UTF8));
  if(d==null||get(d,"version")!="1"||get(d,"role")!=Path.GetFileName(modelFile)||get(d,"trigger")!=protectedWords.Trim()
   ||!new[]{"horns","hat","detail"}.Contains(get(d,"kind"))||!d.ContainsKey("points")||get(d,"mask")=="")
   throw new InvalidDataException("身份档案与角色不一致，请重新绑定。");
  if(verify&&(hash55(get(d,"file"))!=get(d,"sha256")||hash55(modelFile)!=get(d,"modelHash")))
   throw new InvalidDataException("已绑定的 LoRA 或立绘发生变化，请重新绑定。");
  return d;
 }
 void write55(string file,int[] points,string kind,byte[] mask,string digest){
  string path=key55();
  if(hash55(file)!=digest)throw new InvalidDataException("标记时图片发生变化，请重新选择。");
  var d=new D{{"version",1},{"role",Path.GetFileName(modelFile)},{"trigger",protectedWords.Trim()},
   {"modelHash",hash55(modelFile)},{"file",file},{"sha256",digest},{"points",points},{"kind",kind},{"mask",Convert.ToBase64String(mask)}};
  Directory.CreateDirectory(Path.GetDirectoryName(path));
  var tmp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
  try{
   File.WriteAllText(tmp,J().Serialize(d),new UTF8Encoding(false));
   if(File.Exists(path))File.Replace(tmp,path,null);else File.Move(tmp,path);
  }finally{if(File.Exists(tmp))File.Delete(tmp);}
 }
 static string caption55(string kind){return kind=="horns"?"双角":kind=="hat"?"宽檐帽":"局部发饰";}
 bool focus56,accent56;
 // Local samples must match the role AND the bound portrait. Do not borrow
 // a costume accessory from a different user's portrait of the same LoRA.
 D localAccent56(D d,bool verify){
  var sample=example55();
  if(sample==null||get(d,"kind")!="hat"||get(sample,"sha256")!=get(d,"sha256")||get(d,"modelHash")!=get(sample,"modelHash"))return null;
  using(var stream=typeof(Studio).Assembly.GetManifestResourceStream("accent56"))
  using(var reader=new StreamReader(stream)){
   var obj=J().Deserialize<D>(reader.ReadToEnd());
   if(get(obj,"role")!=get(d,"role"))return null;
   string file=Path.Combine(home,"input",Path.GetFileName(get(obj,"file")));
   obj["file"]=file;
   if(verify&&hash55(file)!=get(obj,"sha256"))throw new InvalidDataException("菲比配饰参考有变化，请取消配饰复原。");
   return obj;
  }
 }
 string clear55="";
 bool bind55(Form parent,string file,bool edit,string prior=null,Action<string> cleanup=null){
  bool remove=cleanup!=null;
  key55();
  string digest=hash55(file);
  if(new FileInfo(file).Length>(64L<<20))throw new InvalidDataException("立绘上限 64 MB。");
  using(var img=Image.FromFile(file)){
   if((long)img.Width*img.Height>32000000||img.PropertyIdList.Contains(274)&&img.GetPropertyItem(274).Value[0]!=1)
    throw new InvalidDataException("请用方向正常且不超过 3200 万像素的立绘。");
  }
  D d=edit?profile55(true):null;
  string kind=d==null?featureSet54(true).crest:get(d,"kind");
  using(var w=new Form{Text=remove?"原图旧饰 · 标记需要弱化的区域":"立绘标记 · "+Path.GetFileName(modelFile),Font=Font,BackColor=bg,
   Size=new Size(px(930),px(690)),MinimumSize=new Size(px(685),px(495)),StartPosition=FormStartPosition.CenterParent}){
   var l=grid(w,new float[]{100},new float[]{-48,100,-54,-48,-48});
   var instruction=label(l,"只涂需要借用的角、帽子、发饰和相连发丝。避开五官和背景。左键涂，右键擦，滚轮放大，中键移动。");
   var surf=put(l,new Surface84());surf.init(file,remove?prior:d==null?"":get(d,"mask"));
   if(remove)instruction.Text="仅涂原图残留的花饰或别针。只处理已选人区域，避开脸和手。清空并保存可取消。";
   surf.radius=Math.Max(4,Math.Min(surf.scene.Width,surf.scene.Height)/50);
   w.FormClosed+=(o,e)=>surf.reset84();
   var tools=grid(l,new float[]{28,18,18,18,18},new float[]{100});
   var shape=put(tools,new SoftCombo{DropDownStyle=ComboBoxStyle.DropDownList});
   shape.Items.AddRange(new[]{"双角与角根","完整宽檐帽","局部发饰"});
   shape.SelectedIndex=kind=="horns"?0:kind=="hat"?1:2;
   shape.Enabled=!remove;
   if(remove){shape.Items.Clear();shape.Items.Add("旧饰弱化");shape.SelectedIndex=0;}
   var brush=btn(tools,"画笔 ⇄ 围选",()=>{});
   brush.Click+=(o,e)=>{surf.path51.Clear();surf.tool51=surf.tool51==5?0:5;brush.Text=surf.tool51==5?"围选 ⇄ 画笔":"画笔 ⇄ 围选";
    instruction.Text=surf.tool51==5?"沿轮廓左键逐点标记，右键闭合并填充。切换画笔会丢弃未闭合点。":"左键涂，右键擦。滚轮缩放，中键平移。尽量包括饰物与头发连接处，避开脸和背景。";surf.Invalidate();};
   btn(tools,"撤销",()=>surf.undo());btn(tools,"重做",()=>surf.redo53());btn(tools,"清空",()=>surf.set(null,true));
   var controls=grid(l,new float[]{18,18,22,42},new float[]{100});
   btn(controls,"笔尖 −",()=>{surf.radius=Math.Max(2,surf.radius*2/3);surf.Invalidate();});
   btn(controls,"笔尖 +",()=>{surf.radius=Math.Min(200,surf.radius*3/2);surf.Invalidate();});
   btn(controls,"适应窗口",()=>surf.resetView53());
   label(controls,Path.GetFileName(file));
   var bottom=grid(l,new float[]{32,25,43},new float[]{100});
   int[] marks=d==null?null:J().Deserialize<int[]>(J().Serialize(d["points"]));
   var remark=btn(bottom,"重新标记五官",()=>{var a=mark34(w,surf.scene,marks);if(a!=null)marks=a;});
   remark.Enabled=!remove;
   w.CancelButton=btn(bottom,"取消",()=>w.Close());
   btn(bottom,remove?"应用旧饰标记":"保存此角色档案",()=>{
    if(surf.path51.Count>0){instruction.Text="请先右键闭合多边形，或撤销未完成的点。";return;}
    if(remove){cleanup(surf.valid()?Convert.ToBase64String(surf.bytes()):"");w.DialogResult=DialogResult.OK;w.Close();return;}
    if(!surf.valid()){instruction.Text="请涂出角色头饰，保留其余部分。";return;}
    try{
     string k=new[]{"horns","hat","detail"}[shape.SelectedIndex];
     write55(file,marks,k,surf.bytes(),digest);w.DialogResult=DialogResult.OK;w.Close();
    }catch(Exception ex){instruction.Text=ex.Message;}
   },true);
   w.Shown+=(o,e)=>{if(!remove&&marks==null){marks=mark34(w,surf.scene,null);if(marks==null)w.Close();}};
   return w.ShowDialog(parent)==DialogResult.OK;
  }
 }
}

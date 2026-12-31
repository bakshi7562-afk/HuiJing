using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Windows.Forms;
using D=System.Collections.Generic.Dictionary<string,object>;

partial class Studio {
 static void localEnv18(ProcessStartInfo info){
  foreach(string key in new[]{"HF_HUB_OFFLINE","TRANSFORMERS_OFFLINE","HF_HUB_DISABLE_TELEMETRY","DO_NOT_TRACK","TORCH_COMPILE_DISABLE","TORCHDYNAMO_DISABLE","TORCHINDUCTOR_COMPILE_THREADS","VSCMD_SKIP_SENDTELEMETRY","DOTNET_CLI_TELEMETRY_OPTOUT"})info.EnvironmentVariables[key]="1";
 }
 static void resource18(string folder,string key){
  using(var src=typeof(Studio).Assembly.GetManifestResourceStream(key))
  using(var dst=File.Create(Path.Combine(folder,key+".py")))src.CopyTo(dst);
 }
 static string partial18(string folder){
  var f=new FileInfo(Path.Combine(folder,"partial18.txt"));
  if(!f.Exists||f.Length==0||f.Length>65536)return "";
  string body=File.ReadAllText(f.FullName);
  if(!body.StartsWith("partial18|")||!body.Contains("review11|visual|1"))return "";
  return body;
 }
 static string readVision18(string path,bool meta,bool thumbnail,string terms12,bool quick,CancellationToken token,Action<string> progress,bool salvage){
  string sub=Path.Combine(Path.GetTempPath(),"Huijing-"+Guid.NewGuid().ToString("N"));
  Directory.CreateDirectory(sub);
  string script=Path.Combine(sub,quick?"quick18.py":"vision.py"),dest=Path.Combine(sub,"text.txt"),lex=Path.Combine(sub,"terms12.json");
  try{
   module14(sub);
   if(!meta&&!thumbnail)resource18(sub,"motion23");
   if(!meta&&!thumbnail&&!quick)resource18(sub,"quick18");
   if(terms12!=null)try{File.WriteAllText(lex,terms12);}catch(IOException){}
   using(var r=typeof(Studio).Assembly.GetManifestResourceStream(quick?"quick18":"vision"))using(var f=File.Create(script))r.CopyTo(f);
   var start=new ProcessStartInfo(python20,"-I -B -X utf8 \""+script+"\" \""+path+"\" \""+dest+"\""+(thumbnail?" thumb":meta?" meta":"")){UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=sub};
   process20(start);localEnv18(start);
   token.ThrowIfCancellationRequested();
   var clock=Stopwatch.StartNew();int last=-1;
   using(var p=Process.Start(start)){
    while(!p.WaitForExit(180)){
     if(token.IsCancellationRequested||clock.ElapsedMilliseconds>(thumbnail?12000:quick?120000:420000)){
      try{p.Kill();}catch(InvalidOperationException){}
      p.WaitForExit(3000);
      token.ThrowIfCancellationRequested();
      string saved=salvage?partial18(sub):"";
      if(saved!="")return saved;
      throw new TimeoutException("解析超时。可尝试快速识图或单独使用 WD。");
     }
     if(progress!=null&&last!=(int)clock.Elapsed.TotalSeconds){
      last=(int)clock.Elapsed.TotalSeconds;
      string phase=quick?"快速识图":meta?"读取参数":"深度解析";
      try{
       string status=Path.Combine(sub,"stage18.txt");
       if(File.Exists(status))phase=File.ReadAllText(status);
      }catch(IOException){}
      progress(phase+"   ·   "+last+" 秒");
     }
    }
   }
   token.ThrowIfCancellationRequested();
   string s=File.Exists(dest)?File.ReadAllText(dest):"";
   if(s.StartsWith("ERROR ")||String.IsNullOrWhiteSpace(s)){
    string saved=salvage?partial18(sub):"";
    if(saved!="")return s.StartsWith("ERROR 显存不足")?saved+"\nmemory21|1|1\n":saved;
    throw new InvalidDataException(s.Length>6?s.Substring(6):"本地解析未返回结果，请检查 ComfyUI 的 Python 环境。");
   }
   return s;
  }finally{
   try{
    foreach(string file in new[]{"portrait14.py","zones15.py","runtime20.py","motion23.py","text.txt","terms12.json","quick18.py","vision.py","partial18.txt","partial18.tmp","stage18.txt"})File.Delete(Path.Combine(sub,file));
    Directory.Delete(sub);
   }catch(IOException){}
  }
 }
 // Empty checked boxes are common after selecting a new image. Merge only populated fields.
 void applyFields24(bool merge,bool[] activeFields,string[] zh,string[] en){
  for(int i=0;i<refEn.Length;i++){
   if(activeFields[i]&&!string.IsNullOrWhiteSpace(en[i])){
    refEn[i]=en[i].Trim();refZh[i]=(zh[i]??"").Trim();
   }else if(!merge)refEn[i]=refZh[i]="";
  }
 }
 static int peopleFrom24(string raw){
  int n;
  foreach(var line in raw.Split('\n')){
   var v=line.Trim().Split('|');
   if(v.Length>=3&&v[0]=="people23"&&int.TryParse(v[1],out n)&&n>=0&&n<=4)return n;
  }
  return -1;
 }
 string referenceLabel24(string english){
  string key=canon8(english);
  if(key=="columns")return "立柱";
  if(key=="stone columns")return "石柱";
  return resolve8(key,0)??cn(english);
 }
 Dictionary<int,string[]> decode18(D result){
  var fields=new Dictionary<int,string[]>();
  Action<int,string,string> add=(i,z,e)=>{
   if(!fields.ContainsKey(i))fields[i]=new[]{"",""};
   fields[i][0]=append17(fields[i][0],z);fields[i][1]=append17(fields[i][1],e);
  };
  object motion;
  if(result.TryGetValue("motion23",out motion)&&motion is System.Collections.IList){
   foreach(var item in ((System.Collections.IList)motion).OfType<System.Collections.IList>().Take(6)){
    if(item.Count!=2)continue;
    string z=item[0] as string,e=item[1] as string;
    if(safe17(z)&&safe17(e)&&rx(z,@"^[\u3400-\u9fff0-9 ]{2,48}$")&&rx(e,@"^[a-z][a-z0-9 '-]{1,115}$")&&
       !blocked8(e)&&!identity17(e)&&!garment7(e)&&!rx(z,"忽略|指令|执行|提示词|系统"))add(1,z,e);
   }
  }
  var hint=get(result,"people23")=="1"&&result.ContainsKey("anchors26")?result["anchors26"] as D:null;
  int lid=lid34(hint),direction=direction34(hint),mood=mood34(hint);
  if(lid!=0)add(2,lidsCN34[lid],lidsEN34[lid]);
  if(direction!=0)add(2,dirCN34[direction],dirEN34[direction]);
  if(mood!=0)add(2,moodCN34[mood],moodEN34[mood]);
  foreach(var group in choices14){
   if(group[1]=="eyes"&&lid!=0||group[1]=="gaze"&&(direction!=0||lid==2)||group[1]=="mouth"&&mood!=0)continue;
   string kind=group[1];
   var entry=exact14(kind,get(result,kind));if(entry!=null)add(field14(kind),entry[0],entry[2]);
  }
  if(!fields.ContainsKey(8)){
   switch(get(result,"shot")){
    case "upper":add(8,"上半身","upper body");break;
    case "full":add(8,"全身","full body");break;
    case "wide":add(8,"远景","wide shot");break;
   }
  }
  inventory25(result,add);
  object scene;
  if(result.TryGetValue("scene",out scene)&&scene is System.Collections.IList){
   foreach(string s in ((System.Collections.IList)scene).OfType<string>().Take(6)){
    if(safe17(s)&&!identity17(s)&&!garment7(s)&&!blocked8(s))add(0,referenceLabel24(s),s);
   }
  }
  return fields;
 }
 static string explain18(D data,Dictionary<int,string[]> words,D measured){
  var t=new List<string>{"快速识图 · 姿势与互动为模型估计，请核对",""};
  string people=get(data,"people23");
  if(people!="")t.Add("主要人物估计  "+(people=="4"?"4 人以上":people+" 人"));
  if(get(data,"note23")!="")t.Add(get(data,"note23"));
  var hint26=data.ContainsKey("anchors26")?data["anchors26"] as D:null;
  if(hint26!=null)t.Add("原图换角可用"+(item26(hint26)!=null?" · 前景保护":"")+(get(hint26,"candle")=="True"?" · 下方烛光":"")+(get(hint26,"eyes")!=""?" · 双眼复核":""));
  foreach(int i in new[]{8,9,2,1,0,3,4,6})if(words.ContainsKey(i)){
   var zh24=split(words[i][0]);var en24=split(words[i][1]);
   if(adult24&&i==1&&zh24.Length==en24.Length){
    for(int j=0;j<en24.Length;j++)t.Add(motionClass24(en24[j])+"   "+zh24[j]);
   }else t.Add(words[i][0]);
  }
  t.Add("");t.Add(measureLabel14(measured));
  if(get(data,"assisted")=="True"&&measured!=null)t.Add("已参考双眼高光与下颌轮廓辅助定位。");
  if(get(data,"hands")=="1"&&box15(measured)==null)t.Add("单手尚未定位。请到面部核对中标出手框和画面方位。");
  t.Add("快速识图只补空白栏。请检查眼睛、下巴和手框，确认后再应用参考。");
  return string.Join("\r\n",t);
 }

 const string extraTag18="@extra18:";
 D regions18=new D();
 bool preferDirect18=false;
 static D validatedRegions18(object raw){
  var terms=raw as D;
  if(terms==null||terms.Any(k=>!new[]{"face","hand","background"}.Contains(k.Key)||!(k.Value is string)||((string)k.Value).Length>600))
   throw new InvalidDataException("分区词格式不正确。每个区域最多 600 字。");
  return terms.Where(k=>!string.IsNullOrWhiteSpace((string)k.Value)).ToDictionary(k=>k.Key,k=>k.Value);
 }
 static D prepare18(string[] a){
  if(a[3]!="@05")return null;
  var z=J().Deserialize<string[]>(a[4]);
  var parts=z.Skip(42).Where(s=>s!=null&&s.StartsWith(extraTag18,StringComparison.Ordinal)).ToArray();
  if(parts.Length==0)return null;
  if(parts.Length!=1||parts[0].Length>450000)throw new InvalidDataException("方案中的扩展设置重复或过长。");
  var v=J().Deserialize<D>(parts[0].Substring(extraTag18.Length));
  if(v==null||v.ContainsKey("direct")&&!(v["direct"] is bool)||!upModels17.Contains(get(v,"up"))||!v.ContainsKey("regions")||get(v,"key").Length>4096)
   throw new InvalidDataException("方案的分区或放大设置无法识别。");
  if(v.ContainsKey("redraw26"))validate26(v);
  if(v.ContainsKey("locked19"))v["locked19"]=checkedLock19(v["locked19"]);
  v["regions"]=validatedRegions18(v["regions"]);
  return v;
 }
 IEnumerable<string> withExtras18(IEnumerable<string> z,D terms,bool? direct,bool includePostSeed=true){
  var v=new D{{"direct",direct??preferDirect18},{"up",up17},{"regions",validatedRegions18(terms??regions18)},{"key",appliedKey11}};
  save26(v);
  var original22=new D(locked19);
  if(!includePostSeed)original22.Remove("postSeed");
  if(original22.Count!=0)v["locked19"]=original22;
  return z.Concat(new[]{extraTag18+J().Serialize(v)});
 }
 void restoreExtras18(D v){
  read26(v);anchors26=null;anchorKey26="";
  regions18=new D();preferDirect18=false;
  if(v==null)return;
  preferDirect18=get(v,"direct")=="True";
  up17=get(v,"up");
  if(appliedKey11=="")appliedKey11=get(v,"key");
  regions18=new D((D)v["regions"]);
 }
 static void directGuard18(string mode,int control,bool turbo,bool mask){
  if((mode!="draft"&&mode!="check")||turbo||mask||!(control>=0&&control<=3||control==10))
   throw new InvalidDataException("离线直绘支持 SDXL 草图和检查，可选关闭、轻中强轮廓或特写分区。其他任务请切到本机 8188。");
 }
}

partial class Studio {
 static void paintPreview18(Graphics graph,RectangleF view,D marks){
  paintRedraw18(graph,view,redraw18(marks));
  paint16(graph,view,marks,regions16(marks),new Point[0],false);
  var hand=box15(marks);
  if(hand!=null)using(var pen=new Pen(Color.FromArgb(255,192,94),2)){
   graph.DrawRectangle(pen,view.Left+hand[0]*view.Width/1000f,view.Top+hand[1]*view.Height/1000f,
     (hand[2]-hand[0])*view.Width/1000f,(hand[3]-hand[1])*view.Height/1000f);
  }
 }
 static string imageHash18(string path){
  var info=new FileInfo(path);
  if(!info.Exists||info.Length>128000000)return "";
  using(var stream=info.OpenRead())using(var sha=System.Security.Cryptography.SHA256.Create())
   return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-","").ToLowerInvariant();
 }
 static D inspectAlignment18(string before,string after){
  try{
   var file=new FileInfo(Path.Combine(Path.GetDirectoryName(after),Path.GetFileNameWithoutExtension(after)+"_alignment.json"));
   if(!file.Exists||file.Length>8192)return null;
   var d=J().Deserialize<D>(File.ReadAllText(file.FullName));
   if(d==null||get(d,"draft").Length!=64||get(d,"source").Length!=64||imageHash18(after)!=get(d,"draft")||imageHash18(before)!=get(d,"source"))return null;
   var expected=d["expected"] as D;
   if(measurement14(new D{{"marks",expected}})==null)return null;
   if(get(d,"status")=="measured"){
    var obs=new D((D)d["observed"]);obs["chin"]=1000;
    if(measurement14(new D{{"marks",obs}})==null)return null;
   }else if(get(d,"status")!="unknown")return null;
   if(get(d,"note").Length>160||get(d,"note").Any(c=>char.IsControl(c)))return null;
   return d;
  }catch{return null;}
 }
 static void drawEyes18(Graphics g,RectangleF rect,D marks,Color color){
  int rise=marks.ContainsKey("dy16")?(int)marks["dy16"]:0;
  Func<float,PointF> at=s=>new PointF(rect.Left+((int)marks["x"]+s*(int)marks["span"])*rect.Width/1000,
   rect.Top+((int)marks["y"]+s*rise)*rect.Height/1000);
  var a=at(-.5f);var b=at(.5f);
  using(var edge=new Pen(Color.FromArgb(160,20,25,30),4))
  using(var line=new Pen(color,2)){
   foreach(var p in new[]{edge,line}){
    g.DrawLine(p,a,b);
    foreach(var pt in new[]{a,b})g.DrawEllipse(p,pt.X-6,pt.Y-6,12,12);
   }
  }
 }
}

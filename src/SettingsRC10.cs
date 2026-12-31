using System;
using System.IO;
using System.Linq;
using System.Globalization;
using System.Collections.Generic;
using D=System.Collections.Generic.Dictionary<string,object>;

partial class Studio {
 const string tagRC10="@drawRC10:";
 const string waiRC10="waiIllustriousSDXL_v170.safetensors";
 static readonly string[] sizesRC10={"1536 × 864","1344 × 896","1024 × 1024","896 × 1344","864 × 1536","1280 × 720","720 × 1280"};
 static readonly CultureInfo invRC10=CultureInfo.InvariantCulture;

 // A stored "0.9" must also mean 0.9 on a comma-decimal Windows installation.
 static bool parseWeight24(string raw,out decimal value){
  string text=(raw??"").Trim().Replace(',','.');
  return decimal.TryParse(text,NumberStyles.AllowLeadingSign|NumberStyles.AllowDecimalPoint,invRC10,out value);
 }
 static string weight24(string raw){
  decimal value;
  if(!parseWeight24(raw,out value))throw new InvalidDataException("LoRA 权重无效，请填写单个数值，例如 0.9。");
  return value.ToString(invRC10);
 }
 static string[] checkedRC10(string raw){
  var a=J().Deserialize<string[]>(raw);
  if(a==null||a.Length!=8||a.Any(x=>x==null))throw new InvalidDataException("绘图预设缺少必要字段");
  if(a[0]!=turbo4&&(!a[0].EndsWith(".safetensors",StringComparison.OrdinalIgnoreCase)||
     a[0].Split('\\','/').Any(x=>x.Trim()==""||x.Trim()!=x||x==".."||x=="."||x.IndexOfAny(Path.GetInvalidFileNameChars())>=0)))
   throw new InvalidDataException("预设底模名称无效，请重新选择");
  int ci,cnt,st,dn;decimal cf;ulong n;
  a[7]=a[7].Trim();
  if(a[7]=="")a[7]="随机";
  if(!sizesRC10.Contains(a[1])||!int.TryParse(a[2],out ci)||ci<0||ci>10||!int.TryParse(a[3],out cnt)||cnt<1||cnt>16||
    !int.TryParse(a[4],out st)||st<1||st>100||!int.TryParse(a[6],out dn)||dn<1||dn>100||
    !decimal.TryParse(a[5],NumberStyles.AllowDecimalPoint,invRC10,out cf)||cf<1||cf>20||
    (a[7]!="随机"&&!ulong.TryParse(a[7],NumberStyles.None,invRC10,out n)))throw new InvalidDataException("预设参数无效，请检查尺寸、种子和数值范围");
  if(a[0]==turbo4?ci!=0&&ci!=4&&ci!=9:ci==9)throw new InvalidDataException("结构控制与底模不兼容");
  return new[]{a[0],a[1],ci.ToString(),cnt.ToString(),st.ToString(),cf.ToString("0.############################",invRC10),dn.ToString(),a[7]};
 }
 bool zoneDefault22(){return smart&&refs!=""&&!tight&&interaction81()&&File.Exists(sourceImage)&&modelFile!=""&&mask84=="";}
 bool autoStill25(){
  if(!smart||compact20||mask84!=""||name!=""||modelFile!=""||role!=""||locked19.Count>0||
     !split(refEn[9]??"").Contains("no humans")||!split(refEn[8]??"").Contains("close-up of assorted objects")||
     split(refEn[3]??"").Count(x=>side25(id6(x)))<2||split(manual6()).Any(t=>role25(t)||shot6(id6(t))))return false;
  return File.Exists(sourceImage)&&!stale11()&&File.Exists(Path.Combine(home,@"models\controlnet\controlnet-canny-sdxl-1.0-fp16.safetensors"));
 }
 string[] defaults22(bool k){
  string control=k?"0":autoFace14()?(ready15()?"10":"2"):zoneDefault22()?"8":autoStill25()?"2":"0";
  return new[]{k?turbo4:waiRC10,sizesRC10[size20(bestSize14())],control,"1",k?"8":"30",k?"1":"4","23",seed};
 }
 string[] parametersRC10(){
  return restore10!=""?checkedRC10(restore10):defaults22(want4());
 }
 void syncRC10(string raw){
  var a=checkedRC10(raw);
  restore10=J().Serialize(a);seed=a[7];pref4=a[0]==turbo4?turbo4:"SDXL";
 }
 void optionsRC10(string arch,string initial){
  if(pref4!=arch)restore10="";
  pref4=arch;seed=initial.Trim();
  if(restore10!=""){var a=checkedRC10(restore10);a[7]=seed;syncRC10(J().Serialize(a));}
 }
 static string planPresetRC10(string[] a){
  if(a[3]!="@05")return "";
  var tags=a.Skip(5).Where(x=>x.StartsWith(tagRC10,StringComparison.Ordinal)).ToArray();
  if(tags.Length==0)return "";
  if(tags.Length!=1)throw new InvalidDataException("方案含有多个绘图预设");
  return J().Serialize(checkedRC10(tags[0].Substring(tagRC10.Length)));
 }
 string snapshot10(string presetOverride=null,D terms18=null,bool? direct=null,bool includePostSeed=true){
  string raw=presetOverride??restore10;
  var a=raw==""?null:checkedRC10(raw);
  string family=a==null?pref4:a[0]==turbo4?turbo4:"SDXL";
  var z=refZh.Concat(refEn).Concat(new[]{modelFile,a==null?seed:a[7],strength,clipWeight,taskMode,protectedWords,sourceImage,palette,cropFilter?"1":"0",smart?"1":"0",useColors?"1":"0",locked83});
  if(family!="自动")z=z.Concat(new[]{family});
  z=withExtras18(withFace14(z),terms18,direct,includePostSeed);
  var plan=new[]{name,role,custom.Text,"@05",J().Serialize(z.ToArray())}.Concat(selected.Select(x=>weights.ContainsKey(x)?x+"|"+weights[x]:x).DefaultIfEmpty("")).ToList();
  if(selected.Count>0)plan.Add(tag13+J().Serialize(selected.Select(capture13).ToArray()));
  if(a!=null)plan.Add(tagRC10+J().Serialize(a));
  return J().Serialize(plan);
 }
 string postRC10(string dim,string percent,string initial){
  var wh=dim.Split('×').Select(int.Parse).ToArray();
  double scale=2560.0/wh.Max();
  string target=string.Join("×",wh.Select(v=>(16*(int)Math.Round(v*scale/16)).ToString()));
  return "用 "+Path.GetFileNameWithoutExtension(up17)+" 放大后缩至 "+target+"。再用 "+unet4+" 图生图，不重复加载 LoRA，10 steps，CFG 1，euler / simple，denoise "+(decimal.Parse(percent,invRC10)/100m).ToString("0.##",invRC10)+"，细化 Seed "+(postSeed19()==""?initial:postSeed19())+"。\r\n细化正向\r\n"+krea()+"\r\n细化负向\r\n"+refineNeg61();
 }
 string baseRC10(string[] a){
  bool k=a[0]==turbo4,compare=taskMode=="对照实验";
  string s=(k?unet4+"，CLIP "+te4+"（type krea2），VAE "+vae4:a[0])+"，"+a[1].Replace(" ","")+"，"+a[4]+" steps，CFG "+a[5]+(k?"，euler / simple":"，dpmpp_2m / karras")+"，denoise 1，Seed "+(compare&&a[7]=="随机"?"74037":a[7]);
  if(!compare&&a[3]!="1")s+="\r\n候选 "+a[3]+" 张，种子从起始值逐张加 1，随机时只抽取一次起始值。";
  if(a[2]!="0"){
   var controls=new[]{"","Canny 0.25","Canny 0.45","Canny 0.65",k?"KREA2 姿势 "+pose4:"OpenPose 0.70","OpenPose 0.65 + Canny 0.25","深度 0.55","IP-Adapter 风格","分区轮廓换角","KREA2 参考编辑 "+edit4,"特写分区 · SDXL"};
   if(a[2]=="10")s+="\r\n特写分区使用本地分区图，需在绘境内执行。";
   s+="\r\n结构控制 "+controls[int.Parse(a[2])]+"，参考图 "+(sourceImage==""?"未提供":sourceImage)+"。缺少参考图、控制模型或对应流程时停止。";
  }
  return s;
 }
 static Dictionary<string,string> stampsRC10(IEnumerable<string> paths){
  var marks=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
  foreach(var f in paths.Where(x=>!string.IsNullOrWhiteSpace(x))){
   var info=new FileInfo(f);
   if(!info.Exists)throw new IOException("文件不存在，请检查队列设置 · "+info.Name);
   marks[info.FullName]=info.Length+"|"+info.LastWriteTimeUtc.Ticks;
  }
  return marks;
 }
 static void guardRC10(D job){
  guardMask19(job);
  if(job.ContainsKey("wai27"))validate27(job["wai27"] as D,checkedRC10(get(job,"preset10"))[0],true);
  if(job.ContainsKey("refKey11"))requireSource11(get(job,"reference"),get(job,"refKey11"));
  if(!job.ContainsKey("filesRC10"))return;
  var marks=(Dictionary<string,string>)job["filesRC10"];
  foreach(var p in stampsRC10(marks.Keys))if(marks[p.Key]!=p.Value)
   throw new IOException("文件已变化，请移除该项并重新加入队列 · "+Path.GetFileName(p.Key));
 }
}

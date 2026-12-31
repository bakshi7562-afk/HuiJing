using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.IO.Compression;
using System.Text;
using D=System.Collections.Generic.Dictionary<string,object>;
partial class Studio {
 const int photoLimit18=64*1024*1024, planLimit18=4000000;
 static readonly string[] types18={".png",".jpg",".jpeg",".bmp",".webp"};
 static string[] relocate18(string[] plan,string path,string token){
  validate9(plan);
  if(plan[3]!="@05")throw new InvalidDataException("请使用新版方案。");
  var row=J().Deserialize<string[]>(plan[4]);
  if(row.Length<43||row.Skip(42).Contains("maskRC2"))throw new InvalidDataException("局部换角蒙版方案请继续使用 JSON。");
  if(!string.IsNullOrEmpty(row[30])){
   string library=Path.GetFullPath(home+@"\models\loras\");
   string model=Path.GetFullPath(row[30]);
   if(!model.StartsWith(library,StringComparison.OrdinalIgnoreCase)||!model.EndsWith(".safetensors",StringComparison.OrdinalIgnoreCase))
    throw new InvalidDataException("请使用本机 ComfyUI 默认 LoRA 目录下的模型。");
  }
  row[36]=path;
  for(int i=42;i<row.Length;i++){
   if(row[i]==null)throw new InvalidDataException("不完整的扩展设置。");
   string tag=row[i].StartsWith(mark14,StringComparison.Ordinal)?mark14:row[i].StartsWith(extraTag18,StringComparison.Ordinal)?extraTag18:"";
   if(tag=="")continue;
   D value=J().Deserialize<D>(row[i].Substring(tag.Length));
   if(value==null)throw new InvalidDataException("未找到有效的参考图设置。");
   if(tag==extraTag18)value["key"]=token;
   else if(value.ContainsKey("marks"))value["source"]=token;
   row[i]=tag+J().Serialize(value);
  }
  var copy=(string[])plan.Clone();copy[4]=J().Serialize(row);return copy;
 }
 static byte[] readMember18(ZipArchiveEntry entry,int limit){
  if(entry==null||entry.Length<1||entry.Length>limit)throw new InvalidDataException("方案文件大小不合适。");
  using(var s=entry.Open()){
   var data=new byte[(int)entry.Length];
   for(int i=0;i<data.Length;){
    int n=s.Read(data,i,data.Length-i);
    if(n==0)throw new InvalidDataException("方案文件不完整。");i+=n;
   }
   if(s.ReadByte()!=-1)throw new InvalidDataException("方案包含多余数据。");
   return data;
  }
 }
 static string content18(byte[] data){
  using(var sha=System.Security.Cryptography.SHA256.Create())return BitConverter.ToString(sha.ComputeHash(data)).Replace("-","").ToLowerInvariant();
 }
 static void checkHeader18(string ext,byte[] image){
  if(!types18.Contains(ext)||image.Length<16)throw new InvalidDataException("图片格式不支持。");
  string magic=BitConverter.ToString(image,0,8);
  if(ext==".png"?magic=="89-50-4E-47-0D-0A-1A-0A":
    ext==".webp"?magic.StartsWith("52-49-46-46-")&&Encoding.ASCII.GetString(image,8,4)=="WEBP":
    ext==".bmp"?magic.StartsWith("42-4D-"):magic.StartsWith("FF-D8-FF-"))return;
  throw new InvalidDataException("图片内容与文件格式不符。");
 }
 static void replaceFile18(string file,Action<Stream> write){
  var temp=file+"."+Guid.NewGuid().ToString("N")+".tmp";
  try{
   using(var stream=new FileStream(temp,FileMode.CreateNew,FileAccess.Write))write(stream);
   if(File.Exists(file))File.Replace(temp,file,null);else File.Move(temp,file);
  }finally{if(File.Exists(temp))File.Delete(temp);}
 }
 void saveReference18(string file){
  if(mask84!="")throw new InvalidDataException("局部换角蒙版请另存为普通 JSON 方案。");
  if(!File.Exists(sourceImage)||stale11())throw new IOException("请先应用有效的参考图。");
  var f=new FileInfo(sourceImage);
  if(f.Length>photoLimit18||f.FullName.StartsWith(@"\\")||new DriveInfo(f.FullName.Substring(0,1)).DriveType!=DriveType.Fixed)
   throw new IOException("请选择不超过 64 MB 的本机图片。");
  string ext=f.Extension.ToLowerInvariant();
  var img=File.ReadAllBytes(f.FullName);checkHeader18(ext,img);
  if(stale11())throw new IOException("参考图已更换，请重新选择。");
  string hash=content18(img);
  var plan=relocate18(J().Deserialize<string[]>(snapshot10()),"reference"+ext,hash);
  var meta=Encoding.UTF8.GetBytes(J().Serialize(new D{{"format","Huijing18"},{"hash",hash},{"plan",plan}}));
  if(meta.Length>planLimit18)throw new IOException("方案内容过大，请减少词条。");
  replaceFile18(file,stream=>{
   using(var zip=new ZipArchive(stream,ZipArchiveMode.Create,true)){
    using(var s=zip.CreateEntry("plan.json").Open())s.Write(meta,0,meta.Length);
    using(var s=zip.CreateEntry("reference"+ext,CompressionLevel.NoCompression).Open())s.Write(img,0,img.Length);
   }
  });
 }
 void openReference18(string file){
  if(new FileInfo(file).Length>photoLimit18+planLimit18+65536)throw new IOException("方案文件过大。");
  using(var stream=File.OpenRead(file))
  using(var zip=new ZipArchive(stream,ZipArchiveMode.Read)){
   if(zip.Entries.Count!=2)throw new InvalidDataException("含图方案应包含一份设置和一张参考图。");
   var entry=zip.Entries.Single(e=>types18.Any(ex=>e.FullName=="reference"+ex));
   string ext=Path.GetExtension(entry.FullName);
   var settings=J().Deserialize<D>(new UTF8Encoding(false,true).GetString(readMember18(zip.GetEntry("plan.json"),planLimit18)));
   if(settings==null||get(settings,"format")!="Huijing18")throw new InvalidDataException("含图方案格式不兼容。");
   var plan=J().ConvertToType<string[]>(settings["plan"]);
   var data=readMember18(entry,photoLimit18);
   checkHeader18(ext,data);
   string digest=content18(data);
   if(get(settings,"hash")!=digest)throw new InvalidDataException("内嵌参考图已损坏，未载入。");
   string store=Path.Combine(dir,"references18"),local=Path.Combine(store,digest+ext);
   var checkedPlan=relocate18(plan,local,digest);
   prepare14(checkedPlan);prepare18(checkedPlan);planPresetRC10(checkedPlan);prepare13(checkedPlan);
   Directory.CreateDirectory(store);
   if(!File.Exists(local))using(var output=new FileStream(local,FileMode.CreateNew,FileAccess.Write))output.Write(data,0,data.Length);
   if(imageHash18(local)!=digest)throw new IOException("已缓存的参考图内容发生变化，未覆盖。");
   importRC(relocate18(plan,local,sourceKey9(local)));
  }
 }
}

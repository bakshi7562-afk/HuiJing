using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Drawing.Imaging;
using System.Collections.Generic;
using D=System.Collections.Generic.Dictionary<string,object>;
partial class Studio {
 string maskKey19="";
 static void checkMask19(string raw,bool checkArea){
  if(string.IsNullOrEmpty(raw)||raw.Length>8000000)throw new InvalidDataException("局部换角蒙版为空或过大。");
  byte[] bytes;
  try{bytes=Convert.FromBase64String(raw);}catch(FormatException){throw new InvalidDataException("局部换角蒙版编码无效。");}
  checkHeader18(".png",bytes);
  Func<int,long> u=i=>((long)bytes[i]<<24)+((long)bytes[i+1]<<16)+((long)bytes[i+2]<<8)+bytes[i+3];
  if(bytes.Length<33||u(16)<1||u(20)<1||u(16)>5000000||u(16)*u(20)>5000000)
   throw new InvalidDataException("蒙版尺寸无效。");
  using(var ms=new MemoryStream(bytes))using(var image=new Bitmap(ms)){
   if(image.RawFormat.Guid!=ImageFormat.Png.Guid||(long)image.Width*image.Height>5000000)throw new InvalidDataException("蒙版无效。");
   if(checkArea)using(var canvas=new Surface84()){
    canvas.mask=new Bitmap(image.Width,image.Height,PixelFormat.Format24bppRgb);
    canvas.set(image,false);
    if(!canvas.valid())throw new InvalidDataException("蒙版必须包含重绘区域和保留背景。");
   }
  }
 }
 static void guardMask19(D task){
  if(!task.ContainsKey("mask84"))return;
  var path=get(task,"source");
  if(path==""||!File.Exists(path)||!string.Equals(path,get(task,"reference"),StringComparison.OrdinalIgnoreCase))
   throw new IOException("局部换角原图与任务不匹配。");
  checkMask19(get(task,"mask84"),true);
 }
 // RC17 only skips an optional family and a single face block before maskRC2.
 // Keep newer settings inside that block when saving a masked JSON plan.
 static string[] packMask19(string[] fields){
  var z=fields.ToList();
  int ix=z.FindIndex(42,v=>v!=null&&v.StartsWith(extraTag18,StringComparison.Ordinal));
  if(ix<0)return fields;
  string extra=z[ix];z.RemoveAt(ix);
  int face=z.FindIndex(42,v=>v!=null&&v.StartsWith(mark14,StringComparison.Ordinal));
  D data=face<0?new D{{"guard",true}}:J().Deserialize<D>(z[face].Substring(mark14.Length));
  data["options19"]=extra;
  string block=mark14+J().Serialize(data);
  if(face<0)z.Add(block);else z[face]=block;
  return z.ToArray();
 }
 static string[] restoreMask19(string[] plan){
  validate9(plan);
  if(plan[3]!="@05")return plan;
  var fields=J().Deserialize<string[]>(plan[4]).ToList();
  int face=fields.FindIndex(Math.Min(42,fields.Count),v=>v!=null&&v.StartsWith(mark14,StringComparison.Ordinal));
  if(face<0)return plan;
  var data=J().Deserialize<D>(fields[face].Substring(mark14.Length));
  if(data==null||!data.ContainsKey("options19"))return plan;
  var extra=get(data,"options19");
  if(!extra.StartsWith(extraTag18,StringComparison.Ordinal)||fields.Count!=face+5||fields[face+1]!="maskRC2")
   throw new InvalidDataException("换角方案的扩展或蒙版缺失。");
  data.Remove("options19");fields[face]=mark14+J().Serialize(data);fields.Insert(face+1,extra);
  var copy=(string[])plan.Clone();copy[4]=J().Serialize(fields.ToArray());return copy;
 }
}

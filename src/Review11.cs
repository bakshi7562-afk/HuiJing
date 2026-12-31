using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

partial class Studio {
 static bool automatic11(Tag7 a){
  return !a.blocked&&a.rank==0&&a.i!=7&&(!a.reviewRequired||a.verdict=="Y");
 }
 static string verdict11(string x,string y){
  if(string.IsNullOrEmpty(x))return y;
  if(string.IsNullOrEmpty(y)||x==y)return x;
  if(x=="C"||y=="C"||x=="Y"&&y=="N"||x=="N"&&y=="Y")return "C";
  if(x=="N"||y=="N")return "N";
  return "U";
 }
 static string reviewText11(Tag7 a){
  if(a.verdict=="N")return "不符";
  if(a.verdict=="C")return "冲突";
  if(a.verdict=="U")return "存疑";
  if(a.verdict=="Y")return "支持";
  return a.source=="片段"?"片段":"未核对";
 }
 static bool mismatch11(string zh,string en,int i){
  if(String.IsNullOrWhiteSpace(zh))return false;
  // Do not confuse a person's left hand with the target on the viewer's right.
  if(i==1||i==2||i==9||i==10){
   var text=Regex.Replace(zh,"[左右](?:侧的?)?(?:手|眼|臂|肩|腿|耳|脚|腕|掌|指)","");
   var v=Regex.Match(en,@"^(?:(?:subject on|head tilted|looking|pointing|facing|gazing|leaning|turning) (?:to |toward |towards )?(?:the |image )?)?(left|right)$");
   if(v.Success&&text.Contains("左")!=text.Contains("右")&&text.Contains(v.Groups[1].Value=="left"?"右":"左"))return true;
  }
  if(i==3){
   var a=Regex.Match(en,@"^(one|two|three|four|five|six|seven|eight|nine|ten|[1-9][0-9]?) ");
   var z=Regex.Match(zh,@"^(?:共计有|共计|共|有|一共|可见)?([一二两三四五六七八九十]|[1-9][0-9]?)\s*[个把只杯张本支盏块颗瓶枝朵盘件份条枚碗片辆座扇根双]");
   if(a.Success&&z.Success&& !rx(zh,"[、，,和与及或]")){
    int cn,us;
    if(!int.TryParse(z.Groups[1].Value,out cn))cn="一二三四五六七八九十".IndexOf(z.Groups[1].Value.Replace("两","二"))+1;
    if(!int.TryParse(a.Groups[1].Value,out us))us=Array.IndexOf("one two three four five six seven eight nine ten".Split(' '),a.Groups[1].Value)+1;
    if(cn!=us)return true;
   }
  }
  return false;
 }
}

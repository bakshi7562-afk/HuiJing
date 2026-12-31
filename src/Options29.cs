using System;
using System.IO;
using D=System.Collections.Generic.Dictionary<string,object>;
partial class Studio{
 bool side51;
 bool precision29=true,bridge29=true,shadow29=false;
 string areas29="";
 static void valid29(D v){
  if(v.ContainsKey("feature54")&&(!(v["feature54"] is int)||(int)v["feature54"]<0||(int)v["feature54"]>3||
     ((int)v["feature54"]>0&&get(v,"pose53")!="True")))throw new InvalidDataException("角色特征设置无效。");
  if(v.ContainsKey("focus56")&&(!(v["focus56"] is bool)||get(v,"feature54")!="3")||
     v.ContainsKey("useAccent56")&&(!(v["useAccent56"] is bool)||get(v,"focus56")!="True"))throw new InvalidDataException("精细定位需要立绘引导。");
  foreach(var k in new[]{"precision29","bridge29","shadow29","side51","pose53"})
   if(v.ContainsKey(k)&&!(v[k] is bool))throw new InvalidDataException("换角选项无效，请重新选择。");
  if(v.ContainsKey("areas29")&&(!(v["areas29"] is string)||get(v,"areas29").Length>512))
   throw new InvalidDataException("手腕和前景范围记录无效，请重新选人。");
 }
 static int[] propBounds29(string raw){
  if(String.IsNullOrEmpty(raw)||raw.Length>512)return null;
  try{
   var bounds=J().Deserialize<D>(raw);
   if(!bounds.ContainsKey("prop")||bounds["prop"]==null)return null;
   var a=J().Deserialize<int[]>(J().Serialize(bounds["prop"]));
   if(a.Length!=4)return null;
   for(int i=0;i<a.Length;i++)a[i]=(int)Math.Round(a[i]/10.0);
   return item26(new D{{"foreground",a}});
  }catch(Exception){return null;}
 }
 void read29(D v){
  feature54=0;clear55="";focus56=accent56=false;
  pose53=false;side51=false;precision29=bridge29=true;shadow29=false;areas29="";
  if(v==null)return;
  valid29(v);
  pose53=v.ContainsKey("pose53")&&(bool)v["pose53"];
  if(v.ContainsKey("feature54"))feature54=(int)v["feature54"];
  if(feature54==3){clear55=get(v,"clear55");focus56=get(v,"focus56")=="True";accent56=focus56&&(get(v,"useAccent56")=="True"||v.ContainsKey("accent56"));}
  precision29=!v.ContainsKey("precision29")||(bool)v["precision29"];
  bridge29=precision29&&(!v.ContainsKey("bridge29")||(bool)v["bridge29"]);
  shadow29=v.ContainsKey("shadow29")&&(bool)v["shadow29"];
  side51=shadow29&&v.ContainsKey("side51")&&(bool)v["side51"];areas29=get(v,"areas29");
 }
 void save29(D v){
  if(!fixed26())return;
  if(pose53&&priority28())v["pose53"]=true;
  if(pose53&&priority28()&&feature54>0)v["feature54"]=feature54;
  if(v.ContainsKey("feature54")&&feature54==3&&focus56){v["focus56"]=true;if(accent56)v["useAccent56"]=true;}
  if(v.ContainsKey("feature54")&&feature54==3&&clear55!="")v["clear55"]=clear55;
  v["precision29"]=precision29;v["bridge29"]=precision29&&bridge29;
  v["shadow29"]=shadow29;if(side51&&shadow29)v["side51"]=true;
  if(areas29!="")v["areas29"]=areas29;
 }
}

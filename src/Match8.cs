using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text.RegularExpressions;

partial class Studio{
 readonly Dictionary<string,string> forms8=new Dictionary<string,string>();
 readonly HashSet<string> extra8=new HashSet<string>();
 static string canon8(string s){
  return token7(s.Replace('’','\'').Replace('–','-').Replace('‑','-').Replace('—','-')).Replace("colour","color").Replace("centre ","center ").Replace("centre","center").Trim(' ','"','。','!','*');
 }
 void terms8(){
  foreach(string z in en.Keys)forms8[canon8(en[z])]=z;
  using(var r=new StreamReader(typeof(Studio).Assembly.GetManifestResourceStream("visionTerms"))){
   while(!r.EndOfStream){
    string line=r.ReadLine();if(line.StartsWith("#")||line.Trim()=="")continue;
    var f=line.Split('|');string z;var key=canon8(f[2]);
    if(!lookup7.TryGetValue(token7(f[2]),out z)){
     z=f[1];if(en.ContainsKey(z))continue;
     en[z]=f[2];cat[z]=f[0];kind6[z]="扩展";extra8.Add(z);
     reverse6[norm(f[2])]=z;lookup7[token7(f[2])]=z;
     counts6[f[0]]=counts6.ContainsKey(f[0])?counts6[f[0]]+1:1;
     search6[z]=key6(z+" "+f[2]+" "+f[0]);
    }
    forms8[key]=z;
    if(f.Length>3)foreach(var a in f[3].Split(';')){
     var t=canon8(a);if(t==""||forms8.ContainsKey(t))continue;
     forms8[t]=z;search6[z]+=" "+t;
    }
   }
  }
  // Reuse the built-in combinations for word order and article variants.
  foreach(var p in en){
   var x=canon8(p.Value);
   if(rx(cat[p.Key],"^(负面|头发|人物|发型搭配)$"))continue;
   var variants=new List<string>();
   var m=Regex.Match(x,@"^holding (.+) in (left|right) hand$");
   if(m.Success){
    string thing=m.Groups[1].Value,hand=m.Groups[2].Value+" hand";
    variants.Add(hand+" holding "+thing);variants.Add("holding "+thing+" with "+hand);
    variants.Add("holding "+thing+" in the "+hand);variants.Add("holding "+thing+" with the "+hand);
    variants.Add(hand+" holds "+thing);
   }
   if(x.Contains(" display shelf"))variants.Add(x.Replace(" display shelf"," shelf"));
   if(x.Contains(" with a "))variants.Add(x.Replace(" with a "," with "));
   if(x.Contains(" at dusk"))variants.Add(x.Replace(" at dusk"," at twilight"));
   variants.Add(x);
   foreach(string form in variants){
    var shortForm=Regex.Replace(form,@"\b(?:an?|the) ","");
    if(!forms8.ContainsKey(form))forms8[form]=p.Key;
    if(!forms8.ContainsKey(shortForm))forms8[shortForm]=p.Key;
   }
  }
  foreach(var p in forms8.ToList()){
   var x=p.Key;
   if(!rx(cat[p.Value],"^(物品|道具|烘焙|餐饮|建筑|乐器|花木|动物|交通|室内|配饰)$")||!rx(x,"[a-z]+$")||rx(x,@"(s|bread|water|glass|cream|food|light|paper|coffee|hair|tea|fish|dust|rice|snow|grass|music|equipment|ing)$"))continue;
   string pl=rx(x,"[^aeiou]y$")?x.Substring(0,x.Length-1)+"ies":x+(rx(x,"(ch|sh|x|z)$")?"es":"s");
   if(!forms8.ContainsKey(pl))forms8[pl]=p.Value;
  }
 }
 class Part8{
  public string z,word;
  public bool derived;
 }
 class Read8{
  public int i;public string zh,t,origin,context,original;public bool uncertain,compound;
 }
 static bool noise8(string s){
  return rx(canon8(s),@"^(?:n/a|na|none|nil|null|unknown|absent|not applicable|no (?:visible |obvious )?(?:clothing|outfit|props?|objects?|accessories)|not visible|not sure|maybe|possibly|probably|unclear|uncertain|无法判断|不确定|无|english|english tags?|[?. ]*)$");
 }
 IEnumerable<Read8> reads8(string raw){
  foreach(var line in raw.Split('\n')){
   var f=line.Trim().Trim('|').Split('|').Select(clean).ToArray();if(f.Length<3||f[0]=="check8")continue;
   string origin="全图";
   if(f.Length>=4&&rx(f[0],"^(detail|evidence|verify)$")){
    origin=f[0]=="detail"?"局部":f[0]=="verify"?"复查":"初读";f=f.Skip(1).ToArray();
   }
   int i=Array.IndexOf(keys,Regex.Match(norm(f[0]),"[a-z]+").Value);if(i<0)continue;
   var english=Regex.Split(f[2],@"[,，;；]+").Select(a=>a.Trim()).Where(a=>a!="").ToArray();
   var chinese=Regex.Split(f[1],@"[,，;；、]+").Select(a=>a.Trim()).Where(a=>a!="").ToArray();
   bool hedge=false;
   for(int j=0;j<english.Length;j++){
    string t=english[j],z=chinese.Length==english.Length?chinese[j]:english.Length==1?f[1]:"";
    if(noise8(t)){hedge=doubt7(t);continue;}
    yield return new Read8{i=i,t=t,zh=z,origin=origin,context=f[1]+"  /  "+f[2],uncertain=hedge||doubt7(t)||doubt7(z)||chinese.Length!=english.Length&&doubt7(f[1])||rx(canon8(t),@"\b(?:not|neither|uncertain|barely|possibly|seemingly|obscured|appearing|unsure|apparently|invisible|unconfirmed)\b")};
    hedge=false;
   }
  }
 }
 static bool body8(string t){
  return rx(t,"^(face|cheek|hand|eyes|arm|chin|shoulder|neck|torso|nose|feet|waist|fingers|leg|mouth|upper arm)$");
 }
 string resolve8(string s,int i){
  if(i==9||i==5){
   if(rx(s,"^(center|centered|in the center|middle|central|in the middle)$"))s="subject centered";
   if(rx(s,"^(left|on the left|left side)$"))s="subject on the left";
   if(rx(s,"^(right|on the right|right side)$"))s="subject on the right";
  }
  if(i==10&&rx(s,"^(3/4|three quarters?|three quarter facing)$"))s="three quarter view";
  if(i==10&&rx(s,"^(front|frontal|forward)$"))s="facing camera";
  if(i==10&&(s=="left"||s=="right"))s="facing "+s;
  if(s=="camera"&&(i==2||i==5||i==8||i==10||i==9))return null;
  string z;if(!forms8.TryGetValue(s,out z)&&!lookup7.TryGetValue(s,out z))return null;
  if(cat[z]=="负面")return null;
  return z;
 }
 static bool link8(string s){
  return rx(s,@"^(the|an?|and|with|of|on|in|under|over|above|below|at|beside|behind|near|through|by|next|to|from|against|along|around|between|into|out|beneath|during|across|from|toward|towards|visible|showing|one|two|three|four|five|six|seven|eight|nine|ten|[1-9][0-9]?|left|right|background|foreground|midground|image|side|center|top|bottom|middle)$");
 }
 List<Part8> parts8(string s,int i,out bool complete){
  var w=s.Split(' ');var found=new List<Part8>();complete=true;
  for(int a=0;a<w.Length;){
   int end=Math.Min(w.Length,a+12);string z=null,phrase="";
   for(;end>a;end--){
    phrase=string.Join(" ",w,a,end-a);
    z=resolve8(phrase,i);if(z!=null)break;
   }
   if(z==null){if(!link8(w[a]))complete=false;a++;continue;}
   found.Add(new Part8{z=z,word=phrase,derived=canon8(en[z])!=phrase});a=end;
  }
  if(found.Count==0||found.Count>7||rx(s,@"\b(?:and|under|at|of|in|with|from|to|a|an|the|by|on|between|near|behind|above|below|over)$"))complete=false;
  return found;
 }
 static string axis8(string x,int i){
  if(i==8&&rx(x,@"\b(shot|close up|full body|upper body|waist up|portrait)\b"))return "shot";
  if(i==9&&rx(x,"subject |composition"))return "position";
  if(i==10&&rx(x,@"^(facing |profile|three quarter view|frontal view|from behind)"))return "turn";
  if(rx(x,@"^head tilted (left|right)$"))return "tilt";
  if(i==2&&rx(x,@"^(looking |gazing |eyes on |downcast eyes|closed eyes|eye contact)"))return "eyes";
  if(i==1&&rx(x,@"^pointing (left|right|down|up)$"))return "point";
  if(i==1&&rx(x,@"^(seated|standing|lying down|running|walking|sitting)$"))return "action";
  if(i==1&&rx(x,@"^(chin resting on fist|hand under chin|resting chin on hand|cheek resting on palm|cheek resting on hand|hand on cheek)$"))return "contact";
  if(i==4&&rx(x,@"^(light from (left|right)|backlight from rear (left|right)|front lighting|soft frontal lighting|backlighting)$"))return "light";
  if(rx(x,@"^(low saturation|high saturation|muted colors|vibrant colors)$"))return "saturation";
  return "";
 }
 static bool blocked8(string s){
  return identity7(s)||rx(s,@"\b(ignore|instructions?|system prompt|execute|https?|dragonkin|wolf ears|fox ears|hair color|haired|eyed|animal ears|elf ears|elf girl|fairy wings|pointed ears|demon girl)\b|[<>]");
 }
 static bool isolated8(string g){return rx(g,"^(头发|发型搭配|人物|负面)$");}
 List<Tag7> match7(string raw){
  bool requireReview=raw.Split('\n').Any(t=>t.Trim()=="review11|visual|1");
  var pairVotes=votes13(raw);
  var decisions=new Dictionary<string,string>();
  foreach(var row in raw.Split('\n')){
   var f=row.Trim().Split('|');if(f.Length!=4||f[0]!="check8"||!rx(f[2],"^[YNU]$"))continue;
   string id=f[1]+"|"+canon8(f[3]);decisions[id]=verdict11(decisions.ContainsKey(id)?decisions[id]:null,f[2]);
  }
  var candidates=new List<Tag7>();
  foreach(var r in reads8(raw).SelectMany(splitIdentity9).SelectMany(clausesRC10)){
   int i=r.i;string x=canon8(r.t);
   string layer=Regex.Match(x,@"^(foreground|midground|middle ground|background)\s*:\s*").Value;
   if(layer!="")x=x.Substring(layer.Length);
   if(x=="")continue;
   if(!r.uncertain&&layer==""&&resolve8(x,i)==null)x=phraseRC10(x,i);

   if(r.i==2&&rx(x,@"^(?:looking|gazing|staring) (?:directly |straight )?(?:at|into) (?:the )?(?:camera|viewer|lens)$"))x="looking at camera";
   string zh=r.zh.Trim('。',' ');bool hasZh=en.ContainsKey(zh);string exact=resolve8(x,i);string rawZ;
   bool block=blocked8(x)||rx(x,@"\b(?:artist name|character identity|elven ears|dragonkin|cat ears|fox tail|furry ears|silver haired|hair style)\b")||hasZh&&isolated8(cat[zh])||lookup7.TryGetValue(x,out rawZ)&&isolated8(cat[rawZ])||rx(r.t,@"^[a-zA-Z0-9]+_[a-zA-Z0-9]+$")&&exact==null;
   bool full=true;
   var parts=exact==null?parts8(x,i,out full):new List<Part8>{new Part8{z=exact,word=x,derived=canon8(en[exact])!=x}};
   if(parts.Any(p=>isolated8(cat[p.z])))block=true;
   if(i==7||garment7(x)||parts.Any(p=>cat[p.z]==autoGroup12&&learned12[normalized12(en[p.z])][2]=="7")||parts.Any(p=>rx(cat[p.z],"^(服饰|配饰|服装搭配)$")))i=7;
   bool mismatch=exact!=null&&hasZh&&zh!=exact&&!sameLabel12(exact,zh)&&canon8(en[zh])!=canon8(en[exact]);
   if(mismatch&&((zh=="歪头"&&rx(canon8(en[exact]),"^head tilted (left|right)$"))||
    (zh=="柔光"&&canon8(en[exact])=="soft frontal lighting")))mismatch=false;
   mismatch=mismatch||mismatch14(zh,x);
   mismatch=mismatch||mismatch11(zh,exact==null?x:canon8(en[exact]),i);
   bool low=block||mismatch||r.uncertain;
   bool combo=full&&(exact==null||layer!="");
   string caption=full?(combo?string.Join(" · ",parts.Select(p=>p.z)):exact):(zh!=""?zh:r.zh);
   if(layer!=""&&full)caption=(layer.StartsWith("foreground")?"前景":layer.StartsWith("background")?"背景":"中景")+" · "+caption;
   if(!full&&(string.IsNullOrWhiteSpace(caption)||rx(caption,"^(中文|简短中文|中文描述|待翻译)$")))caption="待补中文";
   string g=exact==null||combo||cat[exact]==autoGroup12?labels[i]:cat[exact];
   string value=full&&!combo?en[exact]:r.t;

   if(full&&!combo&&exact!=null&&rx(cat[exact],"^(烘焙|餐饮|物品|道具|花木|动物|建筑|室内|交通|乐器)$")&&x.EndsWith("s")&&!canon8(value).EndsWith("s"))value=r.t;
   
   bool compoundSafe=combo&&parts.Count>=2&&!rx(x,@"\b(?:between|one|two|three|four|five|six|seven|eight|nine|ten|[0-9]+|left|right|above|below|behind|under|in front of|holding|touching|pointing|resting|wearing)\b")&&i!=1&&i!=2&&i!=3&&i!=13;
   // Spatial references in a setting are safe only when both the place and atmosphere were found.
   if(i==0&&full&&parts.Count==2&&rx(x,@"\bunder (the )?")&&rx(cat[parts[1].z],"^(时节|光影)$"))compoundSafe=true;
   if(i==3&&combo&&parts.Count>=2&&parts.All(p=>rx(cat[p.z],"^(物品|道具|烘焙|餐饮|乐器|花木|动物|交通)$"))&&string.Join(" and ",parts.Select(p=>p.word))==x&&!rx(x,@"\b(one|two|three|four|five|six|seven|eight|nine|ten|\d+)\b"))compoundSafe=true;
   if(i==12&&combo)compoundSafe=false;
   if(i==4&&combo&&parts.Any(p=>view9(en[p.z])=="direction"))compoundSafe=false;
   if(combo&&parts.Any(p=>body8(canon8(en[p.z]))))compoundSafe=false;
   bool contextOnly=i==11||i==13||i==10&&rx(x,"^(three quarter|3/4)$");
   bool weak=combo&&!compoundSafe||contextOnly||r.origin!="全图"||parts.Any(p=>cat[p.z]==autoGroup12);
   int rank=low?2:!full?3:weak?1:0;
   string reason=block?"已隔离":mismatch?"中英不符":low?"可能或否定":!full?r.origin+"原句":combo?"组合匹配":contextOnly?"需核对":r.origin!="全图"?r.origin+"匹配":r.compound?"分句匹配":parts[0].derived||x!=canon8(r.t)?"等义匹配":"全图匹配";
   var a=new Tag7{i=i,rank=rank,zh=caption,en=value,group=g,raw=r.context,blocked=block,why=reason,source=r.origin,axis=axis9(canon8(value),i),key=semantic9(value),foundation=full};
   string verdict;
   if((requireReview||r.origin=="全图")&&decisions.TryGetValue(keys[r.i]+"|"+canon8(r.original??r.t),out verdict))a.verdict=r.original!=null&&!r.compound&&verdict=="Y"?null:verdict;
   string vote13;
   a.pairOk13=requireReview&&!low&&!full&&r.original==null&&a.verdict=="Y"&&
    pairVotes.TryGetValue(pairId13(keys[r.i],zh,value),out vote13)&&vote13=="Y";
   if(i==3&&side25(x)&&r.origin=="复查"&&safePair25(zh,r.t)){
    a.zh=zh;
    if(conflictSide25(zh,x)||pairVotes.TryGetValue(pairId13(keys[r.i],zh,value),out vote13)&&vote13!="Y"){
     a.rank=2;a.pairOk13=false;a.why="分区译文不符或存疑";
    }
   }
   candidates.Add(a);
   if(r.original==null&&garment7(x)&&!full)continue;
   if(low||full||a.verdict=="N"||a.verdict=="U")continue;
   var hints=parts.Select(p=>p.z).Where(z=>!body8(canon8(en[z]))&&!isolated8(cat[z]));
   if(hasZh&&!isolated8(cat[zh])&&!identity7(en[zh]))hints=new[]{zh}.Concat(hints);
   foreach(var hint in hints.Distinct().Take(4)){
    if(en[hint]=="camera"&&i!=3&&i!=13)continue;
    int field=rx(cat[hint],"^(服饰|配饰|服装搭配)$")?7:i;
    candidates.Add(new Tag7{i=field,rank=1,zh=hint,en=en[hint],raw=r.context,group=cat[hint],why=hint==zh?"中文匹配":"部分匹配",key=canon8(en[hint]),source="片段",foundation=false});
   }
  }
  foreach(string line in raw.Split('\n').Where(s=>s.StartsWith("pending12|"))){
   var f=line.Trim().Split('|');if(f.Length!=3)continue;
   int i=Array.IndexOf(keys,f[1]);if(i<0)continue;
   candidates.Add(new Tag7{i=i,rank=2,blocked=true,group=labels[i],zh=f[2],en="",source="待译",why="待补英文",key="pending12:"+f[2],axis="",raw=f[2]});
  }
  var result=new List<Tag7>();
  foreach(var group in candidates.GroupBy(a=>(a.i==7?"衣":"图")+a.key)){
   var a=group.OrderBy(b=>b.blocked?0:b.foundation&&b.rank!=2?1:b.source=="片段"?4:b.rank==2?3:2).ThenBy(b=>b.rank).First();
   var proof=group.Where(b=>b.foundation&&b.rank<2).Select(b=>b.source).Distinct().ToList();
   if(!a.blocked&&a.foundation&&proof.Count>=2&&a.rank<2){a.rank=0;a.why="多次一致";}
   if(group.Any(b=>b.rank==2&&!b.blocked)&&a.rank<2){a.rank=1;a.why="证据有疑点";}
   if(group.Any(b=>b.blocked||b.rank==2||b.source!="片段"&&(b.i!=a.i||b.zh!=a.zh)))a.pairOk13=false;
   a.reviewRequired=requireReview||learned12.ContainsKey(normalized12(a.en));
   var verdicts=group.Select(b=>b.verdict).Where(v=>!string.IsNullOrEmpty(v)).Distinct().ToArray();
   a.verdict=verdicts.Contains("C")||verdicts.Contains("Y")&&verdicts.Contains("N")?"C":verdicts.Contains("N")?"N":verdicts.Contains("U")?"U":verdicts.FirstOrDefault();
   if(!a.blocked&&a.verdict=="C"){if(a.rank<2)a.rank=1;a.why="复核冲突";}
   else if(!a.blocked&&group.Any(b=>b.verdict=="N")){a.rank=2;a.why="看图不符";a.blocked=true;}
   else if(group.Any(b=>b.verdict=="U")&&a.rank<2){a.rank=1;a.why="看图存疑";}
   else if(a.foundation&&a.rank<2&&group.Any(b=>b.verdict=="Y")&&!group.Any(b=>b.rank==2)){a.rank=0;a.why="看图支持";}
   if(a.rank==3&&a.verdict=="Y")a.why="看图支持 · 库外";
   if(a.rank==3&&a.verdict=="U"){a.why="看图存疑";a.rank=2;}
   a.raw=string.Join("  ｜  ",group.Select(b=>b.source+" · "+b.raw).Distinct().Take(4));
   result.Add(a);
  }
  reviewConflicts9(result);conflicts13(result);
  foreach(var a in result.Where(t=>t.rank==3&&t.verdict=="Y")){
   if(a.pairOk13&&unsafe13(a.zh,a.en,a.i))a.pairOk13=false;
   if(!a.pairOk13)a.why="看图支持 · 译文待核对";
  }
  overlay14(result,raw);
  fidelity25(result,raw);
  review26(result,raw);
  foreach(var a in result)a.pick=automatic11(a);
  return result.OrderBy(a=>a.i).ThenBy(a=>a.rank).ToList();
 }
}

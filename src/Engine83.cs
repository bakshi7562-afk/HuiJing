using System;
using System.Linq;
using System.Collections.Generic;
using System.Text.RegularExpressions;
partial class Studio {
 bool smart=true;
 static string plain6(string t){return Regex.Replace(t.Trim(),@"^\((.*):[0-9.]+\)$","$1");}
 static string id6(string t){return Regex.Replace(plain6(t).ToLowerInvariant(),@"\s+"," ");}
 string manual6(){return custom.Text+","+string.Join(",",selected.Where(x=>cat[x]!="负面").Select(x=>en[x]));}
 static bool shot6(string k){return shot9(k);}
 string manualShot6(){return custom==null?"":string.Join(", ",split(manual6()).Select(id6).Where(shot6));}
 int advice6(){
  string a=manualShot6();if(a=="")a=refs.ToLowerInvariant();
  if(tight)return 1;
  if(interaction81())return 2;
  if(rx(a,@"\b(full body|full length|wide shot|running|dancing|jumping)\b"))return 2;
  if(rx(a,@"\b(hair|hat|headdress|ponytail|veil|headwear)\b"))return 0;
  return 1;
 }
 string reason6(){return advice6()==2?(interaction81()?"手部与前景交互，建议加强轮廓，留意原发型迁移":"全身或动态，优先保留姿势"):advice6()==0?"头饰或发型可能迁移，减弱轮廓":tight?"近景，兼顾脸部轮廓与新角色":"常规构图，保留主要轮廓";}
 static string[] conflicts6(string raw){
  string a=string.Join(", ",split(raw).Select(id6));
  var result=new List<string>();
  foreach(string pair in new[]{@"close[- ]?up|headshot|head and shoulders;full body|wide shot|full length",@"facing left;facing right",@"looking left;looking right",@"standing;sitting|seated",@"hands (?:not visible|hidden|out of frame);holding|hands partially visible|visible hands",@"side profile|from side;front view|facing camera",@"daylight|sunny afternoon;nighttime|midnight"}){
   var m=pair.Split(';').Select(p=>Regex.Match(a,@"\b(?:"+p+@")\b")).ToArray();
   if(m.All(x=>x.Success))result.Add("请核对  "+m[0].Value+" / "+m[1].Value);
  }
  foreach(var attr in new[]{"hair","eyes","dress"}){
   var colors=Regex.Matches(a,@"\b(?:red|blue|green|white|black|pink|silver|blonde|purple|brown|golden|yellow|orange|gray) "+attr+@"\b").Cast<Match>().Select(x=>x.Value).Distinct().ToArray();
   if(colors.Length>1)result.Add("颜色可能冲突  "+string.Join(" / ",colors));
  }
  return result.ToArray();
 }
 List<string> compose6(bool refine,List<string> notes){
  var words6=new List<string>();var seen=new HashSet<string>();
  var manual=split(manual6());
  var pinned=split(protectedWords).Where(x=>split(active).Contains(x)).ToArray();
  var protectedKeys=new HashSet<string>(pinned.Select(key81));foreach(var t in pinned)if(seen.Add(key81(t))&&(!refine||split(locked83).Contains(t)))words6.Add(t);
  var overrides=manual.GroupBy(id6).ToDictionary(g=>g.Key,g=>g.OrderByDescending(t=>plain6(t)!=t).First());
  Action<string,string> add=(t,w)=>{
   string k=id6(t);if(k==""||protectedKeys.Contains(key81(t))||!seen.Add(k))return;
   if(overrides.ContainsKey(k)&&!pinned.Contains(t)){t=overrides[k];w="";}
   if(refine){if(!pinned.Contains(t))words6.Add(plain6(t));return;}
   var v=plain6(t)==t?weighted(t):t;
   words6.Add(w!=""&&v==t&&plain6(t)==t?"("+t+":"+w+")":v);
  };
  
  var role6=split(active);
  foreach(var t in role6.Where(x=>x.Contains("_")))add(t,"");
  var fieldsRC=correctRC(refEn,notes);string sceneRC=string.Join(", ",fieldsRC);string analysis83=(sceneRC+","+manual6()).ToLowerInvariant();var all=split(sceneRC).Select(id6).ToList();
  var pool=all.Concat(role6.Concat(manual).Select(id6)).ToList();
  bool ownNumber=role6.Concat(manual).Any(ownCount25);
  bool actor=name!=""||role6.Length>0||manual.Any(role25)||!string.IsNullOrEmpty(modelFile);
  bool still25=!actor&&all.Contains("no humans");
  bool spread=still25&&all.Contains("close-up of assorted objects");
  if(spread&&!manual.Any(t=>shot6(id6(t)))){
   add("still life","");add(spread25(split(fieldsRC[3]).Select(id6)),"1.22");add("objects filling the frame","1.12");
  }
  bool portrait=face14(),large=extreme14();
  var controls=targets14();var counts=countTargets19();
  var manualCounts19=parseCounts19(manual6());var propsCounts19=parseCounts19(refEn[3]);
  if(portrait&&guard14&&large&&cropFilter&&controls.ContainsKey("marks")){
   var m=(System.Collections.Generic.Dictionary<string,object>)controls["marks"];int gap=(int)m["chin"]-(int)m["y"];
   if(gap>=360&&!manual.Any(t=>torso14(t))){add("tightly cropped face","");if((int)m["chin"]>=840)add("chin near bottom of frame","1.05");}
  }
  var categories=new HashSet<string>(manual.Select(kind14).Where(x=>x!=""));
  var manualAxes=new HashSet<string>(manual.Select(view9).Where(k=>k!=""));
  string handSide=get(controls,"side");
  bool joinHand=portrait&&get(controls,"hands")=="1"&&get(controls,"contact")=="touch"&&(handSide=="left"||handSide=="right")
   &&!new[]{"contact","side","hands"}.Any(categories.Contains)&&!pinned.Any(t=>new[]{"contact","side","hands"}.Contains(kind14(t)))
   &&new[]{"only one hand visible","hand lightly touching cheek","hand at cheek on image "+handSide}.All(v=>split(fieldsRC[1]??"").Contains(v));
  bool ownTilt=manual.Any(x=>tilt61(id6(x)));
  bool ownContact=manual.Any(x=>contact61(id6(x)));
  bool handPose=pool.Any(contact61);
  bool side=all.Any(x=>rx(x,"side profile|from side|profile view"));
  bool explicitShot=manualShot6()!="";
  bool explicitDir=manualAxes.Contains("direction")||manualAxes.Contains("angle");
  bool hands=rx(refs.ToLowerInvariant(),@"holding|playing|writing|waving|gripping|reading|touching");
  if(explicitShot){foreach(var x in manual.Where(v=>shot6(id6(v))))add(x,"");}
  else if(tight){
   string precise=split(crop9()).Where(v=>close9(v)).OrderByDescending(v=>v.Length).FirstOrDefault();
   add(precise??"close-up","1.3");
  }
  if(large&&cropFilter){
   add("face filling the frame","1.2");
   add("only edges of shoulders visible","");
  }
  if(side&&!explicitDir)add("from side","1.15");
  if(explicitDir){foreach(var x in manual.Where(v=>rx(id6(v),"facing (left|right)|from side|front view")))add(x,"");}
  foreach(var x in manual.Where(x=>tilt61(id6(x))||contact61(id6(x))))add(x,"");
  foreach(var i in portrait?new[]{8,2,1,10,9,-1,0,3,13,4,5,11,12,7,6,14}:new[]{8,10,9,1,-1,2,0,3,13,4,5,11,12,7,6,14}){
   if(i==-1){
    foreach(var t in role6){
     if(!(pinned.Length>0&&hair81(t))&&redundant61(id6(t),pool)&&!pinned.Contains(t)&&!overrides.ContainsKey(id6(t))){notes.Add("合并泛词  "+t);continue;}
     if((id6(t)=="horns"&&role6.Any(x=>id6(x)=="dragon horns")||id6(t)=="dress"&&role6.Any(x=>id6(x)=="white dress"))&&!pinned.Contains(t)&&!overrides.ContainsKey(id6(t))){notes.Add("合并泛词  "+t);continue;}
     add(t,"");
    }
    continue;
   }
   var words24=split(fieldsRC[i]??"");
   if(adult24&&i==1&&!refine&&!want4())words24=motionOrder24(words24);
   if(i==3)words24=words24.OrderByDescending(t=>side25(id6(t))||parseCounts19(t).Count>0).ToArray();
   foreach(var t in words24){
    string k=id6(t);
    if(still25&&i==13&&k=="midground"||k=="close-up of assorted objects"&&(actor||spread)||!overrides.ContainsKey(k)&&plain6(t)==t&&generic25(k,all)){
     notes.Add("合并参考中的泛词 · "+t);continue;
    }
    if(i==9&&number25(k)&&(ownNumber||k=="no humans"&&actor)){
     notes.Add("手填人数或角色优先 · 暂停参考词 "+t);continue;
    }
    if(i==0||i==3||i==12||i==13){
     var quantities=parseCounts19(t);
     if(quantities.Any(p=>manualCounts19.ContainsKey(p.Key)||i!=3&&propsCounts19.ContainsKey(p.Key))){
      notes.Add("物件数量按手填词或物品栏优先 · "+t);continue;
     }
    }
    if(guard14&&get(counts,"moon")=="1"&&(k=="moon"||k=="crescent moon"||k=="full moon")&&!manual.Any(v=>id6(v)==k)){
     if(!pool.Contains("one moon")&&!pool.Contains("single moon"))add("single "+k,"");
     else if(k!="moon")add(k,"");continue;
    }
    if(joinHand&&i==1&&(t=="only one hand visible"||t=="hand lightly touching cheek"||t=="hand at cheek on image "+handSide)){
     add("only one hand lightly touching cheek on image "+handSide,"1.12");continue;
    }
    if(i!=13&&categories.Contains(kind14(t))){notes.Add("手动词优先 · "+t);continue;}
    if(portrait&&ownContact&&i==1&&kind14(t)=="hands"){notes.Add("手动动作优先 · 暂停参考手数 "+t);continue;}
    if(portrait&&i!=13&&(get(controls,"eyes")=="closed"&&kind14(t)=="gaze"||
       get(controls,"hands")=="0"&&(kind14(t)=="contact"||kind14(t)=="side")||
       get(controls,"hands")=="1"&&rx(k,"palm facing|both hands|two hands")||
       get(controls,"contact")=="touch"&&rx(k,"resting on (hand|palm)|supporting cheek|squeez|palm facing")||
       large&&cropFilter&&i!=7&&(torso14(t)||shot9(k)&&!close9(k)))){
     notes.Add("面部核对 · 暂停参考词 "+t);continue;
    }
    if(i!=11&&i!=13&&exclude9(k,manualAxes)){notes.Add("手动词优先 · 暂停参考词 "+t);continue;}
    if(feet9(k)&&upperCrop9()){notes.Add("画外鞋袜 · 暂停参考词 "+t);continue;}
    string why83=filter83(k,analysis83);if(why83!=""){notes.Add(why83+" · 暂停参考词 "+t);continue;}
    if(rx(k,@"^(no other props|only character and architecture|no obvious perspective or tilt|not clenched or open palm|no visible brushstrokes)$")||(tight&&cropFilter&&lower61(t))||redundant61(k,pool)||
       (i==11&&tight&&rx(k,@"^(cheek|chin|shoulders?|partial neck|head|neck|face|forehead)$"))||
       (i==5&&k=="no obvious perspective distortion")||
       (i==1&&handPose&&k=="elegant and relaxed posture")||
       (ownTilt&&tilt61(k))||(ownContact&&i!=13&&contact61(k))||
       ((k=="symmetrical composition"||k=="strong symmetry")&&pool.Any(tilt61))||
       rx(k,@"^(-|none|n/a|unknown|unclear|not specified|no obvious (motion|props)|no full body|no hard edges)$")||
       (tight&&rx(k,@"^(static standing|standing still|standing|full body|wide shot|long shot|partial arms visible|arms partially visible)$"))||
       (tight&&!hands&&!handPose&&rx(k,@"^(hands partially visible|partially visible hands|visible hands)$"))||
       (explicitShot&&shot6(k))||
       (i==3&&rx(k,@"^(maybe|possibly|uncertain|probably)\b"))){
      notes.Add("暂停参考词  "+t);continue;
    }
    if(tight&&!explicitShot&&shot9(k)&&close9(k))continue;
    if(side&&!explicitDir&&rx(k,@"^(side profile|from side|profile view|emphasizes side profile)$"))continue;
    if(i==3&&tight&&rx(k,@"\b(vase|teapot|tea set|cup)\b"))notes.Add("请对照原图核实小物件  "+t);
    add(t,portrait&&k=="open eyes"?"1.15":portrait&&kind14(t)=="side"?"":portrait&&kind14(t)=="contact"&&k!="hand lightly touching cheek"?"":tilt61(k)?(k.Contains("slightly")?"1.05":"1.15"):contact61(k)?"1.15":i==8&&(shot6(k)||rx(k,@"^(medium shot|medium wide shot|waist.up|bust shot)$"))?"1.2":i==10&&rx(k,"facing|profile")?"1.1":"");
   }
  }
  if(useColors&&refs!="")foreach(var t in split(palette61()))add(t,"");
  foreach(var t in manual)add(t,"");
  return words6;
 }
 string report6(){
  var notes=new List<string>();compose6(false,notes);
  int count=split(positive()).Length;
  return (face14()?measureLabel14(marks14)+"\r\n":"")+"正向 "+count+" 项"+(count>36?"   ·   较长，建议核对背景层次与重复描述":"")+"\r\n建议 Canny "+new[]{"0.25","0.45","0.65"}[advice6()]+"  ·  "+reason6()+"\r\n"+string.Join("\r\n",warnings83(refs+","+manual6()).Concat(conflicts6(active+","+refs+","+manual6())).Concat(notes).Distinct());
 }
 string positive(){if(locked19.ContainsKey("positive"))return (string)locked19["positive"];if(!smart)return original6();
  var tokens=compose6(false,new List<string>());
  return adult24&&want4()?kreaPrompt24(tokens):revise26(string.Join(", ",tokens),false);}
 string krea(){
  if(locked19.ContainsKey("detail"))return (string)locked19["detail"];
  if(hints26())return "Preserve the exact pose, head angle, expression, framing and light direction in the supplied image. Refine the character within the same silhouette. Keep hands, objects, lettering and background in place. "+revise26(string.Join(", ",compose6(true,new List<string>())),true)+".";
  if(!smart||refs=="")return oldKrea6();
  if(!adult24&&split(refEn[9]??"").Contains("no humans")&&active==""&&name==""&&string.IsNullOrEmpty(modelFile)&&!split(manual6()).Any(role25))
   return "Preserve the original framing, perspective, lighting and still life arrangement. Keep the visible object counts, shapes and positions: "+string.Join(", ",compose6(true,new List<string>()))+".";
  if(adult24)return "Refine the supplied image. Preserve identities, framing, relative positions and visible gestures. "+kreaPrompt24(compose6(true,new List<string>()))+" Keep the original crop and object count.";
  return "Refine the supplied image. Preserve the character's identity, framing, gaze, pose, object count and placement. Keep these details consistent: "+string.Join(", ",compose6(true,new List<string>()))+". Refine edges, texture and lighting without adding objects or changing the crop.";
 }
}



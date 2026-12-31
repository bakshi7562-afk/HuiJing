using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
partial class Studio{
 void testBridge11(){
  var report=new List<string>();
  Action<bool,string> ok=(v,s)=>report.Add((v?"PASS ":"FAIL ")+s);
  try{
   var rows=match7(File.ReadAllText("mock11.txt"));
   ok(rows.Any(t=>t.en=="smile"&&t.pick&&t.verdict=="Y"),"bridge accepts supported smile");
   ok(rows.Any(t=>t.en=="egg tart"&&t.blocked&&t.verdict=="N"),"bridge rejects absent tart");
   ok(rows.Any(t=>t.en=="croissant"&&!t.pick&&t.verdict=="U"),"bridge uncertain object");
   ok(rows.Any(t=>t.en=="pointing left"&&!t.pick&&t.verdict=="U"),"bridge checks cropped pose");
   ok(rows.Any(t=>t.en=="bread"&&!t.pick&&t.verdict=="U"),"bridge checks inventory");
   ok(rows.All(t=>!t.pick||t.verdict=="Y"),"bridge no unsupported auto picks");
   var failed=match7(File.ReadAllText("failed11.txt"));
   ok(failed.Any(t=>t.en=="smile")&&failed.All(t=>!t.pick),"unavailable review falls back to manual");
   var data=File.ReadAllText("learn12.txt");var tags=match7(data);collect12(tags);
   ok(tags.Count(t=>t.learnedNow12)==5&&tags.Where(t=>t.learnedNow12).All(t=>!t.pick),"bridge automatic learning does not select");
   ok(learned12.ContainsKey("eyes slightly upward")&&learned12["eyes slightly upward"][3]=="眼睛略微上望","bridge translated tag saved");
   ok(tags.Any(t=>t.en=="soft gaze"&&t.verdict=="Y"&&t.pick)&&!learned12.ContainsKey("gentle gaze")&&!exists12("handmade bronze bell")&&!exists12("left hand resting at side"),"bridge reversed pair and excluded doubts");
   using(var reopened=new Studio()){
    ok(reopened.match7(data).Any(t=>t.en=="Eyes slightly upward"&&t.pick&&t.verdict=="Y"),"bridge reload + visual support");
   }
  }catch(Exception ex){report.Add("FAIL "+ex);}
  File.WriteAllLines("bridge11.log",report);
 }
 void testRC11(){
  var report=new List<string>();
  Action<bool,string> ok=(v,s)=>report.Add((v?"PASS ":"FAIL ")+s);
  try{
   const string mark="review11|visual|1\n";
   Func<string,List<Tag7>> read=s=>match7(mark+s);
   Func<string,string[]> picks=s=>read(s).Where(a=>a.pick).Select(a=>a.en).ToArray();
   const string gaze="gaze|直视镜头|looking at camera";
   const string dual="pose|身体前倾|leaning forward\ndetail|pose|前倾|leaning forward";
   ok(!picks(gaze).Any(),"unverified single");
   ok(!picks(dual).Any(),"unverified repeated");
   ok(picks(gaze+"\ncheck8|gaze|Y|looking at camera").SequenceEqual(new[]{"looking at viewer"}),"confirmed gaze");
   ok(read(gaze+"\ncheck8|gaze|N|looking at camera\ncheck8|gaze|U|looking at camera").Single().blocked,"negative not erased by geometry");
   ok(read(gaze+"\ncheck8|gaze|N|looking at camera\ncheck8|gaze|N|looking at camera").Single().blocked,"duplicate negative");
   ok(!picks(gaze+"\ncheck8|gaze|Y|looking at camera\ncheck8|gaze|N|looking at camera").Any(),"opposite verdicts");
   ok(!picks(gaze+"\ncheck8|gaze|U|looking at camera\ncheck8|gaze|Y|looking at camera").Any(),"uncertain dominates positive");
   ok(picks("detail|pose|前倾|leaning forward\ncheck8|pose|Y|leaning forward").Contains("leaning forward"),"crop confirmed from full image");
   ok(read("detail|pose|前倾|leaning forward\ncheck8|pose|N|leaning forward").Single().blocked,"crop disproved");
   ok(picks("evidence|props|蛋挞|egg tart\ncheck8|props|Y|egg tart").Contains("egg tart"),"confirmed earlier inventory");
   ok(!picks("props|托盘|tray\ncheck8|layers|Y|tray").Any(),"same phrase wrong field");
   ok(!picks("clothes|白裙|white dress\ncheck8|clothes|Y|white dress").Any(),"confirmed outfit excluded");
   ok(!picks("pose|可能看书|maybe reading a book\ncheck8|pose|Y|maybe reading a book").Any(),"hedge excluded");
   ok(!picks("props|牛角包|egg tart\ncheck8|props|Y|egg tart").Any(),"translation conflict excluded");
   ok(read("props|奇异器件|quartz widget\ncheck8|props|Y|quartz widget").Single().rank==3,"unknown preserved");
   ok(!picks("pose|动作|hands out of frame, hand on cheek\ncheck8|pose|Y|hands out of frame\ncheck8|pose|Y|hand on cheek").Any(),"conflicting verified gestures");
   ok(!picks("direction|脸转右方|facing left\ncheck8|direction|Y|facing left").Any(),"different side");
   ok(!picks("gaze|视线朝左边|looking right\ncheck8|gaze|Y|looking right").Any(),"opposite gaze");
   ok(!picks("props|有三只托盘|two trays\ncheck8|props|Y|two trays").Any(),"translated quantity mismatch");
   ok(picks("props|共两只托盘|two trays\ncheck8|props|Y|two trays").Contains("two trays"),"matching count");
   ok(picks("pose|左手指向右方|pointing right\ncheck8|pose|Y|pointing right").Contains("pointing right"),"hand side differs from direction");
   ok(read("visible|发型|navy hair, aquamarine eyes, auburn hair, lilac eyes").All(a=>a.blocked),"less common identity colors");
   ok(!identity7("blue light reflected in eyes")&&!identity7("rim light on hair"),"keep reflected color");
   ok(read("gaze|直视镜头|looking at camera\ncheck8|gaze|Y|looking at camera").All(a=>a.en!="camera"),"no camera prop");
   var file=Path.GetTempFileName();
   try{
    File.WriteAllText(file,"first");var stamp=File.GetLastWriteTimeUtc(file);
    remember9(file,mark+gaze);string key=sourceKey9(file);
    appliedKey11=key;sourceImage=file;
    var job=new Dictionary<string,object>{{"reference",file},{"refKey11",key}};
    guardRC10(job);
    ok(!stale11(),"active source unchanged");
    File.WriteAllText(file,"other");File.SetLastWriteTimeUtc(file,stamp);
    List<Tag7> stale;
    ok(stale11(),"changed between closing and reopening");
    bool paused=false;try{guardRC10(job);}catch(IOException){paused=true;}
    ok(paused,"queue detects replace with same name and date");
    ok(!recall9(file,new string[15],out stale),"cache detects same size and timestamp replacement");
    string before=snapshot10();bool stopped=false;
    try{parse10(file,sky8,null,key);}catch(IOException){stopped=true;}
    ok(stopped&&before==snapshot10(),"quick run rejects replaced reference without draft mutation");
   }finally{appliedKey11=sourceImage="";File.Delete(file);}
   foreach(string alias in new[]{"gaze|直视|direct eye contact","pose|托脸|cheek supported by palm","direction|歪头|head tilted to the viewer's left","frame|平视|camera at eye level","pose|看书|reading from an open book","pose|持盘|tray held by a foreground hand","pose|指向|index finger pointing right"}){
    var parts=alias.Split('|');
    ok(picks(alias+"\ncheck8|"+parts[0]+"|Y|"+parts[2]).Length==1,"confirmed alias "+parts[2]);
   }
   ok(match7(sky8).Count(a=>a.pick)>=12,"legacy recognition");
   var sky=read(sky8+"\ncheck8|pose|Y|hand resting on cheek\ncheck8|gaze|Y|looking at camera\ncheck8|architecture|N|stone columns and arches");
   ok(sky.Count(a=>a.pick)==2&&sky.Any(a=>a.en=="stone columns and arches"&&a.blocked),"partial review of starry portrait");
   var zh=new string[15];var english=new string[15];compose7(sky,zh,english);
   ok(english[1]=="hand on cheek"&&english[2]=="looking at viewer"&&english[12]==""&&english[7]=="","composition uses reviewed picks");
  }catch(Exception e){report.Add("FAIL "+e);}
  File.WriteAllLines("testRC11.log",report);
 }
}



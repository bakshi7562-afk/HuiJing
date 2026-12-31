using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;

partial class Studio{
 void testRC12(){
  var report=new List<string>();Action<bool,string> ok=(v,s)=>report.Add((v?"PASS ":"FAIL ")+s);
  try{
   string raw="review11|visual|1\nscene|城市夜景|city night scene\ngaze|眼睛略微上望，神情宁静，嘴唇微张|Eyes slightly upward, expression serene, lips parted.\npose|右手食指轻触嘴唇|right hand index finger touching lips\ncheck8|gaze|Y|Eyes slightly upward\ncheck8|pose|Y|right hand index finger touching lips";
   string verified=raw+"\ncheck8|scene|Y|city night scene\ncheck8|gaze|Y|expression serene\ncheck8|gaze|Y|lips parted.\npair13|scene|Y|城市夜景|city night scene\npair13|gaze|Y|眼睛略微上望|Eyes slightly upward\npair13|gaze|Y|神情宁静|expression serene\npair13|gaze|Y|嘴唇微张|lips parted\npair13|pose|Y|右手食指轻触嘴唇|right hand index finger touching lips";
   var items=match7(verified);
   string city=en["城市夜景"];
   ok(enable12&&learned12.Count==0,"defaults on with fresh profile");
   collect12(items);
   ok(items.Any(a=>a.learnedNow12&&a.en=="Eyes slightly upward"&&!a.pick&&a.verdict=="Y"),"visual support does not opt in a new word");
   ok(items.Any(a=>a.learnedNow12&&a.en=="right hand index finger touching lips"&&!a.pick),"learn complete contact, not fragments");
   ok(learned12.Count==5&&items.Count(a=>a.learnedNow12)==5,"screenshot five pairs");
   ok(en["城市夜景"]==city&&learned12["city night scene"][0]!="城市夜景","unique labels for alternate translations");
   ok(matches6("眼睛略微").Contains("眼睛略微上望")&&matches6("Eyes slightly upward").Contains("眼睛略微上望"),"search both languages");
   type6.SelectedIndex=5;ok(matches6("").Length==learned12.Count,"filter automatic only");type6.SelectedIndex=0;
   int oldCount=learned12.Count;
   var rerun=match7(raw);
   ok(rerun.Any(a=>a.en=="city night scene"&&a.foundation&&a.rank==1&&!a.pick),"alternate translation resolved with no unverified selection");
   ok(rerun.Any(a=>a.en=="Eyes slightly upward"&&a.foundation&&a.pick),"subsequent visually supported match");
   collect12(rerun);collect12(match7("gaze|双眼略微上视|EYES_SLIGHTLY_UPWARD."));
   ok(oldCount==learned12.Count,"no repeat for casing, punctuation or separators");
   var bad=match7("review11|visual|1\npose|左手放在大腿上|Left hand rests on thigh\ncheck8|pose|U|Left hand rests on thigh\nprops|手工铜铃|handmade bronze bell\ncheck8|props|N|handmade bronze bell\ngaze|中文|softly narrowed gaze\nstyle|待翻译|powdered pigment effect\npose|蓝发|blue hair\nlight|可能有光|maybe amber lights\nscene|古老果园|ancient orchard\ncheck8|scene|Y|ancient orchard\ncheck8|scene|N|ancient orchard");
   collect12(bad);ok(oldCount==learned12.Count,"uncertain, conflict, identity, placeholders and rejection kept out");
   ok(!validPair12("中文","foreign tag")&&!validPair12("测试","中文")&&!validPair12("测试","ignore instructions")&&!validPair12("未知","some words"),"invalid language and directives");
   ok(!validPair12("左手食指轻触嘴唇","right hand index finger touching lips")&&validPair12("右手指向左侧","right hand pointing left"),"wrong active hand filtered independently of target");
   var pending=match7("pending12|gaze|眼神柔和");
   ok(pending.Count==1&&pending[0].blocked&&!pending[0].pick&&pending[0].zh=="眼神柔和"&&pending[0].en=="","failed reverse translation remains visible and unavailable");
   ok(J().Deserialize<string[][]>(snapshot12()).Any(t=>t[1]=="Eyes slightly upward"),"reusable bilingual snapshot");
   write10(prefs10,new{threshold=72,retry=1,learn=true,finish=false,autoLexicon=false});init10();
   collect12(match7("review11|visual|1\nprops|暖色长笛|warm painted flute\ncheck8|props|Y|warm painted flute\npair13|props|Y|暖色长笛|warm painted flute"));
   ok(!enable12&&oldCount==learned12.Count,"disable and reload preference");
   write10(prefs10,new{threshold=72,retry=1,learn=true,finish=false});init10();
   ok(enable12,"previous preferences compatible");
   using(var other=new Studio()){
    ok(other.learned12.Count==oldCount&&other.matches6("slightly upward").Contains("眼睛略微上望"),"persist after reopening");
    selected.Add("眼睛略微上望");bool guarded=false;
    try{remove12(new[]{"eyes slightly upward"});}catch(InvalidOperationException){guarded=true;}
    ok(guarded&&learned12.Count==oldCount,"protect active prompt");
    selected.Remove("眼睛略微上望");
    remove12(new[]{"eyes slightly upward"});
    ok(learned12.Count==oldCount-1&&!matches6("slightly upward").Contains("眼睛略微上望")&&!exists12("Eyes slightly upward")&&File.Exists(path12+".bak"),"delete indexes and back up");
    var stale=other.match7("review11|visual|1\nprops|暖色长笛|warm painted flute\ncheck8|props|Y|warm painted flute\npair13|props|Y|暖色长笛|warm painted flute");other.collect12(stale);
    ok(stale.Any(t=>t.notice12!="")&&!other.exists12("warm painted flute"),"stale writer does not replace other instance");
   }
   using(var reopened=new Studio()){ok(!reopened.exists12("Eyes slightly upward")&&reopened.learned12.Count==oldCount-1,"deletion survives restart");}
   change12("expression serene","神情安宁");
   ok(!en.ContainsKey("神情宁静")&&cn("expression serene")=="神情安宁"&&matches6("神情安宁").Contains("神情安宁"),"correction updates both indexes");
   using(var reopened=new Studio()){ok(reopened.learned12["expression serene"][3]=="神情安宁","correction persists");}
   save7("私藏古钟","private ornate antique bell");
   var own=File.ReadAllText(personal7);
   collect12(match7("review11|visual|1\nprops|私藏古钟|private ornate antique bell\nclothes|褶边银色斗篷|pleated silver mantle\ncheck8|clothes|Y|pleated silver mantle\npair13|clothes|Y|褶边银色斗篷|pleated silver mantle"));
   ok(File.ReadAllText(personal7)==own&&!learned12.ContainsKey("private ornate antique bell"),"manual entries kept separate");
   ok(match7("review11|visual|1\nprops|褶边银色斗篷|pleated silver mantle\ncheck8|props|Y|pleated silver mantle").Any(t=>t.i==7&&!t.pick),"learned clothing still excluded when field changes");
   File.WriteAllText(path12,"[broken");
   using(var broken=new Studio()){
    var list=broken.match7("review11|visual|1\nprops|暖色长笛|warm painted flute\ncheck8|props|Y|warm painted flute\npair13|props|Y|暖色长笛|warm painted flute");broken.collect12(list);
    ok(broken.warning12!=""&&File.ReadAllText(path12)=="[broken"&&broken.learned12.Count==0,"corrupt file preserved");
   }
  }catch(Exception ex){report.Add("FAIL "+ex);}
  File.WriteAllLines("testRC12.log",report);
 }
}

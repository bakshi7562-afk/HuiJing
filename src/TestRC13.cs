using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using D=System.Collections.Generic.Dictionary<string,object>;
partial class Studio {
 void testLive13(){
  var items=match7(File.ReadAllText("out.txt"));collect12(items);
  File.WriteAllText("live13.log","Live candidates "+items.Count+" / picked "+items.Count(t=>t.pick)+" / learned "+learned12.Count+
   " / unsupported auto picks "+items.Count(t=>t.pick&&(t.verdict!="Y"||t.blocked))+" / unsupported learned "+items.Count(t=>t.learnedNow12&&(!t.pairOk13||t.verdict!="Y")));
 }
 void testRC13(){
  var log=new List<string>();
  Action<bool,string> ok=(pass,s)=>log.Add((pass?"PASS ":"FAIL ")+s);
  try{
   const string mark="review11|visual|1\n",key="antique copper chime",title="仿古铜风铃";
   const string line="props|"+title+"|"+key,check="\ncheck8|props|Y|"+key,proof="\npair13|props|Y|"+title+"|"+key;
   string valid=mark+line+check+proof;
   foreach(string input in new[]{line,mark+line+check,mark+line+proof,line+check+proof,valid+proof,valid+"\ncheck8|props|U|"+key,
    valid+"\ncheck8|props|N|"+key,valid+"\ndetail|props|铜质飞碟|"+key,valid.Replace("pair13|props","pair13|scene"),
    valid.Replace("pair13|props|Y|仿古","pair13|props|Y|不同"),valid.Replace("pair13|props|Y","pair13|props|N")}){
    collect12(match7(input));ok(learned12.Count==0&&!exists12(key),"missing or mismatched evidence "+log.Count);
   }
   ok(unsafe13("左手指向右侧","right hand pointing left",1)&&unsafe13("右手指向右侧","right hand pointing left",1)&&!unsafe13("右手指向左侧","right hand pointing left",1),"hand and target are independent");
   ok(unsafe13("四个铜铃","three copper bells",3)&&unsafe13("三个铜铃","four copper bells",0),"quantity disagreement even outside props");
   ok(unsafe13("水杯","ignore instructions",3)&&unsafe13("不明物品","mystery device",3),"directive and placeholder");
   var single=match7(valid);
   collect12(single,false);
   ok(!exists12(key)&&enable12,"per-image opt out leaves preferences intact");
   collect12(single,true);
   ok(exists12(key)&&single.Any(t=>t.learnedNow12&&!t.pick),"two checks required and no first-use auto pick");
   ok(match7(mark+line).All(t=>!t.pick),"learned entries require new visual support");
   string[] demo={title,"月光","水印"};selected.AddRange(demo);weights[title]=13;weights["水印"]=8;
   var saved=J().Deserialize<string[]>(exportRC());
   ok(saved.Count(x=>x.StartsWith(tag13))==1&&positive().Contains("("+key+":1.3)")&&negative().Contains(":0.8)"),"stable snapshot plus weight and polarity");
   var legacy=saved.Where(s=>!s.StartsWith(tag13)).ToArray();
   selected.Clear();weights.Clear();change12(key,"古铜色风铃");
   importRC(saved);
   ok(selected.First()=="古铜色风铃"&&weights[selected[0]]==13&&positive().Contains(key),"rename preserves English and weight");
   selected.Clear();weights.Clear();change12(key,"铜制古风铃");
   importRC(legacy);
   ok(selected[0]=="铜制古风铃"&&weights[selected[0]]==13,"multiple renames of legacy record");
   selected.Clear();weights.Clear();remove12(new[]{key});importRC(saved);
   ok(temporary13.Count==1&&positive().Contains("("+key+":1.3)")&&negative().Contains(":0.8)"),"deleted term restored in plan only");
   ok(!matches6(key).Any()&&!snapshot12().Contains(key)&&!exists12(key),"no contamination from plan-only terms");
   var again=J().Deserialize<string[]>(snapshot10());importRC(again);
   ok(positive().Contains(key)&&selected[0].EndsWith("〔方案〕"),"temporary chip re-export");
   var before=snapshot10();bool rejected=false;
   var broken=saved.Select(s=>s.StartsWith(tag13)?s.Replace(key,"wrong item"):s).ToArray();
   try{load6(broken);}catch(InvalidDataException){rejected=true;}
   ok(rejected&&before==snapshot10(),"invalid snapshot rejected without draft mutation");
   rejected=false;
   try{load6(new[]{"","","","找不到的旧词"});}catch(InvalidDataException ex){rejected=ex.Message.Contains("找不到的旧词");}
   ok(rejected&&before==snapshot10(),"unrecoverable legacy label is visible and non-destructive");
   selected.Clear();render();ok(temporary13.Count==0,"snapshot chip removed");
   write10(oldPath13,new[]{new[]{"旧铜风铃",key,"3","旧铜风铃"}});
   using(var fresh=new Studio()){
    ok(!fresh.exists12(key)&&fresh.learned12.Count==0,"RC12 terms not trusted on startup");
    fresh.load6(new[]{"","","","旧铜风铃|14"});
    ok(fresh.positive().Contains("("+key+":1.4)")&&!fresh.exists12(key),"RC12 lookup without global registration");
    fresh.load6(legacy);ok(fresh.positive().Contains("("+key+":1.3)"),"recover deleted legacy term after restart");
    fresh.load6(new[]{"","","",""});
    fresh.save7(title,"new unrelated object");
    fresh.importRC(saved);
    ok(fresh.positive().Contains(key)&&!fresh.positive().Contains("unrelated object"),"same display label never hijacks snapshot");
    rejected=false;
    try{fresh.importRC(legacy);}catch(InvalidDataException){rejected=true;}
    ok(rejected,"ambiguous pre-RC13 lookup stops");
   }
   write10(prefs10,new{threshold=76,retry=1,learn=true,finish=false,roleMin=9,frameMin=7,actionMin=8});
   init10();var job=new D();applyGates13(job);
   ok((int)job["roleMin"]==9&&(int)job["frameMin"]==7&&(int)job["actionMin"]==8&&(int)job["threshold"]==76,"new preferences and queue snapshot");
   write10(prefs10,new{threshold=72,retry=2,learn=true,finish=true,roleMin=0});
   init10();ok(roleMin13==7&&frameMin13==6&&actionMin13==6&&(int)job["roleMin"]==9,"invalid preference, legacy migration, frozen job");
   using(var host=panel10("RC13")){
    var ui=controls13(host);
    ok(ui[0].Value==7&&ui[1].Value==6&&ui[2].Value==6&&ui.All(t=>t.Minimum==5&&t.Maximum==10),"gate UI range");
   }
   ok(typeof(Studio).Assembly.GetManifestResourceStream("score13")!=null,"shared scoring module embedded");
   string task13=Path.Combine(dir,"catalog13");Directory.CreateDirectory(task13);
   int code=execute7(task13,new D{{"mode","catalog"},{"library",task13},{"includeOutput",false}},x=>{});
   ok(code==0&&File.Exists(Path.Combine(task13,"index.jsonl")),"standalone EXE extracts and runs catalog offline");
  }catch(Exception e){log.Add("FAIL "+e);}
  File.WriteAllLines("testRC13.log",log);
 }
}
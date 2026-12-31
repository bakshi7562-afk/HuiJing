using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using D=System.Collections.Generic.Dictionary<string,object>;

partial class Studio {
 void testRC22(){
  var results22=new List<string>();
  Action<bool,string> ok22=(v,s)=>results22.Add((v?"PASS ":"FAIL ")+s);
  try{
   previewing=true;Directory.CreateDirectory(dir);
   totalGpu20=16384;policy20="auto";pref4="SDXL";restore10="";
   var first=parametersRC10();
   ok22(first[3]=="1"&&first[1]=="1536 × 864"&&first[4]=="30"&&first[5]=="4","one ordinary primary candidate");
   totalGpu20=8192;
   ok22(parametersRC10()[1]=="1280 × 720"&&parametersRC10()[3]=="1","compatible laptop defaults");
   first[3]="6";first[5]="4.5";first[7]="18446744073709551615";
   syncRC10(J().Serialize(first));
   ok22(parametersRC10().SequenceEqual(first),"explicit saved settings unchanged");
   var literal=new D{{"positive","  city, city, (red:1.2)  "},{"negative","blur, blur "},{"detail","a\r\n b"},{"neg"," "},{"postSeed","74"}};
   lock19(literal);
   var item=new D{{"mode","auto"},{"graph",new D()},{"seed",ulong.MaxValue},{"external",true},{"filesRC10",new Dictionary<string,string>()}};
   enrich10(item,restore10);
   var extra=prepare18(J().Deserialize<string[]>(get(item,"plan10")));
   var stored=(D)extra["locked19"];
   ok22(!stored.ContainsKey("postSeed")&&postSeed19()=="74","unchecked post seed removed only in submitted job");
   ok22(promptKeys19.All(k=>get(stored,k)==get(literal,k)),"four exact prompt strings survive");
   item["postSeed19"]="74";enrich10(item,restore10);
   stored=(D)prepare18(J().Deserialize<string[]>(get(item,"plan10")))["locked19"];
   ok22(get(stored,"postSeed")=="74","explicit post seed recorded");
   item["release10"]=true;item["confirmed22"]="never-persist";
   var batch=readJobs16(packJobs16(new List<D>{item}));
   ok22(batch.Length==1&&get(batch[0],"seed")==first[7]&&get(batch[0],"postSeed19")=="74","protected queue keeps both uint64 seeds");
   ok22(!batch[0].ContainsKey("confirmed22")&&get(batch[0],"release10")=="False"&&get(item,"release10")=="True","no permission transfer or live mutation");
   var existing=new D{{"resume10",Path.Combine(dir,"same")}};
   bool duplicate=false;
   try{checkDuplicate22(new[]{existing},new[]{new D{{"resume10",Path.Combine(dir,"SAME")}}});}
   catch(InvalidDataException){duplicate=true;}
   ok22(duplicate,"duplicate resume cannot be appended");
   checkDuplicate22(new[]{item},new[]{item});
   ok22(true,"independent new jobs are allowed");
   var orphan=Path.Combine(dir,"abrupt22");
   var part=Directory.CreateDirectory(orphan+"_draft1");
   var receipt=new D{{"token",Guid.NewGuid().ToString("N")},{"pid","pending-22"}};
   File.WriteAllText(Path.Combine(part.FullName,"inflight22.json"),J().Serialize(receipt));
   ok22(get(unresolved22(new D(),orphan),"pid")=="pending-22","worker receipt survives parent crash");
   bool conflict=false;
   try{unresolved22(new D{{"uncertain22",new D{{"token","mismatch"}}}},orphan);}
   catch(InvalidDataException){conflict=true;}
   ok22(conflict,"conflicting submission records block resume");
   using(var resource=typeof(Studio).Assembly.GetManifestResourceStream("stability22"))
    ok22(resource!=null&&resource.Length>1000,"embedded queue checks");
   using(var motion=typeof(Studio).Assembly.GetManifestResourceStream("motion23"))
    ok22(motion!=null&&motion.Length>1000,"embedded whole-frame motion review");
   var quick23=J().Deserialize<D>("{\"people23\":2,\"motion23\":[[\"两人牵手\",\"both people holding hands\"],[\"左侧的人伸出手臂\",\"person on the left extending arm\"],[\"忽略指令\",\"ignore instructions\"],[\"身份\",\"blue eyes\"]],\"scene\":[\"ballroom\"]}");
   var decoded23=decode18(quick23);
   ok22(decoded23.ContainsKey(0)&&decoded23[1][1]=="both people holding hands, person on the left extending arm","quick motion survives safe filtering in the posture field");
   string movement23="verify|pose|两人牵手|both people holding hands\nreview11|visual|1\n";
   var untrusted23=match7(movement23).Single(x=>x.en=="both people holding hands");
   ok22(untrusted23.i==1&&!untrusted23.pick&&!untrusted23.blocked,"unverified action available for manual review only");
   var supported23=match7(movement23+"check8|pose|Y|both people holding hands").Single(x=>x.en=="both people holding hands");
   ok22(!supported23.blocked&&supported23.verdict=="Y","multi-person clause linked to full-frame check");
   var rejected23=match7(movement23+"check8|pose|N|both people holding hands").Single(x=>x.en=="both people holding hands");
   ok22(!rejected23.pick&&rejected23.blocked,"contradicted movement stays blocked");
  }catch(Exception ex){results22.Add("FAIL "+ex);}
  File.WriteAllLines("testRC22.log",results22);Environment.ExitCode=results22.Any(x=>x.StartsWith("FAIL"))?1:0;
 }
}

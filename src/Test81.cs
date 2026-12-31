using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
partial class Studio{
 void test81(){
 var log=new List<string>();
 Action<bool,string> check=(ok,t)=>log.Add((ok?"PASS ":"FAIL ")+t);
 try{
 var m=new Model{path="wuwa_jinhsi.safetensors",tags=new List<string>{"1girl","solo","long hair",@"jinhsi\(wuthering waves\)"}};
 string token=draft81(m,"");
 check(token==m.tags.Last(),"fourth rank");
 check(draft81(m,"old")=="old","saved manual");
 m.trigger="official";check(draft81(m,"")=="official","author first");
 check(!match81(m,@"jinhsi:taoyaozhuozhuo\(wuthering waves\)"),"skin isolation");
 check(key81(token)==key81("Jinhsi (wuthering waves)"),"escaped");
 check(role81(new[]{token,"white hair","white dress, hair ornament"},1)==token+", white hair, hair ornament","change outfit");
 role=token+", jinhsi (wuthering waves), white hair, shoes";protectedWords=token;
 refEn[8]="close-up";check(positive().StartsWith(token)&&positive().Split(new[]{"jinhsi"},StringSplitOptions.None).Length==2&&!positive().Contains("shoes"),"protected crop and duplicates");
 check(!krea().Contains("jinhsi"),"refiner");
 refEn[8]="medium shot";refEn[1]="right index finger pointing at pastry, left hand holding tray";refEn[3]="tray, tongs";refEn[4]="strong backlight from right window";refEn[0]="bakery";
 check(advice6()==2&&positive().Contains("strong backlight")&&krea().Contains("pointing at pastry"),"bakery");
 foreach(var id in new[]{"wuwa_jinhsi","wuwa_jinhsi_peach","endfield_si"}){
 var f=home+@"\models\loras\"+id+".safetensors";
 if(!File.Exists(f)){log.Add("SKIP "+id);continue;}
 var a=new Model{path=f};a.read();string word=draft81(a,"");log.Add(id+" "+word);
 check(id=="endfield_si"?word.Contains("si_endfield"):word.Contains("jinhsi")&&word.Contains("taoyaozhuozhuo")==id.EndsWith("peach"),id);
 }
 var jobPath=Environment.GetEnvironmentVariable("HUIJING_TEST_JOB");
 if(!string.IsNullOrEmpty(jobPath)){
  var job=J().Deserialize<Dictionary<string,object>>(File.ReadAllText(jobPath));
  var src=(Dictionary<string,object>)job["graph"];
  Func<Dictionary<string,object>,string,Dictionary<string,object>> inputs=(g,n)=>(Dictionary<string,object>)((Dictionary<string,object>)g[n])["inputs"];
  string original=get(inputs(src,"3"),"text");
  modelFile=Path.Combine(home+@"\models\loras",get(inputs(src,"2"),"lora_name"));name=Path.GetFileNameWithoutExtension(modelFile);
  var local=new Model{path=modelFile};local.read();protectedWords=draft81(local,"");role=protectedWords;seed=get(inputs(src,"11"),"seed");
  refEn=new string[15];custom.Text=original;
  var export=J().Deserialize<Dictionary<string,object>>(graph("sample.png",0.25,1536,864));
  check(get(inputs(export,"3"),"text").StartsWith(token)&&get(inputs(export,"3"),"text").Contains("bakery")&&get(inputs(export,"2"),"lora_name")==name+".safetensors"&&get(inputs(export,"11"),"seed")==seed&&!krea().Contains("jinhsi"),"saved bakery graph");
 }
 // A fresh installation can have an empty output directory. Never crawl personal files in a self-test.
 var testOutput=Directory.CreateDirectory(Path.Combine(dir,"output")).FullName;
 var map=J().Deserialize<Dictionary<string,Dictionary<string,int>>>(history81(testOutput));
 check(map.Count==0,"embedded history reader on empty output");
 }catch(Exception e){log.Add("FAIL "+e);}
 File.WriteAllLines("test81.log",log);
 }
}

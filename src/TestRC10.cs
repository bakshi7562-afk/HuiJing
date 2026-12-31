using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using D=System.Collections.Generic.Dictionary<string,object>;

partial class Studio{
 void testRC10(){
  var log=new List<string>();
  Action<bool,string> ok=(v,k)=>log.Add((v?"PASS ":"FAIL ")+k);
  try{
   string[] cases={
    "pose|托脸|she is resting her cheek on her palm",
    "pose|读书|the subject is reading an open book",
    "pose|身体前倾|she leans forward",
    "pose|托下巴|her chin rests on her fist",
    "gaze|眼神和表情|looking at the camera and smiling slightly",
    "pose|动作组合|leaning forward while pointing to the left",
    "gaze|凝视|she is looking directly at the viewer",
    "shot|近景|a tight close-up of the face",
    "direction|歪头|her head is tilted to the left",
    "frame|平视|at eye level",
    "light|柔光|soft lighting from the front",
    "light|光线|warm light from behind",
    "scene|店铺|inside the bakery",
    "style|高饱和色彩|highly saturated colors",
    "paint|虚化|the background is blurred",
    "gaze|闭眼|her eyes are closed",
    "props|甜点|croissants and strawberry cream tarts",
    "pose|持伞|she is holding an umbrella"};
   int picked=0,unknown=0;
   foreach(string item in cases){
    var tags=match7(item);
    log.Add(item+" -> "+string.Join(", ",tags.Select(a=>a.rank+"/"+a.en)));
    if(tags.Any(a=>a.pick))picked++;
    if(tags.Any(a=>a.rank==3))unknown++;
   }
   log.Add("Variants "+cases.Length+", picked "+picked+", outside "+unknown);
   ok(unknown==0&&picked>=16,"caption variants");
   Func<string,string[]> auto=raw=>match7(raw).Where(tag=>tag.pick).Select(tag=>tag.en).ToArray();
   ok(auto(cases[4]).SequenceEqual(new[]{"looking at viewer","slight smile"}),"gaze and smile split");
   ok(auto(cases[5]).SequenceEqual(new[]{"leaning forward","pointing left"}),"parallel action split");
   ok(auto(cases[5]+"\ncheck8|pose|N|leaning forward while pointing to the left").Length==0,"negative covers both actions");
   ok(auto(cases[4]+"\ncheck8|gaze|U|looking at the camera and smiling slightly").Length==0,"uncertain compound");
   ok(auto("gaze|可能看镜头|possibly looking at the camera and smiling slightly").Length==0,"no speculative split");
   ok(auto("pose|指右|leaning forward while pointing to the left").Length==0,"Chinese side conflict");
   ok(auto("gaze|蓝眼睛|her eyes are blue").Length==0,"identity guarded");
   ok(auto("gaze|矛盾|her eyes are closed, looking at viewer").Length==0,"closed eyes conflict");
   ok(auto(cases[8]).SequenceEqual(new[]{"head tilted left"}),"tilt distinct from facing");
   ok(auto("pose|动作|leaning forward while assembling a clock").Length==0,"unresolved clause preserved");
   ok(auto("gaze|动作|looking to the left and looking to the right").Length==0,"split gaze conflict");
   ok(auto("pose|动作|she is holding a book with both hands").Contains("holding a book with both hands"),"preserve both hands");
   ok(auto("pose|动作|she is not holding an umbrella").Length==0,"negative verb");
   custom.Text="starry sky, looking at viewer";
   string legacy=snapshot10();
   var p=new[]{@"models2\example.safetensors","864 × 1536","0","3","41","5.5","32","31415"};
   syncRC10(J().Serialize(p));var t=task();
   ok(t.Contains(p[0])&&t.Contains("864×1536，41 steps，CFG 5.5")&&t.Contains("候选 3 张"),"portrait SDXL parameters");
   ok(t.Contains("1440×2560")&&t.Contains("denoise 0.32")&&t.Contains("Seed 31415"),"post parameters");
   var outside=match7("scene|陌生地点|quartz outpost\ncheck8|scene|Y|quartz outpost").Single();
   ok(outside.why.StartsWith("看图支持")&&!outside.pick&&outside.rank==3,"confirmed unknown retains outside state");
   var recorded=new D{{"seed",8765}};
   enrich10(recorded,restore10);
   var stored=J().Deserialize<string[]>(get(recorded,"plan10"));
   ok(checkedRC10(get(recorded,"preset10"))[7]=="8765"&&checkedRC10(planPresetRC10(stored))[7]=="8765"&&seed=="31415","recorded seed independent of current settings");
   var saved=exportRC();
   var g=J().Deserialize<D>(graph("x.png",.25,864,1536,2468));
   Func<string,D> input=id=>(D)((D)g[id])["inputs"];
   ok(get(input("11"),"seed")=="2468"&&get(input("11"),"steps")=="41"&&get(input("1"),"ckpt_name")==p[0],"Canny and seed override");
   importRC(J().Deserialize<string[]>(legacy));
   ok(restore10==""&&task().Contains("1536×864，30 steps"),"legacy resets");
   importRC(J().Deserialize<string[]>(saved));
   ok(task()==t&&parametersRC10().SequenceEqual(p),"round trip");
   optionsRC10("SDXL","567");ok(task().Contains("Seed 567")&&task().Contains("864×1536"),"main seed");
   optionsRC10(turbo4,"321");ok(task().Contains(unet4)&&task().Contains("8 steps")&&restore10=="","family switch");
   var k=new[]{turbo4,"1344 × 896","9","1","11","1","15","42"};
   syncRC10(J().Serialize(k));importRC(J().Deserialize<string[]>(exportRC()));
   ok(task().Contains(edit4)&&task().Contains("2560×1712")&&task().Contains("11 steps")&&task().Contains("细化 Seed 42"),"turbo edit");
   var before=snapshot10();
   foreach(string bad in new[]{"1","5","8","10","-1"}){
    var invalid=J().Deserialize<string[]>(before);invalid[0]="bad";k[2]=bad;
    invalid[invalid.Length-1]=tagRC10+J().Serialize(k);
    bool rejected=false;try{importRC(invalid);}catch(InvalidDataException){rejected=true;}
    ok(rejected&&before==snapshot10(),"rejected control "+bad);
   }
   p[0]=@"..\wrong.safetensors";bool failed=false;try{syncRC10(J().Serialize(p));}catch(InvalidDataException){failed=true;}
   ok(failed&&before==snapshot10(),"invalid path");
   var job=new D();var file=Path.GetTempFileName();
   try{
    job["filesRC10"]=stampsRC10(new[]{file,file});guardRC10(job);ok(true,"unchanged inputs");
    File.WriteAllText(file,"changed");failed=false;try{guardRC10(job);}catch(IOException){failed=true;}
    ok(failed,"replaced input");
   }finally{File.Delete(file);}
   failed=false;try{guardRC10(job);}catch(IOException){failed=true;}ok(failed,"missing input");
  }catch(Exception ex){log.Add("FAIL "+ex);}
  File.WriteAllLines("testRC10.log",log);
 }
}


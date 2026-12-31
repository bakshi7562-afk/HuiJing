using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Linq;
using D=System.Collections.Generic.Dictionary<string,object>;
partial class Studio {
 // Independent UI/serialization tests. No drawing backend and no external files required.
 void testRC16(){
  var log=new List<string>();Action<bool,string> ok=(v,t)=>log.Add((v?"PASS ":"FAIL ")+t);
  Action<Action,string> reject=(action,t)=>{try{action();ok(false,t);}catch(InvalidDataException){ok(true,t);}};
  string folder=Path.Combine(Path.GetTempPath(),"Huijing16-"+Guid.NewGuid().ToString("N"));
  Directory.CreateDirectory(folder);
  try{
   var dim=new Size(1536,864);
   var points=new[]{new Point(380,540),new Point(620,430),new Point(550,884)};
   var initial=calibrate16(null,points,dim);
   ok(get(initial,"x")=="500"&&get(initial,"span")=="240"&&get(initial,"dy16")=="-110","manual landmarks when detection fails");
   ok(get(initial,"aspect")=="1778"&&get(initial,"chin")=="884"&&get(initial,"y")=="485","manual aspect and chin");
   ok(get(calibrate16(null,new[]{points[1],points[0],points[2]},dim),"dy16")=="-110","eyes accepted in reverse order");
   reject(()=>calibrate16(null,new[]{points[1],points[1],points[2]},dim),"same eye twice");
   reject(()=>calibrate16(null,new[]{points[0],points[1],Point.Empty},dim),"chin above eyes");
   reject(()=>calibrate16(null,new Point[2],dim),"two points insufficient");
   foreach(object v in new object[]{null,new int[0][],new[]{new[]{1,2}},new[]{new[]{0,0,1000,0,1000,1000,0,1000}},new[]{new[]{0,0,300,1001,350,560}},new[]{new[]{310,810,312,815,315,810}}})
    reject(()=>regions16(new D{{"keep16",v}}),"invalid region");
   string a=Path.Combine(folder,"sample.png"),b=Path.Combine(folder,"draft_02.png");
   using(var sample=new Bitmap(1536,864)){
    using(var g=Graphics.FromImage(sample))g.Clear(Color.SteelBlue);
    sample.Save(a);using(var g=Graphics.FromImage(sample))g.Clear(Color.DarkSlateBlue);sample.Save(b);
   }
   ok(savedSeed16(b)=="","missing seed not invented");
   string jp=Path.ChangeExtension(b,".json");
   var sampler=new D{{"class_type","KSampler"},{"inputs",new D{{"seed",ulong.MaxValue}}}};
   File.WriteAllText(jp,J().Serialize(new D{{"11",sampler}}));
   ok(savedSeed16(b)==ulong.MaxValue.ToString(),"full precision actual seed");
   File.WriteAllText(jp,J().Serialize(new D{{"11",sampler},{"12",sampler}}));
   ok(savedSeed16(b)=="","multiple samplers are ambiguous");
   File.WriteAllText(jp,"{invalid");ok(savedSeed16(b)=="","bad metadata ignored");
   var rect=center16(new Size(1600,900),new Size(768,768));
   ok(Math.Abs(rect.X-350)<.1&&Math.Abs(rect.Width-900)<.1,"wipe central crop");
   using(var im=load16(b))using(var wipe=new Wipe16{Size=dim,After=im}){
    wipe.ChangeZoom(12,new Point(100,100));ok(wipe.zoom==6&&wipe.cx<.5f,"cursor zoom anchored");
    wipe.Reset16();ok(wipe.zoom==1&&wipe.cx==.5f&&wipe.fraction==.5f,"wipe reset");
   }
   string src=File.Exists("example-before.png")?"example-before.png":a;
   string dst=File.Exists("example-after.png")?"example-after.png":b;
   using(var form=new Form{Size=new Size(px(1100),px(670))})using(var im=load16(src)){
    var cal=calibrateDialog16(form,im,null,true);
    ok(cal!=null&&regions16(cal).Length==1&&get(cal,"focus16")=="True","interactive dialog applies points and free region");
    wipeDialog16(form,src,dst,true);
    ok(File.Exists("preview-wipe16.png"),"render split comparison");
   }
   string text="review11|visual|1\nportrait14|1|"+J().Serialize(new D{{"marks",initial},{"hands",1},{"side","left"},{"contact","touch"},{"shot","extreme"},{"eyes","open"},{"mouth","smile"},{"hand15",new[]{335,709,517,1000}}});
   compose7(match7(text),refZh,refEn);marks14=measurement14(read14(text));
   sourceImage=a;appliedKey11=sourceKey9(a);
   marks14["keep16"]=new[]{new[]{330,710,400,801,339,950},new[]{960,50,995,50,995,120,960,120}};
   marks14["focus16"]=true;
   ok(ready15(),"manual single hand eligible for zones");
   string saved=snapshot10();load6(new[]{"","","",""});importRC(J().Deserialize<string[]>(saved));
   ok(ready15()&&regions16(marks14).Length==2,"restored plan keeps regions");
   var job=new D{{"mode","auto"},{"external",true},{"release10",true},{"graph",new D{{"11",sampler}}},{"reference",a},{"seed",123UL},{"width",1536},{"height",864},{"canny",true},{"filesRC10",stampsRC10(new[]{a})}};
   enrich10(job,J().Serialize(parametersRC10()));
   attach14(job,true);
   ok(!job.ContainsKey("keep16")&&get(job,"detail16")=="True","manual score uses close-up detail, not preservation mask");
   var target=(D)job["portrait14"];
   ok(!((D)target["marks"]).ContainsKey("keep16")&&Math.Abs(Convert.ToDouble(target["tilt16"])+14.5)<.2,"physical angle in degrees");
   enable15(job);
   ok(regions16(job).Length==2&&get(job,"focus16")=="True","only zones receive keep layers");
   job["release10"]=true;
   var tasks=new List<D>{job};var bytes=packJobs16(tasks);
   var loaded=readJobs16(bytes);
   ok(loaded.Length==1&&get(loaded[0],"release10")=="False"&&get(job,"release10")=="True","restore strips prior external unload permission");
   ok(get(loaded[0],"seed")=="123"&&regions16(loaded[0]).Length==2,"queue round trip");
   string snapshot=Path.Combine(folder,"test.hjqueue");
   saveQueue16(snapshot,tasks);saveQueue16(snapshot,tasks);
   ok(readJobs16(File.ReadAllBytes(snapshot)).Length==1,"atomic replace");
   reject(()=>packJobs16(new List<D>()),"empty job list");
   File.SetLastWriteTimeUtc(a,DateTime.UtcNow.AddHours(-1));
   try{readJobs16(bytes);ok(false,"stale files");}catch(IOException){ok(true,"stale files");}
   load6(new[]{"","","",""});
   drawing7(true);
   var base16=AppDomain.CurrentDomain.BaseDirectory;
   ok(File.Exists(Path.Combine(base16,"offline_draft.json"))&&File.Exists(Path.Combine(base16,"offline_k9_draft.json")),"drawing panel SDXL and KREA2 dry runs");
   ok(File.Exists(Path.Combine(base16,"pass72.log")),"candidate browser, preset and ranking dialog");
  }catch(Exception e){log.Add("FAIL "+e);}
  finally{
   foreach(var f in new[]{"test.hjqueue","sample.png","draft_02.png","draft_02.json"})File.Delete(Path.Combine(folder,f));
   if(!Directory.EnumerateFileSystemEntries(folder).Any())Directory.Delete(folder);
   File.WriteAllLines("testRC16.log",log);
  }
 }
}

using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using D=System.Collections.Generic.Dictionary<string,object>;

partial class Studio{
 void testRC27(){
  var lines=new List<string>();
  Action<bool,string> ok=(v,s)=>lines.Add((v?"PASS ":"FAIL ")+s);
  Action<Action,string> reject=(fn,s)=>{try{fn();ok(false,s);}catch(InvalidDataException){ok(true,s);}};
  try{
   previewing=true;Directory.CreateDirectory(dir);
   var a=defaults27(false);var b=defaults27(true);
   validate27(a,waiRC10,false);validate27(b,Path.Combine("local",waiRC10),true);
   ok((int)b["long2"]<(int)a["long2"]&&(int)b["long3"]<(int)a["long3"],"compact targets");
   ok(caption27(a)=="仅二采"&&caption27(null)=="不加采","opt in second pass");
   reject(()=>validate27(a,turbo4,false),"no KREA as WAI base");
   reject(()=>validate27(a,"other.safetensors",false),"no silent model replacement");
   foreach(string key in a.Keys){
    var bad=new D(a);bad[key]=0;
    reject(()=>validate27(bad,waiRC10,false),"bounds "+key);
   }
   var testDir=Path.Combine(dir,"multi27");Directory.CreateDirectory(testDir);
   var file=Path.Combine(testDir,"wai2.png");
   using(var bm=new Bitmap(300,160))bm.Save(file,System.Drawing.Imaging.ImageFormat.Png);
   var job=new D{{"source",file},{"direct18",true}};
   reject(()=>assign27(job,a,waiRC10,"krea",false),"no offline post");
   assign27(job,a,waiRC10,"none",false);
   ok(get(job,"count")=="1"&&get(job,"hash27").Length==64&&get(job,"protected27")=="False","single selected file");
   Directory.CreateDirectory(Path.Combine(testDir,"swap84"));
   File.WriteAllText(Path.Combine(testDir,"swap84","wai2.png.ok"),sha27(file));
   ok(protected27(file),"mask expected");
   job.Remove("direct18");a["last"]=3;
   assign27(job,a,waiRC10,"upkrea",false);a["steps3"]=15;
   ok(get(job,"post27")=="upkrea"&&get((D)job["wai27"],"steps3")=="12","isolated plan and optional post");
   var task=new D();assign27(task,a,waiRC10,"none",true);
   ok(task.Count==1&&task.ContainsKey("wai27"),"queue only stores plan");
   var wrong=new D(a);wrong["long3"]=768;
   reject(()=>validate27(wrong,waiRC10,false),"do not shrink third");
   a["start"]=3;validate27(a,waiRC10,false);
   reject(()=>validate27(a,waiRC10,true),"no queue starting at third");
   string after="";int noise=0;
   var third=dialog27(this,null,file,false,16,(p,n)=>{after=p;noise=n;},true);
   ok(caption27(third)=="仅三采"&&after=="none"&&noise==10,"continue from second without KREA");
   var offline=dialog27(this,null,Path.Combine(testDir,"draft_01.png"),true,16,(p,n)=>after=p,true);
   ok(caption27(offline)=="仅二采"&&after=="none","manual offline defaults");
   var q=dialog27(this,null,null,false,0,(p,n)=>{},true);
   ok(q.Count==0,"queue unchanged by default");
   var both=dialog27(this,(D)task["wai27"],null,false,0,(p,n)=>{},true);
   ok(caption27(both)=="二采 + 三采","queue keeps both passes");
   ok(typeof(Studio).Assembly.GetManifestResourceNames().Contains("multipass27"),"embedded runtime");
  }catch(Exception ex){lines.Add("FAIL "+ex);}
  File.WriteAllLines("testRC27.log",lines);Environment.ExitCode=lines.Any(s=>s.StartsWith("FAIL"))?1:0;
 }
}
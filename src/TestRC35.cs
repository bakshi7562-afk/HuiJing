using System;
using System.IO;
using System.Drawing;
using System.Collections.Generic;
using System.Linq;
using D=System.Collections.Generic.Dictionary<string,object>;
partial class Studio{
 void testRC35(){
  var lines=new List<string>();
  Action<bool,string> ok=(v,s)=>lines.Add((v?"PASS ":"FAIL ")+s);
  Action<Action,string> reject=(fn,s)=>{try{fn();ok(false,s);}catch(InvalidDataException){ok(true,s);}};
  try{
   previewing=true;Directory.CreateDirectory(dir);
   var raw="old angle, open eyes, lips parted";
   var empty=new List<int[]>();
   Func<D> job=()=>new D{{"detail",raw},{"neg","custom"},{"denoise",.23m}};
   var prompts=new HashSet<string>();
   for(int i=0;i<=8;i++){
    D d=job();var plan=plan35(i,"watercolor test",true,false,true,false,empty);
    apply35(d,plan,strengths35[i]);
    string word=get(d,"detail");prompts.Add(word);
    ok((i==8?word==raw&&get(d,"neg")=="custom":!word.Contains("lips parted")&&word.Contains("eyelid")&&word.Contains("background"))&&
     (decimal)d["denoise"]==strengths35[i]/100m,"style "+i+" prompt and strength");
   }
   ok(prompts.Count==9,"distinct profiles");
   ok(strength36(5,true)==54&&strength36(5,false)==64,"separate strength for face-safe and open photo");
   ok(preferHands36(5)&&preferHands36(4)&&!preferHands36(3),"strong styles guard hands");
   ok(guard36(2)&&guard36(6)&&!guard36(3),"default ornament policy");
   ok(!(bool)((D)plan35(6,"",true,false,true,false,empty,false,false)["tune36"])["ornaments"],"ornament opt out");
   ok(!(bool)((D)plan35(6,"",true,false,false,true,new List<int[]>{new[]{-1,2,3,500,600}},false,true)["tune36"])["ornaments"],"manual-only edit keeps explicit scope");
   ok(text35(7,"ink wash",true,false,true).StartsWith("ink wash"),"style instruction first");
   ok(brushIds36(6,new List<int[]>{new[]{2,0,0,400,500},new[]{2,600,0,800,500}}).SequenceEqual(new[]{2,6}),"unique adapter list for mixed styles");
   var noBrush=plan35(6,"",true,false,true,false,empty,false);
   ok(((int[])((D)noBrush["tune36"])["brushes"]).Length==0,"manual opt out");
   var localBrush=plan35(2,"",true,false,true,false,empty);
   ok(((int[])((D)localBrush["tune36"])["brushes"]).Length==(available36(2)?1:0),"use only installed adapter");
   reject(()=>plan35(7," ",true,true,false,false,empty),"blank custom prompt");
   reject(()=>plan35(3,"",false,false,true,true,empty),"empty local mode");
   reject(()=>plan35(3,"",false,false,false,false,new List<int[]>{new[]{2,0,35,10001,40}}),"bounds check");
   var boxes=new List<int[]>{new[]{4,100,50,5000,3000},new[]{4,5200,50,8900,4500},new[]{-2,1500,2300,2000,2700}};
   D p=plan35(3,"",true,true,true,false,boxes);
   ok(((D)p["layers"]).Count==1,"one round per extra style");
   ok(get((D)((D)p["layers"])["4"],"noise")==strengths35[4].ToString(invRC10),"material strength");
   boxes[0][0]=-1;ok(((int[][])p["boxes"])[0][0]==4,"deep-copy marks");
   D q=J().Deserialize<D>(J().Serialize(p));
   ok(get(q,"face")=="True"&&get(q,"background")=="True"&&((D)q["layers"]).Count==1,"queue serialization");
   var r=fit34(new Size(800,400),new Size(500,500));
   ok(box35(new Point(50,30),new Point(80,120),r,0)==null,"ignore padding");
   ok(box35(new Point(100,150),new Point(101,300),r,0)==null,"ignore click");
   ok(box35(new Point(250,250),new Point(-90,800),r,-2).SequenceEqual(new[]{-2,0,5000,5000,10000}),"clamp and reverse drag");
   using(var stream=typeof(Studio).Assembly.GetManifestResourceStream("style35"))ok(stream!=null&&stream.Length>3000,"embedded worker");
   using(var scene=new Bitmap(800,450)){
    string path=Path.Combine(dir,"scene.png");scene.Save(path,System.Drawing.Imaging.ImageFormat.Png);
    var d=job();
    ok(dialog35(this,d,path,scene,false,false,true)&&get(d,"source35")==sha27(path),"accept chosen candidate");
    var preset=(D)d["style35"];
    ok((int)preset["style"]==3&&(bool)preset["face"]&&(bool)preset["background"]&&(decimal)d["denoise"]==.26m,"default selection");
    d=job();ok(dialog35(this,d,"",null,true,false,true)&&!d.ContainsKey("source35"),"queue defers layout until selection");
    d=job();locked19["detail"]=raw;
    ok(dialog35(this,d,path,scene,false,true,true)&&get(d,"detail")==raw&&(decimal)d["denoise"]==.23m,"preserve locked text and original noise");
    locked19.Clear();
   }
  }catch(Exception e){lines.Add("FAIL "+e);}
  File.WriteAllLines("testRC35.log",lines);Environment.ExitCode=lines.Any(t=>t.StartsWith("FAIL"))?1:0;
 }
}

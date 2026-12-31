using System;
using System.IO;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using System.Collections.Generic;
using D=System.Collections.Generic.Dictionary<string,object>;
partial class Studio {
 void testRC15(){
  var log=new List<string>();Action<bool,string> ok=(v,s)=>log.Add((v?"PASS ":"FAIL ")+s);
  try{
   var a=new D{{"x",504},{"y",484},{"chin",887},{"span",240},{"aspect",1778}};
   var info=new D{{"marks",a},{"hands",1},{"side","left"},{"contact","touch"},{"shot","extreme"},{"eyes","open"},{"gaze","viewer"},{"mouth","smile"},{"hand15",new[]{335,709,517,1000}}};
   string text="review11|visual|1\nportrait14|1|"+J().Serialize(info);
   marks14=measurement14(read14(text));
   ok(box15(marks14).SequenceEqual(new[]{335,709,517,1000}),"single hand location recorded");
   foreach(var bad in new object[]{true,null,new[]{0,300,5,600},new[]{0,99,420,1001},new[]{68,23,45,965},new object[]{true,20,50,90}})
    ok(box15(new D{{"hand15",bad}})==null,"reject malformed hand box");
   var rect=fit15(new Size(1000,1000),new Size(1600,900));
   ok(norm15(rect,new Point(500,500))==new Point(500,500)&&norm15(rect,new Point(0,0))==Point.Empty&&norm15(rect,new Point(1200,1000))==new Point(1000,1000),"letterbox normalization and clamp");
   compose7(match7(text),refZh,refEn);
   sourceImage=Application.ExecutablePath;appliedKey11=sourceKey9(sourceImage);
   ok(ready15()&&parametersRC10()[2]=="10","automatic SDXL zones on known hand");
   ok(positive().Contains("(only one hand lightly touching cheek on image left:1.12)")&&!positive().Contains("only one hand visible"),"merge repeated contact terms");
   var job=new D{{"reference",sourceImage},{"width",1536},{"height",864},{"canny",true}};
   attach14(job,true);enable15(job);
   ok(get(job,"zones15")=="True"&&get(job,"review15")=="True"&&box15(job)!=null,"separate hand and face controls");
   ok(!((D)((D)job["portrait14"])["marks"]).ContainsKey("hand15"),"hand in source coordinates only");
   var saved=snapshot10();load6(new[]{"","","",""});ok(!ready15(),"reset on older plan");
   importRC(J().Deserialize<string[]>(saved));ok(ready15()&&box15(marks14)[1]==709,"hand survives save and restore");
   marks14["hand15"]=new[]{601,600,900,970};ok(!ready15(),"box on opposite cheek blocks zones");
   marks14.Remove("hand15");ok(!ready15(),"single hand without coordinates uses normal contour");
   bool rejected=false;try{enable15(job);}catch(InvalidDataException){rejected=true;}ok(rejected,"no implicit fallback on explicit request");
   rejected=false;try{checkedRC10(J().Serialize(new[]{turbo4,sizesRC10[0],"10","1","8","1","23","随机"}));}catch(InvalidDataException){rejected=true;}ok(rejected,"KREA2 disallows SDXL zones");
   ok(typeof(Studio).Assembly.GetManifestResourceStream("zones15")!=null,"embedded guide engine");
  }catch(Exception ex){log.Add("FAIL "+ex);}
  File.WriteAllLines("testRC15.log",log);
 }
}

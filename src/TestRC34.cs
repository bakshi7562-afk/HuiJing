using System;
using System.IO;
using System.Drawing;
using System.Collections.Generic;
using System.Linq;
using D=System.Collections.Generic.Dictionary<string,object>;

partial class Studio{
 void testRC34(){
  var lines=new List<string>();
  Action<bool,string> pass=(v,s)=>lines.Add((v?"PASS ":"FAIL ")+s);
  try{
   previewing=true;Directory.CreateDirectory(dir);
   var a=new D{{"eyes","open"},{"lids34","half"},{"gaze34","viewer"},{"mouth34","slight smile"},{"lips34","together"},{"points34",new[]{275,375,455,335,377,512}}};
   string raw="review11|visual|1\npeople23|1|ok\nanchors26|1|"+J().Serialize(a)+"\ngaze|闭眼|closed eyes\ncheck8|gaze|Y|closed eyes";
   var items=match7(raw).Where(t=>t.pick).Select(t=>t.en).ToArray();
   pass(items.Contains("half-lidded eyes")&&!items.Contains("open eyes")&&!items.Contains("closed eyes"),"partial iris is not full aperture");
   pass(items.Contains("looking at viewer")&&items.Contains("gentle smile"),"gaze and smile in reference suggestions");
   var quick=decode18(new D{{"people23",1},{"anchors26",a},{"eyes","closed"},{"mouth","open"},{"gaze","away"}})[2][1];
   pass(quick.Contains("half-lidded")&&quick.Contains("looking at viewer")&&quick.Contains("gentle smile")&&!quick.Contains("closed")&&!quick.Contains("away"),"quick and deep paths agree");
   pass(extract26(raw.Replace("people23|1","people23|2"))==null,"do not apply one face to a group");
   pass(direction34(new D{{"eyes","closed"},{"gaze34","viewer"}})==0,"no closed-eye gaze");
   pass(mood34(new D{{"mouth34","slight smile"},{"lips34","parted"}})==8,"slight smile with parted lips");
   pass(lid34(new D{{"eyes","open"},{"lids34","wide"}})==4,"wide aperture");
   pass(lid34(new D{{"eyes","open"},{"lids34","unknown"}})==0,"uncertain aperture avoids forcing eyes open");
   pass(fit34(new Size(800,400),new Size(500,500))==new Rectangle(0,125,500,250),"manual click removes letterboxing");
   pass(usable34(coords34(a),new Size(800,600))&&!usable34(coords34(a),new Size(96,72)),"decline tiny faces");
   var file=Path.Combine(dir,"e34.png");
   using(var img=new Bitmap(600,400)){
    using(var g=Graphics.FromImage(img)){g.Clear(Color.Black);g.FillRectangle(Brushes.White,80,40,300,290);}
    img.Save(file,System.Drawing.Imaging.ImageFormat.Png);
   }
   sourceImage=ref84=source84=file;maskKey19=appliedKey11=sourceKey9(file);mask84=Convert.ToBase64String(File.ReadAllBytes(file));
   lock26=identity28=guide34=smart=true;
   points34=coords34(a);eyes26=sourceEye34=lid34(a);gaze34=sourceGaze34=direction34(a);mouth34=sourceMouth34=mood34(a);
   const string prior="blue eyes, open eyes, Eyes slightly downcast, slight smile, lips parted, head tilted left, hands on table";
   var result=revise26(prior,false);
   pass(!result.Contains("downcast")&&!result.Contains("lips parted")&&result.Contains("half-lidded")&&result.Contains("looking at viewer")&&result.Contains("gentle smile"),"remove conflicting automatic terms");
   pass(result.Contains("blue eyes")&&result.Contains("head tilted")&&result.Contains("hands on table"),"preserve identity and pose");
   pass(revise26(prior,true).Contains("upper eyelids")&&!revise26(prior,true).Contains(":1."),"detail pass natural language");
   pass(negative26("squinting, sleeping, watermark").Contains("wide-eyed")&&!negative26("squinting, sleeping").Contains("sleeping"),"compatible negatives");
   var task=new D();stamp26(task);
   pass(task.ContainsKey("face34")&&get((D)task["face34"],"eyes")=="True"&&get((D)task["face34"],"mouth")=="True","guide both regions");
   var saved=exportRC();read26(null);importRC(J().Deserialize<string[]>(saved));
   pass(points34.SequenceEqual(coords34(a))&&guide34&&gaze34==1&&mouth34==1&&eyes26==3,"plan and normalized points round trip");
   gaze34=4;task=new D();stamp26(task);
   pass(get((D)task["face34"],"eyes")=="False"&&get((D)task["face34"],"mouth")=="True"&&revise26(prior,false).Contains("looking left"),"manual gaze releases eye contours only");
   mouth34=2;task=new D();stamp26(task);
   pass(!task.ContainsKey("face34")&&revise26(prior,false).Contains("neutral expression"),"release both overridden contours");
   eyes26=2;result=revise26(prior+", looking away",false);
   pass(!result.Contains("looking")&&!result.Contains("downcast")&&result.Contains("closed eyes"),"closed eyes suppress automatic gaze");
   eyes26=4;gaze34=3;
   pass(revise26(prior,false).Contains("wide-eyed")&&revise26(prior,false).Contains("looking up"),"wide and up are independent");
   eyes26=3;gaze34=mouth34=1;custom.Text="looking down, pout";
   pass(!revise26(prior,false).Contains("looking at viewer")&&!revise26(prior,false).Contains("gentle smile"),"custom prompt wins");
   custom.Clear();locked19["positive"]="original";task=new D();stamp26(task);
   pass(positive()=="original"&&!task.ContainsKey("face34"),"raw lock disables guidance");locked19.Clear();
   try{valid34(new D{{"gaze34",99}});pass(false,"range");}catch(InvalidDataException){pass(true,"reject invalid gaze");}
   try{valid34(new D{{"points34",new[]{500,100,230,100,400,300}}});pass(false,"order");}catch(InvalidDataException){pass(true,"reject reversed points");}
   read34(new D());pass(points34==null&&!guide34&&mouth34==0&&gaze34==0,"old plans leave new controls off");
  }catch(Exception ex){lines.Add("FAIL "+ex);}
  File.WriteAllLines("testRC34.log",lines);Environment.ExitCode=lines.Any(t=>t.StartsWith("FAIL"))?1:0;
 }
}

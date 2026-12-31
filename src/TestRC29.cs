using System;
using System.Drawing;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using D=System.Collections.Generic.Dictionary<string,object>;
partial class Studio{
 void testRC29(){
  var lines=new List<string>();
  Action<bool,string> pass=(v,n)=>lines.Add((v?"PASS ":"FAIL ")+n);
  try{
   previewing=true;Directory.CreateDirectory(dir);
   using(var lib=typeof(Studio).Assembly.GetManifestResourceStream("selective29"))pass(lib!=null&&lib.Length>8000,"embedded selection engine");
   read29(null);pass(precision29&&bridge29&&!shadow29&&areas29=="","opt-in shadow only");
   read29(new D());pass(!shadow29,"legacy plan keeps original wall");
   const string detail="{\"hands\":[[120,140,200,280]],\"prop\":null}";
   read29(new D{{"precision29",true},{"bridge29",true},{"shadow29",true},{"areas29",detail}});
   var empty=new D();save29(empty);pass(empty.Count==0,"omit settings outside swap");
   sourceImage=ref84=source84="scene";mask84="mask";lock26=true;
   var plan=new D();save26(plan);read26(null);read26(plan);
   pass(shadow29&&areas29==detail&&bridge29&&precision29,"plan restores guard coordinates");
   var task=new D();stamp26(task);pass(get(task,"areas29")==detail&&get(task,"shadow29")=="True","task includes shade and hands");
   read29(new D{{"precision29",false},{"bridge29",true}});pass(!bridge29&&!shadow29&&areas29=="","legacy segmentation mode");
   try{valid29(new D{{"shadow29","on"}});pass(false,"invalid type");}catch(InvalidDataException){pass(true,"reject invalid mode");}
   try{valid29(new D{{"areas29",new string('a',700)}});pass(false,"oversize");}catch(InvalidDataException){pass(true,"reject oversized metadata");}
   pass(propBounds29("{\"prop\":[3730,5770,6430,9170]}").SequenceEqual(new[]{373,577,643,917}),"recover foreground on reopen");
   var src=Path.Combine(dir,"s29.png");var overlay=Path.Combine(dir,"p29.png");
   using(var img=new Bitmap(240,180))using(var a=new Bitmap(240,180)){
    using(var g=Graphics.FromImage(img))g.Clear(Color.White);
    using(var g=Graphics.FromImage(a))g.FillRectangle(Brushes.Black,30,40,60,70);
    img.Save(src,System.Drawing.Imaging.ImageFormat.Png);a.Save(overlay,System.Drawing.Imaging.ImageFormat.Png);
    using(var x=new Surface84()){
     x.init(src,"");x.useProp29(overlay,true);x.set(img,true);
     pass(x.mask.GetPixel(46,67).R==0&&x.mask.GetPixel(131,61).R==255,"prop survives brush fill");
     x.useProp29("",false);x.set(img,true);pass(x.mask.GetPixel(46,67).R==255,"import can override prop");
    }
   }
  }catch(Exception e){lines.Add("FAIL "+e);}
  File.WriteAllLines("testRC29.log",lines);Environment.ExitCode=lines.Any(t=>t.StartsWith("FAIL"))?1:0;
 }
}

using System;
using System.IO;
using System.Drawing;
using System.Linq;
using System.Collections.Generic;
using D=System.Collections.Generic.Dictionary<string,object>;

partial class Studio {
 void testRC28(){
  var lines=new List<string>();
  Action<bool,string> ok=(v,s)=>lines.Add((v?"PASS ":"FAIL ")+s);
  try{
   previewing=true;Directory.CreateDirectory(dir);
   var freq=new D{{"3_hero",new D{{"hero",100},{"circlet",98},{"blue strap",95}}},
                  {"5_other",new D{{"other",80},{"single horn",80}}}};
   var v=detect28(freq,"hero","hero, single horn, earrings","");
   ok(v.add.Contains("circlet")&&v.add.Contains("blue strap"),"matching subset attributes");
   ok(v.exclude.SequenceEqual(new[]{"single horn"}),"exclude only a supported variant mismatch");
   ok(detect28(freq,"hero","hero, single horn","single horn").exclude.Length==0,"preserve locked attributes");
   ok(detect28(freq,"hero, other","hero, single horn","").trigger=="","ambiguous subset ignored");
   ok(detect28(freq,"missing","missing, single horn","").exclude.Length==0,"no guessing a missing subset");
   var path=Path.Combine(dir,"scene28.png");var guard=Path.Combine(dir,"guard28.png");
   using(var scene=new Bitmap(320,192))using(var overlay=new Bitmap(320,192)){
    using(var g=Graphics.FromImage(scene))g.Clear(Color.White);
    using(var g=Graphics.FromImage(overlay))g.FillRectangle(Brushes.Black,34,27,64,56);
    scene.Save(path,System.Drawing.Imaging.ImageFormat.Png);overlay.Save(guard,System.Drawing.Imaging.ImageFormat.Png);
    using(var x=new Surface84()){
     x.init(path,"");x.useHands28(guard,true);x.set(scene,true);
     ok(x.mask.GetPixel(50,50).R==0&&x.mask.GetPixel(150,50).R==255,"preserve hand on selection expansion");
     x.useHands28("",false);x.set(scene,true);
     ok(x.mask.GetPixel(50,50).R==255,"import mask can override hand protection");
    }
   }
   sourceImage=source84=ref84=path;mask84="a";lock26=smart=identity28=true;
   role=protectedWords="hero";hair28=1;hairOwner28=modelFile;redraw26=82;
   refEn[3]="white lily on the left, purplish-pink tone";
   string inp="hero, white lily on the left, purplish-pink tone, head tilt, open eyes";
   var terms=revise26(inp,false);
   ok(!terms.Contains("lily")&&!terms.Contains("purplish")&&terms.Contains("head tilt"),"filter source decorations without losing pose");
   ok(terms.Contains("(pale blonde hair:1.2)")&&revise26(inp,true).Contains("pale blonde hair"),"same chosen hair in main and detail prompts");
   ok(negative().Contains("pink hair")&&negative().Contains("hair flower"),"suppress source identity traits");
   custom.Text="hair flower, pink hair";
   ok(revise26(inp+", hair flower, pink hair",false).Contains("hair flower")&&!revise26(inp,false).Contains("blonde"),"preserve manual target words");
   ok(!negative().Contains("pink hair")&&!negative().Contains("hair flower"),"manual character has priority");
   custom.Text="";smart=false;ok(revise26(inp,false)==inp,"raw mode unchanged");smart=true;
   var saved=new D();save26(saved);read26(null);ok(!identity28&&hair28==0,"legacy plan opts out");
   read26(saved);ok(identity28&&hair28==1&&redraw26==82,"restore a saved selection");
   hairOwner28="different";var job=new D();stamp26(job);ok((int)job["hair28"]==0,"hair override does not follow a different LoRA");
   saved["hair28"]=99;
   try{valid28(saved);ok(false,"invalid hair index");}catch(InvalidDataException){ok(true,"invalid hair index rejected");}
  }catch(Exception e){lines.Add("FAIL "+e);}
  File.WriteAllLines("testRC28.log",lines);Environment.ExitCode=lines.Any(t=>t.StartsWith("FAIL"))?1:0;
 }
}
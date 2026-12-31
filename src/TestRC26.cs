using System;
using System.IO;
using System.Drawing;
using System.Linq;
using System.Collections.Generic;
using D=System.Collections.Generic.Dictionary<string,object>;

partial class Studio{
 void testRC26(){
  var lines=new List<string>();
  Action<bool,string> ok=(v,s)=>lines.Add((v?"PASS ":"FAIL ")+s);
  Action<Action,string> reject=(f,s)=>{try{f();ok(false,s);}catch(InvalidDataException){ok(true,s);}};
  try{
   previewing=true;Directory.CreateDirectory(dir);
   var path=Path.Combine(dir,"scene.png");
   using(var bm=new Bitmap(320,192)){
    using(var g=Graphics.FromImage(bm)){g.Clear(Color.Black);g.FillRectangle(Brushes.White,40,12,100,140);}
    bm.Save(path,System.Drawing.Imaging.ImageFormat.Png);
   }
   sourceImage=source84=ref84=path;appliedKey11=maskKey19=sourceKey9(path);
   mask84=Convert.ToBase64String(File.ReadAllBytes(path));smart=true;
   using(var surface=new Surface84()){
    surface.init(path,"");loadSelection26(surface,path);ok(surface.valid(),"import mask");
    var bad=Path.Combine(dir,"wrong.png");
    using(var im=new Bitmap(64,64))im.Save(bad,System.Drawing.Imaging.ImageFormat.Png);
    reject(()=>loadSelection26(surface,bad),"mask aspect check");
    ok(surface.valid(),"invalid selection keeps old mask");
   }
   edit84(this,true,true);ok(fixed26()&&eyes26==1&&light26==1&&redraw26==76,"editor applies verified selection and settings");
   refEn[2]="closed eyes, slight smile";refEn[4]="backlight from right, soft shadows";
   var p=positive();
   ok(p.Contains("open eyes")&&!p.Contains("closed eyes")&&p.Contains("slight smile"),"eye override removes opposing reading");
   ok(p.Contains("candlelight from below")&&!p.Contains("backlight"),"lighting override");
   ok(negative().Contains("closed eyes")&&!negative().Contains("open eyes"),"compatible negatives");
   ok(krea().Contains("eyes open")&&!krea().Contains("closed eyes"),"KREA detail mirrors the correction");
   var j=new D();stamp26(j);
   ok((bool)j["lock26"]&&(decimal)j["redraw26"]==.76m,"submission carries draft denoise");
   var saved=exportRC();read26(null);ok(!fixed26(),"defaults reset");
   importRC(J().Deserialize<string[]>(saved));ok(fixed26()&&eyes26==1&&light26==1&&redraw26==76,"preset round trip");
   custom.Text="closed eyes";ok(!positive().Contains("open eyes"),"manual preference wins");custom.Clear();
   locked19["positive"]="exact one";ok(positive()=="exact one","raw positive lock");locked19.Clear();
   reject(()=>guard26(true,true,2),"KREA draft rejected in anchored mode");
   reject(()=>guard26(true,false,0),"no silent unconstrained draft");
   reject(()=>guard26(true,false,10),"face split is independent");
   reject(()=>validate26(new D{{"redraw26",120},{"eyes26",0},{"light26",0}}),"invalid saved noise level");
   const string raw="review11|visual|1\npeople23|1|ok\nanchors26|1|{\"eyes\":\"open\",\"candle\":true,\"foreground\":[370,575,645,915]}\ngaze|闭眼|closed eyes\ncheck8|gaze|Y|closed eyes";
   var list=match7(raw);
   ok(list.Any(t=>t.pick&&t.en=="open eyes")&&!list.Any(t=>t.pick&&t.en=="closed eyes"),"iris confirmation outranks mistaken closed eyes");
   ok(item26(extract26(raw)).Length==4,"normalized prop box");
   ok(item26(new D{{"foreground",new[]{1,2,3,4}}})==null,"tiny foreground ignored");
   ok(extract26("partial18|yes\n"+raw)==null&&extract26(raw.Replace("people23|1","people23|2"))==null,"no group or incomplete hints");
   ref84="other";ok(!fixed26(),"new reference does not inherit previous lock");
  }catch(Exception e){lines.Add("FAIL "+e);}
  File.WriteAllLines("testRC26.log",lines);Environment.ExitCode=lines.Any(t=>t.StartsWith("FAIL"))?1:0;
 }
}

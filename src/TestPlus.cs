using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using D=System.Collections.Generic.Dictionary<string,object>;
partial class Studio{
 void testPlus(){
 try{
 Directory.CreateDirectory(dir);previewing=true;
 Action<bool,string> ok=(pass,key)=>{if(!pass)throw new Exception(key);};
 ok(typeof(Studio).Assembly.GetManifestResourceStream("plus")!=null,"resource");
 var tags=clean39(new List<string>{"pink hair","hair flower","smile","blue eyes"},"silver hair","hair flower, blue eyes",new[]{"blue eyes"});
 ok(tags.SequenceEqual(new[]{"silver hair","smile","blue eyes"}),"identity");
 ok(profile39("Plus.cs")!=profile39("TestPlus.cs"),"profile");
shape40=4;var stamp=new D();save34(stamp,false);read34(stamp);ok(shape40==4,"shape saved");read34(null);ok(shape40==0,"shape cleared");
 var samples42=new[]{new Tag7{i=2,pick=true,en="open eyes"},new Tag7{i=2,pick=true,en="closed eyes"},new Tag7{i=3,pick=true,en="hair flower"},new Tag7{i=6,pick=true,en="pink hair"}};
 ok(warning42(samples42).Contains("睁眼")&&!drop42(samples42[2])&&drop42(samples42[3]),"prompt");
ok((int)recipe43(true,true)["noise3"]<(int)recipe43(false,false)["noise3"],"pass profile");
var local44=tune44(plan35(7,looks44[0],true,true,true,false,new List<int[]>{new[]{3,20,40,270,720}},false),50);
 ok((int)((D)((D)local44["layers"])["3"])["noise"]==13,"local strength");
 foreach(var txt in looks44)ok(text35(7,txt,true,true,true).StartsWith(txt),"looks");
 try{validate44(new[]{"-1"});ok(false,"preset invalid");}catch(InvalidDataException){}
var model46=new Model{path="test/qi.safetensors",tags=new List<string>{"green hair","smile"},info="SDXL"};
 ok(find46(model46,"qi green -Krea")&&!find46(model46,"-green")&&rank46(model46,new[]{"green hair","smile"})==1,"search");
 string d46=Path.Combine(dir,"t1"),e46=Path.Combine(dir,"t2"),f46=Path.Combine(dir,"t3");
 File.WriteAllText(d46,"abc");File.WriteAllText(e46,"abc");File.WriteAllText(f46,"abd");
 ok(duplicates46(new[]{d46,e46,f46}.Select(x=>new Model{path=x})).SetEquals(new[]{d46,e46}),"duplicates");
var undo47=backup47();string prev47=modelFile;
 setRole47(Path.GetFullPath("Plus.cs"),new[]{"hero","blue hair","coat"});ok(role.Contains("blue hair"),"bulk role");
 undo47();ok(modelFile==prev47,"role restore");
var hist=Directory.CreateDirectory(Path.Combine(dir,"20261230_010203_Test"));
 File.WriteAllText(Path.Combine(hist.FullName,"final.png"),"");File.WriteAllText(Path.Combine(hist.FullName,"delta.png"),"");
 ok(files48(dir,"20261230").Length==1&&files48(dir,"wai").Length==0,"history");
 using(var bm=new System.Drawing.Bitmap(200,100))using(var sw=new Wipe16{After=bm,Before=bm,Width=100,Height=100}){sw.Pixel48();ok(sw.zoom==2&&sw.native48,"pixel view");sw.Reset16();ok(!sw.native48,"pixel reset");}
ok(!clean39(new List<string>{"green hair"},"pink hair","",new[]{"green hair"}).Contains("pink hair"),"locked color");
 string pair=Path.Combine(dir,"lab.png");using(var bitmap=new System.Drawing.Bitmap(150,120))bitmap.Save(pair,System.Drawing.Imaging.ImageFormat.Png);
 var checkFolder=new7(dir);var check50=new D{{"mode","lab37"},{"source",pair},{"target",pair},{"pose37",false}};
 ok(execute7(checkFolder,check50,x=>{})==0&&File.Exists(Path.Combine(checkFolder,"metrics.json")),"embedded lab");
 var sample47=backup47();
 setRole47(Path.GetFullPath("Plus.cs"),new[]{"hero1","green hair","coat"});
 var first47=role;sample47();
 setRole47(Path.GetFullPath("TestPlus.cs"),new[]{"hero2","blonde hair","dress"});
 ok(role.Contains("blonde hair")&&!role.Contains("green hair")&&!first47.Contains("blonde hair"),"isolate two roles");
 sample47();
 shape40=5;var plan51=new D();save34(plan51,false);read34(plan51);ok(shape40==5,"alignment persisted");
 try{valid34(new D{{"shape40",6}});ok(false,"invalid level");}catch(InvalidDataException){}
 read29(new D{{"shadow29",true},{"side51",true}});ok(shadow29&&side51,"projection preview");
 read29(new D{{"shadow29",true}});ok(shadow29&&!side51,"legacy projection");
 read29(null);ok(!shadow29&&!side51,"strict by default");
 var preset51=validate44(new[]{"7","35","100","paint","1","0","1","0","1","1"});ok(preset51[9]=="1","cake preset");
 var sub51=Directory.CreateDirectory(Path.Combine(hist.FullName,"role01")).FullName;
 File.WriteAllText(Path.Combine(hist.FullName,"series51.json"),"{}");
 File.WriteAllText(Path.Combine(sub51,"draft_01.png"),"");
 ok(files48(dir,"20261230").Length==2&&files48(dir,"role01").Length==1,"quick history");
 using(var surface=new Surface84()){
  surface.init(pair,"");
  using(var g=System.Drawing.Graphics.FromImage(surface.mask))g.Clear(System.Drawing.Color.White);
  surface.radius=3;
  surface.cut51(new[]{new System.Drawing.Point(10,10),new System.Drawing.Point(90,90)},false);
  ok(surface.mask.GetPixel(45,45).R==0&&surface.mask.GetPixel(80,25).R==255,"line protection");
  surface.undo();ok(surface.mask.GetPixel(45,45).R==255,"line undo");
  surface.redo53();ok(surface.mask.GetPixel(45,45).R==0,"redo restores edit");
  surface.undo();
  surface.Width=500;surface.Height=340;
  var full53=surface.fit();
  var at53=new System.Drawing.Point(full53.Left+full53.Width/3,full53.Top+full53.Height/2);
  surface.zoomAt53(at53,4);
  var close53=surface.fit();
  ok(close53.Width>full53.Width&&Math.Abs((at53.X-close53.Left)*1.0/close53.Width-(at53.X-full53.Left)*1.0/full53.Width)<.01,"keep pixel at cursor");
  surface.step53(100);ok(surface.fit().Width<=12*full53.Width+12,"zoom limit");
  surface.resetView53();ok(surface.fit()==full53,"reset zoom");
  surface.cut51(new[]{new System.Drawing.Point(10,10),new System.Drawing.Point(90,10),new System.Drawing.Point(50,90)},true);
  ok(surface.mask.GetPixel(45,45).R==0&&surface.mask.GetPixel(99,25).R==255,"polygon");
  surface.undo();ok(surface.mask.GetPixel(45,45).R==255,"polygon undo");
  surface.redo53();surface.redo53();ok(surface.mask.GetPixel(45,45).R==0&&surface.mask.GetPixel(99,25).R==255,"clear stale redo");
 }
 using(var canvas52=new Surface84()){
  canvas52.init(pair,"");
  using(var g=System.Drawing.Graphics.FromImage(canvas52.scene)){g.Clear(System.Drawing.Color.Pink);g.FillRectangle(System.Drawing.Brushes.SaddleBrown,10,30,100,7);}
  using(var g=System.Drawing.Graphics.FromImage(canvas52.mask))g.Clear(System.Drawing.Color.White);
  var pts52=new[]{new System.Drawing.Point(15,32),new System.Drawing.Point(100,32)};
  canvas52.radius=15;
  int n52=canvas52.trace52(pts52);
  ok(n52>500&&n52<1300&&canvas52.mask.GetPixel(50,33).R==0&&canvas52.mask.GetPixel(50,23).R==255,"colour trace");
  canvas52.undo();ok(canvas52.mask.GetPixel(50,33).R==255,"trace undo");
  canvas52.trace52(pts52);canvas52.tool51=6;
  ok(canvas52.trace52(pts52)==n52&&canvas52.mask.GetPixel(50,33).R==255,"strand repair");
  canvas52.undo();ok(canvas52.mask.GetPixel(50,33).R==0,"strand repair undo");
  ok(canvas52.trace52(new System.Drawing.Point[0])==0,"skip empty trace");
 }
 var tags53=new Dictionary<string,int>{{"role",107},{"green_hair",100},{"multicolored hair",28},{"black hair",21},{"blue eyes",88}};
 ok(colors28[infer53(tags53)]=="green"&&hue53("(green hair:1.15)")=="green","dominant hair");
 tags53["multicolored hair"]=40;ok(infer53(tags53)==0,"multicolor");
 tags53["multicolored hair"]=0;tags53["black hair"]=50;ok(infer53(tags53)==0,"ambiguous hair");
 ok(infer53(new Dictionary<string,int>{{"black hair",17}})==0&&hue53("green hair ribbon")==""&&hue53("green eyes")=="","low evidence");
 ok(extraSource53("lilies in her hair")&& !extraSource53("flower in a vase"),"protect scene tags");
 read29(new D());ok(!pose53,"legacy plan");
 read29(new D{{"pose53",true}});ok(pose53,"new option");
 try{valid29(new D{{"pose53",1}});ok(false,"reject invalid option");}catch(InvalidDataException){}

 var sets54=new D{{"A",new D{{"hero_x",100},{"horns",99},{"dragon horns",77},{"eastern dragon horns",50},{"blue eyes",98},{"pointy ears",93},{"long hair",91}}},{"B",new D{{"hero_y",72},{"hat",72},{"white headwear",68}}}};
 var a54=profile54(sets54,"hero_x");var b54=profile54(sets54,"hero_y");
 ok(a54.ContainsKey("horns")&&!a54.ContainsKey("hat")&&b54.ContainsKey("hat")&&!b54.ContainsKey("horns"),"costume isolation");
 ok(profile54(sets54,"hero_x, hero_y").Count==0&&profile54(sets54,"nobody").Count==0,"no arbitrary group");
 var strong54=propose54(a54,"hero_x, pink eyes, short brown hair","",true);
 ok(strong54.crest=="horns"&&strong54.add.Contains("eastern dragon horns")&&!strong54.add.Contains("blue eyes")&&!strong54.add.Contains("long hair"),"explicit identity");
 ok(propose54(a54,"single horn","",true).crest==""&&propose54(a54,"no horns","",true).crest==""&&propose54(a54,"","horns",true).crest=="","single or banned");
 ok(propose54(a54,"silver horns","",true).crest==""&&propose54(b54,"red hat","",true).crest=="","colour veto");
 ok(propose54(b54,"hero_y","",true).crest=="hat"&&!propose54(b54,"hero_y","",false).add.Any(k=>k.Contains("wide brim")),"wide brim opt-in");
 ok(!propose54(a54,"closed eyes","pointy ears",false).add.Any(k=>k=="blue eyes"||k=="pointy ears"),"closed eyes and banned");
 ok(!inherited54("holding hat on table")&&inherited54("red eyes")&&!inherited54("looking at viewer"),"strip source identity only");
 try{read29(new D{{"feature54",2}});ok(false,"missing pose");}catch(InvalidDataException){}
 try{read29(new D{{"feature54",4},{"pose53",true}});ok(false,"invalid mode");}catch(InvalidDataException){}
 read29(new D{{"pose53",true}});ok(feature54==0,"legacy options");
 var state53=backup47();
 try{
  ref84=sourceImage=mask84=source84=pair;identity28=lock26=smart=pose53=true;adult24=false;
  var saved53=new D();save29(saved53);read29(null);read29(saved53);ok(pose53,"pose saved");
  feature54=2;saved53.Clear();save29(saved53);read29(null);read29(saved53);ok(feature54==2,"save head guide");
  feature54=3;clear55="abc";saved53.Clear();save29(saved53);read29(null);read29(saved53);
  ok(feature54==3&&clear55=="abc","reference and local clearing round trip");
  ok(typeof(Studio).Assembly.GetManifestResourceStream("si55")!=null&&typeof(Studio).Assembly.GetManifestResourceStream("phoebe55")!=null,"matte examples");
  ok(!focus56&&!accent56,"legacy portrait mode unchanged");
  focus56=accent56=true;saved53.Clear();save29(saved53);read29(null);read29(saved53);
  ok(focus56&&accent56&&feature54==3&&clear55=="abc","per-job detail settings");
  ok(typeof(Studio).Assembly.GetManifestResourceStream("accent56")!=null,"separate local accessory markers");
  try{read29(new D{{"focus56",true},{"feature54",2},{"pose53",true}});ok(false,"shape without portrait");}catch(InvalidDataException){}
  feature54=3;pose53=true;focus56=accent56=true;
  identity28=false;saved53.Clear();save29(saved53);ok(!saved53.ContainsKey("pose53"),"no stale priority");
 }finally{state53();read29(null);}
 var oldRole53=modelFile;var oldWords53=manual6();
 refEn[3]="cake on a table";refZh[3]="蛋糕";palette="old";useColors=true;
 newSource53(pair,sourceKey9(pair));
 ok(sourceImage==pair&&appliedKey11==sourceKey9(pair)&&refs==""&&refZh[3]==null&&!useColors&&palette==""&&marks14==null&&anchors26==null,"separate new reference");
 ok(modelFile==oldRole53&&manual6()==oldWords53,"preserve role and manual");
 var empty51=new7(dir);var task51=new D{{"mode","series51"},{"tasks51",new D[0]},{"direct18",true}};
 var err51=new List<string>();ok(execute7(empty51,task51,err51.Add)!=0&&err51.Any(x=>x.Contains("1 至 16")),"embedded series preflight");
 }catch(Exception ex){File.WriteAllText("plus-fail.log",ex.ToString());Environment.Exit(1);}
 }
}

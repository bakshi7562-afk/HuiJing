using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Drawing;
using System.Collections.Generic;
using D=System.Collections.Generic.Dictionary<string,object>;

partial class Studio {
 void testRC18(){
  var checks=new List<string>();Action<bool,string> ok=(v,m)=>checks.Add((v?"PASS ":"FAIL ")+m);
  Action<Action,string> reject=(f,m)=>{try{f();ok(false,m);}catch(InvalidDataException){ok(true,m);}};
  try{
   Directory.CreateDirectory(dir);
   D sample=J().Deserialize<D>(@"{""shot"":""extreme"",""eyes"":""open"",""gaze"":""viewer"",""mouth"":""smile"",""contact"":""touch"",""hands"":1,""side"":""left"",""scene"":[""night sky"",""stars"",""green hair"",""blue eyes"",""white dress""],""marks"":{""x"":507,""y"":476,""span"":197,""chin"":878,""aspect"":1778,""dy16"":-85,""hand15"":[330,720,510,999]}}");
   var words=decode18(sample);
   ok(words[8][1]=="extreme close-up","shot");
   ok(words[2][1].Contains("open eyes")&&words[2][1].Contains("slight smile")&&words[2][1].Contains("looking at viewer"),"eyes and mouth");
   ok(words[1][1].Contains("only one hand visible")&&words[1][1].Contains("hand lightly touching cheek")&&words[1][1].Contains("image left"),"single touch on image left");
   ok(words[0][1].Contains("stars")&&!words[0][1].Contains("hair")&&!words[0][1].Contains("dress")&&!words[0][1].Contains("eyes"),"identity filter");
   marks14=measurement14(sample);
   ok(box15(marks14)!=null&&get(marks14,"dy16")=="-85","hand rectangle and eye angle");
   ok(decode18(new D{{"shot","wide"},{"contact","<tag>"}}).Count==1,"ignore unknown categories");
   foreach(var w in words){refZh[w.Key]=w.Value[0];refEn[w.Key]=w.Value[1];}
   sourceImage=Path.Combine(dir,"mark.png");using(var bmp=new Bitmap(32,18)){bmp.Save(sourceImage,System.Drawing.Imaging.ImageFormat.Png);}
   appliedKey11=sourceKey9(sourceImage);render();
   up17=upModels17[1];regions18=new D{{"face","open eyes"},{"hand","relaxed fingers"},{"background","stars"}};
   marks14["redraw18"]=new[]{new[]{20,210,155,210,155,815,20,815}};
   marks14["keep16"]=new[]{new[]{811,1,992,1,992,310,811,310}};
   string saved=snapshot10();
   var plan=J().Deserialize<string[]>(saved);
   regions18.Clear();up17=upModels17[0];load6(plan);
   ok(get(regions18,"hand")=="relaxed fingers"&&regions18.Count==3,"region terms round trip");
   ok(up17==upModels17[1]&&box15(marks14)!=null,"upscaler and marks round trip");
   ok(ready15(),"single-hand zone ready after reload");
   ok(redraw18(marks14).Length==1&&regions16(marks14).Length==1,"keep and repaint round trip");
   reject(()=>redraw18(new D{{"redraw18",new[]{new[]{-1,0,0,20,10,35}}}}),"reject invalid redraw");
   var draft=new D{{"reference",sourceImage},{"width",1536},{"height",864},{"canny",true}};
   attach14(draft,false);enable15(draft);
   ok(draft.ContainsKey("redraw18")&&draft.ContainsKey("keep16")&&!((D)draft["sourceMarks15"]).ContainsKey("redraw18"),"polygons isolated from face review");
   ref84=source84=sourceImage;
   mask84=Convert.ToBase64String(File.ReadAllBytes(sourceImage));
   var masked=exportRC();mask84="";
   importRC(J().Deserialize<string[]>(masked));
   ok(mask84!=""&&regions18.Count==3&&redraw18(marks14).Length==1,"maskRC2 with extensions");
   mask84=source84=ref84="";
   string tmp=Path.Combine(dir,"copy.png");File.Copy(sourceImage,tmp);
   var report=new D{{"draft",imageHash18(tmp)},{"source",imageHash18(sourceImage)},{"status","measured"},{"expected",marks14},{"observed",new D{{"x",500},{"y",500},{"span",200},{"dy16",-85}}},{"note","sample"}};
   File.WriteAllText(Path.Combine(dir,"copy_alignment.json"),J().Serialize(report));
   ok(inspectAlignment18(sourceImage,tmp)!=null,"review report matches files");
   File.AppendAllText(tmp,"modified");
   ok(inspectAlignment18(sourceImage,tmp)==null,"no stale eye report after change");
   preferDirect18=true;
   string portable=Path.Combine(dir,"含图方案.hjref"),original=sourceImage;
   saveReference18(portable);saveReference18(portable);preferDirect18=false;openReference18(portable);
   ok(preferDirect18,"preserve direct preference only when explicitly chosen");
   ok(sourceImage!=original&&imageHash18(sourceImage)==imageHash18(original)&&ready15(),"open package with embedded reference");
   ok(regions18.Count==3&&redraw18(marks14).Length==1&&regions16(marks14).Length==1,"recover regions and marks from embedded photo");
   openReference18(portable);ok(Directory.GetFiles(Path.GetDirectoryName(sourceImage)).Length==1,"reuse identical image once");
   reject(()=>checkHeader18(".jpg",File.ReadAllBytes(original)),"image extension mismatch");
   File.AppendAllText(sourceImage,"changed");
   bool conflict=false;try{openReference18(portable);}catch(IOException){conflict=true;}
   ok(conflict&&imageHash18(sourceImage)!=imageHash18(original),"preserve altered cached image");
   importRC(J().Deserialize<string[]>(saved));
   var at=J().Deserialize<string[]>(plan[4]);
   plan[4]=J().Serialize(at.Concat(new[]{at.Last()}).ToArray());
   reject(()=>load6(plan),"reject duplicate block");
   ok(regions18.Count==3,"keep old selection after invalid load");
   plan[4]=J().Serialize(at.Take(at.Length-1).ToArray());load6(plan);
   ok(regions18.Count==0&&marks14!=null&&!preferDirect18,"legacy plans clear prior regions");
   reject(()=>validatedRegions18(new D{{"hand",new string('x',601)}}),"reject oversized field");
   reject(()=>validatedRegions18(new D{{"other","word"}}),"reject unknown region");
   reject(()=>validatedRegions18(new D{{"face",42}}),"reject malformed term");
   var path=Path.Combine(dir,"partial18.txt");
   File.WriteAllText(path,"untrusted");ok(partial18(dir)=="","ignore corrupt partial");
   File.WriteAllText(path,"partial18|1|1\nreview11|visual|1\ngaze|双眼睁开|open eyes\nscene|星空|starry sky");
   var candidates=match7(partial18(dir));ok(candidates.Any(t=>t!=null),"partial candidates can be reviewed");
   foreach(var n in new[]{0,1,2,3,10}){directGuard18("check",n,false,false);directGuard18("draft",n,false,false);}
   ok(true,"direct draft + check accepted");
   foreach(var n in new[]{4,5,6,7,8,9})reject(()=>directGuard18("draft",n,false,false),"reject incompatible control "+n);
   reject(()=>directGuard18("auto",0,false,false),"direct cannot enqueue silently");
   reject(()=>directGuard18("draft",0,true,false),"reject direct KREA");
   reject(()=>directGuard18("draft",1,false,true),"reject direct local repaint");
   foreach(var key in new[]{"quick18","engine18"}){resource18(dir,key);ok(new FileInfo(Path.Combine(dir,key+".py")).Length>500,"embedded "+key);}
  }catch(Exception e){checks.Add("FAIL "+e);}
  File.WriteAllLines("testRC18.log",checks);
  Environment.ExitCode=checks.Any(x=>x.StartsWith("FAIL"))?1:0;
 }
}

partial class Studio{
 static IEnumerable<Control> walk18(Control c){
  foreach(Control child in c.Controls){
   yield return child;
   foreach(var x in walk18(child))yield return x;
  }
 }
 static void capture18(Form w,string file){
  var page=w.Controls[0];
  using(var bmp=new Bitmap(page.Width,page.Height)){
   page.DrawToBitmap(bmp,page.ClientRectangle);bmp.Save(file,System.Drawing.Imaging.ImageFormat.Png);
  }
 }
 void testLive18(){
  string log="testLive18.log";var notes=new List<string>();
  Action<bool,string> ok=(v,s)=>notes.Add((v?"PASS ":"FAIL ")+s);
  int state=0;
  try{
   previewing=true;ShowInTaskbar=false;Opacity=0;
   Directory.CreateDirectory(dir);
   File.Copy("extensions17.json",preferences17);
   init17();
   string input=Path.GetFullPath("reference.png");
   if(!File.Exists(input)||!dual17||!File.Exists(find17()))throw new Exception("缺少本地实测文件或 WD 配置");
   ok(true,"WD enabled in private copy");
   var started=System.Diagnostics.Stopwatch.StartNew();
   using(var timer=new Timer{Interval=140}){
    timer.Tick+=(o,e)=>{
     var forms=Application.OpenForms.Cast<Form>().ToArray();
     var w=forms.FirstOrDefault(x=>x.Text.Contains("参考图创作"));
     var modal=forms.FirstOrDefault(x=>x.Text.Contains("标签复核"));
     if(w==null)return;
     w.Opacity=0;w.ShowInTaskbar=false;
     if(modal!=null){modal.Opacity=0;modal.ShowInTaskbar=false;}
     try{
      if(started.Elapsed.TotalSeconds>45)throw new TimeoutException("live check "+state);
      if(state==0){
       var options=walk18(w).OfType<CheckBox>();
       ok(options.Any(x=>x.Checked&&x.Text=="自动复核 WD"),"visible toggle follows preferences");
       state=1;
       walk18(w).OfType<Button>().First(x=>x.Text=="快速识图").PerformClick();return;
      }
      if(state==1&&modal!=null){
       var text=walk18(modal).OfType<TextBox>().Select(x=>x.Text).FirstOrDefault(t=>t.StartsWith("WD 通过门槛")||t.StartsWith("WD 未完成"));
       if(text==null)return;
       var ls=walk18(modal).OfType<ListView>().First();
       ok(text.StartsWith("WD 通过门槛")&&ls.Items.Count>0&&ls.CheckedItems.Count==0,"automatic WD results "+ls.Items.Count+" checked "+ls.CheckedItems.Count+" "+text.Split('\n')[0]);
       capture18(modal,"wd18.png");state=2;modal.Close();return;
      }
      if(state==1&&walk18(w).Any(x=>x.Text.Trim()=="未能完成解析"))throw new Exception(walk18(w).OfType<TextBox>().First(x=>x.ReadOnly).Text);
      if(state==2&&modal==null){
       timer.Stop();capture18(w,"qwen18.png");state=3;
       walk18(w).OfType<Button>().First(x=>x.Text=="应用参考").PerformClick();
      }
     }catch(Exception ex){timer.Stop();notes.Add("FAIL "+ex.Message);if(modal!=null)modal.Close();w.Close();}
    };
    timer.Start();reference(input);
   }
   ok(state==3&&refEn[2].Contains("open eyes")&&refEn[2].Contains("slight smile"),refEn[2]??"no expression");
   ok(refEn[1]!=null&&refEn[1].Contains("image left")&&refEn[1].Contains("lightly touching"),refEn[1]??"no gesture");
   ok(ready15(),"zones ready "+J().Serialize(marks14));
   ok(guard14&&!negative().Contains("open eyes"),"no negative open eyes");
   File.WriteAllText("observed18.json",J().Serialize(new D{{"words",refEn},{"marks",marks14},{"targets",targets14()},{"positive",positive()},{"negative",negative()}}));
  }catch(Exception ex){notes.Add("FAIL "+ex);}
  File.WriteAllLines(log,notes);Environment.ExitCode=notes.Any(x=>x.StartsWith("FAIL"))?1:0;
 }
}

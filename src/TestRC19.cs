using System;
using System.IO;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using System.Collections.Generic;
using D=System.Collections.Generic.Dictionary<string,object>;
partial class Studio {
 // Only enqueue. Never run a real drawing from this test.
 void queueClick19(){
  using(var timer=new Timer{Interval=140}){
   int step=0;
   timer.Tick+=(s,e)=>{
    var forms=Application.OpenForms.Cast<Form>().ToList();
    var draw=forms.FirstOrDefault(x=>x.Text.Contains("本地绘图"));
    var queue=forms.FirstOrDefault(x=>x.Text.Contains("本地队列"));
    var style=forms.FirstOrDefault(x=>x.Text.Contains("细化方向与区域保护"));
    if(style!=null){walk18(style).OfType<Button>().Single(x=>x.Text=="确认并加入队列").PerformClick();return;}
    if(draw==null)return;
    if(step==0){step++;walk18(draw).OfType<Button>().Single(x=>x.Text=="自动队列").PerformClick();return;}
    if(step==1&&queue!=null){step++;walk18(queue).OfType<Button>().Single(x=>x.Text=="加入当前设置").PerformClick();return;}
    if(step==2&&queue==null){timer.Stop();draw.Close();}
   };timer.Start();drawing7(false);
  }
 }
 void testRC19(){
  var log=new List<string>();
  Action<bool,string> ok=(b,t)=>log.Add((b?"PASS ":"FAIL ")+t);
  try{
   previewing=true;Directory.CreateDirectory(dir);root7=dir;
   string a=Path.Combine(dir,"a.png"),b=Path.Combine(dir,"b.png");
   using(var im=new Bitmap(768,432)){
    using(var g=Graphics.FromImage(im)){g.Clear(Color.Black);g.FillRectangle(Brushes.White,205,17,260,390);}
    im.Save(a,System.Drawing.Imaging.ImageFormat.Png);File.Copy(a,b);
   }
   modelFile=home+@"\models\loras\wuwa_jinhsi.safetensors";name="wuwa_jinhsi";
   role=@"jinhsi\(wuthering waves\), white hair";protectedWords=@"jinhsi\(wuthering waves\)";
   sourceImage=ref84=source84=a;appliedKey11=sourceKey9(a);
   string original=mask84=Convert.ToBase64String(File.ReadAllBytes(a));
   custom.Text="cafe, day";render();
   if(File.Exists(modelFile)){
    queueClick19();ok(jobs10.Count==1,"masked task via actual queue buttons");
    if(jobs10.Count>0){
     string f=Path.Combine(dir,"queue.hjqueue");saveQueue16(f,jobs10);
     var job=readJobs16(File.ReadAllBytes(f)).Single();
     ok(!finish10||(job.ContainsKey("style35")&&get((D)job["style35"],"style")=="3"&&!job.ContainsKey("source35")),"preserve automatic final style on queue restore");
     ok(get(job,"mask84")==original&&get(job,"source")==a,"restore original mask and source");
     ok(((Dictionary<string,string>)job["filesRC10"]).ContainsKey(a),"watch original file");
    }
   }else log.Add("SKIP local Jinhsi model");
   var saved=J().Deserialize<string[]>(exportRC());
   var old=J().Deserialize<string[]>(saved[4]).Skip(42).SkipWhile(x=>x==turbo4||x=="SDXL"||x.StartsWith(mark14)).ToArray();
   ok(old.Length==4&&old[0]=="maskRC2"&&old[1]==original,"legacy reader sees mask first");
   importRC(saved);ok(mask84==original&&source84==a,"restore masked plan");
   string raw="scene|商业街|shopping street\nshot|中景|medium shot\npose|跑|running\nframe|平视|eye level\nstyle|动画|anime style\nlight|柔光|soft lighting\nclothes|黑衣|black dress";
   regions18["face"]="closed eyes";parse10(b,raw);
   ok(sourceImage==b&&regions18.Count==0&&mask84=="","quick creation switches images");
   regions18["background"]="sunset";File.SetLastWriteTimeUtc(b,DateTime.UtcNow.AddMinutes(-3));parse10(b,raw);
   ok(regions18.Count==0,"same path new content clears regions");
   var unmarked=J().Deserialize<string[]>(exportRC());File.SetLastWriteTimeUtc(b,DateTime.UtcNow.AddHours(-1));importRC(unmarked);
   ok(stale11(),"ordinary JSON remembers source without marks");
   var sample=new Model{path="wuwa_chisa.safetensors",tags=new List<string>{"chisawuwa","chisa (wuthering waves) (cosplay)"},freq=new Dictionary<string,int>{{"chisawuwa",252},{"chisa (wuthering waves) (cosplay)",1}}};
   ok(draft81(sample,"")=="chisawuwa","prefer frequent identity to rare cosplay");
   ok(draft81(sample,"user")=="user","respect saved identity");
   var set=scan(root);
   foreach(var pair in new[]{"wuwa_phoebe|phoebe","wuwa_chisa|chisawuwa","wuwa_hsin|hsinwuwa","wuwa_lynae|lynaev4","wuwa_qingxiao|qingxiaowuwa"}){
    var p=pair.Split('|');var m=set.FirstOrDefault(x=>x.ToString()==p[0]);
    if(m==null)continue;
    ok(draft81(m,"")==p[1],"identity "+p[0]+" "+m.basis19);
   }
   var customModel=new Model{path="wuwa_phoebe.safetensors",trigger="author"};
   ok(draft81(customModel,"")=="author","author takes priority");
   load6(new[]{"","","",""});smart=false;custom.Text="red flower,  red flower, (soft light:1.2)";
   ok(positive()==custom.Text,"raw custom preserves duplicates and spaces");
   smart=true;refEn[0]="night sky, crescent moon";refEn[3]="two cups, three books";sourceImage=a;appliedKey11=sourceKey9(a);
   var target=new D{{"reference",a}};attach14(target,false);
   var countData=(D)target["counts19"];
   ok(get(countData,"moon")=="1"&&get(countData,"cup")=="2"&&get(countData,"book")=="3"&&negative().Contains("multiple moons"),"counts and single moon guard");
   ok(parseCounts19("moonlight, two cups, one cup, bookshelf, moon necklace").Count==0,"conflicting or unrelated counts ignored");
   custom.Text="four cups";ok(get(countTargets19(),"cup")=="4"&&positive().Contains("four cups")&&!positive().Contains("two cups"),"manual quantity priority");
   var originalText=new D{{"positive","  space,  space, (sky:1.4)\r\nwater  "},{"negative","blur, blur "},{"detail","a\r\n   b"},{"neg"," "},{"postSeed","18446744073709551615"}};
   lock19(originalText);render();
   var workflow=J().Deserialize<D>(graph("ref.png",0,1536,864,77));
   ok(get((D)((D)workflow["3"])["inputs"],"text")==get(originalText,"positive")&&get((D)((D)workflow["4"])["inputs"],"text")==get(originalText,"negative"),"literal texts reach SDXL graph");
   var ordinary=J().Deserialize<string[]>(exportRC());lock19(new D());importRC(ordinary);
   ok(positive()==get(originalText,"positive")&&negative()==get(originalText,"negative")&&krea()==get(originalText,"detail")&&refineNeg61()==" "&&postSeed19()==get(originalText,"postSeed"),"all four texts and seed in JSON");
   source84=ref84=a;mask84=original;
   var combined=J().Deserialize<string[]>(exportRC());lock19(new D());importRC(combined);
   ok(mask84==original&&positive()==get(originalText,"positive")&&postSeed19()==get(originalText,"postSeed"),"masked plan with verbatim fields");
   custom.Text="new scene";ok(locked19.Count==0&&postSeed19()=="","changing draft releases locks");
   var row=new D{{"positive","red, red"},{"negative","noise, noise"},{"seed","6457"},{"steps","24"},{"cfg","4.8"},{"resolution19","1024 × 1024"},{"post19_seed","88"},{"post19_denoise","0.32"},{"post19_from","final.json"},{"post19_ckpt_name",unet4},{"post19_steps","10"},{"post19_cfg","1.0"},{"post19_sampler_name","euler"},{"post19_scheduler","simple"},{"post19_positive","detail words"},{"post19_negative","detail no"}};
   replay10(row);var parameters=parametersRC10();
   ok(parameters[7]=="6457"&&parameters[4]=="24"&&parameters[5]=="4.8"&&parameters[6]=="32"&&parameters[1]=="1024 × 1024"&&postSeed19()=="88"&&krea()=="detail words","separate base and refinement replay");
   ok(negative()=="noise, noise"&&positive()=="red, red","external words preserved");
   ok(installed19("loras",@"..\sample.safetensors")==""&&installed19("loras",a)=="","unavailable model stays unselected");
   external19(row,new[]{"steps","positive"});
   ok(seed=="随机"&&postSeed19()==""&&parametersRC10()[4]=="24"&&parametersRC10()[5]=="4","reuse only enabled fields");
   using(var editorTimer=new Timer{Interval=165}){
    bool edited=false;
    editorTimer.Tick+=(sender,e)=>{
     var w=Application.OpenForms.Cast<Form>().FirstOrDefault(x=>x.Text.StartsWith("原文直通"));
     if(w==null)return;editorTimer.Stop();
     var fields=walk18(w).OfType<TextBox>().Where(x=>!x.ReadOnly&&x.Multiline).ToArray();
     if(fields.Length!=4){w.Close();return;}
     for(int j=0;j<4;j++)fields[j].Text="term "+j+",  term "+j;
     var apply=walk18(w).OfType<Button>().FirstOrDefault(x=>x.Text=="应用右侧原文");
     if(apply==null){w.Close();return;}edited=true;apply.PerformClick();
    };
    editorTimer.Start();originalEditor19();
    ok(edited&&positive()=="term 0,  term 0"&&negative()=="term 1,  term 1"&&krea()=="term 2,  term 2"&&refineNeg61()=="term 3,  term 3","actual verbatim editor");
   }
   using(var timer=new Timer{Interval=165})using(var z=new TextBox())using(var words19=new TextBox())using(var tick19=new CheckBox()){
    timer.Tick+=(sender,e)=>{
     var w=Application.OpenForms.Cast<Form>().FirstOrDefault(x=>x.Text.StartsWith("物件数量"));
     if(w==null)return;timer.Stop();var controls=walk18(w).OfType<ComboBox>().ToList();
     if(controls.Count!=7){w.Close();return;}controls[1].SelectedIndex=3;
     walk18(w).OfType<Button>().First(x=>x.Text=="写入物品栏").PerformClick();
    };
    timer.Start();quantities19(this,z,words19,tick19);
    ok(tick19.Checked&&words19.Text=="three cups","actual quantity dialog");
   }
   string pref=Path.Combine(dir,"sample19.json");
   write10(pref,new[]{1});write10(pref,new[]{2});ok(File.ReadAllText(pref+".bak")=="[1]","keep previous settings");
   File.WriteAllText(pref,"{");bool caught=false;try{write10(pref,new[]{3});}catch(InvalidDataException){caught=true;}
   ok(caught&&File.ReadAllText(pref)=="{"&&File.ReadAllText(pref+".bak")=="[1]","invalid config and backup left intact");
  }catch(Exception ex){log.Add("FAIL "+ex);}
  File.WriteAllLines("testRC19.log",log);
  Environment.ExitCode=log.Any(s=>s.StartsWith("FAIL"))?1:0;
 }
}

using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using System.Collections.Generic;
using D=System.Collections.Generic.Dictionary<string,object>;

partial class Studio {
 void capture17(Form w,Control page,string name17){
  w.Opacity=0;w.ShowInTaskbar=false;
  w.Shown+=(o,e)=>w.BeginInvoke(new Action(()=>{
   try{using(var bm=new Bitmap(page.Width,page.Height)){page.DrawToBitmap(bm,page.ClientRectangle);bm.Save(name17);}}
   finally{w.Close();}
  }));
 }
 void testRC17(){
  var log=new List<string>();Action<bool,string> ok=(v,s)=>log.Add((v?"PASS ":"FAIL ")+s);
  Action<Action,string> reject=(call,s)=>{try{call();ok(false,s);}catch(IOException){ok(true,s);}catch(InvalidDataException){ok(true,s);}};
  try{
   Directory.CreateDirectory(dir);
   string f=Path.Combine(dir,"tag.csv"),tr=Path.Combine(dir,"zh.csv"),note=Path.Combine(dir,"tags.txt");
   File.WriteAllText(f,"name,category,post_count,aliases\nclose-up,0,991,\"face_focus,zoomed_face\"\nrole,4,231,x\n<lora:test>,0,3,\n");
   File.WriteAllText(tr,"close-up,大特写\nsky,天空");
   var b=bank17(new Dictionary<string,string>(),external17(f+"|"+tr));
   ok(b.Count==2&&b["close-up"].heat==991,"general categories, unsafe tag excluded");
   ok(b["close-up"].matches("zoomed face")&&b["close-up"].matches("特写"),"translation + quoted aliases");
   ok(append17("Open eyes, blue sky","open_eyes, tree")=="Open eyes, blue sky, tree","normalized append keeps original");
   ok(identity17("blue eyes")&&!identity17("open eyes")&&identity17("long hair"),"identity screening");
   ok(conflict17("open eyes","closed eyes")!=""&&conflict17("one hand","both hands")!="","eye and hand conflicts");
   ok(conflict17("close-up","upper body")!=""&&conflict17("slight smile","puffy cheeks")!="","framing and smile conflicts");
   ok(conflict17("one hand touching cheek","chin rest")!="","touch vs chin rest");
   add17(b,"sky","WD",.91);add17(b,"sky","TXT",-1);ok(b["sky"].source=="WD + TXT"&&b["sky"].score==.91,"union without invented confidence");
   export17(note,new[]{"open eyes","close-up"});reject(()=>export17(note,new[]{"other"}),"never overwrite");
   ok(captions17(note).SequenceEqual(new[]{"open eyes","close-up"}),"txt round-trip");
   var m=new Model{path=Path.Combine(dir,"lora.safetensors")};
   var meta=Path.ChangeExtension(m.path,"metadata.json");
   File.WriteAllText(meta,J().Serialize(new{file_name="lora",model_name="Role",base_model="Illustrious",civitai=new{trainedWords=new[]{"a_test","x2"}}}));
   metadata17(m);ok(m.trigger=="a_test, x2"&&m.title=="Role"&&family4(m.info)=="SDXL","Manager nested sidecar");
   m.trigger="custom";metadata17(m);ok(m.trigger=="custom","existing triggers preserved");
   m.info="KREA2";m.trigger="";metadata17(m);ok(m.trigger==""&&m.note.Contains("冲突"),"different family blocked");
   File.WriteAllText(meta,"{}invalid");metadata17(m);ok(m.note.Contains("无效"),"bad sidecar contained");
   var model=Path.Combine(dir,"tag.onnx");File.WriteAllText(model,"fixture");
   ok(paired17(model)==f&&paired17(note)=="","WD matched model table");
   dual17=true;save17(upModels17[1],model,f,46);dual17=false;up17=upModels17[0];threshold17=35;init17();
   ok(dual17&&up17==upModels17[1]&&threshold17==46&&find17()==model,"save + restore settings");
   var job=new D{{"zones15",true}};var terms=new D{{"hand","one hand"}};reject(()=>bind17(job,terms),"no phantom hand mask");
   job["hand15"]=new[]{12,34,500,900};bind17(job,terms);terms.Clear();
   ok(get((D)job["regions17"],"hand")=="one hand","queue snapshots region words");
   ok(typeof(Studio).Assembly.GetManifestResourceNames().Contains("wd17"),"embedded WD worker");
   ok(suggest17(new D{{"eyes","open"},{"mouth","smile"}},"eyes","gaze","mouth")=="open eyes, slight smile","reference prefill omits unknown fields");
   File.WriteAllText(Path.Combine(dir,"repair_02.json"),J().Serialize(new D{{"11",new{class_type="FaceDetailer",inputs=new{seed=252}}}}));
   ok(savedSeed16(Path.Combine(dir,"repair_02.png"))=="252","seed from actual Impact graph");
   dual17=false;save17(upModels17[0],"","",35);
   string pair=Path.Combine(dir,"fixture.onnx"),photo17=Path.Combine(dir,"sample17.png");
   File.WriteAllBytes(pair,Convert.FromBase64String("CAg6ahIHZml4dHVyZSokCAEIBRABQgZvdXRwdXRKFKRwfT/D9Wg/4XpUP+58fz/NzEw+Wh8KBWltYWdlEhYKFAgBEhAKAggBCgIIIAoCCCAKAggDYhgKBm91dHB1dBIOCgwIARIICgIIAQoCCAVCAhAN"));
   File.WriteAllText(Path.ChangeExtension(pair,"csv"),"tag_id,name,category\n0,safe,9\n1,sky,0\n2,open_eyes,0\n3,character,4\n4,outdoors,0\n");
   using(var pic=new Bitmap(64,32))pic.Save(photo17,System.Drawing.Imaging.ImageFormat.Png);
   var reply=bridge17(new D{{"image",photo17},{"model",pair},{"csv",paired17(pair)},{"percent",35}},false);
   var tags=J().ConvertToType<D[]>(reply["tags"]);
   ok(tags.Length==2&&get(tags[0],"tag")=="sky"&&get(tags[1],"tag")=="open_eyes","C# to embedded WD worker, real runtime on constant fixture");
   extensions17(this,true);tagsDialog17(this,null,"open eyes, close-up",(i,v)=>{},true);
   Opacity=0;ShowInTaskbar=false;
   Show();PerformLayout();using(var screen17=new Bitmap(Width,Height)){DrawToBitmap(screen17,ClientRectangle);screen17.Save("main17.png",System.Drawing.Imaging.ImageFormat.Png);}Hide();
   ok(File.Exists("extensions17.png")&&File.Exists("tags17.png"),"render dialogs");
  }catch(Exception ex){log.Add("FAIL "+ex);}
  File.WriteAllLines("testRC17.log",log);
 }
}


using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using System.Drawing;
using D=System.Collections.Generic.Dictionary<string,object>;
partial class Studio{
 void panels10(){
  previewing=true;
  Shown+=(o,e)=>BeginInvoke(new Action(()=>{
   try{
    var log=new List<string>();
    foreach(var key in new[]{"home","quick","settings","queue","gallery"}){
     int ticks=0;
     using(var timer=new Timer{Interval=400}){
      timer.Tick+=(a,b)=>{
       var dialog=Application.OpenForms.Cast<Form>().FirstOrDefault(d=>d!=this);if(dialog==null)return;
       ticks++;
       if(key=="gallery"&&ticks<90&&dialog.Controls[0].Controls[1].Text.Contains("正在读取"))return;
       timer.Stop();
       if(key=="gallery")log.Add(dialog.Controls[0].Controls[1].Text);
       using(var bm=new Bitmap(dialog.ClientSize.Width,dialog.ClientSize.Height)){
        dialog.Controls[0].DrawToBitmap(bm,new Rectangle(Point.Empty,dialog.ClientSize));bm.Save("probe-"+key+".png",System.Drawing.Imaging.ImageFormat.Png);}
       log.Add("PASS "+key);dialog.Close();
      };timer.Start();
      if(key=="home")home10();else if(key=="quick")quick10();else if(key=="queue")queue10(this);else if(key=="settings")settings10();else gallery10();
     }
    }
    File.WriteAllLines("panels10.log",log);
   }catch(Exception err){File.WriteAllText("panels10.log","FAIL "+err);}
   finally{Close();}
  }));
 }
 void test10(){
  var checks=new List<string>();Action<bool,string> check=(ok,s)=>checks.Add((ok?"PASS ":"FAIL ")+s);
  string old=dir;dir=Path.Combine(Path.GetTempPath(),"HJ"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(dir);
  try{
   role="abc, white hair";name="sample";protectedWords="abc";custom.Text="coffee";modelFile="fake";
   store83(modelFile,new[]{"alias","0.8","0.7","white hair","first.png","second.png"});
   check(standards10(modelFile).Length==2,"multiple refs");
   check(J().Deserialize<Dictionary<string,string[]>>(File.ReadAllText(Path.Combine(dir,"profiles83.json")))["fake"].Length==4,"legacy compatibility");
   var data=new D{{"name10",name},{"count",4},{"seed",987}};
   enrich10(data,J().Serialize(new[]{"waiIllustriousSDXL_v170.safetensors","1536 × 864","0","4","30","4","23","随机"}));
   check(get(data,"role")=="white hair","features");
   var file=Path.Combine(dir,"job.json");write10(file,data);
   role="";name="";custom.Clear();replay10(new D{{"job",file},{"seed","987"}});
   check(role.Contains("white hair")&&custom.Text=="coffee"&&seed=="987","replay");
   check(J().Deserialize<string[]>(restore10)[3]=="1","single replay");
   check(describe10(data).Contains("sample"),"queue");
   write10(prefs10,new{threshold=80,retry=2,learn=false,finish=true});init10();
   check(!learn10&&threshold10==80&&retry10==2,"preferences");
   stars10.Clear();stars10.Add("x");learnFrom10(new List<D>{new D{{"file","x"},{"positive","cafe, cafe"}},new D{{"file","y"},{"positive","moon"}}});
   check(terms10.Count==1&&terms10.Values.First()==1,"favorites only");
   check(inventory10().Contains("controlnet"),"inventory");
   try{parse10("bad","scene|白天|day");check(false,"reject partial");}catch{check(true,"reject partial");}
   parse10("ok","scene|商业街|shopping street, green hair\nshot|中景|medium shot\npose|跑|running\nframe|平视|eye level\nstyle|动画|anime style\nlight|柔光|soft lighting\nclothes|黑衣|black dress");
   check(refs.Contains("street")&&!refs.Contains("green hair")&&!refs.Contains("dress"),"exclude original identity");
   check(modelFile=="fake"&&name=="sample","retain target role");
  }catch(Exception ex){checks.Add("FAIL "+ex);}
  finally{dir=old;File.WriteAllLines("test10.log",checks);}
 }
}


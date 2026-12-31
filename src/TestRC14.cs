using System;
using System.IO;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using System.Collections.Generic;
using D=System.Collections.Generic.Dictionary<string,object>;
partial class Studio {
 // Bridge for a disposable directory with a local analysis and prior role snapshot.
 // It writes only a test graph and never submits to ComfyUI.
 void testLive14(){
  var job=J().Deserialize<D>(File.ReadAllText("prior.json"));
  load6(J().Deserialize<string[]>(get(job,"plan10")));
  string text=File.Exists("out.txt")?File.ReadAllText("out.txt"):analyze(sourceImage,false,false,snapshot12());
  File.WriteAllText("review-input14.txt",text);
  var items=match7(text);collect12(items,false);compose7(items,refZh,refEn);
  marks14=measurement14(read14(text));appliedKey11=sourceKey9(sourceImage);
  restore10="";
  var p=parametersRC10();p[7]=get(job,"seed");p[3]="1";
  double strength14=p[2]=="10"?.48:new[]{0,.25,.45,.65}[int.Parse(p[2])];
  var wh=p[1].Split('×').Select(int.Parse).ToArray();
  job["width"]=wh[0];job["height"]=wh[1];
  job["graph"]=J().Deserialize<D>(graph("ref.png",strength14,wh[0],wh[1],ulong.Parse(p[7])));
  job["mode"]="draft";job["count"]=1;job["canny"]=strength14>0;job["detail"]=krea();job["neg"]=refineNeg61();
  enrich10(job,J().Serialize(p));attach14(job,true);if(p[2]=="10")enable15(job);
  File.WriteAllText("preview14.json",J().Serialize(job));
  File.WriteAllLines("review14.txt",items.Select(a=>(a.pick?"+ ":"- ")+a.en+"  "+a.why).Concat(new[]{positive(),negative()}));
 }
 void testRC14(){
  var log=new List<string>();Action<bool,string> ok=(v,s)=>log.Add((v?"PASS ":"FAIL ")+s);
  try{
   const string s="review11|visual|1\nshot|胸部以上|chest-up\ncheck8|shot|Y|chest-up\npose|手掌托脸|cheek resting on palm\ncheck8|pose|Y|cheek resting on palm\npose|手掌朝外|palm facing viewer\ncheck8|pose|Y|palm facing viewer\n";
   string m="portrait14|1|{\"marks\":{\"x\":505,\"y\":490,\"span\":210,\"chin\":886},\"shot\":\"extreme\",\"eyes\":\"open\",\"mouth\":\"smile\",\"gaze\":\"viewer\",\"hands\":1,\"side\":\"left\",\"contact\":\"touch\"}";
   ok(read14(m)==null&&read14(s+m+"\n"+m)==null&&read14(s+m.Replace("886","365"))==null,"invalid measurement");
   ok(match7("pose|手靠脸颊|cheek resting on palm").All(a=>!a.pick),"contact mismatch not accepted");
   ok(match7("pose|手掌托脸|hand on cheek").All(a=>!a.pick),"support mismatch not accepted");
   ok(match7("gaze|双眼睁开|closed eyes").All(a=>!a.pick),"lid mismatch");
   var items=match7(s+m);
   ok(items.Where(a=>a.pick).All(a=>a.verdict=="Y")&&items.Count(a=>a.pick)==7,"independent checks override coarse tags");
   compose7(items,refZh,refEn);marks14=measurement14(read14(s+m));
   modelFile="";name="";role="lily, hair flower, black veil, chest bow, black dress, detached sleeves, white bow, choker, hair bow";protectedWords="lily";
   sourceImage=Application.ExecutablePath;appliedKey11=sourceKey9(sourceImage);
   var positive14=positive();
   ok(positive14.Contains("extreme close-up")&&!positive14.Contains("chest-up")&&positive14.Contains("face filling"),"extreme crop");
   ok(positive14.Contains("open eyes")&&positive14.Contains("looking at viewer")&&positive14.Contains("slight smile"),"expression");
   ok(positive14.Contains("only one hand")&&positive14.Contains("lightly touching")&&positive14.Contains("image left")&&!positive14.Contains("resting")&&!positive14.Contains("palm"),"contact and side");
   ok(positive14.Contains("hair bow")&&positive14.Contains("lily")&&positive14.Contains("black veil")&&!positive14.Contains("chest bow")&&!positive14.Contains("dress")&&!positive14.Contains("sleeves"),"costume crop");
   ok(negative().Contains("closed eyes")&&negative().Contains("both hands")&&negative().Contains("pouting")&&refineNeg61().Contains("squinting"),"negative protection");
   ok(parametersRC10()[2]=="2"&&autoFace14(),"SDXL default");
   var d=new D{{"reference",sourceImage}};attach14(d,true);
   ok(d.ContainsKey("portrait14")&&((D)d["portrait14"]).Count==7&&(bool)d["adjust14"],"job snapshot");
   var other=new D{{"reference","other.png"}};attach14(other,true);ok(!other.ContainsKey("portrait14"),"no carryover");
   marks14["aspect"]=1778;
   ok(bestSize14()==0&&get(map14(marks14,1536,864),"y")=="490","match original ratio");
   ok(get(map14(marks14,1024,1024),"span")=="373","square central crop");
   marks14["aspect"]=563;
   ok(bestSize14()==4&&map14(marks14,1536,864)==null,"portrait to wide crop would cut face");
   marks14.Remove("aspect");
   var saved=snapshot10();guard14=false;
   ok(negative()==""&&!autoFace14(),"opt out");
   importRC(J().Deserialize<string[]>(saved));
   ok(guard14&&marks14!=null&&get(marks14,"y")=="490"&&!stale11()&&positive()==positive14,"plan round trip");
   custom.Text="full body, closed eyes";
   ok(!face14()&&!positive().Contains("open eyes")&&positive().Contains("black dress")&&!negative().Contains("closed eyes"),"manual shot and eyes");
   custom.Text="closed eyes";
   ok(!positive().Contains("open eyes")&&!positive().Contains("looking at viewer")&&!negative().Contains("closed eyes"),"manual closed eyes");
   custom.Text="both hands squeezing cheeks";
   ok(!positive().Contains("only one hand")&&!negative().Contains("both hands")&&!negative().Contains("head resting")&&!targets14().ContainsKey("side"),"manual both hands");
   custom.Text="";protectedWords="lily, chest bow";ok(positive().Contains("chest bow"),"preserve pins");
   syncRC10(J().Serialize(new[]{waiRC10,sizesRC10[0],"0","4","30","4","23","随机"}));
   ok(parametersRC10()[2]=="0","explicit off preserved");
   load6(new[]{"","","",""});ok(marks14==null&&guard14&&negative()=="","old plan clears portrait");
   var zh=Enumerable.Range(0,15).Select(i=>new TextBox()).ToArray();
   var eng=Enumerable.Range(0,15).Select(i=>new TextBox()).ToArray();
   var checks=Enumerable.Range(0,15).Select(i=>new CheckBox()).ToArray();
   eng[1].Text="cheek resting on palm, palm facing viewer, sitting";
   using(var pic=new Bitmap(240,130))portraitEditor14(this,pic,zh,eng,checks,measurement14(read14(s+m)),true);
   ok(eng[1].Text.Contains("sitting")&&!eng[1].Text.Contains("palm")&&eng[8].Text=="extreme close-up"&&eng[2].Text.Contains("open eyes")&&checks[1].Checked,"portrait form");
   foreach(Control ctrl in zh.Cast<Control>().Concat(eng).Concat(checks))ctrl.Dispose();
  }catch(Exception ex){log.Add("FAIL "+ex);}
  File.WriteAllLines("testRC14.log",log);
 }
}

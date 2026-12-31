using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
partial class Studio{
 void test9(){
  var log=new List<string>();
  Action<bool,string> ok=(v,k)=>log.Add((v?"PASS ":"FAIL ")+k);
  Func<string,string[]> auto=s=>match7(s).Where(a=>a.pick).Select(a=>a.en).ToArray();
  try{
   var c=match7("props|一杯咖啡|one coffee cup\nevidence|props|两杯咖啡|two coffee cups");
   ok(c.All(a=>!a.pick)&&c.Any(a=>a.why.Contains("冲突")),"different counts require review");
   ok(auto("props|一杯咖啡、两杯咖啡|one coffee cup, two coffee cups\ncheck8|props|N|two coffee cups").SequenceEqual(new[]{"one coffee cup"}),"negative review resolves count");
   ok(auto("pose|双手画外、拿书|hands out of frame, holding a book").Length==0,"incompatible hand actions");
   ok(auto("gaze|直视|looking at viewer\ndetail|gaze|闭眼|closed eyes").Length==0,"closed eyes vs gaze");
   ok(auto("gaze|直视|looking at viewer\ndirection|向左|facing left").Length==2,"independent gaze vs facing");
   ok(auto("frame|正面构图|frontal view\ndirection|正面朝向|facing camera").Length==1,"synonymous view dedup");
   ok(auto("pose|坐着|sitting\nevidence|pose|坐姿|seated").Length==1,"sitting and seated agree");
   ok(auto("pose|朝向|facing left\ndirection|朝向|facing right").Length==0,"cross-field left right");
   ok(auto("pose|动作|pointing left, pointing right").Length==0,"opposite reach");
   ok(auto("gaze|并非直视|looking at camera").Length==0,"Chinese negation");
   ok(auto("pose|动作|armored rider pointing left").Length==0,"unmatched modifier");
   ok(auto("props|道具|tray, croissant\ncheck8|props|U|tray").SequenceEqual(new[]{"croissant"}),"uncertain single item");
   ok(auto("gaze|直视|looking at viewer\ncheck8|gaze|N|looking at viewer").Length==0,"rejected gaze");
   ok(auto("pose|动作|left hand holding a coffee cup\nprops|物品|right hand holding a coffee cup").Length==0,"ambiguous holder");
   ok(auto("pose|动作|holding a tray\nlayers|物品|foreground hand holding a tray").All(t=>t!="holding a tray"),"separate viewer hand");
   ok(auto("pose|衣服和动作|white dress, pointing left").SequenceEqual(new[]{"pointing left"}),"clothes separated");
   ok(auto("gaze|注视|looking at the camera").SequenceEqual(new[]{"looking at viewer"}),"no camera");
   ok(auto("pose|动作|green hair and leaning forward").Contains("leaning forward"),"recover action from mixed identity");
   ok(auto("pose|动作|wearing a white dress and reading a book").Contains("reading a book"),"recover action from outfit");
   ok(auto("props|物品|croissants and egg tarts").Any(x=>x.Contains("croissants")&&x.Contains("egg tarts")),"keep assortments");
   ok(auto("pose|动作|not smiling and looking at viewer").Length==0,"no partial extraction after negation");
   ok(auto("visible|旧角色|red hair, dragon horns, green eyes").Length==0,"no identity leak");
   smart=true;refEn=new string[15];refEn[8]="head and shoulders close-up";refEn[1]="hand on cheek";refEn[2]="looking at viewer, slight smile";refEn[10]="facing right, head tilted left";refEn[9]="subject centered";refEn[0]="bakery";role="new_token, silver hair, tail, white shoes";protectedWords="new_token";custom.Clear();
   ok(positive().Contains("head and shoulders close-up")&&krea().Contains("head and shoulders close-up"),"preserve matched crop");
   refEn[8]="medium close-up";
   ok(!positive().Contains("(close-up:")&&positive().Contains("medium close-up"),"no doubled close-up");
   custom.Text="waist-up, looking left, subject on the right, facing left";
   string p=positive();log.Add(p);
   ok(p.Contains("waist-up")&&!p.Contains("close-up")&&p.Contains("tail"),"waist-up overrides reference crop");
   ok(!p.Contains("looking at viewer")&&p.Contains("looking left")&&p.Contains("slight smile")&&!krea().Contains("looking at viewer"),"manual gaze keeps expression");
   ok(!p.Contains("subject centered")&&p.Contains("subject on the right"),"placement override");
   ok(p.Contains("head tilted left")&&!p.Contains("facing right"),"manual facing keeps tilt");
   ok(p.StartsWith("new_token")&&!krea().Contains("new_token"),"trigger kept only in main stage");
   custom.Text="medium shot";ok(!tight&&!positive().Contains("close-up"),"medium shot overrides reference");
   custom.Text="";refEn[8]="full body";refEn[3]="close-up of the tray";ok(!tight,"prop close-up should not crop body");
   refEn[8]="medium shot";refEn[3]="";refEn[2]="looking right";refEn[10]="facing left";ok(!conflicts6(refs).Any(s=>s.Contains("looking right")),"eye direction independent from head");
   var snap=snapshot10();try{load6(new[]{"bad","role","","@05","[]"});}catch{}
   ok(snap==snapshot10(),"invalid plan does not reset session");
      refEn=new string[15];refEn[0]="bakery";refEn[8]="waist-up";role="test_person, black shoes, tail";protectedWords="test_person";
   ok(!positive().Contains("shoes")&&positive().Contains("tail"),"waist crop filters footwear");
   protectedWords="test_person, black shoes";ok(positive().Contains("black shoes"),"protected terms win");
   var rows=match7("scene|庭院|courtyard\npose|动作|pointing left\nstyle|画风|anime style\nprops|托盘|tray\nlight|月光|moonlight\nshot|半身|upper body");
   var f=typeof(Studio).Assembly.Location;
   remember9(f,sky8);List<Tag7> recovered;
   ok(recall9(f,new string[15],out recovered)&&recovered.All(a=>!a.pick),"cache does not restore unchecked terms");
   var edits=new string[15];edits[2]="looking at viewer";
   ok(recall9(f,edits,out recovered)&&recovered.Count(a=>a.pick)==1,"cache remembers selected terms");
   ok(!recall9(Path.Combine(Directory.GetCurrentDirectory(),"links6.txt"),edits,out recovered),"different reference invalidates reuse");
   ok(sampleFrom9("palette|主色|#ABCDEF\nscene|庭院|courtyard")=="取样主色   #ABCDEF","palette independent of PNG metadata");
   ok(rows.Count(a=>a.pick)==6,"minimum viable quick selection");
   var isolated=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N")+".webp");
   try{
    File.WriteAllBytes(isolated,Convert.FromBase64String("UklGRiIAAABXRUJQVlA4TBUAAAAvd8AQAAcQUcD+B4CE8P++EtH/VB8A"));
    remember9(isolated,sky8);
    if(File.Exists(home+@"\venv\Scripts\python.exe")){
     using(var ms=new MemoryStream(Convert.FromBase64String(analyze(isolated,false,true))))
     using(var pic=System.Drawing.Image.FromStream(ms))ok(pic.Width==120&&pic.Height==68,"embedded WebP preview via local PIL");
    }
    File.AppendAllText(isolated,"changed");ok(!recall9(isolated,edits,out recovered),"changed file invalidates cache");
   }finally{if(File.Exists(isolated))File.Delete(isolated);}
   var hand9=match7("pose|托盘|holding a tray\nprops|前景手端着托盘|foreground hand holding a tray\ncheck8|props|Y|foreground hand holding a tray");
   ok(hand9.Any(a=>a.pick&&a.en.Contains("foreground hand"))&&!hand9.Any(a=>a.pick&&a.en=="holding a tray"),"positive foreground ownership");
   ok(!auto("pose|动作|green hair and leaning forward\ncheck8|pose|N|green hair and leaning forward").Any(),"no recovery of rejected actions");
   ok(auto("props|数量|two cups on the left, three cups on the right\ncheck8|props|Y|two cups on the left\ncheck8|props|Y|three cups on the right").Length==2,"keep separate zones");
   ok(auto("frame|位置|face centered\nposition|位置|subject centered").Length==2,"compatible centered references");
   ok(auto("pose|动作|hand on cheek\nlayers|前景|foreground: face and hand").Contains("hand on cheek"),"layer does not suppress pose");

  }catch(Exception ex){log.Add("FAIL "+ex);}
  File.WriteAllLines("test9.log",log);
 }
}

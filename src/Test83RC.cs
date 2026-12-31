using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
partial class Studio {
 void test83(){
  string old=dir;dir=Path.Combine(Path.GetTempPath(),"HuijingTests"+Guid.NewGuid().ToString("N"));
  var log=new List<string>();Action<bool,string> check=(ok,t)=>log.Add((ok?"PASS ":"FAIL ")+t);
  try{
   var m=new Model{path="a.safetensors"};string[] fields={"artist_token","blue hair, long hair","green dress"};
   store83(m.path,new[]{"My role","0.8","0.7","white hair, hair ornament"});
   load83(m,fields,1);
   check(name=="My role"&&strength=="0.8"&&clipWeight=="0.7","profile");
   check(positive().StartsWith("artist_token, white hair")&&!positive().Contains("blue hair")&&!positive().Contains("green dress"),"locked");
   refEn[8]="medium shot";refEn[9]="centered, cropped above chest";refEn[11]="partial skirt";refEn[10]="from side, facing right foreground";
   refEn[1]="right index finger pointing at pastry, left hand holding tray, tray supported by right hand from side";
   refEn[4]="front lighting, strong backlighting, glass reflections";
   string p=positive();
   check(!p.Contains("cropped above")&&!p.Contains("facing right foreground")&&p.Contains("from side"),"camera");
   check(p.Contains("left hand holding tray")&&!p.Contains("tray supported")&&report6().Contains("托盘"),"ambiguous hands");
   check(!p.Contains("front lighting")&&p.Contains("strong backlighting"),"backlight");
   check(krea().Contains("white hair")&&!krea().Contains("artist_token"),"refinement");
   refEn[13]="foreground hand holding tray";check(!positive().Contains("left hand holding tray")&&positive().Contains("foreground hand holding tray"),"owner");
   custom.Text="front lighting";check(positive().Contains("front lighting"),"manual override");
   load83(m,fields,2);check(role=="artist_token","trigger only");
   load83(new Model{path="b.safetensors"},fields,0);check(strength=="0.9"&&!role.Contains("white hair"),"profile isolation");
   check(warnings83("hands hidden, pointing left").Length>0,"hand warning");
   check(positive().Contains("glass reflections")&&positive().Contains("pointing at pastry"),"keep actions");
  }catch(Exception e){log.Add("FAIL "+e);}
  finally{File.Delete(Path.Combine(dir,"standards10.json"));File.Delete(Path.Combine(dir,"profiles83.json"));if(Directory.Exists(dir))Directory.Delete(dir);dir=old;}
  File.WriteAllLines("test83.log",log);
 }
}


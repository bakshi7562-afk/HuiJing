using System;
using System.IO;
using System.Drawing;
using System.Collections.Generic;
using System.Windows.Forms;
partial class Studio{
 void test84(){
  var tests=new List<string>();Action<bool,string> check=(ok,t)=>tests.Add((ok?"PASS ":"FAIL ")+t);
  try{
   using(var s=new Surface84{Size=new Size(400,400)}){
    s.init("demo7.png","");
    check(!s.valid(),"blank");
    check(s.fit().Top>0&&s.fit().Width==400,"letterbox");
    s.remember();s.stroke(new Point(128,72));
    check(s.valid(),"paint");
    var data=Convert.ToBase64String(s.bytes());
    s.undo();check(!s.valid(),"undo");
    s.reset84();s.init("demo7.png",data);check(s.valid(),"reload");
    using(var bmp=new Bitmap(400,400)){
     s.DrawToBitmap(bmp,new Rectangle(0,0,400,400));
     var p=bmp.GetPixel(195,195);check(p.R>p.G,"overlay");
     check(bmp.GetPixel(380,290).R<25,"untouched");
    }
    s.set(null,true);check(!s.valid(),"clear");
    s.undo();check(s.valid(),"restore");
   }
  }catch(Exception ex){tests.Add("FAIL "+ex);}
  File.WriteAllLines("test84.log",tests);
 }
}

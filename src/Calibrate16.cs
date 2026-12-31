using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Collections;
using System.Collections.Generic;
using D=System.Collections.Generic.Dictionary<string,object>;

partial class Studio {
 // Coordinates always refer to the displayed, EXIF-oriented source, never the letterbox.
 static int[][] regions16(D data){
  if(data==null||!data.ContainsKey("keep16"))return new int[0][];
  var set=data["keep16"] as IList;
  if(set==null||set.Count<1||set.Count>6)throw new InvalidDataException("保留区数量应为 1 至 6");
  var result=new List<int[]>();
  foreach(var obj in set){
   var row=obj as IList;
   if(row==null||row.Count<6||row.Count>128||row.Count%2!=0||row.Cast<object>().Any(v=>!(v is int)||(int)v<0||(int)v>1000))
    throw new InvalidDataException("保留区坐标无效");
   int[] p=row.Cast<int>().ToArray();
   long area=0;
   for(int i=0;i<p.Length;i+=2)area+=p[i]*p[(i+3)%p.Length]-p[i+1]*p[(i+2)%p.Length];
   if(Math.Abs(area)<320||Math.Abs(area)>720000)throw new InvalidDataException("保留区过小、交叉或超过 36%，请沿边缘依次点选");
   result.Add(p);
  }
  return result.ToArray();
 }
 static int[][] redraw18(D opt){
  if(opt==null||!opt.ContainsKey("redraw18"))return new int[0][];
  try{return regions16(new D{{"keep16",opt["redraw18"]}});}
  catch(InvalidDataException e){throw new InvalidDataException(e.Message.Replace("保留区","重绘区"));}
 }
 static void paintRedraw18(Graphics g,RectangleF v,IEnumerable<int[]> rings){
  if(v.IsEmpty)return;
  using(var outline=new Pen(Color.FromArgb(211,154,255),2))
  using(var fill=new SolidBrush(Color.FromArgb(95,153,77,247))){
   foreach(var ring in rings){
    var pts=Enumerable.Range(0,ring.Length/2).Select(i=>new PointF(v.Left+ring[2*i]*v.Width/1000f,v.Top+ring[2*i+1]*v.Height/1000f)).ToArray();
    g.FillPolygon(fill,pts);g.DrawPolygon(outline,pts);
   }
  }
 }
 static bool markOptions16(D m){
  if(m.ContainsKey("dy16")&&(!(m["dy16"] is int)||Math.Abs((long)(int)m["dy16"])>800))return false;
  if(m.ContainsKey("focus16")&&!(m["focus16"] is bool))return false;
  try{regions16(m);redraw18(m);return true;}catch(InvalidDataException){return false;}
 }
 static D calibrate16(D old,Point[] p,Size sz){
  if(p==null||p.Length!=3||sz.Width<1||sz.Height<1||p.Any(pt=>Math.Min(pt.X,pt.Y)<0||Math.Max(pt.X,pt.Y)>1000))
   throw new InvalidDataException("依次点击画面左眼中心、右眼中心和下巴尖");
  var a=p[0];var b=p[1];var c=p[2];
  if(a.X>b.X){a=p[1];b=p[0];}
  int x=(a.X+b.X)/2,y=(a.Y+b.Y)/2,span=b.X-a.X,gap=c.Y-y;
  double ratio=(double)sz.Width/sz.Height,rel=span*ratio/Math.Max(1,gap);
  if(span<25||c.Y<=Math.Max(a.Y,b.Y)||gap<125||rel<=.35||rel>=2.65||Math.Abs(x-c.X)>span||Math.Abs(b.Y-a.Y)>800)
   throw new InvalidDataException("三点比例不符合面部特写，请重标双眼和下巴");
  var v=old==null?new D():new D(old);
  v["x"]=x;v["y"]=y;v["chin"]=c.Y;v["span"]=span;v["dy16"]=b.Y-a.Y;v["aspect"]=(int)Math.Round(ratio*1000);
  if(measurement14(new D{{"marks",v}})==null)throw new InvalidDataException("面部位置超出图像范围");
  return v;
 }
 static void paint16(Graphics g, RectangleF view,D m,IEnumerable<int[]> zones,Point[] points,bool polygon){
  if(view.IsEmpty)return;
  Func<int,int,PointF> pos=(x,y)=>new PointF(view.Left+x*view.Width/1000f,view.Top+y*view.Height/1000f);
  var state=g.Save();
  g.SmoothingMode=SmoothingMode.AntiAlias;
  using(var line=new Pen(Color.Salmon,2))
  using(var fill=new SolidBrush(Color.FromArgb(82,Color.Tomato)))
  using(var guides=new Pen(Color.FromArgb(94,255,211),2)){
   foreach(var ring in zones){
    var pts=Enumerable.Range(0,ring.Length/2).Select(i=>pos(ring[2*i],ring[2*i+1])).ToArray();
    g.FillPolygon(fill,pts);g.DrawPolygon(line,pts);
   }
   if(m!=null){
    int x=(int)m["x"],y=(int)m["y"],span=(int)m["span"],dy=m.ContainsKey("dy16")?(int)m["dy16"]:0,ch=(int)m["chin"];
    var a=pos(x-span/2,y-dy/2);var b=pos(x+span/2,y+dy/2);
    g.DrawLine(guides,a,b);
    foreach(var c in new[]{a,b})g.DrawEllipse(guides,c.X-6,c.Y-6,12,12);
    guides.DashStyle=DashStyle.Dash;
    g.DrawLine(guides,pos(0,ch),pos(1000,ch));
   }
   var v=points.Select(p=>pos(p.X,p.Y)).ToArray();
   if(polygon&&v.Length>1)g.DrawLines(line,v);
   foreach(var p in v){g.FillEllipse(Brushes.Black,p.X-5,p.Y-5,10,10);g.FillEllipse(Brushes.White,p.X-3,p.Y-3,6,6);}
  }
  g.Restore(state);
 }
 // A nested dialog edits a private copy. Closing either dialog discards its changes.
 D calibrateDialog16(Form owner,Image img,D input,bool test=false){
  D result=input;
  using(var w=new Form{Text="构图校准  ·  红色保留原图，紫色重绘旧发饰",BackColor=bg,Font=Font,StartPosition=FormStartPosition.CenterParent,Size=owner.Size}){
   var layout=grid(w,new float[]{100},new float[]{-48,-43,100,-48,-52});
   var tools=grid(layout,new float[]{17,17,17,15,17,17},new float[]{100});
   var face=btn(tools,"三点定位",()=>{},true);
   var keep=btn(tools,"画保留区",()=>{});
   var repaint=btn(tools,"画重绘区",()=>{});
   var undo=btn(tools,"撤销一步",()=>{});
   var close=btn(tools,"闭合区域",()=>{},true);
   var clear=btn(tools,"清除保留区",()=>{});
   var note=label(layout,"");
   var picture=put(layout,new PictureBox{Image=img,SizeMode=PictureBoxSizeMode.Zoom,Cursor=Cursors.Cross});
   var metric=label(layout,measureLabel14(input));
   var bar=grid(layout,new float[]{48,22,30},new float[]{100});
   var focus=put(bar,new Tick{Text="按掌心色差缩小手部保护范围（试用）",Checked=get(input??new D(),"focus16")=="True"});
   btn(bar,"取消",()=>w.Close());
   D work=input==null?null:new D(input);
   var zones=regions16(input).ToList();var erase=redraw18(input).ToList();bool redrawing=false;
   Func<List<int[]>> current=()=>redrawing?erase:zones;
   var points=new List<Point>();bool drawing=false;
   Action refresh=()=>{
    clear.Text=redrawing?"清除重绘区":"清除保留区";
    note.Text=drawing&&redrawing?"沿旧发饰或原角色轮廓点选，闭合后紫区优先重绘。保留区、单手和眼部优先保护。":drawing?"沿手部或背景边缘依次点选，再点「闭合区域」。红区会保留原图内容，内侧边缘渐变。":
     new[]{"请点画面左眼的瞳孔中心，再点右眼和下巴。已有标记会在第三点后更新。","请点画面右眼的瞳孔中心","请点下巴最下缘"}[points.Count];
    metric.Text=measureLabel14(work)+"   ·   保留区 "+zones.Count+" / 6   ·   重绘区 "+erase.Count+" / 6    ·    已点 "+points.Count;
    close.Enabled=drawing&&points.Count>=3;picture.Invalidate();
   };
   face.Click+=(s,e)=>{drawing=false;redrawing=false;points.Clear();refresh();};
   keep.Click+=(s,e)=>{drawing=true;redrawing=false;points.Clear();refresh();};
   repaint.Click+=(s,e)=>{drawing=true;redrawing=true;points.Clear();refresh();};
   undo.Click+=(s,e)=>{
    if(points.Count>0)points.RemoveAt(points.Count-1);
    else if(drawing&&current().Count>0)current().RemoveAt(current().Count-1);
    else if(!drawing)work=input==null?null:new D(input);
    refresh();
   };
   clear.Click+=(s,e)=>{current().Clear();points.Clear();refresh();};
   close.Click+=(s,e)=>{
    try{
     var v=points.SelectMany(p=>new[]{p.X,p.Y}).ToArray();
     var next=current().Concat(new[]{v}).ToArray();
     if(redrawing)redraw18(new D{{"redraw18",next}});else regions16(new D{{"keep16",next}});
     current().Add(v);points.Clear();refresh();
    }catch(Exception ex){note.Text=ex.Message;}
   };
   Action<Point> add=p=>{
    if(drawing&&points.Count>=64){note.Text="一个区域最多 64 点，请闭合或撤销。";return;}
    points.Add(p);
    if(!drawing&&points.Count==3){
     try{work=calibrate16(work,points.ToArray(),img.Size);points.Clear();refresh();note.Text="已标定双眼与下巴。可以继续画保留区，或确认返回。";}
     catch(Exception ex){points.Clear();refresh();note.Text=ex.Message;}
    }else refresh();
   };
   picture.MouseDown+=(s,e)=>{
    if(e.Button==MouseButtons.Right){undo.PerformClick();return;}
    var view=fit15(picture.ClientSize,img.Size);
    if(e.Button==MouseButtons.Left&&view.Contains(e.Location))add(norm15(view,e.Location));
   };
   picture.Paint+=(s,e)=>{
    var rect=fit15(picture.ClientSize,img.Size);
    paintRedraw18(e.Graphics,rect,erase);
    paint16(e.Graphics,rect,work,zones,points.ToArray(),drawing);
   };
   var apply=btn(bar,"确认标注",()=>{
    if(work==null||points.Count>0){note.Text="请完成三点定位、闭合未完成的区域或撤销多余的点。";return;}
    work.Remove("keep16");work.Remove("focus16");work.Remove("redraw18");
    if(erase.Count>0)work["redraw18"]=erase.ToArray();
    if(zones.Count>0)work["keep16"]=zones.ToArray();
    if(focus.Checked)work["focus16"]=true;
    result=work;w.Close();
   },true);
   refresh();
   if(test){w.ShowInTaskbar=false;w.Opacity=0;w.Shown+=(s,e)=>{
    add(new Point(408,536));add(new Point(616,445));add(new Point(549,884));keep.PerformClick();
    int[] palm={329,736,366,726,400,769,454,824,496,898,521,964,522,1000,409,1000,399,912,372,862,345,836,337,779};
    for(int n=0;n<palm.Length;n+=2)add(new Point(palm[n],palm[n+1]));
    close.PerformClick();focus.Checked=true;
    using(var bm=new Bitmap(w.ClientSize.Width,w.ClientSize.Height)){layout.DrawToBitmap(bm,layout.ClientRectangle);bm.Save("preview-calibration16.png");}
    apply.PerformClick();if(!w.IsDisposed)w.Close();
   };}
   w.ShowDialog(owner);picture.Image=null;return result;
  }
 }
}

using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Threading.Tasks;
using D=System.Collections.Generic.Dictionary<string,object>;
partial class Studio {
 class Surface84:Control{
  public Bitmap hands28;
  public bool hold28,holdProp29;
  public Bitmap prop29;
  public void useProp29(string path,bool enable){
   if(prop29!=null)prop29.Dispose();prop29=null;
   if(File.Exists(path))using(var input=new Bitmap(path))prop29=new Bitmap(input);
   holdProp29=enable;guard28();
  }
  public void guard28(){
   if(mask==null||(!(hold28&&hands28!=null)&&!(holdProp29&&prop29!=null)))return;
   using(var g=Graphics.FromImage(mask)){
    g.InterpolationMode=InterpolationMode.NearestNeighbor;g.PixelOffsetMode=PixelOffsetMode.Half;
    if(hold28&&hands28!=null)g.DrawImage(hands28,new Rectangle(Point.Empty,mask.Size));
    if(holdProp29&&prop29!=null)g.DrawImage(prop29,new Rectangle(Point.Empty,mask.Size));
   }
   Invalidate();
  }
  public void useHands28(string path,bool enable){
   if(hands28!=null)hands28.Dispose();hands28=null;
   if(File.Exists(path))using(var original=new Bitmap(path))hands28=new Bitmap(original);
   hold28=enable;guard28();
  }
  public Bitmap scene,mask; public bool original;Point hover=new Point(-1,-1);public int radius=19;public bool erase;
  List<byte[]> history=new List<byte[]>();Point prior;bool painting,remove;
  public int tool51;
  public List<Point> path51=new List<Point>();
  // Limit a loose stroke to colours sampled on the actual object.
  // Expansion only when the user explicitly selects the missing-strand tool.
  public int trace52(Point[] pts){
   if(pts==null||pts.Length<2||scene==null||mask==null)return 0;
   var palette=pts.Where(pt=>pt.X>=0&&pt.Y>=0&&pt.X<scene.Width&&pt.Y<scene.Height).Select(pt=>scene.GetPixel(pt.X,pt.Y)).ToArray();
   if(palette.Length<2)return 0;
   var picked=new List<Color>();
   foreach(var c in palette){
    if(picked.Count>=48)break;
    if(!picked.Any(t=>Math.Abs(t.R-c.R)+Math.Abs(t.G-c.G)+Math.Abs(t.B-c.B)<29))picked.Add(c);
   }
   int w=mask.Width,h=mask.Height,changed=0;
   var rect=new Rectangle(0,0,w,h);
   var keep=new bool[w*h];
   using(var stroke=new Bitmap(w,h,PixelFormat.Format24bppRgb)){
    using(var g=Graphics.FromImage(stroke))using(var pen=new Pen(Color.White,2*radius)){
     pen.StartCap=pen.EndCap=LineCap.Round;pen.LineJoin=LineJoin.Round;g.DrawLines(pen,pts);
    }
    var band=stroke.LockBits(rect,ImageLockMode.ReadOnly,PixelFormat.Format24bppRgb);
    try{
     var frame=scene.LockBits(rect,ImageLockMode.ReadOnly,PixelFormat.Format24bppRgb);
     try{
      byte[] a=new byte[w*3],b=new byte[w*3];
      for(int y=0;y<h;y++){
       System.Runtime.InteropServices.Marshal.Copy(IntPtr.Add(band.Scan0,y*band.Stride),a,0,a.Length);
       System.Runtime.InteropServices.Marshal.Copy(IntPtr.Add(frame.Scan0,y*frame.Stride),b,0,b.Length);
       for(int x=0;x<w;x++){
        int i=x*3;if(a[i]==0)continue;
        foreach(var c in picked){
         int r=b[i+2]-c.R,g=b[i+1]-c.G,blue=b[i]-c.B;
         if(r*r+g*g+blue*blue>6300||Math.Abs(g-r)>37||Math.Abs(g-blue)>33)continue;
         keep[y*w+x]=true;break;
        }
       }
      }
     }finally{scene.UnlockBits(frame);}
    }finally{stroke.UnlockBits(band);}
   }
   var snapshot=bytes();
   var data=mask.LockBits(rect,ImageLockMode.ReadWrite,PixelFormat.Format24bppRgb);
   try{
    var row=new byte[w*3];
    for(int y=0;y<h;y++){
     var ptr=IntPtr.Add(data.Scan0,y*data.Stride);
     System.Runtime.InteropServices.Marshal.Copy(ptr,row,0,row.Length);
     for(int x=0;x<w;x++){
      int i=y*w+x;
      if(!keep[i]&&(x==0||!keep[i-1])&&(x+1==w||!keep[i+1])&&(y==0||!keep[i-w])&&(y+1==h||!keep[i+w]))continue;
      bool add=tool51==6;
      if((row[3*x]>=128)!=add)changed++;
      row[3*x]=row[3*x+1]=row[3*x+2]=(byte)(add?255:0);
     }
     System.Runtime.InteropServices.Marshal.Copy(row,0,ptr,row.Length);
    }
   }finally{mask.UnlockBits(data);}
   if(tool51==6)guard28();
   if(changed>0){redoStack53.Clear();history.Add(snapshot);if(history.Count>14)history.RemoveAt(0);}
   path51.Clear();Invalidate();return changed;
  }
  public Action<int> traceNote52;
  public void cut51(Point[] vertices,bool area){
   if(mask==null||vertices==null||vertices.Length<(area?3:2))throw new InvalidDataException("标记点数量不够。");
   remember();
   using(var g=Graphics.FromImage(mask))using(var pen=new Pen(Color.Black,area?2:2*radius)){
    pen.StartCap=pen.EndCap=LineCap.Round;pen.LineJoin=LineJoin.Round;
    if(area){g.FillPolygon(Brushes.Black,vertices);g.DrawPolygon(pen,vertices);}
    else g.DrawLines(pen,vertices);
   }
   path51.Clear();Invalidate();
  }
  public Surface84(){DoubleBuffered=true;ResizeRedraw=true;BackColor=Color.FromArgb(24,24,24);Cursor=Cursors.Cross;}
  double zoom53=1,centerX53=.5,centerY53=.5;
  bool pan53;Point grab53;
  List<byte[]> redoStack53=new List<byte[]>();
  public Action<int> scaleChanged53;
  static int origin53(int space,int size,double center){
   return size<=space?(space-size)/2:Math.Min(0,Math.Max(space-size,(int)Math.Round(space*.5-size*center)));
  }
  public Rectangle fit(){
   double r=Math.Min(Width/(double)scene.Width,Height/(double)scene.Height)*zoom53;
   int w=Math.Max(1,(int)(scene.Width*r)),h=Math.Max(1,(int)(scene.Height*r));
   return new Rectangle(origin53(Width,w,centerX53),origin53(Height,h,centerY53),w,h);
  }
  public void resetView53(){
   centerX53=centerY53=.5;zoom53=1;pan53=false;
   if(scaleChanged53!=null)scaleChanged53(100);
   Invalidate();
  }
  void center53(double x,double y,int width,int height){
   centerX53=width<=Width?.5:Math.Max(0,Math.Min(1,(Width*.5-x)/width));
   centerY53=height<=Height?.5:Math.Max(0,Math.Min(1,(Height*.5-y)/height));
   Invalidate();
  }
  public void zoomAt53(Point at,int steps){
   if(scene==null||pan53||painting||steps==0)return;
   var prev=fit();if(!prev.Contains(at))at=new Point(Width/2,Height/2);
   zoom53=Math.Min(12,Math.Max(1,zoom53*Math.Pow(1.35,steps)));
   if(zoom53<=1.001){resetView53();return;}
   var next=fit();
   center53(at.X-(at.X-prev.X)*(double)next.Width/prev.Width,at.Y-(at.Y-prev.Y)*(double)next.Height/prev.Height,next.Width,next.Height);
   if(scaleChanged53!=null)scaleChanged53((int)Math.Round(zoom53*100));
  }
  public void step53(int steps){zoomAt53(new Point(Width/2,Height/2),steps);}
  protected override void OnMouseWheel(MouseEventArgs e){
   if(!ClientRectangle.Contains(e.Location))return;
   zoomAt53(e.Location,Math.Sign(e.Delta));
   if(e is HandledMouseEventArgs)((HandledMouseEventArgs)e).Handled=true;
  }
  public byte[] bytes(){using(var s=new MemoryStream()){mask.Save(s,ImageFormat.Png);return s.ToArray();}}
  public void remember(){redoStack53.Clear();history.Add(bytes());if(history.Count>14)history.RemoveAt(0);}
  void restore53(List<byte[]> from,List<byte[]> to){
   if(mask==null||from.Count==0||painting)return;
   to.Add(bytes());var b=from.Last();from.RemoveAt(from.Count-1);
   using(var s=new MemoryStream(b))using(var x=new Bitmap(s))set(x,false);
  }
  public void undo(){if(path51.Count>0){path51.RemoveAt(path51.Count-1);Invalidate();return;}restore53(history,redoStack53);}
  public void redo53(){if(path51.Count==0)restore53(redoStack53,history);}
  public void set(Image x,bool save){
   path51.Clear();
   if(save)remember();
   using(var g=Graphics.FromImage(mask)){
    g.Clear(Color.Black);g.InterpolationMode=InterpolationMode.NearestNeighbor;g.PixelOffsetMode=PixelOffsetMode.Half;
    if(x!=null)g.DrawImage(x,new Rectangle(Point.Empty,mask.Size));
   }guard28();Invalidate();
  }
  public void reset84(){resetView53();redoStack53.Clear();path51.Clear();useProp29("",false);useHands28("",false);history.Clear();if(scene!=null)scene.Dispose();if(mask!=null)mask.Dispose();mask=scene=null;}
  public bool valid(){
   var b=mask.LockBits(new Rectangle(Point.Empty,mask.Size),ImageLockMode.ReadOnly,PixelFormat.Format24bppRgb);
   try{var row=new byte[mask.Width*3];bool black=false,white=false;
    for(int i=0;i<mask.Height;i++){System.Runtime.InteropServices.Marshal.Copy(IntPtr.Add(b.Scan0,i*b.Stride),row,0,row.Length);for(int j=0;j<row.Length;j+=3){if(row[j]<128)black=true;else white=true;if(black&&white)return true;}}
    return false;
   }finally{mask.UnlockBits(b);}
  }
  public void init(string path,string data){
   using(var x=new Bitmap(path)){
    double r=Math.Min(1,2000.0/Math.Max(x.Width,x.Height));
    scene=new Bitmap(x,Math.Max(1,(int)(x.Width*r)),Math.Max(1,(int)(x.Height*r)));
   }
   mask=new Bitmap(scene.Width,scene.Height,PixelFormat.Format24bppRgb);
   if(data!="")using(var s=new MemoryStream(Convert.FromBase64String(data)))using(var m=new Bitmap(s))set(m,false);
   Invalidate();
  }
  protected override void OnPaint(PaintEventArgs e){
   base.OnPaint(e);if(scene==null)return;Rectangle area=fit();
   e.Graphics.DrawImage(scene,area);if(original)return;
   using(var a=new ImageAttributes()){
    var m=new ColorMatrix();m.Matrix11=.24f;m.Matrix22=.25f;m.Matrix33=.55f;
    a.SetColorKey(Color.Black,Color.Black);a.SetColorMatrix(m);
    e.Graphics.DrawImage(mask,area,0,0,mask.Width,mask.Height,GraphicsUnit.Pixel,a);
   }
   if(path51.Count>0){
    var visual=path51.Select(pt=>new Point(area.X+pt.X*area.Width/mask.Width,area.Y+pt.Y*area.Height/mask.Height)).ToList();
    var dots=visual.ToArray();
    if(area.Contains(hover))visual.Add(hover);
    using(var guide=new Pen(Color.FromArgb(125,0,227,245),tool51!=3&&tool51!=5?Math.Max(2,2f*radius*area.Width/mask.Width):2f)){
     guide.LineJoin=LineJoin.Round;guide.StartCap=guide.EndCap=LineCap.Round;
     if(visual.Count>1)e.Graphics.DrawLines(guide,visual.ToArray());
     if((tool51==3||tool51==5)&&visual.Count>2)e.Graphics.DrawLine(guide,visual.Last(),visual[0]);
    }
    foreach(var pt in dots)e.Graphics.FillEllipse(Brushes.White,pt.X-3,pt.Y-3,6,6);
   }
   if(area.Contains(hover)&&tool51!=3&&tool51!=5){
    float r=radius*area.Width/(float)mask.Width;
    e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
    e.Graphics.DrawEllipse(Pens.Black,hover.X-r-1,hover.Y-r-1,2*r+2,2*r+2);
    e.Graphics.DrawEllipse(erase?Pens.Cyan:Pens.White,hover.X-r,hover.Y-r,2*r,2*r);
   }
  }
  protected override void OnMouseLeave(EventArgs e){hover=new Point(-1,-1);Invalidate();}
  Point map(Point p){var r=fit();return new Point((p.X-r.X)*mask.Width/r.Width,(p.Y-r.Y)*mask.Height/r.Height);}
  protected override void OnMouseDown(MouseEventArgs e){
   if(original||mask==null||painting||pan53)return;
   Focus();
   if(e.Button==MouseButtons.Middle){
    if(e.Clicks>=2){resetView53();return;}
    if(zoom53>1){pan53=true;grab53=e.Location;Capture=true;Cursor=Cursors.Hand;}
    return;
   }
   if(!fit().Contains(e.Location)||(e.Button!=MouseButtons.Left&&e.Button!=MouseButtons.Right))return;
   if(tool51>=2){
    if(e.Button==MouseButtons.Left)path51.Add(map(e.Location));
    if(e.Button==MouseButtons.Right&&path51.Count>=(tool51==3||tool51==5?3:2)){
     if(tool51==5){remember();using(var g=Graphics.FromImage(mask))g.FillPolygon(Brushes.White,path51.ToArray());path51.Clear();}
     else if(tool51==4||tool51==6){int n=trace52(path51.ToArray());if(traceNote52!=null)traceNote52(n);}
     else cut51(path51.ToArray(),tool51==3);
    }
    Invalidate();return;
   }
   remember();remove=erase||e.Button==MouseButtons.Right;Capture=true;painting=true;prior=map(e.Location);stroke(prior);
  }
  protected override void OnMouseMove(MouseEventArgs e){
   hover=e.Location;
   if(pan53&&Capture&&scene!=null){
    var r=fit();center53(r.Left+e.X-grab53.X,r.Top+e.Y-grab53.Y,r.Width,r.Height);grab53=e.Location;return;
   }
   if(!original&&painting&&Capture)stroke(map(e.Location));else Invalidate();}
  protected override void OnMouseCaptureChanged(EventArgs e){
   if(!Capture){pan53=painting=false;Cursor=Cursors.Cross;}base.OnMouseCaptureChanged(e);
  }
  protected override void OnMouseUp(MouseEventArgs e){pan53=painting=false;Cursor=Cursors.Cross;Capture=false;}
  public void stroke(Point p){
   var c=remove?Color.Black:Color.White;
   using(var g=Graphics.FromImage(mask))using(var pen=new Pen(c,radius*2))using(var brush=new SolidBrush(c)){
    pen.StartCap=pen.EndCap=LineCap.Round;g.DrawLine(pen,prior,p);g.FillEllipse(brush,p.X-radius,p.Y-radius,radius*2,radius*2);
   }
   prior=p;if(!remove)guard28();Invalidate();
  }
  protected override void Dispose(bool d){if(d){if(prop29!=null)prop29.Dispose();if(hands28!=null)hands28.Dispose();if(scene!=null)scene.Dispose();if(mask!=null)mask.Dispose();}base.Dispose(d);}
 }
 string ref84="",mask84="",source84="";
 bool edit84(Form parent,bool sdxl26=true,bool test26=false,bool shortcut53=false){
  bool stale53=shortcut53&&mask84!=""&&ref84!=sourceImage;
  string chosen=source84!=""&&!stale53?source84:sourceImage;
  string original53="";
  if(shortcut53&&!File.Exists(chosen)){
   using(var d=new OpenFileDialog{Title="选择换角原图",Filter="图片|*.png;*.jpg;*.jpeg;*.webp;*.bmp"}){
    if(d.ShowDialog(parent)!=DialogResult.OK)return false;
    original53=chosen=d.FileName;
   }
  }
  var anchorData26=chosen==sourceImage&&anchorKey26!=""&&anchorKey26==sourceKey9(chosen)?anchors26:null;
  int[] fg26=item26(anchorData26);
  bool resume29=fixed26()&&original53=="";
  string positions29=resume29?areas29:"";
  if(fg26==null&&resume29)fg26=propBounds29(positions29);
  int[] location=resume29?points34:coords34(anchorData26);
  int initialEye=resume29?sourceEye34:lid34(anchorData26);
  int initialGaze=resume29?sourceGaze34:direction34(anchorData26);
  int initialMouth=resume29?sourceMouth34:mood34(anchorData26);
  bool candle26=anchorData26!=null&&get(anchorData26,"candle")=="True";
  using(var w=new Form{Text="原图换角   /   "+(name==""?"未载入角色":name)+"     ·     滚轮缩放   中键拖动   双击中键复位   Ctrl+Z 撤销   Ctrl+Y 重做",Font=Font,BackColor=bg,Size=parent.Size,MinimumSize=new Size(px(780),px(570)),StartPosition=FormStartPosition.CenterParent}){
   var g=grid(w,new float[]{100},new float[]{-47,-43,-43,-43,-43,-44,100,-47,-50});
   var bar=grid(g,new float[]{17,17,20,24,11,11},new float[]{100});
   var options=grid(g,new float[]{18,8,9,19,23,23},new float[]{100});
   var anchor=put(options,new Tick{Text="原图换角 · SDXL",Checked=sdxl26&&(shortcut53||mask84==""||fixed26()),Enabled=sdxl26});
   label(options,"重绘 %");
   var amount=put(options,new NumericUpDown{Minimum=45,Maximum=92,Value=fixed26()?redraw26:82,Increment=1});
   var eyes=put(options,new SoftCombo{DropDownStyle=ComboBoxStyle.DropDownList});
   eyes.Items.AddRange(lidsCN34);eyes.SelectedIndex=resume29?eyes26:initialEye;
   var light=put(options,new SoftCombo{DropDownStyle=ComboBoxStyle.DropDownList});
   light.Items.AddRange(new[]{"光线 · 沿用提示词","暗环境 · 下方暖烛光"});light.SelectedIndex=fixed26()?light26:candle26?1:0;
   var tone=put(options,new SoftCombo{DropDownStyle=ComboBoxStyle.DropDownList});
   tone.Items.AddRange(new[]{"明暗 · 沿用生成","原图明暗 · 柔和","原图明暗 · 加强","暖烛光 · 保留暗部"});tone.SelectedIndex=resume29?light41:0;
   this.tip.SetToolTip(tone,"只在红区内匹配参考图的大范围明暗，避免带回原发色。投影贴合是独立开关。");
   var expression=grid(g,new float[]{18,19,17,13,13,20},new float[]{100});
   var gaze=put(expression,new SoftCombo{DropDownStyle=ComboBoxStyle.DropDownList});
   gaze.Items.AddRange(dirCN34);gaze.SelectedIndex=resume29?gaze34:initialGaze;
   var mood=put(expression,new SoftCombo{DropDownStyle=ComboBoxStyle.DropDownList});
   mood.Items.AddRange(moodCN34);mood.SelectedIndex=resume29?mouth34:initialMouth;
   var guide=put(expression,new Tick{Text="参考五官轮廓",Checked=resume29?guide34:location!=null});
   var mark=btn(expression,"标记五官",()=>{});
   var restoreFace=btn(expression,"恢复表情",()=>{
    eyes.SelectedIndex=initialEye;gaze.SelectedIndex=initialGaze;mood.SelectedIndex=initialMouth;
   });
   var shape=put(expression,new SoftCombo{DropDownStyle=ComboBoxStyle.DropDownList});
   shape.Items.AddRange(new[]{"表情 · 标准","表情 · 柔和","眼睑视线优先","嘴角优先","头角和五官优先","表情贴合 · 局部对齐"});shape.SelectedIndex=resume29?shape40:0;
   this.tip.SetToolTip(shape,"按双眼和嘴角的相对位置加强参考轮廓。手动改变开合、视线或嘴型时，相应部位停止复制。头角优先可延长构图控制。表情贴合在换角后对齐局部轮廓，需先标记五官并启用参考轮廓。");
   this.tip.SetToolTip(restoreFace,"恢复本次参考图识别的眼睛、视线和表情。未识别出的项目将沿用提示词。保留手动标记的位置。");
   this.tip.SetToolTip(guide,"需开启角色优先。仅参考眼睑、瞳孔和嘴部的明暗轮廓。更改眼睛或视线会放开眼部轮廓，更改表情会放开嘴部。");
   this.tip.SetToolTip(gaze,"方向以画面为准，与歪头方向无关。闭眼时忽略视线。");
   this.tip.SetToolTip(mood,"单独修正嘴型和笑意。手填和锁定的表情词优先。");
   var files=grid(g,new float[]{22,16,16,16,30},new float[]{100});
   var protect=put(files,new Tick{Text="自动选人后锁住双手",Checked=File.Exists(Path.Combine(home,@"models\ultralytics\bbox\hand_yolov8s.pt"))});
   var foreground26=put(files,new Tick{Text="保留前景",Checked=fg26!=null,Enabled=fg26!=null});
   var import=btn(files,"导入蒙版",()=>{});
   var export=btn(files,"导出蒙版",()=>{});
   var info=label(files,"");
   var identityRow=grid(g,new float[]{14,18,17,13,15,23},new float[]{100});
   var priority=put(identityRow,new Tick{Text="角色优先",Checked=(shortcut53&&!resume29)||mask84==""||identity28});
   var color=put(identityRow,new SoftCombo{DropDownStyle=ComboBoxStyle.DropDownList});
   color.Items.AddRange(hairNames28);color.SelectedIndex=hairOwner28==modelFile?hair28:0;
   var proposal=variant28();
   string info28=proposal.label();
   var groups=put(identityRow,new Tick{Text="按训练分组校准",Checked=(mask84==""||group28)&&info28!=""});
   var tuneRole54=btn(identityRow,"角色校准",()=>{});
   var keep53=put(identityRow,new Tick{Text="动作优先",Checked=resume29?pose53:true});
   this.tip.SetToolTip(keep53,"提高姿势、肩臂和手腕的轮廓约束，弱化发饰的细碎轮廓。颜色明确时在生成前引导发色。与角色原造型冲突时可关闭。");
   var status28=label(identityRow,info28==""?"无分组建议，保留当前角色词":info28);
   this.tip.SetToolTip(status28,status28.Text);
   this.tip.SetToolTip(groups,"按当前触发词匹配独立训练分组。只调整本次有效词，不改原档案或锁定词。"+info28);
   this.tip.SetToolTip(priority,"弱化参考图原发色、花饰和细碎轮廓。正向手填、锁定词和所选角色自身的饰物优先。");
   this.tip.SetToolTip(protect,"自动选人后保护手掌和指尖。取消勾选即可手工补画手部，导入蒙版优先使用文件中的范围。");
   var tune29=grid(g,new float[]{17,18,26,21,18},new float[]{100});
   var precise=put(tune29,new Tick{Text="精细选人 · 三尺度",Checked=!resume29||precision29});
   var join=put(tune29,new Tick{Text="手臂与袖口衔接",Checked=!resume29||bridge29});
   var shade=put(tune29,new SoftCombo{DropDownStyle=ComboBoxStyle.DropDownList});
   shade.Items.AddRange(new[]{"原背景 · 严格保留","投影 · 仅另存对照","投影 · 允许改墙面"});shade.SelectedIndex=resume29&&shadow29?(side51?1:2):0;
   var extent=put(tune29,new SoftCombo{DropDownStyle=ComboBoxStyle.DropDownList,DropDownWidth=px(208)});
   extent.Items.AddRange(new[]{"整人 · 标准","整人 · 镜像复核","仅头部 · 保衣装","仅面部 · 保发型","整人 · 补漏复核"});extent.SelectedIndex=0;
   this.tip.SetToolTip(extent,"精细自动选人时生效。补漏复核用额外尺度找回被截掉的发顶、长发、身体和双手。预览红区后再沿道具标记，确认没有误选。");
   extent.Enabled=precise.Checked&&anchor.Checked;
   if(shortcut53&&!resume29&&keep53.Checked)extent.SelectedIndex=4;
   bool refine56=!resume29||feature54!=3||focus56,extras56=!resume29||feature54!=3||accent56;
   string clean=resume29?clear55:"";
   int level54=resume29?feature54:(shortcut53?1:0);
   var open54=btn(tune29,"身份特征",()=>{});
   var available54=featureSet54(true).crest;
   this.tip.SetToolTip(precise,"切换后请点自动选人。旧蒙版不会自动更换。会增加本机 CPU 用时。");
   this.tip.SetToolTip(join,"需要自动选人并锁住双手。有可信肘腕定位时补全受遮挡的前臂边缘，否则只处理袖口附近。");
   this.tip.SetToolTip(shade,"可选。按原图投影与新轮廓微调墙面明暗。识别不稳时保留背景。发生调整时另存未调影版本。");
   Action options26=()=>{
    amount.Enabled=protect.Enabled=anchor.Checked;foreground26.Enabled=fg26!=null&&anchor.Checked;
    eyes.Enabled=light.Enabled=anchor.Checked&&smart&&locked19.Count==0&&!adult24;
    priority.Enabled=eyes.Enabled;
    gaze.Enabled=eyes.Enabled&&eyes.SelectedIndex!=2;
    mood.Enabled=eyes.Enabled;
    restoreFace.Enabled=eyes.Enabled&&(initialEye!=0||initialGaze!=0||initialMouth!=0);
    mark.Enabled=eyes.Enabled&&priority.Checked;
    guide.Enabled=mark.Enabled&&location!=null;
    mark.Text=location==null?"标记五官":"核对五官";
    shape.Enabled=priority.Enabled&&priority.Checked;
    bool freeEyes=eyes.SelectedIndex!=initialEye||(gaze.Enabled?gaze.SelectedIndex:0)!=initialGaze;
    bool freeMouth=mood.SelectedIndex!=initialMouth;
    guide.Text=location==null?"五官未定位":freeEyes&&freeMouth?"已改用提示词":freeEyes?"参考嘴部轮廓":freeMouth?"参考眼部轮廓":"参考五官轮廓";
    precise.Enabled=shade.Enabled=anchor.Checked;extent.Enabled=precise.Enabled&&precise.Checked;
    join.Enabled=anchor.Checked&&precise.Checked&&protect.Checked;
    open54.Enabled=priority.Enabled&&priority.Checked&&keep53.Checked;
    open54.Text=!open54.Enabled||level54==0?"身份 · 关闭":level54==3?(refine56?"身份 · 精细定位":"身份 · 立绘引导"):level54==2?"身份 · 角帽定位":available54==""?"身份 · 训练词":"身份 · 训练词 ▾";
    this.tip.SetToolTip(open54,"查看建议的角色特征。可选双角或白帽定位，需要标记双眼和嘴部。"+(anchor.Checked&&shade.SelectedIndex==2?"当前允许修改墙面。":"当前保留红区外原图。"));
    color.Enabled=priority.Enabled&&priority.Checked;
    groups.Enabled=color.Enabled&&info28!="";
    keep53.Enabled=color.Enabled;
    status28.Enabled=color.Enabled;
    status28.Text=color.Enabled&&keep53.Checked?guideHair53(color.SelectedIndex):info28==""?"沿用角色词":info28;
    status28.ForeColor=status28.Text.Contains("冲突")||status28.Text.Contains("未明确")?Color.SandyBrown:mint;
    this.tip.SetToolTip(status28,status28.Text+"\r\n"+info28);
    info.Text=open54.Enabled&&level54==3?(refine56?"局部修整 · 留出对照":"本地立绘 · 红区内引导"):open54.Enabled&&available54!=""&&level54==1?(available54=="hat"?"点「身份」可定位白帽":"点「身份」可定位双角"):!anchor.Checked?"传统局部重绘 · 原区域重新生成":!eyes.Enabled?"原文或锁定模式 · 保留既有提示词":"重绘低保留姿势，高增强角色特征";
   };
   color.SelectedIndexChanged+=(s,e)=>options26();keep53.CheckedChanged+=(s,e)=>options26();
   guide.CheckedChanged+=(s,e)=>options26();anchor.CheckedChanged+=(s,e)=>options26();priority.CheckedChanged+=(s,e)=>options26();options26();
   precise.CheckedChanged+=(s,e)=>options26();shade.SelectedIndexChanged+=(s,e)=>options26();
   var surface=put(g,new Surface84());
   tuneRole54.Click+=(o,e)=>{role39(w,color);available54=featureSet54(true).crest;if(available54==""&&level54==2)level54=1;options26();};
   open54.Click+=(o,e)=>{
    string temp56=clean;bool use56=refine56,add56=extras56;
    int result=choose54(w,level54,chosen,ref temp56,ref use56,ref add56);
    if(result==-2){role39(w,color);available54=featureSet54(true).crest;if(available54==""&&level54==2)level54=1;options26();return;}
    if(result>=2&&location==null){
     if(surface.scene==null)return;
     var points=mark34(w,surface.scene,null);
     if(points==null)return;
     location=points;guide.Checked=true;
    }
    if(result>=0){level54=result;clean=temp56;refine56=use56;extras56=add56;options26();}
   };
   var viewRow53=grid(g,new float[]{100,-53,-89,-53,-72},new float[]{100});
   var tip=label(viewRow53,"先选原图，再自动选人或手绘。右键可擦除。");
   btn(viewRow53,"−",()=>surface.step53(-1));
   var fitButton=btn(viewRow53,"全图",()=>surface.resetView53());
   btn(viewRow53,"+",()=>surface.step53(1));
   btn(viewRow53,"重做",()=>surface.redo53());
   surface.scaleChanged53=percent=>fitButton.Text=percent==100?"全图":percent+"%";
   this.tip.SetToolTip(fitButton,"点击恢复全图。滚轮围绕指针缩放，中键拖动平移。");
   w.KeyPreview=true;
   w.KeyDown+=(o,e)=>{
    if(!surface.Enabled||surface.Capture||surface.mask==null)return;
    if(e.Control&&e.KeyCode==Keys.Z){if(e.Shift)surface.redo53();else surface.undo();}
    else if(e.Control&&e.KeyCode==Keys.Y)surface.redo53();
    else if(e.Control&&e.KeyCode==Keys.D0)surface.resetView53();
    else return;
    e.SuppressKeyPress=true;
   };
   eyes.SelectedIndexChanged+=(o,e)=>options26();gaze.SelectedIndexChanged+=(o,e)=>options26();mood.SelectedIndexChanged+=(o,e)=>options26();
   mark.Click+=(o,e)=>{
    if(surface.scene==null){tip.Text="请先选择原图。";return;}
    var points=mark34(w,surface.scene,location);
    if(points==null)return;
    location=points;guide.Checked=true;
    options26();tip.Text="已更新眼睛和嘴部中心，原图与人物蒙版保持不变。";
   };
   Action lockProp29=()=>{
    surface.holdProp29=anchor.Checked&&foreground26.Checked;
    if(surface.prop29!=null&&surface.holdProp29){surface.remember();surface.guard28();}
   };
   foreground26.CheckedChanged+=(s,e)=>lockProp29();anchor.CheckedChanged+=(s,e)=>lockProp29();
   Action lockHands28=()=>{
    options26();
    surface.hold28=anchor.Checked&&protect.Checked;
    if(surface.hold28&&surface.hands28!=null){surface.remember();surface.guard28();}
    tip.Text=surface.hold28?(surface.hands28==null?"已有红区可点「仅更新保护」，自动选人会替换红区。":"双手已锁住，补画袖口时会自动避开手指。"):"已解除手部保护。";
   };
   protect.CheckedChanged+=(s,e)=>lockHands28();anchor.CheckedChanged+=(s,e)=>lockHands28();
   var bottom=grid(g,new float[]{15,16,16,21,32},new float[]{100});
   label(bottom,"画笔半径");var rad=put(bottom,new NumericUpDown{Minimum=1,Maximum=180,Value=19});rad.ValueChanged+=(o,e)=>{surface.radius=(int)rad.Value;surface.Invalidate();};
   var peek=btn(bottom,"按住看原图",()=>{});
   peek.MouseDown+=(o,e)=>{surface.original=true;surface.Invalidate();};
   peek.MouseUp+=(o,e)=>{surface.original=false;surface.Invalidate();};
   peek.MouseCaptureChanged+=(o,e)=>{surface.original=false;surface.Invalidate();};
   bool wait=false,guardsOnly30=false;
   btn(bottom,"关闭换角",()=>{source84=mask84=ref84=maskKey19="";read26(null);w.DialogResult=DialogResult.Abort;w.Close();});
   var apply=btn(bottom,"应用红色区域",()=>{
    if(surface.mask==null)return;
    if(surface.path51.Count!=0){tip.Text="请先右键完成道具标记，或用撤销退回标记点。";return;}
    if(shape.Enabled&&shape.SelectedIndex==5&&(!guide.Enabled||!guide.Checked)){tip.Text="请先标记五官并开启参考五官轮廓，或改用其他表情方案。";return;}
    if(!File.Exists(chosen)){tip.Text="原图不可用，请重新选择";return;}
    if(open54.Enabled&&location==null&&(level54==3||level54==2&&featureSet54(true).crest!="")){tip.Text="请先标记五官，或在身份选项中切换到训练词。";return;}
    var range=surface.valid();
    if(!range){tip.Text="请涂出需要重绘的人物，并保留部分背景";return;}
    var encoded53=Convert.ToBase64String(surface.bytes());var imageKey53=sourceKey9(chosen);
    if(original53!=""){
     if(!File.Exists(original53)){tip.Text="所选原图已移动，请重新选择。";return;}
     newSource53(original53,sourceKey9(original53));
    }
    mask84=encoded53;ref84=sourceImage;source84=chosen;maskKey19=imageKey53;
    lock26=anchor.Checked;redraw26=(int)amount.Value;
    precision29=lock26&&precise.Checked;bridge29=precision29&&protect.Checked&&join.Enabled&&join.Checked;
    shadow29=lock26&&shade.SelectedIndex>0;side51=shadow29&&shade.SelectedIndex==1;areas29=lock26?positions29:"";
    identity28=priority.Enabled&&priority.Checked;
    pose53=identity28&&keep53.Enabled&&keep53.Checked;
    feature54=pose53?level54:0;focus56=feature54==3&&refine56;accent56=focus56&&extras56;clear55=feature54==3?clean:"";
    hair28=identity28?color.SelectedIndex:0;hairOwner28=modelFile;
    group28=identity28&&groups.Enabled&&groups.Checked;
    eyes26=eyes.Enabled?eyes.SelectedIndex:0;light26=light.Enabled?light.SelectedIndex:0;
    gaze34=gaze.Enabled?gaze.SelectedIndex:0;mouth34=mood.Enabled?mood.SelectedIndex:0;
    light41=lock26?tone.SelectedIndex:0;shape40=lock26&&(shape.SelectedIndex!=5||guide.Enabled&&guide.Checked)?shape.SelectedIndex:0;points34=lock26?location:null;guide34=points34!=null&&guide.Checked;
    sourceEye34=initialEye;sourceGaze34=initialGaze;sourceMouth34=initialMouth;
    w.DialogResult=DialogResult.OK;w.Close();
   },true);
   w.FormClosing+=(o,e)=>{if(wait)e.Cancel=true;};
   Func<string,bool,Task> load=async(path,auto)=>{
    if(wait||!File.Exists(path))return;
    bool use28=priority.Enabled&&priority.Checked;
    bool auto29=auto&&anchor.Checked&&precise.Checked;
    bool arm29=auto29&&protect.Checked&&join.Checked;
    string scene53=original53==""?refs.ToLowerInvariant():"";
    bool candle29=light.SelectedIndex==1||candle26||rx(scene53,@"\bcandles?\b");
    wait=true;expression.Enabled=tune29.Enabled=identityRow.Enabled=bar.Enabled=bottom.Enabled=surface.Enabled=options.Enabled=files.Enabled=false;
    tip.Text=auto?"正在使用本机 CPU 分割最大人物…":"正在读取参考图…";
    try{
     string tmp=Path.Combine(new7(root7),"editor");Directory.CreateDirectory(tmp);
     var data=new D{{"mode","segment84"},{"source",path},{"auto",auto},{"clean26",anchor.Checked},{"hands26",protect.Checked}};
     if(auto&&anchor.Checked){data["guard28"]=true;data["identity28"]=use28;data["table28"]=use28&&rx(scene53,@"\btable(?:top)?\b");}
     if(auto29){
      if((fg26==null||foreground26.Checked)&&use28&&keep53.Checked&&protect.Checked)data["prop53"]=true;
      if(extent.SelectedIndex==4){data["extent38"]="body";data["fill52"]=true;}
      else if(extent.SelectedIndex>0)data["extent38"]=new[]{"","body","head","face"}[extent.SelectedIndex];
      data["precision29"]=true;data["bridge29"]=arm29;data["candle29"]=candle29;
      data["table28"]=rx(scene53,@"\btable(?:top)?\b");
     }
     if(auto&&anchor.Checked&&fg26!=null&&foreground26.Checked)data["foreground26"]=fg26;
     string msg="";
     int code=await Task.Run(()=>execute7(tmp,data,s=>msg=s));
     if(code!=0){tip.Text="载入失败，可手绘或重新选图 · "+msg;return;}
     if(auto){
      if(guardsOnly30){
       if(!File.Exists(Path.Combine(tmp,"hands28.png"))&&!File.Exists(Path.Combine(tmp,"prop29.png"))){
        tip.Text="没有找到可锁定区域，原选区保持不变。";return;
       }
       surface.remember();
      }
      surface.useProp29("",false);surface.useHands28("",false);
      positions29=auto29?File.ReadAllText(Path.Combine(tmp,"areas29.txt")):"";
      if(!guardsOnly30)using(var m=new Bitmap(Path.Combine(tmp,"auto.png")))surface.set(m,true);
      if(fg26==null&&data.ContainsKey("prop53")&&positions29!=""){
       var estimated=propBounds29(positions29);
       if(estimated!=null){fg26=estimated;foreground26.Checked=true;candle26=true;}
      }
      surface.useHands28(Path.Combine(tmp,"hands28.png"),anchor.Checked&&protect.Checked);
      surface.useProp29(Path.Combine(tmp,"prop29.png"),anchor.Checked&&foreground26.Checked);
     }
     else{chosen=Path.Combine(tmp,"original.png");surface.reset84();surface.init(chosen,!stale53&&path==source84?mask84:"");if(!stale53&&path==source84&&mask84!="")protect.Checked=protect.Checked&&positions29!="";}
     string handNote=auto&&File.Exists(Path.Combine(tmp,"hands26.txt"))?"已避开 "+File.ReadAllText(Path.Combine(tmp,"hands26.txt"))+" 处手部 · ":"";
     if(auto29)handNote=File.ReadAllText(Path.Combine(tmp,"note29.txt"))+" · ";
     if(!auto&&positions29!="")handNote="已恢复蒙版 · 点击「仅更新保护」可保留手绘范围。";
     tip.Text=(guardsOnly30?"已保留手绘范围，仅扣除保护区 · ":"")+handNote+(data.ContainsKey("foreground26")?"已保护前景 · ":"")+"红色重绘 · 左键补发梢，右键擦除蛋糕、文字、手指等需要保留的区域";
    }catch(Exception ex){tip.Text=ex.Message;}finally{wait=false;expression.Enabled=tune29.Enabled=identityRow.Enabled=bar.Enabled=bottom.Enabled=surface.Enabled=options.Enabled=files.Enabled=true;options26();}
   };
   var pick=btn(bar,"选择原图",()=>{});pick.Click+=async(o,e)=>{using(var d=new OpenFileDialog{Filter="图片|*.png;*.jpg;*.jpeg;*.webp;*.bmp"})if(d.ShowDialog(w)==DialogResult.OK){
     var prev53=chosen;
     if(shortcut53&&(d.FileName==source84||d.FileName==sourceImage)&&surface.scene!=null&&original53==""){tip.Text="当前就是这张原图。需要重算红区时，请点自动选人。";return;}
     await load(d.FileName,false);
     if(chosen==prev53||surface.scene==null)return;
     if(shortcut53)original53=d.FileName;
     clean="";if(level54>=2)level54=1;
     fg26=null;positions29="";shade.SelectedIndex=0;foreground26.Enabled=foreground26.Checked=false;location=null;guide.Checked=false;initialEye=initialGaze=initialMouth=0;
     eyes.SelectedIndex=light.SelectedIndex=gaze.SelectedIndex=mood.SelectedIndex=0;tone.SelectedIndex=shape.SelectedIndex=0;candle26=false;options26();
     if(shortcut53){
      if(anchor.Checked&&File.Exists(Path.Combine(home,@"models\ultralytics\segm\person_yolov8m-seg.pt")))await load(chosen,true);
      if(refs!="")tip.Text="应用后清空上一张图的参考词，保留手填词与角色。  "+tip.Text;
     }
   }};
   var detect=btn(bar,"自动选人",()=>{},true);detect.Click+=async(o,e)=>{if(surface.mask!=null)await load(chosen,true);else tip.Text="请先选择原图";};
   var refresh30=btn(bar,"仅更新保护",()=>{});
   this.tip.SetToolTip(refresh30,"重新检测手部与前景，只从现有红区扣除保护范围。需恢复原选区时，取消相应保护后撤销。");
   refresh30.Click+=async(o,e)=>{
    if(wait)return;
    if(surface.mask==null||!surface.valid()){tip.Text="请先选择人物或导入有效蒙版。";return;}
    if(!anchor.Checked||!precise.Checked||(!protect.Checked&&!foreground26.Checked)){
     tip.Text="请开启原图换角和精细选人，再勾选双手或前景保护。";return;
    }
    guardsOnly30=true;
    try{await load(chosen,true);}finally{guardsOnly30=false;}
   };
   var tool51=put(bar,new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList});
   tool51.Items.AddRange(new[]{"画笔 / 右键擦除","橡皮","沿线护道具","多边形护道具","沿色护线","沿色补发丝"});
   tool51.SelectedIndexChanged+=(s,e)=>{
    surface.path51.Clear();surface.tool51=tool51.SelectedIndex==5?6:tool51.SelectedIndex;surface.erase=tool51.SelectedIndex!=0&&tool51.SelectedIndex!=5;surface.Invalidate();
    tip.Text=new[]{"画笔 · 左键补红区，右键擦除","橡皮 · 拖动恢复原背景","沿道具逐点左击，右键完成，画笔半径控制线宽。撤销退一点。","沿边界左击至少三点，右键闭合。撤销退一点。切换工具放弃未完成标记。","沿道具同色线条左击采样，右键完成。半径控制搜索范围，跳过色差大的头发或皮肤。","沿漏选发丝左击至少两处，右键补进红区。先缩小半径，检查后应用，撤销可还原。"}[tool51.SelectedIndex];
   };
   surface.traceNote52=count=>tip.Text=surface.tool51==6?"已按取样颜色补选，请检查发梢和背景。手和道具锁定仍有效。":count==0?"未找到相符的红区，请重选采样点。":"已保护 "+count+" 像素。按住看原图核对边缘，漏选时用沿线护道具补齐。";
   tool51.SelectedIndex=0;
   extent.SelectedIndexChanged+=(s,e)=>{if(extent.SelectedIndex==4)tip.Text="请点自动选人。补漏会重算红区，手绘道具请在补漏之后标记。";};
   this.tip.SetToolTip(tool51,"请在自动选人后标记。沿色补发丝向红区添加，护线和护道具从红区扣除，重新选人将覆盖手绘范围。");
   btn(bar,"撤销",()=>surface.undo());
   btn(bar,"清空",()=>{if(surface.mask!=null)surface.set(null,true);});
   import.Click+=(o,e)=>{
    if(surface.mask==null){tip.Text="请先选择原图";return;}
    using(var d=new OpenFileDialog{Filter="黑白蒙版|*.png"})if(d.ShowDialog(w)==DialogResult.OK){
     bool wasHeld=surface.hold28,wasProp=surface.holdProp29;
     try{surface.holdProp29=surface.hold28=false;loadSelection26(surface,d.FileName);surface.useProp29("",false);surface.useHands28("",false);positions29="";foreground26.Checked=protect.Checked=false;tip.Text="已按导入文件设置红区，手部锁已关闭。请核对范围。";}catch(Exception ex){surface.holdProp29=wasProp;surface.hold28=wasHeld;tip.Text=ex.Message;}
    }
   };
   export.Click+=(o,e)=>{
    if(surface.mask==null||!surface.valid()){tip.Text="请先标出要换角的部分";return;}
    using(var d=new SaveFileDialog{Filter="黑白蒙版|*.png",FileName="角色选区.png",OverwritePrompt=true})if(d.ShowDialog(w)==DialogResult.OK){
     try{
      if(new[]{chosen,sourceImage,source84}.Any(s=>!string.IsNullOrEmpty(s)&&string.Equals(Path.GetFullPath(s),Path.GetFullPath(d.FileName),StringComparison.OrdinalIgnoreCase)))throw new IOException("蒙版请另存为新文件，不能覆盖参考图。");
      File.WriteAllBytes(d.FileName,surface.bytes());tip.Text="已导出，白色区域重绘，黑色区域保留。";
     }catch(Exception ex){tip.Text=ex.Message;}
    }
   };
   if(test26){w.Opacity=0;w.ShowInTaskbar=false;w.Shown+=(o,e)=>{surface.init(chosen,mask84);anchor.Checked=true;amount.Value=76;eyes.SelectedIndex=1;light.SelectedIndex=1;apply.PerformClick();if(!w.IsDisposed&&w.Visible)w.Close();};}
   else w.Shown+=async(o,e)=>{
    bool existing=!stale53&&mask84!=""&&chosen==source84;
    await load(chosen,false);
    if(!existing&&surface.mask!=null&&anchor.Checked&&File.Exists(Path.Combine(home,@"models\ultralytics\segm\person_yolov8m-seg.pt")))await load(chosen,true);
   };
   return w.ShowDialog(parent)==DialogResult.OK;
  }
 }
}


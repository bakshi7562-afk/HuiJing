using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using System.Globalization;
using D=System.Collections.Generic.Dictionary<string,object>;
partial class Studio{
 static void orient16(Image img){
  const int tag=0x112;
  if(!img.PropertyIdList.Contains(tag))return;
  try{
   int mode=BitConverter.ToUInt16(img.GetPropertyItem(tag).Value,0);
   RotateFlipType[] transforms={RotateFlipType.RotateNoneFlipNone,RotateFlipType.RotateNoneFlipNone,
    RotateFlipType.RotateNoneFlipX,RotateFlipType.Rotate180FlipNone,RotateFlipType.Rotate180FlipX,
    RotateFlipType.Rotate90FlipX,RotateFlipType.Rotate90FlipNone,RotateFlipType.Rotate270FlipX,RotateFlipType.Rotate270FlipNone};
   if(mode>=2&&mode<=8)img.RotateFlip(transforms[mode]);
  }catch(ArgumentException){}
 }
 // Use the sampler actually submitted for this specific frame, not the batch's first seed.
 static string savedSeed16(string file){
  try{
   if(string.IsNullOrWhiteSpace(file))return "";
   var path=Path.ChangeExtension(file,".json");
   var f=new FileInfo(path);if(!f.Exists||f.Length>4000000)return "";
   var graph=J().Deserialize<D>(File.ReadAllText(path));
   var nodes=graph.Values.OfType<D>().Where(v=>get(v,"class_type")=="KSampler"||get(v,"class_type")=="FaceDetailer").ToArray();
   if(nodes.Length!=1)return "";
   var raw=get((D)nodes[0]["inputs"],"seed");
   ulong seed16;
   return ulong.TryParse(raw,NumberStyles.None,CultureInfo.InvariantCulture,out seed16)?seed16.ToString(CultureInfo.InvariantCulture):"";
  }catch{return "";}
 }
 static RectangleF center16(Size size,Size target){
  float scale=Math.Max((float)target.Width/size.Width,(float)target.Height/size.Height);
  float w=target.Width/scale,h=target.Height/scale;
  return new RectangleF((size.Width-w)/2,(size.Height-h)/2,w,h);
 }
 sealed class Wipe16:Control{
  public Image Before,After;
  public float fraction=.50f,zoom=1,cx=.5f,cy=.5f;
  public bool native48;
  public void Pixel48(){
   var v=Fit();if(v.IsEmpty)return;zoom=Math.Max(1,After.Width/v.Width);cx=cy=.5f;native48=true;Invalidate();
  }
  public bool swapped=false,show18=false;
  public D review18;
  public Wipe16(){DoubleBuffered=true;Cursor=Cursors.VSplit;TabStop=true;BackColor=Color.FromArgb(24,26,29);}
  RectangleF Fit(){return After==null?RectangleF.Empty:fit15(ClientSize,After.Size);}
  public void ChangeZoom(float factor,Point focus){
   native48=false;
   RectangleF v=Fit();if(v.IsEmpty)return;
   float z=Math.Max(1,Math.Min(6,zoom*factor));
   float x=(focus.X-v.Left)/v.Width-.5f,y=(focus.Y-v.Top)/v.Height-.5f;
   float d=.5f/z;
   cx=Math.Max(d,Math.Min(1-d,cx+x*(1/zoom-1/z)));
   cy=Math.Max(d,Math.Min(1-d,cy+y*(1/zoom-1/z)));
   zoom=z;Invalidate();
  }
  public void Reset16(){native48=false;cx=cy=fraction=.5f;zoom=1;Invalidate();}
  void drag(Point p){var v=Fit();if(!v.IsEmpty){fraction=Math.Max(0,Math.Min(1,(p.X-v.Left)/v.Width));Invalidate();}}
  Point anchor;
  protected override void OnMouseDown(MouseEventArgs e){Focus();anchor=e.Location;Capture=true;if(e.Button==MouseButtons.Left)drag(e.Location);base.OnMouseDown(e);}
  protected override void OnMouseUp(MouseEventArgs e){Capture=false;base.OnMouseUp(e);}
  protected override void OnMouseMove(MouseEventArgs e){
   base.OnMouseMove(e);
   if(!Capture)return;
   if(e.Button==MouseButtons.Left)drag(e.Location);
   else if(e.Button==MouseButtons.Right){
    var v=Fit();if(v.IsEmpty)return;
    float d=.5f/zoom;
    cx=Math.Max(d,Math.Min(1-d,cx+(anchor.X-e.X)/v.Width/zoom));cy=Math.Max(d,Math.Min(1-d,cy+(anchor.Y-e.Y)/v.Height/zoom));anchor=e.Location;Invalidate();
   }
  }
  protected override void OnMouseWheel(MouseEventArgs e){ChangeZoom(e.Delta>0?1.25f:.8f,e.Location);base.OnMouseWheel(e);}
  protected override void OnPaint(PaintEventArgs e){
   if(Before==null||After==null||Fit().IsEmpty)return;
   var r=Fit();
   if(native48&&After.Width<r.Width)r=new RectangleF((ClientSize.Width-After.Width)/2,(ClientSize.Height-After.Height)/2,After.Width,After.Height);
   var g=e.Graphics;float x=r.Left+r.Width*fraction;
   g.InterpolationMode=native48?InterpolationMode.NearestNeighbor:InterpolationMode.HighQualityBicubic;
   if(native48){g.PixelOffsetMode=PixelOffsetMode.Half;g.Clear(Color.Black);}
   Action<Image> show=img=>{
    var crop=center16(img.Size,After.Size);
    crop.X+=crop.Width*(cx-.5f/zoom);crop.Y+=crop.Height*(cy-.5f/zoom);
    crop.Width/=zoom;crop.Height/=zoom;
    g.DrawImage(img,r,crop,GraphicsUnit.Pixel);
   };
   show(swapped?Before:After);
   var state=g.Save();g.SetClip(new RectangleF(r.Left,r.Top,x-r.Left,r.Height));
   show(swapped?After:Before);g.Restore(state);
   using(var p=new Pen(Color.FromArgb(180,0,0,0),4))g.DrawLine(p,x,r.Top,x,r.Bottom);
   using(var p=new Pen(Color.Aquamarine,2))g.DrawLine(p,x,r.Top,x,r.Bottom);
   g.FillEllipse(Brushes.Aquamarine,x-6,r.Top+r.Height/2-6,12,12);
   if(show18&&review18!=null){
    var clip=g.Save();g.SetClip(r);g.SmoothingMode=SmoothingMode.AntiAlias;
    var full=new RectangleF(r.Left+r.Width*(.5f-zoom*cx),r.Top+r.Height*(.5f-zoom*cy),r.Width*zoom,r.Height*zoom);
    drawEyes18(g,full,(D)review18["expected"],Color.Aquamarine);
    if(get(review18,"status")=="measured")drawEyes18(g,full,(D)review18["observed"],Color.FromArgb(255,192,94));
    g.Restore(clip);
   }
   base.OnPaint(e);
  }
 }
 static Bitmap load16(string f){
  if(!File.Exists(f)||new FileInfo(f).Length>128000000)throw new IOException("文件不可用或过大，请重新选择");
  using(var im=Image.FromFile(f)){
   if((long)im.Width*im.Height>32000000)throw new IOException("对照图超过 3200 万像素，请先缩小");
   orient16(im);return new Bitmap(im);
  }
 }
 void wipeDialog16(Form parent,string reference,string file,bool test=false){
  if(!File.Exists(file))throw new IOException("请先选择候选图");
  using(var w=new Form{Text="原图对照  ·  按候选画幅居中裁切参考图",Font=Font,BackColor=bg,Size=parent.Size,StartPosition=FormStartPosition.CenterParent})
  using(var image=load16(file)){
   var page=grid(w,new float[]{100},new float[]{-52,100,-46});
   var bar=grid(page,new float[]{40,16,16,14,14},new float[]{100});
   var title=label(bar,"");
   var wipe=put(page,new Wipe16{After=image});
   var strip=grid(page,new float[]{100,-155},new float[]{100});
   const string instructions="左键拖动分界线   ·   滚轮放大   ·   右键平移   ·   双击复位";
   var help=label(strip,instructions);
   var toggle=put(strip,new Tick{Text="对照眼位",Enabled=false});
   tip.SetToolTip(toggle,"薄荷色为原图定位，橙色为候选估计。中心偏移按画幅宽高计算，正值表示向右、向下。水平眼距相对原图。");
   Action refresh18=()=>{
    wipe.show18=toggle.Checked&&wipe.review18!=null;
    help.Text=wipe.show18?get(wipe.review18,"note"):instructions;
    wipe.Invalidate();
   };
   toggle.CheckedChanged+=(s,e)=>refresh18();
   Action<string> change=path=>{
    if(!File.Exists(path)){title.Text="请选择另一张图作为对照";return;}
    try{
     Bitmap next;
     if(Path.GetExtension(path).Equals(".webp",StringComparison.OrdinalIgnoreCase)){
      byte[] bytes=Convert.FromBase64String(analyze(path,false,true));
      using(var ms=new MemoryStream(bytes))using(var src=Image.FromStream(ms))next=new Bitmap(src);
     }else next=load16(path);
     if(wipe.Before!=null)wipe.Before.Dispose();
     wipe.Before=next;wipe.swapped=false;wipe.Reset16();
     wipe.review18=inspectAlignment18(path,file);
     toggle.Enabled=wipe.review18!=null;toggle.Checked=toggle.Enabled;refresh18();
     title.Text="左  "+Path.GetFileName(path)+"   /   右  "+Path.GetFileName(file);
     tip.SetToolTip(title,path+Environment.NewLine+file);
    }catch(Exception ex){help.Text="无法载入对照图 · "+ex.Message;}
   };
   wipe.DoubleClick+=(s,e)=>wipe.Reset16();
   btn(bar,"更换对照",()=>{using(var d=new OpenFileDialog{Filter="对照图|*.png;*.jpg;*.jpeg;*.bmp;*.webp"})if(d.ShowDialog(w)==DialogResult.OK)change(d.FileName);});
   btn(bar,"交换左右",()=>{if(wipe.Before!=null){wipe.swapped=!wipe.swapped;wipe.Invalidate();title.Text=wipe.swapped?"左侧为候选图    /    右侧为对照图":"左侧为对照图    /    右侧为候选图";}});
   btn(bar,"原像素",()=>{wipe.Pixel48();help.Text="原像素 · 黑色底，右键平移，双击复位";});
   btn(bar,"复位",()=>wipe.Reset16(),true);
   w.Shown+=(s,e)=>{
    change(reference);
    if(test){
     wipe.ChangeZoom(2,new Point(wipe.Width/3,wipe.Height/2));
     using(var bm=new Bitmap(w.ClientSize.Width,w.ClientSize.Height)){page.DrawToBitmap(bm,page.ClientRectangle);bm.Save("preview-wipe16.png");}
     w.Close();
    }
   };
   if(test){w.Opacity=0;w.ShowInTaskbar=false;}
   try{w.ShowDialog(parent);}finally{if(wipe.Before!=null)wipe.Before.Dispose();wipe.Before=null;wipe.After=null;}
  }
 }
}

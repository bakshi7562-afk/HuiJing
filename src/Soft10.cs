using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Linq;
using System.Collections.Generic;
partial class Studio{
 static Color tone(int n){return Color.FromArgb(n,n,n);}
 static Color mint=Color.FromArgb(142,224,198),slate=Color.FromArgb(37,63,55),subtle=tone(171);
 static void pill(Graphics g,Rectangle rect,int r,Color c,Color border){
  if(rect.Width<3||rect.Height<3)return;
  var d=Math.Max(1,Math.Min(r*2,Math.Min(rect.Width-2,rect.Height-2)));
  int x=rect.Left,y=rect.Top,b=rect.Bottom-1,z=rect.Right-1;
  g.SmoothingMode=SmoothingMode.AntiAlias;
  using(var p=new GraphicsPath()){
   p.AddArc(x,y,d,d,180,90);p.AddArc(z-d,y,d,d,270,90);p.AddArc(z-d,b-d,d,d,0,90);p.AddArc(x,b-d,d,d,90,90);p.CloseFigure();
   using(var brush=new SolidBrush(c))g.FillPath(brush,p);
   if(border.A>0)using(var pen=new Pen(border))g.DrawPath(pen,p);
  }
 }
 [DllImport("dwmapi.dll")]static extern int DwmSetWindowAttribute(IntPtr h,int a,ref int val,int len);
 [DllImport("uxtheme.dll",CharSet=CharSet.Unicode)]static extern int SetWindowTheme(IntPtr h,string a,string b);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern IntPtr SendMessage(IntPtr h,int m,IntPtr w,string s);
 static void dark(Control c){
  c.HandleCreated+=(o,e)=>{try{if(c is Form){int n=1;DwmSetWindowAttribute(c.Handle,20,ref n,4);n=2;DwmSetWindowAttribute(c.Handle,33,ref n,4);}else SetWindowTheme(c.Handle,"DarkMode_Explorer",null);}catch{}};
 }
 class PromptField:TextBox{
 public string Hint="";
 protected override void WndProc(ref Message m){
  base.WndProc(ref m);
  if((m.Msg==15||m.Msg==791||m.Msg==792)&&TextLength==0&&!Focused&&Hint!=""&&ClientSize.Width>1){
   using(var g=(m.Msg==791||m.Msg==792)&&m.WParam!=IntPtr.Zero?Graphics.FromHdc(m.WParam):CreateGraphics()){
    ink(g,Hint,Font,tone(166),new Rectangle(0,0,ClientSize.Width,Font.Height+px(2)),false);
   }
  }
 }
}
static void cue(TextBox b,string text){((PromptField)b).Hint=text;b.Invalidate();}
 class Bubble:Panel{
  public Color fill=tone(45);public int radius=14;
  public Bubble(){DoubleBuffered=true;}
  protected override void OnPaint(PaintEventArgs e){e.Graphics.Clear(Parent.BackColor);pill(e.Graphics,ClientRectangle,px(radius),fill,ContainsFocus?tone(110):tone(63));}
 }
 class Tile:Button{
  public int style;public string glyph="";
  bool hot,down;
  public Tile(){DoubleBuffered=true;}
  protected override void OnMouseEnter(EventArgs e){hot=true;Invalidate();base.OnMouseEnter(e);}
  protected override void OnMouseLeave(EventArgs e){hot=down=false;Invalidate();base.OnMouseLeave(e);}
  protected override void OnMouseDown(MouseEventArgs e){down=true;Invalidate();base.OnMouseDown(e);}
  protected override void OnMouseUp(MouseEventArgs e){down=false;Invalidate();base.OnMouseUp(e);}
  protected override void OnPaint(PaintEventArgs e){
   Graphics g=e.Graphics;Color surface=Parent==null?tone(32):Parent.BackColor;g.Clear(surface);
   bool pick=BackColor==slate,isWord=Tag is string,white=style==2,ghost=style==1||style==3;
   Color c=white?tone(hot?222:242):pick?(hot?Color.FromArgb(45,79,68):slate):hot?tone(58):ghost?surface:BackColor;
   Color fg=!Enabled?tone(128):white?tone(28):pick?mint:style==3&&!hot?subtle:ForeColor;
   if(down)c=white?tone(196):tone(68);
   pill(g,ClientRectangle,px(isWord?15:style==4?10:18),c,Focused&&ShowFocusCues?mint:pick?Color.FromArgb(61,111,94):isWord?tone(59):Color.Transparent);
   if(isWord){
    var r=ClientRectangle;r.X=px(13);r.Width-=px(20);r.Height=(int)(Height*.54);r.Y=px(3);
    ink(g,Text.Replace("✓ ",""),Font,fg,r,false);
    if(pick)ink(g,"✓",Font,mint,new Rectangle(Width-px(27),px(3),px(23),r.Height),true);
    r.Y=r.Height-px(3);r.Height=Height-r.Y-px(4);
    using(var f=new Font("Segoe UI",9.3f))ink(g,(string)Tag,f,pick?Color.FromArgb(183,215,205):subtle,r,false);
    return;
   }
   var a=ClientRectangle;
   if(glyph!=""){
    int offset=style==1?px(11):Math.Max(px(4),(Width-(int)g.MeasureString(Text,Font).Width-px(22))/2);
    icon(g,glyph,fg,new Rectangle(offset,0,px(20),Height));
    a.X=offset+px(26);a.Width-=a.X;
   }
   ink(g,Text,Font,fg,a,glyph=="");
  }
 }
 static void icon(Graphics g,string code,Color fg,Rectangle r){using(var f=new Font("Segoe MDL2 Assets",11))ink(g,code,f,fg,r,true);}
 Tile action8(Control p,string text,string glyph,Action a,int style=0){
  var t=(Tile)btn(p,text,a);t.style=style;t.glyph=glyph;return t;
 }
 class Brand:Control{
  protected override void OnPaint(PaintEventArgs e){
   Graphics g=e.Graphics;g.Clear(Parent.BackColor);
   int x=px(8),y=(Height-px(34))/2;
   pill(g,new Rectangle(x,y,px(34),px(34)),px(11),mint,Color.Transparent);
   using(var p=new Pen(tone(26),px(2))){p.LineJoin=LineJoin.Round;p.StartCap=p.EndCap=LineCap.Round;
    g.DrawLines(p,new[]{new Point(x+px(6),y+px(24)),new Point(x+px(13),y+px(14)),new Point(x+px(17),y+px(20)),new Point(x+px(21),y+px(16)),new Point(x+px(28),y+px(24))});}
   using(var b=new SolidBrush(tone(26)))g.FillEllipse(b,x+px(19),y+px(8),px(5),px(5));
   using(var f=new Font(Font.FontFamily,15,FontStyle.Bold))ink(g,"绘境",f,tone(240),new Rectangle(px(54),0,px(58),Height),false);
   using(var f=new Font("Segoe UI",9))ink(g,Width<px(156)?"1.0":"1.0.6",f,subtle,new Rectangle(px(109),0,Math.Max(px(45),Width-px(109)),Height),false);
  }
 }
 Label title8(Control parent,string title,float size,bool bold){
  var l=label(parent,title);l.BackColor=parent.BackColor;l.ForeColor=bold?tone(238):subtle;l.Font=new Font(Font.FontFamily,size,bold?FontStyle.Bold:FontStyle.Regular);return l;
 }
 TextBox field8(Control p,bool multi){
  var b=put(p,new Bubble{radius=multi?16:18});b.Margin=new Padding(px(4),px(2),px(4),px(2));b.BackColor=b.fill;
  var t=put(b,new PromptField{Multiline=multi,BorderStyle=BorderStyle.None,ScrollBars=multi?ScrollBars.Vertical:ScrollBars.None});
  b.Click+=(o,e)=>t.Focus();t.BackColor=b.fill;t.ForeColor=tone(233);t.GotFocus+=(o,e)=>b.Invalidate();t.LostFocus+=(o,e)=>b.Invalidate();
  Action layout=()=>{int pad=multi?Math.Min(px(12),Math.Max(2,(b.Height-t.Font.Height)/4)):Math.Max(0,(b.Height-t.PreferredHeight)/2);b.Padding=new Padding(px(13),pad,px(11),multi?pad:0);};
  b.SizeChanged+=(o,e)=>layout();layout();return t;
 }
 static string[] icons8={"\uE77B","\uE8D4","\uE890","\uE719","\uEB9F","\uE768","\uE76E","\uE787","\uE706","\uE722","\uE790","\uE753","\uE71C","\uE7C3","\uE711","\uE7B8"};
 void autoWords(){
  if(words==null||words.ClientSize.Width<px(100))return;
  int space=words.ClientSize.Width-words.Padding.Horizontal-SystemInformation.VerticalScrollBarWidth;
  int cols=Math.Max(1,space/px(151)),size=space/cols-px(9);
  words.SuspendLayout();foreach(Control item in words.Controls)if(item.Width!=size)item.Width=size;words.ResumeLayout();
 }
 bool previewing;
void empty8(Control p,string s){
 var l=label(p,s);l.Dock=DockStyle.None;l.ForeColor=subtle;l.Size=new Size(px(315),px(32));
}
void fitSuggestions(){
 if(recs!=null)foreach(Control c in recs.Controls)c.Width=Math.Max(px(78),recs.Width-SystemInformation.VerticalScrollBarWidth-px(8));
}
void snapshot8(){previewing=true;
  Shown+=(o,e)=>BeginInvoke(new Action(()=>{
   try{
    selected.AddRange(new[]{"城市夜景","月光","微风","长发","回眸"});foreach(int n in new[]{1510,1100,920}){
     Size=new Size(px(n),px(n==1510?950:n==1100?735:650));PerformLayout();render();Update();
     using(var bmp=new Bitmap(ClientSize.Width,ClientSize.Height)){Controls[0].DrawToBitmap(bmp,new Rectangle(Point.Empty,ClientSize));bmp.Save("preview"+n+".png",System.Drawing.Imaging.ImageFormat.Png);}
     selected.Clear();if(n==1510){category="人物";menu.SelectedItem=category;}else{menu.SelectedItem="场景";selected.AddRange(new[]{"咖啡馆","窗边","浅笑","日系动漫"});}
    }
   var passes=new List<string>();
    Action<bool,string> check=(success,s)=>passes.Add((success?"PASS ":"FAIL ")+s);
    selected.Clear();menu.SelectedItem="场景";search.Text="咖啡馆";render();
    var coffee=words.Controls.OfType<Button>().FirstOrDefault(x=>x.Text=="咖啡馆");
    check(coffee!=null,"search");
    if(coffee!=null)coffee.PerformClick();
    check(positive().Contains("cafe")&&selected.Count==1,"select");
    check(recs.Controls.Count>0&&selected.Count==1,"suggest only");
    if(chips.Controls.OfType<Button>().Any())chips.Controls.OfType<Button>().First().PerformClick();
    check(selected.Count==0,"remove");
    custom.Text="blue sky";check(positive().Contains("blue sky"),"custom");custom.Clear();search.Clear();
    check(menu.Items.Count==48&&menu.Items.Cast<string>().All(c=>counts6[c]>0)&&counts6.Values.Sum()==5000+extra8.Count+mine7.Count,"categories");
    File.WriteAllLines("ui-check.log",passes);
    
Size=new Size(px(1510),px(950));
    foreach(string page in new[]{"draw","ref","engine","settings13","queue13","learn13"}){
     using(var timer=new Timer{Interval=320}){
      timer.Tick+=(o1,e1)=>{
       foreach(Form dialog in Application.OpenForms.Cast<Form>().Where(f=>f!=this).ToArray()){
        timer.Stop();dialog.Opacity=0;
        using(var bmp=new Bitmap(dialog.ClientSize.Width,dialog.ClientSize.Height)){dialog.Controls[0].DrawToBitmap(bmp,new Rectangle(Point.Empty,dialog.ClientSize));bmp.Save("preview"+page+".png",System.Drawing.Imaging.ImageFormat.Png);}
        dialog.Close();break;
       }
      };
      timer.Start();if(page=="draw")drawing7(false);else if(page=="ref")reference(null);else if(page=="queue13")queue10(this);else if(page=="settings13")settings10();else if(page=="learn13")manage12(this);else framing();
     }
    }
   }finally{Close();}
  }));
 }
}



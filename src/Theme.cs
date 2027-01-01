using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Diagnostics;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using System.Text;

using System.Drawing.Drawing2D;


static class SmoothText {
    [UnmanagedFunctionPointer(CallingConvention.StdCall,CharSet=CharSet.Unicode)]
    delegate int Painter(IntPtr dc,string text,int length,string family,float size,int bold,int color,int x,int y,int w,int h,int align,int wrap,int trim);
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode)]
    static extern IntPtr LoadLibraryEx(string path,IntPtr file,uint flags);
    [DllImport("kernel32.dll",ExactSpelling=true,CharSet=CharSet.Ansi)]
    static extern IntPtr GetProcAddress(IntPtr module,string name);
    static readonly Painter PaintText=LoadPainter();
    internal static bool Available=>PaintText!=null;
    static Painter LoadPainter(){
        try{
            if(!Environment.Is64BitProcess)return null;
            byte[] bytes;
            using(var input=typeof(SmoothText).Assembly.GetManifestResourceStream("PrimarySwap.Renderer"))
            using(var copy=new MemoryStream()){
                if(input==null)return null;
                input.CopyTo(copy);bytes=copy.ToArray();
            }
            string hash;
            using(var sha=System.Security.Cryptography.SHA256.Create())hash=BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","");
#if UI_TEST
            var root=Application.StartupPath;
#else
            var root=Catalog.Root;
#endif
            var dir=Directory.CreateDirectory(Path.Combine(root,"Renderer")).FullName;
            var path=Path.Combine(dir,hash+".dll");
            if(!File.Exists(path)){
                using(var output=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                    output.Write(bytes,0,bytes.Length);
            }
            // Keep the verified file locked against replacement through LoadLibraryEx.
            using(var file=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read))
            using(var reader=new BinaryReader(file)){
                if(file.Length!=bytes.Length||!reader.ReadBytes(bytes.Length).SequenceEqual(bytes))return null;
                var module=LoadLibraryEx(path,IntPtr.Zero,0x800); // LOAD_LIBRARY_SEARCH_SYSTEM32
                if(module==IntPtr.Zero)return null;
                var proc=GetProcAddress(module,"PaintText");
                if(proc==IntPtr.Zero)return null;
                return (Painter)Marshal.GetDelegateForFunctionPointer(proc,typeof(Painter));
            }
        }catch(Exception ex){Debug.WriteLine(ex);return null;}
    }
    internal static int failures;
    static bool missing;
    static bool Write(Graphics g,string text,Font font,Rectangle r,Color color,TextFormatFlags flags){
        if(missing||!Available)return false;
        int align=(flags&TextFormatFlags.HorizontalCenter)!=0?1:(flags&TextFormatFlags.Right)!=0?2:0;
        float size=font.Unit==GraphicsUnit.Pixel?font.Size:font.SizeInPoints*g.DpiY/72;
        var dc=g.GetHdc();
        try{
            if(PaintText(dc,text,text.Length,font.Name,size,font.Bold?1:0,color.ToArgb(),r.X,r.Y,r.Width,r.Height,align,
                (flags&TextFormatFlags.SingleLine)==0?1:0,(flags&TextFormatFlags.EndEllipsis)!=0?1:0)>=0)return true;
        }catch(DllNotFoundException){missing=true;}
        finally{g.ReleaseHdc(dc);}
        failures++;return false;
    }
    public static void DrawText(Graphics g,string text,Font font,Rectangle bounds,Color color,TextFormatFlags flags){
        if(string.IsNullOrEmpty(text)||bounds.Width<=0||bounds.Height<=0)return;
        if(Write(g,text,font,bounds,color,flags))return;
        var old=g.TextRenderingHint;
        try{
            g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            using(var brush=new SolidBrush(color))
            using(var format=new StringFormat()){
                format.LineAlignment=StringAlignment.Center;
                if((flags&TextFormatFlags.HorizontalCenter)!=0)format.Alignment=StringAlignment.Center;
                else if((flags&TextFormatFlags.Right)!=0)format.Alignment=StringAlignment.Far;
                if((flags&TextFormatFlags.SingleLine)!=0)format.FormatFlags|=StringFormatFlags.NoWrap;
                if((flags&TextFormatFlags.EndEllipsis)!=0)format.Trimming=StringTrimming.EllipsisCharacter;
                g.DrawString(text,font,brush,bounds,format);
            }
        }finally{g.TextRenderingHint=old;}
    }
}

class SmoothLabel:Label {
    public SmoothLabel(){UseCompatibleTextRendering=true;}
    protected override void OnPaint(PaintEventArgs e){
        var r=ClientRectangle;
        int pad=(int)Math.Round(Font.Size/6);
        r.Inflate(-pad,0);
        var flags=TextFormatFlags.EndEllipsis;
        if(TextAlign==ContentAlignment.MiddleCenter)flags|=TextFormatFlags.HorizontalCenter;
        if(TextAlign==ContentAlignment.MiddleRight)flags|=TextFormatFlags.Right;
        if(r.Height<Font.Height*1.7)flags|=TextFormatFlags.SingleLine;
        SmoothText.DrawText(e.Graphics,Text,Font,r,Enabled?ForeColor:Skin.Muted,flags);
    }
}
class SmoothCheckBox:CheckBox {
    public SmoothCheckBox(){DoubleBuffered=true;}
    protected override void OnPaint(PaintEventArgs e){
        var g=e.Graphics;
        g.Clear(BackColor);
        var state=Checked?(Enabled?System.Windows.Forms.VisualStyles.CheckBoxState.CheckedNormal:System.Windows.Forms.VisualStyles.CheckBoxState.CheckedDisabled):
            (Enabled?System.Windows.Forms.VisualStyles.CheckBoxState.UncheckedNormal:System.Windows.Forms.VisualStyles.CheckBoxState.UncheckedDisabled);
        var size=CheckBoxRenderer.GetGlyphSize(g,state);
        CheckBoxRenderer.DrawCheckBox(g,new Point(0,(Height-size.Height)/2),state);
        int left=size.Width+5;
        SmoothText.DrawText(g,Text,Font,new Rectangle(left,0,Width-left,Height),Enabled?ForeColor:Skin.Muted,TextFormatFlags.SingleLine);
        if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(g,ClientRectangle);
    }
}

static class Skin {
    public static string[] Names{get{return new string[]{Lang.T("ライト"),Lang.T("ダーク"),Lang.T("ミント"),Lang.T("サクラ"),Lang.T("トワイライト")};}}
    static string[] colors={
        "F1F4FA FFFFFF 172441 546681 3059DA 4E76EE 3348CB E9EFFF D7DFEE E7EDF7",
        "101520 1B2333 F1F5FF B2BFD5 94B7FF 426FE3 384DBF 263D62 394760 28354A",
        "ECF6F4 FFFFFF 113D3A 496D6B 00766F 00887D 006882 DAF4ED C7E2DD E1F0EF",
        "FCF2F6 FFFFFF 492739 80596A AE3266 D84276 A43777 FCE4EE EED5E1 F6E7EF",
        "19162A 26213D F6F1FF C4BBD9 C5A7FF 8553DC 6042BE 443365 4B416A 37304E"
    };
    public static int Index;
    public static bool Dark{get{return Index==1||Index==4;}}
    public static Color Bg,Card,Ink,Muted,Accent,First,Last,Tint,Edge,Screen;
    static Skin(){Set(0);}
    static string FileName{get{return Path.Combine(Catalog.Root,"theme.txt");}}
    public static void Load(){
        int n=0;
        if(File.Exists(FileName))int.TryParse(File.ReadAllText(FileName),out n);
        Set(n>=0&&n<Names.Length?n:0);
    }
    public static void Save(int n){
        Directory.CreateDirectory(Catalog.Root);
        File.WriteAllText(FileName,n.ToString());Set(n);
    }
    public static void Set(int n){
        Index=n;var c=colors[n].Split(' ').Select(x=>ColorTranslator.FromHtml("#"+x)).ToArray();
        Bg=c[0];Card=c[1];Ink=c[2];Muted=c[3];Accent=c[4];First=c[5];Last=c[6];Tint=c[7];Edge=c[8];Screen=c[9];
    }
    public static GraphicsPath Round(RectangleF r,float radius){
        float d=Math.Max(1,Math.Min(radius*2,Math.Min(r.Width,r.Height)));
        var p=new GraphicsPath();
        p.AddArc(r.Left,r.Top,d,d,180,90);p.AddArc(r.Right-d,r.Top,d,d,270,90);
        p.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);p.AddArc(r.Left,r.Bottom-d,d,d,90,90);p.CloseFigure();return p;
    }
    public static void Box(Graphics g,Rectangle r,float radius,Color fill,Color edge,bool gradient=false){
        if(r.Width<2||r.Height<2)return;
        g.SmoothingMode=SmoothingMode.AntiAlias;
        using(var path=Round(new RectangleF(r.X+.5f,r.Y+.5f,r.Width-1.2f,r.Height-1.2f),radius)){
            using(Brush b=gradient?(Brush)new LinearGradientBrush(r,First,Last,38f):new SolidBrush(fill))g.FillPath(b,path);
            if(edge.A!=0)using(var pen=new Pen(edge))g.DrawPath(pen,path);
        }
    }
    public static void Mark(Graphics g,int size){
        var st=g.Save();
        g.SmoothingMode=SmoothingMode.AntiAlias;
        g.PixelOffsetMode=PixelOffsetMode.Half;
        g.ScaleTransform(size/100f,size/100f);
        using(var bg=Round(new RectangleF(0,0,100,100),23))
        using(var fill=new LinearGradientBrush(new Point(0,0),new Point(85,100),
            Color.FromArgb(121,57,239),Color.FromArgb(33,59,198)))g.FillPath(fill,bg);
        using(var p=new GraphicsPath()){
            p.AddLine(22,85,22,16);
            p.AddLine(22,16,55,16);
            p.AddArc(28,16,54,54,-90,180);
            p.AddLines(new Point[]{new Point(51,70),new Point(51,79),new Point(33,62),new Point(51,45),new Point(51,54),new Point(55,54)});
            p.AddArc(44,32,22,22,90,-180);
            p.AddLines(new Point[]{new Point(38,32),new Point(38,45),new Point(22,60)});
            p.CloseFigure();
            g.FillPath(Brushes.White,p);
        }
        using(var accent=new SolidBrush(Color.FromArgb(111,244,255)))
            g.FillPolygon(accent,new Point[]{new Point(22,85),new Point(22,61),new Point(38,76),new Point(38,85)});
        g.Restore(st);
    }
}
class Surface:Panel{
    public bool Logo,Header;
    public Surface(){DoubleBuffered=true;}
    protected override void OnPaint(PaintEventArgs e){
        var g=e.Graphics;
        if(Logo){g.Clear(Skin.Card);Skin.Mark(g,Height);}
        else if(Header){g.Clear(Skin.Card);using(var p=new Pen(Skin.Edge))g.DrawLine(p,0,Height-1,Width,Height-1);}
        else{g.Clear(Skin.Bg);Skin.Box(g,ClientRectangle,Font.Size, Skin.Card,Skin.Edge);}
    }
}
class ActionButton:Button{
    public bool Primary,OnCard,Destructive,Themed;
    bool over,down;
    public ActionButton(){DoubleBuffered=true;UseVisualStyleBackColor=false;}
    protected override void OnMouseEnter(EventArgs e){over=true;Invalidate();base.OnMouseEnter(e);}
    protected override void OnMouseLeave(EventArgs e){over=down=false;Invalidate();base.OnMouseLeave(e);}
    protected override void OnMouseDown(MouseEventArgs e){down=true;Invalidate();base.OnMouseDown(e);}
    protected override void OnMouseUp(MouseEventArgs e){down=false;Invalidate();base.OnMouseUp(e);}
    protected override void OnPaint(PaintEventArgs e){
        var g=e.Graphics;g.Clear(OnCard?Skin.Card:Skin.Bg);float k=Height/38f;
        Skin.Box(g,ClientRectangle,9*k,Enabled?(over?Skin.Tint:Skin.Card):Skin.Screen,Primary?Color.Transparent:over?Skin.Accent:Skin.Edge,Primary&&Enabled);
        if(down||Primary&&over)Skin.Box(g,ClientRectangle,9*k,Color.FromArgb(down?35:20,down?Color.Black:Color.White),Color.Transparent);
        var rect=ClientRectangle;
        if(Themed){
            int s=(int)(14*k);using(var b=new SolidBrush(Skin.First))g.FillEllipse(b,s,(Height-s)/2,s,s);
            rect.X+=s;rect.Width-=s;
        }
        SmoothText.DrawText(g,Text,Font,rect,!Enabled?Skin.Muted:Primary?Color.White:Destructive?(Skin.Dark?Color.Salmon:Color.Firebrick):Skin.Ink,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine);
        if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(g,Rectangle.Inflate(ClientRectangle,-5,-5));
    }
}
class MenuStyle:ToolStripProfessionalRenderer{
    public MenuStyle(){RoundedEdges=false;}
    protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e){e.Graphics.Clear(Skin.Card);}
    protected override void OnRenderImageMargin(ToolStripRenderEventArgs e){}
    protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e){using(var p=new Pen(Skin.Edge))e.Graphics.DrawRectangle(p,0,0,e.ToolStrip.Width-1,e.ToolStrip.Height-1);}
    protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e){
        using(var b=new SolidBrush(e.Item.Selected?Skin.Tint:Skin.Card))e.Graphics.FillRectangle(b,new Rectangle(Point.Empty,e.Item.Size));
    }
    protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e){SmoothText.DrawText(e.Graphics,e.Text,e.TextFont,e.TextRectangle,e.Item.Selected?Skin.Accent:Skin.Ink,e.TextFormat|TextFormatFlags.SingleLine);}
}
class LoginSwitch:CheckBox{
    public LoginSwitch(){DoubleBuffered=true;}
    protected override void OnPaint(PaintEventArgs e){
        var g=e.Graphics;g.Clear(Skin.Bg);
        int h=(int)(Height*.56),y=(Height-h)/2,w=(int)(h*1.82),pad=Math.Max(2,h/8);
        Skin.Box(g,new Rectangle(0,y,w,h),h/2,Checked?Skin.First:Skin.Muted,Color.Transparent,Checked);
        g.FillEllipse(Brushes.White,Checked?w-h+pad:pad,y+pad,h-2*pad,h-2*pad);
        SmoothText.DrawText(g,Text,Font,new Rectangle(w+Height/5,0,Width-w-Height/5,Height),Skin.Ink,TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine);
        if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(g,ClientRectangle);
    }
}


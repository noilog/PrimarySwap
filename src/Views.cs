using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Diagnostics;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using System.Text;

class View:Form{
    protected static Color ink{get{return Skin.Ink;}} protected static Color muted{get{return Skin.Muted;}} protected static Color blue{get{return Skin.Accent;}} protected static Color white{get{return Skin.Card;}}
    // Native owner-draw ListBox sends separate notifications for the two rows.
    // Composite each one off screen, including its background, before presenting it.
    protected void PaintRow(object sender,DrawItemEventArgs e,DrawItemEventHandler paint){
        if(e.Index<0||e.Bounds.Width<1||e.Bounds.Height<1)return;
        using(var image=new Bitmap(e.Bounds.Width,e.Bounds.Height,System.Drawing.Imaging.PixelFormat.Format32bppRgb)){
            using(var g=Graphics.FromImage(image)){
                g.Clear(Skin.Card);
                var row=new DrawItemEventArgs(g,e.Font,new Rectangle(Point.Empty,e.Bounds.Size),e.Index,e.State,e.ForeColor,e.BackColor);
                paint(sender,row);
            }
            e.Graphics.DrawImageUnscaled(image,e.Bounds.Location);
        }
    }
    public float scale=1;
    protected int P(int x){return (int)Math.Round(x*scale);}
    int width,height;
    Dictionary<Control,Rectangle> rects=new Dictionary<Control,Rectangle>();
    Dictionary<Control,Font> fonts=new Dictionary<Control,Font>();
    protected View(int w,int h,string title){
        width=w;height=h;Text=title;AutoScaleMode=AutoScaleMode.None;
        BackColor=Skin.Bg;ForeColor=ink;FormBorderStyle=FormBorderStyle.FixedSingle;
        StartPosition=FormStartPosition.CenterParent;MaximizeBox=false;MinimizeBox=false;AutoScroll=true;
        DoubleBuffered=true;Icon=AppIcon;ClientSize=new Size(w,h);
    }
    static readonly Icon AppIcon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr handle,int attr,ref int val,int size);
    protected void DarkBar(){
        if(!IsHandleCreated)return;int n=Skin.Dark?1:0;DwmSetWindowAttribute(Handle,20,ref n,4);
    }
    protected override void OnHandleCreated(EventArgs e){base.OnHandleCreated(e);DarkBar();}
    protected T Put<T>(T c,int x,int y,int w,int h,int size=15,bool bold=false) where T:Control{
        if(c is TextBoxBase||c is NumericUpDown||c is ComboBox||c is ListView){
            c.BackColor=Skin.Card;c.ForeColor=Skin.Ink;
        }
        rects[c]=new Rectangle(x,y,w,h);c.Tag=new Point(size,bold?1:0);Controls.Add(c);c.BringToFront();
        Place(c);return c;
    }
    void Place(Control c){
        var r=rects[c];var info=(Point)c.Tag;
        var f=new Font("Meiryo UI",info.X*scale,info.Y==1?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel);
        if(fonts.ContainsKey(c)&&fonts[c].Equals(f))f.Dispose();
        else{c.Font=f;if(fonts.ContainsKey(c))fonts[c].Dispose();fonts[c]=f;}
        c.Bounds=Rectangle.FromLTRB(P(r.Left),P(r.Top),P(r.Right),P(r.Bottom));
    }
    public virtual void ResizeView(int dpi){
        SuspendLayout();AutoScrollPosition=Point.Empty;scale=dpi/96f;ClientSize=new Size(P(width),P(height));
        foreach(var c in rects.Keys)Place(c);ResumeLayout(true);Invalidate(true);
    }
    [DllImport("user32.dll")]static extern uint GetDpiForWindow(IntPtr hwnd);
    protected override void OnLoad(EventArgs e){ResizeView((int)GetDpiForWindow(Handle));base.OnLoad(e);}
    protected override void WndProc(ref Message m){
        if(m.Msg==0x2e0&&width!=0){
            ResizeView((int)(m.WParam.ToInt64()&65535));
            Location=new Point(Marshal.ReadInt32(m.LParam),Marshal.ReadInt32(m.LParam,4));return;
        }base.WndProc(ref m);
    }
    protected override void Dispose(bool disposing){base.Dispose(disposing);if(disposing&&fonts!=null){foreach(var f in fonts.Values)f.Dispose();fonts.Clear();}}
    protected Label L(string text,int x,int y,int w,int h,int size=15,bool bold=false){
        return Put(new SmoothLabel{Text=text,TextAlign=ContentAlignment.MiddleLeft,AutoEllipsis=true,UseMnemonic=false,BackColor=white},x,y,w,h,size,bold);
    }
    protected Button B(string text,int x,int y,int w,Action action,bool main=false){
        var b=Put(new ActionButton{Primary=main,OnCard=this is PrimarySwap&&y<420,Destructive=text==Lang.T("登録を削除"),Text=text,FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand,BackColor=main?blue:white,ForeColor=main?white:ink},x,y,w,38,14,true);
        b.FlatAppearance.BorderColor=main?blue:Color.FromArgb(162,181,204);
        b.Click+=delegate{Safe(action);};return b;
    }
    protected void Safe(Action action){try{action();}catch(Exception ex){MessageBox.Show(this,ex.Message,"PrimarySwap");}}
    protected string Browse(){
        using(var d=new OpenFileDialog{Title=Lang.T("ゲーム本体を選択"),Filter=Lang.T("ゲーム本体・ショートカット|*.exe;*.lnk"),DereferenceLinks=false})
            return d.ShowDialog(this)==DialogResult.OK?d.FileName:null;
    }
    protected void Drops(Control c,Action<string> open){
        c.AllowDrop=true;
        c.DragEnter+=(s,e)=>{if(e.Data.GetDataPresent(DataFormats.FileDrop))e.Effect=DragDropEffects.Copy;};
        c.DragDrop+=(s,e)=>{var files=e.Data.GetData(DataFormats.FileDrop) as string[];
            if(files!=null&&files.Length==1)Safe(()=>open(files[0]));
            else MessageBox.Show(this,Lang.T("ゲームを1件ずつ追加してください。"));};
    }
}
class Editor:View{
    public Game Result;
    public bool RememberRemoval;
    public Editor(Game g):base(560,354,Lang.T("ゲームの設定")){
        L(Lang.T("ゲーム名"),22,14,500,26,15,true).BackColor=BackColor;
        var name=Put(new TextBox{Text=g.Name,MaxLength=100},22,45,326,32);
        L(Lang.T("ゲーム本体"),22,82,500,26,15,true).BackColor=BackColor;
        var path=Put(new TextBox{ReadOnly=true,Text=g.FileName},22,119,402,30,14);
        B(Lang.T("起動中の名前を取得"),360,39,178,()=>{name.Text=Picker.RunningTitle(path.Text);name.SelectAll();name.Focus();});
        B(Lang.T("参照"),436,112,102,()=>{string s=Browse();if(s!=null)path.Text=Catalog.Resolve(s);});
        L(Lang.T("元のメインモニターに戻すタイミング"),22,164,516,28,15,true).BackColor=BackColor;
        var mode=Put(new ComboBox{FlatStyle=FlatStyle.Flat,DropDownStyle=ComboBoxStyle.DropDownList},22,200,355,32);
        mode.DrawMode=DrawMode.OwnerDrawFixed;
        mode.FontChanged+=delegate{mode.ItemHeight=mode.Font.Height+P(4);};
        mode.ItemHeight=mode.Font.Height+P(4);
        mode.DrawItem+=(s,e)=>{
            if(e.Index<0)return;
            bool highlight=(e.State&DrawItemState.Selected)!=0;
            using(var fill=new SolidBrush(highlight?Skin.Tint:Skin.Card))e.Graphics.FillRectangle(fill,e.Bounds);
            SmoothText.DrawText(e.Graphics,mode.Items[e.Index].ToString(),mode.Font,e.Bounds,Skin.Ink,TextFormatFlags.NoPrefix|TextFormatFlags.SingleLine|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);
        };
        mode.Items.AddRange(new[]{Lang.T("全画面表示を確認したら（推奨）"),Lang.T("切り替えてから指定秒数が経過したら"),Lang.T("ゲームを終了したら")});
        var sec=Put(new NumericUpDown{Minimum=1,Maximum=600,Value=g.Seconds>0?g.Seconds:10},391,200,95,30);
        var unit=L(Lang.T("秒"),493,199,44,30);unit.BackColor=BackColor;
        mode.SelectedIndexChanged+=delegate{unit.Visible=sec.Visible=mode.SelectedIndex==1;};
        mode.SelectedIndex=g.Seconds==0?0:g.Seconds>0?1:2;
        B(Lang.T("登録を削除"),22,286,125,()=>{if(RemovalDialog.Confirm(this,g,out RememberRemoval))DialogResult=DialogResult.Yes;}).ForeColor=Color.Firebrick;
        B(Lang.T("キャンセル"),278,286,122,Close).DialogResult=DialogResult.Cancel;
        AcceptButton=B(Lang.T("保存"),412,286,126,()=>{
            if(String.IsNullOrWhiteSpace(name.Text))throw new Exception(Lang.T("ゲーム名を入力してください。"));
            Result=new Game{Name=name.Text.Trim(),FileName=path.Text,Target=g.Target,Seconds=mode.SelectedIndex==0?0:mode.SelectedIndex==1?(int)sec.Value:-1};
            DialogResult=DialogResult.OK;
        },true);
    }
}











using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Diagnostics;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using System.Text;


class Welcome:Panel{
    public bool DropZone;
    public Welcome(){DoubleBuffered=true;}
    protected override void OnPaint(PaintEventArgs e){
        var g=e.Graphics;g.Clear(Skin.Card);
        float scale=Font.Size/15;
        Func<int,int> p=i=>(int)Math.Round(i*scale);
        var center=TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine;
        var left=TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine;
        using(var bold=new Font("Meiryo UI",16*scale,FontStyle.Bold,GraphicsUnit.Pixel))
        using(var small=new Font("Meiryo UI",14*scale,FontStyle.Regular,GraphicsUnit.Pixel)){
            if(DropZone){
                var r=Rectangle.Inflate(ClientRectangle,-p(2),-p(2));
                Skin.Box(g,r,p(13),Skin.Tint,Color.Transparent);
                using(var border=Skin.Round(r,p(13)))using(var pen=new Pen(Skin.Accent,scale)){
                    pen.DashPattern=new float[]{5,4};g.DrawPath(pen,border);
                }
                var s=g.Save();g.TranslateTransform(Width/2-p(24),p(38));Skin.Mark(g,p(48));g.Restore(s);
                TextRenderer.DrawText(g,Lang.T("ゲームを追加"),bold,new Rectangle(0,p(96),Width,p(26)),Skin.Accent,center);
                TextRenderer.DrawText(g,Lang.T("クリックして選択"),small,new Rectangle(0,p(134),Width,p(24)),Skin.Ink,center);
                TextRenderer.DrawText(g,Lang.T("または .exe / .lnk をドロップ"),small,new Rectangle(0,p(158),Width,p(24)),Skin.Muted,center);
                return;
            }
            string[] steps={Lang.T("起動中のゲームを追加"),Lang.T("配置図からモニターを選択"),Lang.T("次回から普段どおり起動")};
            string[] tips={Lang.T("「＋ 追加」でゲーム本体のウィンドウを選びます。"),Lang.T("ゲームを表示したい画面をクリックすると保存されます。"),Lang.T("ゲームの起動を検出したら、メイン画面を一時的に変更します。")};
            for(int i=0;i<3;i++){
                int y=p(i*65+4);
                var badge=new Rectangle(0,y+p(4),p(33),p(33));
                Skin.Box(g,badge,p(11),Skin.Tint,Color.Transparent);
                TextRenderer.DrawText(g,(i+1).ToString(),bold,badge,Skin.Accent,center);
                TextRenderer.DrawText(g,steps[i],bold,new Rectangle(p(46),y,Width-p(46),p(23)),Skin.Ink,left);
                TextRenderer.DrawText(g,tips[i],small,new Rectangle(p(46),y+p(24),Width-p(46),p(24)),Skin.Muted,left);
            }
        }
    }
}
partial class Picker:View{
    class Row{
        public string Title,Path,Exe;
        public bool Known;
        public Icon Icon;
        public override string ToString(){return Title;}
    }
    readonly List<Row> rows=new List<Row>();
    readonly HashSet<string> known;
    ListBox list;
    TextBox query;
    Button choose;
    Label summary;
    ToolTip tip=new ToolTip();
    public string Result,WindowTitle;
    public Picker(IEnumerable<Game> games):base(694,532,Lang.T("ゲームを追加")){
        known=new HashSet<string>(games.Select(g=>g.FileName),StringComparer.OrdinalIgnoreCase);
        L(Lang.T("起動中のゲームを選択"),24,13,505,38,21,true).BackColor=BackColor;
        B(Lang.T("一覧を更新"),545,16,125,RefreshList);
        var hint=L(Lang.T("ランチャーとゲームの両方がある場合は、プレイ中のゲーム本体を選んでください。"),24,55,648,31,14);
        hint.BackColor=BackColor;hint.ForeColor=Skin.Muted;
        L(Lang.T("検索"),24,93,50,30,15,true).BackColor=BackColor;
        query=Put(new TextBox{AccessibleName=Lang.T("ウィンドウ名または exe 名で検索")},78,94,452,30,16);
        tip.SetToolTip(query,Lang.T("ウィンドウ名または exe 名の一部を入力"));
        summary=L("",535,91,135,32,14);summary.TextAlign=ContentAlignment.MiddleRight;summary.BackColor=BackColor;summary.ForeColor=Skin.Muted;
        list=Put(new ListBox{AccessibleName=Lang.T("起動中のアプリ"),DrawMode=DrawMode.OwnerDrawFixed,ItemHeight=55,IntegralHeight=false,BorderStyle=BorderStyle.None,BackColor=Skin.Card},24,137,646,275,15,true);
        list.DrawItem+=(s,e)=>PaintRow(s,e,DrawRow);
        list.DoubleClick+=delegate{Choose();};
        list.SelectedIndexChanged+=delegate{UpdateChoice();};
        query.TextChanged+=delegate{Filter();};
        query.KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Down&&list.Items.Count>0){list.Focus();if(list.SelectedIndex<0)list.SelectedIndex=0;e.SuppressKeyPress=true;}};
        var files=L(Lang.T("一覧にない場合は .exe や .lnk をドロップするか、ファイルから選べます。"),24,419,646,32,14);
        files.BackColor=BackColor;files.ForeColor=Skin.Muted;
        B(Lang.T("ファイルから選ぶ"),24,467,178,()=>Finish(Browse()));
        CancelButton=B(Lang.T("キャンセル"),386,467,122,Close);((Button)CancelButton).DialogResult=DialogResult.Cancel;
        choose=B(Lang.T("追加"),520,467,150,Choose,true);AcceptButton=choose;UpdateChoice();
        Drops(this,Finish);Drops(list,Finish);Drops(query,Finish);
        Shown+=delegate{Safe(RefreshList);query.Focus();};
    }
    public override void ResizeView(int dpi){base.ResizeView(dpi);list.ItemHeight=P(55);}
    void DrawRow(object sender,DrawItemEventArgs e){
        if(e.Index<0||e.Index>=list.Items.Count)return;
        var row=list.Items[e.Index] as Row;
        var g=e.Graphics;var r=e.Bounds;
        using(var b=new SolidBrush(Skin.Card))g.FillRectangle(b,r);
        var flags=TextFormatFlags.NoPrefix|TextFormatFlags.EndEllipsis|TextFormatFlags.SingleLine|TextFormatFlags.VerticalCenter;
        if(row==null){TextRenderer.DrawText(g,list.Items[e.Index].ToString(),list.Font,r,Skin.Muted,flags|TextFormatFlags.HorizontalCenter);return;}
        bool selected=(e.State & DrawItemState.Selected)!=0;
        if(selected)Skin.Box(g,Rectangle.Inflate(r,-P(5),-P(2)),P(9),Skin.Tint,Skin.Accent);
        int mid=r.Y+r.Height/2;
        g.DrawIcon(row.Icon??SystemIcons.Application,new Rectangle(P(17),mid-P(16),P(32),P(32)));
        int width=r.Width-P(row.Known?166:84);
        TextRenderer.DrawText(g,row.Title,list.Font,new Rectangle(P(61),mid-P(23),width,P(23)),selected?Skin.Accent:Skin.Ink,flags);
        using(var f=new Font("Segoe UI",13*scale,FontStyle.Regular,GraphicsUnit.Pixel))
            TextRenderer.DrawText(g,row.Exe,f,new Rectangle(P(61),mid,width,P(22)),Skin.Muted,flags);
        if(row.Known)TextRenderer.DrawText(g,Lang.T("登録済み"),list.Font,new Rectangle(r.Right-P(96),r.Y,P(85),r.Height),Skin.Muted,flags);
    }
    void UpdateChoice(){
        var row=list.SelectedItem as Row;
        choose.Enabled=row!=null;choose.Text=row!=null&&row.Known?Lang.T("登録内容を表示"):Lang.T("追加");
        tip.SetToolTip(choose,row==null?"":row.Path);
    }
    void Choose(){var row=list.SelectedItem as Row;if(row!=null){WindowTitle=row.Title;Finish(row.Path);}}
    void Finish(string f){if(f!=null){Result=f;DialogResult=DialogResult.OK;}}
    void ClearRows(){list.Items.Clear();foreach(var r in rows)if(r.Icon!=null)r.Icon.Dispose();rows.Clear();}
    protected override void Dispose(bool disposing){if(disposing&&!IsDisposed){ClearRows();tip.Dispose();}base.Dispose(disposing);}
    void AddRow(string title,string path){
        var row=new Row{Title=title,Path=path,Exe=Path.GetFileName(path),Known=known.Contains(path)};
        try{if(!path.StartsWith(@"\\")&&File.Exists(path))row.Icon=Icon.ExtractAssociatedIcon(path);}catch{}
        rows.Add(row);
    }
    void Filter(){
        var old=list.SelectedItem as Row;
        var term=query.Text.Trim();
        list.BeginUpdate();list.Items.Clear();
        foreach(var row in rows.OrderBy(x=>x.Known).ThenBy(x=>x.Title)){
            if(row.Title.IndexOf(term,StringComparison.CurrentCultureIgnoreCase)>=0||row.Exe.IndexOf(term,StringComparison.OrdinalIgnoreCase)>=0)list.Items.Add(row);
        }
        summary.Text=list.Items.Count+Lang.T(" 件を表示");
        if(list.Items.Count==0)list.Items.Add(rows.Count==0?Lang.T("ゲームを起動して「一覧を更新」を押してください。"):Lang.T("一致するアプリがありません。"));
        else if(old!=null&&list.Items.Contains(old))list.SelectedItem=old;
        else if(list.Items.Count==1&&term.Length>0)list.SelectedIndex=0;
        list.EndUpdate();UpdateChoice();
    }
    void RefreshList(){
        ClearRows();EnumerateWindows(AddRow);Filter();
    }
    static void EnumerateWindows(Action<string,string> visit){
        int self=Process.GetCurrentProcess().Id;
        foreach(var p in Process.GetProcesses())using(p){
            try{
                if(p.Id==self||p.MainWindowHandle==IntPtr.Zero)continue;
                string title=p.MainWindowTitle,path=Processes.Image((uint)p.Id);
                if(!String.IsNullOrWhiteSpace(title)&&!String.IsNullOrEmpty(path))visit(title,path);
            }catch(InvalidOperationException){}catch(System.ComponentModel.Win32Exception){}
        }
    }
    public static string RunningTitle(string file){
        var titles=new HashSet<string>(StringComparer.Ordinal);
        EnumerateWindows((title,path)=>{
            if(Catalog.Same(file,path)){
                string clean=Catalog.CleanTitle(title);
                if(clean.Length!=0)titles.Add(clean);
            }
        });
        if(titles.Count==0)throw new Exception(Lang.T("ゲーム本体のウィンドウが見つかりません。ゲームを起動してからお試しください。"));
        if(titles.Count>1)throw new Exception(Lang.T("同じゲームに複数のウィンドウがあります。ゲーム名を手入力してください。"));
        return titles.Single();
    }
}

using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Collections.Generic;

sealed partial class RemovalDialog:View{
    readonly CheckBox skip;
    internal bool Remember {get{return DialogResult==DialogResult.Yes && skip.Checked;}}
    internal RemovalDialog(string name):base(486,254,Lang.T("登録を削除")){
        Put(new Surface(),18,16,450,110);
        L(Lang.T("このゲームを一覧から削除しますか？"),36,26,414,31,17,true);
        var game=L(name,36,58,414,28,16,true);game.ForeColor=Skin.Accent;
        L(Lang.T("ゲーム本体は削除されません。"),36,88,414,27,14).ForeColor=Skin.Muted;
        skip=Put(new SmoothCheckBox{Text=Lang.T("今後この確認を表示しない"),Cursor=Cursors.Hand},25,137,440,34,15);
        var remove=(ActionButton)B(Lang.T("削除"),202,192,115,()=>DialogResult=DialogResult.Yes);
        remove.Destructive=true;
        var cancel=B(Lang.T("キャンセル"),329,192,138,()=>DialogResult=DialogResult.Cancel);
        cancel.DialogResult=DialogResult.Cancel;
        CancelButton=cancel;
        ActiveControl=cancel;
    }
    static string Pref{get{return Path.Combine(Catalog.Root,"skip-remove-confirmation.txt");}}
    internal static bool Disabled{
        get{
            try{return File.Exists(Pref)&&File.ReadAllText(Pref)=="skip";}
            catch(IOException){return false;}
            catch(UnauthorizedAccessException){return false;}
        }
    }
    internal static void SetDisabled(bool value){
        if(!value){if(File.Exists(Pref))File.Delete(Pref);return;}
        Directory.CreateDirectory(Catalog.Root);
        File.WriteAllText(Pref,"skip");
    }
    internal static bool Confirm(IWin32Window parent,Game game,out bool remember){
        remember=false;
        if(Disabled)return true;
        using(var dialog=new RemovalDialog(game.Name)){
            if(dialog.ShowDialog(parent)!=DialogResult.Yes)return false;
            remember=dialog.Remember;
            return true;
        }
    }
    internal static void AddReset(ContextMenuStrip menu){
        var reset=menu.Items.Add(Lang.T("登録削除の確認を再表示"),null,delegate{
            try{SetDisabled(false);}
            catch(Exception e){MessageBox.Show(e.Message,"PrimarySwap");}
        });
        reset.Visible=false;
        menu.Opening+=delegate{reset.Visible=Disabled;};
    }
}
partial class PrimarySwap{
    void DeleteEntry(Game target,bool remember){
        var next=new List<Game>(games);
        int i=next.IndexOf(target);if(i<0)return;
        next.RemoveAt(i);Commit(next,i);
        if(remember)RemovalDialog.SetDisabled(true);
    }
}

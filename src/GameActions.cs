using System;
using System.Drawing;
using System.Windows.Forms;
using System.Collections.Generic;

partial class PrimarySwap {
    ContextMenuStrip actions;
    TextBox nameBox;
    Game renaming;

    void SetupActions(){
        actions=new ContextMenuStrip{Renderer=new MenuStyle(),ShowImageMargin=false};
        var rename=new ToolStripMenuItem(Lang.T("名前を変更")){ShortcutKeyDisplayString="F2"};
        actions.Items.Add(rename);
        rename.Click+=delegate{AfterMenu(()=>StartName(null));};
        actions.Items.Add(Lang.T("ゲームの設定"),null,delegate{AfterMenu(Edit);});
        actions.Items.Add(Lang.T("起動中の名前を取得"),null,delegate{AfterMenu(()=>StartName(Picker.RunningTitle(Current.FileName)));});
        actions.Items.Add(new ToolStripSeparator());
        actions.Items.Add(Lang.T("登録を削除"),null,delegate{AfterMenu(RemoveRegistration);});

        RemovalDialog.AddReset(actions);
        list.MouseWheel+=delegate{FinishName(true);};
        list.MouseDoubleClick+=(s,e)=>{
            if(e.Button==MouseButtons.Left&&SelectRow(e.Location))Safe(()=>StartName(null));
        };
        list.MouseDown+=(s,e)=>{
            if(e.Button==MouseButtons.Right)SelectRow(e.Location);
        };
        list.MouseUp+=(s,e)=>{
            if(e.Button==MouseButtons.Right&&SelectRow(e.Location))ShowActions(e.Location);
        };
        list.KeyDown+=(s,e)=>{
            if(e.KeyData==Keys.F2){
                e.SuppressKeyPress=true;Safe(()=>StartName(null));
            }else if((e.KeyData==(Keys.Shift|Keys.F10)||e.KeyData==Keys.Apps)&&Current!=null){
                e.SuppressKeyPress=true;
                var rect=list.GetItemRectangle(list.SelectedIndex);
                ShowActions(new Point(P(48),rect.Bottom));
            }
        };
    }
    bool SelectRow(Point p){
        if(!list.ClientRectangle.Contains(p))return false;
        int i=list.IndexFromPoint(p);
        if(i<0||i>=list.Items.Count||!list.GetItemRectangle(i).Contains(p))return false;
        list.SelectedIndex=i;
        return true;
    }
    void ShowActions(Point p){
        if(Current==null||watch.Busy)return;
        actions.Font=list.Font;
        foreach(ToolStripItem item in actions.Items)if(!(item is ToolStripSeparator))
            item.Padding=new Padding(P(9),P(6),P(10),P(6));
        actions.Show(list,p);
    }
    // Give keyboard focus back to the form before placing the inline editor.
    void AfterMenu(Action run){
        var target=Current;
        BeginInvoke((Action)delegate{
            if(!resourcesReleased&&target!=null&&Current==target&&!watch.Busy)Safe(run);
        });
    }
    void RemoveRegistration(){
        var target=Current;
        if(target==null||watch.Busy)return;
        bool remember;
        if(RemovalDialog.Confirm(this,target,out remember))DeleteEntry(target,remember);
    }
    void StartName(string proposed){
        if(Current==null||watch.Busy||renaming!=null)return;
        if(nameBox==null){
            nameBox=new TextBox{AccessibleName=Lang.T("ゲーム名"),Visible=false,MaxLength=100,BorderStyle=BorderStyle.FixedSingle};
            Controls.Add(nameBox);
            nameBox.KeyDown+=(sender,e)=>{
                if(e.KeyCode!=Keys.Enter&&e.KeyCode!=Keys.Escape)return;
                e.SuppressKeyPress=true;
                if(e.KeyCode==Keys.Enter&&String.IsNullOrWhiteSpace(nameBox.Text)){
                    note.Text=Lang.T("ゲーム名を入力してください。");return;
                }
                FinishName(e.KeyCode==Keys.Enter);
                list.Focus();
            };
            nameBox.Leave+=delegate{FinishName(true);};
            nameBox.MouseWheel+=delegate{FinishName(true);};
        }
        renaming=Current;
        nameBox.Text=proposed??renaming.Name;
        nameBox.BackColor=Skin.Card;nameBox.ForeColor=Skin.Ink;
        PositionName();
        nameBox.BringToFront();nameBox.Visible=true;
        nameBox.Focus();nameBox.SelectAll();
        note.Text=Lang.T("Enter で保存　Esc でキャンセル");
    }
    void PositionName(){
        if(renaming==null)return;
        int index=games.IndexOf(renaming);if(index<0)return;
        nameBox.Font=list.Font;
        var r=list.GetItemRectangle(index);
        if(r.Top<0||r.Bottom>list.ClientSize.Height){
            list.TopIndex=index;r=list.GetItemRectangle(index);
        }
        int y=Math.Max(0,Math.Min(list.ClientSize.Height-nameBox.Height,r.Top+(r.Height-nameBox.Height)/2));
        nameBox.SetBounds(list.Left+P(52),list.Top+y,list.ClientSize.Width-P(62),nameBox.Height);
    }
    void FinishName(bool save){
        var game=renaming;
        if(game==null||resourcesReleased)return;
        renaming=null;
        string name=Catalog.CleanTitle(nameBox.Text);
        nameBox.Visible=false;
        if(Current==game&&!watch.Busy)SelectGame();
        if(!save||name.Length==0||game.Name==name)return;
        int i=games.IndexOf(game);if(i<0)return;
        Safe(()=>{
            var pending=new List<Game>(games);
            pending[i]=new Game{Name=name,FileName=game.FileName,Target=game.Target,Seconds=game.Seconds};
            Catalog.Save(pending);
            game.Name=name;
            list.Invalidate(list.GetItemRectangle(i));
            if(Current==game){SelectGame();if(!watch.Busy)note.Text=Lang.T("ゲーム名を保存しました。");}
        });
    }
}



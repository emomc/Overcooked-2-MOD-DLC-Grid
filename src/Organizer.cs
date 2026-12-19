using System;
using System.Collections.Generic;
using UnityEngine;

namespace EMC.DlcGrid
{
    internal sealed partial class Browser
    {
        enum Panel { None, Main, Groups, Manage, Create, CreateWithCards, Rename, Delete }
        enum Command {
            Star, Unstar, Hide, Restore, Groups, Add, Remove, Select, SelectAll, ClearSelection, Finish,
            MoveCard, MoveTab, Create, CreateWithCards, Manage, Rename, Delete, SaveName, ConfirmDelete,
            Hidden, Random, Undo, Back
        }
        sealed class Option {
            internal Command Action;
            internal string Title,Group;
            internal bool Enabled;
        }
        const int ShadeHit=1000000,BodyHit=1000001,ReturnHit=1000002,NameHit=1000003,
                  PrevHit=1000004,NextHit=1000005,OptionHit=1000010,OptionsPerPage=12;
        readonly List<Option> options=new List<Option>();
        readonly List<string> marked=new List<string>();
        Panel panel;
        int optionIndex,menuPress,menuHover;
        Vector3 menuMouse;
        Vector2 contextAnchor;
        bool pointerMenu,tabMenu;
        string draft="",nameError="",menuKey,menuGroup;
        bool MenuOpen {get{return panel!=Panel.None;}}
        bool Naming {get{return panel==Panel.Create || panel==Panel.CreateWithCards || panel==Panel.Rename;}}
        bool Batch {get;set;}
        int MarkedCount {get{return marked.Count;}}
        bool Marked(string key){return marked.Contains(key);}
        void Mark(string key){
            if(!Batch || key==null)return;
            if(!marked.Remove(key))marked.Add(key);
            dirty=true;
        }
        void EndBatch(){Batch=false;marked.Clear();dirty=true;}
        void CheckMarked(){
            // A DLC refresh can replace or remove the card while the menu is open.
            for(int i=marked.Count-1;i>=0;i--){
                bool found=false;
                foreach(var item in model.Items)if(item.Key==marked[i]){found=true;break;}
                if(!found)marked.RemoveAt(i);
            }
            if(!MenuOpen)return;
            if(panel==Panel.Create)return;
            if(tabMenu){
                if(!lib.Custom(menuGroup))CloseMenu();
                return;
            }
            if(menuGroup!=model.Filter || (!Batch && menuKey!=Selected) ||
               (Batch && marked.Count==0 && panel!=Panel.Main)){CloseMenu();return;}
            BuildOptions(optionIndex);
        }
        void OpenMenu(){
            pointerMenu=Input.GetMouseButtonDown(1);tabMenu=false;
            contextAnchor=ui.Point(Input.mousePosition);
            menuKey=Selected;menuGroup=model.Filter;
            ShowPanel(Panel.Main);
        }
        void OpenCreate(){
            pointerMenu=tabMenu=false;
            menuKey=null;menuGroup=model.Filter;
            ShowPanel(Panel.Create);
        }
        void OpenGroupMenu(string group){
            pointerMenu=tabMenu=true;
            contextAnchor=ui.Point(Input.mousePosition);
            menuKey=null;menuGroup=group;
            ShowPanel(Panel.Manage);
        }
        void CloseMenu(){
            Focus(false);panel=Panel.None;pointerMenu=tabMenu=false;
            menuPress=menuHover=hover=dir=0;dirty=true;
        }
        void ShowPanel(Panel next){
            Focus(false);panel=next;menuPress=menuHover=dir=0;
            menuMouse=Input.mousePosition;dirty=true;
            if(Naming){
                draft=next==Panel.Rename?lib.Name(menuGroup):"";
                nameError="";Focus(true);selectAll=draft.Length>0;
            }
            BuildOptions(-1);
        }
        void MenuBack(){
            switch(panel){
                case Panel.Main:case Panel.Create:CloseMenu();break;
                case Panel.Manage:if(tabMenu)CloseMenu();else ShowPanel(Panel.Main);break;
                case Panel.CreateWithCards:ShowPanel(Panel.Groups);break;
                case Panel.Rename:case Panel.Delete:ShowPanel(Panel.Manage);break;
                default:ShowPanel(Panel.Main);break;
            }
        }
        void Offer(Command action,string label,bool enabled=true,string group=null){
            if(panel==Panel.Main && !enabled)return;
            options.Add(new Option{Action=action,Title=label,Enabled=enabled,Group=group});
        }
        List<string> Selection(){
            if(Batch)return marked;
            var keys=new List<string>();
            if(menuKey!=null)keys.Add(menuKey);
            return keys;
        }
        int InGroup(string id,List<string> keys){
            var order=lib.Order(id);
            int n=0;
            foreach(string key in keys)if(order.Contains(key))n++;
            return n;
        }
        void BuildOptions(int preferred){
            options.Clear();
            var keys=Selection();
            bool custom=lib.Custom(menuGroup),any=keys.Count>0;
            if(panel==Panel.Main && !Batch){
                bool star=any && lib.Favorite(menuKey),hidden=any && lib.IsHidden(menuKey);
                int count=0;
                foreach(var item in model.Items)if(lib.IsHidden(item.Key))count++;
                Offer(star?Command.Unstar:Command.Star,star?"取消收藏":"收藏卡片",any);
                if(!pointerMenu)Offer(Command.Create,"新建分组");
                Offer(hidden?Command.Restore:Command.Hide,hidden?"恢复显示":"隐藏卡片",any);
                Offer(Command.Groups,"加入分组",any);
                if(custom)Offer(Command.Remove,"移出本组",any);
                Offer(Command.Select,"批量选择",model.Results.Count>0);
                if(!pointerMenu){
                    Offer(Command.MoveCard,"移动卡片",CanMove(false));
                    Offer(Command.MoveTab,"移动当前分类",CanMove(true));
                    if(custom)Offer(Command.Manage,"管理本组");
                }
                Offer(Command.Hidden,menuGroup==Library.Hidden?"返回全部":"查看已隐藏  "+count,count>0 || menuGroup==Library.Hidden);
                Offer(Command.Random,"随机挑一个",model.HasCandidate);
                Offer(Command.Undo,"撤销上一步",lib.CanUndo);
            }else if(panel==Panel.Main){
                int hidden=InGroup(Library.Hidden,keys),stars=InGroup(Library.Favorites,keys);
                Offer(Command.Groups,"加入分组",any);
                Offer(Command.Remove,"移出本组",custom && InGroup(menuGroup,keys)>0);
                Offer(Command.Star,"收藏所选",stars<keys.Count);
                Offer(Command.Unstar,"取消收藏",stars>0);
                Offer(Command.Hide,"隐藏所选",hidden<keys.Count);
                Offer(Command.Restore,"恢复所选",hidden>0);
                Offer(Command.SelectAll,"全选当前结果",model.Results.Count>0);
                Offer(Command.ClearSelection,"清空选择",any);
                Offer(Command.Back,"继续勾选");
                Offer(Command.Finish,"结束多选");
            }else if(panel==Panel.Groups){
                foreach(string id in lib.Tabs)if(lib.Custom(id)){
                    int n=InGroup(id,keys);
                    string suffix=n==0?"":n==keys.Count?"   已加入":"   "+n+"/"+keys.Count;
                    Offer(Command.Add,lib.Name(id)+suffix,n<keys.Count,id);
                }
                Offer(Command.CreateWithCards,"新建并加入");
            }else if(panel==Panel.Manage){
                Offer(Command.Rename,"重命名分组");
                Offer(Command.Delete,"删除分组");
            }else if(panel==Panel.Delete){
                Offer(Command.Back,"取消");
                Offer(Command.ConfirmDelete,"确定删除");
            }else{
                Offer(Command.SaveName,panel==Panel.Rename?"保存":panel==Panel.Create?"创建":"创建并加入");
            }
            optionIndex=Math.Max(0,Math.Min(preferred,options.Count-1));
            if(preferred<0)while(optionIndex<options.Count-1 && !options[optionIndex].Enabled)optionIndex++;
        }
        void SaveName(){
            string name=draft.Trim();
            bool rename=panel==Panel.Rename,withCards=panel==Panel.CreateWithCards;
            if(rename && name==lib.Name(menuGroup)){CloseMenu();return;}
            string id=rename?(lib.Rename(menuGroup,name)?menuGroup:null):
                (withCards?lib.Create(name,Selection()):lib.Create(name));
            if(id==null){
                nameError="请输入 1 到 12 个字，名称不能重复";
                dirty=true;return;
            }
            CloseMenu();
            if(withCards)EndBatch();
            if(!rename && !withCards){
                // An empty source (e.g. an unused Favorites tab) cannot supply
                // a drag. Reveal real cards without opening the new empty tab.
                if(model.Filter==Library.Hidden || model.Results.Count==0){
                    ChangeGroup(Library.All);
                    if(model.Results.Count==0)Query("");
                }
                Changed(true,"把卡片拖到「"+lib.Name(id)+"」即可加入",id);
                createdGroup=id;
            }else Changed(true,(rename?"已重命名为「":"已加入「")+lib.Name(id)+"」",id);
        }
        void ApplyOption(Option choice){
            if(!choice.Enabled)return;
            switch(choice.Action){
                case Command.Back:MenuBack();return;
                case Command.Groups:ShowPanel(Panel.Groups);return;
                case Command.Create:ShowPanel(Panel.Create);return;
                case Command.CreateWithCards:ShowPanel(Panel.CreateWithCards);return;
                case Command.Manage:ShowPanel(Panel.Manage);return;
                case Command.Rename:ShowPanel(Panel.Rename);return;
                case Command.Delete:ShowPanel(Panel.Delete);return;
                case Command.SaveName:SaveName();return;
            }
            CloseMenu();
            switch(choice.Action){
                case Command.Select:Batch=true;return;
                case Command.SelectAll:
                    foreach(int i in model.Results){
                        string key=model.Items[i].Key;
                        if(!Marked(key))marked.Add(key);
                    }
                    return;
                case Command.ClearSelection:marked.Clear();return;
                case Command.Finish:EndBatch();return;
                case Command.MoveCard:StartMove(false);return;
                case Command.MoveTab:StartMove(true);return;
                case Command.Undo:Undo();return;
                case Command.Random:PickRandom();return;
                case Command.Hidden:
                    Query("");ChangeGroup(menuGroup==Library.Hidden?Library.All:Library.Hidden);return;
                case Command.ConfirmDelete:
                    if(model.Filter==menuGroup)ChangeGroup(Library.All);
                    Changed(lib.Delete(menuGroup),"已删除分组，卡片仍保留");return;
            }
            string group,notice;
            bool add;
            switch(choice.Action){
                case Command.Add:group=choice.Group;add=true;notice="已加入「"+lib.Name(group)+"」";break;
                case Command.Remove:group=menuGroup;add=false;notice="已移出「"+lib.Name(group)+"」";break;
                case Command.Star:group=Library.Favorites;add=true;notice="已加入我的收藏";break;
                case Command.Unstar:group=Library.Favorites;add=false;notice="已取消收藏";break;
                case Command.Hide:group=Library.Hidden;add=true;notice="已隐藏，搜索时仍可找到";break;
                case Command.Restore:group=Library.Hidden;add=false;notice="已恢复显示";break;
                default:return;
            }
            // Mutate the selected set together, so undo restores the whole batch.
            bool changed=lib.Members(group,Selection(),add);
            EndBatch();Changed(changed,notice,choice.Action==Command.Add?group:null);
        }
        void MenuInput(int hit,int direction,bool submit,bool escape){
            bool composing=false;
            if(Naming){
                if(!editing)Focus(true);
                string value=EditText(draft,24,out composing);
                if(value!=draft){draft=value;nameError="";optionIndex=0;dirty=true;}
                // WASD and space are regular text in a group name.
                direction=0;
                submit=Down(KeyCode.Return)||Down(KeyCode.KeypadEnter)||
                    (submit && !Down(KeyCode.Space) && string.IsNullOrEmpty(Input.inputString));
            }
            if(composing){menuPress=0;return;}
            if(escape || (!Naming && (Down(KeyCode.M)||Down(KeyCode.JoystickButton3)))){
                MenuBack();return;
            }
            var pos=Input.mousePosition;
            bool down=Input.GetMouseButtonDown(0);
            if((pos-menuMouse).sqrMagnitude>1 || down){
                menuMouse=pos;
                if(menuHover!=hit){menuHover=hit;dirty=true;}
                if(hit>=OptionHit && hit-OptionHit<options.Count && optionIndex!=hit-OptionHit){
                    optionIndex=hit-OptionHit;dirty=true;
                }
            }
            if(down)menuPress=hit;
            if(Input.GetMouseButtonUp(0)){
                int old=menuPress;menuPress=0;
                if(old!=hit)return;
                if(hit==ShadeHit || hit==ReturnHit){MenuBack();return;}
                if(hit==NameHit){selectAll=false;optionIndex=0;dirty=true;return;}
                if(hit>=OptionHit && hit-OptionHit<options.Count){ApplyOption(options[hit-OptionHit]);return;}
                if(hit==PrevHit || hit==NextHit)StepOptions(hit==NextHit?OptionsPerPage:-OptionsPerPage);
                return;
            }
            if(down || Input.GetMouseButton(0))return;
            menuPress=0; // Mouse-up can be lost while the window is out of focus.
            if(submit){ApplyOption(options[optionIndex]);return;}
            if(direction!=0)StepOptions(direction);
            else if(options.Count>OptionsPerPage && Input.mouseScrollDelta.y!=0)
                StepOptions(Input.mouseScrollDelta.y<0?OptionsPerPage:-OptionsPerPage);
        }
        void StepOptions(int step){
            if(panel==Panel.Main || panel==Panel.Manage)step=Math.Sign(step);
            int target=optionIndex+step;
            if(Math.Abs(step)==OptionsPerPage){
                if(target<0 || target/OptionsPerPage>(options.Count-1)/OptionsPerPage)return;
                target=Math.Min(target,options.Count-1);
            }else if(target<0 || target>=options.Count){
                // Keep vertical navigation in the same column, including a short final row.
                if(step==2 && target==options.Count && options.Count%2!=0)target--;
                else if(step==2)target=optionIndex%2;
                else if(step==-2)target=(options.Count-1-optionIndex%2)/2*2+optionIndex%2;
                else target=step<0?options.Count-1:0;
            }
            optionIndex=target;dirty=true;menuPress=menuHover=0;
        }
        string MenuTitle(){
            switch(panel){
                case Panel.Groups:return "加入分组";
                case Panel.Manage:return "管理分组";
                case Panel.Create:return "新建分组";
                case Panel.CreateWithCards:return "新建并加入";
                case Panel.Rename:return "重命名分组";
                case Panel.Delete:return "删除分组";
                default:return Batch?"批量操作":"更多操作";
            }
        }
        const float nameWidth=590;
        float NameLeft {get{return panel==Panel.Create?w-edge-nameWidth:(w-nameWidth)*.5f;}}
        float NameTop {get{return panel==Panel.Create?top+206:380;}}
        Vector2 NameCandidate(){
            return new Vector2(Screen.width*.5f+(NameLeft+38-w*.5f)*ui.Scale,
                Screen.height*.5f+(NameTop+83-450)*ui.Scale);
        }
        void Backdrop(string color){
            ui.Paper(null,color,left,top,span,ui.Height);
            ui.Target(ShadeHit,left,top,span,ui.Height);
        }
        void DrawName(){
            float x=NameLeft,y=NameTop;
            float button=panel==Panel.CreateWithCards?168:117;
            float field=nameWidth-button-42;
            Backdrop("0a28463e");
            ui.Paper(null,"164e7266",x+5,y+6,nameWidth,135);
            ui.Paper(null,"f6fcff",x,y,nameWidth,135);
            ui.Target(BodyHit,x,y,nameWidth,135);
            ui.Paper(banner,"e7ac38",x+15,y+19,field,65);
            ui.Paper(banner,White,x+15,y+15,field,65);
            if(selectAll)ui.Paper(null,"80d0f2",x+32,y+26,field-34,40);
            bool empty=draft.Length==0 && composition.Length==0;
            ui.Label(empty?"|  输入分组名称":draft+composition+"|",x+36,y+12,field-42,65,25,
                empty?Ink:Dark,false,TextAnchor.MiddleLeft,14);
            ui.Target(NameHit,x+15,y+15,field,65);
            float bx=x+nameWidth-button-15;
            ui.Paper(banner,"235b80",bx+1,y+19,button,65);
            ui.Paper(banner,menuHover==OptionHit?"24658c":"388bb5",bx,y+15,button,65);
            ui.Label(options[0].Title,bx+5,y+12,button-10,65,24,White,true,Center,16);
            ui.Target(OptionHit,bx,y+15,button,65);
            string help=panel==Panel.Create?"1 到 12 个字":MenuTitle();
            ui.Label(nameError.Length==0?help+"     Enter 确认     Esc 取消":nameError,
                x+23,y+86,nameWidth-46,37,19,nameError.Length==0?Ink:"90312b",false,Center,15);
            if(editing)Input.compositionCursorPos=NameCandidate();
        }
        void DrawActions(){
            // Context actions stay next to the card or tab that was clicked.
            const float width=312,row=46;
            float height=70+options.Count*row;
            float x=pointerMenu?Mathf.Clamp(contextAnchor.x+4,10,w-width-10):(w-width)*.5f;
            float y=pointerMenu?Mathf.Clamp(contextAnchor.y+4,top+12,bottom-height-12):(900-height)*.5f;
            Backdrop(pointerMenu?"0a284624":"0a284664");
            ui.Paper(null,"164e7266",x+5,y+6,width,height);
            ui.Paper(null,"f5fcff",x,y,width,height);
            ui.Target(BodyHit,x,y,width,height);
            string title=panel==Panel.Manage?lib.Name(menuGroup):Batch?"已选择 "+MarkedCount+" 项":
                menuKey==null?lib.Name(menuGroup):model.Items[model.Current].Title;
            ui.Paper(banner,"357aa2",x+5,y+5,width-10,49);
            ui.Label(title,x+21,y+3,width-42,49,23,White,true,Center,14);
            for(int i=0;i<options.Count;i++){
                float by=y+59+i*row;
                bool focus=i==optionIndex;
                if(focus)ui.Paper(banner,"ffe395",x+6,by,width-12,row);
                ui.Label(options[i].Title,x+18,by-1,width-36,row,21,
                    options[i].Action==Command.Delete?"94362d":Dark,focus,Center,15);
                ui.Target(OptionHit+i,x+6,by,width-12,row);
            }
        }
        void DrawMenu(){
            if(Naming){DrawName();return;}
            if(panel==Panel.Main || panel==Panel.Manage){DrawActions();return;}
            int first=optionIndex/OptionsPerPage*OptionsPerPage;
            int count=Math.Min(OptionsPerPage,options.Count-first);
            const float width=780,button=348,row=66;
            // Keep paging controls still even on the last, partially filled page.
            float height=176+row*((Math.Min(OptionsPerPage,options.Count)+1)/2);
            float x=(w-width)*.5f,y=(900-height)*.5f;
            Backdrop("0a2846ac");
            ui.Paper(null,"164e7288",x+8,y+10,width,height);
            ui.Paper(null,"f5fcff",x,y,width,height);
            ui.Paper(background,background?White:"b9e3f8",x+6,y+6,width-12,height-12);
            ui.Target(BodyHit,x,y,width,height);
            ui.Paper(ribbon,ribbon?White:"38a7c6",x-16,y-9,375,103);
            ui.Label(MenuTitle(),x+10,y,310,66,34,White,true,Center);
            ui.Label("返回",x+width-131,y+4,94,64,23,menuHover==ReturnHit?Dark:Ink,true,Right);
            ui.Target(ReturnHit,x+width-135,y+6,120,64);
            if(options.Count>OptionsPerPage){
                ui.Label("上一页",x+378,y+4,93,64,20,first==0?Ink:Dark,false,Center);
                ui.Label((first/OptionsPerPage+1)+" / "+((options.Count-1)/OptionsPerPage+1),x+471,y+4,78,64,20,Dark,true,Center,13);
                ui.Label("下一页",x+549,y+4,93,64,20,first+count==options.Count?Ink:Dark,false,Center);
                if(first>0)ui.Target(PrevHit,x+378,y+4,93,64);
                if(first+count<options.Count)ui.Target(NextHit,x+549,y+4,93,64);
            }
            string caption=panel==Panel.Delete?"删除「"+lib.Name(menuGroup)+"」？卡片和存档都会保留。":
                Batch?"已选择 "+MarkedCount+" 项":model.Items[model.Current].Title;
            ui.Label(caption,x+32,y+84,width-64,54,23,Dark,true,Center,14);
            for(int i=0;i<count;i++){
                int index=first+i;
                var item=options[index];
                bool single=count%2==1 && i==count-1;
                float bx=single?x+(width-button)*.5f:x+35+i%2*362;
                float by=y+143+i/2*row;
                bool focus=index==optionIndex;
                if(focus)ui.Paper(banner,"ffc536",bx-4,by-4,button+8,64);
                ui.Paper(banner,!item.Enabled?"c6d4dcaa":focus?"3487b8":White,bx,by,button,56);
                ui.Label(item.Title,bx+12,by-2,button-24,56,23,!item.Enabled?"64849a":focus?White:
                    item.Action==Command.ConfirmDelete?"94362d":Dark,focus,Center,14);
                ui.Target(OptionHit+index,bx,by,button,56);
            }
        }
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace EMC.DlcGrid
{
    internal sealed partial class Browser
    {
        const int Back=1,Search=2,Clear=3,Reset=4,Previous=5,Next=6,NewGroup=7,UndoButton=8,
            StripLeft=9,StripRight=10,ExitHidden=11,Tab=100,Tile=100000;
        const TextAnchor Center=TextAnchor.MiddleCenter;
        readonly CanvasArt ui=new CanvasArt();
        List<Card> cards;
        bool detail,editing,dirty=true,selectAll;
        int hover;
        string composition="";
        float w,edge,findX,findW;
        internal string Selected {get{return model.Current<0?null:model.Items[model.Current].Key;}}
        internal void Load(List<Card> data){
            ReadPaper();
            string key=Selected;
            cards=data;model.Items.Clear();
            foreach(var card in data)model.Items.Add(card.Info);
            model.Observe();
            model.Layout(Screen.width/(float)Screen.height);
            model.Apply(model.Query,model.Filter,key);
            CheckMarked();revealTab=true;
            foreach(var card in cards){
                if(card.Banner)banner=card.Banner;
                if(card.Frame)frameArt=card.Frame;
            }
            dirty=true;
        }
        Sprite banner,frameArt,background,ribbon;
        const string Heading="可下载内容";
        const string Ink="366e94",Dark="205577",White="ffffff";
        const TextAnchor Right=TextAnchor.MiddleRight;
        float top,bottom,left,span;
        void ReadPaper(){
            foreach(var image in Owner.GetComponentsInChildren<Image>(true)){
                if(!image.sprite || image.GetComponentInParent<DlcSelectButton>())continue;
                if(image.name=="Background")background=image.sprite;
                if(image.name=="HeaderBacker")ribbon=image.sprite;
            }
        }
        void Paint(){
            ui.Begin();w=ui.Width;edge=w*.028f;
            span=ui.ScreenWidth;left=(w-span)*.5f;
            top=(900-ui.Height)*.5f;bottom=900-top;
            model.Layout(Screen.width/(float)Screen.height);
            // Fill even the margins on screens wider than the grid itself.
            ui.Paper(null,"a5d3ed",left,top,span,ui.Height);
            if(background)ui.Paper(background,White,left-span*.01f,top-ui.Height*.154f,span*1.02f,ui.Height*1.376f);
            zones.Clear();
            Header();Grid();Footer();
            if(origin!=0)Preview();
            if(MenuOpen){ui.BlockInput();DrawMenu();}
            ui.End();
            dirty=false;
        }
        void Header(){
            float end=w*.54f;
            ui.Paper(ribbon,ribbon?White:"3aaaca",left-52,top-21,end-left+98,174);
            ui.Label(Heading,edge,top-4,end-edge-22,108,60,White,false,Center,34);
            findW=Mathf.Min(w*.381f,625);findX=w-edge-findW;
            float x=findX;
            bool searching=editing && !MenuOpen;
            string value=model.Query+(searching?composition:"");
            bool empty=value.Length==0;
            ui.Paper(banner,searching?"eda323":"3f7b9cb0",x+2,top+33,findW,76);
            ui.Paper(banner,White,x,top+28,findW,74);
            ui.Target(Search,x,top+28,findW,75);
            if(searching && selectAll && !empty)ui.Paper(null,"74c2e9",x+23,top+45,findW-134,42);
            int limit=(int)((findW-145)/25f);
            if(value.Length>limit)value="…"+value.Substring(value.Length-limit);
            string field=empty && !searching?"搜索附加内容":value+(searching?"|":"");
            ui.Label(field,x+29,top+25,findW-158,74,27,empty && !searching?Ink:Dark,false,TextAnchor.MiddleLeft,15);
            if(!empty){
                ui.Label("清除",x+findW-118,top+25,83,74,22,hover==Clear?Dark:Ink,false,Right);
                ui.Target(Clear,x+findW-118,top+30,109,72);
            }else if(!searching){
                ui.Label("Ctrl + F",x+findW-135,top+25,98,74,21,Ink,false,Right);
            }
            float right=w-edge;
            stripEnd=right-274;
            float y=top+139;
            if(model.Filter==Library.Hidden){
                ui.Paper(banner,"4088af",edge,y,180,57);
                ui.Label("已隐藏",edge,y-3,180,57,26,White,true,Center);
                ui.Label("返回分类",edge+190,y-3,151,57,23,hover==ExitHidden?Dark:Ink,false,Center);
                ui.Target(ExitHidden,edge+190,y,151,57);
            }else{
                int show=Moving && IsTab(origin)?destination-Tab:lib.Tabs.IndexOf(revealGroup??model.Filter);
                strip.Layout(lib,model.Totals,stripEnd-edge,revealTab?show:-1);
                revealTab=false;revealGroup=null;
                x=edge;
                if(strip.Overflow){
                    ArrowAt(StripLeft,x,y,strip.First>0);
                    ArrowAt(StripRight,stripEnd-TabStrip.Arrow,y,strip.End<lib.Tabs.Count);
                    x+=TabStrip.Arrow;
                }
                for(int i=strip.First;i<strip.End;i++){
                    string id=lib.Tabs[i];
                    float len=strip.Widths[i];
                    bool selected=model.Filter==id;
                    bool target=CanAdd(Tab+i) && destination==Tab+i;
                    bool fresh=id==createdGroup && notice.Length!=0 && origin==0;
                    if(selected || hover==Tab+i || target || fresh)
                        ui.Paper(banner,target?"ffcf54":selected?"4088af":fresh?"ffecad":"ffffffbc",x,y,len,57);
                    ui.Label(lib.Name(id)+"  "+model.Totals[id],x+3,y-3,len-6,57,23,selected && !target?White:Dark,selected || target || fresh,Center,15);
                    ZoneAt(Tab+i,x,y,len,57);
                    x+=len+TabStrip.Gap;
                }
            }
            ui.Label("共 "+model.Results.Count+" 项",stripEnd+4,y-3,114,57,22,Ink,false,Center,16);
            ui.Paper(banner,"39749475",right-147,y+4,149,57);
            ui.Paper(banner,hover==NewGroup || panel==Panel.Create?"266b91":"3c86b0",right-149,y,149,57);
            ui.Label("新建分组",right-149,y-3,149,57,24,White,true,Center,17);
            ui.Target(NewGroup,right-149,y,149,57);
        }
        void ArrowAt(int id,float x,float y,bool enabled){
            ui.Label(id==StripLeft?"‹":"›",x,y-6,TabStrip.Arrow,57,39,
                !enabled?"7daac5":hover==id?White:Dark,true,Center);
            if(enabled)ui.Target(id,x,y,TabStrip.Arrow,57);
        }
        void FootAction(int id,string text,float x,float y,float width){
            ui.Label(text,x,y-4,width,76,22,hover==id?"ffde85":White,false,Center,15);
            ui.Target(id,x,y,width,76);
        }
        void Footer(){
            float y=bottom-76;
            ui.Paper(null,"e3f1fa",left,y-5,span,6);
            ui.Paper(null,"346d90",left,y,span,76);
            bool filtered=editing && !MenuOpen || model.Query.Length!=0;
            string line;
            if(Moving)line=(IsTab(origin)?"移动分类":"移动卡片")+"      方向键调整      空格放下      Esc 取消";
            else if(pointerDrag)line=CanAdd(destination)?"松开加入「"+lib.Name(lib.Tabs[destination-Tab])+"」，保留原分组":
                IsTab(origin)?"拖动分类调整顺序      Esc 取消":
                Batch?"拖到分组名上即可加入      Esc 取消":
                model.Query.Length!=0?"可拖入自定义组，清空搜索后可排序":
                model.Filter==Library.Recent?"最近查看按时间排列，可拖入自定义组":"拖动卡片排序或加入自定义组      Esc 取消";
            else if(editing && !MenuOpen)line="Enter   完成搜索       Ctrl + A   全选";
            else if(notice.Length!=0)line=notice;
            else if(Batch)line="已选 "+MarkedCount+" 项      空格   勾选      右键 / M   批量操作";
            else if(filtered)line="空格   确认       Tab   分类       清空搜索后可排序";
            else if(model.Filter==Library.Hidden)line="空格   暂时打开       Delete   恢复       M   批量操作";
            else if(IsTile(hover))line="单击   详情       右键   更多操作       拖到分组名上即可加入";
            else if(IsTab(hover) && lib.Custom(lib.Tabs[hover-Tab]))line="拖动分组调整顺序       右键   重命名或删除";
            else line="WASD   选择       空格   确认       Tab   分类       F   收藏       M   更多操作";
            float x=w-edge;
            if(origin==0){
                x-=163;
                FootAction(Back,filtered?"Esc  清除搜索":Batch?"Esc  结束多选":"Esc   返回",x,y,163);
                if(model.Rows>2){
                    x-=106;
                    if(model.Top+2<model.Rows)FootAction(Next,"下一行",x,y,106);
                    x-=106;
                    if(model.Top>0)FootAction(Previous,"上一行",x,y,106);
                }
                if(!Batch && !editing && lib.CanUndo){
                    x-=152;FootAction(UndoButton,"Ctrl Z   撤销",x,y,152);
                }
            }
            ui.Label(line,edge+5,y-4,x-edge-14,76,22,notice.Length!=0 && origin==0?"ffde85":White,false,TextAnchor.MiddleLeft,14);
        }
        void Preview(){
            foreach(var z in zones){
                if(z.Id==origin){
                    ui.Paper(null,"204d6c54",z.X,z.Y,z.W,z.H);
                }else if(z.Id==destination){
                    if(CanAdd(z.Id))ui.Paper(null,"ffbf2d",z.X,z.Y+z.H-6,z.W,6);
                    else ui.Paper(null,"f5a818",z.X+(placeAfter?z.W:0)-3,z.Y,6,z.H);
                }
            }
            if(!pointerDrag)return;
            Card lifted=IsTile(origin)?cards[model.Results[origin-Tile]]:null;
            string text=lifted==null?lib.Name(lib.Tabs[origin-Tab]):lifted.Info.Title;
            float x=Mathf.Clamp(dragPoint.x+15,4,w-244);
            float y=dragPoint.y+17;
            if(lifted!=null){
                if(y+171>bottom)y=dragPoint.y-181;
                y=Mathf.Clamp(y,top+4,bottom-171);
                ui.Paper(banner,"20557755",x+23,y+4,206,142);
                Face(lifted,x+17,y,206,136,true);
                y+=123;
            }else y=Mathf.Clamp(y,top+4,bottom-54);
            ui.Paper(banner,"235e84fa",x,y,240,48);
            ui.Label(text,x+9,y-2,222,48,22,White,true,Center,14);
        }
        void Grid(){
            int num=model.Results.Count;
            if(model.Items.Count==0){
                ui.Label("正在等待游戏加载附加内容",edge,417,w-edge*2,65,32,Dark,false,Center,19);
                return;
            }
            if(num==0){
                string hint=model.Query.Length!=0?"没有找到匹配的附加内容":
                    model.Filter==Library.Hidden?"没有隐藏的卡片":
                    lib.Custom(model.Filter)?"从「全部」把卡片拖到「"+lib.Name(model.Filter)+"」即可加入":
                    model.Filter==Library.Favorites?"把卡片拖到「我的收藏」，或选中卡片按 F":
                    model.Filter==Library.Recent?"打开过的详情卡会出现在这里":
                    model.Totals[Library.Hidden]>0?"没有可见的卡片，按 M 可查看已隐藏的内容":"此分类暂无内容";
                ui.Label(hint,edge,417,w-edge*2,65,32,Dark,false,Center,19);
                ui.Paper(banner,hover==Reset?"327da7":"4385a8",w*.5f-110,510,220,58);
                ui.Label(AllHidden?"查看已隐藏":"显示全部",w*.5f-110,509,220,58,25,White,false,Center);
                ui.Target(Reset,w*.5f-110,509,220,58);
                return;
            }
            int columns=Math.Min(model.Columns,num);
            float gap=Mathf.Min(w*.010f,17);
            float width=Mathf.Min(num==1?595:num==2?530:num==3?433:num<=columns?370:328,
                (w-edge*2-(columns-1)*gap)/columns);
            for(int i=0;i<model.Visible;i++){
                int index=model.First+i;
                int row=i/columns, col=i%columns;
                int taken=Math.Min(columns,model.Visible-row*columns);
                float x=w*.5f+(col-(taken-1)*.5f)*(width+gap);
                float y=model.Rows>1?322+row*292:475;
                Draw(cards[model.Results[index]],index,x,y,width);
            }
        }
        void Face(Card card,float x,float y,float size,float h,bool selected){
            Sprite frame=card.Frame?card.Frame:frameArt;
            if(selected)ui.Paper(frame,"ffc330",x-6,y-6,size+12,h+12);
            ui.Paper(frame,White,x,y,size,h);
            if(card.Cover){
                if(card.Caption.Length==0){
                    // Add-on art with a printed title normally fills the whole card.
                    ui.Paper(card.Cover,White,x+size*.038f,y+h*.049f,size*.897f,h*.89f);
                }else ui.Paper(card.Cover,White,x,y,size,h);
            }
            if(card.Caption.Length!=0 || !card.Cover){
                var title=card.Caption.Length==0?card.Info.Title:card.Caption;
                ui.Paper(card.Banner?card.Banner:banner,White,x+size*.098f,y+h*.084f,size*.805f,h*.192f);
                if(title=="节庆更新")title=card.Info.Subtitle;
                bool latin=card.TitleFont && IsLatin(title);
                var label=ui.Label(title,x+size*.129f,y+h*(latin?.095f:.079f),size*.741f,h*.151f,
                    Mathf.RoundToInt(h*(latin?.093f:.10f)),Ink,!latin,Center,10);
                if(latin)label.font=card.TitleFont;
            }
        }
        void Draw(Card card,int index,float cx,float cy,float width){
            bool selected=model.Cursor==index;
            float size=selected?width*1.04f:width,h=size*500f/755;
            float x=cx-size*.5f,y=cy-h*.5f;
            Face(card,x,y,size,h,selected);
            float baseline=cy+width*250f/755+5;
            ui.Label(card.Info.Title,cx-width*.5f,baseline,width,45,25,selected?Dark:"2f6487",selected,Center,16);
            string key=card.Info.Key;
            if(Batch || lib.Favorite(key)){
                bool on=!Batch || Marked(key);
                Badge(Batch?(on?"已选":"未选"):"收藏",x+size*.055f,y+h*.68f,74,on?"fac845":"376e95",on?Dark:White);
            }
            if(lib.IsHidden(key))Badge("已隐藏",x+size*.94f-92,y+h*.68f,92,"305472",White);
            float baseY=cy-width*250f/755;
            ZoneAt(Tile+index,cx-width*.5f,baseY,width,baseline+45-baseY);
        }
        void Badge(string text,float x,float y,float width,string paper,string ink){
            ui.Paper(banner,paper,x,y,width,38);
            ui.Label(text,x,y-2,width,38,19,ink,true,Center,14);
        }
        static bool IsLatin(string s){
            foreach(char c in s)if(c>255)return false;
            return true;
        }
    }
}

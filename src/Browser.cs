using System;
using System.IO;
using System.Reflection;
using System.Text;
using HarmonyLib;
using UnityEngine;

namespace EMC.DlcGrid
{
    internal sealed partial class Browser:IDisposable
    {
        internal readonly FrontendDLCMenu Owner;
        internal bool Refresh=true;
        internal SelectSaveDialog Child;
        readonly Library lib;
        readonly Catalog model;
        readonly string configFile;
        readonly System.Random rng=new System.Random();
        int sw,sh,press,dir,frame;
        string previousGroup=Library.All,notice="";
        float noticeUntil;
        bool retrySave;
        DlcSelectButton lastDetail;
        bool blocked,disposed;
        readonly Postcards pages=new Postcards();
        float readyAt,repeatAt,retryCardsAt;
        Vector3 mouse;
        IMECompositionMode previousIme;
        Vector2 previousCandidate;
        Vector2 pad;
        bool confirm,cancel;
        readonly static FieldInfo ok=AccessTools.Field(typeof(T17StandaloneInputModule),"m_SelectButton");
        readonly static FieldInfo back=AccessTools.Field(typeof(T17StandaloneInputModule),"m_CancelButton");
        readonly static MethodInfo axis=AccessTools.Method(typeof(T17StandaloneInputModule),"GetRawMoveVector");
        internal Browser(FrontendDLCMenu menu){
            Owner=menu;
            configFile=Path.Combine(BepInEx.Paths.ConfigPath,"EMC.DlcGrid.layout");
            string error;
            lib=Library.Load(configFile,out error);
            model=new Catalog(lib);
            if(!string.IsNullOrEmpty(error)){
                Debug.LogWarning("[EMC.Grid] "+error);
                Notify("布局读取异常，请检查插件日志");
            }
            readyAt=Time.unscaledTime+.23f;
            mouse=Input.mousePosition;
        }
        bool Save(){
            string error;
            retrySave=!lib.Save(configFile,out error);
            if(retrySave){
                Debug.LogWarning("[EMC.Grid] "+error);
                Notify("未能保存布局，退出页面时会重试");
            }
            return !retrySave;
        }
        void Notify(string message){
            createdGroup=null;notice=message??"";noticeUntil=Time.unscaledTime+2.3f;dirty=true;
        }
        void Changed(bool success,string message,string showGroup=null){
            if(!success){Notify("没有变化");return;}
            int cursor=model.Cursor,firstRow=model.Top;
            string key=Selected;
            model.Observe();
            model.Apply(model.Query,model.Filter,key);
            // Creating or filling a tab should leave the source cards under the mouse.
            if(showGroup!=null && Selected==key){
                model.Top=firstRow;model.Select(model.Cursor);
            }
            if(Selected!=key)model.Select(cursor);
            revealGroup=showGroup;revealTab=true;hover=0;dirty=true;
            if(Save())Notify(message);
        }
        void Undo(){
            EndBatch();
            Changed(lib.Undo(),"已撤销上一步");
        }
        void PickRandom(){
            hover=0;
            if(!model.Pick(rng)){Notify("当前没有可选内容");return;}
            Notify("随机选中   "+model.Items[model.Current].Title);
        }
        internal bool Busy(){
            return !Owner || !Owner.isActiveAndEnabled || !Owner.m_bMenuIsEnabled ||
                Owner.CurrentGamepadUser==null || LoadingScreenFlow.IsLoading ||
                (Child && Child.isActiveAndEnabled && Child.CurrentGamepadUser!=null) ||
                T17DialogBoxManager.HasDialogsForGamer(Owner.CurrentGamepadUser);
        }
        // Consume only the menu's own event stream. Native dialogs and gameplay
        // keep all of their regular handlers and bindings.
        internal bool Take(T17StandaloneInputModule source){
            if(disposed || detail || Busy() || !ui.Root.activeSelf || !Owner.CachedEventSystem ||
                Owner.CachedEventSystem.currentInputModule!=source)return false;
            var submit=ok.GetValue(source) as ILogicalButton;
            var escape=back.GetValue(source) as ILogicalButton;
            if(submit!=null && submit.JustPressed()){confirm=true;submit.ClaimPressEvent();}
            if(escape!=null && escape.JustPressed()){cancel=true;escape.ClaimPressEvent();}
            if(!editing && axis!=null)pad=(Vector2)axis.Invoke(source,null);
            frame=Time.frameCount;
            return true;
        }
        bool ShowDetail(DlcSelectButton current,bool opening){
            bool visible=false;
            try{
                if(!opening && (Refresh || current!=lastDetail))pages.Bind(Owner);
                visible=opening?pages.Open(Owner,current):pages.CheckDetail(current);
            }catch(Exception ex){
                Debug.LogWarning("[EMC.Grid] Could not show postcard. "+ex);
            }
            if(!visible){
                Debug.LogWarning("[EMC.Grid] Returning to list after invalid detail: "+(current?current.name:"missing slot"));
                pages.ReturnToGrid(Owner);
                Refresh=true;readyAt=Time.unscaledTime+.15f;
                Notify("详情暂时无法显示，已返回列表");
                return false;
            }
            detail=true;
            if(ui.Root.activeSelf)ui.Root.SetActive(false);
            if(editing)Focus(false);
            // Do not count failed flips as visits.
            if(current!=lastDetail && cards!=null){
                foreach(var card in cards)if(card.Slot==current){
                    if(lib.Visit(card.Info.Key))Save();
                    break;
                }
            }
            lastDetail=current;
            return true;
        }
        internal void Tick(){
            if(disposed)return;
            if(Busy()){
                CancelGesture();
                if(ui.Root.activeSelf)ui.Root.SetActive(false);
                if(editing)Focus(false);
                blocked=true;return;
            }
            if(blocked){readyAt=Time.unscaledTime+.18f;blocked=false;Refresh=true;}
            var current=pages.Flipped(Owner);
            if(current){
                CancelGesture();
                if(ShowDetail(current,false)){Refresh=false;return;}
            }
            if(detail){
                detail=false;lastDetail=null;Refresh=true;dir=press=hover=0;
                confirm=cancel=false;pad=Vector2.zero;
                readyAt=Time.unscaledTime+.15f;
            }
            if(Refresh || (cards!=null && cards.Count==0 && Time.unscaledTime>=retryCardsAt)){
                CancelGesture();
                var data=Card.Collect(Owner);
                pages.Bind(Owner);
                if(data.Count!=0 || cards==null || cards.Count!=0)Load(data);
                if(data.Count==0)retryCardsAt=Time.unscaledTime+.25f;
                Refresh=false;
            }
            if(sw!=Screen.width || sh!=Screen.height){
                CancelGesture();dirty=true;revealTab=true;sw=Screen.width;sh=Screen.height;
            }
            if(notice.Length!=0 && Time.unscaledTime>=noticeUntil){notice="";dirty=true;}
            if(!Application.isFocused)CancelGesture();
            if(dirty)Paint();
            if(!ui.Root.activeSelf)ui.Root.SetActive(true);
            if(Time.frameCount!=frame){pad=Vector2.zero;confirm=cancel=false;}
            if(Time.unscaledTime>=readyAt && Application.isFocused)InputFrame();
            confirm=cancel=false;pad=Vector2.zero;
            if(!disposed && !detail && dirty)Paint();
        }
        void Focus(bool focus){
            if(focus==editing)return;
            if(focus){
                previousIme=Input.imeCompositionMode;previousCandidate=Input.compositionCursorPos;
                Input.imeCompositionMode=IMECompositionMode.On;
                Input.compositionCursorPos=Naming?NameCandidate():
                    new Vector2((findX+24-w*.5f)*ui.Scale+Screen.width*.5f,103*ui.Scale);
            }else{
                Input.imeCompositionMode=previousIme;Input.compositionCursorPos=previousCandidate;
            }
            editing=focus;composition="";selectAll=false;dir=0;dirty=true;
        }
        void Query(string value){
            if(value.Length>48)value=value.Substring(0,48);
            if(value==model.Query)return;
            // Searching for the next card should not scroll the destination
            // group out of view, even when category counts change width.
            if(strip.Overflow && strip.End==lib.Tabs.Count)
                revealGroup=lib.Tabs[strip.End-1];
            model.Apply(value,model.Filter,null);revealTab=revealGroup!=null;dirty=true;
        }
        void ChangeGroup(string id){
            Focus(false);
            if(id==Library.Hidden && model.Filter!=id)previousGroup=model.Filter;
            model.Apply(model.Query,id,null);
            revealGroup=null;revealTab=true;hover=0;dirty=true;
        }
        void Cycle(int step){
            int n=lib.Tabs.Count,i=lib.Tabs.IndexOf(model.Filter);
            ChangeGroup(lib.Tabs[(i<0?(step<0?n-1:0):(i+n+step)%n)]);
        }
        string EditText(string current,int maxLength,out bool composing){
            composing=composition.Length!=0;
            string next=Input.compositionString??"";
            if(next!=composition){composition=next;dirty=true;}
            bool ctrl=Input.GetKey(KeyCode.LeftControl)||Input.GetKey(KeyCode.RightControl);
            composing=composing || next.Length!=0;
            if(ctrl && Input.GetKeyDown(KeyCode.A)){selectAll=true;dirty=true;return current;}
            string typed=ctrl?(Input.GetKeyDown(KeyCode.V)?GUIUtility.systemCopyBuffer:""):Input.inputString;
            var buffer=new StringBuilder(current);
            if(!string.IsNullOrEmpty(typed))foreach(char ch in typed){
                if(ch=='\b' && !composing && next.Length==0){
                    if(selectAll)buffer.Length=0;
                    else if(buffer.Length>0)buffer.Length--;
                    selectAll=false;
                }else if(!char.IsControl(ch) && !char.IsSurrogate(ch)){
                    if(selectAll)buffer.Length=0;
                    selectAll=false;
                    if(buffer.Length<maxLength)buffer.Append(ch);
                }
            }
            if(!composing && Down(KeyCode.Delete)){selectAll=false;return "";}
            return buffer.ToString();
        }
        void Type(){
            bool composing;
            Query(EditText(model.Query,48,out composing));
            if(composing)return;
            if(cancel || Down(KeyCode.Escape)){Focus(false);Query("");return;}
            if(Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) ||
                Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.Tab))Focus(false);
        }
        void Aim(int hit){
            if(hover!=hit){hover=hit;dirty=true;}
            if(hit>=Tile && hit-Tile<model.Results.Count && model.Cursor!=hit-Tile){
                model.Select(hit-Tile);dirty=true;
            }
        }
        void BackStep(){
            if(detail){Owner.Close();return;}
            if(editing || model.Query.Length!=0){Focus(false);Query("");return;}
            if(Batch){EndBatch();dirty=true;return;}
            if(model.Filter==Library.Hidden){ChangeGroup(previousGroup);return;}
            Owner.Close();
        }
        bool AllHidden {
            get{return model.Filter==Library.All && model.Query.Length==0 &&
                model.Results.Count==0 && model.Totals[Library.Hidden]>0;}
        }
        void EmptyAction(){
            bool recover=AllHidden;
            string emptyGroup=lib.Custom(model.Filter)?model.Filter:null;
            Query("");
            ChangeGroup(recover?Library.Hidden:Library.All);
            revealGroup=emptyGroup;
        }
        void Click(int hit){
            if(hit==Back){BackStep();return;}
            if(hit==Search){Focus(true);return;}
            if(hit==Clear){Query("");Focus(true);return;}
            Focus(false);
            if(hit==Reset)EmptyAction();
            else if(hit==NewGroup)OpenCreate();
            else if(hit==UndoButton)Undo();
            else if(hit==ExitHidden)ChangeGroup(previousGroup);
            else if(hit==StripLeft || hit==StripRight)ScrollTabs(hit==StripLeft?-1:1);
            else if(hit==Previous || hit==Next){model.Scroll(hit==Next?1:-1);dirty=true;}
            else if(IsTab(hit))ChangeGroup(lib.Tabs[hit-Tab]);
            else if(hit>=Tile && hit-Tile<model.Results.Count){Aim(hit);Accept();}
        }
        void Accept(){
            if(Batch){if(Selected!=null)Mark(Selected);return;}
            if(model.Current<0){EmptyAction();return;}
            var slot=cards[model.Current].Slot;
            if(!slot || !slot.isActiveAndEnabled){Refresh=true;return;}
            Focus(false);hover=press=dir=0;
            ShowDetail(slot,true);
        }
        static bool Down(KeyCode code){return Input.GetKeyDown(code);}
        int Direction(){
            int k=Input.GetKey(KeyCode.LeftArrow)||Input.GetKey(KeyCode.A)?-1:
                  Input.GetKey(KeyCode.RightArrow)||Input.GetKey(KeyCode.D)?1:
                  Input.GetKey(KeyCode.UpArrow)||Input.GetKey(KeyCode.W)?-2:
                  Input.GetKey(KeyCode.DownArrow)||Input.GetKey(KeyCode.S)?2:0;
            if(k==0 && pad.sqrMagnitude>.3f){

                k=Mathf.Abs(pad.x)>Mathf.Abs(pad.y)?(pad.x>0?1:-1):(pad.y>0?-2:2);
            }
            if(k==0){dir=0;return 0;}
            if(k==dir && Time.unscaledTime<repeatAt)return 0;
            repeatAt=Time.unscaledTime+(dir==k?.13f:.34f);dir=k;hover=0;
            return k;
        }
        static bool Control(){return Input.GetKey(KeyCode.LeftControl)||Input.GetKey(KeyCode.RightControl);}
        void InputFrame(){
            var at=Input.mousePosition;
            bool moved=(at-mouse).sqrMagnitude>1f;
            int hit=ui.At(at);
            bool escape=cancel || Down(KeyCode.Escape) || Input.GetMouseButtonDown(1);
            bool submit=confirm || Down(KeyCode.Space) || Down(KeyCode.Return) || Down(KeyCode.KeypadEnter);
            if(MenuOpen){
                MenuInput(hit,editing?0:Direction(),submit,escape);
                mouse=at;return;
            }
            if(Moving){
                StepMove(Direction(),submit,escape);mouse=at;return;
            }
            if(moved || Input.GetMouseButtonDown(0)){
                mouse=at;
                if(press==0)Aim(hit);
            }
            if(Pointer(hit,at,escape))return;
            if(Input.GetMouseButtonDown(1)){
                if(!editing && IsTile(hit)){Aim(hit);OpenMenu();}
                else if(!editing && !Batch && IsTab(hit) && lib.Custom(lib.Tabs[hit-Tab]))
                    OpenGroupMenu(lib.Tabs[hit-Tab]);
                else BackStep();
                return;
            }
            float wheel=Input.mouseScrollDelta.y;
            if(wheel!=0){
                Focus(false);
                int step=wheel<0?1:-1;
                if(InStrip(ui.Point(at)) && strip.Overflow)ScrollTabs(step);
                else {model.Scroll(step);hover=0;dirty=true;}
                return;
            }
            if(editing){Type();return;}
            if(escape){BackStep();return;}
            if(Down(KeyCode.Slash) || Down(KeyCode.F) && Control()){
                Focus(true);selectAll=model.Query.Length!=0;return;
            }
            if(Down(KeyCode.M) || Down(KeyCode.JoystickButton3)){OpenMenu();return;}
            if(Down(KeyCode.Z) && Control() && !Batch){Undo();return;}
            if(Down(KeyCode.Tab)||Down(KeyCode.JoystickButton4)||Down(KeyCode.JoystickButton5)){
                Cycle((Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift)||Down(KeyCode.JoystickButton4))?-1:1);
                return;
            }
            if(submit){Accept();return;}
            if(!Batch){
                if(Down(KeyCode.R)){PickRandom();return;}
                if(Selected!=null && (Down(KeyCode.F) || Down(KeyCode.Delete))){
                    bool fav=Down(KeyCode.F);
                    bool add=fav?!lib.Favorite(Selected):!lib.IsHidden(Selected);
                    Changed(lib.Members(fav?Library.Favorites:Library.Hidden,new[]{Selected},add),
                        fav?(add?"已收藏":"已取消收藏"):(add?"已隐藏，按 M 可查看已隐藏的卡片":"已恢复显示"));
                    return;
                }
            }
            if(Down(KeyCode.PageDown)||Down(KeyCode.PageUp)){
                model.Scroll(Down(KeyCode.PageDown)?2:-2);dirty=true;return;
            }
            int k=Direction();
            if(k==0)return;
            if(Control() && !Batch){
                StartMove(Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift));
                if(Moving)StepMove(k,false,false);
                return;
            }
            if(Math.Abs(k)==1)model.Move(k,0);
            else model.Move(0,k/2);
            dirty=true;
        }
        public void Dispose(){
            if(disposed)return;
            disposed=true;Focus(false);
            if(retrySave)Save();
            pages.Dispose();ui.Dispose();
        }
    }
}

using System;
using System.IO;
using UnityEngine;

namespace EMC.DlcGrid {
    // Exercise the production input path. The only simulated boundaries are the
    // physical inputs/time, the canvas output and the game's native detail page.
    internal sealed partial class Browser {
        static int assertions;
        static void Check(bool ok,string name){
            if(!ok)throw new Exception("Browser: "+name);
            assertions++;
        }
        static FrontendDLCMenu Fixture(){
            var menu=new FrontendDLCMenu();
            for(int i=0;i<16;i++){
                string name=i==0?"Sunny Bay":i==1?"More Levels":"厨房 "+i;
                menu.entries.Add(new Card{Info=new Listing("k"+i,name,Group.Levels)});
            }
            return menu;
        }
        T17StandaloneInputModule Controller {get{return Owner.CachedEventSystem.currentInputModule;}}
        bool Step(params KeyCode[] keys){
            Time.frameCount++;Time.unscaledTime+=.4f;
            Input.keys=keys;
            bool routed=Take(Controller);
            Tick();
            Input.pressed=Input.released=Input.right=false;
            Input.inputString="";
            Controller.pad=Vector2.zero;
            return routed;
        }
        void Hold(Vector3 pos){
            Input.mousePosition=pos;Input.pressed=Input.held=true;Step();
        }
        void ReleaseAt(Vector3 pos){
            Input.mousePosition=pos;Input.released=true;Input.held=false;Step();
        }
        void Tap(Vector3 pos){Hold(pos);ReleaseAt(pos);}
        void Drag(int source,Vector3 dest){
            Hold(ui.TargetPos(source));Input.mousePosition=dest;Step();ReleaseAt(dest);
        }
        void ReturnFromDetail(){
            Check(!ui.Root.activeSelf && !Step(),"detail keeps native controls");
            Owner.flipped=null;Step();Step();
            Check(ui.Root.activeSelf,"detail returns to browser");
        }
        void TestViewport(){
            foreach(int width in new[]{1024,3440,1920}){
                Screen.width=width;Screen.height=width==1024?768:width==3440?1440:1080;
                Step();
                for(int i=0;i<model.Visible;i++){
                    int id=Tile+model.First+i;
                    ui.TargetPos(id);
                    Check(ui.IsSeparate(id),"card target overlap "+width);
                }
                ui.TargetPos(Tab);ui.TargetPos(NewGroup);ui.TargetPos(Search);
                Check(ui.Shows("新建分组") && !ui.Shows("整理   M") && ui.IsSeparate(NewGroup),"single create button "+width);
                Tap(ui.LabelPos("新建分组"));
                Check(Naming && editing && options.Count==1 && ui.Shows("创建") && !ui.Shows("收藏卡片"),
                    "button opens focused name field alone "+width);
                ui.TargetPos(NameHit);ui.TargetPos(OptionHit);
                Step(KeyCode.Escape);
                Check(!MenuOpen && !editing && lib.Tabs.Count==7 && Owner.m_bMenuIsEnabled,"one-step escape "+width);
                Step(KeyCode.PageDown);
                Check(model.Top>0,"paging "+width);
                Step(KeyCode.PageUp);
                Check(model.Top==0,"return to first row "+width);
            }
        }
        void TestDrag(){
            Drag(Tile,ui.TargetPos(Tile+6,.82f));
            Check(Owner.opens==0 && model.Results.IndexOf(0)>model.Results.IndexOf(6),"cross-row move");
            Check(lib.Order(Library.Emc)[0]=="k0","original category unchanged");
            Tap(ui.TargetPos(Tile));
            Check(Owner.opens==1 && Owner.flipped==Owner.entries[1].Slot,"reordered card opens original slot");
            ReturnFromDetail();
            Check(lib.Order(Library.Recent)[0]=="k1","visit on detail");
            Step(KeyCode.LeftControl,KeyCode.Z);
            Check(model.Results[0]==0 && lib.Order(Library.Recent)[0]=="k1","undo survives flip and preserves recent");

            Hold(ui.TargetPos(Tile));Input.mousePosition=ui.TargetPos(Tile+1);Step();
            Step(KeyCode.Escape);ReleaseAt(ui.TargetPos(Tile));
            Check(model.Results[0]==0 && Owner.opens==1 && Owner.m_bMenuIsEnabled,"cancelled drag never clicks");
            Hold(ui.TargetPos(Tile));Input.mousePosition=ui.TargetPos(Tile+1);Step();
            Application.isFocused=false;Step();Application.isFocused=true;ReleaseAt(ui.TargetPos(Tile+1));
            Check(model.Results[0]==0 && Owner.opens==1,"lost focus cancels");
            Drag(Tile,new Vector3(-20,-20));
            Check(model.Results[0]==0 && Owner.opens==1,"outside cancels");
            Hold(ui.TargetPos(Tile));Input.mousePosition=new Vector3(Screen.width/2,140);Step();Step();
            Check(model.Top>0,"drag scrolls at bottom edge");
            ReleaseAt(ui.TargetPos(Tile+10,.82f));
            Check(model.Results.IndexOf(0)>model.Results.IndexOf(10) && Owner.opens==1,"cross-page drop");
            Step(KeyCode.LeftControl,KeyCode.Z);
            Drag(Tab+1,ui.TargetPos(Tab+3,.83f));
            Check(model.Filter==Library.All && lib.Tabs.IndexOf(Library.Levels)>lib.Tabs.IndexOf(Library.Emc),
                "dragged tab does not change active filter");
            Step(KeyCode.LeftControl,KeyCode.Z);
            Step(KeyCode.JoystickButton5);Check(model.Filter==Library.Levels,"right shoulder");
            Step(KeyCode.JoystickButton4);Check(model.Filter==Library.All,"left shoulder");
        }
        void TestHidden(){
            Check(Selected=="k0","first card selected");
            Step(KeyCode.F);Step(KeyCode.Delete);
            Check(lib.Favorite("k0") && lib.IsHidden("k0") && !model.Results.Contains(0),"hide keeps favorite");
            Step(KeyCode.Slash);Input.inputString="冰淇淋";Step();Step(KeyCode.Return);
            Check(Selected=="k0" && ui.Shows("已隐藏") && !model.HasCandidate,"search finds hidden, random excludes");
            Step(KeyCode.R);Check(Owner.opens==1,"random cannot open");
            Controller.m_SelectButton.pressed=true;Step();
            Check(Owner.flipped==Owner.entries[0].Slot,"hidden card opens correct detail");
            ReturnFromDetail();
            Step(KeyCode.Escape);
            Check(!model.Results.Contains(0) && lib.IsHidden("k0") && model.Query=="","clear after temporary visit");
            Step(KeyCode.LeftControl,KeyCode.Z);
            Check(model.Results[0]==0 && lib.Favorite("k0"),"restore original position");
            Step(KeyCode.LeftControl,KeyCode.F);
            Input.compositionString="chu";Step(KeyCode.Return);
            Check(editing && model.Query=="","IME composition retained");
            Input.compositionString="";Input.inputString="厨房";Step();Step(KeyCode.Return);
            Drag(Tile,ui.TargetPos(Tile+1,.82f));
            Check(model.Results[0]==2 && Owner.opens==2,"search disables reordering");
            Step(KeyCode.R);
            Check(Selected!="k0" && Selected!="k1" && Owner.opens==2,"random uses current results only");
            Step(KeyCode.Escape);
        }
        void TestControls(){
            Child=new SelectSaveDialog();
            Check(!Step(KeyCode.Return) && !ui.Root.activeSelf && Owner.opens==2,"native child keeps input");
            Child=null;Step();Step();
            Input.mousePosition=ui.TargetPos(Tile+6);
            Input.right=true;Step();
            Check(MenuOpen && menuKey=="k6" && Owner.opens==2,"right click organizes the pointed card");
            Tap(ui.LabelPos("隐藏卡片"));
            Check(lib.IsHidden("k6") && !lib.IsHidden("k0"),"context menu uses pointed item");
            Step(KeyCode.LeftControl,KeyCode.Z);
            Check(!lib.IsHidden("k6") && !MenuOpen,"undo quick hide");
            Step(KeyCode.M);Check(MenuOpen,"keyboard actions accessible");
            Controller.m_CancelButton.pressed=true;Step();
            Check(!MenuOpen && Owner.m_bMenuIsEnabled,"controller cancels menu");
            var key=Selected;
            int at=lib.Order(Library.All).IndexOf(key);
            Choose("移动卡片");
            Controller.pad=new Vector2(1,0);Step();
            Controller.m_CancelButton.pressed=true;Step();
            Check(lib.Order(Library.All)[at]==key && Owner.opens==2,"cancel controller move");
            Choose("移动卡片");
            Controller.pad=new Vector2(1,0);Step();
            Controller.m_SelectButton.pressed=true;Step();
            Check(lib.Order(Library.All)[at+1]==key && Owner.opens==2,"confirm controller move");
            Step(KeyCode.LeftControl,KeyCode.Z);
        }
        void Choose(string action){Step(KeyCode.M);Tap(ui.LabelPos(action));}
        void RightClick(int id){
            Input.mousePosition=ui.TargetPos(id);Input.right=true;Step();
        }
        void TestOrganizer(){
            Tap(ui.TargetPos(NewGroup));
            Input.inputString="取消测试";Step();
            Tap(new Vector3(12,12));
            Check(!MenuOpen && lib.Tabs.Count==7 && Owner.opens==2,"click outside closes without falling through");
            Tap(ui.TargetPos(NewGroup));
            Tap(ui.LabelPos("创建"));
            Check(editing && nameError.Length!=0 && lib.Tabs.Count==7,"empty name keeps focus");
            Input.compositionString="quanbu";Step(KeyCode.Return);
            Input.compositionString="";Input.inputString="全部";Step(KeyCode.Return);
            Check(MenuOpen && lib.Tabs.Count==7,"IME confirmation does not create a group");
            Step(KeyCode.Return);
            Check(MenuOpen && lib.Tabs.Count==7,"existing category name rejected");
            Step(KeyCode.LeftControl,KeyCode.A);
            Input.inputString="双人常玩";Step();Tap(ui.LabelPos("创建"));
            string group=lib.Tabs[lib.Tabs.Count-1];
            int tab=Tab+lib.Tabs.IndexOf(group);
            Check(lib.Custom(group) && lib.Name(group)=="双人常玩" && lib.Order(group).Count==0 &&
                model.Filter==Library.All && model.Results.Count==16 && !MenuOpen,"create keeps source grid");
            RightClick(tab);
            Check(ui.Shows("重命名分组") && ui.Shows("删除分组") && options.Count==2,"tab has short context menu");
            Tap(ui.LabelPos("重命名分组"));
            GUIUtility.systemCopyBuffer="四人挑战";Step(KeyCode.LeftControl,KeyCode.V);Step(KeyCode.Return);
            Check(model.Filter==Library.All && lib.Name(group)=="四人挑战","rename inactive tab keeps identity and source");
            Tap(ui.TargetPos(tab));
            Check(model.Filter==group && model.Results.Count==0,"open newly created tab");
            Choose("移动当前分类");
            for(int i=1;i<lib.Tabs.Count;i++)Step(KeyCode.LeftArrow);
            Step(KeyCode.Return);
            Check(lib.Tabs[0]==group && model.Filter==group,"move custom tab");
            Step(KeyCode.LeftControl,KeyCode.LeftShift,KeyCode.RightArrow);
            Check(Moving,"keyboard tab shortcut begins pending move");
            Step(KeyCode.Escape);
            Check(lib.Tabs[0]==group,"cancel preserves tab order");
            Step(KeyCode.Tab);
            Drag(Tile,ui.TargetPos(Tab));Drag(Tile,ui.TargetPos(Tab));
            Check(lib.Order(group).Count==1 && model.Filter==Library.All && model.Results.Count==16,
                "drop adds once without switching");

            Choose("批量选择");Tap(ui.TargetPos(Tile));Tap(ui.TargetPos(Tile+1));
            Check(MarkedCount==2 && Owner.opens==2,"mark cards without opening");
            Choose("隐藏所选");
            Check(!Batch && model.Results.Count==14,"hide batch");
            Step(KeyCode.LeftControl,KeyCode.Z);
            Check(model.Results.Count==16,"one undo restores batch");

            Choose("批量选择");Tap(ui.TargetPos(Tile));Tap(ui.TargetPos(Tile+1));
            Choose("加入分组");Tap(ui.LabelPos("新建并加入"));
            Input.inputString="双人常玩";Step();Step(KeyCode.Return);
            string added=lib.Tabs[lib.Tabs.Count-1];
            Check(lib.Order(added).Count==2 && lib.Order(group).Contains("k0"),"batch into a second group");
            Tap(ui.TargetPos(UndoButton));
            Check(!lib.Custom(added) && lib.Order(group).Count==1,"one undo for create and add");
            Choose("批量选择");Choose("全选当前结果");Choose("隐藏所选");
            Check(model.Results.Count==0,"empty after hiding all");
            Tap(ui.TargetPos(Reset));
            Check(model.Filter==Library.Hidden && model.Results.Count==16,"direct recovery from empty grid");
            Step(KeyCode.Escape);
            Choose("查看已隐藏  16");
            Check(model.Filter==Library.Hidden && model.Results.Count==16 && !model.HasCandidate,
                "all hidden remain accessible");
            Choose("批量选择");Choose("全选当前结果");Choose("恢复所选");Step(KeyCode.Escape);
            Check(model.Filter==Library.All && model.Results.Count==16 && lib.Order(group)[0]=="k0",
                "bulk restore preserves group");
            RightClick(Tab);Tap(ui.LabelPos("删除分组"));Tap(ui.LabelPos("取消"));
            Step(KeyCode.Escape);
            Check(!MenuOpen && lib.Custom(group) && model.Filter==Library.All,"cancel deletion of inactive group");
            RightClick(Tab);Tap(ui.LabelPos("删除分组"));Tap(ui.LabelPos("确定删除"));
            Check(!lib.Custom(group) && model.Filter==Library.All && model.Results.Count==16,"delete group keeps cards");
            Screen.width=1024;Screen.height=768;Step();
            Hold(ui.TargetPos(Tab));Input.mousePosition=ui.TargetPos(StripRight);Step();Step();
            Check(strip.First>0,"tab drag scrolls past initial width");
            Step(KeyCode.Escape);ReleaseAt(Input.mousePosition);
            Check(strip.First==0 && model.Filter==Library.All,"cancel restores visible tabs");
        }
        void TestLongLists(){
            string last=null;
            for(int i=1;i<=17;i++)last=lib.Create("常玩组"+i);
            Changed(true,"");Step();
            string key=Selected;
            Choose("加入分组");
            Tap(ui.TargetPos(NextHit));Tap(ui.LabelPos("常玩组17"));
            Check(lib.Order(last).Contains(key) && !MenuOpen,"add from a second menu page");
            Step(KeyCode.LeftShift,KeyCode.Tab);
            Check(model.Filter==last && Selected==key && strip.End==lib.Tabs.Count,"keyboard reveals last custom tab");
            ui.TargetPos(Tab+lib.Tabs.Count-1);
            Choose("移出本组");
            Check(model.Current==-1 && !lib.Order(last).Contains(key),"remove only membership");
            Step(KeyCode.LeftControl,KeyCode.Z);
            Check(Selected==key && lib.Order(Library.All).Contains(key),"restore membership after undo");
            Step(KeyCode.Tab);
            Check(model.Filter==Library.All && strip.First==0,"wrap to all");
            int opens=Owner.opens;
            Hold(ui.TargetPos(Tile));
            var same=ui.TargetPos(Tile);
            Input.mousePosition=new Vector3(same.x+24,same.y);Step();
            ReleaseAt(same);
            Check(Owner.opens==opens && model.Results[0]==0,"move and release on source never opens detail");
            Hold(ui.TargetPos(Tile));
            Input.mousePosition=ui.TargetPos(Tile+1);Step();
            Refresh=true;ReleaseAt(Input.mousePosition);
            Check(Owner.opens==opens && model.Results[0]==0 && origin==0,"native refresh cancels pending move");
        }
        string CreateFromHeader(string name){
            int count=lib.Tabs.Count;
            Tap(ui.TargetPos(NewGroup));
            Check(editing && panel==Panel.Create && draft=="","ready to type without an extra click");
            Input.inputString=name;Step();Step(KeyCode.Return);
            Check(!MenuOpen && lib.Tabs.Count==count+1 && strip.End==count+1 && ui.Shows(name+"  0"),
                "new tab revealed on overflow strip");
            return lib.Tabs[count];
        }
        void TestQuickGroups(){
            Screen.width=1024;Screen.height=768;Step();
            Step(KeyCode.Tab);Step(KeyCode.PageDown);
            int row=model.Top,card=Tile+model.First;
            Check(row>0 && model.Filter==Library.Levels && strip.Overflow,"scrolled source on narrow screen");
            string first=KeyAt(card),second=KeyAt(card+1);
            string one=CreateFromHeader("朋友聚会的超长分组名一");
            int dest=Tab+lib.Tabs.IndexOf(one);
            Check(model.Filter==Library.Levels && model.Top==row && KeyAt(card)==first,"new group retains source row");
            Hold(ui.TargetPos(card));
            Input.mousePosition=ui.TargetPos(dest);Step();
            Check(CanAdd(destination) && destination==dest && lib.Order(one).Count==0,"tab targeted before release");
            ReleaseAt(ui.TargetPos(dest));
            Check(lib.Order(one).Contains(first) && model.Top==row && model.Filter==Library.Levels &&
                ui.Shows(lib.Name(one)+"  1"),"drop updates count in place");
            Drag(card+1,ui.TargetPos(dest));
            Drag(card+1,ui.TargetPos(dest));
            Check(lib.Order(one).Count==2 && lib.Order(one)[1]==second && model.Top==row &&
                lib.Order(Library.Levels).Contains(second) && Owner.opens==0,"repeated drops retain tab and do not duplicate");
            Step(KeyCode.Slash);Input.inputString="厨房 15";Step();
            Check(editing && model.Results.Count==1 && strip.End==lib.Tabs.Count,"single search result keeps destination visible");
            string two=CreateFromHeader("朋友聚会的超长分组名二");
            Check(model.Query=="厨房 15" && model.Filter==Library.Levels && model.Results.Count==1,"create preserves query");
            Drag(Tile,ui.TargetPos(Tab+lib.Tabs.IndexOf(two)));
            Check(lib.Order(two).Count==1 && lib.Order(two)[0]=="k15" && model.Query=="厨房 15",
                "drop single search result directly");
            Step(KeyCode.Escape);
            int visible=strip.First;
            Hold(ui.TargetPos(Tile));
            Input.mousePosition=ui.TargetPos(Tab+visible,.01f);Step();Step();Step();
            Check(strip.First==visible && destination==Tab+visible,"hovering a group near an arrow keeps its position");
            Step(KeyCode.Escape);ReleaseAt(Input.mousePosition);
            Check(lib.Order(one).Count==2 && lib.Order(two).Count==1 && Owner.opens==0,"escape cancels tab drop");
            Step(KeyCode.LeftShift,KeyCode.Tab);
            Check(model.Filter==Library.All && strip.First==0,"back to all");
            Hold(ui.TargetPos(Tile));
            int limit=lib.Tabs.Count+2;
            while(strip.End<lib.Tabs.Count && limit-->0){
                Input.mousePosition=ui.TargetPos(StripRight);Step();
            }
            Check(strip.End==lib.Tabs.Count,"drag reveals distant group");
            ReleaseAt(ui.TargetPos(Tab+lib.Tabs.IndexOf(two)));
            Check(strip.End==lib.Tabs.Count && lib.Order(two).Contains("k0"),"drop keeps auto-scrolled tab in view");
            RightClick(Tile);Tap(ui.LabelPos("批量选择"));
            Tap(ui.TargetPos(Tile));Tap(ui.TargetPos(Tile+1));
            string three=CreateFromHeader("批量测试");
            Check(Batch && MarkedCount==2 && lib.Order(three).Count==0,"creating a group never adds selected cards implicitly");
            Drag(Tile+1,ui.TargetPos(Tab+lib.Tabs.IndexOf(three)));
            Check(!Batch && lib.Order(three).Count==2 && lib.Order(three).Contains("k0") &&
                lib.Order(three).Contains("k1") && lib.Order(two).Contains("k0"),"drag marked cards into another group");
            Step(KeyCode.LeftControl,KeyCode.Z);
            Check(lib.Order(three).Count==0 && lib.Custom(three),"one undo for multi-card drop");
            Step(KeyCode.Tab);Step(KeyCode.Tab);
            Check(model.Filter==Library.Chefs && model.Results.Count==0,"empty category fixture");
            string four=CreateFromHeader("空分类新建");
            Check(model.Filter==Library.All && model.Results.Count==16,"empty source reveals all cards for dragging");
            Drag(Tile,ui.TargetPos(Tab+lib.Tabs.IndexOf(four)));
            Check(lib.Order(four).Count==1 && Owner.opens==0,"add immediately from originally empty category");
            for(int i=0;i<5;i++)Step(KeyCode.Tab);
            Check(model.Filter==Library.Favorites,"navigate to favorites");
            Step(KeyCode.Tab);
            Check(model.Filter==Library.Recent && model.Results.Count>0,"recent source");
            string recent=Selected;
            Drag(Tile,ui.TargetPos(Tab+lib.Tabs.IndexOf(Library.Favorites)));
            Check(lib.Favorite(recent) && model.Filter==Library.Recent && Owner.opens==0,"drag recent card into favorites");
        }
        static void TestNineActiveSlots(){
            var menu=Fixture();
            // The observed carousel has nine active buttons. Sunny Bay is
            // second in sibling order, independently of the user's grid order.
            menu.entries.RemoveRange(9,7);
            menu.entries.Reverse(0,2);
            var slots=Card.Slots(menu);
            var c=menu.carousel;
            // The old handoff let the canvas apply padding at end-of-frame.
            foreach(int index in new[]{8,1}){
                c.StartCoroutine(c.LerpToButton(slots[index],true));
                menu.OnPackSelected(slots[index]);
                UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(c.transform);
                if(index==8)menu.Close();
            }
            Check(c.moves>0 && menu.flipped==slots[1] && slots[1].m_back.activeInHierarchy &&
                Math.Abs(slots[1].transform.x)>c.transform.rect.width,"control: flipped card outside the viewport");
            menu.Close();
            using(var pages=new Postcards()){
                pages.Bind(menu);
                int prior=c.moves;
                foreach(int index in new[]{8,1,7,1,8,1}){
                    Check(pages.Open(menu,slots[index]) && slots[index].transform.x==0 && c.moves==prior,
                        "recover even if carousel was already rotated");
                    menu.Close();
                }
            }
        }
        void ClickSlot(int index){
            int at=model.Results.IndexOf(index);
            Check(at>=0,"slot available "+index);
            model.Select(at);dirty=true;Step();
            Tap(ui.TargetPos(Tile+at));
        }
        void TestPostcards(){
            var c=Owner.carousel;
            var sunny=Owner.entries[0].Slot;
            var mask=sunny.GetComponent<CanvasGroup>();
            c.m_buttonLerp=new Coroutine();c.m_deselectMenu=new Coroutine();c.m_dragCentering=new Coroutine();
            foreach(int index in new[]{15,0,14,0,8,0,15,1}){
                int before=Owner.opens;
                ClickSlot(index);
                var slot=Owner.entries[index].Slot;
                Check(!ui.Root.activeSelf && detail && Owner.flipped==slot && slot.m_back.activeInHierarchy &&
                    slot.transform.x==0 && !slot.Button.interactable && c.moves==0,"native center before hiding grid "+index);
                Check(mask.blocksRaycasts==(index==0) && mask.alpha==(index==0?1:0),"only target is visible");
                int rebuilds=c.rebuilds;
                Step();Step();
                Check(Owner.opens==before+1 && c.rebuilds==rebuilds,"no repeated action or layout on stable detail");
                ReturnFromDetail();
            }
            ClickSlot(0);
            Check(c.stops==3 && c.m_buttonLerp==null && c.m_dragCentering==null && c.m_deselectMenu==null,
                "prior native motions stopped");
            int opens=Owner.opens;
            int layouts=c.rebuilds;
            Child=new SelectSaveDialog();
            sunny.transform.x=3600;mask.alpha=0;mask.blocksRaycasts=false;Refresh=true;
            Check(!Step(KeyCode.Return) && !ui.Root.activeSelf && c.rebuilds==layouts &&
                Owner.opens==opens && Owner.flipped==sunny,"never touch a native save dialog");
            Child=null;Step();
            Check(c.rebuilds==layouts+1 && sunny.transform.x==0 && !sunny.Button.interactable &&
                mask.alpha==1 && mask.blocksRaycasts && Owner.opens==opens,"restore after child without replaying selection");
            sunny.transform.x=-2300;Step();
            Check(sunny.transform.x==0 && Owner.opens==opens && !ui.Root.activeSelf,"repair late drift without refresh");
            sunny.m_back.SetActive(false);Refresh=true;Step();
            Check(!detail && ui.Root.activeSelf && Owner.flipped==null && Owner.m_bMenuIsEnabled &&
                ui.Shows("详情暂时无法显示，已返回列表"),"missing back returns to grid");
            c.freezeLayout=true;
            ClickSlot(15);
            Check(ui.Root.activeSelf && !detail && !Owner.flipped && Owner.opens==opens &&
                lib.Order(Library.Recent)[0]=="k0","failed positioning never hides grid or records a visit");
            c.freezeLayout=false;
            ClickSlot(15);
            Check(Owner.flipped==Owner.entries[15].Slot && Owner.opens==opens+1,"retry opens once");
            Owner.flipped.isActiveAndEnabled=false;
            Step();
            Check(!detail && ui.Root.activeSelf && Owner.flipped==null,"deactivated slot leaves no blank detail");
            Owner.entries[15].Slot.isActiveAndEnabled=true;
            ClickSlot(0);
            Owner.entries.Clear();sunny.isActiveAndEnabled=false;Refresh=true;Step();
            Check(ui.Root.activeSelf && ui.Shows("正在等待游戏加载附加内容"),"empty refresh retains menu and back");
            Owner.entries.AddRange(Fixture().entries);
            Step();
            Check(ui.Root.activeSelf && model.Items.Count==16,"grid recovers after transiently empty slots");
        }
        static void Main(){
            string path=Path.Combine(Path.GetTempPath(),"EMC-grid-test-"+Guid.NewGuid().ToString("N"));
            BepInEx.Paths.ConfigPath=Directory.CreateDirectory(path).FullName;
            try{
                using(var grid=new Browser(Fixture())){
                    grid.TestViewport();grid.TestDrag();grid.TestHidden();grid.TestControls();grid.TestOrganizer();
                    grid.TestLongLists();
                }
                using(var next=new Browser(Fixture())){
                    next.Step();
                    Check(next.lib.Favorite("k0") && !next.lib.CanUndo,"saved preferences, fresh undo history");
                    Check(next.lib.Tabs.Count==24 && next.lib.Name(next.lib.Tabs[23])=="常玩组17" &&
                        next.lib.Order(next.lib.Tabs[23]).Count==1,"many groups persisted across re-open");
                    next.TestQuickGroups();
                }
                using(var next=new Browser(Fixture())){
                    next.Step();
                    Check(next.lib.Tabs.Count==28 && next.lib.Order(next.lib.Tabs[24]).Count==2 &&
                        next.lib.Order(next.lib.Tabs[25]).Contains("k15") && next.lib.Order(next.lib.Tabs[26]).Count==0 &&
                        next.lib.Order(next.lib.Tabs[27]).Contains("k0"),"quick creations and drag membership persist");
                }
                TestNineActiveSlots();
                var menu=Fixture();
                var original=menu.entries[0].Slot.gameObject.AddComponent<CanvasGroup>();
                original.alpha=0;original.blocksRaycasts=false;
                using(var next=new Browser(menu)){next.Step();next.TestPostcards();}
                Check(original.alpha==0 && !original.blocksRaycasts &&
                    !menu.entries[1].Slot.GetComponent<CanvasGroup>(),"native visibility restored on release");
                Console.WriteLine("Browser OK, "+assertions+" checks (simulated input and carousel)");
            }finally{
                File.Delete(Path.Combine(path,"EMC.DlcGrid.layout"));
                File.Delete(Path.Combine(path,"EMC.DlcGrid.layout.bak"));
                Directory.Delete(path);
            }
        }
    }
}

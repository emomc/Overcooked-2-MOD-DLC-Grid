using System;
using System.Collections.Generic;
using UnityEngine;

namespace EMC.DlcGrid
{
    internal sealed partial class Browser
    {
        readonly TabStrip strip=new TabStrip();
        bool revealTab=true;
        string revealGroup,createdGroup;
        float stripEnd;
        bool IsTab(int id){return id>=Tab && id<Tab+lib.Tabs.Count;}
        bool IsTile(int id){return id>=Tile && id<Tile+model.Results.Count;}
        bool InStrip(Vector2 p){
            return model.Filter!=Library.Hidden && p.y>=top+124 && p.y<=top+201 &&
                p.x>=edge-12 && p.x<=stripEnd+8;
        }
        void ScrollTabs(int step){
            if(!strip.Overflow || (step<0?strip.First<=0:strip.End>=lib.Tabs.Count))return;
            strip.First+=step;hover=0;dirty=true;
        }

        // A gesture only owns a proposed destination. The stored order changes
        // once on release/confirm. Cancelling restores even the scroll offsets.
        int origin,destination,oldTop,oldCursor,oldStrip;
        bool pointerDrag,placeAfter;
        Vector2 startPoint,dragPoint;
        float scrollAt;
        bool Moving {get{return origin!=0 && !pointerDrag;}}
        bool CanMove(bool tab){
            if(Batch || model.Query.Length!=0 || model.Filter==Library.Hidden)return false;
            return tab || (model.Filter!=Library.Recent && model.Results.Count>1);
        }
        void Lift(int from,bool pointer){
            Focus(false);
            origin=destination=from;placeAfter=false;pointerDrag=pointer;
            oldCursor=model.Cursor;oldTop=model.Top;oldStrip=strip.First;
            scrollAt=Time.unscaledTime+.34f;
            hover=0;dirty=true;
        }
        void StartMove(bool tab){
            if(!CanMove(tab)){Notify(model.Query.Length!=0?"清空搜索后可排序":"当前无法移动");return;}
            Lift(tab?Tab+lib.Tabs.IndexOf(model.Filter):Tile+model.Cursor,false);
            revealTab=tab;
        }
        void CancelGesture(){
            press=menuPress=0;
            if(origin!=0){
                model.Top=oldTop;model.Select(oldCursor);strip.First=oldStrip;
                hover=origin=destination=0;pointerDrag=false;dirty=true;
            }
        }
        void StepMove(int k,bool submit,bool escape){
            if(escape || Input.GetMouseButtonDown(0)){CancelGesture();return;}
            if(submit){Drop();return;}
            if(k==0)return;
            if(IsTab(origin)){
                int index=destination-Tab+Math.Sign(k);
                destination=Tab+Math.Max(0,Math.Min(index,lib.Tabs.Count-1));
                revealTab=true;
            }else{
                if(Math.Abs(k)==1)model.Move(k,0);
                else model.Move(0,k/2);
                destination=Tile+model.Cursor;
            }
            placeAfter=destination>origin;
            dirty=true;
        }
        string KeyAt(int tile){return model.Items[model.Results[tile-Tile]].Key;}
        bool CanAdd(int to){
            if(!IsTile(origin) || !IsTab(to))return false;
            string id=lib.Tabs[to-Tab];
            return lib.Custom(id) || id==Library.Favorites;
        }
        void Drop(){
            int from=origin,to=destination;
            bool add=CanAdd(to);
            int target=to+(placeAfter?1:0)-(from<to?1:0);
            CancelGesture();
            if(add){
                string id=lib.Tabs[to-Tab],key=KeyAt(from);
                bool batch=Batch && Marked(key);
                IEnumerable<string> keys=batch?(IEnumerable<string>)marked:new[]{key};
                if(lib.Members(id,keys,true)){
                    if(batch)EndBatch();
                    Changed(true,"已加入「"+lib.Name(id)+"」",id);
                }else{
                    revealGroup=id;revealTab=true;
                    Notify("已在「"+lib.Name(id)+"」中");
                }
                return;
            }
            if(to==0 || from==to || target==from)return;
            if(IsTab(from) && IsTab(to) && CanMove(true)){
                string id=lib.Tabs[from-Tab];
                Changed(lib.MoveTab(id,target-Tab),"已调整分类顺序");
            }else if(IsTile(from) && IsTile(to) && CanMove(false)){
                Changed(lib.MoveCard(model.Filter,KeyAt(from),KeyAt(to),placeAfter),"已调整卡片顺序");
            }
        }

        // Bounds correspond to the unscaled card frames. Keep the insertion
        // mark steady when the selected cover grows slightly on hover.
        struct Zone {internal int Id; internal float X,Y,W,H;}
        readonly List<Zone> zones=new List<Zone>();
        void ZoneAt(int id,float x,float y,float width,float height){
            zones.Add(new Zone{Id=id,X=x,Y=y,W=width,H=height});
            ui.Target(id,x,y,width,height);
        }
        void AimDrop(Vector2 point){
            int previous=destination;
            if(point.x!=dragPoint.x || point.y!=dragPoint.y)dirty=true;
            dragPoint=point;destination=0;
            foreach(var z in zones){
                if(point.y<z.Y-4 || point.y>z.Y+z.H+4 || point.x<z.X-6 || point.x>z.X+z.W+6)continue;
                if(!CanAdd(z.Id) && (IsTab(origin)!=IsTab(z.Id) || !CanMove(IsTab(origin))))continue;
                destination=z.Id;
                // At the centre, dropping on the next card should move past it.
                float part=(point.x-z.X)/z.W;
                placeAfter=part>.62f || (part>=.38f && destination>origin);
                break;
            }
            if(previous!=destination)dirty=true;
        }
        void DragScroll(Vector2 p){
            float wheel=Input.mouseScrollDelta.y;
            if(wheel==0 && Time.unscaledTime<scrollAt)return;
            int step=wheel>0?-1:wheel<0?1:0;
            if(InStrip(p)){
                // A label near an arrow must stay put while it is highlighted.
                if(step==0 && CanAdd(destination))return;
                if(step==0)step=p.x<edge+58?-1:p.x>stripEnd-58?1:0;
                if(step==0)return;
                ScrollTabs(step);
            }else if(IsTile(origin) && CanMove(false) && p.x>=edge && p.x<=w-edge && p.y>=203 && p.y<bottom-70){
                if(step==0)step=p.y<246?-1:p.y>744?1:0;
                if(step==0)return;
                model.Scroll(step);dirty=true;
            }else return;
            scrollAt=Time.unscaledTime+.37f;
        }
        bool Pointer(int hit,Vector3 screen,bool escape){
            var point=ui.Point(screen);
            if(Input.GetMouseButtonDown(0)){
                if(escape)return true;
                press=hit;startPoint=point;
                if(hit!=Search && hit!=Clear)Focus(false);
            }
            bool release=Input.GetMouseButtonUp(0);
            if(press==0)return release;
            if(escape || (!release && !Input.GetMouseButton(0))){
                CancelGesture();return true;
            }
            if(!pointerDrag && (IsTile(press) || IsTab(press))){
                float dx=point.x-startPoint.x,dy=point.y-startPoint.y;
                if(dx*dx+dy*dy>=49f){
                    if(model.Filter==Library.Hidden || IsTab(press) && !CanMove(true)){
                        press=0;
                        if(!Batch && model.Filter!=Library.Hidden)Notify("清空搜索后可排序");
                        return true;
                    }
                    Lift(press,true);
                }
            }
            if(pointerDrag){
                AimDrop(point);
                if(release)Drop();else DragScroll(point);
            }else if(release){
                int down=press;press=0;
                if(hit==down)Click(hit);
            }
            return true;
        }
    }
}

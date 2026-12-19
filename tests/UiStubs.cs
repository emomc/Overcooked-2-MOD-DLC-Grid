// Desktop-only doubles for the inputs, menu and drawing boundary of Browser.Tick.
// No game or Unity assemblies are loaded by BrowserTest.
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace BepInEx {
    static class Paths { public static string ConfigPath; }
}

namespace HarmonyLib {
    static class AccessTools {
        public static FieldInfo Field(Type t,string name){return t.GetField(name);}
        public static MethodInfo Method(Type t,string name){return t.GetMethod(name);}
    }
}

namespace UnityEngine {
    class Object {
        public static implicit operator bool(Object value){return value!=null;}
        public static void Destroy(Object value){
            var group=value as CanvasGroup;
            if(group && group.owner)group.owner.group=null;
        }
    }
    class CanvasGroup:Object {
        public float alpha=1;
        public bool blocksRaycasts=true;
        internal GameObject owner;
    }
    class GameObject:Object {
        public bool activeSelf;
        public bool activeInHierarchy {get{return activeSelf;}}
        internal CanvasGroup group;
        public void SetActive(bool active){activeSelf=active;}
        public T AddComponent<T>() where T:Object,new(){
            var component=new T();
            group=component as CanvasGroup;
            if(group)group.owner=this;
            return component;
        }
    }
    class Coroutine:Object {}
    class RectOffset { public int left; }
    struct Rect {
        public float width;
        public Vector2 center {get{return Vector2.zero;}}
    }
    class RectTransform:Object {
        public Rect rect;
        public float x;
        public Action rebuild;
        public RectTransform(float width){rect=new Rect{width=width};}
        public Vector3 TransformPoint(Vector2 p){return new Vector3(x+p.x,p.y);}
        public Vector3 InverseTransformPoint(Vector3 p){return new Vector3(p.x-x,p.y);}
    }
    class Sprite:Object {}
    class Font:Object {}
    namespace UI {
        class Selectable:Object { public bool interactable=true; }
        class T17GridLayoutGroup:Object {
            public RectOffset padding=new RectOffset(),ourPadding=new RectOffset();
            public Vector2 cellSize=new Vector2(760,500),spacing=new Vector2(40,0);
        }
        static class LayoutRebuilder {
            public static void ForceRebuildLayoutImmediate(RectTransform frame){frame.rebuild();}
        }
        class Image:Object {
            public string name="";
            public Sprite sprite=new Sprite();
            public T GetComponentInParent<T>() where T:class{return null;}
        }
        class Text { public Font font; }
    }
    enum TextAnchor { MiddleLeft, MiddleCenter, MiddleRight, UpperLeft, UpperCenter }
    enum IMECompositionMode { Auto, On, Off }
    enum KeyCode {
        LeftControl, RightControl, LeftShift, RightShift, Slash, Escape, Space, Tab,
        Delete, Return, KeypadEnter, PageDown, PageUp, LeftArrow, RightArrow, UpArrow, DownArrow,
        A, D, F, M, R, S, V, W, Z, JoystickButton0, JoystickButton3, JoystickButton4, JoystickButton5
    }
    struct Vector2 {
        public float x,y;
        public Vector2(float x,float y){this.x=x;this.y=y;}
        public float sqrMagnitude {get{return x*x+y*y;}}
        public static readonly Vector2 zero=new Vector2(0,0);
        public static Vector2 operator -(Vector2 a,Vector2 b){return new Vector2(a.x-b.x,a.y-b.y);}
    }
    struct Vector3 {
        public float x,y;
        public Vector3(float x,float y){this.x=x;this.y=y;}
        public float sqrMagnitude {get{return x*x+y*y;}}
        public static Vector3 operator -(Vector3 a,Vector3 b){return new Vector3(a.x-b.x,a.y-b.y);}
    }
    static class Mathf {
        public static float Min(float a,float b){return Math.Min(a,b);}
        public static float Abs(float a){return Math.Abs(a);}
        public static int RoundToInt(float a){return (int)Math.Round(a);}
        public static float Clamp(float x,float min,float max){return Math.Max(min,Math.Min(max,x));}
        public static int Clamp(int x,int min,int max){return Math.Max(min,Math.Min(max,x));}
    }
    static class Application { public static bool isFocused=true; }
    static class Screen { public static int width=1920,height=1080; }
    static class Time { public static int frameCount; public static float unscaledTime; }
    static class Debug { public static void LogWarning(object msg){Console.Error.WriteLine(msg);} }
    static class GUIUtility { public static string systemCopyBuffer=""; }
    static class Input {
        public static IMECompositionMode imeCompositionMode;
        public static Vector2 compositionCursorPos,mouseScrollDelta=Vector2.zero;
        public static string compositionString="",inputString="";
        public static Vector3 mousePosition;
        public static KeyCode[] keys=new KeyCode[0];
        public static bool pressed,released,held,right;
        public static bool GetKey(KeyCode code){return Array.IndexOf(keys,code)>=0;}
        public static bool GetKeyDown(KeyCode code){return GetKey(code);}
        public static bool GetMouseButtonDown(int b){return b==0?pressed:b==1 && right;}
        public static bool GetMouseButtonUp(int b){return b==0 && released;}
        public static bool GetMouseButton(int b){return b==0 && held;}
    }
}

namespace EMC.DlcGrid {
    class ILogicalButton {
        public bool pressed;
        public bool JustPressed(){return pressed;}
        public void ClaimPressEvent(){pressed=false;}
    }
    class T17StandaloneInputModule {
        public ILogicalButton m_SelectButton=new ILogicalButton(),m_CancelButton=new ILogicalButton();
        public Vector2 pad=Vector2.zero;
        public Vector2 GetRawMoveVector(){return pad;}
    }
    class EventSystem:UnityEngine.Object {
        public T17StandaloneInputModule currentInputModule=new T17StandaloneInputModule();
    }
    class SelectSaveDialog:UnityEngine.Object {
        public object CurrentGamepadUser=new object();
        public bool isActiveAndEnabled=true;
    }
    class FrontendDLCMenu:SelectSaveDialog {
        public EventSystem CachedEventSystem=new EventSystem();
        public bool m_bMenuIsEnabled=true;
        public int opens;
        public readonly CarouselRootMenu carousel=new CarouselRootMenu();
        public DlcSelectButton m_flippedCard;
        public DlcSelectButton flipped {
            get{return m_flippedCard;}
            set{SetFlippedCard(value,false);}
        }
        public readonly List<Card> entries=new List<Card>();
        public void OnPackSelected(DlcSelectButton card){opens++;SetFlippedCard(card,true);}
        public void SetFlippedCard(DlcSelectButton card,bool reselect){
            if(m_flippedCard)m_flippedCard.Flip(false);
            m_flippedCard=card;
            if(card)card.Flip(true);
        }
        public void Close(){
            if(flipped)SetFlippedCard(null,true);
            else m_bMenuIsEnabled=false;
        }
        public T[] GetComponentsInChildren<T>(bool includeInactive){return new T[0];}
    }
    static class LoadingScreenFlow { public static bool IsLoading=false; }
    static class T17DialogBoxManager { public static bool HasDialogsForGamer(object user){return false;} }
    class DlcSelectButton:UnityEngine.Object {
        public bool isActiveAndEnabled=true;
        public string name="";
        public GameObject gameObject=new GameObject{activeSelf=true},m_back=new GameObject();
        public UnityEngine.UI.Selectable Button=new UnityEngine.UI.Selectable();
        public CarouselRootMenu m_rootMenu;
        public RectTransform transform=new RectTransform(760);
        public T GetComponent<T>() where T:class{return gameObject.group as T;}
        public void Flip(bool back){m_back.SetActive(back);Button.interactable=!back;}
    }
    class CarouselRootMenu:UnityEngine.Object {
        public readonly UnityEngine.UI.T17GridLayoutGroup grid=new UnityEngine.UI.T17GridLayoutGroup();
        public readonly RectTransform transform=new RectTransform(1600);
        public bool isActiveAndEnabled=true,freezeLayout=false;
        public int rebuilds,moves,lerps,stops;
        public Coroutine m_buttonLerp=null,m_deselectMenu=null,m_dragCentering=null;
        readonly List<DlcSelectButton> order=new List<DlcSelectButton>();
        DlcSelectButton current;
        float Step {get{return grid.cellSize.x+grid.spacing.x;}}
        float Center {get{return (transform.rect.width-grid.cellSize.x)*.5f;}}
        public CarouselRootMenu(){transform.rebuild=Rebuild;}
        public T GetComponent<T>() where T:class{return grid as T;}
        public DlcSelectButton GetCurrentButton(){return current;}
        public void StopCoroutine(Coroutine previous){stops++;}
        public Coroutine StartCoroutine(System.Collections.IEnumerator routine){
            return routine.MoveNext()?new Coroutine():null;
        }
        public void Bind(DlcSelectButton[] slots){
            bool initial=order.Count==0;
            order.RemoveAll(slot=>Array.IndexOf(slots,slot)<0);
            foreach(var slot in slots){
                slot.m_rootMenu=this;
                if(!order.Contains(slot))order.Add(slot);
            }
            if(initial)Place();
        }
        void Place(){
            for(int i=0;i<order.Count;i++)order[i].transform.x=grid.padding.left+i*Step-Center;
        }
        void Rebuild(){
            rebuilds++;
            if(freezeLayout)return;
            grid.padding.left=grid.ourPadding.left;
            Place();
        }
        public System.Collections.IEnumerator LerpToButton(DlcSelectButton card,bool instant){
            if(!instant)throw new NotSupportedException("Only the instant carousel path is simulated.");
            if(Step<=0)throw new InvalidOperationException("Invalid carousel spacing.");
            lerps++;
            current=card;
            // In mouse mode the native carousel enables all outer buttons,
            // including the selected one if centering an already flipped card.
            foreach(var slot in order)slot.Button.interactable=true;
            grid.ourPadding.left=Mathf.RoundToInt(Center-order.IndexOf(card)*Step);
            m_buttonLerp=null;
            // The game's ForceRefresh marks the layout dirty. RecenterMenu reads
            // the last applied padding and can overwrite the pending target.
            int old=grid.padding.left;
            float left=old;
            while(Math.Abs(left)>Step){
                int index=old<0?0:order.Count-1;
                var edge=order[index];
                order.RemoveAt(index);
                order.Insert(old<0?order.Count:0,edge);
                int direction=old<0?1:-1;
                grid.ourPadding.left=old+direction*Mathf.RoundToInt(Step);
                left+=direction*Step;
                moves++;
            }
            yield break;
        }
    }
    class Card {
        internal DlcSelectButton Slot=new DlcSelectButton();
        internal Listing Info;
        internal Sprite Cover=new Sprite(),Frame=new Sprite(),Banner=new Sprite();
        internal string Caption="";
        internal Font TitleFont=new Font();
        internal static List<Card> Collect(FrontendDLCMenu menu){return new List<Card>(menu.entries);}
        internal static DlcSelectButton[] Slots(FrontendDLCMenu menu){
            var slots=menu.entries.ConvertAll(card=>card.Slot).ToArray();
            for(int i=0;i<slots.Length;i++)slots[i].name=menu.entries[i].Info.Title;
            menu.carousel.Bind(slots);
            return slots;
        }
    }

    // Preserve CanvasArt's screen conversion and last-hit-wins behaviour. Test events
    // go through the actual positions emitted by BrowserView, not fixed pixels.
    class CanvasArt:IDisposable {
        public readonly GameObject Root=new GameObject();
        public float Scale,Width,Height,ScreenWidth;
        struct Hit { public int id; public float x,y,w,h; }
        readonly List<Hit> hits=new List<Hit>();
        readonly Dictionary<string,Vector3> labels=new Dictionary<string,Vector3>();
        public void Begin(){
            hits.Clear();labels.Clear();
            Scale=Math.Min(Screen.height/900f,Screen.width/1020f);
            ScreenWidth=Screen.width/Scale;Height=Screen.height/Scale;Width=Math.Min(ScreenWidth,1740);
        }
        public void End(){}
        public void BlockInput(){hits.Clear();}
        public void Target(int id,float x,float y,float w,float h){
            if(w<=0 || h<=0)throw new Exception("Empty hit area "+id);
            hits.Add(new Hit{id=id,x=x,y=y,w=w,h=h});
        }
        public Vector2 Point(Vector3 p){
            return new Vector2((p.x-Screen.width*.5f)/Scale+Width*.5f,(Screen.height*.5f-p.y)/Scale+450);
        }
        public int At(Vector3 screen){
            var p=Point(screen);
            for(int i=hits.Count-1;i>=0;i--){
                Hit a=hits[i];
                if(p.x>=a.x && p.x<a.x+a.w && p.y>=a.y && p.y<a.y+a.h)return a.id;
            }
            return 0;
        }
        Vector3 ScreenPos(float x,float y){
            return new Vector3((x-Width*.5f)*Scale+Screen.width*.5f,Screen.height*.5f-(y-450)*Scale);
        }
        public Vector3 TargetPos(int id,float fraction=.5f){
            foreach(Hit a in hits)if(a.id==id){
                var p=ScreenPos(a.x+a.w*fraction,a.y+a.h*.5f);
                if(At(p)!=id || p.x<0 || p.y<0 || p.x>=Screen.width || p.y>=Screen.height)
                    throw new Exception("Unreachable hit area "+id);
                return p;
            }
            throw new Exception("Missing hit area "+id);
        }
        public bool IsSeparate(int id){
            foreach(Hit a in hits)if(a.id==id){
                foreach(Hit b in hits)if(b.id!=id && a.x<b.x+b.w && b.x<a.x+a.w &&
                    a.y<b.y+b.h && b.y<a.y+a.h)return false;
                return true;
            }
            return false;
        }
        public bool Shows(string text){return labels.ContainsKey(text);}
        public Vector3 LabelPos(string text){
            if(!Shows(text))throw new Exception("Missing "+text+" in "+string.Join(", ",labels.Keys));
            return labels[text];
        }
        public void Paper(Sprite art,string color,float x,float y,float w,float h){}
        public UnityEngine.UI.Text Label(string value,float x,float y,float w,float h,int size,string color,
            bool heavy=true,TextAnchor align=TextAnchor.MiddleLeft,int min=0){
            labels[value]=ScreenPos(x+w/2,y+h/2);
            return new UnityEngine.UI.Text();
        }
        public void Dispose(){Root.SetActive(false);}
    }
}

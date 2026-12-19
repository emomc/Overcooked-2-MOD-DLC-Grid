using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Object=UnityEngine.Object;

namespace EMC.DlcGrid
{
    internal sealed class CanvasArt:IDisposable
    {
        internal readonly GameObject Root;
        internal float Scale,Width,Height,ScreenWidth;
        readonly Canvas canvas;
        readonly Font font;
        readonly Dictionary<string,Color> colors=new Dictionary<string,Color>();
        RectTransform page;
        readonly List<Image> papers=new List<Image>();
        readonly List<Text> labels=new List<Text>();
        int nextPaper,nextLabel,order;
        struct Hit {internal int Id; internal Rect Box;}
        readonly List<Hit> hits=new List<Hit>();
        internal CanvasArt(){
            Root=new GameObject("EMC • 附加内容",typeof(RectTransform),typeof(Canvas));
            Root.SetActive(false);
            canvas=Root.GetComponent<Canvas>();
            canvas.renderMode=RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder=31600;
            font=Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei UI","Microsoft YaHei","SimHei","Arial"},32);
            if(!font)throw new Exception("Menu font unavailable.");
        }
        Color Tint(string hex){
            Color c;
            if(!colors.TryGetValue(hex,out c)){
                uint n=Convert.ToUInt32(hex,16);
                if(hex.Length==6)n=(n<<8)|255;
                c=new Color32((byte)(n>>24),(byte)(n>>16),(byte)(n>>8),(byte)n);
                colors.Add(hex,c);
            }
            return c;
        }
        static void Place(RectTransform t,float x,float y,float w,float h){
            t.anchoredPosition=new Vector2(x,-y);
            t.sizeDelta=new Vector2(w,h);
        }
        static RectTransform Node(Transform parent,string name){
            var t=(RectTransform)new GameObject(name,typeof(RectTransform)).transform;
            t.SetParent(parent,false);
            t.pivot=t.anchorMin=t.anchorMax=new Vector2(0,1);
            return t;
        }
        // Reuse the visible rows. Moving the highlight never allocates a new canvas.
        T Rent<T>(List<T> pool,ref int index,string name,float x,float y,float w,float h) where T:Graphic {
            if(index==pool.Count){
                var item=Node(page,name).gameObject.AddComponent<T>();
                item.raycastTarget=false;
                pool.Add(item);
            }
            var graphic=pool[index++];
            graphic.gameObject.SetActive(true);
            var node=graphic.rectTransform;
            if(node.GetSiblingIndex()!=order)node.SetSiblingIndex(order);
            order++;
            Place(node,x,y,w,h);
            return graphic;
        }
        internal void Begin(){
            hits.Clear();order=nextPaper=nextLabel=0;
            Scale=Mathf.Min(Screen.height/900f,Screen.width/1020f);
            canvas.scaleFactor=Scale;
            ScreenWidth=Screen.width/Scale;Height=Screen.height/Scale;
            Width=Mathf.Min(ScreenWidth,1740);
            if(!page)page=Node(Root.transform,"Content");
            Place(page,(ScreenWidth-Width)*.5f,(Height-900)*.5f,Width,900);
        }
        internal void End(){
            for(int i=nextPaper;i<papers.Count;i++)papers[i].gameObject.SetActive(false);
            for(int i=nextLabel;i<labels.Count;i++)labels[i].gameObject.SetActive(false);
        }
        internal void Target(int id,float x,float y,float w,float h){
            hits.Add(new Hit{Id=id,Box=new Rect(x,y,w,h)});
        }
        internal void BlockInput(){hits.Clear();}
        internal Vector2 Point(Vector3 screen){
            return new Vector2((screen.x-Screen.width*.5f)/Scale+Width*.5f,(Screen.height*.5f-screen.y)/Scale+450);
        }
        internal int At(Vector3 screen){
            var p=Point(screen);
            for(int i=hits.Count-1;i>=0;i--)if(hits[i].Box.Contains(p))return hits[i].Id;
            return 0;
        }
        internal void Paper(Sprite art,string color,float x,float y,float w,float h){
            var im=Rent(papers,ref nextPaper,"Paper",x,y,w,h);
            im.color=Tint(color);im.sprite=art;
        }
        internal Text Label(string value,float x,float y,float w,float h,int size,string color,bool heavy=true,TextAnchor align=TextAnchor.MiddleLeft,int min=0){
            var field=Rent(labels,ref nextLabel,"Text",x,y,w,h);
            field.resizeTextForBestFit=false;field.font=font;field.supportRichText=false;
            field.fontStyle=heavy?FontStyle.Bold:FontStyle.Normal;field.fontSize=size;
            field.alignment=align;field.color=Tint(color);field.text=value;
            field.horizontalOverflow=HorizontalWrapMode.Wrap;
            if(min>0){field.resizeTextMinSize=min;field.resizeTextMaxSize=size;field.resizeTextForBestFit=true;}
            return field;
        }
        public void Dispose(){
            if(Root){Root.SetActive(false);Object.Destroy(Root);}
            if(font)Object.Destroy(font);
        }
    }
}

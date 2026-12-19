using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace EMC.DlcGrid
{
    internal sealed class Card {
        internal DlcSelectButton Slot;
        internal Listing Info;
        internal Sprite Cover,Frame,Banner;
        internal string Caption;
        internal Font TitleFont;
        static readonly Dictionary<string,FieldInfo> fields=new Dictionary<string,FieldInfo>();
        static T Read<T>(DlcSelectButton slot,string name) where T:class {
            FieldInfo field;
            if(!fields.TryGetValue(name,out field))fields[name]=field=AccessTools.Field(typeof(DlcSelectButton),name);
            if(field==null)throw new MissingFieldException(name);
            return field.GetValue(slot) as T;
        }
        static string Text(T17Text label){
            if(!label)return "";
            string s=(label.text??"").Trim();
            return s.StartsWith("MT[",StringComparison.OrdinalIgnoreCase)?"":s;
        }
        internal static DlcSelectButton[] Slots(FrontendDLCMenu owner){
            return (DlcSelectButton[])AccessTools.Field(typeof(FrontendDLCMenu),"m_cardButtons").GetValue(owner);
        }
        internal static List<Card> Collect(FrontendDLCMenu owner){
            var slots=Slots(owner);
            var list=new List<Card>();
            var listings=new List<Listing>();
            var ids=new List<int>();
            foreach(var slot in slots){
                if(!slot || !slot.gameObject.activeSelf || !slot.m_rootMenu)continue;
                var data=Read<DLCFrontendData>(slot,"m_dlcData");
                var title=Text(Read<T17Text>(slot,"m_titleTextBack"));
                if(title.Length==0)title=Text(Read<T17Text>(slot,"m_titleTextFront"));
                if(title.Length==0 && data)title=data.name;
                if(title.Length==0)continue;
                var card=new Card();
                card.Slot=slot;
                var image=Read<Image>(slot,"m_imageFront");
                card.Cover=image?image.sprite:null;
                var front=Read<GameObject>(slot,"m_front");
                var frame=front?front.GetComponent<Image>():null;
                card.Frame=frame?frame.sprite:null;
                var label=Read<T17Text>(slot,"m_titleTextFront");
                card.Caption=label && label.gameObject.activeSelf?Text(label):"";
                if(label){
                    var strip=label.transform.parent.Find("TitleBacker");
                    var banner=strip?strip.GetComponent<Image>():null;
                    card.Banner=banner?banner.sprite:null;
                    card.TitleFont=label.font;
                }
                var kind=Listing.SourceGroup(data?data.name:null,data && data.m_type==DLCType.Avatars);
                string key=CardIdentity.Key(data?data.name:null,data?data.m_DLCID.ToString():null,title);
                card.Info=new Listing(key,title,kind);
                listings.Add(card.Info);ids.Add(slot.GetInstanceID());
                list.Add(card);
            }
            CardIdentity.Disambiguate(listings,ids);
            // The carousel changes sibling order as it turns. Keep the configured order.
            return list;
        }
    }
}

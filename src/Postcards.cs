using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace EMC.DlcGrid
{
    // The game still owns the flip animation, action buttons and child dialogs.
    internal sealed class Postcards:IDisposable {
        sealed class Visibility {
            public readonly CanvasGroup Group;
            readonly bool added,raycasts;
            readonly float opacity;
            public Visibility(DlcSelectButton card) {
                Group=card.GetComponent<CanvasGroup>();
                if(!Group){Group=card.gameObject.AddComponent<CanvasGroup>();added=true;}
                opacity=Group.alpha;raycasts=Group.blocksRaycasts;
            }
            public void Show(bool visible) {
                if(!Group)return;
                Group.alpha=visible?1f:0f;
                Group.blocksRaycasts=visible;
            }
            public void Restore() {
                if(!Group)return;
                Group.alpha=opacity;Group.blocksRaycasts=raycasts;
                if(added)UnityEngine.Object.Destroy(Group);
            }
        }
        readonly Dictionary<DlcSelectButton,Visibility> slots=new Dictionary<DlcSelectButton,Visibility>();
        static readonly FieldInfo flipped=AccessTools.Field(typeof(FrontendDLCMenu),"m_flippedCard");
        static readonly FieldInfo back=AccessTools.Field(typeof(DlcSelectButton),"m_back");
        static readonly FieldInfo[] motions={
            AccessTools.Field(typeof(CarouselRootMenu),"m_buttonLerp"),
            AccessTools.Field(typeof(CarouselRootMenu),"m_dragCentering"),
            AccessTools.Field(typeof(CarouselRootMenu),"m_deselectMenu")
        };
        static readonly MethodInfo center=AccessTools.Method(typeof(CarouselRootMenu),"LerpToButton");
        static readonly MethodInfo choose=AccessTools.Method(typeof(FrontendDLCMenu),"OnPackSelected");
        static readonly MethodInfo flip=AccessTools.Method(typeof(FrontendDLCMenu),"SetFlippedCard");
        internal DlcSelectButton Flipped(FrontendDLCMenu menu){
            return flipped.GetValue(menu) as DlcSelectButton;
        }
        internal void Bind(FrontendDLCMenu owner) {
            foreach(var slot in Card.Slots(owner)) {
                if(!slot)continue;
                Visibility mask;
                if(!slots.TryGetValue(slot,out mask) || !mask.Group)slots[slot]=new Visibility(slot);
            }
            Reveal(Flipped(owner));
        }
        void Reveal(DlcSelectButton selected) {
            foreach(var entry in slots)entry.Value.Show(entry.Key==selected);
        }
        static bool Centered(DlcSelectButton card,out float offset) {
            var frame=card.transform as RectTransform;
            var root=card.m_rootMenu.transform as RectTransform;
            offset=float.NaN;
            if(!frame || !root || frame.rect.width<=0 || root.rect.width<=0)return false;
            // Use the outer slot. The animated face can be edge-on during a flip.
            offset=root.InverseTransformPoint(frame.TransformPoint(frame.rect.center)).x-root.rect.center.x;
            return Mathf.Abs(offset)<=Mathf.Min(frame.rect.width*.35f,root.rect.width*.18f);
        }
        static bool Center(DlcSelectButton card) {
            var carousel=card.m_rootMenu;
            var grid=carousel.GetComponent<T17GridLayoutGroup>();
            var rect=carousel.transform as RectTransform;
            if(!grid || !rect || grid.cellSize.x+grid.spacing.x<=0)return false;
            foreach(var field in motions) {
                var previous=field==null?null:field.GetValue(carousel) as Coroutine;
                if(previous==null)continue;
                carousel.StopCoroutine(previous);
                field.SetValue(carousel,null);
            }
            // Instant LerpToButton writes ourPadding, then RecenterMenu reads
            // padding before the next layout pass. A stale value over one cell
            // rotates siblings and overwrites the new target. Neutralize just
            // that old applied offset, then flush the carousel's layout now.
            grid.padding.left=0;
            var animation=(System.Collections.IEnumerator)center.Invoke(carousel,new object[]{card,true});
            carousel.StartCoroutine(animation);
            LayoutRebuilder.ForceRebuildLayoutImmediate(rect);
            float offset;
            if(carousel.GetCurrentButton()==card && Centered(card,out offset))return true;
            Debug.LogWarning("[EMC.Grid] Carousel could not center "+card.name+" (left="+grid.padding.left+").");
            return false;
        }
        static bool Active(DlcSelectButton card) {
            return card && card.isActiveAndEnabled && card.m_rootMenu && card.m_rootMenu.isActiveAndEnabled;
        }
        internal bool Open(FrontendDLCMenu owner,DlcSelectButton card) {
            if(!Active(card) || !Center(card))return false;
            Reveal(card);
            choose.Invoke(owner,new object[]{card});
            return Flipped(owner)==card && CheckDetail(card);
        }
        internal bool CheckDetail(DlcSelectButton card) {
            if(!Active(card) || card.m_rootMenu.GetCurrentButton()!=card)return false;
            var face=back.GetValue(card) as GameObject;
            Visibility mask;
            if(!face || !face.activeInHierarchy || !slots.TryGetValue(card,out mask) || !mask.Group)return false;
            if(mask.Group.alpha<=.01f || !mask.Group.blocksRaycasts)mask.Show(true);
            float offset;
            if(Centered(card,out offset))return true;
            // A refresh can change the active sibling order while details are
            // open. Repair positioning without replaying a click or selecting
            // the first action over the player's current selection.
            Debug.LogWarning("[EMC.Grid] Repositioning "+card.name+" (offset="+offset+").");
            if(!Center(card))return false;
            card.Button.interactable=false;
            return true;
        }
        internal void ReturnToGrid(FrontendDLCMenu owner) {
            if(Flipped(owner))flip.Invoke(owner,new object[]{null,false});
            Reveal(null);
        }
        public void Dispose() {
            foreach(var entry in slots.Values)entry.Restore();
            slots.Clear();
        }
    }
}

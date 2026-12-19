using System;
using System.Collections.Generic;

namespace EMC.DlcGrid
{
    // Show whole labels. A new group or a longer name must not push the
    // new group button off screen, even if every tab needs a scroll step of its own.
    internal sealed class TabStrip
    {
        internal const float Gap=7,Arrow=43;
        internal int First,End;
        internal bool Overflow;
        internal readonly List<float> Widths=new List<float>();
        float available;
        static float Width(string label,int total){
            float width=42+total.ToString().Length*14;
            foreach(char ch in label)width+=ch>255?24:17;
            return Math.Min(352,Math.Max(116,width));
        }
        void Fit(){
            float used=0;
            End=First;
            while(End<Widths.Count && used+Widths[End]<=available){
                used+=Widths[End]+Gap;End++;
            }
        }
        internal void Layout(Library lib,Dictionary<string,int> totals,float space,int reveal){
            Widths.Clear();
            float full=-Gap;
            foreach(string id in lib.Tabs){
                float width=Width(lib.Name(id),totals[id]);
                Widths.Add(width);full+=width+Gap;
            }
            Overflow=full>space;
            available=space-(Overflow?2*Arrow:0);
            if(!Overflow)First=0;
            First=Math.Max(0,Math.Min(First,Widths.Count-1));
            if(reveal>=0 && reveal<First)First=reveal;
            Fit();
            while(reveal>=End && End<Widths.Count){First++;Fit();}
            // Fill the last page from the right when possible.
            if(End==Widths.Count){
                float sum=-Gap;
                for(int i=End-1;i>=0;i--){
                    sum+=Widths[i]+Gap;
                    if(sum>available)break;
                    First=i;
                }
            }
        }
    }
}

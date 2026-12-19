using System;
using System.Collections.Generic;
using System.Text;

namespace EMC.DlcGrid
{
    internal enum Group { All, Levels, Chefs, Emc, Community }

    internal static class Groups
    {
        internal static readonly string[] Names={"全部","关卡","厨师","EMC扩展","社区扩展"};
        internal static readonly string[] Ids={Library.All,Library.Levels,Library.Chefs,Library.Emc,Library.Community};
    }

    // Native IDs survive translated captions. An unidentifiable duplicate is
    // usable this session, but cannot inherit another card's saved settings.
    internal static class CardIdentity
    {
        internal static string Key(string source,string number,string title){
            if(!string.IsNullOrEmpty(source) && !string.IsNullOrEmpty(number))
                return "dlc/"+source+"/"+number;
            switch(Listing.Fold(title)){
                case "晴湾冰淇淋店":case "sunnybay":return "addon/sunnybay";
                case "更多关卡":case "morelevels":return "addon/morelevels";
                default:return "title/"+title.Trim();
            }
        }
        internal static void Disambiguate(List<Listing> entries,List<int> slots){
            var seen=new Dictionary<string,int>();
            foreach(var e in entries){
                int n;seen.TryGetValue(e.Key,out n);seen[e.Key]=n+1;
            }
            for(int i=0;i<entries.Count;i++){
                var e=entries[i];
                if(seen[e.Key]>1)e.Key="?"+slots[i]+"/"+e.Key;
            }
        }
    }

    // No DLC list is synthesized here. These optional search aliases apply only
    // to entries actually offered by the current menu.
    internal sealed class Listing
    {
        internal string Key;
        internal readonly string Title,Subtitle,Text;
        internal readonly Group Kind;
        // Native entries use DLC01, DLC02, ... or CombinedDLC. A spare slot
        // has no metadata, so an unknown add-on must not inherit EMC branding.
        internal static Group SourceGroup(string source,bool avatars){
            if(string.IsNullOrEmpty(source))return Group.Community;
            if(source.StartsWith("DLC_EMC_",StringComparison.OrdinalIgnoreCase) ||
               source.StartsWith("EMC.",StringComparison.OrdinalIgnoreCase))return Group.Emc;
            if(!source.Equals("CombinedDLC",StringComparison.OrdinalIgnoreCase)){
                if(!source.StartsWith("DLC",StringComparison.OrdinalIgnoreCase) || source.Length==3)return Group.Community;
                for(int i=3;i<source.Length;i++)if(source[i]<'0' || source[i]>'9')return Group.Community;
            }
            return avatars?Group.Chefs:Group.Levels;
        }
        internal Listing(string key,string name,Group kind)
        {
            Key=key;
            string zh="",extra="";
            switch(Fold(name)){
                case "toomanycooks":zh="厨师大集合";extra="厨师包 太多厨师";break;
                case "surfnturf":zh="海岛度假";extra="海岛冲浪 冲浪 海滩 海陆大餐 surf and turf";break;
                case "campfirecookoff":zh="篝火野炊";extra="野营 露营 篝火烹饪";break;
                case "allatsea":zh="航海厨师";extra="海上厨师 海洋";break;
                case "nightofthehangryhorde":zh="饥饿部落之夜";extra="僵尸 丧尸 夜晚 城堡 防守";break;
                case "carnivalofchaos":zh="混乱嘉年华";extra="马戏团 游乐园 狂欢";break;
                case "节庆更新":case "seasonalupdates":zh="节庆更新";name="Seasonal Updates";extra="季节更新 节日 春节 圣诞 中秋";break;
                case "更多关卡":case "morelevels":zh="更多关卡";name="More Levels";extra="diylevel 自定义 创意工坊";kind=Group.Community;break;
                case "晴湾冰淇淋店":case "sunnybay":zh="晴湾冰淇淋店";name="Sunny Bay";extra="冰激凌 冰淇凌 ice cream qingwan 潮汐浮岛 缤纷果园 脆脆码头 甜酱小站";kind=Group.Emc;break;
            }
            Kind=kind;
            string category=Groups.Names[(int)kind];
            if(kind==Group.Emc)extra+=" 自制";
            if(kind==Group.Community)extra+=" 自制 community";
            Title=zh.Length==0?name:zh;
            Subtitle=zh.Length==0?category:name;
            Text=Fold(Title+" "+Subtitle+" "+category+" "+extra);
        }
        internal static string Fold(string value){
            var s=new StringBuilder();
            foreach(char raw in value){
                char c=raw>='\uff01' && raw<='\uff5e'?(char)(raw-0xfee0):raw;
                if(char.IsLetterOrDigit(c))s.Append(char.ToLowerInvariant(c));
            }
            return s.ToString();
        }
    }

    internal sealed class Catalog
    {
        internal readonly List<Listing> Items=new List<Listing>();
        internal readonly List<int> Results=new List<int>();
        readonly Library lib;
        internal readonly Dictionary<string,int> Totals=new Dictionary<string,int>();
        readonly List<int> candidates=new List<int>();
        internal int Columns=4,Top,Cursor;
        internal string Query="",Filter=Library.All;
        internal bool HasCandidate {get{return candidates.Count!=0;}}
        internal int Rows {get{return (Results.Count+Columns-1)/Columns;}}
        internal int Current {get{return Results.Count==0?-1:Results[Cursor];}}
        internal int First {get{return Top*Columns;}}
        internal int Visible {get{return Math.Min(Columns*2,Results.Count-First);}}
        internal Catalog(Library state){lib=state;}
        internal static int ColumnCount(float ratio,int count){
            if(ratio<1.43f)return 3;
            return ratio>=1.66f && count>8?5:4;
        }
        internal void Layout(float ratio){Columns=ColumnCount(ratio,Items.Count);Keep();}
        // A refresh can change enumeration order or omit disabled mods. Only
        // append new arrivals, preserving each list's missing and hidden slots.
        internal void Observe(){
            foreach(string id in Groups.Ids){
                var keys=new List<string>();
                foreach(var item in Items)
                    if(id==Library.All || Groups.Ids[(int)item.Kind]==id)keys.Add(item.Key);
                lib.Observe(id,keys);
            }
        }
        internal void Apply(string query,string filter,string preferred){
            Query=query;
            Filter=filter==Library.Hidden || lib.Tabs.Contains(filter)?filter:Library.All;
            Results.Clear();Totals.Clear();candidates.Clear();Cursor=Top=0;
            var words=query.Split(new[]{' ','\t','\u3000'},StringSplitOptions.RemoveEmptyEntries);
            for(int i=0;i<words.Length;i++)words[i]=Listing.Fold(words[i]);
            var matches=new Dictionary<string,int>();
            for(int i=0;i<Items.Count;i++){
                var item=Items[i];
                bool ok=true;
                foreach(var term in words)if(!item.Text.Contains(term)){ok=false;break;}
                if(ok)matches.Add(item.Key,i);
            }
            foreach(string id in lib.Tabs)Project(id,matches,preferred);
            Project(Library.Hidden,matches,preferred);
            Keep();
        }
        void Project(string id,Dictionary<string,int> matches,string preferred){
            int count=0;
            foreach(string key in lib.Order(id)){
                int index;
                if(!matches.TryGetValue(key,out index))continue;
                if((id==Library.Levels || id==Library.Chefs || id==Library.Emc || id==Library.Community) &&
                   Groups.Ids[(int)Items[index].Kind]!=id)continue;
                bool hidden=lib.IsHidden(key);
                if(hidden && id!=Library.Hidden && Query.Trim().Length==0)continue;
                count++;
                if(Filter!=id)continue;
                if(preferred==key)Cursor=Results.Count;
                if(!hidden)candidates.Add(Results.Count);
                Results.Add(index);
            }
            Totals[id]=count;
        }
        internal bool Pick(Random rng){
            if(!HasCandidate)return false;
            Select(candidates[rng.Next(candidates.Count)]);
            return true;
        }
        void Keep(){
            Cursor=Math.Max(0,Math.Min(Cursor,Results.Count-1));
            Top=Math.Max(0,Math.Min(Top,Rows-2));
            int row=Cursor/Columns;
            if(row<Top)Top=row;
            if(row>Top+1)Top=row-1;
        }
        internal void Select(int index){Cursor=index;Keep();}
        internal void Move(int dx,int dy){
            if(dx!=0)Select(Cursor+dx);
            else if(dy!=0){
                int row=Math.Max(0,Math.Min(Rows-1,Cursor/Columns+dy));
                Select(row*Columns+Cursor%Columns);
            }
        }
        internal void Scroll(int rows){
            int dest=Math.Max(0,Math.Min(Rows-2,Top+rows));
            if(dest==Top)return;
            Cursor+=(dest-Top)*Columns;Top=dest;Keep();
        }
    }
}

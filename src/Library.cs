using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace EMC.DlcGrid
{
    // Each list contains stable card keys, never carousel positions. Missing
    // and hidden keys stay in place even while the grid cannot display them.
    internal sealed class Library
    {
        internal const string All="all", Levels="levels", Chefs="chefs", Emc="emc",
            Community="community", Favorites="favorites", Recent="recent", Hidden="hidden";
        static readonly string[] defaults={All,Levels,Chefs,Emc,Community,Favorites,Recent};
        static readonly Dictionary<string,string> labels=new Dictionary<string,string>{
            {All,"全部"},{Levels,"关卡"},{Chefs,"厨师"},{Emc,"EMC扩展"},{Community,"社区扩展"},
            {Favorites,"我的收藏"},{Recent,"最近查看"},{Hidden,"已隐藏"}
        };
        internal readonly List<string> Tabs=new List<string>(defaults);
        readonly Dictionary<string,string> names=new Dictionary<string,string>();
        readonly Dictionary<string,List<string>> orders=new Dictionary<string,List<string>>();
        readonly List<Action> history=new List<Action>();

        internal Library(){
            foreach(string id in labels.Keys)orders.Add(id,new List<string>());
        }
        internal string Name(string id){
            string name;
            return id!=null && (labels.TryGetValue(id,out name) || names.TryGetValue(id,out name))?name:"";
        }
        internal bool Custom(string id){return id!=null && names.ContainsKey(id);}
        internal List<string> Order(string id){
            List<string> list;
            return id!=null && orders.TryGetValue(id,out list)?list:new List<string>();
        }
        internal bool IsHidden(string key){return orders[Hidden].Contains(key);}
        internal bool Favorite(string key){return orders[Favorites].Contains(key);}

        // Record only the manual change. New arrivals and detail visits after
        // it are independent and must survive undo.
        void Remember(Action restore){
            if(history.Count==32)history.RemoveAt(0);
            history.Add(restore);
        }
        internal bool CanUndo {get{return history.Count!=0;}}
        internal bool Undo(){
            if(!CanUndo)return false;
            int i=history.Count-1;
            history[i]();
            history.RemoveAt(i);
            return true;
        }
        static void Append(List<string> list,IEnumerable<string> keys){
            if(keys==null)return;
            foreach(string key in keys)if(!string.IsNullOrEmpty(key) && !list.Contains(key))list.Add(key);
        }
        internal void Observe(string id,IEnumerable<string> keys){
            if(id==All || id==Levels || id==Chefs || id==Emc || id==Community)Append(orders[id],keys);
        }
        internal bool Visit(string key){
            var list=orders[Recent];
            if(string.IsNullOrEmpty(key) || list.Count!=0 && list[0]==key)return false;
            list.Remove(key);list.Insert(0,key);
            return true;
        }
        string ValidName(string value,string except){
            if(string.IsNullOrEmpty(value))return null;
            foreach(char c in value)if(char.IsControl(c) || c=='\u2028' || c=='\u2029')return null;
            value=value.Trim();
            if(value.Length==0)return null;
            for(int i=0,n=0;i<value.Length;i++){
                if(++n>12)return null;
                if(char.IsSurrogate(value[i])){
                    if(!char.IsSurrogatePair(value,i))return null;
                    i++;
                }
            }
            foreach(string label in labels.Values)
                if(value.Equals(label,StringComparison.OrdinalIgnoreCase))return null;
            foreach(var pair in names)
                if(pair.Key!=except && value.Equals(pair.Value,StringComparison.OrdinalIgnoreCase))return null;
            return value;
        }
        void Remove(string id){Tabs.Remove(id);names.Remove(id);orders.Remove(id);}
        internal string Create(string name){return Create(name,null);}
        internal string Create(string name,IEnumerable<string> keys){
            name=ValidName(name,null);
            if(name==null)return null;
            string id="g"+Guid.NewGuid().ToString("N");
            var list=new List<string>();
            Append(list,keys);
            Tabs.Add(id);names.Add(id,name);orders.Add(id,list);
            Remember(delegate{Remove(id);});
            return id;
        }
        internal bool Rename(string id,string name){
            if(!Custom(id))return false;
            name=ValidName(name,id);
            string old=names[id];
            if(name==null || name==old)return false;
            names[id]=name;
            Remember(delegate{names[id]=old;});
            return true;
        }
        internal bool Delete(string id){
            if(!Custom(id))return false;
            string name=names[id];
            var list=orders[id];
            int i=Tabs.IndexOf(id);
            Remove(id);
            Remember(delegate{Tabs.Insert(i,id);names.Add(id,name);orders.Add(id,list);});
            return true;
        }
        internal bool Members(string id,IEnumerable<string> keys,bool add){
            if(keys==null || !(id==Favorites || id==Hidden || Custom(id)))return false;
            var old=orders[id];
            var next=new List<string>(old);
            if(add)Append(next,keys);
            else foreach(string key in keys)next.Remove(key);
            if(next.Count==old.Count)return false;
            orders[id]=next;
            Remember(delegate{orders[id]=old;});
            return true;
        }
        bool Move(List<string> list,string key,int index){
            int old=list.IndexOf(key);
            if(old<0 || old==index || index<0 || index>=list.Count)return false;
            list.RemoveAt(old);list.Insert(index,key);
            Remember(delegate{list.Remove(key);list.Insert(old,key);});
            return true;
        }
        internal bool MoveTab(string id,int targetIndex){return Move(Tabs,id,targetIndex);}
        internal bool MoveCard(string id,string key,string target,bool after){
            if(id==Recent || id==Hidden || key==target)return false;
            var list=Order(id);
            int from=list.IndexOf(key),to=list.IndexOf(target);
            if(from<0 || to<0)return false;
            return Move(list,key,to+(after?1:0)-(from<to?1:0));
        }

        // One tab per line in display order. Encode variable fields so names
        // and third-party identifiers cannot be mistaken for delimiters.
        const string Format="EMC.DlcGrid/1";
        static readonly UTF8Encoding utf8=new UTF8Encoding(false,true);
        static string Encode(string value){return Convert.ToBase64String(utf8.GetBytes(value));}
        static string Decode(string value){return utf8.GetString(Convert.FromBase64String(value));}
        void WriteRow(TextWriter writer,string id){
            writer.Write(id);
            if(Custom(id))writer.Write("\t"+Encode(names[id]));
            foreach(string key in orders[id])if(key[0]!='?')writer.Write("\t"+Encode(key));
            writer.WriteLine();
        }
        static Library Read(string path){
            var state=new Library();
            state.Tabs.Clear();
            using(var reader=new StreamReader(path,utf8,false)){
                string header=reader.ReadLine();
                if(header!=Format){
                    if(header!=null && header.StartsWith("EMC.DlcGrid/",StringComparison.Ordinal))
                        throw new NotSupportedException("不支持此布局版本，已保留原文件");
                    throw new FormatException();
                }
                string line;
                while((line=reader.ReadLine())!=null){
                    var fields=line.Split('\t');
                    string id=fields[0];
                    int first=1;
                    if(state.Tabs.Contains(id))throw new FormatException();
                    if(!labels.ContainsKey(id)){
                        if(fields.Length<2 || id.Length!=33 || id[0]!='g' ||
                            new Guid(id.Substring(1)).ToString("N")!=id.Substring(1))throw new FormatException();
                        string name=state.ValidName(Decode(fields[first++]),null);
                        if(name==null)throw new FormatException();
                        state.names.Add(id,name);
                        state.orders.Add(id,new List<string>());
                    }
                    var list=state.orders[id];
                    for(int i=first;i<fields.Length;i++){
                        string key=Decode(fields[i]);
                        if(key.Length==0 || key[0]=='?' || list.Contains(key))throw new FormatException();
                        list.Add(key);
                    }
                    if(id==Hidden)break;
                    state.Tabs.Add(id);
                }
                if(line==null || reader.ReadLine()!="END" || reader.ReadLine()!=null)throw new FormatException();
                foreach(string id in defaults)if(!state.Tabs.Contains(id))throw new FormatException();
            }
            return state;
        }
        bool protectBackup,readOnly;
        internal static Library Load(string path,out string error){
            error=null;
            string backup=path+".bak";
            if(!File.Exists(path) && !File.Exists(backup))return new Library();
            try{return Read(path);}
            catch(NotSupportedException ex){error=ex.Message;return new Library{readOnly=true};}
            catch(Exception ex){error="布局读取失败，使用默认设置。"+ex.Message;}
            if(File.Exists(backup)){
                try{
                    var state=Read(backup);
                    state.protectBackup=true;
                    error="已从上一次保存的备份恢复布局";
                    return state;
                }catch(Exception ex){error+=" "+ex.Message;}
            }
            return new Library{protectBackup=true};
        }
        internal bool Save(string path,out string error){
            error=null;
            if(readOnly){error="不支持此布局版本，已保留原文件";return false;}
            string temp=null;
            try{
                path=Path.GetFullPath(path);
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
                using(var writer=new StreamWriter(temp,false,utf8)){
                    writer.WriteLine(Format);
                    foreach(string id in Tabs)WriteRow(writer,id);
                    WriteRow(writer,Hidden);
                    writer.WriteLine("END");
                }
                // Never rotate a corrupt primary over the good backup on recovery.
                if(File.Exists(path))File.Replace(temp,path,protectBackup?null:path+".bak");
                else File.Move(temp,path);
                protectBackup=false;
                return true;
            }catch(Exception ex){
                error=ex.Message;
                if(temp!=null)try{File.Delete(temp);}catch(IOException){}catch(UnauthorizedAccessException){}
                return false;
            }
        }
    }
}

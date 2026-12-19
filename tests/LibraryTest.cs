using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using EMC.DlcGrid;

class LibraryTest {
    static int checks;
    static readonly string[] cards={"晴湾","冲浪","节庆"};
    static void Check(bool condition,string what){
        if(!condition)throw new Exception(what);
        checks++;
    }
    static void Expect(Library s,string id,params string[] expected){
        var actual=s.Order(id);
        Check(actual.Count==expected.Length,id+" size");
        for(int i=0;i<expected.Length;i++)Check(actual[i]==expected[i],id+" position "+i);
    }
    static void Groups(){
        var s=new Library();
        Check(!s.CanUndo && !s.Undo() && s.Tabs.Count==7 && !s.Tabs.Contains(Library.Hidden),"defaults");
        foreach(string id in s.Tabs){
            Check(!s.Custom(id) && !s.Rename(id,"改") && !s.Delete(id),"fixed group "+id);
            Check(s.Create(s.Name(id))==null,"reserved label "+id);
        }
        foreach(string name in new[]{null,"","   ","\t","a\nb","c\u2028d","emc扩展","已隐藏","1234567890123","\ud800"})
            Check(s.Create(name)==null,"invalid group name");
        string a=s.Create("  双人常玩  ",cards);
        string b=s.Create("四人挑战");
        Check(s.Custom(a) && s.Name(a)=="双人常玩" && s.Create(" 双人常玩")==null,"trim and deduplicate");
        Check(s.Rename(b,"Battle") && s.Create("battle")==null && !s.Rename(a,"BATTLE"),"case insensitive");
        Check(s.Rename(b,"12345678901\U0001f366") && s.Rename(b,"四人挑战"),"12 Unicode characters");
        Check(s.Members(b,new[]{"节庆","冲浪","晴湾","晴湾",null,""},true) && !s.Members(b,cards,true),"many groups");
        Expect(s,b,"节庆","冲浪","晴湾");
        Check(s.MoveTab(a,1) && s.Tabs[1]==a && s.Tabs[2]==Library.Levels,"mixed tabs");
        Check(!s.MoveTab(a,1) && !s.MoveTab(a,-1) && !s.MoveTab(a,s.Tabs.Count),"invalid moves");
        Check(s.MoveTab(Library.Favorites,0) && s.Tabs[0]==Library.Favorites && s.Undo(),"move favorite tab");
        Check(s.MoveCard(b,"晴湾","节庆",false),"own order");
        Expect(s,a,cards);
        Expect(s,b,"晴湾","节庆","冲浪");
        Check(s.Members(a,new[]{"晴湾"},false),"leave one group");
        Expect(s,b,"晴湾","节庆","冲浪");
        Check(s.Rename(a,"周末常玩") && s.Delete(a) && !s.Custom(a) && !s.Tabs.Contains(a),"remove group");
        Check(s.Undo() && s.Name(a)=="周末常玩" && s.Tabs[1]==a,"undo deletion");
        Expect(s,a,"冲浪","节庆");
        Check(s.Undo() && s.Name(a)=="双人常玩" && s.Undo(),"undo rename and membership");
        Expect(s,a,cards);
        Check(s.Undo(),"undo order after undoing membership");
        Expect(s,b,"节庆","冲浪","晴湾");
        string c=s.Create("新组",cards);
        Check(s.Undo() && !s.Custom(c),"create with members is one step");
        s=new Library();
        for(int i=0;i<35;i++)s.Create("分组"+i);
        int undone=0;
        while(s.Undo())undone++;
        Check(undone==32 && s.Tabs.Count==10,"bounded undo");
    }
    static void CardLists(){
        var s=new Library();
        s.Observe(Library.All,cards);s.Observe(Library.Levels,cards);
        s.Observe(Library.Favorites,cards);
        Check(!s.CanUndo && !s.Favorite("晴湾"),"only automatic categories observed");
        Check(!s.Members(Library.All,cards,false) && !s.Members(Library.Recent,cards,true),"no manual membership");
        Check(s.Members(Library.Favorites,cards,true) && s.Favorite("晴湾"),"favorites");
        Check(s.Members(Library.Hidden,cards,true) && s.IsHidden("晴湾") && s.Favorite("晴湾"),"bulk hide");
        Check(s.Visit("晴湾") && !s.Visit("晴湾") && s.Visit("节庆") && s.Visit("晴湾"),"recent");
        Expect(s,Library.Recent,"晴湾","节庆");
        Check(!s.MoveCard(Library.Recent,"节庆","晴湾",false) && !s.MoveCard(Library.Hidden,"晴湾","节庆",true),"automatic lists");
        Check(s.Undo() && s.Order(Library.Hidden).Count==0 && s.Favorite("晴湾"),"undo bulk after viewing");
        Expect(s,Library.Recent,"晴湾","节庆");
        Check(s.MoveCard(Library.Levels,"晴湾","节庆",true),"reorder one category");
        Expect(s,Library.All,cards);
        Expect(s,Library.Favorites,cards);
        s.Observe(Library.Levels,new[]{"节庆","更多","节庆"});
        Expect(s,Library.Levels,"冲浪","节庆","晴湾","更多");
        Check(s.Undo(),"undo without forgetting new, absent or recent items");
        Expect(s,Library.Levels,"晴湾","冲浪","节庆","更多");
        Expect(s,Library.Recent,"晴湾","节庆");
        Check(s.Members(Library.Hidden,cards,true) && s.Members(Library.Hidden,s.Order(Library.Hidden),false),"bulk restore");
        Expect(s,Library.Hidden);
        Expect(s,Library.All,cards);
        for(int from=0;from<cards.Length;from++)for(int to=0;to<cards.Length;to++){
            foreach(bool after in new[]{false,true}){
                var expected=new List<string>(cards);
                int index=to+(after?1:0)-(from<to?1:0);
                bool moved=from!=to && index!=from;
                Check(s.MoveCard(Library.All,cards[from],cards[to],after)==moved,"insert before/after");
                if(moved){
                    expected.RemoveAt(from);expected.Insert(index,cards[from]);
                    Expect(s,Library.All,expected.ToArray());
                    Check(s.Undo(),"undo move");
                }
                Expect(s,Library.All,cards);
            }
        }
    }
    static void Persistence(string path){
        string error;
        var s=Library.Load(path,out error);
        Check(error==null && !File.Exists(path),"no write on missing config");
        const string raw="third-party:\t:/\r\n原名";
        var keys=new[]{"晴湾","?ambiguous","冲浪","节庆",raw};
        s.Observe(Library.All,keys);
        s.Observe(Library.Community,keys);
        string a=s.Create("双人常玩",keys),b=s.Create("四人挑战",cards);
        s.MoveCard(b,"晴湾","节庆",true);
        s.MoveTab(a,1);
        s.Members(Library.Favorites,keys,true);
        s.Members(Library.Hidden,new[]{"?ambiguous","晴湾"},true);
        s.Visit("?ambiguous");s.Visit("晴湾");
        Check(s.Save(path,out error) && error==null,"first write "+error);
        var loaded=Library.Load(path,out error);
        Check(error==null && !loaded.CanUndo && loaded.Tabs[1]==a && loaded.Name(a)=="双人常玩","restart");
        foreach(string id in new[]{Library.All,Library.Community,a,Library.Favorites})
            Expect(loaded,id,"晴湾","冲浪","节庆",raw);
        Expect(loaded,b,"冲浪","节庆","晴湾");
        Expect(loaded,Library.Hidden,"晴湾");
        Expect(loaded,Library.Recent,"晴湾");
        Check(loaded.Members(Library.Hidden,new[]{"晴湾"},false),"restore after restart");
        Expect(loaded,a,"晴湾","冲浪","节庆",raw);
        Expect(loaded,b,"冲浪","节庆","晴湾");
        string good=File.ReadAllText(path);
        Check(loaded.Save(path,out error) && File.ReadAllText(path+".bak")==good,"atomic rotation");
        string second=File.ReadAllText(path);
        if(Path.DirectorySeparatorChar=='\\'){
            using(File.Open(path,FileMode.Open,FileAccess.Read,FileShare.Read))
                Check(!loaded.Save(path,out error) && !string.IsNullOrEmpty(error),"blocked replacement");
            Check(File.ReadAllText(path)==second && Directory.GetFiles(Path.GetDirectoryName(path),"*.tmp").Length==0,
                "failed write preserves old data and removes temp files");
        }
        // Recreate a known backup before deliberately truncating the primary.
        Check(loaded.Save(path,out error) && File.ReadAllText(path+".bak")==second,"repeat rotation");
        File.WriteAllText(path,second.Substring(0,second.Length/2));
        var recovered=Library.Load(path,out error);
        Check(!string.IsNullOrEmpty(error) && recovered.Tabs[1]==a && !recovered.IsHidden("晴湾"),"recover backup");
        recovered.Rename(a,"双人周末");
        Check(recovered.Save(path,out error) && File.ReadAllText(path+".bak")==second,"preserve recovered backup");
        Check(Library.Load(path,out error).Name(a)=="双人周末" && error==null,"repaired primary");
        File.Delete(path);
        recovered=Library.Load(path,out error);
        Check(!string.IsNullOrEmpty(error) && recovered.Name(a)=="双人常玩","missing primary");
        const string future="EMC.DlcGrid/99";
        File.WriteAllText(path,future);
        var newer=Library.Load(path,out error);
        Check(!string.IsNullOrEmpty(error) && !newer.Save(path,out error) && File.ReadAllText(path)==future,
            "do not overwrite newer versions");
        File.WriteAllText(path,"bad");
        File.WriteAllText(path+".bak","also bad");
        var empty=Library.Load(path,out error);
        Check(!string.IsNullOrEmpty(error) && empty.Tabs.Count==7 && !empty.CanUndo,"damaged fallback");
    }
    static void Main(){
        Groups();CardLists();
        string dir=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"library-test-"+Guid.NewGuid().ToString("N"));
        string path=Path.Combine(dir,"settings");
        try{Persistence(path);}
        finally{
            File.Delete(path);File.Delete(path+".bak");
            if(Directory.Exists(dir))Directory.Delete(dir);
        }
        Console.WriteLine("Library OK, "+checks+" checks");
    }
}

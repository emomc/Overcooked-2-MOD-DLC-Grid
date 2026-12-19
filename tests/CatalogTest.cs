using System;
using System.Collections.Generic;
using EMC.DlcGrid;

class CatalogTest {
    static int count;
    static void Check(bool value,string label){if(!value)throw new Exception(label);count++;}
    static void CheckTabs(){
        Check(Groups.Names.Length==5 && Groups.Names[(int)Group.Emc]=="EMC扩展" &&
              Groups.Names[(int)Group.Community]=="社区扩展","extension captions");
        var state=new Library();
        var totals=new Dictionary<string,int>();
        foreach(string id in state.Tabs)totals.Add(id,9);
        var strip=new TabStrip();
        for(int n=0;n<25;n++){
            foreach(float width in new[]{1020f,1125f,1200f,1440f,1600f,1740f}){
                float space=width*.944f-274;
                for(int i=state.Tabs.Count-1;i>=0;i--){
                    strip.Layout(state,totals,space,i);
                    Check(strip.First<=i && i<strip.End,"show active tab");
                    float used=strip.Overflow?2*TabStrip.Arrow:0;
                    for(int j=strip.First;j<strip.End;j++){
                        Check(strip.Widths[j]>=110,"caption space");
                        used+=strip.Widths[j]+(j>strip.First?TabStrip.Gap:0);
                    }
                    Check(used<=space,"tabs clear total and organizer");
                }
            }
            totals.Add(state.Create("多人搭档练习分组"+n),1234);
        }
    }
    static void TestGroups(){
        var lib=new Library();
        var m=new Catalog(lib);
        var rng=new Random(123);
        var sunny=new Listing("s","Sunny Bay",Group.Emc);
        var beach=new Listing("b","Surf 'n' Turf",Group.Levels);
        var festival=new Listing("f","Seasonal Updates",Group.Levels);
        var more=new Listing("m","More Levels",Group.Community);
        m.Items.AddRange(new[]{beach,festival,sunny,more});
        m.Observe();
        string duo=lib.Create("双人常玩",new[]{"b","s","f"});
        string four=lib.Create("四人挑战",new[]{"f","s","b"});
        lib.MoveCard(duo,"s","b",false);
        lib.MoveCard(four,"s","b",true);
        lib.MoveCard(Library.Levels,"f","b",false);
        lib.MoveTab(duo,1);
        lib.Members(Library.Favorites,new[]{"s","m"},true);
        lib.Visit("s");lib.Visit("b");lib.Visit("s");
        m.Apply("",Library.All,null);
        Check(m.Current==0 && m.Results[2]==2,"all order stays independent");
        m.Apply("",Library.Levels,null);Check(m.Current==1 && m.Results[1]==0,"levels sorted");
        m.Apply("",duo,null);Check(m.Current==2 && m.Results[2]==1,"duo order");
        m.Apply("",four,null);Check(m.Current==1 && m.Results[2]==2,"four order");
        m.Apply("",Library.Recent,null);Check(m.Current==2 && m.Results.Count==2,"MRU");
        lib.Members(Library.Hidden,new[]{"s"},true);
        foreach(string id in new[]{Library.All,Library.Emc,Library.Favorites,Library.Recent,duo,four}){
            m.Apply("",id,"s");Check(!m.Results.Contains(2),"hidden in "+id);
            m.Apply("冰淇淋",id,"s");
            Check(m.Current==2 && m.Totals[id]==1 && !m.HasCandidate && !m.Pick(rng),"hidden searchable "+id);
            m.Apply("  ",id,"s");Check(!m.Results.Contains(2),"no whitespace reveal");
        }
        m.Apply("冰淇淋",Library.Community,null);Check(m.Results.Count==0,"scope");
        m.Apply("s",Library.All,null);
        for(int i=0;i<50;i++)Check(m.Pick(rng) && m.Current!=2 && m.Items[m.Current].Text.Contains("s"),"random scoped, no hidden");
        lib.Members(Library.Hidden,new[]{"b","f","m"},true);
        m.Apply("",Library.All,null);Check(!m.HasCandidate && m.Current<0,"all hidden");
        m.Apply("",Library.Hidden,null);Check(m.Results.Count==4 && !m.HasCandidate,"recovery list");
        lib.Undo();lib.Members(Library.Hidden,new[]{"s"},false);
        m.Items.Remove(sunny);m.Observe();m.Apply("",duo,null);Check(m.Current==0,"removed");
        m.Items.Insert(0,sunny);m.Observe();m.Apply("",duo,null);
        Check(m.Current==0 && m.Items[m.Current]==sunny,"restored first on reinstallation");
        m.Apply("",four,null);Check(m.Items[m.Results[2]]==sunny,"restored third");
        lib.Delete(four);m.Apply("",four,null);Check(m.Filter==Library.All && m.Results.Count==4,"removed group");
        string k=CardIdentity.Key(null,null,"晴湾冰淇淋店");
        Check(k==CardIdentity.Key(null,null,"Sunny Bay"),"sunny aliases");
        Check(CardIdentity.Key(null,null,"更多关卡")==CardIdentity.Key("","","More Levels"),"community aliases");
        Check(CardIdentity.Key("DLC01","0","a")==CardIdentity.Key("DLC01","0","b"),"native stable id");
        Check(CardIdentity.Key(null,null,"x")!=CardIdentity.Key(null,null,"y"),"unknown rename safe");
        var duplicates=new List<Listing>{new Listing(k,"Sunny Bay",Group.Emc),new Listing(k,"晴湾冰淇淋店",Group.Emc)};
        CardIdentity.Disambiguate(duplicates,new List<int>{75,77});
        lib.Members(Library.Hidden,new[]{k},true);
        m.Items.Clear();m.Items.AddRange(duplicates);m.Observe();m.Apply("",Library.Emc,null);
        Check(m.Results.Count==2 && duplicates[0].Key[0]=='?' && duplicates[0].Key!=duplicates[1].Key,"ambiguous cards stay visible");
    }
    static void Main(){
        CheckTabs();
        TestGroups();
        var model=new Catalog(new Library());
        int n=0;
        string[] sources={"DLC_DIYLevel","DLC01",null,"DLC02","CombinedDLC","DLC05","DLC06","DLC07","DLC08"};
        foreach(string name in new[]{"More Levels","Too Many Cooks","晴湾冰淇淋店","Surf 'n' Turf","节庆更新","Campfire Cook Off","All At Sea","Night of the Hangry Horde","Carnival of Chaos"}){
            var kind=Listing.SourceGroup(sources[n],name=="Too Many Cooks" || name=="All At Sea");
            model.Items.Add(new Listing((n++).ToString(),name,kind));
        }
        model.Observe();model.Apply("",Library.All,"2");model.Layout(16f/9);
        Check(model.Columns==5 && model.Rows==2 && model.Visible==9 && model.Current==2,"nine");
        Check(string.Join(",",Array.ConvertAll(Groups.Ids,id=>model.Totals[id].ToString()))=="9,5,2,1,1","categories");
        Check(Listing.SourceGroup("DLC_DIYLevel",false)==Group.Community &&
            Listing.SourceGroup(null,false)==Group.Community &&
            Listing.SourceGroup("ThirdPartyPack",true)==Group.Community,"community fallback");
        Check(Listing.SourceGroup("EMC.Next",false)==Group.Emc &&
            Listing.SourceGroup("DLC_EMC_Next",false)==Group.Emc,"EMC source");
        Check(new Listing("k","更多关卡",Group.Levels).Kind==Group.Community &&
            new Listing("k","Sunny Bay",Group.Community).Kind==Group.Emc,"alternative titles");
        model.Apply("",Library.Emc,"0");Check(model.Current==2 && model.Visible==1,"EMC only");
        model.Apply("",Library.Community,"2");Check(model.Current==0 && model.Visible==1,"community only");
        foreach(string s in new[]{"晴湾","冰淇淋","冰激凌","ＩＣＥ ＣＲＥＡＭ","sunny Bay","潮汐浮岛","EMC扩展","emc 扩展","ｅｍｃ"}){
            model.Apply(s,Library.All,null);Check(model.Current==2 && model.Visible==1 && model.Totals[Groups.Ids[4]]==0,s);
            model.Apply(s,Library.Community,null);Check(model.Current==-1 && model.Totals[Groups.Ids[3]]==1,"no EMC in community");
        }
        foreach(string s in new[]{"更多关卡","More Levels","DIY","diylevel","社区","社区扩展","community"}){
            model.Apply(s,Library.All,null);Check(model.Current==0 && model.Visible==1 && model.Totals[Groups.Ids[3]]==0,s);
            model.Apply(s,Library.Emc,null);Check(model.Current==-1 && model.Totals[Groups.Ids[4]]==1,"no community in EMC");
        }
        foreach(string s in new[]{"自制","扩展"}){
            model.Apply(s,Library.All,null);
            Check(model.Results.Count==2 && model.Totals[Groups.Ids[3]]==1 && model.Totals[Groups.Ids[4]]==1 && model.Totals[Groups.Ids[1]]==0,"all extensions "+s);
        }
        model.Apply("sUrF n turf",Library.Levels,null);Check(model.Current==3,"spaces");
        model.Apply("zzz",Library.All,null);model.Move(1,0);model.Scroll(1);Check(model.Current<0 && model.Visible==0,"empty");
        model.Apply("",Library.All,null);model.Layout(4f/3);
        Check(model.Columns==3 && model.Visible==6,"narrow");model.Scroll(1);
        Check(model.Top==1 && model.First==3 && model.Visible==6,"scroll");
        for(int i=9;i<36;i++){
            model.Items.Add(new Listing("id"+i,"地图 "+i,Group.Community));
            model.Observe();model.Apply("",Library.Community,"id"+i);
            Check(model.Current==i && model.Results.Count==i-7 && model.Totals[Groups.Ids[3]]==1,"community selection after refresh");
            foreach(float r in new[]{1.33f,1.6f,1.78f,2.37f}){
                model.Layout(r);model.Apply("",Library.All,null);
                for(int j=0;j<=i;j++){
                    model.Select(j);Check(j>=model.First && j<model.First+model.Visible,"selection visible");
                    model.Move(0,1);Check(model.Current<=i,"last row");model.Move(0,-1);
                }
                model.Scroll(100);Check(model.First+model.Visible==i+1,"wheel bottom");
            }
        }
        Console.WriteLine("Catalog OK, "+count+" checks");
    }
}

using System.Globalization;
using System.Numerics;
using System.Text.Json.Serialization;

namespace OrbitShift;

// Directions are paired so that m ^ 1 always undoes m.
public sealed class Atlas
{
    public int Size {get;}
    public int Goal {get;}
    public int Count=>4*Size;
    public Dictionary<int,int> Steps {get;}=new();
    public List<List<int>> Layers {get;}=[];
    readonly (int mask,int end,int delta)[] shifts;
    public Atlas(int n,int shape){
        Size=n;
        for(int r=0;r<n;r++){
            int c=shape switch {0=>r,1=>n-1-r,_=>Math.Min(r,n-1-r)};
            Goal|=1<<(r*n+c);
        }
        shifts=new (int,int,int)[Count];
        for(int m=0;m<Count;m++){
            int offset=(m/2)%n;
            int stride=m<2*n?1:n;
            int first=m<2*n?offset*n:offset;
            int mask=0;
            for(int j=0;j<n;j++)mask|=1<<(first+j*stride);
            bool positive=(m&1)==1;
            shifts[m]=(mask,1<<(first+(positive?n-1:0)*stride),positive?stride:-stride);
        }
        Layers.Add([Goal]); Steps.Add(Goal,0);
        for(int d=0;d<Layers.Count;d++){
            var next=new List<int>();
            foreach(int b in Layers[d])for(int m=0;m<Count;m++){
                int x=Shift(b,m);
                if(Steps.TryAdd(x,d+1))next.Add(x);
            }
            if(next.Count!=0)Layers.Add(next);
        }
    }
    public int Shift(int b,int m){
        var (mask,end,k)=shifts[m];
        int interior=b&mask&~end, edge=b&end;
        return (b&~mask) | (k>0? (interior<<k)|(edge>>(k*(Size-1))) : (interior>>-k)|(edge<<(-k*(Size-1))));
    }
    public int Hint(int board){
        int d=Steps[board];
        for(int m=0;m<Count;m++)if(Steps[Shift(board,m)]<d)return m;
        return -1;
    }
    public string Name(int m)=>m<2*Size?$"第 {m/2+1} 行向{(m%2==0?"左":"右")}":$"第 {(m/2)%Size+1} 列向{(m%2==0?"上":"下")}";
}

public record Puzzle(Atlas Map,int Start)
{
    static readonly Atlas?[] cache=new Atlas[9];
    public const int Total=45;
    public int Minimum=>Map.Steps[Start];
    public static string Today=>DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(8)).ToString("yyyy-MM-dd",CultureInfo.InvariantCulture);
    public static Puzzle Get(string key){
        bool fixedLevel=int.TryParse(key,out int level)&&level>=1&&level<=Total&&key==level.ToString();
        int i,rank;
        uint seed;
        if(fixedLevel){
            i=(level-1)/15*3+(level-1)%3;
            rank=(level-1)%15/3;
            seed=unchecked((uint)level*2654435761u);
        }else if(DateOnly.TryParseExact(key,"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out var day)){
            seed=unchecked(2246822519u*(uint)(day.DayNumber+17));
            i=day.DayNumber%9;rank=2+(int)(seed%3);
        }else throw new FormatException();
        var map=cache[i]??=new Atlas(3+i/3,i%3);
        int max=map.Layers.Count-1;
        int depth=1+(int)Math.Round(rank*(max-1)/4d);
        if(key=="1")return new(map,map.Shift(map.Goal,1));
        var pool=map.Layers[depth];
        int index=(int)(seed%(uint)pool.Count);
        // When a small board has fewer than five depths, keep fixed boards distinct.
        if(fixedLevel){
            var used=new HashSet<int>();
            for(int k=level-3;k>(level-1)/15*15;k-=3)used.Add(Get(k.ToString()).Start);
            for(int delta=0;delta<max;delta++){
                pool=map.Layers[Math.Max(1,depth-delta)];
                for(int j=0;j<pool.Count;j++){
                    int candidate=pool[(index+j)%pool.Count];
                    if(!used.Contains(candidate))return new(map,candidate);
                }
            }
            throw new InvalidOperationException();
        }
        return new(map,pool[index]);
    }
}

public sealed class Round
{
    public List<int> Moves {get;set;}=[];
    public List<int> Redo {get;set;}=[];
    public List<int>? Best {get;set;}
    public int? Solo {get;set;}
    public int Hints {get;set;}
    [JsonIgnore] public int Board {get;private set;}
    public void Reset(Puzzle p){Board=p.Start;Moves.Clear();Redo.Clear();Hints=0;}
    public bool Play(Puzzle p,int m,bool replay=false){
        if(Board==p.Map.Goal||m<0||m>=p.Map.Count)return false;
        int after=p.Map.Shift(Board,m);
        if(Board==after)return false;
        Board=after;Moves.Add(m);
        if(!replay)Redo.Clear();
        if(Board==p.Map.Goal){
            if(Best==null||Moves.Count<Best.Count)Best=[..Moves];
            if(Hints==0)Solo=Math.Min(Solo??int.MaxValue,Moves.Count);
        }
        return true;
    }
    public void Undo(Puzzle p){
        if(Moves.Count==0)return;
        int m=Moves[^1];Moves.RemoveAt(Moves.Count-1);Redo.Add(m);
        Board=p.Map.Shift(Board,m^1);
    }
    public void Forward(Puzzle p){
        if(Redo.Count==0)return;
        int m=Redo[^1];if(Play(p,m,true))Redo.RemoveAt(Redo.Count-1);
    }
    public bool Restore(Puzzle p){
        if(Moves==null||Redo==null||Hints<0||Solo is <=0 || Solo!=null&&(Best==null||Solo<Best.Count))return false;
        var check=new Round();check.Reset(p);
        foreach(int m in Moves)if(!check.Play(p,m))return false;
        Board=check.Board;
        foreach(int m in Redo.AsEnumerable().Reverse())if(!check.Play(p,m))return false;
        if(check.Board==p.Map.Goal&&(Best==null||Best.Count>check.Moves.Count))return false;
        if(Best==null)return true;
        check.Reset(p);
        foreach(int m in Best)if(!check.Play(p,m))return false;
        return check.Board==p.Map.Goal;
    }
}

public sealed class Profile
{
    public int Version{get;set;}=1;
    public string Key{get;set;}="1";
    public Dictionary<string,Round> Runs{get;set;}=[];
    [JsonIgnore] public Round Current=>Runs[Key];
    public Puzzle Select(string key){
        var puzzle=Puzzle.Get(key);
        Key=key;
        if(!Runs.ContainsKey(key)){Runs[key]=new();Current.Reset(puzzle);}
        return puzzle;
    }
    public bool Valid(){
        if(Version!=1||Key==null||Runs==null||!Runs.ContainsKey(Key))return false;
        try{return Runs.All(pair=>pair.Value!=null&&pair.Value.Restore(Puzzle.Get(pair.Key)));}
        catch(FormatException){return false;}
    }
}

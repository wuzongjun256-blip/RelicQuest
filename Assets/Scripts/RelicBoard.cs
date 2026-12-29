using System.Collections.Generic;
using UnityEngine;

/// <summary>格子坐标以左上角为原点。输入、撤销、罗盘与路线演示共用同一套规则。</summary>
public sealed class RelicBoard
{
    public enum Result {
        Blocked, Locked, Step, Wait, Dust, Badge, Plate, Door, Hit, Win,
        Gate, Shift, Warp, Push, Weight, StoneBlocked, Spike
    }
    // 只存随行动变化的状态，关卡布局和巡逻路线由整局共用。
    public struct State
    {
        public Vector2Int Player, Stone;
        public int TimeStep, Moves, Hits, LitMask;
        public bool Moon, HasBadge, UsedDust, Finished;
    }
    static readonly Vector2Int None=new Vector2Int(-1,-1);
    public readonly RelicLevel Level;
    public readonly List<Vector2Int> Plates=new List<Vector2Int>();
    public readonly Vector2Int Start, Door, Treasure, Badge, Dust;
    public readonly Vector2Int Weight=None, StoneStart=None, PortalA=None, PortalB=None;
    public readonly bool HasGates, HasSpikes;
    public readonly int Cycle;
    readonly bool[,] patrol;
    State state;
    public State Capture() => state;
    public void Restore(State snapshot) {state=snapshot;}
    public int Size => Level.Rows.Length;
    public Vector2Int Player => state.Player;
    public Vector2Int Stone => state.Stone;
    public int TimeStep => state.TimeStep;
    public int Moves => state.Moves;
    public int Hits => state.Hits;
    public int LitMask => state.LitMask;
    public bool Moon => state.Moon;
    public bool HasBadge => state.HasBadge;
    public bool UsedDust => state.UsedDust;
    public bool Finished => state.Finished;
    public bool HasStone => StoneStart!=None;
    public bool Pressed => HasStone && Stone==Weight;
    public bool IsOpen => Open(state);
    public int LitCount {get{int n=0;for(int i=LitMask;i>0;i>>=1)n+=i&1;return n;}}
    public bool NextSpikesSafe => (TimeStep+1)%5<3;
    bool Open(State s) => s.LitMask==(1<<Plates.Count)-1 && (!HasStone || s.Stone==Weight);
    public RelicBoard(RelicLevel level)
    {
        Level=level;
        patrol=new bool[Size,Size];
        for(int y=0;y<Size;y++)for(int x=0;x<Size;x++){
            Vector2Int p=new Vector2Int(x,y);
            switch(Level.Rows[y][x]){
                case 'S':Start=p;break;
                case 'D':Door=p;break;
                case 'C':Treasure=p;break;
                case 'A':Plates.Add(p);break;
                case 'P':Dust=p;break;
                case 'B':Badge=p;break;
                case 'T':HasGates=true;break;
                case '^':HasSpikes=true;break;
                case 'K':StoneStart=p;break;
                case 'W':Weight=p;break;
                case 'O':if(PortalA==None)PortalA=p;else PortalB=p;break;
            }
        }
        int period=HasSpikes?5:1;
        foreach(var path in Level.Routes){
            foreach(var p in path)patrol[p.x,p.y]=true;
            if(path.Length>1)period=Lcm(period,(path.Length-1)*2*Level.GuardDelay);
        }
        Cycle=period;
        state=new State{Player=Start,Stone=StoneStart};
    }
    static int Lcm(int a,int b){
        int x=a,y=b;while(y!=0){int rem=x%y;x=y;y=rem;}
        return a/x*b;
    }
    public char Cell(Vector2Int p){
        if(p.x<0||p.y<0||p.x>=Size||p.y>=Size)return '#';
        char c=Level.Rows[p.y][p.x];
        return c=='K'?'.':c;
    }
    public bool Lit(Vector2Int p){int i=Plates.IndexOf(p);return i>=0 && (LitMask&(1<<i))!=0;}
    Vector2Int GuardAt(int index,int step){
        var route=Level.Routes[index];
        int last=route.Length-1;
        if(last<=0)return route[0];
        int phase=(step/Level.GuardDelay)%(last*2);
        return route[phase>last?last*2-phase:phase];
    }
    public Vector2Int Guard(int index,int stepOffset=0)=>GuardAt(index,TimeStep+stepOffset);
    public bool StoneFloor(Vector2Int p){
        char c=Cell(p);
        return (c=='.'||c=='W'||c=='S') && !patrol[p.x,p.y];
    }
    public Result Move(Vector2Int delta)=>Advance(ref state,delta);

    // 先验证整步，再改变状态。等待推进巡逻、地刺，但不再次触发脚下的传送或切换。
    public Result Advance(ref State s,Vector2Int delta){
        if(s.Finished||Mathf.Abs(delta.x)+Mathf.Abs(delta.y)>1)return Result.Blocked;
        bool wait=delta==Vector2Int.zero;
        var to=s.Player+delta;
        char c=Cell(to);
        if(c=='#')return Result.Blocked;
        if((c=='D'||c=='C')&&!Open(s))return Result.Locked;
        if((c=='U'&&s.Moon)||(c=='M'&&!s.Moon))return Result.Gate;
        bool push=HasStone && to==s.Stone;
        if(push && !StoneFloor(to+delta))return Result.StoneBlocked;
        bool warp=!wait && c=='O';
        if(warp)to=to==PortalA?PortalB:PortalA;
        ++s.Moves;
        bool spike=c=='^' && (s.TimeStep+1)%5>=3;
        bool hit=false;
        for(int i=0;i<Level.Routes.Length;i++){
            if(to==GuardAt(i,s.TimeStep)||to==GuardAt(i,s.TimeStep+1)){hit=true;break;}
        }
        if(spike||hit){
            s=new State{Player=Start,Stone=StoneStart,Moves=s.Moves,Hits=s.Hits+1,HasBadge=s.HasBadge};
            return spike?Result.Spike:Result.Hit;
        }
        ++s.TimeStep;
        s.Player=to;
        if(wait)return Result.Wait;
        if(push){
            s.Stone=to+delta;
            if(s.Stone==Weight)return Open(s)?Result.Door:Result.Weight;
            return Result.Push;
        }
        if(warp)return Result.Warp;
        if(c=='T'){s.Moon=!s.Moon;return Result.Shift;}
        if(c=='A'){
            int mask=1<<Plates.IndexOf(to);
            if((s.LitMask&mask)==0){s.LitMask|=mask;return Open(s)?Result.Door:Result.Plate;}
        }
        if(c=='B'&&!s.HasBadge){s.HasBadge=true;return Result.Badge;}
        if(c=='P'&&!s.UsedDust){s.UsedDust=true;return Result.Dust;}
        if(c=='C'){s.Finished=true;return Result.Win;}
        return Result.Step;
    }
}

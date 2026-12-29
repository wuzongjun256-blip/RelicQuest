using System.Collections.Generic;
using UnityEngine;

/// <summary>把石块、开关、守卫与陷阱相位一起用于寻路。试走只修改棋盘的值副本。</summary>
public sealed class RelicCompass
{
    static readonly Vector2Int[] Actions={Vector2Int.left,Vector2Int.right,Vector2Int.down,Vector2Int.up,Vector2Int.zero};
    readonly RelicBoard board;
    readonly bool[,] timed, recoverable;
    readonly int n;
    struct Step {
        public RelicBoard.State state;
        public Vector2Int input;
        public int parent;
    }
    readonly List<Step> queue=new List<Step>();
    readonly HashSet<long> seen=new HashSet<long>();
    public RelicCompass(RelicBoard source){
        board=source;n=source.Size;
        timed=new bool[n,n];recoverable=new bool[n,n];
        foreach(var route in board.Level.Routes)foreach(var p in route)MarkTimed(p);
        for(int y=0;y<n;y++)for(int x=0;x<n;x++){
            Vector2Int p=new Vector2Int(x,y);
            if(board.Cell(p)=='^')MarkTimed(p);
        }
        if(!board.HasStone)return;
        // 从承重板反推。推石者在上一格的后方也必须能站立。
        var pending=new Queue<Vector2Int>();
        pending.Enqueue(board.Weight);
        recoverable[board.Weight.x,board.Weight.y]=true;
        while(pending.Count>0){
            var target=pending.Dequeue();
            for(int i=0;i<4;i++){
                var sourceCell=target-Actions[i];
                if(!board.StoneFloor(sourceCell)||board.Cell(sourceCell-Actions[i])=='#')continue;
                if(recoverable[sourceCell.x,sourceCell.y])continue;
                recoverable[sourceCell.x,sourceCell.y]=true;pending.Enqueue(sourceCell);
            }
        }
    }
    public bool StoneCanReturn(Vector2Int p)=>!board.HasStone||recoverable[p.x,p.y];
    void MarkTimed(Vector2Int p){
        foreach(var delta in Actions){
            var q=p+delta;
            if(q.x>=0&&q.x<n&&q.y>=0&&q.y<n)timed[q.x,q.y]=true;
        }
    }
    long Key(RelicBoard.State state){
        // 安全路段可在接近危险格时再等候，因此到达较早的状态足以代表所有较晚到达的状态。
        var p=state.Player;
        long k=p.x+p.y*n;
        if(board.HasStone)k=k*n*n+state.Stone.x+state.Stone.y*n;
        k=(k<<board.Plates.Count)+state.LitMask;
        k=k*2+(state.Moon?1:0);
        return k*board.Cycle+(timed[p.x,p.y]?state.TimeStep%board.Cycle:0);
    }
    public void Plan(List<Vector2Int> path){
        seen.Clear();queue.Clear();path.Clear();
        var initial=board.Capture();
        if(initial.Finished||!StoneCanReturn(initial.Stone))return;
        queue.Add(new Step{state=initial,parent=-1});seen.Add(Key(initial));
        for(int head=0;head<queue.Count && head<60000;head++){
            var current=queue[head].state;
            int count=timed[current.Player.x,current.Player.y]?5:4;
            for(int i=0;i<count;i++){
                var s=current;
                board.Advance(ref s,Actions[i]);
                if(s.Moves==current.Moves||s.Hits!=current.Hits||!StoneCanReturn(s.Stone))continue;
                if(s.Finished){
                    path.Add(Actions[i]);
                    for(int q=head;q>0;q=queue[q].parent)path.Add(queue[q].input);
                    path.Reverse();return;
                }
                if(!seen.Add(Key(s)))continue;
                queue.Add(new Step{state=s,parent=head,input=Actions[i]});
            }
        }
    }
}

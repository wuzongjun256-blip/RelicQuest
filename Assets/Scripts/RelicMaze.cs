using UnityEngine;


public sealed partial class RelicGame
{
    // 关卡图作为图集使用。纹理的取样位置为原图左上角坐标，四周留出像素避免渗色。
    void Tile(Texture2D sheet, Rect at, Rect source, Color color,bool flip=false)
    {
        var uv=R((source.x+(flip?source.width:0))/sheet.width,1f-source.yMax/sheet.height,
                   (flip?-source.width:source.width)/sheet.width,source.height/sheet.height);
        GUI.color=color;GUI.DrawTextureWithTexCoords(at,sheet,uv);GUI.color=Color.white;
    }
    Rect TileArea(int x,int y) {
        int[] xx=Xaxis, yy=Yaxis;
        return R(xx[x]+1,yy[y]+1,xx[x+1]-xx[x]-2,yy[y+1]-yy[y]-2);
    }
    static readonly int[] Xaxis={0,90,180,269,359,449,539,628,717,807,897,986,1075,1165,1254};
    static readonly int[] Yaxis={0,95,190,284,378,470,562,655,747,839,930,1022,1114,1183,1254};
    float originX,originY,side;
    Rect GridRect(Vector2 p){
        float k=side/board.Size;
        float x=Mathf.Round(originX+p.x*k),y=Mathf.Round(originY+p.y*k);
        return R(x,y,Mathf.Round(originX+(p.x+1)*k)-x,Mathf.Round(originY+(p.y+1)*k)-y);
    }
    void DrawBoard(Rect box){
        originX=box.x;originY=box.y;side=box.width;
        Fill(Pad(box,-20),Col(0x001915,.65f));
        Frame(Pad(box,-13),Col(0x392c1a));
        Fill(box,Col(0x735537));
        float k=side/board.Size,pulse=.5f+.5f*Mathf.Sin(Now*3.5f);
        int n=board.Size;
        var wallTint=stage==4?Col(0xb7bdaf):stage==3?(board.Moon?Col(0xabbfff):Col(0xffefc5)):
            stage==2?Col(0xd9b494):stage==1?Col(0xfceac9):Color.white;
        for(int y=0;y<n;y++)for(int x=0;x<n;x++){
            var p=new Vector2Int(x,y);
            var r=GridRect(p);
            char ch=board.Cell(p);
            bool edge=x==0||y==0||x==n-1||y==n-1;
            if(ch=='#'){
                if(stage==0||stage>=2&&edge)
                    Tile(hall,r,edge?R(118+(x+y)%4*103,11,102,108):R(222,225,101,105),wallTint);
                else Tile(court,r,TileArea((x+2*y)%9+2,0),wallTint);
                if(!edge)Fill(R(r.x,r.yMax-5,r.width,5),Col(0x482914,.30f));
                continue;
            }
            Rect src=TileArea(7+((x*3+y)%5),1+(x*2+y)%2);
            if(ch=='S')src=TileArea(1,1);
            if(ch=='C')src=TileArea(12,1);
            if(ch=='P'&&!board.UsedDust)src=TileArea(4,4);
            if(ch=='A')src=TileArea(4,5);
            if(ch=='B'&&!board.HasBadge)src=TileArea(12,9);
            if(ch=='D'&&!board.IsOpen)src=TileArea(6,5);
            Tile(court,r,src,Color.white);
            Border(r,Col(0x724213,.49f),.9f);
            if(board.Cell(p+Vector2Int.down)=='#')Fill(R(r.x,r.y,r.width,4),Col(0x5c2e0d,.17f));
            if(ch=='T'||ch=='M'||ch=='U'||ch=='W'||ch=='O'||ch=='^')
                DrawMechanism(r,ch,board.Moon,board.Pressed,board.TimeStep%5,pulse);
            if(ch=='D'&&board.IsOpen){
                Fill(Pad(r,1),Col(0x28bc89,.35f));
                Border(Pad(r,3),Col(0x19754b),3);
                Diamond(r.center.x,r.center.y,10,Col(0x296b49));
            }
            if(ch=='A'){
                bool lit=board.Lit(p);
                Border(Pad(r,2),lit?Col(0x36f9be):Col(0xffce51),3);
                if(lit){Fill(Pad(r,5),Col(0x26eead,.35f));Diamond(r.center.x,r.center.y,k*.24f,Col(0xc4ffcb));}
                else Glow(r.center,k*1.6f,Col(0xffdc4d,.15f+pulse*.34f));
            }
            if(ch=='C'||(ch=='B'&&!board.HasBadge)){
                Glow(r.center,k*1.5f,Col(0xffcd40,.14f+.2f*pulse));
                Diamond(r.x+r.width*.8f,r.y+k*(.16f+.04f*pulse),k*.13f,Col(0xfffde0));
            }
        }
        float lerp=Mathf.SmoothStep(0,1,(Now-walkStart)/MoveSeconds);
        if(board.HasStone){
            Vector2 block=Vector2.Lerp(prevStone,board.Stone,lerp);
            DrawMechanism(GridRect(block),'K',board.Moon,board.Pressed,0,pulse);
        }
        for(int i=0;i<board.Level.Routes.Length;i++){
            var route=board.Level.Routes[i];
            for(int j=0;j<route.Length;j++){
                var r=GridRect(route[j]);
                Fill(Pad(r,1),Col(0xd7602c,.13f));
                Diamond(r.center.x,r.center.y,k*.133f,Col(0xb04424,.86f));
            }
            Vector2Int here=board.Guard(i),dest=board.Guard(i,1);
            bool imminent=here!=dest;
            if(!imminent)dest=board.Guard(i,board.Level.GuardDelay);
            Rect next=GridRect(dest);
            if(imminent){
                Fill(Pad(next,2),Col(0xea4723,.22f+.12f*pulse));
                Border(Pad(next,2),Col(0xc64221),3);
            }
            var a=Vector2.Lerp(previousGuards[i],here,lerp);
            var r1=GridRect(a);
            Tile(court,r1,TileArea(7,3),Color.white);
            Border(Pad(r1,1),Col(0xa03b1c),2.3f);
            Vector2 d=dest-here;
            Vector2 c=r1.center+d*k*.46f;
            Diamond(c.x,c.y,k*.16f,Col(0xb63218));Diamond(c.x,c.y,k*.075f,Col(0xffdfa3));
        }
        if(Echo){
            var future=board.Capture();
            for(int i=guideIndex;i<Mathf.Min(guideIndex+3,guide.Count);i++){
                var dir=guide[i];
                if(dir==Vector2Int.zero)break;
                var enter=future.Player+dir;
                var r=GridRect(enter);
                if(enter==future.Stone){
                    Border(Pad(r,2),Jade,2.5f);
                }else{
                    Glow(r.center,k*1.2f,Col(0x00dfab,.68f));
                    Diamond(r.center.x,r.center.y,k*.23f,Col(0x096655));
                    Diamond(r.center.x,r.center.y,k*(.09f+.04f*pulse),Col(0xeeffbc));
                }
                if(board.Advance(ref future,dir)==RelicBoard.Result.Warp)break;
            }
        }
        Vector2 pos=Vector2.Lerp(prev,board.Player,lerp);
        Rect pr=GridRect(pos);Vector2 mid=pr.center;
        float hop=prev==board.Player?0:Mathf.Sin(lerp*Mathf.PI)*k*.1f;
        Glow(mid,k*1.65f,Col(0x07dac3,.44f));
        Border(Pad(pr,1.5f),Col(0x047b67),3);
        Tile(hero,Center(mid-new Vector2(0,k*.13f+hop),k*.67f,k*1.23f),R(306,52,596,1115),Color.white,faceLeft);
        Vector2 mark=mid-new Vector2(0,k*(.84f+.04f*pulse)+hop);
        Diamond(mark.x,mark.y,k*.211f,Col(0x003f35));Diamond(mark.x,mark.y,k*.135f,Jade);
        if(Now<hitUntil)Fill(box,Col(0xff5525,(hitUntil-Now)*.67f));
    }
}

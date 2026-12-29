using UnityEngine;
using System.Collections.Generic;

public sealed partial class RelicGame
{
    // 屏幕坐标在整个画面内等比缩放，窄窗口也能看清完整迷宫。
    const float W=1600, H=900;
    static readonly Color Paper=Col(0xfff2cd), Gold=Col(0xf3c06c), Jade=Col(0x91edce), Soft=Col(0xb5cdc0), Ink=Col(0x0a2522);
    Texture2D hero, hall, court, forest, bloom;
    Font titleFont, bodyFont;
    GUIStyle label;
    System.Action pending;
    float Clock => Time.unscaledTime;
    static Color Col(int rgb,float a=1f)=>new Color(((rgb>>16)&255)/255f,((rgb>>8)&255)/255f,(rgb&255)/255f,a);
    static Rect R(float x,float y,float w,float h)=>new Rect(x,y,w,h);
    static Rect Pad(Rect r,float inset)=>R(r.x+inset,r.y+inset,r.width-inset*2,r.height-inset*2);
    static Rect Center(Vector2 c,float w,float h)=>R(c.x-w/2,c.y-h/2,w,h);
    void LoadArt() {
        hall=Resources.Load<Texture2D>("Art/Hall");
        court=Resources.Load<Texture2D>("Art/Court");
        forest=Resources.Load<Texture2D>("Art/Sanctuary");
        hero=Resources.Load<Texture2D>("Art/LinChe");
        bodyFont=Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei","SimHei","Microsoft JhengHei","Arial Unicode MS","Arial"},28);
        titleFont=Font.CreateDynamicFontFromOSFont(new[]{"KaiTi","STKaiti","SimSun","Microsoft YaHei","Arial"},80);
        bloom=new Texture2D(128,128,TextureFormat.RGBA32,false);
        bloom.wrapMode=TextureWrapMode.Clamp;
        for(int y=0;y<128;y++)for(int x=0;x<128;x++){
            float a=Mathf.Max(0,1-Vector2.Distance(new Vector2(x,y),new Vector2(63.5f,63.5f))/63.5f);
            bloom.SetPixel(x,y,new Color(1,1,1,a*a));
        }
        bloom.Apply(false,true);
    }
    static void Fill(Rect r,Color color) {
        GUI.color=color;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=Color.white;
    }
    static void Border(Rect r,Color c,float w=1.5f) {
        Fill(R(r.x,r.y,r.width,w),c); Fill(R(r.x,r.yMax-w,r.width,w),c);
        Fill(R(r.x,r.y+w,w,r.height-2*w),c);Fill(R(r.xMax-w,r.y+w,w,r.height-2*w),c);
    }
    Texture2D jewel;
    void Diamond(float x,float y,float size,Color c){
        if(jewel==null){
            jewel=new Texture2D(32,32,TextureFormat.RGBA32,true);
            jewel.wrapMode=TextureWrapMode.Clamp;
            for(int v=0;v<32;v++)for(int u=0;u<32;u++){
                float a=Mathf.Clamp01(16-Mathf.Abs(u-15.5f)-Mathf.Abs(v-15.5f));
                jewel.SetPixel(u,v,new Color(1,1,1,a));
            }
            jewel.Apply(true,true);
        }
        float half=size*.71f;
        GUI.color=c;GUI.DrawTexture(R(x-half,y-half,half*2,half*2),jewel);GUI.color=Color.white;
    }
    void Glow(Vector2 p,float d,Color c) {GUI.color=c;GUI.DrawTexture(Center(p,d,d),bloom);GUI.color=Color.white;}
    void Text(Rect r,string s,int size,Color c,TextAnchor anchor=TextAnchor.MiddleLeft,bool bold=false,bool brush=false){
        label.font=brush?titleFont:bodyFont;
        label.fontSize=size;
        label.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;
        label.alignment=anchor;
        label.normal.textColor=c;
        label.hover.textColor=c;
        GUI.Label(r,s,label);
    }
    void Mid(Rect r,string s,int sz,Color c,bool bold=false,bool brush=false)=>Text(r,s,sz,c,TextAnchor.MiddleCenter,bold,brush);
    void Rule(float x,float y,float w){
        Fill(R(x,y,w,1.5f),Col(0xdcb976,.48f));
        Diamond(x+w/2,y,9,Gold);
        Diamond(x+w/2-18,y,4,Gold);Diamond(x+w/2+18,y,4,Gold);
    }
    void Frame(Rect r, Color fill) {
        Fill(r,fill);Border(r,Col(0xc09750),2);
        Border(Pad(r,6),Col(0xd2b273,.38f),1);
        foreach(int sx in new[]{-1,1})foreach(int sy in new[]{-1,1}){
            float x=r.center.x+(r.width/2-6)*sx,y=r.center.y+(r.height/2-6)*sy;
            Diamond(x,y,10,Gold);
        }
    }
    Vector2 pointer;
    bool Hover(Rect r)=>r.Contains(pointer);
    void CatchClick(Rect r,System.Action action){
        Event e=Event.current;
        if(e.type==EventType.MouseDown && e.button==0 && Hover(r)){
            pending=action;e.Use();
        }
    }
    void Button(Rect r,string title,System.Action action,bool primary=false,int sz=25){
        bool h=Hover(r);
        if(h)Glow(r.center,r.width*1.3f,Col(0xffd494,.12f));
        Fill(R(r.x,r.y+4,r.width,r.height),Col(0x071311,.62f));
        Fill(r,primary?(h?Col(0xffdc8c):Col(0xf3be65)):(h?Col(0x295848):Col(0x103630,.94f)));
        Border(r,primary?Col(0xffe8a9):Col(0xd4ad6c,h?1:.72f),2);
        if(primary){
            Border(Pad(r,5),Col(0x915a23,.62f),1);
            Diamond(r.x+22,r.center.y,8,Col(0x90541f));Diamond(r.xMax-22,r.center.y,8,Col(0x90541f));
        }
        Mid(r,title,sz,primary?Ink:(h?Paper:Col(0xf6e5bd)),primary);
        CatchClick(r,action);
    }
    void SmallButton(Rect r,string text,System.Action action){
        bool h=Hover(r);
        Fill(r,h?Col(0x285344):Col(0x092722,.84f));
        Border(r,h?Gold:Col(0xc8b589,.5f),1.5f);Mid(r,text,19,h?Gold:Paper);
        CatchClick(r,action);
    }
    void OnGUI(){
        EventType kind=Event.current.type;
        if(kind!=EventType.Repaint && kind!=EventType.MouseDown)return;
        if(label==null)label=new GUIStyle(GUI.skin.label){padding=new RectOffset(),margin=new RectOffset(),wordWrap=false,richText=false,clipping=TextClipping.Overflow};
        bool mapView=!infoOpen && (page==Page.Play || page==Page.Pause || page==Page.Clear);
        float layoutWidth=mapView?H:page==Page.Help?1040:W;
        float scale=Mathf.Min(Screen.width/layoutWidth,Screen.height/H);
        float dx=(Screen.width-W*scale)*.5f,dy=(Screen.height-H*scale)*.5f;
        pointer=(Event.current.mousePosition-new Vector2(dx,dy))/scale;
        var was=GUI.matrix;
        GUI.matrix=Matrix4x4.TRS(new Vector3(dx,dy,0),Quaternion.identity,new Vector3(scale,scale,1));
        var bounds=R(-dx/scale,-dy/scale,Screen.width/scale,Screen.height/scale);
        if(mapView && bounds.width>bounds.height)DrawScenery(bounds);
        else GUI.DrawTexture(bounds,forest,ScaleMode.ScaleAndCrop);
        if(page!=Page.Title)Fill(bounds,Col(0x001d1b,mapView ? .61f : board==null ? .81f : .89f));
        else Fill(bounds,Col(0x001d18,.06f));
        if(page==Page.Title)DrawTitle();
        else if(page==Page.Select)DrawSelect();
        else if(page==Page.Help)DrawHelp();
        else if(page==Page.End)DrawEnd();
        else {
            DrawGame(bounds);
            if(page!=Page.Play){Fill(bounds,Col(0x041310,.77f));DrawDialog();}
        }
        GUI.matrix=was;
    }
    void DrawTitle(){
        for(int i=0;i<40;i++){
            float p=i*4.912f,t=Clock*(.2f+(i%6)*.04f)+p;
            float x=565+(i*317)%1020+Mathf.Sin(t)*36,y=862-Mathf.Repeat(i*313+Clock*(6+i%9),800);
            float a=.46f*(Mathf.Sin(t*2)+1);
            Glow(new Vector2(x,y),24,Col(0xffca53,a));Diamond(x,y,2+i%3,Col(0xffeba4,a));
        }
        Glow(new Vector2(343,393),920,Col(0x001e16,.78f));
        Rule(119,174,437);
        Mid(R(66,183,546,50),"石 印 迷 城    ·    五 关 篇",24,Gold);
        Mid(R(60,230,548,152),"遗迹寻宝",122,Col(0x4a2a0b),true,true);
        Mid(R(58,223,548,152),"遗迹寻宝",122,Col(0xffe3a3),true,true);
        Mid(R(51,380,562,44),"沿着罗盘的回声，寻找失落的宝藏",23,Paper);
        Button(R(132,486,408,76),wins==0?"开始探索":wins==AllWins?"重游遗迹":"继续探索",ResumeOrBegin,true,30);
        Button(R(132,582,194,62),"选择关卡",Select);
        Button(R(346,582,194,62),"玩法说明",Help);
        Mid(R(91,680,490,40),"回车确认     ·     数字键 1 至 5 直选关卡",18,Soft);
        SmallButton(R(60,805,145,48),sound.Muted?"开启声音  M":"关闭声音  M",Mute);
        SmallButton(R(224,805,111,48),"退出游戏",Quit);
    }
    void DrawDialog(){
        bool clear=page==Page.Clear;
        var r=R(470,166,660,568);
        Frame(r,Col(0x0b322c));
        Glow(new Vector2(800,240),500,Col(0xf3b14b,.14f));
        Mid(R(470,201,660,45),"第 "+(stage+1)+" 关    /    "+board.Level.Name,22,Jade);
        Mid(R(470,250,660,94),clear?(stage==StageCount-1?"寻宝成功":"宝箱已开启"):"暂停探索",57,Paper,true,true);
        Rule(528,362,544);
        Mid(R(470,380,660,53),"行动 "+board.Moves+" 步       遇险 "+board.Hits+" 次       徽记 "+(board.HasBadge?"1":"0")+" / 1",22,Gold);
        Mid(R(470,442,660,41),clear?(board.HasBadge?"你带回了一枚遗迹徽记。":"宝藏已到手，还可以再来寻找徽记。"):"选择关卡或重玩会重新开始本关。",21,Soft);
        Button(R(532,517,536,76),clear?(stage==StageCount-1?"查看探险记录":"进入下一关"):"继续探索",()=>{if(clear)Advance();else Pause();},true,28);
        Button(R(532,619,256,63),"重玩本关",()=>BeginStage(stage),false,23);
        Button(R(812,619,256,63),"选择关卡",Select,false,23);
    }
    // 从标题画面的两侧取景，避开居中的人物。按比例裁切，不拉伸。
    void DrawScenery(Rect bounds){
        float wing=(bounds.width-bounds.height)*.5f+8;
        float ratio=wing/bounds.height*forest.height/forest.width;
        float left=Mathf.Min(.36f,ratio),right=Mathf.Min(.154f,ratio);
        GUI.DrawTextureWithTexCoords(R(bounds.xMin,bounds.yMin,wing,bounds.height),forest,
            R(.51f-left,(1-left/ratio)*.5f,left,left/ratio));
        GUI.DrawTextureWithTexCoords(R(bounds.xMax-wing,bounds.yMin,wing,bounds.height),forest,
            R(1-right,(1-right/ratio)*.5f,right,right/ratio));
    }
    string Objective(){
        if(board.Finished)return "宝箱已开启";
        if(board.IsOpen)return "石门已开，走到宝箱处";
        if(board.HasStone && !board.Pressed)return "把石块推上方形承重板";
        return "踩亮"+(board.Plates.Count==2?"两块":"菱形")+"石板，打开石门";
    }
    string PhaseLabel()=>board.Moon?"月夜  ·  蓝门开":"白昼  ·  金门开";
    string TrapLabel()=>board.NextSpikesSafe?"地刺可进":"地刺危险";
    void DrawGame(Rect bounds){
        if(!infoOpen){
            // 按短边铺满并保留完整外框。窄窗口的按钮只占外墙上沿。
            float edge=Mathf.Min(bounds.width,bounds.height)-32;
            Rect maze=Center(bounds.center,edge,edge);
            DrawBoard(maze);
            if(page==Page.Play)DrawMapControls(bounds,maze);
            return;
        }
        DrawBoard(R(92,48,804,804));
        float x=989;
        if(page==Page.Play)SmallButton(R(x+335,52,170,48),"收起信息  Tab",ToggleInfo);
        Text(R(x,54,270,44),"遗 迹 寻 宝    /    0"+(stage+1)+"     —     05",21,Gold,TextAnchor.MiddleLeft,true);
        Text(R(x,106,501,85),board.Level.Name,59,Paper,TextAnchor.MiddleLeft,true,true);
        Text(R(x,198,526,41),board.Level.Hint,23,Soft);
        Rule(x,261,505);
        Text(R(x,274,520,54),Objective(),28,Paper,TextAnchor.MiddleLeft,true);
        string progress=board.LitCount+" / "+board.Plates.Count;
        if(board.HasStone)progress=(board.Pressed?"已压住":"未压住")+(board.Plates.Count>0?"     "+progress:"");
        Row(334,board.HasStone?(board.Plates.Count>0?"承重板 / 石印":"承重板"):"机关石板",progress,board.IsOpen?Jade:Gold);
        Row(380,"遗迹徽记",board.HasBadge?"已拾取":"可选收集",board.HasBadge?Gold:Soft);
        Row(426,"行动步数",board.Moves.ToString(),Paper);
        if(board.HasGates){
            Text(R(x,476,260,39),PhaseLabel(),22,board.Moon?Col(0x95d5ff):Gold,TextAnchor.MiddleLeft,true);
            Text(R(x+216,476,289,39),board.HasSpikes?"下步"+TrapLabel():"紫色双向传送阵",22,
                board.HasSpikes?(board.NextSpikesSafe?Jade:Col(0xff9469)):Col(0xdabafa),TextAnchor.MiddleRight,true);
        }else Row(472,"巡逻守卫",board.Level.Routes.Length+" 名",Soft);
        Rule(x,531,505);
        float cd=Mathf.Max(0,echoReady-Now);
        string note=Echo?guideText:cd>0?"罗盘蓄能  "+Mathf.CeilToInt(cd)+" 秒":"回声罗盘已就绪";
        if(Now<toastEnd)note=toast;
        Text(R(x,546,526,47),note,note.Length>18?21:24,Now<hitUntil?Col(0xffab79):Jade,TextAnchor.MiddleLeft,true);
        Fill(R(x,601,505,4),Col(0x456155));Fill(R(x,601,505*(1-cd/12),4),Jade);
        int left=board.Level.GuardDelay-board.TimeStep%board.Level.GuardDelay;
        Text(R(x,617,530,40),"守卫每 "+board.Level.GuardDelay+" 步移动一次，"+(left==1?"下步移动":"还剩 "+left+" 步"),21,left==1?Gold:Soft);
        Text(R(x,675,530,40),"方向键 / WASD  移动     空格  等待     E  指路",21,Paper);
        Text(R(x,716,530,40),"Z  撤销      R  重来      H  说明",21,Paper);
        if(page==Page.Play){
            SmallButton(R(x+355,716,150,43),sound.Muted?"开启声音  M":"关闭声音  M",Mute);
            SmallButton(R(x,792,112,55),"撤销  Z",Undo);
            SmallButton(R(x+126,792,114,55),"说明  H",Help);
            SmallButton(R(x+254,792,128,55),"暂停  Esc",Pause);
            SmallButton(R(x+396,792,109,55),"主菜单",Title);
        }
    }
    void DrawMapControls(Rect bounds,Rect maze){
        bool wide=maze.xMin-bounds.xMin>=213;
        float x=wide?28:22, y=wide?26:5, height=wide?48:30;
        float left=bounds.xMin+x,right=bounds.xMax-x;
        SmallButton(R(right-166,bounds.yMin+y,166,height),"关卡信息  Tab",ToggleInfo);
        SmallButton(R(left,bounds.yMin+y,126,height),"暂停  Esc",Pause);
        SmallButton(R(left+(wide?0:136),bounds.yMin+y+(wide?60:0),wide?126:104,height),"撤销  Z",Undo);
        SmallButton(R(left+(wide?0:250),bounds.yMin+y+(wide?120:0),wide?126:104,height),"说明  H",Help);
        if(CanFitWindow){
            float fx=wide?right-166:right-332,fy=wide?y+height+12:y;
            SmallButton(R(fx,bounds.yMin+fy,wide?166:154,height),isFitted?"还原窗口  F":"贴合地图  F",ToggleWindowFit);
        }
        if(board.HasGates && wide){
            float top=bounds.yMax-(board.HasSpikes?113:74);
            Rect panel=R(right-166,top,166,board.HasSpikes?86:47);
            Fill(panel,Col(0x082724,.90f));Border(panel,Col(0xc8b589,.6f));
            Mid(R(panel.x,panel.y+3,166,40),PhaseLabel(),19,board.Moon?Col(0x9ad3ff):Gold,true);
            if(board.HasSpikes)Mid(R(panel.x,top+41,166,40),"下步"+TrapLabel(),19,board.NextSpikesSafe?Jade:Col(0xff9769),true);
        }
        string text=Now<toastEnd?toast:Echo?guideText:null;
        if(text==null && board.HasGates && !wide)text=PhaseLabel()+(board.HasSpikes?"     下步"+TrapLabel():"");
        if(text!=null){
            Rect note=Center(new Vector2(maze.center.x,maze.yMax-maze.width/board.Size*.5f),Mathf.Max(250,text.Length*21+52),Mathf.Min(42,maze.width/board.Size-5));
            Color accent=Now<hitUntil?Col(0xffab79):Jade;
            Fill(note,Col(0x062521,.96f));Border(note,accent,1.5f);
            Mid(note,text,20,accent,true);
        }
    }
    void Row(float y,string labelText,string value,Color color){
        Diamond(996,y+20,8,Gold);
        Text(R(1021,y,250,40),labelText,23,Soft);
        Text(R(1209,y,283,40),value,24,color,TextAnchor.MiddleRight,true);
    }
}

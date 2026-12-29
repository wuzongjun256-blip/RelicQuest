using UnityEngine;

public sealed partial class RelicGame
{
    bool mechanismHelp;
    readonly Texture2D[] sketches = new Texture2D[StageCount];
    static readonly string[] StageFocus = {
        "踩亮石板，穿过石门", "避开守卫或绕行南廊", "点亮两枚石印",
        "切换日月，穿越传送门", "推石压板，避开地刺"
    };

    static Color SketchColor(char tile) {
        switch(tile) {
            case '#': return Col(0xb78449);
            case 'A': case 'S': case 'W': return Jade;
            case 'C': case 'B': case 'U': return Gold;
            case 'T': return Paper;
            case 'M': return Col(0x71bdff);
            case 'O': return Col(0xcb97fc);
            case 'K': return Col(0x9baea3);
            case '^': return Col(0xee7255);
            default: return Col(0x0b201e);
        }
    }

    // 一格对应一个像素。关卡选择和通关记录共用缩略图。
    Texture2D Sketch(int index) {
        if(sketches[index]!=null)return sketches[index];
        var rows=RelicLevels.All[index].Rows;
        int size=rows.Length;
        var texture=new Texture2D(size,size,TextureFormat.RGBA32,false);
        texture.filterMode=FilterMode.Point;
        texture.wrapMode=TextureWrapMode.Clamp;
        for(int y=0;y<size;y++)for(int x=0;x<size;x++)
            texture.SetPixel(x,size-1-y,SketchColor(rows[y][x]));
        texture.Apply(false,true);
        return sketches[index]=texture;
    }
    void OnDisable() {
        for(int i=0;i<sketches.Length;i++) {
            if(sketches[i]!=null)Destroy(sketches[i]);
            sketches[i]=null;
        }
    }

    void DrawSelect() {
        Mid(R(0,42,W,78),"选择关卡",60,Paper,true,true);
        Rule(585,136,430);
        Mid(R(0,148,W,44),"点击地图，或按数字键 1 至 5 进入对应关卡",21,Soft);
        const float gap=20, width=276;
        float start=(W-(width+gap)*StageCount+gap)*.5f;
        for(int i=0;i<StageCount;i++) {
            int n=i;
            var level=RelicLevels.All[n];
            float x=start+n*(width+gap);
            Rect card=R(x,219,width,503);
            bool hover=Hover(card), won=(wins&(1<<n))!=0, marked=(marks&(1<<n))!=0;
            if(hover)Glow(card.center,495,Col(0xffdc87,.16f));
            Frame(card,hover?Col(0x1a5044):Col(0x0b302b,.98f));
            if(hover)Border(card,Gold,2.5f);
            Mid(R(x,241,width,38),"第 "+(n+1)+" 关",21,Gold,true);
            Mid(R(x,278,width,58),level.Name,39,Paper,true,true);

            var map=R(x+(width-180)/2,351,180,180);
            Fill(Pad(map,-5),Col(0x06231e));
            Border(Pad(map,-6),hover?Gold:Col(0x967949),1);
            GUI.DrawTexture(map,Sketch(n));
            Mid(R(x,547,width,34),level.Rows.Length+" × "+level.Rows.Length+"    /    "+level.Routes.Length+" 名守卫",19,Soft);
            Mid(R(x,583,width,36),StageFocus[n],20,Paper);
            Rule(x+24,637,width-48);
            if(won) {
                string score=best[n]>0?"最佳 "+best[n]+" 步":"已通关";
                Mid(R(x+10,649,132,49),score,18,Jade,true);
                Mid(R(x+143,649,116,49),marked?"徽记已得":"徽记未得",18,marked?Gold:Soft);
            } else {
                Mid(R(x,649,width,49),hover?"进入关卡":"尚未通关",20,hover?Gold:Soft,hover);
            }
            CatchClick(card,()=>BeginStage(n));
        }
        Button(R(489,773,300,65),"玩法说明  H",Help,false,23);
        Button(R(811,773,300,65),"返回主菜单  Esc",Title,false,23);
    }

    static readonly string[] BasicTerms={"移动","开门","巡逻","罗盘","徽记","撤销","界面"};
    static readonly string[] BasicTips={
        "方向键或 WASD 每次走一格，长按连走。空格原地等一步。",
        "踩亮所有菱形石板再去找宝箱。第五关还要用石块压住承重板。",
        "橙点标出巡逻路线。避开守卫所在格和它下一步要去的红框格。",
        "按 E 指路 5 秒，拾到尘瓶也能指路。穿过巡逻线时要看准时机。",
        "徽记可以跳过。遇险后回到入口，机关复位，已拾到的徽记保留。",
        "按 Z 撤销上一步，遇险后也能撤销。R 重来，Esc 暂停，M 开关声音。",
        "按 H 查看手记，Tab 开关信息。收起后按 F 贴合窗口（Windows 版）。"
    };

    void DrawHelp() {
        Frame(R(307,58,986,784),Col(0x092e29,.98f));
        Mid(R(307,82,986,78),mechanismHelp?"机关图解":"寻宝手记",53,Gold,true,true);
        Text(R(1090,100,134,42),mechanismHelp?"02   /   02":"01   /   02",19,Soft,TextAnchor.MiddleRight);
        Rule(373,178,854);
        if(mechanismHelp) {
            // 同一行的地刺分别展示下一步可进、下一步危险的实际标记。
            float pulse=.5f+.5f*Mathf.Sin(Clock*3.5f);
            GuideRow(0,"日月盘","走进圆盘，日门与月门交换开闭。","再次踏入可以切回，站在上面等待不会切换。");
            GuideGlyph(0,435,'T',pulse);
            GuideRow(1,"日月门","出发时金色日门开启，蓝色月门关闭。","切到月相后，月门打开，日门关闭。");
            GuideGlyph(1,402,'U',pulse);
            GuideGlyph(1,468,'M',pulse);
            GuideRow(2,"传送门","踏入紫色旋涡，立刻到达另一端。","先走出旋涡，再走进去就能原路返回。");
            GuideGlyph(2,435,'O',pulse);
            GuideRow(3,"承重板","将石块推上承重板，出现绿色对勾后让它留在原处。","只能推向空地、入口或承重板。推错可按 Z 撤销。");
            GuideGlyph(3,402,'K',pulse);
            GuideGlyph(3,468,'W',pulse);
            GuideRow(4,"地刺","地刺每五步伸出两步。边框预告下一步是否安全。","青绿框可进，红框勿入，也别在红框上等待。");
            GuideGlyph(4,402,'^',pulse);
            GuideGlyph(4,468,'^',pulse,2);
        } else {
            for(int i=0;i<BasicTerms.Length;i++) {
                float y=209+i*69;
                Diamond(381,y+24,8,Gold);
                Text(R(405,y,75,48),BasicTerms[i],23,Jade,TextAnchor.MiddleLeft,true);
                Text(R(493,y,754,48),BasicTips[i],21,Paper);
            }
        }
        Rule(373,701,854);
        Button(R(471,738,316,65),mechanismHelp?"基础操作  Tab":"机关图解  Tab",()=>mechanismHelp=!mechanismHelp,false,23);
        Button(R(813,738,316,65),"知道了",CloseHelp,true,24);
    }
    void GuideRow(int row,string name,string action,string tip) {
        float y=200+row*98;
        Text(R(526,y,110,87),name,24,Jade,TextAnchor.MiddleLeft,true);
        Text(R(645,y+7,598,36),action,21,Paper);
        Text(R(645,y+42,598,34),tip,20,Soft);
    }
    void GuideGlyph(int row,float cx,char tile,float pulse,int phase=0) {
        var r=R(cx-29,215+row*98,58,58);
        Fill(r,Col(0xeed9b2));
        Border(Pad(r,-1),Col(0xb28351),1.5f);
        DrawMechanism(r,tile,false,false,phase,pulse);
    }

    void DrawEnd() {
        Frame(R(335,53,930,794),Col(0x092c26,.97f));
        Mid(R(335,83,930,89),wins==AllWins?"遗迹探险完成":"探险记录",57,Gold,true,true);
        int cleared=0, badges=0;
        for(int i=0;i<StageCount;i++) {
            if((wins&(1<<i))!=0)cleared++;
            if((marks&(1<<i))!=0)badges++;
        }
        Mid(R(335,178,930,54),"已通关   "+cleared+" / "+StageCount+"        ·        遗迹徽记   "+badges+" / "+StageCount,25,Jade);
        Rule(409,256,782);
        for(int i=0;i<StageCount;i++) {
            float y=278+78*i;
            GUI.DrawTexture(R(424,y+8,48,48),Sketch(i));
            Text(R(502,y,280,64),"0"+(i+1)+"    "+RelicLevels.All[i].Name,27,Paper);
            Text(R(804,y,200,64),best[i]==0?"尚未通关":"最佳 "+best[i]+" 步",22,best[i]==0?Soft:Jade);
            bool marked=(marks&(1<<i))!=0;
            Diamond(1065,y+32,10,marked?Gold:Col(0x51796a));
            Text(R(1087,y,122,64),marked?"已收集":"未收集",21,marked?Gold:Soft);
        }
        Rule(409,680,782);
        Button(R(445,728,340,70),"重游关卡",Select,true);
        Button(R(815,728,340,70),"返回主菜单",Title);
    }
}


using UnityEngine;
using System.Collections.Generic;
using Result = RelicBoard.Result;

[RequireComponent(typeof(Camera), typeof(AudioListener), typeof(RelicSound))]
public sealed partial class RelicGame : MonoBehaviour
{
    enum Page { Title, Select, Help, Play, Pause, Clear, End }
    Page page, helpReturn;
    RelicBoard board;
    RelicSound sound;
    int stage, wins, marks;
    const int StageCount=5, AllWins=(1<<StageCount)-1;
    readonly int[] best=new int[StageCount];
    float readyAt, nextRepeat, walkStart, echoUntil, echoReady, toastEnd, hitUntil;
    string toast="";
    Vector2Int prev, prevStone, heldDirection;
    struct Turn {
        public RelicBoard.State boardState;
        public float echoLeft, cooldown;
        public bool facing;
    }
    readonly Stack<Turn> history=new Stack<Turn>();
    RelicCompass compass;
    readonly List<Vector2Int> guide=new List<Vector2Int>();
    int guideIndex;
    string guideText="";
    Vector2Int[] previousGuards;
    bool faceLeft, infoOpen;
    const string SaveKey="RelicQuest.v1.2.";
    const float MoveSeconds=.128f;
    float Now => Time.time;
    bool Echo => Now < echoUntil;
    public RelicBoard Board => board;

    void Start(){
        Application.targetFrameRate=60;
        QualitySettings.vSyncCount=0;
        sound=GetComponent<RelicSound>();
        Time.timeScale=1;
        wins=PlayerPrefs.GetInt(SaveKey+"wins",0);
        marks=PlayerPrefs.GetInt(SaveKey+"marks",0);
        for(int i=0;i<StageCount;i++)best[i]=PlayerPrefs.GetInt(SaveKey+"best"+i,0);
        sound.Muted=PlayerPrefs.GetInt(SaveKey+"mute",0)==1;
        infoOpen=PlayerPrefs.GetInt(SaveKey+"showInfo",0)==1;
        LoadArt();
        Title();
    }
    void OnDestroy(){
        Time.timeScale=1;
        foreach(var icon in mechanismIcons)if(icon!=null)Destroy(icon);
        if(bloom!=null)Destroy(bloom);
        if(jewel!=null)Destroy(jewel);
    }
    void Title(){RestoreWindow();Time.timeScale=1;page=Page.Title;sound.SetStage(-1);board=null;}
    void Select(){Title();page=Page.Select;}
    void Help(){
        mechanismHelp=(page==Page.Pause||page==Page.Play)&&stage>=3;
        helpReturn=page;
        if(page==Page.Play)Time.timeScale=0;
        page=Page.Help;
    }
    void CloseHelp(){
        page=helpReturn;
        if(page==Page.Play){Time.timeScale=1;readyAt=Now+.15f;}
    }
    void Mute(){
        sound.Muted=!sound.Muted;
        PlayerPrefs.SetInt(SaveKey+"mute",sound.Muted?1:0);PlayerPrefs.Save();
    }
    void ToggleInfo(){
        if(page!=Page.Play)return;
        infoOpen=!infoOpen;
        if(infoOpen)RestoreWindow();
        PlayerPrefs.SetInt(SaveKey+"showInfo",infoOpen?1:0);
        PlayerPrefs.Save();
    }
    void Pause(){
        if(page==Page.Play){page=Page.Pause;Time.timeScale=0;}
        else if(page==Page.Pause){page=Page.Play;Time.timeScale=1;readyAt=Now+.1f;}
    }
    void Advance(){
        if(stage+1<StageCount) BeginStage(stage+1);
        else { RestoreWindow();page=Page.End; sound.SetStage(-1); }
    }
    int NextLevel {get{for(int i=0;i<StageCount;i++) if((wins&(1<<i))==0) return i; return 0;}}
    void ResumeOrBegin(){if(wins==AllWins)Select();else BeginStage(NextLevel);}
    public void BeginStage(int index){
        Time.timeScale=1;
        stage=index;
        board=new RelicBoard(RelicLevels.All[index]);
        prev=board.Player;prevStone=board.Stone;
        history.Clear();guide.Clear();guideIndex=0;guideText="";
        compass=new RelicCompass(board);
        previousGuards=new Vector2Int[board.Level.Routes.Length];
        for(int i=0;i<previousGuards.Length;i++) previousGuards[i]=board.Guard(i);
        page=Page.Play;
        echoReady=echoUntil=toastEnd=hitUntil=0;
        faceLeft=false;
        walkStart=Now-1;
        heldDirection=Vector2Int.zero;
        readyAt=Now+.14f;
        sound.SetStage(stage);
        if(stage==3)Message("踩圆盘切换日月，紫色旋涡可传送",4);
        if(stage==4)Message("推石压住方槽，地刺绿框时可进",4);
    }
    void Message(string text,float seconds=2.2f){toast=text;toastEnd=Now+seconds;}
    void Pulse(){
        if(page!=Page.Play)return;
        if(Now<echoReady){Message("罗盘蓄能中，还需 "+Mathf.CeilToInt(echoReady-Now)+" 秒",1.2f);return;}
        echoUntil=Now+5;echoReady=Now+12;
        sound.Play("compass");
        RefreshGuide();
        toastEnd=0;
    }
    void RefreshGuide(){
        guideIndex=0;
        compass.Plan(guide);
        DescribeGuide();
    }
    void DescribeGuide(){
        if(guideIndex>=guide.Count){guideText="路线受阻，按 Z 撤回再试";return;}
        guideText="罗盘";
        for(int i=guideIndex;i<Mathf.Min(guideIndex+3,guide.Count);i++){
            var dir=guide[i];
            guideText+="　"+(dir==Vector2Int.zero?"等":dir.x>0?"右":dir.x<0?"左":dir.y>0?"下":"上");
        }
        if(guide[guideIndex]==Vector2Int.zero)guideText+="　空格等待";
    }
    void Undo(){
        if(page!=Page.Play)return;
        if(history.Count==0){Message("当前已在起点，暂无可撤销的行动",1.5f);return;}
        var turn=history.Pop();
        board.Restore(turn.boardState);faceLeft=turn.facing;
        prev=board.Player;prevStone=board.Stone;walkStart=Now-1;hitUntil=0;
        for(int i=0;i<previousGuards.Length;i++)previousGuards[i]=board.Guard(i);
        heldDirection=Vector2Int.zero;readyAt=Now+.12f;
        echoReady=Now+turn.cooldown;echoUntil=Now+turn.echoLeft;
        if(Echo)RefreshGuide();
        sound.Play("undo");Message("已撤回一步",.78f);
    }
    void StoreWin(){
        wins|=1<<stage;
        if(board.HasBadge)marks|=1<<stage;
        if(best[stage]==0||best[stage]>board.Moves)best[stage]=board.Moves;
        PlayerPrefs.SetInt(SaveKey+"wins",wins);
        PlayerPrefs.SetInt(SaveKey+"marks",marks);
        PlayerPrefs.SetInt(SaveKey+"best"+stage,best[stage]);
        PlayerPrefs.Save();
    }
    public void Act(Vector2Int delta){
        if(page!=Page.Play)return;
        var before=board.Capture();
        var result=board.Move(delta);
        bool consumed=board.Moves!=before.Moves;
        if(consumed){
            history.Push(new Turn{boardState=before,facing=faceLeft,echoLeft=Mathf.Max(0,echoUntil-Now),cooldown=Mathf.Max(0,echoReady-Now)});
            prev=before.Player;prevStone=before.Stone;
            for(int i=0;i<previousGuards.Length;i++)previousGuards[i]=board.Guard(i,board.TimeStep==0?0:-1);
            walkStart=Now;
            if(delta.x!=0)faceLeft=delta.x<0;
            if(toastEnd>Now)toastEnd=Now;
        }
        switch(result) {
            case Result.Blocked:sound.Play("wall");break;
            case Result.Locked:sound.Play("wall");Message(board.HasStone&&!board.Pressed?"石门紧闭，石块须压住方槽":"石门紧闭，先踩亮所有石板");break;
            case Result.Gate:sound.Play("wall");Message(board.Moon?"日门紧闭，踩日月盘切回白昼":"月门紧闭，踩日月盘切到月夜");break;
            case Result.StoneBlocked:sound.Play("wall");Message("石块推不动，按 Z 可撤回上一步");break;
            case Result.Shift:sound.Play("shift");Message(board.Moon?"切换到月夜，蓝色月门开启":"切换到白昼，金色日门开启");break;
            case Result.Warp:prev=board.Player;sound.Play("warp");Message("穿过传送阵，抵达另一端");break;
            case Result.Push:
                sound.Play("stone");
                if(before.Stone==board.Weight)Message("石块移开，承重板已松开");
                else if(!compass.StoneCanReturn(board.Stone))Message("石块已推入死角，按 Z 撤回");
                break;
            case Result.Weight:sound.Play("plate");Message("承重板已压住，再点亮石印");break;
            case Result.Spike:
            case Result.Hit:
                sound.Play("hit");prev=board.Player;prevStone=board.Stone;walkStart=Now-1;
                hitUntil=Now+.55f;echoUntil=echoReady=0;
                Message((result==Result.Spike?"触碰地刺":"遇到守卫")+(board.HasBadge?"，徽记保留，Z 可撤回":"，已回入口，Z 可撤回"),2.6f);
                readyAt=hitUntil;break;
            case Result.Dust: sound.Play("dust");echoUntil=Now+5;Message("尘瓶自动生效，附近线索显现 5 秒");break;
            case Result.Plate:sound.Play("plate");Message(board.HasStone&&!board.Pressed?"石印已亮，再推石压住方槽":"一枚石印已亮，再寻找另一块石板");break;
            case Result.Door:sound.Play("door");Message("石门已开启，穿过门去找宝箱");break;
            case Result.Badge:sound.Play("badge");Message("拾得遗迹徽记，抵达宝箱即可带出");break;
            case Result.Win:sound.Play("win");StoreWin();page=Page.Clear;toastEnd=0;break;
            case Result.Wait:sound.Play("wait");break;
            default:sound.Play("step");break;
        }
        if(consumed && Echo && !board.Finished){
            if(result!=Result.Dust && guideIndex<guide.Count && guide[guideIndex]==delta){
                guideIndex++;DescribeGuide();
            }else RefreshGuide();
        }
    }
    static bool Down(KeyCode a, KeyCode b)=>Input.GetKeyDown(a)||Input.GetKeyDown(b);
    static bool Held(KeyCode a, KeyCode b)=>Input.GetKey(a)||Input.GetKey(b);
    static Vector2Int Direction(bool fresh) {
        if(fresh ? Down(KeyCode.UpArrow,KeyCode.W):Held(KeyCode.UpArrow,KeyCode.W))return Vector2Int.down;
        if(fresh ? Down(KeyCode.DownArrow,KeyCode.S):Held(KeyCode.DownArrow,KeyCode.S))return Vector2Int.up;
        if(fresh ? Down(KeyCode.LeftArrow,KeyCode.A):Held(KeyCode.LeftArrow,KeyCode.A))return Vector2Int.left;
        if(fresh ? Down(KeyCode.RightArrow,KeyCode.D):Held(KeyCode.RightArrow,KeyCode.D))return Vector2Int.right;
        return Vector2Int.zero;
    }
    void Update(){
        if(pending!=null){var call=pending;pending=null;sound.Play("tap");call();return;}
        bool ok=Down(KeyCode.Return,KeyCode.KeypadEnter), back=Input.GetKeyDown(KeyCode.Escape);
        if(Input.GetKeyDown(KeyCode.M))Mute();
        if(page==Page.Help){
            if(back||ok||Input.GetKeyDown(KeyCode.H))CloseHelp();
            else if(Input.GetKeyDown(KeyCode.Tab)||Down(KeyCode.LeftArrow,KeyCode.RightArrow))mechanismHelp=!mechanismHelp;
            return;
        }
        if(page==Page.Title||page==Page.Select){
            if(back && page==Page.Select){Title();return;}
            if(Input.GetKeyDown(KeyCode.H)){Help();return;}
            if(Input.GetKeyDown(KeyCode.Tab)){if(page==Page.Title)Select();else Title();return;}
            for(int i=0;i<StageCount;i++)if(Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1+i))||Input.GetKeyDown((KeyCode)((int)KeyCode.Keypad1+i))){BeginStage(i);return;}
            if(ok){if(page==Page.Title)ResumeOrBegin();else BeginStage(NextLevel);}
            return;
        }
        if(page==Page.End){if(ok||back)Title();return;}
        if(page==Page.Clear){if(ok)Advance();else if(back)Select();else if(Input.GetKeyDown(KeyCode.R))BeginStage(stage);return;}
        if(back){Pause();return;}
        if(Input.GetKeyDown(KeyCode.R)){BeginStage(stage);return;}
        if(page==Page.Pause){if(ok)Pause();else if(Input.GetKeyDown(KeyCode.H))Help();return;}
        if(Input.GetKeyDown(KeyCode.H)){Help();return;}
        if(Input.GetKeyDown(KeyCode.Z)){Undo();return;}
        if(Input.GetKeyDown(KeyCode.Tab)){sound.Play("tap");ToggleInfo();return;}
        if(!infoOpen && CanFitWindow && Input.GetKeyDown(KeyCode.F)){sound.Play("tap");ToggleWindowFit();return;}
        if(Now<readyAt)return;
        if(Input.GetKeyDown(KeyCode.E))Pulse();
        var d=Direction(true);
        bool first=d!=Vector2Int.zero;
        if(!first)d=Direction(false);
        if(Input.GetKeyDown(KeyCode.Space)) {Act(Vector2Int.zero);nextRepeat=Now+.2f;return;}
        if(d==Vector2Int.zero){heldDirection=d;return;}
        if(first||d!=heldDirection||Now>=nextRepeat){
            nextRepeat=Now+(first||d!=heldDirection ? .28f : .172f);
            heldDirection=d;Act(d);
        }
    }
    void OnApplicationFocus(bool focus){if(!focus && page==Page.Play)Pause();}
    void Quit(){
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying=false;
#else
        Application.Quit();
#endif
    }
}

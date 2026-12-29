using UnityEngine;

public sealed partial class RelicGame
{
    // 游戏和手记共用同一批机关图标。首次显示时生成纹理，后续只更新光晕。
    enum MechanismIcon {
        Day, Night, SunOpen, SunClosed, MoonOpen, MoonClosed, Portal,
        Socket, Loaded, Block, Secured, SpikesDown, SpikesWarning, SpikesUp, SpikesLowering, Count
    }
    readonly Texture2D[] mechanismIcons = new Texture2D[(int)MechanismIcon.Count];

    void DrawMechanism(Rect r, char tile, bool moon, bool pressed, int phase, float pulse)
    {
        if(Event.current.type!=EventType.Repaint)return;
        MechanismIcon id;
        switch(tile){
            case 'T': id=moon?MechanismIcon.Night:MechanismIcon.Day; break;
            case 'U': id=moon?MechanismIcon.SunClosed:MechanismIcon.SunOpen; break;
            case 'M': id=moon?MechanismIcon.MoonOpen:MechanismIcon.MoonClosed; break;
            case 'O': id=MechanismIcon.Portal; break;
            case 'W': id=pressed?MechanismIcon.Loaded:MechanismIcon.Socket; break;
            case 'K': id=pressed?MechanismIcon.Secured:MechanismIcon.Block; break;
            case '^':
                // 外框预告下次行动的结果。第 4 拍仍有尖刺，但走入时会收回。
                id=phase==2?MechanismIcon.SpikesWarning:phase==3?MechanismIcon.SpikesUp:
                   phase==4?MechanismIcon.SpikesLowering:MechanismIcon.SpikesDown;
                break;
            default:return;
        }
        int index=(int)id;
        if(mechanismIcons[index]==null)mechanismIcons[index]=new Relief().Bake(id);
        GUI.DrawTexture(r,mechanismIcons[index]);
        float size=Mathf.Min(r.width,r.height);
        if(tile=='O'){
            Glow(r.center,size*1.3f,Col(0xad65ff,.18f+.34f*pulse));
            Diamond(r.center.x,r.y+size*(.23f-.11f*pulse),size*(.12f+.04f*pulse),Col(0xffeaff));
        }else if(id==MechanismIcon.SpikesWarning)
            Glow(r.center,size*1.45f,Col(0xff5122,.48f*pulse));
        else if(id==MechanismIcon.Secured)
            Glow(r.center,size*1.1f,Col(0x45ffd2,.18f+.2f*pulse));
    }

    // 96 像素的图样保留细边和浮雕，缩小到 20 × 20 棋盘时仍以轮廓区分机关。
    sealed class Relief
    {
        const int N=96;
        const int Dark=0x41271e, Bronze=0x905221, Brass=0xe4a64b, Light=0xffe39b;
        const int Sea=0x0e5348, Mint=0x57f7ce, Ice=0xe7ffed;
        readonly Color32[] pixels=new Color32[N*N];

        static int Blend(int a,int b,float t){
            t=Mathf.Clamp01(t);
            int r=(int)Mathf.Lerp(a>>16,b>>16,t);
            int g=(int)Mathf.Lerp((a>>8)&255,(b>>8)&255,t);
            int z=(int)Mathf.Lerp(a&255,b&255,t);
            return (r<<16)|(g<<8)|z;
        }
        void Dot(int x,int y,int color,byte alpha=255){
            if((uint)x>=N || (uint)y>=N)return;
            pixels[(N-1-y)*N+x]=new Color32((byte)(color>>16),(byte)(color>>8),(byte)color,alpha);
        }
        void Box(int x,int y,int w,int h,int top,int bottom=-1,int radius=0,byte opacity=255){
            for(int j=0;j<h;j++){
                int rgb=bottom<0?top:Blend(top,bottom,j/(float)h);
                int dy=radius-Mathf.Min(j,h-1-j);
                int pad=dy>0?radius-(int)Mathf.Sqrt(radius*radius-dy*dy):0;
                for(int i=pad;i<w-pad;i++)Dot(x+i,y+j,rgb,opacity);
            }
        }
        void Oval(int cx,int cy,int rx,int ry,int top,int bottom=-1,byte opacity=255){
            for(int j=-ry;j<=ry;j++){
                int rgb=bottom<0?top:Blend(top,bottom,(j+ry)/(2f*ry));
                int dx=(int)(rx*Mathf.Sqrt(1f-(float)(j*j)/(ry*ry)));
                for(int i=-dx;i<=dx;i++)Dot(cx+i,cy+j,rgb,opacity);
            }
        }
        void Disc(int cx,int cy,int r,int color){Oval(cx,cy,r,r,color);}
        void Line(int x0,int y0,int x1,int y1,int width,int color){
            int len=Mathf.Max(Mathf.Abs(x1-x0),Mathf.Abs(y1-y0));
            if(len==0){Disc(x0,y0,width,color);return;}
            for(int i=0;i<=len;i++)Disc(x0+(x1-x0)*i/len,y0+(y1-y0)*i/len,width,color);
        }
        void Stud(int x,int y){
            Disc(x,y,4,Dark);Oval(x,y,3,3,Light,Bronze);Disc(x-1,y-1,1,0xfff8c6);
        }
        void Sun(int x,int y,int r){
            for(int i=0;i<8;i++){
                float a=i*Mathf.PI/4f;
                int dx=Mathf.RoundToInt(Mathf.Cos(a)*r),dy=Mathf.RoundToInt(Mathf.Sin(a)*r);
                Line(x+dx*3/4,y+dy*3/4,x+dx,y+dy,Mathf.Max(2,r/8),0xffc740);
            }
            Oval(x,y,r*3/5,r*3/5,0xfffcb8,0xffad18);
            Disc(x-2,y-2,r/4,0xffffde);
        }
        void Moon(int x,int y,int r,int bg){
            Oval(x,y,r,r,0xf3ffff,0x60d8ff);
            Disc(x+r/2,y-r/3,r*5/6,bg);
            int sx=x+r*2/3,sy=y-r/3;
            Line(sx-3,sy,sx+3,sy,1,0xf1fcff);Line(sx,sy-4,sx,sy+4,1,0xf1fcff);
        }

        void Dial(bool night){
            Oval(48,55,45,39,Dark,-1,105);
            Oval(48,50,43,42,Dark);
            Oval(48,46,42,40,0xffdf8a,Bronze);
            Oval(48,46,37,35,Bronze,Light);
            Oval(48,46,34,32,Dark);
            // 青蓝与琥珀两半盘始终可见，顶端与底端的卡榫指向当前状态。
            for(int j=-29;j<=29;j++){
                int edge=(int)(31*Mathf.Sqrt(1f-j*j/841f));
                for(int i=2;i<=edge;i++){
                    Dot(48-i,46+j,night?0x633723:0xa4500c);
                    Dot(48+i,46+j,night?0x1766ad:0x193966);
                }
            }
            Sun(32,46,12);
            Moon(64,46,12,night?0x1766ad:0x193966);
            Stud(9,46);Stud(87,46);
            int peg=night?60:36,gem=night?0x72ddff:0xffd72e;
            for(int j=0;j<2;j++){
                int yy=j==0?12:80;
                Disc(peg,yy,6,Dark);Disc(peg,yy,4,gem);Disc(peg-1,yy-1,2,0xfffeea);
            }
        }
        void Gate(bool night,bool open){
            int dark=night?0x102843:0x5b3016;
            int mid=night?0x2b74ac:0xd08416;
            int edge=night?0x70e2ff:0xffdb59;
            int lit=night?0xe0faff:0xfff5b0;
            if(open){
                Box(9,12,78,78,edge,-1,3,78);
                Box(7,85,82,5,dark);Box(10,85,76,3,edge);
            }else{
                Box(5,7,86,85,Dark,-1,4);
                Box(12,12,72,74,mid,dark,3);
                for(int x=22;x<75;x+=13){
                    Box(x,22,5,61,dark); Box(x+1,22,2,61,mid);
                }
                Box(12,75,72,10,dark);Box(13,75,70,5,edge,mid);
                Box(45,13,6,72,Dark);
            }
            for(int i=0;i<2;i++){
                int x=i==0?4:76;
                Box(x,12,16,79,Dark,-1,3);
                Box(x+3,14,10,72,edge,mid);
                Box(x+4,24,3,47,lit,edge);
                Box(x-2,73,20,18,Dark,-1,3);
                Box(x+1,75,14,12,lit,mid,2);Stud(x+8,81);
            }
            Box(1,5,94,20,Dark,-1,4);Box(4,8,88,13,lit,mid,2);
            Box(7,10,82,3,edge);Stud(12,15);Stud(84,15);
            int cy=open?22:47,rad=open?19:27;
            Disc(48,cy,rad,Dark);Oval(48,cy,rad-3,rad-3,lit,mid);Disc(48,cy,rad-6,dark);
            if(night)Moon(48,cy,rad-9,dark);else Sun(48,cy,rad-10);
        }
        void Portal(){
            Oval(48,62,45,29,Dark,-1,114);
            Oval(48,58,44,30,0x372041);
            Oval(48,55,42,28,Light,Bronze);
            Oval(48,55,39,26,0x55236a);
            Oval(48,55,36,23,0xffdcff,0x9d56ff);
            Oval(48,55,31,19,0x280e51,0x6c23c7);
            for(int i=0;i<130;i++){
                float t=i/130f,a=t*10;
                int x=48+Mathf.RoundToInt(t*Mathf.Cos(a)*30);
                int y=55+Mathf.RoundToInt(t*Mathf.Sin(a)*17);
                Disc(x,y,2,Blend(0xfbf3ff,0xa367ff,t));
            }
            for(int i=0;i<2;i++){
                int x=i==0?15:81;
                Line(x,46,x,30,6,0x542172);Line(x,44,x,31,3,0xc57aff);
                Disc(x,29,5,0xffffff);Disc(x,29,3,0xe586ff);
            }
            Stud(48,82);
        }
        void Socket(bool pressed){
            Box(5,7,86,85,Dark,-1,8);
            Box(8,10,80,78,Bronze,Light,5);
            Box(13,14,70,68,0x132e30,0x417572,3);
            Box(21,22,54,52,pressed?Ice:Mint,-1,3);
            Box(28,29,40,38,Sea);
            Box(33,34,30,28,0x215552,0x34857f);
            for(int x=15;x<=81;x+=66)for(int y=16;y<=80;y+=64)Stud(x,y);
        }
        void Block(bool pressed){
            Box(4,11,88,84,Dark,-1,8,123);
            Box(5,6,86,85,pressed?Sea:0x2f3132,-1,7);
            Box(9,10,78,77,0x55605a,0x34363c,4);
            Box(9,9,78,67,0xddd9b5,0x777b6f,4);
            Box(13,13,70,60,0x666a62,0x414345,3);
            Box(15,15,66,55,0x969b86,0x575e5d,3);
            for(int x=12;x<=72;x+=60){
                Box(x,10,12,64,Light,Bronze,2);
                Box(x,72,12,15,Bronze,Dark);
                Stud(x+6,20);Stud(x+6,66);
            }
            Box(22,20,52,48,Dark,-1,3);
            Box(25,23,46,42,pressed?Mint:0xbce6d1,pressed?0x13ba77:0x508a82);
            Box(30,28,36,32,pressed?0x139d6f:0x174842);
            if(pressed){
                Box(36,35,24,21,0x108c68);
                Line(35,44,45,52,4,Ice);Line(45,52,61,35,4,Ice);
                Box(12,76,72,7,Mint,Sea);
            }else{
                Box(36,34,24,20,0x7ea597,0x426d6b);
                Box(39,37,18,14,0x457871,0x326460);
            }
        }
        void Spikes(MechanismIcon id){
            bool warning=id==MechanismIcon.SpikesWarning;
            bool rising=id==MechanismIcon.SpikesUp;
            bool lowering=id==MechanismIcon.SpikesLowering;
            bool danger=rising||warning;
            int rim=danger?0xff3624:0x45ffc8;
            int baseColor=danger?0x681e17:0x134e44;
            Box(3,4,90,88,baseColor,-1,7);
            Box(7,8,82,80,rim,-1,4);
            Box(13,14,70,68,danger?0x812d22:0x31524e,danger?0x381416:0x162e32,3);
            for(int i=0;i<3;i++){
                int x=26+i*22,baseY=i==1?70:62;
                int h=rising?(i==1?53:37):warning?17:lowering?23:11;
                Oval(x,baseY,13,7,0x140e0d);
                for(int j=0;j<h;j++){
                    int w=1+j*10/h;
                    int left=rising?0xffdabb:warning?0xffbd40:0xddecd6;
                    int right=rising?0xff482b:warning?0xc45613:0x85a292;
                    for(int k=-w;k<=w;k++)Dot(x+k,baseY-h+j,k<0?left:right);
                }
            }
            if(warning){
                Box(38,16,20,39,0x6f1b0f,-1,5);
                Box(42,18,12,31,0xffffc3,0xffc12c,4);
                Disc(48,62,10,0x772115);Disc(48,62,6,0xffdd55);
            }else if(lowering){
                Line(32,24,48,38,5,Mint);
                Line(48,38,64,24,5,Mint);
            }
        }
        public Texture2D Bake(MechanismIcon id){
            switch(id){
                case MechanismIcon.Day:case MechanismIcon.Night:
                    Dial(id==MechanismIcon.Night);break;
                case MechanismIcon.SunOpen:case MechanismIcon.SunClosed:
                    Gate(false,id==MechanismIcon.SunOpen);break;
                case MechanismIcon.MoonOpen:case MechanismIcon.MoonClosed:
                    Gate(true,id==MechanismIcon.MoonOpen);break;
                case MechanismIcon.Portal:Portal();break;
                case MechanismIcon.Socket:case MechanismIcon.Loaded:
                    Socket(id==MechanismIcon.Loaded);break;
                case MechanismIcon.Block:case MechanismIcon.Secured:
                    Block(id==MechanismIcon.Secured);break;
                default:Spikes(id);break;
            }
            var texture=new Texture2D(N,N,TextureFormat.RGBA32,true);
            texture.wrapMode=TextureWrapMode.Clamp;
            texture.filterMode=FilterMode.Trilinear;
            texture.SetPixels32(pixels);
            texture.Apply(true,true);
            return texture;
        }
    }
}

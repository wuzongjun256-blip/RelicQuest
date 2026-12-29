using System;
using System.Runtime.InteropServices;
using UnityEngine;

public sealed partial class RelicGame
{
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
    // 只调整当前游戏窗口的外框，保留显示器分辨率及其他窗口的位置。
    [StructLayout(LayoutKind.Sequential)]
    struct WindowRect {
        public int left,top,right,bottom;
        public int Width => right-left;
        public int Height => bottom-top;
    }
    [DllImport("user32.dll")] static extern IntPtr GetActiveWindow();
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern IntPtr FindWindow(string className,string title);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h,out uint id);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h,out WindowRect r);
    [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr h,out WindowRect r);
    [DllImport("user32.dll")] static extern bool IsZoomed(IntPtr h);
    [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h,int cmd);
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h,IntPtr order,int x,int y,int w,int height,uint flags);
    const uint KeepOrderAndFocus=0x14;
    const int Maximize=3, Restore=9;
    WindowRect beforeFit;
    bool wasMaximized;
    IntPtr fittedWindow;
    bool isFitted => fittedWindow!=IntPtr.Zero;
    bool CanFitWindow => !Screen.fullScreen && (isFitted || Screen.width!=Screen.height);
    void ToggleWindowFit(){
        if(page!=Page.Play || infoOpen || !CanFitWindow)return;
        if(isFitted){RestoreWindow();return;}
        IntPtr h=GetActiveWindow();
        if(h==IntPtr.Zero)h=FindWindow("UnityWndClass",Application.productName);
        GetWindowThreadProcessId(h,out uint owner);
        using(var process=System.Diagnostics.Process.GetCurrentProcess()){
            if(h==IntPtr.Zero || owner!=process.Id){Message("可手动拖动窗口边缘调整大小");return;}
        }
        wasMaximized=IsZoomed(h);
        if(wasMaximized)ShowWindow(h,Restore);
        if(GetWindowRect(h,out beforeFit) && GetClientRect(h,out WindowRect client)){
            int size=Math.Min(client.Width,client.Height);
            int dx=client.Width-size,dy=client.Height-size;
            if(size>0 && SetWindowPos(h,IntPtr.Zero,beforeFit.left+dx/2,beforeFit.top+dy/2,
                    beforeFit.Width-dx,beforeFit.Height-dy,KeepOrderAndFocus)){
                fittedWindow=h;
                return;
            }
        }
        if(wasMaximized)ShowWindow(h,Maximize);
        Message("可手动拖动窗口边缘调整大小");
    }
    void RestoreWindow(){
        if(!isFitted)return;
        if(!Screen.fullScreen){
            SetWindowPos(fittedWindow,IntPtr.Zero,beforeFit.left,beforeFit.top,
                    beforeFit.Width,beforeFit.Height,KeepOrderAndFocus);
            if(wasMaximized)ShowWindow(fittedWindow,Maximize);
        }
        fittedWindow=IntPtr.Zero;
    }
    void OnApplicationQuit(){RestoreWindow();}
#else
    bool isFitted => false;
    bool CanFitWindow => false;
    void ToggleWindowFit(){}
    void RestoreWindow(){}
#endif
}

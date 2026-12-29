// DellWake 1.1  |  Windows 11 x64, .NET Framework 4.8
// Only watches the local built-in panel + a single Dell S2725QS over HDMI.
using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using System.Windows.Forms;
using System.Drawing;
using System.Diagnostics;
using System.Text;
using System.Threading;
using System.Reflection;
using System.Globalization;
[assembly: AssemblyTitle("DellWake")]
[assembly: AssemblyDescription("S2725QS 外屏自动恢复")]
[assembly: AssemblyVersion("1.1.0.0")]

internal sealed class Layout {
    public int Internal, Dell, Other, Active, Error;
    public double Hz;
    public string PanelSource, DellSource;
    public bool Available;
    public uint Topology;
    public bool Pair { get { return Error==0 && Other==0 && Internal==1 && Available; } }
    public bool Normal { get { return Pair && Active==2 && Dell==1; } }
    public bool Lost { get { return Pair && Active==1 && Dell==0; } }
    public bool Extended { get {return Normal && PanelSource!=DellSource;} }
    public bool Mirror { get { return Normal && PanelSource!=null && PanelSource==DellSource; } }
    public bool High { get {return Extended && Hz>=100; } }
    public static bool Match(Layout live, Layout saved) {
        return live.Lost && saved.High && saved.Topology==4;
    }
    public override string ToString() {
        if(Error!=0) return "查询错误 "+Error;
        return string.Format(CultureInfo.InvariantCulture,"内屏 {0}   戴尔 {1}   其他 {2}",Internal==1?"启用":"未启用",
            Dell==1?Hz.ToString("0.##",CultureInfo.InvariantCulture)+" Hz":Available?"可用但未启用":"未检测到", Other);
    }
}

// Wake timing policy. Testable without changing display topology.
internal sealed class Adaptive {
    public enum Step { Wait, Extend, Done, RecoverSlow, Stop, Internal }
    internal int Rounds, Extends, HoldMs;
    long started, stable, seen, lastSample, failSince, okSince;
    string key;
    int count, bad, good;
    internal static int FirstCheckDelay(long sinceWake) {
        // Do not charge the time spent at the lock screen a second time.
        return (int)Math.Max(0,1050-Math.Max(0,sinceWake));
    }
    internal void Begin(bool conservative) {
        Rounds=Extends=0; HoldMs=conservative?3650:1000;
    }
    internal void Cloning(long now) {
        ++Rounds; Extends=0; started=now; key=null; count=0; stable=-1; seen=-1; lastSample=-1;
        if(Rounds>1) HoldMs=3650;
    }
    internal Step Clone(long now,Layout active,Layout db) {
        if(active.Error==0 && active.Other!=0) return Step.Stop;
        if(active.Extended && db.Topology==4 && db.Error==0) return Step.Done;
        bool sameImage=active.Mirror && db.Error==0 && db.Topology==2 && active.Hz>0 && active.Hz<100;
        if(!sameImage) { key=null; count=0; }
        else {
            string current=active.DellSource+"|"+active.Hz.ToString("F2",CultureInfo.InvariantCulture);
            if(current!=key || now-lastSample>600) { key=current; stable=now; count=0; }
            if(seen<0) seen=now;
            ++count; lastSample=now;
            if(count>=3 && now-stable>=700 && now-started>=HoldMs && now-seen>=700)
                return Step.Extend;
        }
        // If reads were transient or the clone mode used another timing, retire the
        // clone with a bounded restore attempt. Do not interfere with a new screen.
        if(now-started<6500) return Step.Wait;
        if(active.Extended) return Step.Done;
        if(active.Error==0 && active.Other==0 && active.Internal==1 && active.Dell==0 &&
           db.Error==0 && db.Topology==1) return Step.Stop;
        return Step.Extend;
    }
    internal void Restoring(long now) {
        ++Extends; started=now; good=bad=0; okSince=failSince=-1;
    }
    internal Step Verify(long now,Layout live,Layout db) {
        if(live.Error==0 && live.Other>0) return Step.Stop;
        if(live.Extended) {
            bad=0;
            if(good++==0) okSince=now;
            if((live.High && db.Error==0 && db.Topology==4 && now-okSince>=1250 && good>=3) ||
                now-started>=4900) return Step.Done;
            return Step.Wait;
        }
        good=0;
        bool lost=Layout.Match(live,db);
        bool cloned=live.Mirror && db.Error==0 && db.Topology==2;
        if(!lost && !cloned) bad=0;
        else if(bad++==0) failSince=now;
        if(now-started>=2300 && bad>=3 && now-failSince>=750) {
            if(lost && Rounds==1 && HoldMs<3000) return Step.RecoverSlow;
            if(cloned && Extends<2) return Step.Extend;
            if(cloned && Extends>=2 && now-started>=4800) return Step.Internal;
        }
        return now-started>=5400 ? Step.Stop : Step.Wait;
    }
}

internal static class ScreenApi {
    [DllImport("user32.dll")] static extern int GetDisplayConfigBufferSizes(uint flags,out uint paths,out uint modes);
    [DllImport("user32.dll")] static extern int QueryDisplayConfig(uint flags,ref uint paths,IntPtr p,ref uint modes,IntPtr m,IntPtr top);
    [DllImport("user32.dll")] static extern int DisplayConfigGetDeviceInfo(IntPtr data);
    [DllImport("user32.dll")] static extern int SetDisplayConfig(uint pc,IntPtr paths,uint mc,IntPtr modes,uint flags);
    [DllImport("kernel32.dll")] static extern uint WTSGetActiveConsoleSessionId();
    [DllImport("wtsapi32.dll",CharSet=CharSet.Unicode)] static extern bool WTSQuerySessionInformation(IntPtr server,int session,int info,out IntPtr buffer,out int length);
    [DllImport("wtsapi32.dll")] static extern void WTSFreeMemory(IntPtr p);
    [DllImport("user32.dll")] static extern IntPtr OpenInputDesktop(uint flags,bool inherit,uint rights);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern bool GetUserObjectInformation(IntPtr h,int index,StringBuilder name,int bytes,out int need);
    [DllImport("user32.dll")] static extern bool CloseDesktop(IntPtr h);
    [DllImport("user32.dll")] static extern int GetSystemMetrics(int idx);
    internal static readonly int Session = Process.GetCurrentProcess().SessionId;

    internal static bool Unlocked() {
        if (WTSGetActiveConsoleSessionId()!=(uint)Session || GetSystemMetrics(0x1000)!=0) return false;
        IntPtr b; int count;
        if(WTSQuerySessionInformation(IntPtr.Zero,Session,25,out b,out count)) {
            // On x64 WTSINFOEX.Level is followed by padding, SessionId, SessionState, SessionFlags.
            try {
                if(count<20 || Marshal.ReadInt32(b)!=1 || Marshal.ReadInt32(b,8)!=Session ||
                   Marshal.ReadInt32(b,12)!=0 || Marshal.ReadInt32(b,16)!=1) return false;
            } finally { WTSFreeMemory(b); }
        }
        IntPtr desk=OpenInputDesktop(0,false,1);
        if(desk==IntPtr.Zero) return false;
        try {
            StringBuilder s=new StringBuilder(128); int n;
            return GetUserObjectInformation(desk,2,s,256,out n) &&
                   string.Equals(s.ToString(),"Default",StringComparison.OrdinalIgnoreCase);
        } finally { CloseDesktop(desk); }
    }

    internal static int Apply(uint topology) {
        if(topology!=2 && topology!=4 && topology!=1) return 87;
        return SetDisplayConfig(0,IntPtr.Zero,0,IntPtr.Zero,0x80u|topology);
    }
    // Buffers use the non-virtual DISPLAYCONFIG_PATH_INFO (72) and MODE_INFO (64) layouts.
    static bool IsDell(IntPtr t,IntPtr info) {
        Marshal.Copy(new byte[420],0,info,420);
        Marshal.WriteInt32(info,0,2); Marshal.WriteInt32(info,4,420);
        Marshal.WriteInt64(info,8,Marshal.ReadInt64(t,0));
        Marshal.WriteInt32(info,16,Marshal.ReadInt32(t,8));
        if(DisplayConfigGetDeviceInfo(info)!=0) return false;
        string name=Marshal.PtrToStringUni(IntPtr.Add(info,36),64).TrimEnd('\0').Trim();
        string path=Marshal.PtrToStringUni(IntPtr.Add(info,164),128).TrimEnd('\0');
        return string.Equals(name,"DELL S2725QS",StringComparison.OrdinalIgnoreCase)
            || path.IndexOf("DISPLAY#DELA276#",StringComparison.OrdinalIgnoreCase)>=0;
    }
    internal static Layout Read(bool saved) { return Query(saved?4u:1u); }
    internal static Layout Active() { return Query(2u); }
    static Layout Query(uint flags) {
        bool saved=flags==4;
        for(int i=0;i<4;i++) {
            uint count, modes;
            int e=GetDisplayConfigBufferSizes(flags,out count,out modes);
            if(e==122)continue;
            if(e!=0 || count==0 || count>2048 || modes>8192) return new Layout {Error=e==0?-1:e};
            int pb=(int)count*72, mb=(int)modes*64;
            IntPtr mem=Marshal.AllocHGlobal(pb+mb+424);
            try {
                IntPtr info=IntPtr.Add(mem,pb+mb), top=IntPtr.Add(info,420);
                e=QueryDisplayConfig(flags,ref count,mem,ref modes,IntPtr.Add(mem,pb),saved?top:IntPtr.Zero);
                if(e==122) continue;
                if(e!=0) return new Layout {Error=e};
                Layout r=new Layout {Topology=saved?(uint)Marshal.ReadInt32(top):0};
                HashSet<string> available=new HashSet<string>();
                for(int k=0;k<count;k++) {
                    IntPtr t=IntPtr.Add(mem,72*k+20);
                    bool active=(Marshal.ReadInt32(t,48)&1)!=0, here=Marshal.ReadInt32(t,40)!=0;
                    if(!active && !here) continue;
                    if(active) r.Active++;
                    int tech=Marshal.ReadInt32(t,16);
                    if(tech==int.MinValue || tech==6 || tech==11 || tech==13) {
                        if(active) { r.Internal++; r.PanelSource=Marshal.ReadInt64(t,-20)+":"+Marshal.ReadInt32(t,-12); }
                        continue;
                    }
                    if(here && tech==5 && IsDell(t,info)) {
                        available.Add(Marshal.ReadInt64(t,0)+":"+Marshal.ReadInt32(t,8));
                        r.Available=true;
                        if(active) {
                            r.Dell++;
                            r.DellSource=Marshal.ReadInt64(t,-20)+":"+Marshal.ReadInt32(t,-12);
                            int d=Marshal.ReadInt32(t,32);
                            if(d>0) r.Hz=Marshal.ReadInt32(t,28)/(double)d;
                        }
                    } else r.Other++;
                }
                if(available.Count>1) r.Other++;
                return r;
            } finally { Marshal.FreeHGlobal(mem); }
        }
        return new Layout {Error=122};
    }
}

internal sealed class WakeEvents : NativeWindow, IDisposable {
    [DllImport("user32.dll",SetLastError=true)]
    static extern IntPtr RegisterPowerSettingNotification(IntPtr window,ref Guid setting,uint flags);
    [DllImport("user32.dll")] static extern bool UnregisterPowerSettingNotification(IntPtr h);
    [DllImport("wtsapi32.dll")] static extern bool WTSRegisterSessionNotification(IntPtr h,int flags);
    [DllImport("wtsapi32.dll")] static extern bool WTSUnRegisterSessionNotification(IntPtr h);
    static Guid display=new Guid("6fe69556-704a-47a0-8f24-c28d936fda47");
    readonly IntPtr token;
    readonly bool sessions;
    internal event Action<int> State;
    internal event Action Changed;
    internal bool Locked;
    public WakeEvents() {
        CreateHandle(new CreateParams { Caption="DellWake Power Events" });
        token=RegisterPowerSettingNotification(Handle,ref display,0);
        if(token==IntPtr.Zero) throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
        sessions=WTSRegisterSessionNotification(Handle,0);
    }
    protected override void WndProc(ref Message m) {
        if(m.Msg==0x7e && Changed!=null) Changed();
        if(m.Msg==0x218 && State!=null) {
            if(m.WParam.ToInt32()==4) State(0);
            if(m.WParam.ToInt32()==18 || m.WParam.ToInt32()==7) State(1);
        }
        if(m.Msg==0x02B1) {
            if(m.WParam.ToInt32()==7) Locked=true;
            if(m.WParam.ToInt32()==8) Locked=false;
        }
        if(m.Msg==0x218 && m.WParam.ToInt32()==0x8013 && m.LParam!=IntPtr.Zero &&
           (Guid)Marshal.PtrToStructure(m.LParam,typeof(Guid))==display &&
           Marshal.ReadInt32(m.LParam,16)==4) {
            int state=Marshal.ReadInt32(m.LParam,20);
            if(State!=null) State(state);
        }
        base.WndProc(ref m);
    }
    public void Dispose() {
        if(sessions) WTSUnRegisterSessionNotification(Handle);
        if(token!=IntPtr.Zero) UnregisterPowerSettingNotification(token);
        DestroyHandle();
    }
}

internal static class Local {
    public static readonly string Folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"DellWake");
    public static readonly string LogPath=Path.Combine(Folder,"events.log");
    public static readonly string Marker=Path.Combine(Folder,"configured-adaptive-11.txt");
    public static readonly string StartupLink=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup),"DellWake-S2725QS.lnk");
    public static void Log(string text) {
        try {
            if(File.Exists(LogPath) && new FileInfo(LogPath).Length>180000) {
                File.Copy(LogPath,LogPath+".old",true); File.WriteAllText(LogPath,"",Encoding.UTF8);
            }
            File.AppendAllText(LogPath,DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff")+"  "+text+Environment.NewLine,Encoding.UTF8);
        } catch { }
    }
    public static void Startup(bool enable) {
        if(!enable && !File.Exists(StartupLink)) return;
        // Windows Shell shortcut in this user's Startup folder. No task, service or registry changes.
        dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
        dynamic link=shell.CreateShortcut(StartupLink);
        if(File.Exists(StartupLink) && !string.Equals((string)link.TargetPath, Application.ExecutablePath,StringComparison.OrdinalIgnoreCase))
            throw new IOException("同名启动快捷方式指向其他程序，未修改。");
        if(enable) {
            link.TargetPath=Application.ExecutablePath;
            link.WorkingDirectory=Application.StartupPath;
            link.Arguments="--login";
            link.Description="DellWake · 戴尔 S2725QS 外屏唤醒恢复";
            link.Save();
        } else File.Delete(StartupLink);
        if(File.Exists(StartupLink)!=enable) throw new IOException("无法更新登录启动快捷方式。");
        Log(enable?"已启用登录启动":"已关闭登录启动");
    }
}

internal sealed class WakeApp : ApplicationContext {
    readonly NotifyIcon tray=new NotifyIcon();
    readonly ContextMenuStrip menu=new ContextMenuStrip();
    readonly WakeEvents events;
    readonly ToolStripMenuItem autoStart, pause, gentle, manual, leave, remove;
    readonly System.Windows.Forms.Timer timer=new System.Windows.Forms.Timer();
    readonly Stopwatch clock=Stopwatch.StartNew();
    long due, expiry, cooldown;
    bool off, armed, attempted;
    int checks, reads;
    bool previousHigh;
    readonly System.Windows.Forms.Timer settle=new System.Windows.Forms.Timer();
    enum Phase {Idle, AwaitUnlock, Check, Clone, Verify, Fallback}
    Phase phase=Phase.Idle;
    bool Busy { get {return phase==Phase.Clone || phase==Phase.Verify || phase==Phase.Fallback;} }
    bool Interactive { get {return !events.Locked && ScreenApi.Unlocked();} }
    string last="正在等待屏幕熄灭";
    public WakeApp(bool login) {
        Directory.CreateDirectory(Local.Folder);
        events=new WakeEvents();
        events.State+=OnPower;
        settle.Interval=1800;
        settle.Tick+=delegate {
            settle.Stop();
            if(!off && phase==Phase.Idle && Interactive) previousHigh=ScreenApi.Read(false).High;
        };
        events.Changed+=delegate { settle.Stop(); settle.Start(); };
        previousHigh=ScreenApi.Read(false).High;
        timer.Interval=110;
        timer.Tick+=delegate { if(ticking)return; ticking=true; try { Tick(); } catch(Exception e) { Failure(e); } finally {ticking=false;} };
        menu.Items.Add("DellWake 1.1   ·   自适应恢复").Enabled=false;
        menu.Items.Add("查看当前状态",null,delegate { ShowStatus(); });
        manual=(ToolStripMenuItem)menu.Items.Add("检查并恢复外屏",null,delegate { Manual(); });
        pause=(ToolStripMenuItem)menu.Items.Add("暂停自动恢复",null,delegate {
            if(Busy) return;
            pause.Checked=!pause.Checked; armed=false; Finish(pause.Checked?"已暂停，重新启动后恢复监测":"已恢复监测",false);
        });
        gentle=(ToolStripMenuItem)menu.Items.Add("延长复制停留（本次运行）",null,delegate {
            if(!Busy) { safeHold=!safeHold; gentle.Checked=safeHold; }
        });
        autoStart=(ToolStripMenuItem)menu.Items.Add("登录时启动",null,delegate { Toggle(!File.Exists(Local.StartupLink)); });
        menu.Items.Add("查看本地日志",null,delegate {
            try{Process.Start(Path.Combine(Environment.SystemDirectory,"notepad.exe"),"\""+Local.LogPath+"\"");}
            catch {MessageBox.Show(Local.LogPath,"DellWake");}
        });
        menu.Items.Add(new ToolStripSeparator());
        leave=(ToolStripMenuItem)menu.Items.Add("退出本次运行",null,delegate { if(!Busy) ExitThread(); });
        remove=(ToolStripMenuItem)menu.Items.Add("取消自启并退出",null,delegate { if(!Busy && Toggle(false)) ExitThread(); });
        menu.Opening+=delegate {
            autoStart.Checked=File.Exists(Local.StartupLink);
            gentle.Enabled=pause.Enabled=manual.Enabled=leave.Enabled=remove.Enabled=!Busy;
        };
        tray.Text="DellWake 1.1 · 自适应外屏恢复";
        tray.Icon=SystemIcons.Application;
        tray.ContextMenuStrip=menu;
        tray.DoubleClick+=delegate { ShowStatus(); };
        tray.Visible=true;
        if(!login && !File.Exists(Local.Marker)) {
            bool ok=Toggle(true);
            if(ok) File.WriteAllText(Local.Marker,"DellWake 1.1");
        }
        autoStart.Checked=File.Exists(Local.StartupLink);
        Local.Log("1.1 自适应启动  登录自启="+autoStart.Checked+"  可交互="+Interactive+"  "+ScreenApi.Read(false));
        if(!login) Notify(autoStart.Checked?"正在监测，已启用登录自启。右键托盘图标可以暂停或退出。":"正在监测。右键托盘图标可启用登录自启。");
    }
    bool Toggle(bool yes) {
        try { Local.Startup(yes); autoStart.Checked=yes; return true; }
        catch(Exception e){ Local.Log("启动项错误 "+e.Message); MessageBox.Show(e.Message,"DellWake · 启动项");return false; }
    }
    void ShowStatus() {
        Layout live=ScreenApi.Read(false),saved=ScreenApi.Read(true);
        MessageBox.Show(live+"\n\n自动恢复"+(pause.Checked?"已暂停":"已启用")+
          "    登录启动"+(File.Exists(Local.StartupLink)?"已开启":"已关闭")+
          "\n保存的模式"+(saved.Topology==4?"为扩展":saved.Topology==2?"为复制":"为其他或不可用")+
          "\n"+last+"\n\n仅在锁屏熄屏或待机唤醒后，检测到戴尔高刷扩展输出丢失时，才会短暂复制内屏并恢复扩展。"+
          "\n\n本地日志\n"+Local.LogPath,"DellWake · 状态",MessageBoxButtons.OK,MessageBoxIcon.Information);
    }
    void Notify(string s) { tray.ShowBalloonTip(5000,"DellWake",s,ToolTipIcon.Info); }
    void Plan(Phase p,int ms) { phase=p; due=clock.ElapsedMilliseconds+ms; timer.Start(); }
    void Finish(string s,bool notify) {
        timer.Stop();phase=Phase.Idle;last=s;armed=false;Local.Log(s);
        if(notify)Notify(s);
    }
    void Failure(Exception e) {
        Local.Log("异常 "+e.GetType().Name+" "+e.Message);
        if(Busy) { try {ScreenApi.Apply(4);} catch {} }
        Finish("恢复过程遇到错误，请用 Win + P 检查扩展模式。",true);
    }
    void OnPower(int state) {
        try {
            if(state==0) {
                if(off) return;
                off=true;armed=false;
                if(Busy || pause.Checked) return;
                timer.Stop(); phase=Phase.Idle;
                Layout live=ScreenApi.Read(false), saved=ScreenApi.Read(true);
                bool wasExtended=live.High || (previousHigh && (live.Error!=0 || live.Lost));
                armed=wasExtended && (saved.Error!=0 || (saved.High && saved.Topology==4)) && clock.ElapsedMilliseconds>=cooldown;
                Local.Log("熄屏  "+live+"  已准备="+armed);
            } else if(state==1 && off) {
                off=false;
                if(!armed || Busy || pause.Checked)return;
                armed=false; checks=reads=0; attempted=false;
                wakeTime=clock.ElapsedMilliseconds;expiry=wakeTime+180000;
                Local.Log("屏幕唤醒，等待本机解锁");
                Plan(Phase.AwaitUnlock,0);
            }
        } catch(Exception e) { Failure(e); }
    }
    void Manual() {
        if(Busy || off || !Interactive)return;
        if(!Layout.Match(ScreenApi.Read(false),ScreenApi.Read(true))) {
            Notify("未发现符合条件的外屏丢失，未切换显示。");return;
        }
        unlockTime=clock.ElapsedMilliseconds;attempted=false; Recover();
    }

    readonly Adaptive policy=new Adaptive();
    long wakeTime,unlockTime,cloneTime,verifyTime,switchedAt;
    bool safeHold,observed,reported,ticking;
    void Recover() {
        if(attempted || Busy || off || !Interactive || !Layout.Match(ScreenApi.Read(false),ScreenApi.Read(true))) {
            Finish("状态已改变，跳过切换",false);return;
        }
        attempted=true; policy.Begin(safeHold);
        BeginClone();
    }
    void BeginClone() {
        cooldown=clock.ElapsedMilliseconds+25000;
        phase=Phase.Clone;
        observed=false;
        Local.Log("已确认高刷扩展未启用，开始复制  第"+(policy.Rounds+1)+"轮");
        int ret=ScreenApi.Apply(2);
        cloneTime=clock.ElapsedMilliseconds;
        Local.Log("复制返回 "+ret);
        if(ret!=0) { Finish("Windows 未能切到复制模式（"+ret+"）。可手动使用 Win + P。",true);return; }
        policy.Cloning(cloneTime);
        Plan(Phase.Clone,0);
    }
    void Extend() {
        Local.Log("请求扩展  复制已停留 "+(clock.ElapsedMilliseconds-cloneTime)+" ms");
        phase=Phase.Verify;
        int ret=ScreenApi.Apply(4);
        verifyTime=clock.ElapsedMilliseconds;
        reported=false;
        policy.Restoring(verifyTime);
        Local.Log("恢复扩展返回 "+ret+"  距解锁 "+(verifyTime-unlockTime)+" ms");
        Plan(Phase.Verify,0);
    }
    void Done(Layout live) {
        previousHigh=live.High;
        if(policy.Rounds>1 && live.High) {
            safeHold=true; gentle.Checked=true;
            Local.Log("快速恢复未稳定，已为本次运行延长复制停留");
        }
        Finish(live.High?"双屏高刷扩展已恢复":"已扩展，请检查戴尔刷新率",!live.High);
    }
    void Tick() {
        long now=clock.ElapsedMilliseconds;
        if(now<due || phase==Phase.Idle) return;
        if(!Busy) {
            if(off || pause.Checked || now>expiry) {Finish("取消本次检查",false);return;}
            if(!Interactive) {phase=Phase.AwaitUnlock; checks=0;return;}
        }
        if(phase==Phase.AwaitUnlock) {
            unlockTime=now;
            int wait=Adaptive.FirstCheckDelay(now-wakeTime);
            Local.Log("本机会话已解锁  本次额外等待 "+wait+" ms");
            phase=Phase.Check;
            if(wait>0) {Plan(Phase.Check,wait);return;}
        }
        if(phase==Phase.Check) {
            Layout live=ScreenApi.Read(false),saved=ScreenApi.Read(true);
            reads++;
            if((live.Error!=0 || saved.Error!=0 || (!live.Available && live.Other==0)) && reads<8) {
                checks=0; Plan(Phase.Check,360);return;
            }
            Local.Log("检查  "+live+"  保存模式="+saved.Topology+"  "+saved);
            if(!Layout.Match(live,saved)) {Finish(live.Normal?"双屏正常，无需切换":"条件不符，未切换",false);return;}
            checks++;
            if(checks>=2) Recover(); else Plan(Phase.Check,320);
            return;
        }
        if((phase==Phase.Clone || phase==Phase.Verify) && (!Interactive || off)) return;
        if(phase==Phase.Clone) {
            Layout active=ScreenApi.Active(),db=ScreenApi.Read(true);
            if(!observed && active.Normal) {
                observed=true;Local.Log("活动输出  "+active+"  同源="+active.Mirror+"  保存模式="+db.Topology);
            }
            Adaptive.Step a=policy.Clone(clock.ElapsedMilliseconds,active,db);
            if(a==Adaptive.Step.Wait) { Plan(Phase.Clone,105);return; }
            if(a==Adaptive.Step.Done) {Done(active);return;}
            if(a==Adaptive.Step.Stop) {Finish("显示设备已变化，停止切换。请检查当前模式。",true);return;}
            if(!Interactive || off) return;
            Extend();return;
        }
        if(phase==Phase.Verify) {
            Layout live=ScreenApi.Read(false), saved=ScreenApi.Read(true);
            if(live.Extended && !reported) {
                switchedAt=clock.ElapsedMilliseconds;
                reported=true;
                Local.Log("检测到扩展输出  "+live+"  距解锁 "+(switchedAt-unlockTime)+" ms");
            }
            Adaptive.Step a=policy.Verify(clock.ElapsedMilliseconds,live,saved);
            if(a==Adaptive.Step.Wait) {Plan(Phase.Verify,190);return;}
            if(a==Adaptive.Step.Done) {Done(live);return;}
            if(!Interactive || off) return;
            Layout fresh=ScreenApi.Read(false),persist=ScreenApi.Read(true);
            if(fresh.Extended){Done(fresh);return;}
            if(a==Adaptive.Step.RecoverSlow && Layout.Match(fresh,persist) && policy.Rounds==1) {
                Local.Log("高刷输出再次丢失，延长复制停留并补试一次");
                BeginClone();return;
            }
            if(a==Adaptive.Step.Extend && fresh.Mirror && persist.Topology==2) { Extend();return; }
            if(a==Adaptive.Step.Internal && fresh.Mirror && persist.Topology==2) {
                int err=ScreenApi.Apply(1);Local.Log("扩展未恢复，回退到内屏返回 "+err);
                Plan(Phase.Fallback,1000);return;
            }
            Finish("未能确认恢复。请按 Win + P 选择扩展。",true);return;
        }
        if(phase==Phase.Fallback) Finish("Windows 未能恢复扩展，请用 Win + P 检查当前模式。",true);
    }
    protected override void ExitThreadCore() {
        Local.Log("已退出");
        timer.Stop();timer.Dispose();settle.Dispose();events.Dispose();
        tray.Visible=false;tray.Dispose();menu.Dispose();
        base.ExitThreadCore();
    }
}

internal static class Program {
    [STAThread] static int Main(string[] args) {
        if(args.Length==1 && args[0]=="--diagnose") {
            Console.WriteLine("Live: "+ScreenApi.Read(false));Console.WriteLine("Active: "+ScreenApi.Active()+" extended="+ScreenApi.Active().Extended);
            Layout db=ScreenApi.Read(true);
            Console.WriteLine("DB="+db.Topology+" "+db+" Local unlocked="+ScreenApi.Unlocked());
            using(var w=new WakeEvents()){Console.WriteLine("Notifications ready");}
            return 0;
        }
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        bool login=args.Length==1 && args[0]=="--login";
        bool created;
        using(Mutex one=new Mutex(true,@"Local\DellWake_S2725QS_7D34C9",out created)) {
            if(!created) {if(!login)MessageBox.Show("工具已在运行，请使用任务栏右下角的 DellWake 托盘菜单。","DellWake");return 0;}
            try { Application.Run(new WakeApp(login));return 0; }
            catch(Exception e){ MessageBox.Show("启动失败\n"+e.Message,"DellWake");return 1; }
            finally { one.ReleaseMutex(); }
        }
    }
}




using System;
using System.Collections.Generic;

namespace WindowShade {
 // Out-of-context callbacks run on the owning dispatcher thread. Never move windows
 // inside this callback: doing so can cause nested WinEvents and feedback loops.
 internal sealed class WindowEvents : IDisposable {
  private readonly Native.WinEventProc callback;
  private readonly List<IntPtr> hooks=new List<IntPtr>();
  private readonly Action<IntPtr,uint> changed;
  private bool disposed;
  internal bool Available {get;private set;}
  internal WindowEvents(Action<IntPtr,uint> changed,bool includeOwnProcess){
   this.changed=changed;callback=OnEvent;
   uint flags=includeOwnProcess?0u:2u; // OUTOFCONTEXT, normally SKIPOWNPROCESS.
   uint process=includeOwnProcess?(uint)System.Diagnostics.Process.GetCurrentProcess().Id:0u;
   uint[,] ranges={{3,3},{10,11},{16,17},{0x8000,0x8004},{0x800B,0x800B},{0x8017,0x8018}};
   Available=true;
   for(int i=0;i<ranges.GetLength(0);i++){
    var hook=Native.SetWinEventHook(ranges[i,0],ranges[i,1],IntPtr.Zero,callback,process,0,flags);
    if(hook==IntPtr.Zero)Available=false;else hooks.Add(hook);
   }
  }
  private void OnEvent(IntPtr hook,uint kind,IntPtr window,int objectId,int childId,uint thread,uint time){
   if(disposed||window==IntPtr.Zero)return;
   if(kind>=0x8000&&(objectId!=0||childId!=0))return; // Window events only, not caret/accessibility children.
   try{changed(window,kind);}catch{/* Exceptions must never cross the native callback boundary. */}
  }
  public void Dispose(){if(disposed)return;disposed=true;foreach(var hook in hooks)Native.UnhookWinEvent(hook);hooks.Clear();GC.KeepAlive(callback);}
 }
}

using System;using System.Runtime.InteropServices;using VncSel;class B{static void Main(){foreach(var t in typeof(Wn).GetNestedTypes())Console.Write(t.Name+"="+Marshal.SizeOf(t)+" ");}}

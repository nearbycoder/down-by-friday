using System; using System.IO; using System.Runtime.InteropServices; using System.Text;
unsafe static class P {
  [StructLayout(LayoutKind.Sequential)] struct Buf { public void* p; public nuint n; public uint enc; }
  static IntPtr W(string s) { var b = new byte[(s.Length + 1) * 4]; Encoding.UTF32.GetBytes(s, 0, s.Length, b, 0); var h = Marshal.AllocHGlobal(b.Length); Marshal.Copy(b, 0, h, b.Length); return h; }
  static int Main(string[] a) {
    var lib = NativeLibrary.Load(a[0]); var create = (delegate* unmanaged<Guid*, Guid*, void**, int>)NativeLibrary.GetExport(lib, "DxcCreateInstance"); int bad = 0;
    for (int f = 1; f + 2 < a.Length; f += 3) {
      Guid c = new("73e22d93-e6ce-47f3-b5bf-f0664f39c1b0"), i = new("228B4687-5A6A-4730-900C-9702B2203F54"), r = new("58346CDA-DDE7-4497-9461-6F87AF5E0659"); void* comp; int hr = create(&c, &i, &comp); if (hr != 0) { Console.WriteLine("create " + hr); return 1; }
      var src = File.ReadAllBytes(a[f]); var args = new[] { a[f], "-T", a[f + 1], "-E", a[f + 2], "-HV", "2018", "-O1" }; var pa = stackalloc IntPtr[args.Length]; for (int k = 0; k < args.Length; k++) pa[k] = W(args[k]); void* res; void** vt = *(void***)comp;
      fixed (byte* sp = src) { var b = new Buf { p = sp, n = (nuint)src.Length, enc = 65001 }; hr = ((delegate* unmanaged<void*, Buf*, IntPtr*, uint, void*, Guid*, void**, int>)vt[3])(comp, &b, pa, (uint)args.Length, null, &r, &res); }
      if (hr != 0) { Console.WriteLine("compile " + hr.ToString("x")); bad++; continue; } void** rv = *(void***)res; int st; ((delegate* unmanaged<void*, int*, int>)rv[3])(res, &st); void* eb; ((delegate* unmanaged<void*, void**, int>)rv[5])(res, &eb); string msg = "";
      if (eb != null) { void** ev = *(void***)eb; var p = ((delegate* unmanaged<void*, void*>)ev[3])(eb); var n = ((delegate* unmanaged<void*, nuint>)ev[4])(eb); if (n > 0) msg = Encoding.UTF8.GetString((byte*)p, (int)n); }
      Console.WriteLine($"{(st == 0 ? "ok " : "BAD")} {Path.GetFileName(a[f])}"); if (st != 0) { bad++; Console.WriteLine(msg.Length > 1500 ? msg[..1500] : msg); }
    } return bad;
  }
}

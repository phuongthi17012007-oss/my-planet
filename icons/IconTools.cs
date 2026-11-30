// IconTools.cs - helpers for the pixel-moon desktop icon set (used by MoonIcons.ps1).
// C# 5 (Windows PowerShell 5.1 compiler).
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;

namespace MoonIcons
{
    public static class Shell
    {
        [StructLayout(LayoutKind.Sequential)] struct SIZE { public int cx, cy; }

        [ComImport, Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IShellItemImageFactory { [PreserveSig] int GetImage(SIZE size, int flags, out IntPtr phbm); }

        [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = false)]
        static extern void SHCreateItemFromParsingName(string path, IntPtr pbc, ref Guid riid, [MarshalAs(UnmanagedType.Interface)] out object ppv);

        [StructLayout(LayoutKind.Sequential)]
        struct BITMAP { public int bmType, bmWidth, bmHeight, bmWidthBytes; public short bmPlanes, bmBitsPixel; public IntPtr bmBits; }
        [DllImport("gdi32.dll")] static extern int GetObject(IntPtr h, int size, ref BITMAP bm);
        [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr h);

        /// <summary>The icon Explorer shows for a file / shell item (no shortcut arrow), with alpha.</summary>
        public static Bitmap IconOf(string parsingName, int size)
        {
            Guid iid = new Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b");
            object o;
            SHCreateItemFromParsingName(parsingName, IntPtr.Zero, ref iid, out o);
            IShellItemImageFactory f = (IShellItemImageFactory)o;
            SIZE sz = new SIZE(); sz.cx = size; sz.cy = size;
            IntPtr hbm;
            int hr = f.GetImage(sz, 0x4 /*ICONONLY*/ | 0x1 /*BIGGERSIZEOK*/, out hbm);
            Marshal.ReleaseComObject(o);
            if (hr != 0) throw new Exception("GetImage failed 0x" + hr.ToString("X"));
            try
            {
                BITMAP bm = new BITMAP();
                GetObject(hbm, Marshal.SizeOf(typeof(BITMAP)), ref bm);
                int w = bm.bmWidth, h = bm.bmHeight;
                int[] px = new int[w * h];
                for (int y = 0; y < h; y++)
                    Marshal.Copy(new IntPtr(bm.bmBits.ToInt64() + (long)y * bm.bmWidthBytes), px, y * w, w);
                // DIB is bottom-up and premultiplied: flip and un-premultiply
                Bitmap outBmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
                BitmapData d = outBmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
                int[] row = new int[w];
                for (int y = 0; y < h; y++)
                {
                    for (int x = 0; x < w; x++)
                    {
                        int c = px[(h - 1 - y) * w + x];
                        int a = (c >> 24) & 255;
                        if (a > 0 && a < 255)
                        {
                            int r = Math.Min(255, ((c >> 16) & 255) * 255 / a);
                            int g = Math.Min(255, ((c >> 8) & 255) * 255 / a);
                            int b = Math.Min(255, (c & 255) * 255 / a);
                            c = (a << 24) | (r << 16) | (g << 8) | b;
                        }
                        row[x] = c;
                    }
                    Marshal.Copy(row, 0, new IntPtr(d.Scan0.ToInt64() + (long)y * d.Stride), w);
                }
                outBmp.UnlockBits(d);
                return outBmp;
            }
            finally { DeleteObject(hbm); }
        }
    }

    public static class Ico
    {
        /// <summary>A fully transparent icon in the classic BMP format (32-bit, all-transparent
        /// AND mask). The shortcut-overlay layer can't read PNG-compressed icons and paints
        /// them black, so the arrow replacement must use this format.</summary>
        public static void SaveBlank(string path)
        {
            int[] sizes = { 16, 24, 32, 48, 64 };
            List<byte[]> entries = new List<byte[]>();
            foreach (int s in sizes)
            {
                int maskStride = ((s + 31) / 32) * 4;
                using (MemoryStream ms = new MemoryStream())
                using (BinaryWriter w = new BinaryWriter(ms))
                {
                    w.Write(40); w.Write(s); w.Write(s * 2); w.Write((short)1); w.Write((short)32);
                    w.Write(0); w.Write(s * s * 4 + maskStride * s); w.Write(0); w.Write(0); w.Write(0); w.Write(0);
                    // colour: transparent everywhere. One pixel gets alpha 1/255 (invisible): if
                    // EVERY alpha is 0, Windows' image lists treat the icon as having no alpha
                    // channel and paint it solid black.
                    byte[] colour = new byte[s * s * 4];
                    colour[3] = 1;
                    w.Write(colour);
                    byte[] mask = new byte[maskStride * s];
                    for (int i = 0; i < mask.Length; i++) mask[i] = 0xFF;  // AND mask: all transparent
                    w.Write(mask);
                    entries.Add(ms.ToArray());
                }
            }
            using (FileStream fs = new FileStream(path, FileMode.Create))
            using (BinaryWriter w = new BinaryWriter(fs))
            {
                w.Write((short)0); w.Write((short)1); w.Write((short)sizes.Length);
                int offset = 6 + 16 * sizes.Length;
                for (int i = 0; i < sizes.Length; i++)
                {
                    w.Write((byte)sizes[i]); w.Write((byte)sizes[i]); w.Write((byte)0); w.Write((byte)0);
                    w.Write((short)1); w.Write((short)32); w.Write(entries[i].Length); w.Write(offset);
                    offset += entries[i].Length;
                }
                foreach (byte[] e in entries) w.Write(e);
            }
        }

        /// <summary>Write a multi-size .ico (PNG-compressed entries, Vista+).</summary>
        public static void Save(string path, IList<Bitmap> images)
        {
            List<byte[]> pngs = new List<byte[]>();
            foreach (Bitmap b in images)
                using (MemoryStream ms = new MemoryStream()) { b.Save(ms, ImageFormat.Png); pngs.Add(ms.ToArray()); }
            using (FileStream fs = new FileStream(path, FileMode.Create))
            using (BinaryWriter w = new BinaryWriter(fs))
            {
                w.Write((short)0); w.Write((short)1); w.Write((short)images.Count);
                int offset = 6 + 16 * images.Count;
                for (int i = 0; i < images.Count; i++)
                {
                    int sz = images[i].Width;
                    w.Write((byte)(sz >= 256 ? 0 : sz)); w.Write((byte)(sz >= 256 ? 0 : sz));
                    w.Write((byte)0); w.Write((byte)0); w.Write((short)1); w.Write((short)32);
                    w.Write(pngs[i].Length); w.Write(offset);
                    offset += pngs[i].Length;
                }
                foreach (byte[] p in pngs) w.Write(p);
            }
        }
    }
}

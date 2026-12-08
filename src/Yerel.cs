using System;
using System.Runtime.InteropServices;
using System.Text;

namespace KalipYedek
{
    /// <summary>Windows API çağrıları (hızlı tarama, kopyalama, sabit bağlantı, disk bilgisi).</summary>
    internal static class Yerel
    {
        public const int ERROR_FILE_NOT_FOUND = 2;
        public const int ERROR_PATH_NOT_FOUND = 3;
        public const int ERROR_ACCESS_DENIED = 5;
        public const int ERROR_INVALID_DRIVE = 15;
        public const int ERROR_NOT_READY = 21;
        public const int ERROR_SHARING_VIOLATION = 32;
        public const int ERROR_LOCK_VIOLATION = 33;
        public const int ERROR_DEV_NOT_EXIST = 55;
        public const int ERROR_DISK_FULL = 112;
        public const int ERROR_ALREADY_EXISTS = 183;
        public const int ERROR_IO_DEVICE = 1117;
        public const int ERROR_TOO_MANY_LINKS = 1142;
        public const int ERROR_DEVICE_NOT_CONNECTED = 1167;

        public const uint FILE_ATTRIBUTE_DIRECTORY = 0x10;
        public const uint FILE_ATTRIBUTE_NORMAL = 0x80;
        public const uint FILE_ATTRIBUTE_REPARSE_POINT = 0x400;
        public const uint GECERSIZ_OZELLIK = 0xFFFFFFFF;

        public const int FindExInfoBasic = 1;
        public const int FindExSearchNameMatch = 0;
        public const int FIND_FIRST_EX_LARGE_FETCH = 2;

        public const uint ES_CONTINUOUS = 0x80000000;
        public const uint ES_SYSTEM_REQUIRED = 0x00000001;

        public static readonly IntPtr GECERSIZ = new IntPtr(-1);

        [StructLayout(LayoutKind.Sequential)]
        public struct FT
        {
            public uint Dusuk;
            public uint Yuksek;
            public long Deger { get { return ((long)Yuksek << 32) | Dusuk; } }
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        public struct BULMA
        {
            public uint Ozellik;
            public FT Olusturma;
            public FT Erisim;
            public FT Yazma;
            public uint BoyutYuksek;
            public uint BoyutDusuk;
            public uint Ayrilmis0;
            public uint Ayrilmis1;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string Ad;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 14)] public string KisaAd;
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern IntPtr FindFirstFileExW(string yol, int bilgiSeviyesi, out BULMA veri, int aramaTuru, IntPtr filtre, int bayraklar);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern bool FindNextFileW(IntPtr h, out BULMA veri);

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern bool FindClose(IntPtr h);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern bool CopyFileExW(string kaynak, string hedef, IntPtr ilerleme, IntPtr veri, IntPtr iptal, uint bayrak);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern bool CreateHardLinkW(string yeni, string mevcut, IntPtr guvenlik);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern bool CreateDirectoryW(string yol, IntPtr guvenlik);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern bool RemoveDirectoryW(string yol);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern bool DeleteFileW(string yol);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern bool SetFileAttributesW(string yol, uint ozellik);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern uint GetFileAttributesW(string yol);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern bool MoveFileExW(string eski, string yeni, uint bayrak);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern bool GetVolumeInformationW(string kok, StringBuilder etiket, int etiketBoyu, out uint seri, out uint azamiAd, out uint bayrak, StringBuilder dosyaSistemi, int dsBoyu);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern bool GetDiskFreeSpaceExW(string kok, out ulong kullanilabilir, out ulong toplam, out ulong bos);

        [DllImport("kernel32.dll")]
        public static extern uint SetThreadExecutionState(uint durum);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern IntPtr CreateFileW(string ad, uint erisim, uint paylasim, IntPtr guvenlik, uint olusturma, uint bayrak, IntPtr sablon);

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern bool FlushFileBuffers(IntPtr h);

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern bool CloseHandle(IntPtr h);

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern uint SetErrorMode(uint mod);

        [DllImport("user32.dll")]
        public static extern bool AllowSetForegroundWindow(int surec);

        [DllImport("user32.dll")]
        public static extern bool ReleaseCapture();

        public const int SHCNE_UPDATEITEM = 0x00002000, SHCNE_ASSOCCHANGED = 0x08000000;
        public const uint SHCNF_PATHW = 0x0005;

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        public static extern void SHChangeNotify(int olay, uint bayrak, string yol1, string yol2);

        [DllImport("user32.dll")]
        public static extern IntPtr SendMessage(IntPtr h, int mesaj, IntPtr w, IntPtr l);

        /// <summary>Uzun yol öneki ekler (\\?\C:\...). Zaten önekliyse dokunmaz.</summary>
        public static string Uzun(string yol)
        {
            if (yol.StartsWith(@"\\?\", StringComparison.Ordinal) || yol.StartsWith(@"\\.\", StringComparison.Ordinal)) return yol.TrimEnd('\\');
            if (yol.StartsWith(@"\\", StringComparison.Ordinal)) return @"\\?\UNC\" + yol.Substring(2).TrimEnd('\\');
            return @"\\?\" + yol.TrimEnd('\\');
        }

        /// <summary>Diskin önbelleğindeki her şeyi diske yazar (yedek bitince disk güvenle çıkarılabilsin diye).</summary>
        public static void DiskiBosalt(string kok)
        {
            try
            {
                string ad = @"\\.\" + kok.TrimEnd('\\');
                IntPtr h = CreateFileW(ad, 0xC0000000, 0x3, IntPtr.Zero, 3, 0, IntPtr.Zero);
                if (h == GECERSIZ) return;
                try { FlushFileBuffers(h); }
                finally { CloseHandle(h); }
            }
            catch { }
        }
    }
}

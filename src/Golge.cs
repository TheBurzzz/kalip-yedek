using System;
using System.Management;

namespace KalipYedek
{
    /// <summary>Windows Birim Gölge Kopyası: diskin o anki "fotoğrafı". Yedek bu fotoğraftan alınır,
    /// böylece yedek sürerken Gerber'de kayıt yapılsa da yedek tutarlı kalır.</summary>
    internal sealed class Golge : IDisposable
    {
        public string Kimlik { get; private set; }
        /// <summary>\\?\GLOBALROOT\Device\HarddiskVolumeShadowCopyN</summary>
        public string Aygit { get; private set; }

        public static Golge Olustur(string birim)
        {
            var kapsam = new ManagementScope(@"\\.\root\cimv2");
            kapsam.Connect();
            using (var sinif = new ManagementClass(kapsam, new ManagementPath("Win32_ShadowCopy"), null))
            using (ManagementBaseObject girdi = sinif.GetMethodParameters("Create"))
            {
                girdi["Volume"] = birim;
                girdi["Context"] = "ClientAccessible";
                using (ManagementBaseObject cikti = sinif.InvokeMethod("Create", girdi, null))
                {
                    uint kod = Convert.ToUInt32(cikti["ReturnValue"]);
                    if (kod != 0) throw new Exception(KodAciklama(kod));
                    string id = (string)cikti["ShadowID"];
                    string aygit = null;
                    using (var ara = new ManagementObjectSearcher(kapsam, new ObjectQuery("SELECT * FROM Win32_ShadowCopy WHERE ID='" + id + "'")))
                    using (ManagementObjectCollection sonuc = ara.Get())
                    {
                        foreach (ManagementObject mo in sonuc)
                        {
                            using (mo) aygit = (string)mo["DeviceObject"];
                            break;
                        }
                    }
                    if (string.IsNullOrEmpty(aygit))
                    {
                        Sil(id);
                        throw new Exception("Anlık fotoğrafın yolu bulunamadı.");
                    }
                    return new Golge { Kimlik = id, Aygit = aygit.TrimEnd('\\') };
                }
            }
        }

        public static void Sil(string kimlik)
        {
            if (string.IsNullOrEmpty(kimlik)) return;
            try
            {
                using (var ara = new ManagementObjectSearcher(@"root\cimv2", "SELECT * FROM Win32_ShadowCopy WHERE ID='" + kimlik.Replace("'", "") + "'"))
                using (ManagementObjectCollection sonuc = ara.Get())
                {
                    foreach (ManagementObject mo in sonuc)
                    {
                        using (mo) mo.Delete();
                    }
                }
            }
            catch (Exception ex)
            {
                Kayit.Yaz("Anlık fotoğraf silinemedi (" + kimlik + "): " + ex.Message);
            }
        }

        public void Dispose()
        {
            if (Kimlik != null)
            {
                Sil(Kimlik);
                Kimlik = null;
            }
        }

        static string KodAciklama(uint k)
        {
            switch (k)
            {
                case 1: return "Anlık fotoğraf için yetki yok (kod 1).";
                case 2: return "Anlık fotoğraf: geçersiz bilgi (kod 2).";
                case 3: return "Anlık fotoğraf: disk bulunamadı (kod 3).";
                case 4: return "Bu disk anlık fotoğrafı desteklemiyor (kod 4).";
                case 5: return "Anlık fotoğraf bu Windows'ta desteklenmiyor (kod 5).";
                case 6: return "Anlık fotoğraf için C: diskinde yer ayrılmamış (kod 6).";
                case 7: return "Disk şu an meşgul (kod 7).";
                case 8: return "Çok fazla anlık fotoğraf var (kod 8).";
                case 9: return "Başka bir anlık fotoğraf işlemi sürüyor (kod 9).";
                case 10: return "Anlık fotoğraf reddedildi (kod 10).";
                case 11: return "Anlık fotoğraf hizmeti kayıtlı değil (kod 11).";
                case 12: return "Anlık fotoğraf hizmetinde hata (kod 12).";
                default: return "Anlık fotoğraf alınamadı (kod " + k + ").";
            }
        }
    }
}

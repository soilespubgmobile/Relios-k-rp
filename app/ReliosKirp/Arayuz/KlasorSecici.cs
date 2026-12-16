using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace ReliosKirp.Arayuz;

/// <summary>Windows'un kendi "Klasör seç" penceresi (Gezgin'deki gibi; IFileOpenDialog, klasör kipi).</summary>
internal static class KlasorSecici
{
    private const uint FosPickFolders = 0x20;
    private const uint FosForceFileSystem = 0x40;
    private const uint FosNoChangeDir = 0x8;
    private const uint FosPathMustExist = 0x800;
    private const uint SigdnFileSysPath = 0x80058000;

    public static string? Sec(Window sahip, string baslik, string? baslangic)
    {
        IFileOpenDialog? d = null;
        try
        {
            d = (IFileOpenDialog)new FileOpenDialogSinifi();
            d.GetOptions(out var secenek);
            d.SetOptions(secenek | FosPickFolders | FosForceFileSystem | FosNoChangeDir | FosPathMustExist);
            d.SetTitle(baslik);
            d.SetOkButtonLabel("Bu klasörü seç");
            if (!string.IsNullOrEmpty(baslangic) && Directory.Exists(baslangic))
            {
                var iid = typeof(IShellItem).GUID;
                if (SHCreateItemFromParsingName(baslangic!, IntPtr.Zero, ref iid, out var oge) == 0 && oge is not null)
                {
                    d.SetFolder(oge);
                    Marshal.ReleaseComObject(oge);
                }
            }

            var hwnd = new WindowInteropHelper(sahip).Handle;
            var r = d.Show(hwnd);
            if (r != 0)
            {
                return null; // vazgeçildi (0x800704C7) ya da açılamadı
            }

            d.GetResult(out var sonuc);
            try
            {
                sonuc.GetDisplayName(SigdnFileSysPath, out var yolPtr);
                try
                {
                    return Marshal.PtrToStringUni(yolPtr);
                }
                finally
                {
                    Marshal.FreeCoTaskMem(yolPtr);
                }
            }
            finally
            {
                Marshal.ReleaseComObject(sonuc);
            }
        }
        catch (Exception ex) when (ex is COMException or InvalidCastException or ArgumentException)
        {
            Cekirdek.Gunluk.Hata("Klasör seçme", ex);
            return null;
        }
        finally
        {
            if (d is not null)
            {
                Marshal.ReleaseComObject(d);
            }
        }
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = true)]
    private static extern int SHCreateItemFromParsingName(string pszPath, IntPtr pbc, ref Guid riid, [MarshalAs(UnmanagedType.Interface)] out IShellItem? ppv);

    [ComImport]
    [Guid("DC1C5A9C-E88A-4dde-A5A1-60F82A20AEF7")]
    [ClassInterface(ClassInterfaceType.None)]
    private class FileOpenDialogSinifi
    {
    }

    [ComImport]
    [Guid("d57c7288-d4ad-4768-be02-9d969532d960")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IFileOpenDialog
    {
        [PreserveSig]
        int Show(IntPtr parent);

        void SetFileTypes(uint cFileTypes, IntPtr rgFilterSpec);

        void SetFileTypeIndex(uint iFileType);

        void GetFileTypeIndex(out uint piFileType);

        void Advise(IntPtr pfde, out uint pdwCookie);

        void Unadvise(uint dwCookie);

        void SetOptions(uint fos);

        void GetOptions(out uint pfos);

        void SetDefaultFolder(IShellItem psi);

        void SetFolder(IShellItem psi);

        void GetFolder(out IShellItem ppsi);

        void GetCurrentSelection(out IShellItem ppsi);

        void SetFileName([MarshalAs(UnmanagedType.LPWStr)] string pszName);

        void GetFileName([MarshalAs(UnmanagedType.LPWStr)] out string pszName);

        void SetTitle([MarshalAs(UnmanagedType.LPWStr)] string pszTitle);

        void SetOkButtonLabel([MarshalAs(UnmanagedType.LPWStr)] string pszText);

        void SetFileNameLabel([MarshalAs(UnmanagedType.LPWStr)] string pszLabel);

        void GetResult(out IShellItem ppsi);

        void AddPlace(IShellItem psi, int fdap);

        void SetDefaultExtension([MarshalAs(UnmanagedType.LPWStr)] string pszDefaultExtension);

        void Close(int hr);

        void SetClientGuid(ref Guid guid);

        void ClearClientData();

        void SetFilter(IntPtr pFilter);

        void GetResults(out IntPtr ppenum);

        void GetSelectedItems(out IntPtr ppsai);
    }

    [ComImport]
    [Guid("43826D1E-E718-42EE-BC55-A1E261C37BFE")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IShellItem
    {
        void BindToHandler(IntPtr pbc, ref Guid bhid, ref Guid riid, out IntPtr ppv);

        void GetParent(out IShellItem ppsi);

        void GetDisplayName(uint sigdnName, out IntPtr ppszName);

        void GetAttributes(uint sfgaoMask, out uint psfgaoAttribs);

        void Compare(IShellItem psi, uint hint, out int piOrder);
    }
}

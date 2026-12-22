using System.Runtime.InteropServices;

namespace Fluide.App.Mesure;

internal sealed record Carte(string Nom, uint Fabricant, double VramGo, long Luid)
{
    public bool EstAmd => Fabricant == 0x1002;
}

/// <summary>Liste des cartes graphiques, demandée à DXGI.</summary>
internal static class Cartes
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct Description
    {
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string Nom;
        public uint Fabricant, Appareil, SousSysteme, Revision;
        public UIntPtr Vram, RamDediee, RamPartagee;
        public uint LuidBas; public int LuidHaut;
        public uint Drapeaux;
    }

    [ComImport, Guid("770aae78-f26f-4dba-a829-253c83d1b387"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IFabrique
    {
        void SetPrivateData(); void SetPrivateDataInterface(); void GetPrivateData(); void GetParent();
        void EnumAdapters(); void MakeWindowAssociation(); void GetWindowAssociation(); void CreateSwapChain(); void CreateSoftwareAdapter();
        [PreserveSig] int EnumAdapters1(uint i, out IAdaptateur? a);
    }

    [ComImport, Guid("29038f61-3839-4626-91fd-086879011a05"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IAdaptateur
    {
        void SetPrivateData(); void SetPrivateDataInterface(); void GetPrivateData(); void GetParent();
        void EnumOutputs(); void GetDesc(); void CheckInterfaceSupport();
        [PreserveSig] int GetDesc1(out Description d);
    }

    [DllImport("dxgi.dll")] private static extern int CreateDXGIFactory1([MarshalAs(UnmanagedType.LPStruct)] Guid iid, out IFabrique f);

    public static IReadOnlyList<Carte> Lister()
    {
        var res = new List<Carte>();
        try
        {
            if (CreateDXGIFactory1(typeof(IFabrique).GUID, out var f) != 0) return res;
            for (uint i = 0; f.EnumAdapters1(i, out var a) == 0 && a is not null; i++)
            {
                if (a.GetDesc1(out var d) == 0 && (d.Drapeaux & 2) == 0) // 2 : carte logicielle
                    res.Add(new(d.Nom, d.Fabricant, d.Vram.ToUInt64() / (1024.0 * 1024 * 1024), ((long)d.LuidHaut << 32) | d.LuidBas));
                Marshal.ReleaseComObject(a);
            }
            Marshal.ReleaseComObject(f);
        }
        catch (Exception e) when (e is DllNotFoundException or EntryPointNotFoundException or COMException or InvalidCastException) { }
        return res;
    }
}

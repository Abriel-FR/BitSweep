using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace HubWarden.Modules.Drivers;

/// <summary>
/// Minimal late-bound IDispatch client for the Windows Update Agent (wuapi) scripting objects.
/// Written by hand on the IDispatch vtable so it also works in the NativeAOT elevated helper
/// (no built-in COM interop, no reflection). Only the types WUA uses are supported.
/// </summary>
[SupportedOSPlatform("windows")]
internal sealed unsafe partial class ComDispatch : IDisposable
{
    private const ushort DispatchMethodOrGet = 0x1 | 0x2;
    private const ushort DispatchPropertyPut = 0x4;
    private const ushort DispatchPropertyPutRef = 0x8;
    private const int MemberNotFound = unchecked((int)0x80020003);
    private const int DispIdPropertyPut = -3;
    private const int DispatchException = unchecked((int)0x80020009);
    private const uint ClsctxInprocAndLocalServer = 0x1 | 0x4;

    private const ushort VtEmpty = 0;
    private const ushort VtI2 = 2;
    private const ushort VtI4 = 3;
    private const ushort VtDate = 7;
    private const ushort VtBstr = 8;
    private const ushort VtDispatch = 9;
    private const ushort VtBool = 11;
    private const ushort VtUi4 = 19;
    private const ushort VtInt = 22;

    private static readonly Guid IidDispatch = new("00020400-0000-0000-C000-000000000046");

    private nint _pointer;

    private ComDispatch(nint pointer) => _pointer = pointer;

    public static ComDispatch Create(Guid classId)
    {
        var iid = IidDispatch;
        nint pointer;
        Marshal.ThrowExceptionForHR(CoCreateInstance(&classId, 0, ClsctxInprocAndLocalServer, &iid, &pointer));
        return new ComDispatch(pointer);
    }

    /// <summary>Property read or method call that returns an object.</summary>
    public ComDispatch Object(string name, params ReadOnlySpan<object> arguments) =>
        Invoke(name, DispatchMethodOrGet, arguments) as ComDispatch
        ?? throw new InvalidOperationException($"Windows Update returned no object for {name}.");

    public string String(string name) => Invoke(name, DispatchMethodOrGet, []) as string ?? string.Empty;

    public int Int(string name) => Invoke(name, DispatchMethodOrGet, []) is int value ? value : 0;

    public bool Bool(string name) => Invoke(name, DispatchMethodOrGet, []) is true;

    public DateTime? Date(string name) => Invoke(name, DispatchMethodOrGet, []) as DateTime?;

    public void Call(string name, params ReadOnlySpan<object> arguments)
    {
        if (Invoke(name, DispatchMethodOrGet, arguments) is IDisposable result)
        {
            result.Dispose();
        }
    }

    /// <summary>Sets a property. Object values may need "put by reference" depending on the server.</summary>
    public void Put(string name, object value)
    {
        try
        {
            Invoke(name, DispatchPropertyPut, [value]);
        }
        catch (Exception ex) when (value is ComDispatch && ex.HResult == MemberNotFound)
        {
            Invoke(name, DispatchPropertyPutRef, [value]);
        }
    }

    public void Dispose()
    {
        if (_pointer != 0)
        {
            var vtable = *(nint**)_pointer;
            ((delegate* unmanaged<nint, uint>)vtable[2])(_pointer);
            _pointer = 0;
        }
    }

    private object? Invoke(string name, ushort flags, ReadOnlySpan<object> arguments)
    {
        ObjectDisposedException.ThrowIf(_pointer == 0, this);
        var vtable = *(nint**)_pointer;
        var iidNull = Guid.Empty;

        int dispId;
        fixed (char* namePointer = name)
        {
            var names = namePointer;
            var getIds = (delegate* unmanaged<nint, Guid*, char**, uint, uint, int*, int>)vtable[5];
            Marshal.ThrowExceptionForHR(getIds(_pointer, &iidNull, &names, 1, 0, &dispId));
        }

        // IDispatch takes arguments in reverse order.
        var args = stackalloc Variant[Math.Max(arguments.Length, 1)];
        for (var i = 0; i < arguments.Length; i++)
        {
            args[arguments.Length - 1 - i] = ToVariant(arguments[i]);
        }

        var putId = DispIdPropertyPut;
        var isPut = flags is DispatchPropertyPut or DispatchPropertyPutRef;
        var parameters = new DispParams
        {
            Arguments = args,
            NamedArguments = isPut ? &putId : null,
            ArgumentCount = (uint)arguments.Length,
            NamedArgumentCount = isPut ? 1u : 0u,
        };

        Variant result = default;
        ExcepInfo exception = default;
        uint argumentError = 0;
        int hr;
        try
        {
            var invoke = (delegate* unmanaged<nint, int, Guid*, uint, ushort, DispParams*, Variant*, ExcepInfo*, uint*, int>)vtable[6];
            hr = invoke(_pointer, dispId, &iidNull, 0, flags, &parameters, &result, &exception, &argumentError);
        }
        finally
        {
            for (var i = 0; i < arguments.Length; i++)
            {
                if (args[i].Type == VtBstr)
                {
                    Marshal.FreeBSTR(args[i].Pointer);
                }
            }
        }

        if (hr == DispatchException)
        {
            hr = exception.Code != 0 ? exception.Code : hr;
            FreeException(ref exception);
        }

        if (hr < 0)
        {
            // Keeps the HRESULT so callers can explain it (WindowsUpdateClient.Describe).
            Marshal.ThrowExceptionForHR(hr);
        }

        return FromVariant(ref result);
    }

    private static Variant ToVariant(object value) => value switch
    {
        string s => new Variant { Type = VtBstr, Pointer = Marshal.StringToBSTR(s) },
        int i => new Variant { Type = VtI4, Int32 = i },
        bool b => new Variant { Type = VtBool, Int16 = b ? (short)-1 : (short)0 },
        ComDispatch d => new Variant { Type = VtDispatch, Pointer = d._pointer },
        _ => throw new ArgumentException($"Unsupported argument type {value.GetType().Name}.", nameof(value)),
    };

    private static object? FromVariant(ref Variant value)
    {
        object? converted = value.Type switch
        {
            VtEmpty => null,
            VtI2 => (int)value.Int16,
            VtI4 or VtInt or VtUi4 => value.Int32,
            VtBool => value.Int16 != 0,
            VtDate => DateTime.FromOADate(value.Double),
            VtBstr => value.Pointer == 0 ? string.Empty : Marshal.PtrToStringBSTR(value.Pointer),
            VtDispatch when value.Pointer != 0 => new ComDispatch(value.Pointer),
            _ => null,
        };

        // The new ComDispatch owns the reference; everything else is released here.
        if (converted is not ComDispatch)
        {
            fixed (Variant* p = &value)
            {
                _ = VariantClear(p);
            }
        }

        return converted;
    }

    private static void FreeException(ref ExcepInfo exception)
    {
        Marshal.FreeBSTR(exception.Source);
        Marshal.FreeBSTR(exception.Description);
        Marshal.FreeBSTR(exception.HelpFile);
    }

    [StructLayout(LayoutKind.Explicit)]
    private struct Variant
    {
        [FieldOffset(0)]
        public ushort Type;

        [FieldOffset(8)]
        public nint Pointer;

        [FieldOffset(8)]
        public int Int32;

        [FieldOffset(8)]
        public short Int16;

        [FieldOffset(8)]
        public double Double;

        // VARIANT is 24 bytes on 64-bit Windows (16 on 32-bit, not supported by HubWarden).
        [FieldOffset(16)]
        public nint Padding;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct DispParams
    {
        public Variant* Arguments;
        public int* NamedArguments;
        public uint ArgumentCount;
        public uint NamedArgumentCount;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct ExcepInfo
    {
        public ushort WCode;
        public ushort Reserved;
        public nint Source;
        public nint Description;
        public nint HelpFile;
        public uint HelpContext;
        public nint ReservedPointer;
        public nint DeferredFillIn;
        public int Code;
    }

    [LibraryImport("ole32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial int CoCreateInstance(Guid* classId, nint outer, uint context, Guid* interfaceId, nint* instance);

    [LibraryImport("oleaut32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial int VariantClear(Variant* value);
}

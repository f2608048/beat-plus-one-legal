using System.Runtime.InteropServices;
using System.Text.Json;
namespace TwoTabDJ;

public record MidiDevice(uint Id,string Name){public override string ToString()=>Name;}
public record MidiEvent(int Channel,int Kind,int Number,int Value)
{
    public string Key=>$"{Channel}:{Kind}:{Number}";
    public static MidiEvent? Decode(uint packed)
    {
        int status=(int)(packed&255),kind=status&240,n=(int)(packed>>8&127),v=(int)(packed>>16&127);
        if(kind==0x80)return new(status&15,0x90,n,0);
        return kind is 0x90 or 0xB0?new(status&15,kind,n,v):null;
    }
}
public sealed class MidiInput : NativeWindow,IDisposable
{
    [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
    struct Caps{public ushort Manufacturer,Product;public uint Version;[MarshalAs(UnmanagedType.ByValTStr,SizeConst=32)]public string Name;public uint Support;}
    [DllImport("winmm.dll")]static extern uint midiInGetNumDevs();
    [DllImport("winmm.dll",CharSet=CharSet.Unicode)]static extern uint midiInGetDevCaps(UIntPtr id,out Caps caps,uint size);
    [DllImport("winmm.dll")]static extern uint midiInOpen(out IntPtr handle,uint id,IntPtr callback,UIntPtr instance,uint flags);
    [DllImport("winmm.dll")]static extern uint midiInStart(IntPtr handle);
    [DllImport("winmm.dll")]static extern uint midiInStop(IntPtr handle);
    [DllImport("winmm.dll")]static extern uint midiInReset(IntPtr handle);
    [DllImport("winmm.dll")]static extern uint midiInClose(IntPtr handle);
    IntPtr device;
    public event Action<MidiEvent>? Message;
    public static List<MidiDevice> Devices(){var list=new List<MidiDevice>();for(uint i=0;i<midiInGetNumDevs();i++)if(midiInGetDevCaps((UIntPtr)i,out var c,(uint)Marshal.SizeOf<Caps>())==0)list.Add(new(i,c.Name));return list;}
    public void Open(uint id)
    {
        Close();if(Handle==IntPtr.Zero)CreateHandle(new CreateParams{Caption="TwoTabDJ MIDI",Parent=new IntPtr(-3)});
        uint code=midiInOpen(out device,id,Handle,UIntPtr.Zero,0x10000);if(code!=0)throw new IOException("MIDI uređaj nije otvoren ("+code+"). Zatvori drugi program koji ga koristi.");
        code=midiInStart(device);if(code!=0){Close();throw new IOException("MIDI ulaz nije pokrenut ("+code+").");}
    }
    protected override void WndProc(ref System.Windows.Forms.Message m){if(m.Msg is 0x3C3 or 0x3CC&&m.WParam==device&&device!=IntPtr.Zero){var e=MidiEvent.Decode(unchecked((uint)m.LParam.ToInt64()));if(e!=null)Message?.Invoke(e);}base.WndProc(ref m);}
    public void Close(){if(device!=IntPtr.Zero){var d=device;device=IntPtr.Zero;midiInStop(d);midiInReset(d);midiInClose(d);}}
    public void Dispose(){Close();if(Handle!=IntPtr.Zero)DestroyHandle();}
}
public sealed class MidiMapping
{
    public Dictionary<string,string> Bindings {get;set;}=[];
    readonly Dictionary<string,int> previous=[];
    public string? Resolve(string device,MidiEvent e)
    {
        string key=device+"|"+e.Key;int before=previous.GetValueOrDefault(key);previous[key]=e.Value;
        if(!Bindings.TryGetValue(key,out var action))return null;
        bool continuous=action is "Cross" or "Master"||action.EndsWith("Volume")||action.EndsWith("Tempo")||action.EndsWith("Low")||action.EndsWith("Mid")||action.EndsWith("High")||action.EndsWith("Filter");
        return continuous||e.Value>0&&before==0?action:null;
    }
    public void Bind(string device,MidiEvent e,string action){Bindings[device+"|"+e.Key]=action;previous[device+"|"+e.Key]=e.Value;}
    public static MidiMapping Load(string path){try{return JsonSerializer.Deserialize<MidiMapping>(File.ReadAllText(path))??new();}catch{return new();}}
    public void Save(string path){File.WriteAllText(path+".tmp",JsonSerializer.Serialize(this));File.Move(path+".tmp",path,true);}
}

using System.Runtime.InteropServices;
using System.Diagnostics;

namespace MapleBar;

// The Windows SDK defines these vtable slots in mmdeviceapi.h and endpointvolume.h.
internal static class Speaker
{
    [ComImport,Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
    class EnumeratorClass {}
    [ComImport,Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IDevices {
        void EnumAudioEndpoints();
        void GetDefaultAudioEndpoint(int flow,int role,out IDevice device);
    }
    [ComImport,Guid("D666063F-1587-4E43-81F1-B948E807363F"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IDevice {
        void Activate(ref Guid iid,uint context,nint args,[MarshalAs(UnmanagedType.IUnknown)]out object value);
    }
    [ComImport,Guid("5CDF2C82-841E-4546-9722-0CF74078229A"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IVolume {
        void RegisterControlChangeNotify();
        void UnregisterControlChangeNotify();
        void GetChannelCount();
        void SetMasterVolumeLevel();
        void SetMasterVolumeLevelScalar(float level,nint context);
        void GetMasterVolumeLevel();
        void GetMasterVolumeLevelScalar(out float level);
        void SetChannelVolumeLevel();
        void SetChannelVolumeLevelScalar();
        void GetChannelVolumeLevel();
        void GetChannelVolumeLevelScalar();
        void SetMute([MarshalAs(UnmanagedType.Bool)] bool value,nint context);
        void GetMute([MarshalAs(UnmanagedType.Bool)] out bool muted);
    }
    // Process-scoped volume is an audio session, separate from the master
    // endpoint. Interface order follows audiopolicy.h and audioclient.h.
    [ComImport,Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface ISessionManager {
        void GetAudioSessionControl();
        void GetSimpleAudioVolume();
        void GetSessionEnumerator(out ISessions sessions);
    }
    [ComImport,Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface ISessions {
        void GetCount(out int count);
        void GetSession(int index,[MarshalAs(UnmanagedType.IUnknown)]out object control);
    }
    [ComImport,Guid("BFB7FF88-7239-4FC9-8FA2-07C950BE9C6D"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface ISession {
        void GetState(out int state);
        void GetDisplayName();
        void SetDisplayName();
        void GetIconPath();
        void SetIconPath();
        void GetGroupingParam();
        void SetGroupingParam();
        void RegisterAudioSessionNotification();
        void UnregisterAudioSessionNotification();
        void GetSessionIdentifier();
        void GetSessionInstanceIdentifier();
        void GetProcessId(out int pid);
    }
    [ComImport,Guid("87CE5498-68D6-44E5-9215-6DA47EF883D8"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAppVolume {
        void SetMasterVolume(float value,nint context);
        void GetMasterVolume(out float value);
        void SetMute([MarshalAs(UnmanagedType.Bool)]bool mute,nint context);
        void GetMute([MarshalAs(UnmanagedType.Bool)]out bool mute);
    }
    internal static (int Level,bool Muted) Mixer(string app,int? level=null,bool? muted=null){
        if(level is <0 or >100)throw new PanelError("Choose a mixer volume from 0 to 100.");
        if(app.EndsWith(".exe",StringComparison.OrdinalIgnoreCase))app=app[..^4];
        if(string.IsNullOrWhiteSpace(app))throw new PanelError("Specify the application process name.");
        var pids=new HashSet<int>();
        foreach(var process in Process.GetProcessesByName(app))using(process){pids.Add(process.Id);}
        IDevices? devices=null;IDevice? device=null;object? manager=null;ISessions? sessions=null;
        var found=new List<(object Control,int State)>();
        try{
            devices=(IDevices)new EnumeratorClass();
            devices.GetDefaultAudioEndpoint(0,1,out device);
            var id=typeof(ISessionManager).GUID;
            device.Activate(ref id,23,0,out manager);
            ((ISessionManager)manager).GetSessionEnumerator(out sessions);
            sessions.GetCount(out int count);
            for(int i=0;i<count;i++){
                sessions.GetSession(i,out object control);
                bool keep=false;
                try{
                    var session=(ISession)control;
                    session.GetProcessId(out int pid);session.GetState(out int state);
                    if(state==2||!pids.Contains(pid))continue;
                    found.Add((control,state));keep=true;
                }finally{if(!keep)Marshal.ReleaseComObject(control);}
            }
            var candidates=found.Any(x=>x.State==1)?found.Where(x=>x.State==1).ToList():found;
            if(candidates.Count==0)throw new PanelError($"No audio session for {app} on the default Windows output. Start playback on this PC first.");
            if(candidates.Count!=1)throw new PanelError($"More than one audio session for {app}. Check Windows Volume mixer.");
            var volume=(IAppVolume)candidates[0].Control;
            if(level.HasValue)volume.SetMasterVolume(level.Value/100f,0);
            if(muted.HasValue)volume.SetMute(muted.Value,0);
            volume.GetMasterVolume(out float current);
            volume.GetMute(out bool silent);
            int actual=(int)Math.Round(100*current);
            if((level.HasValue&&actual!=level)||(muted.HasValue&&silent!=muted))
                throw new PanelError($"{app} did not confirm the requested mixer level.");
            return (actual,silent);
        }catch(COMException){throw new PanelError("The Windows Volume mixer could not access that audio session.");}
        finally{
            foreach(var entry in found)Marshal.ReleaseComObject(entry.Control);
            if(sessions!=null)Marshal.ReleaseComObject(sessions);
            if(manager!=null)Marshal.ReleaseComObject(manager);
            if(device!=null)Marshal.ReleaseComObject(device);
            if(devices!=null)Marshal.ReleaseComObject(devices);
        }
    }
    public static string Run(Proposal call){
        string op=call.Field("action");
        if(call.Field("app") is {Length:>0} app){
            if(op is not ("status" or "" or "volume" or "mute" or "unmute"))throw new PanelError("Unknown mixer action.");
            int? level=null;
            if(op=="volume"){
                if(!int.TryParse(call.Field("level"),out int n))throw new PanelError("Choose a mixer level.");
                level=n;
            }
            var mix=Mixer(app,level,op=="mute"?true:op=="unmute"?false:null);
            return $"{app} · Windows mixer {mix.Level}%, {(mix.Muted?"muted":"unmuted")}.";
        }
        IDevices? devices=null;IDevice? device=null;object? volume=null;
        try{
            devices=(IDevices)new EnumeratorClass();
            devices.GetDefaultAudioEndpoint(0,1,out device);
            var guid=typeof(IVolume).GUID;
            device.Activate(ref guid,23,0,out volume);
            var endpoint=(IVolume)volume;
            int target=-1;
            switch(op){
                case "mute":case "unmute":endpoint.SetMute(op=="mute",0);break;
                case "volume":
                    if(!int.TryParse(call.Field("level"),out target)||target is <0 or >100)
                        throw new PanelError("Choose a speaker volume from 0 to 100.");
                    endpoint.SetMasterVolumeLevelScalar(target/100f,0);break;
                case "":case "status":break;
                default:throw new PanelError("Unknown audio control.");
            }
            endpoint.GetMasterVolumeLevelScalar(out float scalar);endpoint.GetMute(out bool muted);
            int level=(int)Math.Round(scalar*100);
            if((target>=0&&level!=target)||(op=="mute"&&!muted)||(op=="unmute"&&muted))
                throw new PanelError("The Windows speaker setting did not match the request.");
            return $"Windows output volume {level}%, {(muted?"muted":"unmuted")}.";
        }catch(COMException){throw new PanelError("The Windows default audio device is unavailable.");}
        finally{
            if(volume!=null)Marshal.ReleaseComObject(volume);
            if(device!=null)Marshal.ReleaseComObject(device);
            if(devices!=null)Marshal.ReleaseComObject(devices);
        }
    }
}

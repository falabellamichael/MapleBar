using System;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;

internal sealed class MapleSetup:Form
{
#if COMPACT
    const string Edition="Compact";
    const string Runtime="Uses your installed .NET 10 Desktop Runtime (x64).";
#else
    const string Edition="Offline";
    const string Runtime="Includes its own .NET runtime. No downloads required.";
#endif
    readonly MapleInstall plan;
    readonly CheckBox login;
    readonly CheckBox taskbarSync;
    readonly Label note;
    readonly Button action;
    readonly Button cancel;
    bool working;
    static Color Ink=Color.FromArgb(56,34,42), Toast=Color.FromArgb(164,57,17);
    static Label Caption(string text,int top,int height,float size,Color color,bool bold){
        return new Label{Text=text,Location=new Point(24,top),Size=new Size(462,height),
            Font=new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular),ForeColor=color};
    }
    static Button Choice(string title,int left,int width,bool primary){
        var b=new Button{Text=title,Location=new Point(left,410),Size=new Size(width,40),FlatStyle=FlatStyle.Flat,
            Font=new Font("Segoe UI",10,FontStyle.Bold),Cursor=Cursors.Hand,UseMnemonic=false,
            ForeColor=primary?Color.White:Toast,BackColor=primary?Toast:Color.FromArgb(255,238,218)};
        b.FlatAppearance.BorderSize=0;
        return b;
    }
    internal MapleSetup(MapleInstall install){
        plan=install;
        Text="Maple Bar   ·   "+Edition+" setup";
        Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        AutoScaleDimensions=new SizeF(96,96);
        AutoScaleMode=AutoScaleMode.Dpi;
        ClientSize=new Size(510,474);
        StartPosition=FormStartPosition.CenterScreen;
        BackColor=Color.FromArgb(255,248,238);
        ForeColor=Ink;
        FormBorderStyle=FormBorderStyle.FixedDialog;
        MaximizeBox=MinimizeBox=false;
        using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("sunset.png"))
        using(var picture=Image.FromStream(stream))
            Controls.Add(new PictureBox{Image=new Bitmap(picture),SizeMode=PictureBoxSizeMode.StretchImage,
                Location=new Point(16,16),Size=new Size(478,154)});
        Controls.Add(Caption("Maple Bar",182,41,21,Ink,true));
        Controls.Add(Caption("Eleven themes, live graphs, notes and Maple AI",226,28,11,Toast,true));
        Controls.Add(Caption("Installs for your Windows account and adds a Start menu shortcut.\r\n"+Runtime,259,49,10,Ink,false));
        login=new CheckBox{Text="Start Maple Bar when I sign in",Location=new Point(25,310),AutoSize=true,
            Font=new Font("Segoe UI",10),Visible=!plan.Present};
        Controls.Add(login);
        bool hasWindhawk=MapleInstall.WindhawkInstalled();
        taskbarSync=new CheckBox{
            Text=hasWindhawk
                ?"Sync Windows taskbar tint & light-mode icons (Windhawk · Admin)"
                :"Install Windows taskbar sync helper (requires Windhawk · Admin)",
            Location=new Point(25,plan.Present?310:338),AutoSize=true,UseMnemonic=false,
            Font=new Font("Segoe UI",9.5f),
            Visible=plan.HasTaskbarHelper,
            Checked=plan.HasTaskbarHelper&&hasWindhawk&&!MapleInstall.TaskbarSyncInstalled()
        };
        Controls.Add(taskbarSync);
        note=Caption(plan.Present?"Removal keeps your settings and saved notes.":"Connect your own AI account later in Maple AI settings.",372,29,9,Color.FromArgb(105,75,61),false);
        Controls.Add(note);
        cancel=Choice(plan.Present?"Remove":"Cancel",24,116,false);
        action=Choice(plan.Present?"Open Maple Bar":"Install and open",291,195,true);
        action.Click+=delegate{Run(false);};
        cancel.Click+=delegate{
            if(!plan.Present){Close();return;}
            if(MessageBox.Show(this,"Remove this copy of Maple Bar and its shortcuts? Your settings and notes will stay on this PC.",
                Text,MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)==DialogResult.Yes)Run(true);
        };
        Controls.Add(cancel);Controls.Add(action);AcceptButton=action;
        if(!plan.Present)CancelButton=cancel;
        FormClosing+=delegate(object sender,FormClosingEventArgs e){e.Cancel=working;};
    }
    void Run(bool remove){
        if(working)return;
        working=true;action.Enabled=cancel.Enabled=login.Enabled=taskbarSync.Enabled=false;
        note.Text=remove?"Checking installed files…":"Checking files and opening Maple Bar…";
        UseWaitCursor=true;Refresh();
        try{
            if(remove)plan.Remove();
            else{
                plan.Install(login.Checked);
                if(taskbarSync.Visible&&taskbarSync.Checked){
                    note.Text="Installing Windows taskbar theme sync (Admin)…";Refresh();
                    plan.InstallTaskbarSyncElevated();
                }
                plan.Launch();
            }
            working=false;Close();
        }catch(Exception err){
            working=false;action.Enabled=cancel.Enabled=login.Enabled=taskbarSync.Enabled=true;
            UseWaitCursor=false;note.Text="Setup could not finish.";
            MessageBox.Show(this,err.Message,Text,MessageBoxButtons.OK,MessageBoxIcon.Information);
        }
    }
    [STAThread]
    public static int Main(string[] args){
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        try{
            if(args.Length==2&&args[0]=="--install-taskbar-sync"){
                MapleInstall.Current().ApplyTaskbarSyncAdmin(args[1]);
                return 0;
            }
            bool acquired;
            using(var mutex=new Mutex(true,@"Local\MapleBar.Setup.V1",out acquired)){
                if(!acquired)throw new InvalidOperationException("Another Maple setup is already open.");
                var plan=MapleInstall.Current();
                if(args.Length==0){Application.Run(new MapleSetup(plan));return 0;}
                if(args.Length!=1)return 64;
                switch(args[0]){
                    case "--verify": plan.VerifySource();MapleInstall.CheckRuntime();break;
                    case "--install": plan.Install(false);plan.Launch();break;
                    case "--status": plan.CheckInstalled();if(!plan.Running())return 3;break;
                    default:return 64;
                }
                Console.WriteLine("Maple Bar "+Edition+" "+args[0]+" passed.");
                return 0;
            }
        }catch(Exception err){
            if(args.Length==0)MessageBox.Show(err.Message,"Maple Bar",MessageBoxButtons.OK,MessageBoxIcon.Warning);
            else Console.Error.WriteLine(err.Message);
            return err is InvalidOperationException?2:1;
        }
    }
}

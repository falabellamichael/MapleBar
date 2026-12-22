using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

internal static class SetupTest
{
    static void Require(bool condition,string message){
        if(!condition)throw new InvalidOperationException(message);
        Console.WriteLine("OK "+message);
    }
    static bool Refused(Action run){
        try{run();return false;}catch(IOException){return true;}
    }
    [STAThread]
    public static void Main(string[] args){
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        string test=Directory.CreateDirectory(Path.Combine(args[1],"Test run & data "+Guid.NewGuid().ToString("N"))).FullName;
        string programs=Path.Combine(test,"Programs"),menu=Path.Combine(test,"Start menu"),login=Path.Combine(test,"Startup");
        var plan=new MapleInstall(args[0],programs,menu,login);
        using(var win=new MapleSetup(plan)){
            win.StartPosition=FormStartPosition.Manual;
            win.Location=new Point(-30000,-30000);
            win.Opacity=0;win.ShowInTaskbar=false;
            win.Show();win.PerformLayout();Application.DoEvents();
            using(var bmp=new Bitmap(win.Width,win.Height)){
                win.DrawToBitmap(bmp,new Rectangle(Point.Empty,win.Size));
                Require(bmp.GetPixel(70,140).ToArgb()!=win.BackColor.ToArgb(),"Artwork appears in the setup window");
                bmp.Save(Path.Combine(args[1],"Setup-"+args[2]+".png"),System.Drawing.Imaging.ImageFormat.Png);
            }
            win.Close();
        }
        string dir=Path.GetDirectoryName(plan.App);
        string link=Path.Combine(menu,"Maple Bar.lnk"),auto=Path.Combine(login,"Maple Bar.lnk");
        string prefs=Path.Combine(test,"preferences.json");
        File.WriteAllText(prefs,"test-only");
        Require(Refused(delegate{new MapleInstall(test,programs,menu,login).VerifySource();}),"Incomplete payload refused");
        Directory.CreateDirectory(dir);
        File.WriteAllText(plan.App,"other copy");
        Require(Refused(delegate{plan.Install(false);})&&File.ReadAllText(plan.App)=="other copy","Existing build kept");
        File.Delete(plan.App);Directory.Delete(dir);
        plan.Install(false);plan.CheckInstalled();
        Require(File.Exists(link)&&!File.Exists(auto),"User shortcut present, sign-in off");
        plan.Install(false);plan.CheckInstalled();
        Require(!File.Exists(auto),"Repeat install is safe");
        plan.Install(true);plan.CheckInstalled();
        Require(File.Exists(auto),"Optional sign-in shortcut created");
        string helper=Path.Combine(dir,"MapleWeb.mjs");
        File.AppendAllText(helper," ");
        Require(Refused(plan.CheckInstalled)&&Refused(plan.Remove)&&File.Exists(plan.App),"Changed file detected before removal");
        File.Copy(Path.Combine(args[0],"MapleWeb.mjs"),helper,true);
        string extra=Path.Combine(dir,"keep-me.txt");File.WriteAllText(extra,"unrelated");
        plan.Remove();
        Require(!File.Exists(plan.App)&&!File.Exists(link)&&!File.Exists(auto),"Known app files and both shortcuts removed");
        Require(File.ReadAllText(prefs)=="test-only"&&File.ReadAllText(extra)=="unrelated","User files preserved");
        File.Delete(extra);File.Delete(prefs);
        Directory.Delete(dir);Directory.Delete(programs);Directory.Delete(menu);Directory.Delete(login);Directory.Delete(test);
    }
}

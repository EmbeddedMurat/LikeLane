using System;
using System.Drawing;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Reflection;

[assembly: AssemblyTitle("LikeLane")]
[assembly: AssemblyDescription("Add-only Liked Songs organizer")]
[assembly: AssemblyVersion("1.0.0.0")]

namespace LikeLane
{
    static class Program
    {
        public static string L(string tr,string en)
        {
            return CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "tr" ? tr : en;
        }

        [STAThread]
        static int Main(string[] args)
        {
            string command = args.FirstOrDefault() ?? "";
            bool watch = command == "--watch" || command == "--watch-ready";
            bool silent = command == "--sync" || watch;
            bool first;
            using (var mutex = new Mutex(true, @"Local\LikeLane-v1-" + (watch ? "watch" : "worker"), out first))
            {
                if (!first) return 0;
                try
                {
                    Application.EnableVisualStyles();
                    Application.SetCompatibleTextRenderingDefault(false);
                    if (watch) { Startup.Watch(command == "--watch-ready"); return 0; }
                    Session.Load();
                    string activate = Path.Combine(Session.Home,"activate-on-open.flag");
                    if ((command == "--enable" || (command == "" && File.Exists(activate))) && Session.Refresh != null)
                    {
                        Startup.Enable();
                        if (File.Exists(activate)) File.Delete(activate);
                        Application.Run(new Worker(true));
                    }
                    else if (command == "--sync")
                    {
                        if (Session.Refresh == null) return 2;
                        Application.Run(new Worker(false));
                    }
                    else Application.Run(new Settings());
                    return 0;
                }
                catch (Exception ex)
                {
                    if (!silent) MessageBox.Show(ex.GetBaseException().Message,"LikeLane");
                    return 1;
                }
            }
        }

        public static Result Run(bool preview, Action<string> progress, bool automatic = false)
        {
            using (var api = new Spotify(progress))
            {
                api.Refresh();
                string rules = Path.Combine(Session.Home,"rules.txt");
                var job = new Sync(api,new Classifier(rules),progress);
                var checkpoint = new Checkpoint(api, rules);
                if (automatic && checkpoint.Unchanged()) return null;
                if (!preview && !automatic) checkpoint.Clear();
                var result = job.Run(preview);
                if (automatic && result.Pending == 0 && result.Added == 0 && result.Created == 0)
                    checkpoint.Remember();
                if (!preview) File.WriteAllText(Path.Combine(Session.Home,"last-sync.txt"),
                    DateTime.Now.ToString("s") + "  " + Summary(result));
                return result;
            }
        }
        public static string Summary(Result r)
        {
            if (r == null) return L("Beğenilerin ve listelerin güncel.","Your likes and playlists are up to date.");
            if (r.Pending > 0) return r.Pending + L(" liste bekliyor. Spotify'da LikeLane listelerini gizli yapıp yeniden eşitle.",
                " pending. Make the LikeLane playlists private in Spotify and sync again.");
            return String.Format(L("{0} parça  ·  {1} liste  ·  +{2} ekleme","{0} tracks  ·  {1} lists  ·  +{2} added"),
                r.Total-r.Skipped,r.Counts.Count,r.Added) + (r.Skipped==0 ? "" : L("  Atlanan ","  Skipped ") + r.Skipped);
        }
    }

    class PanelForm : Form
    {
        protected Color Mint = Color.FromArgb(95,238,188);
        protected Color Muted = Color.FromArgb(171,189,205);
        protected string L(string tr,string en) { return Program.L(tr,en); }
        protected PanelForm()
        {
            Text = "LikeLane";
            BackColor = Color.FromArgb(16,23,34);
            ForeColor = Color.White;
            Font = new Font("Segoe UI",10);
            AutoScaleMode = AutoScaleMode.Dpi;
            AutoScaleDimensions = new SizeF(96,96);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
        }
        protected Label LabelAt(string text,int x,int y,int width,int height,float size,Color color,bool bold=false)
        {
            var label = new Label { Text = text, ForeColor = color, AutoEllipsis = true, UseMnemonic=false,
                Font = new Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular),
                Bounds = new Rectangle(x,y,width,height) };
            Controls.Add(label);
            return label;
        }
        protected Button ButtonAt(string text,int x,int y,int width,bool primary,EventHandler action)
        {
            var b = new Button {Text=text,FlatStyle=FlatStyle.Flat, Cursor=Cursors.Hand,
                BackColor=primary?Mint:Color.FromArgb(37,50,68), ForeColor=primary?BackColor:Color.White,
                Bounds=new Rectangle(x,y,width,40), Font=new Font("Segoe UI",9.5f,FontStyle.Bold)};
            b.FlatAppearance.BorderSize=0;
            b.Click+=action;
            Controls.Add(b);
            return b;
        }
    }

    sealed class Worker : PanelForm
    {
        readonly Label detail, heading;
        readonly ProgressBar bar;
        readonly bool enabled;
        protected override bool ShowWithoutActivation { get { return true; } }
        protected override CreateParams CreateParams
        {
            get { var p=base.CreateParams; p.ExStyle |= 0x08000000; return p; }
        }
        public Worker(bool justEnabled)
        {
            enabled = justEnabled;
            FormBorderStyle=FormBorderStyle.None;
            ShowInTaskbar=false;
            TopMost=true;
            StartPosition=FormStartPosition.Manual;
            ClientSize=new Size(392,112);
            heading=LabelAt("LikeLane   /   "+L("Eşitleniyor","Syncing"),20,14,322,27,12,Mint,true);
            detail=LabelAt(L("Spotify'a bağlanılıyor…","Connecting to Spotify…"),20,51,354,39,10,Color.White);
            var hide=ButtonAt("×",347,5,36,false,(s,e)=>Hide());
            hide.BackColor=BackColor;
            hide.AccessibleName=L("Gizle","Hide");
            bar = new ProgressBar { Dock=DockStyle.Bottom,Height=5,Style=ProgressBarStyle.Marquee };
            Controls.Add(bar);
            Shown+=ProcessOnce;
        }
        async void ProcessOnce(object sender, EventArgs args)
        {
            var area=Screen.PrimaryScreen.WorkingArea;
            Location=new Point(area.Right-Width-16,area.Bottom-Height-16);
            int delay = 4500;
            try
            {
                if (enabled)
                {
                    heading.Text="LikeLane   /   "+L("Hazır","Ready");
                    detail.Text=L("Spotify açıldığında otomatik çalışacak.","Sync will run at Spotify launch.");
                }
                else
                {
                    IProgress<string> report=new Progress<string>(s=>detail.Text=s);
                    Result result=await Task.Run(()=>Program.Run(false,report.Report,true));
                    bool pending = result != null && result.Pending > 0;
                    heading.Text="LikeLane   /   "+(pending ? L("Gizlilik kontrolü","Check privacy") : L("Tamamlandı","Done"));
                    if (pending) delay=15000;
                    detail.Text=Program.Summary(result);
                }
            }
            catch (Exception e)
            {
                delay=10000;
                heading.Text="LikeLane   /   "+L("Eşitleme durdu","Sync paused");
                detail.Text=e.GetBaseException().Message;
                try { File.WriteAllText(Path.Combine(Session.Home,"last-sync.txt"),DateTime.Now.ToString("s")+"  "+detail.Text); }
                catch (IOException) {}
            }
            bar.Style=ProgressBarStyle.Continuous;
            bar.Value=100;
            await Task.Delay(delay);
            Close();
        }
    }

    sealed class Settings : PanelForm
    {
        readonly TextBox client;
        readonly CheckBox auto;
        readonly Label status;
        readonly Button connect, preview, run;
        bool busy;

        public Settings()
        {
            ClientSize=new Size(580,535);
            LabelAt("LikeLane",28,20,380,52,25,Color.White,true);
            LabelAt("WINDOWS    /    1.0",410,38,150,25,9,Mint,true);
            LabelAt(L("Beğenilerin korunur. Yalnızca özel listelere ekleme yapılır.",
                "Your likes stay intact. Only private playlists receive additions."),30,80,530,45,10,Muted);
            LabelAt(L("01    Spotify uygulaman","01    Your Spotify app"),30,125,485,27,12,Mint,true);
            LabelAt(L("Personal hesabında uygulama oluştur. Aşağıdaki adresi Redirect URI olarak ekle.",
                "Create a Personal app. Add the address below as its Redirect URI."),30,158,525,43,10,Color.White);
            ButtonAt("Dashboard  ↗",30,210,144,false,(s,e)=>Process.Start("https://developer.spotify.com/dashboard"));
            ButtonAt(L("Adresi kopyala","Copy URI"),186,210,145,false,(s,e)=>{Clipboard.SetText(Spotify.Redirect);status.Text=Spotify.Redirect;});
            LabelAt("127.0.0.1:43821/callback",346,220,208,30,9,Muted);
            LabelAt("02    Client ID",30,271,220,26,12,Mint,true);
            client=new TextBox {Bounds=new Rectangle(30,306,352,33),Font=new Font("Consolas",12),
                BackColor=Color.FromArgb(234,241,243),BorderStyle=BorderStyle.FixedSingle,Text=Session.Id,MaxLength=64};
            Controls.Add(client);
            connect=ButtonAt(L("Bağlan","Connect"),396,300,154,true,(s,e)=>Work("pair"));
            auto=new CheckBox {Text=L("Spotify açıldığında otomatik eşitle","Sync automatically when Spotify starts"),
                Bounds=new Rectangle(30,354,515,30), Checked=Startup.Enabled || Session.Refresh==null};
            Controls.Add(auto);
            auto.CheckedChanged+=(s,e)=>{
                if (Session.Refresh==null || busy) return;
                try { if (auto.Checked) Startup.Enable(); else Startup.Disable();
                    status.Text=auto.Checked?L("Otomatik eşitleme açık.","Automatic sync enabled."):L("Otomatik eşitleme kapalı.","Automatic sync disabled."); }
                catch(Exception ex) { status.Text=ex.GetBaseException().Message; }
            };
            preview=ButtonAt(L("Önizleme","Preview"),30,403,143,false,(s,e)=>Work("preview"));
            run=ButtonAt(L("Şimdi eşitle","Sync now"),185,403,180,true,(s,e)=>Work("sync"));
            ButtonAt(L("Bağlantıyı kes","Disconnect"),377,403,173,false,(s,e)=>{
                if (busy || Session.Refresh==null) return;
                try
                {
                    Startup.Disable();
                    File.Delete(Session.FileName);
                    Session.Refresh=null;
                    auto.Checked=false;
                    status.Text=L("Yerel oturum silindi. Listeler korundu.","Local session removed. Playlists kept.");
                    Toggle(false);
                }
                catch(Exception ex){status.Text=ex.GetBaseException().Message;}
            });
            status=LabelAt("",30,465,522,60,10,Muted);
            string last=Path.Combine(Session.Home,"last-sync.txt");
            status.Text=Session.Refresh==null ? L("Client Secret gerekmez. Spotify Premium gerekir.","No client secret required. Spotify Premium required.")
                : File.Exists(last)?File.ReadAllText(last):L("Spotify bağlı.","Connected to Spotify.");
            FormClosing+=(s,e)=>{if (busy) {e.Cancel=true; WindowState=FormWindowState.Minimized;}};
            Toggle(false);
        }
        void Toggle(bool working)
        {
            busy=working;
            connect.Enabled=auto.Enabled=client.Enabled=!busy;
            run.Enabled=preview.Enabled=!busy && Session.Refresh!=null;
            connect.Text=Session.Refresh==null ? L("Bağlan","Connect") : L("Yeniden bağlan","Reconnect");
        }
        async void Work(string action)
        {
            Toggle(true);
            status.Text=L("Spotify'a bağlanılıyor…","Connecting to Spotify…");
            IProgress<string> report=new Progress<string>(s=>status.Text=s);
            try
            {
                if (action=="pair")
                {
                    Session.Id=client.Text.Trim();
                    await Task.Run(()=>{
                        using(var api=new Spotify(report.Report))
                            api.Pair(url=>Process.Start(new ProcessStartInfo(url){UseShellExecute=true}));
                    });
                    if(auto.Checked) Startup.Enable();
                    status.Text=L("Bağlandı. Önizlemeyi veya eşitlemeyi seç.","Connected. Choose Preview or Sync now.");
                    return;
                }
                Result r=await Task.Run(()=>Program.Run(action=="preview",report.Report));
                status.Text=Program.Summary(r);
                if(action=="preview") MessageBox.Show(this,String.Join(Environment.NewLine,
                    r.Counts.Select(p=>p.Key+"   ·   "+p.Value)),L("Önizleme • değişiklik yok","Preview • no changes"));
            }
            catch(Exception ex)
            {
                Session.Load();
                status.Text=ex.GetBaseException().Message;
            }
            finally { Toggle(false); }
        }
    }
}

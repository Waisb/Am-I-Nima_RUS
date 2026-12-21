using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;

static partial class Installer {
  [DllImport("user32.dll")] static extern bool SetProcessDPIAware();

  static void Window() {
    SetProcessDPIAware();
    Application.EnableVisualStyles();
    Application.SetCompatibleTextRenderingDefault(false);
    string folder="";
    try {folder=Find();} catch(IOException) {} catch(UnauthorizedAccessException) {}
    using(var form=new SetupForm(folder))Application.Run(form);
  }

  sealed class SetupForm : Form {
    [DllImport("dwmapi.dll")]
    static extern int DwmSetWindowAttribute(IntPtr hwnd,int attr,ref int value,int size);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]
    static extern uint PrivateExtractIcons(string file,int index,int width,int height,
      out IntPtr icon,IntPtr id,uint count,uint flags);
    [DllImport("user32.dll")]
    static extern IntPtr SendMessage(IntPtr hwnd,int msg,IntPtr wparam,IntPtr lparam);
    [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr icon);

    static readonly Color Canvas=Color.FromArgb(26,27,30);
    static readonly Color Fore=Color.FromArgb(241,241,243);
    static readonly Color Muted=Color.FromArgb(159,162,171);
    static readonly Color Field=Color.FromArgb(16,17,20);
    static readonly Color Mint=Color.FromArgb(135,213,195);
    static readonly Color Coral=Color.FromArgb(250,148,136);
    readonly TextBox path=new TextBox();
    readonly Label status=new Label();
    readonly DarkButton browse=new DarkButton("Обзор",Color.FromArgb(56,58,64),Fore);
    readonly DarkButton install=new DarkButton("Установить",Mint,Field);
    readonly DarkButton remove=new DarkButton("Удалить",Coral,Field);
    readonly Timer delay=new Timer{Interval=220};
    readonly float scale;
    readonly Font labelFont,smallFont;
    IntPtr smallIcon;
    int revision;
    bool working;
    string verifiedRoot;

    int Px(int units) {return (int)Math.Round(units*scale);}
    Rectangle Box(int x,int y,int w,int h) {return new Rectangle(Px(x),Px(y),Px(w),Px(h));}

    public SetupForm(string folder) {
      using(var g=Graphics.FromHwnd(IntPtr.Zero))scale=g.DpiX/96f;
      SuspendLayout();
      AutoScaleMode=AutoScaleMode.None;
      Text=Title;
      Font=new Font("Segoe UI",10);
      labelFont=new Font("Segoe UI Semibold",10.5f);
      smallFont=new Font("Segoe UI",9);
      StartPosition=FormStartPosition.CenterScreen;
      FormBorderStyle=FormBorderStyle.FixedSingle;
      MaximizeBox=false;
      BackColor=Canvas;
      ForeColor=Fore;
      ClientSize=new Size(Px(548),Px(198));
      DoubleBuffered=true;
      Icon=Icon.ExtractAssociatedIcon(Assembly.GetExecutingAssembly().Location);

      var label=new Label{Text="Папка с файлом Am I Nima.exe",Font=labelFont,Bounds=Box(20,18,506,24),
        TextAlign=ContentAlignment.MiddleLeft};
      path.Name="Folder";
      path.AccessibleName=label.Text;
      path.Text=folder;
      path.TabIndex=0;
      path.BorderStyle=BorderStyle.None;
      path.BackColor=Field;
      path.ForeColor=Fore;
      path.Font=Font;
      path.SetBounds(Px(34),Px(67)-path.PreferredHeight/2,Px(379),path.PreferredHeight);
      path.Enter+=delegate {Invalidate();};
      path.Leave+=delegate {Invalidate();};
      path.TextChanged+=delegate {QueueCheck();};
      browse.Name="Browse";
      browse.TabIndex=1;
      browse.Bounds=Box(434,48,92,38);
      browse.Click+=Browse;
      install.Name="Install";
      install.TabIndex=2;
      install.Enabled=false;
      install.Bounds=Box(22,106,246,40);
      install.Click+=delegate {RunChange(false);};
      remove.Name="Remove";
      remove.TabIndex=3;
      remove.Enabled=false;
      remove.Bounds=Box(280,106,246,40);
      remove.Click+=delegate {RunChange(true);};
      install.Font=remove.Font=labelFont;
      var build=new Label{Name="Build",Text="Сборка Steam 27469930",Bounds=Box(321,158,208,24),
        TextAlign=ContentAlignment.MiddleRight,Font=smallFont,ForeColor=Muted,
        Anchor=AnchorStyles.Bottom|AnchorStyles.Right};
      status.Name="Status";
      status.UseMnemonic=false;
      status.AutoEllipsis=true;
      status.Font=smallFont;
      status.Bounds=Box(20,158,301,24);
      status.TextAlign=ContentAlignment.MiddleLeft;
      Controls.AddRange(new Control[]{label,path,browse,install,remove,status,build});
      delay.Tick+=delegate {delay.Stop();CheckFolder();};
      Shown+=delegate {
        // WinForms sets its own resized icon when the window is first shown.
        PrivateExtractIcons(Assembly.GetExecutingAssembly().Location,0,Px(16),Px(16),
          out smallIcon,IntPtr.Zero,1,0);
        if(smallIcon!=IntPtr.Zero)SendMessage(Handle,0x80,IntPtr.Zero,smallIcon);
        ActiveControl=browse;
        path.Select(0,0);
        CheckFolder();
      };
      FormClosing+=delegate(object sender,FormClosingEventArgs e) {
        if(working && e.CloseReason==CloseReason.UserClosing)e.Cancel=true;
      };
      ResumeLayout(false);
    }

    protected override void OnHandleCreated(EventArgs e) {
      base.OnHandleCreated(e);
      int dark=1;
      if(DwmSetWindowAttribute(Handle,20,ref dark,4)!=0)
        DwmSetWindowAttribute(Handle,19,ref dark,4);
      if(smallIcon!=IntPtr.Zero)SendMessage(Handle,0x80,IntPtr.Zero,smallIcon);
    }

    protected override void Dispose(bool disposing) {
      if(disposing)delay.Dispose();
      base.Dispose(disposing);
      if(smallIcon!=IntPtr.Zero){DestroyIcon(smallIcon);smallIcon=IntPtr.Zero;}
      if(disposing){labelFont.Dispose();smallFont.Dispose();}
    }

    static GraphicsPath Rounded(Rectangle bounds,int radius) {
      var shape=new GraphicsPath();
      int d=radius*2;
      shape.AddArc(bounds.Left,bounds.Top,d,d,180,90);
      shape.AddArc(bounds.Right-d-1,bounds.Top,d,d,270,90);
      shape.AddArc(bounds.Right-d-1,bounds.Bottom-d-1,d,d,0,90);
      shape.AddArc(bounds.Left,bounds.Bottom-d-1,d,d,90,90);
      shape.CloseFigure();
      return shape;
    }

    protected override void OnPaint(PaintEventArgs e) {
      base.OnPaint(e);
      e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
      using(var shape=Rounded(Box(22,48,402,38),Px(6)))
      using(var brush=new SolidBrush(Field))
      using(var pen=new Pen(path.Focused?Mint:Color.FromArgb(75,77,84),Px(1))) {
        e.Graphics.FillPath(brush,shape);
        e.Graphics.DrawPath(pen,shape);
      }
    }

    protected override void OnMouseDown(MouseEventArgs e) {
      if(Box(22,48,402,38).Contains(e.Location))path.Focus();
      base.OnMouseDown(e);
    }

    sealed class DarkButton : Button {
      readonly Color fill;
      public DarkButton(string text,Color color,Color ink) {
        Text=text;
        fill=color;
        ForeColor=ink;
        FlatStyle=FlatStyle.Flat;
        FlatAppearance.BorderSize=0;
        DoubleBuffered=true;
        Cursor=Cursors.Hand;
      }
      protected override void OnPaint(PaintEventArgs e) {
        bool over=ClientRectangle.Contains(PointToClient(Cursor.Position));
        Color bg=!Enabled?Color.FromArgb(42,43,48):
          over && Capture?ControlPaint.Dark(fill,0.12f):over?ControlPaint.Light(fill,0.18f):fill;
        e.Graphics.Clear(Canvas);
        e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
        using(var shape=Rounded(ClientRectangle,Math.Max(4,Height/6)))
        using(var brush=new SolidBrush(bg)) {
          e.Graphics.FillPath(brush,shape);
          if(Focused && ShowFocusCues)e.Graphics.DrawPath(Pens.White,shape);
        }
        TextRenderer.DrawText(e.Graphics,Text,Font,ClientRectangle,
          Enabled?ForeColor:Color.FromArgb(135,137,147),
          TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine);
      }
    }

    static string FolderName(string input) {
      string value=input.Trim().Trim('"');
      if(value.Length==0)return "";
      string full=Path.GetFullPath(value);
      if(String.Equals(Path.GetFileName(full),"Am I Nima.exe",StringComparison.OrdinalIgnoreCase))
        return Path.GetDirectoryName(full);
      return full;
    }

    void Browse(object sender,EventArgs e) {
      using(var dialog=new OpenFileDialog{Title="Выберите Am I Nima.exe",Filter="Am I Nima.exe|Am I Nima.exe",
          FileName="Am I Nima.exe",RestoreDirectory=true}) {
        if(Directory.Exists(path.Text))dialog.InitialDirectory=path.Text;
        if(dialog.ShowDialog(this)!=DialogResult.OK)return;
        string folder=Path.GetDirectoryName(dialog.FileName);
        if(path.Text!=folder)path.Text=folder;
        else QueueCheck();
      }
    }

    void Notice(string text,Color color) {
      status.ForeColor=color;
      status.Text=text;
      // Allow a longer error to wrap above the build number.
      bool wide=status.PreferredWidth>Px(301);
      int height=wide?Math.Min(Px(80),Math.Max(Px(24),TextRenderer.MeasureText(text,smallFont,new Size(Px(506),0),
        TextFormatFlags.WordBreak|TextFormatFlags.NoPrefix).Height+Px(6))):Px(24);
      status.Bounds=wide?new Rectangle(Px(20),Px(158),Px(508),height):Box(20,158,301,24);
      ClientSize=new Size(Px(548),wide?Px(198)+height:Px(198));
    }

    void QueueCheck() {
      revision++;
      delay.Stop();
      verifiedRoot=null;
      install.Enabled=remove.Enabled=false;
      Notice("",Muted);
      if(path.Text.Trim().Length!=0)delay.Start();
    }

    async void CheckFolder(string message=null,bool failed=false) {
      int id=++revision;
      try {
        string root=FolderName(path.Text);
        if(root=="")return;
        var state=await Task.Run(delegate {
          var game=Inspect(root);
          if(!game.CanRemove)game.VerifyData();
          return game;
        });
        if(IsDisposed || revision!=id)return;
        verifiedRoot=root;
        install.Enabled=!state.CanRemove;
        remove.Enabled=state.CanRemove;
        if(state.CanRemove && !state.Complete)
          Notice("Остались файлы перевода. Нажмите «Удалить».",Coral);
        else Notice(message??"",failed?Coral:Mint);
      } catch(Exception ex) {
        if(!IsDisposed && revision==id)Notice(ex is ArgumentException?"Проверьте путь к игре.":ex.Message,Coral);
      }
    }

    async void RunChange(bool uninstall) {
      if(working || verifiedRoot==null)return;
      string root=verifiedRoot;
      working=true;
      path.ReadOnly=true;
      install.Enabled=remove.Enabled=browse.Enabled=false;
      ActiveControl=null;
      path.Select(0,0);
      UseWaitCursor=true;
      Notice(uninstall?"Удаление перевода":"Установка перевода",Muted);
      string result;
      bool failed=false;
      try {result=await Task.Run(()=>Change(root,uninstall?"--remove":"--install"));}
      catch(Exception ex){failed=true;result=ex.Message;}
      if(IsDisposed)return;
      working=false;
      UseWaitCursor=false;
      path.ReadOnly=false;
      browse.Enabled=true;
      ActiveControl=browse;
      verifiedRoot=null;
      Notice(result,failed?Coral:Mint);
      CheckFolder(result,failed);
    }
  }
}

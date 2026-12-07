using System.Drawing.Drawing2D;
using System.ComponentModel;
using System.Runtime.InteropServices;

namespace QQTransparentAvatar;

internal static class Retro
{
    public static readonly Color Face = Color.FromArgb(192,192,192);
    public static readonly Color Light = Color.White;
    public static readonly Color Shadow = Color.FromArgb(128,128,128);
    public static readonly Color Navy = Color.FromArgb(0,0,128);
    public static readonly Color Ink = Color.FromArgb(25,25,25);
    public static readonly Font TextFont = new("Microsoft YaHei UI", 9F);
    public static void Edge(Graphics g, Rectangle r, bool sunken = false)
    {
        if(r.Width<2||r.Height<2)return;
        var top = sunken ? Shadow : Light;
        var bottom = sunken ? Light : Color.FromArgb(64,64,64);
        using var a = new Pen(top); using var b = new Pen(bottom);
        g.DrawLine(a,r.Left,r.Bottom-1,r.Left,r.Top); g.DrawLine(a,r.Left,r.Top,r.Right-1,r.Top);
        g.DrawLine(b,r.Right-1,r.Top,r.Right-1,r.Bottom-1); g.DrawLine(b,r.Right-1,r.Bottom-1,r.Left,r.Bottom-1);
        if(r.Width<4||r.Height<4)return;
        using var c = new Pen(sunken ? Color.FromArgb(64,64,64) : Color.FromArgb(223,223,223));
        using var d = new Pen(sunken ? Color.FromArgb(223,223,223) : Shadow);
        g.DrawLine(c,r.Left+1,r.Bottom-2,r.Left+1,r.Top+1); g.DrawLine(c,r.Left+1,r.Top+1,r.Right-2,r.Top+1);
        g.DrawLine(d,r.Right-2,r.Top+1,r.Right-2,r.Bottom-2); g.DrawLine(d,r.Right-2,r.Bottom-2,r.Left+1,r.Bottom-2);
    }
}

internal class RetroWindow : Form
{
    [DllImport("user32.dll")] private static extern bool ReleaseCapture();
    [DllImport("user32.dll")] private static extern IntPtr SendMessage(IntPtr handle, int message, IntPtr wparam, IntPtr lparam);
    protected readonly Panel TitleBar;
    protected readonly Label TitleLabel;
    public RetroWindow(string title, Size size, bool minimize = true)
    {
        Text = title; Font = Retro.TextFont; BackColor = Retro.Face; ForeColor = Retro.Ink;
        AutoScaleDimensions = new SizeF(96,96); AutoScaleMode = AutoScaleMode.Dpi;
        FormBorderStyle = FormBorderStyle.None; ClientSize = size; StartPosition = FormStartPosition.CenterScreen;
        DoubleBuffered = true; Icon = SystemIcons.Application;
        TitleBar = new GradientPanel { Bounds = new Rectangle(3,3,size.Width-6,27), Anchor = AnchorStyles.Top|AnchorStyles.Left|AnchorStyles.Right };
        var icon = new PixelIcon { Bounds = new Rectangle(6,5,18,18) };
        TitleLabel = new Label { Text=title, Bounds=new Rectangle(30,3,size.Width-112,22), BackColor=Color.Transparent, ForeColor=Color.White, Font=new Font("Microsoft YaHei UI",9.5F,FontStyle.Bold), TextAlign=ContentAlignment.MiddleLeft };
        var close = new ClassicButton { Text="×", Bounds=new Rectangle(size.Width-35,4,23,20), Font=new Font("Tahoma",12,FontStyle.Bold), TabStop=false, Anchor=AnchorStyles.Top|AnchorStyles.Right };
        close.Click += (_,_) => Close();
        TitleBar.Controls.AddRange([icon,TitleLabel,close]);
        if (minimize)
        {
            var min = new ClassicButton { Text="−", Bounds=new Rectangle(size.Width-61,4,23,20), Font=new Font("Tahoma",10,FontStyle.Bold), TabStop=false, Anchor=AnchorStyles.Top|AnchorStyles.Right };
            min.Click += (_,_) => WindowState=FormWindowState.Minimized; TitleBar.Controls.Add(min);
        }
        void Drag(object? sender, MouseEventArgs e)
        {
            if (e.Button==MouseButtons.Left) { ReleaseCapture(); SendMessage(Handle,0xA1,(IntPtr)2,IntPtr.Zero); }
        }
        TitleBar.MouseDown += Drag; TitleLabel.MouseDown += Drag; icon.MouseDown += Drag;
        Controls.Add(TitleBar);
    }
    protected override void OnPaint(PaintEventArgs e) { base.OnPaint(e); Retro.Edge(e.Graphics,ClientRectangle); }
    private sealed class GradientPanel : Panel
    {
        protected override void OnPaintBackground(PaintEventArgs e)
        {
            var bounds=ClientRectangle;
            if(bounds.Width<=0||bounds.Height<=0)return;
            using var fill = new LinearGradientBrush(bounds,Retro.Navy,Color.FromArgb(16,132,208),0F);
            e.Graphics.FillRectangle(fill,bounds);
        }
    }
    private sealed class PixelIcon : Control
    {
        protected override void OnPaint(PaintEventArgs e)
        {
            using var white = new SolidBrush(Color.White); using var grey = new SolidBrush(Color.Silver);
            for (var y=0;y<4;y++) for (var x=0;x<4;x++) e.Graphics.FillRectangle((x+y)%2==0?white:grey,1+x*4,1+y*4,4,4);
            e.Graphics.DrawRectangle(Pens.Black,0,0,17,17);
            using var blue = new SolidBrush(Retro.Navy); e.Graphics.FillRectangle(blue,6,5,7,8);
        }
    }
}

internal sealed class ClassicButton : Button
{
    private bool pressed;
    [DefaultValue(false)] public bool Selected { get; set; }
    [DefaultValue(false)] public bool Primary { get; set; }
    public ClassicButton()
    {
        SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer,true);
        BackColor=Retro.Face; ForeColor=Retro.Ink; Font=Retro.TextFont; FlatStyle=FlatStyle.Flat; FlatAppearance.BorderSize=0;
        UseVisualStyleBackColor=false; Cursor=Cursors.Hand;
    }
    protected override void OnMouseDown(MouseEventArgs e) { pressed=e.Button==MouseButtons.Left; Invalidate(); base.OnMouseDown(e); }
    protected override void OnMouseUp(MouseEventArgs e) { pressed=false; Invalidate(); base.OnMouseUp(e); }
    protected override void OnMouseLeave(EventArgs e) { pressed=false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnPaint(PaintEventArgs e)
    {
        if(ClientSize.Width<=0||ClientSize.Height<=0)return;
        e.Graphics.Clear(Selected?Color.FromArgb(218,218,218):BackColor);
        if(Width<6||Height<6)return;
        var r=ClientRectangle;
        if (Primary) { using var pen=new Pen(Retro.Navy); e.Graphics.DrawRectangle(pen,0,0,Width-1,Height-1); r.Inflate(-1,-1); }
        Retro.Edge(e.Graphics,r,pressed||Selected);
        var text=r; text.Inflate(-4,-2); if(pressed)text.Offset(1,1);
        if(text.Width>0&&text.Height>0)TextRenderer.DrawText(e.Graphics,Text,Font,text,Enabled?ForeColor:Retro.Shadow,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine);
        if (Focused&&ShowFocusCues) { var focus=r; focus.Inflate(-5,-5);if(focus.Width>0&&focus.Height>0)ControlPaint.DrawFocusRectangle(e.Graphics,focus); }
    }
}

internal sealed class RetroGroup : Panel
{
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)] public string Title { get; init; } = "";
    public RetroGroup() { DoubleBuffered=true; BackColor=Retro.Face; }
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if(Width<3||Height<12)return;
        using var grey=new Pen(Retro.Shadow); using var white=new Pen(Color.White);
        e.Graphics.DrawRectangle(grey,0,8,Width-2,Height-10); e.Graphics.DrawRectangle(white,1,9,Width-2,Height-10);
        var width=TextRenderer.MeasureText(Title,Font).Width+4;
        using var face=new SolidBrush(BackColor); e.Graphics.FillRectangle(face,10,0,width,19);
        TextRenderer.DrawText(e.Graphics,Title,Font,new Point(12,0),Retro.Ink);
    }
}

internal sealed class PreviewBox : Control
{
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)] public Bitmap? Image { get; set; }
    [DefaultValue(0)] public int BackgroundStyle { get; set; }
    public PreviewBox() { DoubleBuffered=true; BackColor=Color.White; AllowDrop=true; }
    protected override void OnPaint(PaintEventArgs e)
    {
        if(Width<5||Height<5)return;
        var g=e.Graphics; var inner=ClientRectangle; inner.Inflate(-2,-2);
        g.SetClip(inner);
        if(BackgroundStyle==0)
        {
            const int size=12;
            using var a=new SolidBrush(Color.White); using var b=new SolidBrush(Color.FromArgb(218,218,218));
            for(var y=0;y<Height;y+=size)for(var x=0;x<Width;x+=size)g.FillRectangle((x/size+y/size)%2==0?a:b,x,y,size,size);
        }
        else g.Clear(BackgroundStyle==1?Color.FromArgb(39,43,53):Color.White);
        if(Image!=null&&Width>20&&Height>20)
        {
            var scale=Math.Min((Width-20)/(double)Image.Width,(Height-20)/(double)Image.Height);
            var w=(int)Math.Round(Image.Width*scale); var h=(int)Math.Round(Image.Height*scale);
            g.InterpolationMode=InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode=PixelOffsetMode.HighQuality;
            g.DrawImage(Image,new Rectangle((Width-w)/2,(Height-h)/2,w,h),0,0,Image.Width,Image.Height,GraphicsUnit.Pixel);
        }
        else if(Image==null)
        {
            var color=BackgroundStyle==1?Color.Silver:Color.FromArgb(100,100,100);
            TextRenderer.DrawText(g,"将 PNG 拖到这里\n或点击“选择图片”",Font,inner,color,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.WordBreak);
        }
        g.ResetClip(); Retro.Edge(g,ClientRectangle,true);
    }
}

internal sealed class RetroProgress : Control
{
    private readonly System.Windows.Forms.Timer timer = new() { Interval=100 };
    private int position;
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)] public bool Active { get => timer.Enabled; set { timer.Enabled=value; position=0; Invalidate(); } }
    public RetroProgress() { DoubleBuffered=true; BackColor=Color.White; timer.Tick+=(_,_)=>{position=(position+1)%28;Invalidate();}; }
    protected override void OnPaint(PaintEventArgs e)
    {
        if(Width<=0||Height<=0)return;
        e.Graphics.Clear(Color.White); Retro.Edge(e.Graphics,ClientRectangle,true);
        if(!Active||Width<12||Height<10)return;
        using var brush=new SolidBrush(Retro.Navy);
        for(var i=0;i<6;i++) { var x=4+(position+i)%28*(Width-8)/28; e.Graphics.FillRectangle(brush,x,4,Math.Max(3,(Width-8)/28-2),Height-8); }
    }
    protected override void Dispose(bool disposing) { if(disposing)timer.Dispose();base.Dispose(disposing); }
}

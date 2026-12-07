using System.Drawing.Imaging;

namespace QQTransparentAvatar;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        if(args.Length>=2&&args[0]=="--paint-test")Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        if(args.Length>=2&&args[0]=="--paint-test")return PaintRegression.Run(args[1]);
        if(args.Length>=2&&args[0]=="--check-connection")
        {
            var settings=AppSettings.Load();
            try
            {
                var result=BackendClient.Run("connect",settings,settings.Uin,null,_=>{}).GetAwaiter().GetResult();
                File.WriteAllText(args[1],System.Text.Json.JsonSerializer.Serialize(new{ok=true,result}));
                return 0;
            }
            catch(Exception ex){File.WriteAllText(args[1],System.Text.Json.JsonSerializer.Serialize(new{ok=false,error=ex.Message}));return 1;}
        }
        if(args.Length>=3&&args[0]=="--inspect")
        {
            try
            {
                using var item=ImageInspection.Open(args[1]);
                File.WriteAllText(args[2],System.Text.Json.JsonSerializer.Serialize(new{item.Width,item.Height,item.TransparentPixels,item.PixelHash}));
                return 0;
            }
            catch(Exception ex){File.WriteAllText(args[2],ex.ToString());return 1;}
        }
        if(args.Length>=2&&args[0]=="--render")
        {
            var settings=AppSettings.Load();
            if(args.Length>=3)settings.LastImage=Path.GetFullPath(args[2]);
            using var form=new MainForm(settings,previewMode:true);
            form.Show();Application.DoEvents();
            using var bitmap=new Bitmap(form.Width,form.Height);
            form.DrawToBitmap(bitmap,new Rectangle(0,0,form.Width,form.Height));
            bitmap.Save(Path.GetFullPath(args[1]),ImageFormat.Png);
            form.Close();return 0;
        }
        Application.Run(new MainForm(AppSettings.Load()));
        return 0;
    }
}

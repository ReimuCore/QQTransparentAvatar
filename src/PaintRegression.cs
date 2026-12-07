using System.Reflection;
using System.Text.Json;

namespace QQTransparentAvatar;

internal static class PaintRegression
{
    public static int Run(string output)
    {
        var failures=new List<object>();
        var checks=0;
        ThreadExceptionEventHandler threadError=(_,e)=>failures.Add(new{control="Windows paint callback",error=e.Exception.Message});
        Application.ThreadException+=threadError;
        using var canvas=new Bitmap(320,320);
        using var graphics=Graphics.FromImage(canvas);
        using var window=new ProbeWindow();
        using var button=new ClassicButton {Text="测试",Primary=true};
        using var group=new RetroGroup {Title="测试分组"};
        using var icon=new Bitmap(16,16);
        using var preview=new PreviewBox {Image=icon};
        using var progress=new RetroProgress {Active=true};
        Control[] controls=[window.Header,button,group,preview,progress];
        Size[] sizes=[new(0,0),new(0,27),new(27,0),new(1,1),new(3,3),new(5,7),new(20,20),new(120,27)];
        foreach(var control in controls)
        foreach(var size in sizes)
        foreach(var methodName in new[]{"OnPaintBackground","OnPaint"})
        {
            checks++;
            var state=graphics.Save();
            try
            {
                control.Size=size;
                var method=control.GetType().GetMethod(methodName,BindingFlags.Instance|BindingFlags.NonPublic)!;
                using var paint=new PaintEventArgs(graphics,new Rectangle(Point.Empty,size));
                method.Invoke(control,[paint]);
            }
            catch(Exception ex)
            {
                var error=ex is TargetInvocationException {InnerException:not null} inner?inner.InnerException:ex;
                failures.Add(new{control=control.GetType().Name,size=$"{size.Width}x{size.Height}",method=methodName,error=error!.Message});
            }
            finally{graphics.Restore(state);}
        }
        var settings=new AppSettings {LastImage="",ConfigPath="",NodePath=""};
        using var main=new MainForm(settings,previewMode:true);
        using var dialog=new SettingsForm(settings);
        foreach(var form in new Form[]{main,dialog})
        {
            try
            {
                form.Show();Application.DoEvents();
                for(var i=0;i<4;i++)
                {
                    checks++;
                    form.WindowState=FormWindowState.Minimized;Application.DoEvents();
                    form.WindowState=FormWindowState.Normal;Application.DoEvents();
                    using var image=new Bitmap(form.Width,form.Height);
                    form.DrawToBitmap(image,new Rectangle(0,0,form.Width,form.Height));
                }
                foreach(var scale in new[]{1.25F,0.8F})
                {
                    checks++;
                    form.Scale(new SizeF(scale,scale));Application.DoEvents();
                    using var image=new Bitmap(form.Width,form.Height);
                    form.DrawToBitmap(image,new Rectangle(0,0,form.Width,form.Height));
                }
                form.Close();
            }
            catch(Exception ex){failures.Add(new{control=form.GetType().Name,error=ex.Message});}
        }
        File.WriteAllText(output,JsonSerializer.Serialize(new{checks,passed=failures.Count==0,failures},new JsonSerializerOptions{WriteIndented=true}));
        Application.ThreadException-=threadError;
        return failures.Count==0?0:1;
    }
    private sealed class ProbeWindow() : RetroWindow("绘制测试",new Size(320,240))
    {
        public Control Header=>TitleBar;
    }
}

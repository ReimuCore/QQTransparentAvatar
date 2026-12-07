using System.Diagnostics;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace QQTransparentAvatar;

internal sealed class MainForm : RetroWindow
{
    private readonly AppSettings settings;
    private readonly bool previewMode;
    private readonly TextBox accountBox;
    private readonly TextBox fileBox;
    private readonly Label connectionLabel;
    private readonly Label dimensionsLabel;
    private readonly Label sizeLabel;
    private readonly Label alphaLabel;
    private readonly Label operationLabel;
    private readonly Label statusLabel;
    private readonly TextBox logBox;
    private readonly PreviewBox preview;
    private readonly ClassicButton connectButton, startButton, settingsButton, browseButton, uploadButton;
    private readonly RetroProgress progress;
    private ImageInspection? image;
    private string imagePath = "";
    private string detectedUin = "";
    private bool connected, busy;
    private readonly ToolTip tips = new();

    public MainForm(AppSettings settings, bool previewMode=false) : base("QQ 透明头像上传工具", new Size(800,620))
    {
        this.settings=settings; this.previewMode=previewMode;
        var accountGroup=new RetroGroup { Title="登录账号",Bounds=new Rectangle(16,44,768,101) };
        accountGroup.Controls.Add(LabelAt("目标 QQ",16,29,68,24));
        accountBox=new TextBox { Text=settings.Uin,Bounds=new Rectangle(86,26,145,27),MaxLength=12,BorderStyle=BorderStyle.Fixed3D };
        connectButton=ButtonAt("检测登录",245,24,103,31);
        startButton=ButtonAt("启动 NapCat",360,24,112,31);
        settingsButton=ButtonAt("设置…",652,24,96,31);
        connectionLabel=LabelAt("尚未检测  ·  请在 NapCat 登录相同的 QQ 号",16,63,729,24);
        connectionLabel.ForeColor=Color.FromArgb(90,90,90);
        accountGroup.Controls.AddRange([accountBox,connectButton,startButton,settingsButton,connectionLabel]);

        var imageGroup=new RetroGroup { Title="头像图片",Bounds=new Rectangle(16,155,768,286) };
        preview=new PreviewBox { Bounds=new Rectangle(16,28,238,238) };
        fileBox=new TextBox { Bounds=new Rectangle(277,31,349,27),ReadOnly=true,BackColor=Color.White,BorderStyle=BorderStyle.Fixed3D };
        browseButton=ButtonAt("选择图片…",638,29,110,31);
        var hint=LabelAt("也可以直接拖入一张带透明背景的 PNG。",277,67,469,23);
        hint.ForeColor=Color.FromArgb(90,90,90);
        var details=new Panel { Bounds=new Rectangle(278,101,470,95),BackColor=Color.FromArgb(211,211,211) };
        details.Paint+=(_,e)=>Retro.Edge(e.Graphics,details.ClientRectangle,true);
        dimensionsLabel=LabelAt("尺寸：—",14,11,440,21);
        sizeLabel=LabelAt("文件大小：—",14,36,440,21);
        alphaLabel=LabelAt("透明区域：等待选择图片",14,61,440,23);
        details.Controls.AddRange([dimensionsLabel,sizeLabel,alphaLabel]);
        imageGroup.Controls.Add(LabelAt("预览底色",278,214,82,26));
        var backgrounds=new List<ClassicButton>();
        foreach(var item in new[]{("棋盘格",0),("深色",1),("浅色",2)})
        {
            var button=ButtonAt(item.Item1,362+item.Item2*87,212,77,29);
            button.Selected=item.Item2==0;
            var style=item.Item2;
            button.Click+=(_,_)=>{preview.BackgroundStyle=style;preview.Invalidate();foreach(var other in backgrounds){other.Selected=other==button;other.Invalidate();}};
            backgrounds.Add(button);imageGroup.Controls.Add(button);
        }
        imageGroup.Controls.AddRange([preview,fileBox,browseButton,hint,details]);
        uploadButton=ButtonAt("上传透明头像",16,456,186,40);
        uploadButton.Primary=true;uploadButton.Enabled=false;uploadButton.Font=new Font(Font,FontStyle.Bold);
        var backupButton=ButtonAt("查看备份",216,461,111,31);
        progress=new RetroProgress { Bounds=new Rectangle(348,460,436,18) };
        operationLabel=LabelAt("选择图片并检测账号后，即可上传。",348,479,435,23);
        operationLabel.ForeColor=Color.FromArgb(85,85,85);operationLabel.Font=new Font(Font.FontFamily,8.5F);
        logBox=new TextBox { Bounds=new Rectangle(16,515,768,65),Multiline=true,ReadOnly=true,ScrollBars=ScrollBars.Vertical,BorderStyle=BorderStyle.Fixed3D,BackColor=Color.White,Font=new Font("Microsoft YaHei UI",8.5F) };
        var status=new Panel { Bounds=new Rectangle(3,594,794,23),Anchor=AnchorStyles.Left|AnchorStyles.Right|AnchorStyles.Bottom };
        status.Paint+=(_,e)=>Retro.Edge(e.Graphics,status.ClientRectangle,true);
        statusLabel=LabelAt("就绪",8,2,610,19);
        var version=LabelAt("LOCAL  /  v1.0.3",635,2,149,19);version.TextAlign=ContentAlignment.MiddleRight;
        status.Controls.AddRange([statusLabel,version]);
        Controls.AddRange([accountGroup,imageGroup,uploadButton,backupButton,progress,operationLabel,logBox,status]);
        AcceptButton=uploadButton;
        connectButton.Click+=async(_,_)=>await ConnectAsync();
        browseButton.Click+=(_,_)=>BrowseImage();
        uploadButton.Click+=async(_,_)=>await UploadAsync();
        startButton.Click+=(_,_)=>StartNapCat();
        settingsButton.Click+=(_,_)=>OpenSettings();
        backupButton.Click+=(_,_)=>OpenBackups();
        accountBox.TextChanged+=(_,_)=>{connected=false;detectedUin="";connectionLabel.Text="账号已变更，请重新检测登录。";connectionLabel.ForeColor=Color.FromArgb(90,90,90);UpdateButtons();};
        AllowDrop=true;DragEnter+=OnDragEnter;DragDrop+=OnDragDrop;
        preview.DragEnter+=OnDragEnter;preview.DragDrop+=OnDragDrop;
        tips.SetToolTip(uploadButton,"核对账号后上传一次，并自动备份当前头像。");
        tips.SetToolTip(startButton,"启动已安装的 NapCat，并指定上面填写的 QQ 号。");
        if(File.Exists(settings.LastImage))LoadImage(settings.LastImage,false);
        AppendLog("请选择 PNG 图片；程序会检查实际透明像素。");
        if(previewMode)
        {
            accountBox.Text=string.IsNullOrWhiteSpace(settings.Uin)?"123456789":settings.Uin;
            connectionLabel.Text=$"示例预览  ·  QQ {accountBox.Text}";connectionLabel.ForeColor=Color.FromArgb(0,100,0);
            connected=true;detectedUin=accountBox.Text;UpdateButtons();
        }
        Shown+=async(_,_)=>{if(!previewMode&&File.Exists(settings.ConfigPath)&&File.Exists(settings.NodePath))await ConnectAsync();};
        FormClosing+=(_,e)=>
        {
            if(busy)
            {
                e.Cancel=true;
                statusLabel.Text="操作进行中，请等待本次操作结束后关闭窗口。";
            }
            else if(!previewMode)SaveSettings();
        };
    }

    private static Label LabelAt(string text,int x,int y,int width,int height)=>new(){Text=text,Bounds=new Rectangle(x,y,width,height),AutoSize=false,TextAlign=ContentAlignment.MiddleLeft,BackColor=Color.Transparent};
    private static ClassicButton ButtonAt(string text,int x,int y,int width,int height)=>new(){Text=text,Bounds=new Rectangle(x,y,width,height)};
    private string Target()
    {
        var target=accountBox.Text.Trim();
        if(!Regex.IsMatch(target,@"^\d{5,12}$"))throw new ArgumentException("请填写完整的 QQ 号。");
        return target;
    }
    private void BrowseImage()
    {
        using var picker=new OpenFileDialog { Title="选择透明 PNG 头像",Filter="PNG 图片 (*.png)|*.png",CheckFileExists=true };
        if(File.Exists(imagePath))picker.InitialDirectory=Path.GetDirectoryName(imagePath);
        if(picker.ShowDialog(this)==DialogResult.OK)LoadImage(picker.FileName);
    }
    private void OnDragEnter(object? sender,DragEventArgs e)
    {
        if(!busy&&e.Data?.GetDataPresent(DataFormats.FileDrop)==true)e.Effect=DragDropEffects.Copy;
    }
    private void OnDragDrop(object? sender,DragEventArgs e)
    {
        if(!busy&&e.Data?.GetData(DataFormats.FileDrop) is string[] {Length:>0} files)LoadImage(files[0]);
    }
    private void LoadImage(string file,bool report=true)
    {
        try
        {
            var next=ImageInspection.Open(file);
            var previous=image;image=next;preview.Image=next.Bitmap;imagePath=Path.GetFullPath(file);previous?.Dispose();
            fileBox.Text=Path.GetFileName(file);tips.SetToolTip(fileBox,imagePath);
            dimensionsLabel.Text=$"尺寸：{next.Width} × {next.Height} 像素";
            sizeLabel.Text=$"文件大小：{next.Bytes/1024.0:N1} KB";
            alphaLabel.Text=$"透明区域：{next.TransparentPercent:N1}%  ·  已检测到透明像素";
            alphaLabel.ForeColor=Color.FromArgb(0,100,0);
            preview.Invalidate();settings.LastImage=imagePath;
            statusLabel.Text="图片检查通过";
            if(report)AppendLog($"已选择 {Path.GetFileName(file)}，实际透明像素 {next.TransparentPixels:N0} 个。");
            UpdateButtons();
        }
        catch(Exception ex) { AppendLog("图片加载失败："+ex.Message);if(report)ShowError(ex.Message); }
    }
    private void UpdateButtons()
    {
        uploadButton.Enabled=!busy&&connected&&image!=null;
        connectButton.Enabled=startButton.Enabled=settingsButton.Enabled=browseButton.Enabled=accountBox.Enabled=!busy;
    }
    private void SetBusy(bool value,string message)
    {
        busy=value;progress.Active=value;UseWaitCursor=value;
        statusLabel.ForeColor=Retro.Ink;
        operationLabel.Text=message;statusLabel.Text=message;UpdateButtons();
    }
    private void AppendLog(string message)
    {
        if(IsDisposed)return;
        if(InvokeRequired){if(IsHandleCreated)BeginInvoke(()=>AppendLog(message));return;}
        if(logBox.Lines.Length>160)logBox.Clear();
        logBox.AppendText($"{DateTime.Now:HH:mm:ss}  {message}{Environment.NewLine}");
        logBox.SelectionStart=logBox.TextLength;logBox.ScrollToCaret();
        if(busy){operationLabel.Text=message;statusLabel.Text=message;}
    }
    private async Task ConnectAsync()
    {
        if(busy)return;
        try
        {
            var target=Target();connected=false;
            SetBusy(true,"正在检测登录账号…");
            var result=await BackendClient.Run("connect",settings,target,null,AppendLog);
            var account=result.GetProperty("account");
            detectedUin=account.GetProperty("uin").GetString()??"";
            var online=account.GetProperty("online").GetBoolean();
            var matches=account.GetProperty("matches").GetBoolean();
            connected=online&&matches;
            var nickname=(account.GetProperty("nickname").GetString()??"").Trim();
            var display=string.IsNullOrWhiteSpace(nickname)?detectedUin:$"{nickname}（{detectedUin}）";
            connectionLabel.Text=connected?$"已就绪  ·  当前登录 {display}":!online?$"账号 {detectedUin} 当前未在线，请先在 NapCat 完成登录。":$"当前登录 {display}，与填写的账号不一致。";
            connectionLabel.ForeColor=connected?Color.FromArgb(0,100,0):Color.FromArgb(145,45,0);
            AppendLog(connected?$"账号 {target} 在线，核对通过。":connectionLabel.Text);
            SetBusy(false,connected?"账号核对通过，可以上传。":"请先登录正确的账号，再点击“检测登录”。");
            SaveSettings();
        }
        catch(Exception ex)
        {
            connected=false;connectionLabel.Text=ex.Message;connectionLabel.ForeColor=Color.FromArgb(145,45,0);
            SetBusy(false,"尚未连接到目标账号");AppendLog(ex.Message);
        }
    }
    private async Task UploadAsync()
    {
        if(busy||!connected||image==null)return;
        try
        {
            var target=Target();
            if(target!=detectedUin)throw new ArgumentException("请先重新检测登录账号。");
            // Check the current file again, rather than trusting the earlier preview.
            using(var current=ImageInspection.Open(imagePath))
                if(current.PixelHash!=image.PixelHash)throw new ArgumentException("图片文件已发生变化，请重新选择后再上传。");
            SetBusy(true,"正在准备上传…");
            var result=await BackendClient.Run("upload",settings,target,imagePath,AppendLog);
            var verified=false;
            if(result.TryGetProperty("after",out var after))
            {
                foreach(var size in new[]{"100","640"})
                {
                    if(!after.TryGetProperty(size,out var item)||!item.TryGetProperty("file",out var file))continue;
                    try
                    {
                        using var actual=ImageInspection.Open(file.GetString()!,false);
                        var changed=item.TryGetProperty("changed",out var change)&&change.ValueKind==JsonValueKind.True;
                        if(actual.TransparentPixels>0&&(changed||actual.PixelHash==image.PixelHash))verified=true;
                        AppendLog($"QQ 返回 {size}px 头像：{actual.TransparentPixels:N0} 个透明或半透明像素。");
                    }
                    catch{AppendLog($"{size}px 头像暂时无法完成像素检查。");}
                }
            }
            SetBusy(false,verified?"设置成功，透明背景已保留。":"上传成功，透明效果暂待确认。");
            statusLabel.ForeColor=verified?Color.FromArgb(0,100,0):Color.FromArgb(145,90,0);
            AppendLog(verified?"完成。旧头像与本次结果已保存到备份文件夹。":"QQ 可能尚在更新头像缓存，请检查实际显示；程序不会自动重复上传。");
            SaveSettings();
        }
        catch(Exception ex)
        {
            var uncertain=ex is BackendException {Uncertain:true};
            SetBusy(false,uncertain?"上传状态未确认，请先检查 QQ 中的头像。":"本次操作未完成");
            AppendLog(ex.Message);
            if(uncertain)AppendLog("已停止本次请求，请先检查实际头像，再决定是否重新上传。");
            else ShowError(ex.Message);
        }
    }
    private void StartNapCat()
    {
        try
        {
            var target=Target();
            if(connected){AppendLog("目标账号已经在线，可以直接上传。");return;}
            if(!string.IsNullOrEmpty(detectedUin)&&detectedUin!=target)
                throw new ArgumentException("NapCat 当前登录了其他账号。请先关闭该次 NapCat，再点击启动。");
            var launcher=Path.Combine(settings.NapCatRoot,"NapCatWinBootMain.exe");
            if(!File.Exists(launcher))throw new FileNotFoundException("没有找到 NapCat 启动器。请在“设置”中选择包含 NapCatWinBootMain.exe 的目录。");
            var start=new ProcessStartInfo(launcher){UseShellExecute=true,WorkingDirectory=settings.NapCatRoot};
            start.ArgumentList.Add(target);Process.Start(start);
            AppendLog($"已指定 QQ {target} 启动 NapCat。请完成登录，再点击“检测登录”。");
            statusLabel.Text="等待在 NapCat 中完成登录";SaveSettings();
        }
        catch(Exception ex){ShowError(ex.Message);}
    }
    private void OpenSettings()
    {
        using var dialog=new SettingsForm(settings);
        if(dialog.ShowDialog(this)!=DialogResult.OK)return;
        connected=false;detectedUin="";connectionLabel.Text="设置已更新，请重新检测登录。";connectionLabel.ForeColor=Color.FromArgb(90,90,90);
        SaveSettings();UpdateButtons();AppendLog("NapCat 连接设置已更新。");
    }
    private void OpenBackups()
    {
        try{Directory.CreateDirectory(AppSettings.ResultsDirectory);Process.Start(new ProcessStartInfo("explorer.exe"){Arguments=$"\"{AppSettings.ResultsDirectory}\"",UseShellExecute=true});}
        catch(Exception ex){ShowError(ex.Message);}
    }
    private void SaveSettings()
    {
        if(previewMode)return;
        try{settings.Uin=accountBox.Text.Trim();settings.Save();}catch{AppendLog("当前目录无法保存设置，其他功能仍可继续使用。");}
    }
    private void ShowError(string message)=>MessageBox.Show(this,message,"QQ 透明头像上传工具",MessageBoxButtons.OK,MessageBoxIcon.Information);
    protected override void Dispose(bool disposing)
    {
        if(disposing){image?.Dispose();tips.Dispose();}
        base.Dispose(disposing);
    }
}

internal sealed class SettingsForm : RetroWindow
{
    public SettingsForm(AppSettings settings) : base("连接设置",new Size(640,312),false)
    {
        ShowInTaskbar=false;StartPosition=FormStartPosition.CenterParent;
        var root=Field("NapCat 安装目录",49,settings.NapCatRoot);
        var config=Field("管理配置 webui.json",111,settings.ConfigPath);
        var node=Field("Node.js 程序",173,settings.NodePath);
        var rootBrowse=BrowseButton(65);
        rootBrowse.Click+=(_,_)=>
        {
            using var picker=new FolderBrowserDialog{Description="选择包含 NapCatWinBootMain.exe 的安装目录",UseDescriptionForTitle=true};
            if(Directory.Exists(root.Text))picker.SelectedPath=root.Text;
            if(picker.ShowDialog(this)==DialogResult.OK){root.Text=picker.SelectedPath;config.Text=AppSettings.FindConfig(root.Text);}
        };
        var configBrowse=BrowseButton(127);
        configBrowse.Click+=(_,_)=>{using var picker=new OpenFileDialog{Filter="NapCat 管理配置 (webui.json)|webui.json|JSON 文件 (*.json)|*.json"};if(picker.ShowDialog(this)==DialogResult.OK)config.Text=picker.FileName;};
        var nodeBrowse=BrowseButton(189);
        nodeBrowse.Click+=(_,_)=>{using var picker=new OpenFileDialog{Filter="Node.js (node.exe)|node.exe"};if(picker.ShowDialog(this)==DialogResult.OK)node.Text=picker.FileName;};
        var save=new ClassicButton{Text="确定",Bounds=new Rectangle(428,259,88,31),Primary=true};
        var cancel=new ClassicButton{Text="取消",Bounds=new Rectangle(528,259,88,31)};
        save.Click+=(_,_)=>
        {
            if(!File.Exists(config.Text)||!File.Exists(node.Text))
            {MessageBox.Show(this,"请确认管理配置与 Node.js 程序路径有效。","连接设置",MessageBoxButtons.OK,MessageBoxIcon.Information);return;}
            settings.NapCatRoot=root.Text.Trim();settings.ConfigPath=config.Text.Trim();settings.NodePath=node.Text.Trim();DialogResult=DialogResult.OK;Close();
        };
        cancel.Click+=(_,_)=>{DialogResult=DialogResult.Cancel;Close();};
        Controls.AddRange([rootBrowse,configBrowse,nodeBrowse,save,cancel]);AcceptButton=save;CancelButton=cancel;
    }
    private TextBox Field(string label,int y,string value)
    {
        Controls.Add(new Label{Text=label,Bounds=new Rectangle(22,y,590,21)});
        var field=new TextBox{Text=value,Bounds=new Rectangle(24,y+23,500,27),BorderStyle=BorderStyle.Fixed3D};Controls.Add(field);return field;
    }
    private static ClassicButton BrowseButton(int y)=>new(){Text="浏览…",Bounds=new Rectangle(536,y+5,80,29)};
}

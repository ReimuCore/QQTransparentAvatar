using System.Drawing.Imaging;
using System.Security.Cryptography;

namespace QQTransparentAvatar;

internal sealed class ImageInspection : IDisposable
{
    public Bitmap Bitmap { get; }
    public long Bytes { get; }
    public int Width => Bitmap.Width;
    public int Height => Bitmap.Height;
    public long ClearPixels { get; }
    public long PartialPixels { get; }
    public long TransparentPixels => ClearPixels + PartialPixels;
    public double TransparentPercent => 100.0 * TransparentPixels / (Width * (long)Height);
    public string PixelHash { get; }

    private unsafe ImageInspection(Bitmap bitmap, long bytes)
    {
        Bitmap = bitmap; Bytes = bytes;
        var bits = bitmap.LockBits(new Rectangle(0,0,Width,Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        try
        {
            using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            long clear = 0, partial = 0;
            for (var y = 0; y < Height; y++)
            {
                var row = new ReadOnlySpan<byte>((byte*)bits.Scan0 + y * bits.Stride, Width * 4);
                hash.AppendData(row);
                for (var i = 3; i < row.Length; i += 4)
                {
                    if (row[i] == 0) clear++;
                    else if (row[i] < 255) partial++;
                }
            }
            ClearPixels = clear; PartialPixels = partial; PixelHash = Convert.ToHexString(hash.GetHashAndReset());
        }
        finally { bitmap.UnlockBits(bits); }
    }
    public static ImageInspection Open(string file, bool requireTransparentPng = true)
    {
        var length = new FileInfo(file).Length;
        if (length > 20 * 1024 * 1024) throw new ArgumentException("图片不能超过 20 MB。");
        using var stream = File.OpenRead(file);
        Span<byte> signature = stackalloc byte[8];
        var read = stream.Read(signature);
        ReadOnlySpan<byte> png = [137,80,78,71,13,10,26,10];
        if (requireTransparentPng && (read != 8 || !signature.SequenceEqual(png))) throw new ArgumentException("请选择 PNG 图片，修改文件扩展名不能获得透明背景。");
        stream.Position = 0;
        using var source = Image.FromStream(stream, useEmbeddedColorManagement:false, validateImageData:true);
        if (source.Width is < 1 or > 4096 || source.Height is < 1 or > 4096) throw new ArgumentException("图片边长不能超过 4096 像素。");
        if (requireTransparentPng && source.Width != source.Height) throw new ArgumentException("请先把图片裁成正方形，再用它设置头像。");
        var bitmap = ((Bitmap)source).Clone(new Rectangle(0,0,source.Width,source.Height),PixelFormat.Format32bppArgb);
        ImageInspection inspection;
        try { inspection = new ImageInspection(bitmap,length); }
        catch { bitmap.Dispose(); throw; }
        if (requireTransparentPng && inspection.TransparentPixels == 0)
        {
            inspection.Dispose(); throw new ArgumentException("这张图片没有实际透明的像素。请先导出带透明背景的 PNG。");
        }
        return inspection;
    }
    public void Dispose() => Bitmap.Dispose();
}

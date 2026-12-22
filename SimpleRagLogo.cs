using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace MapleBar;

internal static class SimpleRagLogo
{
    const int Size=120, Stride=Size*4;
    static readonly byte[] master=ReadMaster();
    static readonly Dictionary<Color,BitmapSource> cache=[];

    static byte[] ReadMaster()
    {
        using var png=typeof(SimpleRagLogo).Assembly.GetManifestResourceStream("MapleBar.SimpleRagMaster.png")
            ??throw new InvalidOperationException("Missing embedded SimpleRAG logo.");
        var image=new BitmapImage();
        image.BeginInit();
        image.CacheOption=BitmapCacheOption.OnLoad;
        image.StreamSource=png;
        // Fit the mark inside the master's transparent padding at up to 400% DPI.
        image.SourceRect=new Int32Rect(216,178,868,868);
        image.DecodePixelWidth=Size;
        image.EndInit();
        var pixels=new byte[Size*Stride];
        new FormatConvertedBitmap(image,PixelFormats.Bgra32,null,0).CopyPixels(pixels,Stride,0);
        return pixels;
    }

    internal static Image Icon(Paint paint)
    {
        var logo=new Image{Source=For(((SolidColorBrush)paint.PrimaryFill).Color),
            Width=30,Height=30,Stretch=Stretch.Uniform,IsHitTestVisible=false};
        RenderOptions.SetBitmapScalingMode(logo,BitmapScalingMode.HighQuality);
        return logo;
    }

    static BitmapSource For(Color accent)
    {
        if(cache.TryGetValue(accent,out var logo))return logo;
        var pixels=(byte[])master.Clone();
        for(int i=0;i<pixels.Length;i+=4){
            int b=pixels[i],g=pixels[i+1],r=pixels[i+2];
            // The metal is slightly cool too. Feather the glass mask above its blue cast.
            int cool=Math.Max(b,g)-r;
            if(cool<=18||pixels[i+3]==0)continue;
            double mask=Math.Min(1,(cool-18)/22d);
            double tone=(r+g+2*b)/(4d*255);
            byte Shade(int original,byte channel){
                // Shade through the accent to white. Keep detail even for a pure white accent.
                double mid=accent==Colors.White?190:channel;
                double tint=tone<.5?mid*2*tone:mid+(255-mid)*(2*tone-1);
                return (byte)Math.Round(original+mask*(tint-original));
            }
            pixels[i]=Shade(b,accent.B);
            pixels[i+1]=Shade(g,accent.G);
            pixels[i+2]=Shade(r,accent.R);
        }
        logo=BitmapSource.Create(Size,Size,96,96,PixelFormats.Bgra32,null,pixels,Stride);
        logo.Freeze();
        return cache[accent]=logo;
    }
}

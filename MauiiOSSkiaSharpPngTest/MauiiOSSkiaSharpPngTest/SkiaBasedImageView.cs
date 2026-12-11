#define USE_GPU

using System.Diagnostics;
using SkiaSharp;
using SkiaSharp.Views.Maui;
using SkiaSharp.Views.Maui.Controls;

namespace MauiiOSSkiaSharpPngTest;

#if USE_GPU
public class SkiaBasedImageView : SKGLView
#else
public class SkiaBasedImageView : SKCanvasView
#endif
{    
    public static readonly BindableProperty SourceProperty = BindableProperty.Create(
        nameof(Source),
        typeof(string),
        typeof(SkiaBasedImageView),
        string.Empty);

    public string Source
    {
        get => (string)GetValue(SourceProperty);
        set => SetValue(SourceProperty, value);
    }
    
    SKBitmap? _skBitmap = null;

    public long SourceLength { get; private set; } = -1;

    public SkiaBasedImageView()
    {
        
    }

    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        if (propertyName == SourceProperty.PropertyName)
        {
            if (string.IsNullOrWhiteSpace(Source))
            {
                _skBitmap = null;
                InvalidateSurface();
            }
            else
            {
                Task.Run(async () =>
                {
                    try
                    {
                        Console.WriteLine($"Loading: {Source}");
                        using (var stream = await FileSystem.OpenAppPackageFileAsync(Source))
                        {
                            using (var memoryStream = new MemoryStream())
                            {
                                await stream.CopyToAsync(memoryStream);

                                SourceLength = memoryStream.Length;
                                Console.WriteLine($"{Source}: source length - {SourceLength}");

                                memoryStream.Position = 0;

                                using (var codecMemoryStream = new MemoryStream((int)memoryStream.Length))
                                {
                                    await memoryStream.CopyToAsync(codecMemoryStream);
                                    codecMemoryStream.Position = 0;
                                    memoryStream.Position = 0;
                                    
                                    using (var codec = SKCodec.Create(codecMemoryStream))
                                    {
                                        var codecDetails = (codec is null  ? "Could not create codec" : $"Decode result: {codec.GetPixels(out _)}");
                                        Console.WriteLine($"{Source}: codec details - {codecDetails}");
                                    }
                                }
                                
                                _skBitmap = SKBitmap.Decode(memoryStream);

                                Console.WriteLine($"{Source}: dimensions - {_skBitmap.Width} x {_skBitmap.Height}");

                                InvalidateSurface();
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        Debugger.Break();
                    }
                });
            }
        }
    }

#if USE_GPU
    protected override void OnPaintSurface(SKPaintGLSurfaceEventArgs e)
#else
    protected override void OnPaintSurface(SKPaintSurfaceEventArgs e)
#endif
    {
        base.OnPaintSurface(e);
        
        var canvas = e.Surface.Canvas;
        canvas.Clear(BackgroundColor.ToSKColor());

        if (_skBitmap is not null)
        {
            canvas.DrawBitmap(_skBitmap, e.Info.Rect, SKSamplingOptions.Default);

            var skPaint = new SKPaint()
            {
                Color = SKColors.Black,
                IsAntialias = true,
            };
            
            
            var skFont = new SKFont()
            {
                Size = 24f * (float)DeviceDisplay.Current.MainDisplayInfo.Density,
            };
            
            canvas.DrawText($"{SourceLength} bytes", e.Info.Rect.MidY, skFont.Size, SKTextAlign.Center, skFont, skPaint);
        }
    }
}
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

// Change display name and artwork here. Keep the existing installation,
// settings, profile and restore identifiers stable across a future rename.
internal static class Branding {
    internal const string Name = "Ashbyte";
    internal const string Title = Name;
    internal const string Release = "1.4.0";
    internal const string Version = "Version " + Release;
    internal const string Author = "Asche";
    internal const string StorageId = "Ashbyte";
    internal static string Text(string value) {
        return value;
    }
    internal static readonly BitmapFrame AppIcon = LoadIcon();
    static BitmapFrame LoadIcon() {
        using (var stream = typeof(Branding).Assembly.GetManifestResourceStream("Ashbyte.ico")) {
            var decoder = new IconBitmapDecoder(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
            var frame = decoder.Frames[decoder.Frames.Count-1];
            frame.Freeze();
            return frame;
        }
    }
    static readonly BitmapImage Mark = Load();
    static BitmapImage Load() {
        var bitmap = new BitmapImage();
        using (var stream = typeof(Branding).Assembly.GetManifestResourceStream("Brand.png")) {
            if (stream == null) throw new InvalidOperationException("Logo missing");
            bitmap.BeginInit();
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.StreamSource = stream;
            bitmap.EndInit();
        }
        bitmap.Freeze();
        return bitmap;
    }
    internal static Border Logo(bool dark) {
        var image = new Image {Source=Mark, Stretch=Stretch.Uniform};
        RenderOptions.SetBitmapScalingMode(image,BitmapScalingMode.HighQuality);
        var artwork = new Grid {Height=108, Width=108.0*Mark.PixelWidth/Mark.PixelHeight};
        artwork.Children.Add(image);
        if(dark) {
            // Light foreground on the sidebar, retaining the original blue accent.
            var mask = new ImageBrush(Mark) {Stretch=Stretch.Fill};
            var ink = new LinearGradientBrush {StartPoint=new Point(0,0), EndPoint=new Point(1,0)};
            ink.GradientStops.Add(new GradientStop(Color.FromRgb(228,237,251),0.45));
            ink.GradientStops.Add(new GradientStop(Color.FromRgb(66,151,248),0.69));
            var overlay = new Grid {OpacityMask=mask};
            overlay.RowDefinitions.Add(new RowDefinition {Height=new GridLength(65,GridUnitType.Star)});
            overlay.RowDefinitions.Add(new RowDefinition {Height=new GridLength(35,GridUnitType.Star)});
            overlay.Children.Add(new Border {Background=ink});
            var word = new Border {Background=new SolidColorBrush(Color.FromRgb(231,239,250))};
            Grid.SetRow(word,1);
            overlay.Children.Add(word);
            artwork.Children.Add(overlay);
        }
        System.Windows.Automation.AutomationProperties.SetName(artwork,"Ashbyte");
        return new Border {Child=artwork,HorizontalAlignment=HorizontalAlignment.Center,
            Margin=new Thickness(0,0,0,17),Background=Brushes.Transparent};
    }
}

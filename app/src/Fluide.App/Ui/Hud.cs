using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Fluide.App.Ui;

/// <summary>Panneau aux coins coupés en haut à gauche et en bas à droite.</summary>
public class CoinCoupe : Decorator
{
    private static DependencyProperty Prop<T>(string nom, T defaut) => DependencyProperty.Register(nom, typeof(T), typeof(CoinCoupe), new FrameworkPropertyMetadata(defaut, FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.AffectsMeasure));
    public static readonly DependencyProperty FondProperty = Prop<Brush?>("Fond", null);
    public static readonly DependencyProperty BordProperty = Prop<Brush?>("Bord", null);
    public static readonly DependencyProperty CoupeProperty = Prop("Coupe", 12.0);
    public static readonly DependencyProperty MargeProperty = Prop("Marge", new Thickness());

    public Brush? Fond { get => (Brush?)GetValue(FondProperty); set => SetValue(FondProperty, value); }
    public Brush? Bord { get => (Brush?)GetValue(BordProperty); set => SetValue(BordProperty, value); }
    public double Coupe { get => (double)GetValue(CoupeProperty); set => SetValue(CoupeProperty, value); }
    public Thickness Marge { get => (Thickness)GetValue(MargeProperty); set => SetValue(MargeProperty, value); }

    protected override Size MeasureOverride(Size s)
    {
        double l = Marge.Left + Marge.Right, h = Marge.Top + Marge.Bottom;
        if (Child is null) return new(l, h);
        Child.Measure(new(Math.Max(0, s.Width - l), Math.Max(0, s.Height - h)));
        return new(Child.DesiredSize.Width + l, Child.DesiredSize.Height + h);
    }

    protected override Size ArrangeOverride(Size s)
    {
        Child?.Arrange(new(Marge.Left, Marge.Top, Math.Max(0, s.Width - Marge.Left - Marge.Right), Math.Max(0, s.Height - Marge.Top - Marge.Bottom)));
        return s;
    }

    protected override void OnRender(DrawingContext d)
    {
        double l = ActualWidth - .5, h = ActualHeight - .5, c = Math.Min(Coupe, Math.Min(l, h) / 2);
        if (c <= 0) return;
        var g = new StreamGeometry();
        using (var x = g.Open())
        {
            x.BeginFigure(new(c, .5), true, true);
            x.PolyLineTo([new(l, .5), new(l, h - c), new(l - c, h), new(.5, h), new(.5, c)], true, false);
        }
        g.Freeze();
        d.DrawGeometry(Fond, Bord is null ? null : new Pen(Bord, 1), g);
    }
}

/// <summary>Une mesure façon HUD : grand chiffre, libellé, jauge. Passe en ambre, avec un mot, quand c'est elle qui coince.</summary>
public sealed class Tuile : CoinCoupe
{
    private readonly TextBlock _valeur = new() { FontSize = 25, FontWeight = FontWeights.Bold, TextWrapping = TextWrapping.NoWrap };
    private readonly TextBlock _libelle = new() { FontSize = 14, TextWrapping = TextWrapping.NoWrap, TextTrimming = TextTrimming.CharacterEllipsis };
    private readonly Grid _jauge = new() { Height = 4, Margin = new(0, 8, 0, 0) };
    private readonly Border _plein = new() { HorizontalAlignment = HorizontalAlignment.Left };
    private double? _niveau;
    private bool _coince;
    private string _texte = "";

    public Tuile()
    {
        Coupe = 10;
        Marge = new(12, 10, 8, 11);
        _jauge.Children.Add(new Border { Background = Couleur("Brume") });
        _jauge.Children.Add(_plein);
        _jauge.SizeChanged += (_, _) => Dessiner();
        var p = new StackPanel();
        foreach (var e in new UIElement[] { _valeur, _libelle, _jauge }) p.Children.Add(e);
        Child = p;
        _valeur.FontFamily = (FontFamily)Application.Current.FindResource("Chiffres");
        Fond = Couleur("Ardoise");
        Dessiner();
    }

    private static Brush Couleur(string n) => (Brush)Application.Current.FindResource(n);

    public string Libelle { get => _texte; set { _texte = value; Dessiner(); } }

    /// <param name="niveau">De 0 à 100, ou nul quand une jauge n'a pas de sens.</param>
    public void Montrer(string valeur, double? niveau = null, bool coince = false)
    {
        _valeur.Text = valeur;
        (_niveau, _coince) = (niveau, coince);
        Dessiner();
    }

    private void Dessiner()
    {
        _valeur.Foreground = Couleur(_coince ? "Ambre" : "Craie");
        _libelle.Foreground = Couleur(_coince ? "Ambre" : "Galet");
        _libelle.Text = _coince ? "▲ " + _texte : _texte;
        _libelle.ToolTip = _coince ? "C'est ici que ça coince." : null;
        Bord = Couleur(_coince ? "Ambre" : "Brume");
        _jauge.Visibility = _niveau is null ? Visibility.Hidden : Visibility.Visible;
        _plein.Background = Couleur(_coince ? "Ambre" : "Elan");
        _plein.Width = _jauge.ActualWidth * Math.Max(0, Math.Min(100, _niveau ?? 0)) / 100;
    }
}

/// <summary>
/// Décor de fond : halo et rayures en biais. Immobile exprès : une animation permanente
/// prendrait à la carte graphique du temps qui revient au jeu.
/// </summary>
public sealed class Decor : FrameworkElement
{
    private Color _halo = (Color)ColorConverter.ConvertFromString("#1FF0D0");

    public void Allumer(Brush b)
    {
        if (b is not SolidColorBrush { Color: var c } || c == _halo) return;
        _halo = c;
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext d)
    {
        double l = ActualWidth, h = ActualHeight;
        var zone = new Rect(0, 0, l, h);
        d.PushClip(new RectangleGeometry(zone));
        Color A(byte a) => Color.FromArgb(a, _halo.R, _halo.G, _halo.B);
        d.DrawRectangle(new RadialGradientBrush(A(40), A(0)) { Center = new(.12, 0), GradientOrigin = new(.12, 0), RadiusX = .75, RadiusY = .8 }, null, zone);
        // Fond bleu profond, à l'opposé du halo.
        d.DrawRectangle(new RadialGradientBrush(Color.FromArgb(70, 0x3F, 0x5B, 0xFF), Color.FromArgb(0, 0x3F, 0x5B, 0xFF)) { Center = new(.95, .05), GradientOrigin = new(.95, .05), RadiusX = .7, RadiusY = .9 }, null, zone);
        var degrade = new LinearGradientBrush(A(0), A(18), new Point(0, 1), new Point(1, 0));
        // Rayures de vitesse, en haut à droite, comme sur une affiche de jeu.
        foreach (var (x, large) in new[] { (.70, 90.0), (.82, 34.0), (.875, 12.0), (.91, 150.0) })
        {
            var g = new StreamGeometry();
            using (var s = g.Open())
            {
                s.BeginFigure(new(l * x, 0), true, true);
                s.PolyLineTo([new(l * x + large, 0), new(l * x + large - h * .45, h), new(l * x - h * .45, h)], false, false);
            }
            d.DrawGeometry(degrade, null, g);
        }
        d.Pop();
    }
}

/// <summary>Une icône au trait. Prend la couleur du texte autour d'elle.</summary>
public sealed class Icone : FrameworkElement
{
    public static readonly DependencyProperty TraceProperty = DependencyProperty.Register(nameof(Trace), typeof(Geometry), typeof(Icone), new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty CouleurProperty = TextElement.ForegroundProperty.AddOwner(typeof(Icone), new FrameworkPropertyMetadata(SystemColors.ControlTextBrush, FrameworkPropertyMetadataOptions.Inherits | FrameworkPropertyMetadataOptions.AffectsRender));
    public Geometry? Trace { get => (Geometry?)GetValue(TraceProperty); set => SetValue(TraceProperty, value); }
    public Brush Couleur { get => (Brush)GetValue(CouleurProperty); set => SetValue(CouleurProperty, value); }
    public double Taille { get; set; } = 18;

    protected override Size MeasureOverride(Size s) => new(Taille, Taille);

    protected override void OnRender(DrawingContext d)
    {
        d.PushTransform(new ScaleTransform(Taille / 24, Taille / 24));
        d.DrawGeometry(null, new Pen(Couleur, 2) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round }, Trace);
        d.Pop();
    }
}

/// <summary>
/// Photo de fond, assombrie du côté du texte pour qu'il reste lisible.
/// Assets/Photos/[Nom].jpg ; sans ce fichier, rien ne s'affiche et l'écran reste complet.
/// </summary>
public sealed class Photo : FrameworkElement
{
    private ImageSource? _image;
    private string _nom = "";

    public string Nom
    {
        get => _nom;
        set
        {
            _nom = value;
            try { _image = new BitmapImage(new Uri($"pack://application:,,,/Assets/Photos/{value}.jpg")); }
            catch (IOException) { _image = null; }
        }
    }

    protected override void OnRender(DrawingContext d)
    {
        if (_image is null) return;
        var zone = new Rect(0, 0, ActualWidth, ActualHeight);
        d.DrawRectangle(new ImageBrush(_image) { Stretch = Stretch.UniformToFill, AlignmentX = AlignmentX.Right, AlignmentY = AlignmentY.Top }, null, zone);
        var nuit = ((SolidColorBrush)FindResource("Encre")).Color;
        d.DrawRectangle(new LinearGradientBrush(Color.FromArgb(245, nuit.R, nuit.G, nuit.B), Color.FromArgb(90, nuit.R, nuit.G, nuit.B), new Point(.35, 0), new Point(1, 0)), null, zone);
    }
}

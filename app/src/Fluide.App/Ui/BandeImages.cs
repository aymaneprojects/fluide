using System.Windows;
using System.Windows.Media;
using Fluide.Core;

namespace Fluide.App.Ui;

/// <summary>
/// L'élément signature : chaque barre est une image du jeu. Régulière en Lagon, saccade en Ambre.
/// Quand il y a plus d'images que de place, une barre montre la pire de son groupe.
/// </summary>
public sealed class BandeImages : FrameworkElement
{
    private const double Largeur = 3, Pas = 5;
    private static readonly Brush Lagon = Gele("#1FF0D0"), Ambre = Gele("#FFA51F"), Brume = Gele("#2C3866");
    private IReadOnlyList<double> _images = Array.Empty<double>();
    private double _mediane;
    private Regles _regles = Regles.ParDefaut;

    private static Brush Gele(string c) { var b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(c)); b.Freeze(); return b; }

    public void Montrer(IReadOnlyList<double> images, Regles regles)
    {
        _images = images;
        _regles = regles;
        _mediane = StatsImages.Calculer(images, regles).MedianeMs;
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext d)
    {
        var places = (int)(ActualWidth / Pas);
        if (places <= 0) return;
        var n = _images.Count;
        for (var i = 0; i < places; i++)
        {
            double h = 4;
            var couleur = Brume;
            if (n > 0)
            {
                var a = (int)((long)i * n / places);
                var b = Math.Max(a + 1, (int)((long)(i + 1) * n / places));
                var ms = 0.0;
                for (var k = a; k < b && k < n; k++) ms = Math.Max(ms, _images[k]);
                var saccade = StatsImages.EstSaccade(ms, _mediane, _regles);
                // La médiane occupe un quart de la hauteur : une saccade se voit sans écraser le reste.
                h = Math.Max(4, ActualHeight * Math.Min(1, ms / (_mediane * 4)));
                if (!saccade) h = Math.Min(h, ActualHeight * .6);
                couleur = saccade ? Ambre : Lagon;
            }
            d.DrawRectangle(couleur, null, new Rect(i * Pas, ActualHeight - h, Largeur, h));
        }
    }
}

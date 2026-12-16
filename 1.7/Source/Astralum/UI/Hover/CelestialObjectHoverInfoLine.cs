using UnityEngine;

namespace Astralum.UI.Hover
{
  public readonly struct CelestialObjectHoverInfoLine
  {
    public readonly CelestialObjectHoverInfoLineType Type;
    public readonly string Label;
    public readonly string Value;
    public readonly Color? AccentColor;
    public readonly Color? SwatchColor;

    public CelestialObjectHoverInfoLine(string text, Color? swatchColor = null) 
      : this(CelestialObjectHoverInfoLineType.Text, text, swatchColor: swatchColor)
    {
    }

    private CelestialObjectHoverInfoLine(CelestialObjectHoverInfoLineType type, string label = "", string value = null,
      Color? accentColor = null, Color? swatchColor = null)
    {
      Type = type;
      Label = label;
      Value = value;
      AccentColor = accentColor;
      SwatchColor = swatchColor;
    }

    public static CelestialObjectHoverInfoLine Title(string text, Color? accentColor = null)
    {
      return new CelestialObjectHoverInfoLine(CelestialObjectHoverInfoLineType.Title, text, accentColor: accentColor);
    }

    public static CelestialObjectHoverInfoLine Subtitle(string text)
    {
      return new CelestialObjectHoverInfoLine(CelestialObjectHoverInfoLineType.Subtitle, text);
    }

    public static CelestialObjectHoverInfoLine Section(string text, Color? accentColor = null)
    {
      return new CelestialObjectHoverInfoLine(CelestialObjectHoverInfoLineType.Section, text, accentColor: accentColor);
    }

    public static CelestialObjectHoverInfoLine Property(string label, string value, Color? swatchColor = null)
    {
      return new CelestialObjectHoverInfoLine(CelestialObjectHoverInfoLineType.Property, label, value,
        swatchColor: swatchColor);
    }

    public static CelestialObjectHoverInfoLine Separator()
    {
      return new CelestialObjectHoverInfoLine(CelestialObjectHoverInfoLineType.Separator);
    }
  }
}
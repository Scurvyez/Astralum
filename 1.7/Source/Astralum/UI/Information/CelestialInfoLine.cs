using UnityEngine;

namespace Astralum.UI.Information
{
  public readonly struct CelestialInfoLine
  {
    public readonly CelestialInfoLineType Type;
    public readonly string Label;
    public readonly string Value;
    public readonly Color? AccentColor;
    public readonly Color? SwatchColor;

    public CelestialInfoLine(string text, Color? swatchColor = null) 
      : this(CelestialInfoLineType.Text, text, swatchColor: swatchColor)
    {
    }

    private CelestialInfoLine(CelestialInfoLineType type, string label = "", string value = null,
      Color? accentColor = null, Color? swatchColor = null)
    {
      Type = type;
      Label = label;
      Value = value;
      AccentColor = accentColor;
      SwatchColor = swatchColor;
    }

    public static CelestialInfoLine Title(string text, Color? accentColor = null)
    {
      return new CelestialInfoLine(CelestialInfoLineType.Title, text, accentColor: accentColor);
    }

    public static CelestialInfoLine Subtitle(string text)
    {
      return new CelestialInfoLine(CelestialInfoLineType.Subtitle, text);
    }

    public static CelestialInfoLine Section(string text, Color? accentColor = null)
    {
      return new CelestialInfoLine(CelestialInfoLineType.Section, text, accentColor: accentColor);
    }

    public static CelestialInfoLine Property(string label, string value, Color? swatchColor = null)
    {
      return new CelestialInfoLine(CelestialInfoLineType.Property, label, value,
        swatchColor: swatchColor);
    }

    public static CelestialInfoLine Separator()
    {
      return new CelestialInfoLine(CelestialInfoLineType.Separator);
    }
  }
}
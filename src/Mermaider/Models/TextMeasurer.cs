namespace Mermaider.Models;

/// <summary>Measures how wide one line of text is in the font it is drawn with. See <see cref="RenderOptions.MeasureText"/>.</summary>
/// <param name="text">One line of well-formed text, without line breaks.</param>
/// <param name="fontSize">The size of the font in px.</param>
/// <param name="fontWeight">The CSS weight that is asked for, such as 400, 500, 600 or 700. Measure with the face the renderer draws this weight with.</param>
/// <returns>The width in px.</returns>
public delegate double TextMeasurer(ReadOnlySpan<char> text, double fontSize, int fontWeight);

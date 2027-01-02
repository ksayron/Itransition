using System.Security;
using System.Text;
using System.Globalization;

internal static class KeyArt
{
    private sealed record Style(string Layout, string Font, string Accent, string Background, bool Capitals, int Weight);

    private static Style ForGenre(string genre) => genre switch
    {
        "science-fiction" => new("frame", "Arial, sans-serif", "#92f2ee", "#071b25", true, 700),
        "crime" => new("split", "Georgia, serif", "#e7b77d", "#191613", false, 700),
        "mystery" => new("frame", "Georgia, serif", "#e9c997", "#1a1c17", false, 700),
        "romance" => new("strip", "Georgia, serif", "#f7d8c6", "#38262a", false, 400),
        "adventure" => new("wide", "Georgia, serif", "#f2dbac", "#102423", false, 700),
        "thriller" => new("split", "Arial, sans-serif", "#e6ce65", "#171b1c", true, 700),
        "drama" => new("strip", "Georgia, serif", "#e8dcb9", "#2a2520", false, 400),
        "horror" => new("wide", "Georgia, serif", "#d3998c", "#160f12", true, 700),
        "action" => new("wide", "Arial, sans-serif", "#f2a067", "#20170f", true, 900),
        _ => new("strip", "Arial, sans-serif", "#ece1d5", "#202026", false, 700)
    };

    private static string Escape(string value) => SecurityElement.Escape(value) ?? "";
    private static string Number(double value) => value.ToString("0.##", CultureInfo.InvariantCulture);

    private static List<string> Wrap(string title, int limit)
    {
        var lines = new List<string>();
        foreach (var word in title.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            if (lines.Count == 0 || lines[^1].Length + 1 + word.Length > limit)
                lines.Add(word);
            else
                lines[^1] += " " + word;
        }
        return lines.Count == 0 ? new List<string> { title } : lines;
    }

    private static string Title(string title, Style style, int x, int bottom, int width, int maxHeight, int maxSize, bool centered = false)
    {
        if (style.Capitals) title = title.ToUpperInvariant();
        var lines = Wrap(title, width < 400 ? 15 : 25);
        var longest = Math.Max(1, lines.Max(line => line.Length));
        var size = Math.Min(maxSize, Math.Min((int)(width / (longest * .65)), maxHeight / lines.Count));
        var spacing = (int)(size * 1.12);
        var text = new StringBuilder();
        text.Append($"<g font-family='{style.Font}' font-size='{size}' font-weight='{style.Weight}' fill='#fff8ed' text-anchor='{(centered ? "middle" : "start")}'>");
        for (int i = 0; i < lines.Count; i++)
        {
            var line = lines[i];
            int y = bottom - (lines.Count - 1 - i) * spacing;
            var fit = line.Length * size * .72 > width ? $" textLength='{width}' lengthAdjust='spacingAndGlyphs'" : "";
            text.Append($"<text x='{x}' y='{y}'{fit}>{Escape(line)}</text>");
        }
        text.Append("</g>");
        return text.ToString();
    }

    public static string Render(Movie movie, byte[] image, int variation)
    {
        var style = ForGenre(movie.GenreId);
        string data = Convert.ToBase64String(image);
        string meta = Escape($"{movie.Genre.ToUpperInvariant()}   /   {movie.Year}");
        var svg = new StringBuilder();
        svg.Append($"""
        <svg xmlns="http://www.w3.org/2000/svg" width="800" height="450" viewBox="0 0 800 450">
        <title>{Escape(movie.Title)}</title>
        <defs>
          <linearGradient id="fade" x1="0" y1="0" x2="0" y2="1">
            <stop offset="0" stop-color="{style.Background}" stop-opacity="0"/>
            <stop offset=".48" stop-color="{style.Background}" stop-opacity=".12"/>
            <stop offset="1" stop-color="{style.Background}" stop-opacity=".97"/>
          </linearGradient>
          <linearGradient id="side" x1="0" x2="1">
            <stop stop-color="{style.Background}" stop-opacity=".94"/>
            <stop offset="1" stop-color="{style.Background}" stop-opacity=".1"/>
          </linearGradient>
        </defs>
        <rect width="800" height="450" fill="{style.Background}"/>
        """);

        string Photo(int x, int y, int w, int h) =>
            $"<svg x='{x}' y='{y}' width='{w}' height='{h}' overflow='hidden'><image width='{w}' height='{h}' preserveAspectRatio='xMidYMid slice' href='data:image/jpeg;base64,{data}'/></svg>";
        string Label(int x, int y) =>
            $"<text x='{x}' y='{y}' font-family='Arial,sans-serif' font-size='20' font-weight='700' letter-spacing='1.8' fill='{style.Accent}'>{meta}</text>";

        switch (style.Layout)
        {
            case "split":
                svg.Append(Photo(350, 0, 450, 450));
                svg.Append($"<rect x='348' width='88' height='450' fill='url(#side)'/><rect x='32' y='32' width='3' height='386' fill='{style.Accent}'/>");
                svg.Append(Label(54, 72));
                svg.Append(Title(movie.Title, style, 54, 340, 302, 260, 66));
                svg.Append($"<path d='M54 388H310' stroke='{style.Accent}' stroke-width='2' opacity='.6'/>");
                break;
            case "strip":
                svg.Append(Photo(0, 0, 800, 304));
                svg.Append($"<rect y='282' width='800' height='168' fill='{style.Background}'/><rect y='282' width='800' height='3' fill='{style.Accent}'/>");
                svg.Append(Title(movie.Title, style, 400, 373, 690, 106, 57, true));
                svg.Append($"<text x='400' y='422' text-anchor='middle' font-family='Arial,sans-serif' font-size='20' letter-spacing='3' fill='{style.Accent}'>{meta}</text>");
                break;
            case "frame":
                svg.Append(Photo(18, 18, 764, 414));
                svg.Append("<rect x='18' y='18' width='764' height='414' fill='url(#fade)'/>");
                svg.Append($"<rect x='28' y='28' width='744' height='394' fill='none' stroke='{style.Accent}' stroke-opacity='.65'/>");
                svg.Append($"<rect x='43' y='43' width='288' height='38' rx='2' fill='{style.Background}' opacity='.9'/>");
                svg.Append(Label(56, 70));
                svg.Append(Title(movie.Title, style, 400, 387, 650, 200, 70, true));
                break;
            default:
                svg.Append(Photo(0, 0, 800, 450));
                svg.Append("<rect width='800' height='450' fill='url(#fade)'/>");
                bool center = variation % 2 == 0;
                svg.Append(Title(movie.Title, style, center ? 400 : 46, 376, 710, 240, 76, center));
                svg.Append($"<path d='M46 398H754' stroke='{style.Accent}' stroke-width='2' opacity='.75'/>");
                svg.Append(Label(47, 428));
                break;
        }
        svg.Append("</svg>");
        return svg.ToString();
    }
}


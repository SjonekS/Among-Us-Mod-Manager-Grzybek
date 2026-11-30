using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace AmongUsModManager.Helpers;

public static partial class MarkdownTextHelper
{
    public static readonly DependencyProperty MarkdownTextProperty =
        DependencyProperty.RegisterAttached(
            "MarkdownText",
            typeof(string),
            typeof(MarkdownTextHelper),
            new PropertyMetadata(null, OnMarkdownTextChanged));

    public static string? GetMarkdownText(DependencyObject obj) =>
        (string?)obj.GetValue(MarkdownTextProperty);

    public static void SetMarkdownText(DependencyObject obj, string? value) =>
        obj.SetValue(MarkdownTextProperty, value);

    [GeneratedRegex(@"(\*\*[^*]+\*\*|\*[^*]+\*|`[^`]+`|\[[^\]]+\]\([^)]+\))")]
    private static partial Regex InlineTokenRegex();

    private static void OnMarkdownTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not TextBlock textBlock) return;

        textBlock.Inlines.Clear();
        var raw = e.NewValue as string;

        if (string.IsNullOrWhiteSpace(raw))
        {
            textBlock.Inlines.Add(new Run("Brak opisu zmian dla tego wydania.")
            {
                Foreground = new SolidColorBrush(Color.FromRgb(148, 163, 184)),
                FontStyle = FontStyles.Italic
            });
            return;
        }

        var lines = raw.Replace("\r\n", "\n").Split('\n');
        var bodyBrush = new SolidColorBrush(Color.FromRgb(203, 213, 225));
        var headingBrush = Brushes.White;
        var accentBrush = Application.Current?.TryFindResource("AccentColor") as Brush ?? new SolidColorBrush(Color.FromRgb(168, 85, 247));
        var codeBrush = new SolidColorBrush(Color.FromRgb(147, 197, 253));
        var mutedBrush = new SolidColorBrush(Color.FromRgb(148, 163, 184));

        for (int i = 0; i < lines.Length; i++)
        {
            string line = lines[i];
            string trimmed = line.Trim();

            if (i > 0)
                textBlock.Inlines.Add(new LineBreak());

            // Pusta linia
            if (string.IsNullOrEmpty(trimmed))
                continue;

            // Linia oddzielająca --- lub ***
            if (trimmed is "---" or "***" or "___")
            {
                textBlock.Inlines.Add(new Run("────────────────────────────")
                {
                    Foreground = new SolidColorBrush(Color.FromRgb(51, 65, 85))
                });
                continue;
            }

            // Nagłówki #, ##, ###
            if (trimmed.StartsWith("### "))
            {
                AddFormattedInlines(textBlock.Inlines, trimmed[4..].Trim(), headingBrush, codeBrush, accentBrush, 13, FontWeights.Bold);
                continue;
            }
            if (trimmed.StartsWith("## "))
            {
                AddFormattedInlines(textBlock.Inlines, trimmed[3..].Trim(), headingBrush, codeBrush, accentBrush, 14.5, FontWeights.Bold);
                continue;
            }
            if (trimmed.StartsWith("# "))
            {
                AddFormattedInlines(textBlock.Inlines, trimmed[2..].Trim(), headingBrush, codeBrush, accentBrush, 16, FontWeights.Bold);
                continue;
            }

            // Cytat >
            if (trimmed.StartsWith("> "))
            {
                textBlock.Inlines.Add(new Run("▎ ") { Foreground = accentBrush, FontWeight = FontWeights.Bold });
                AddFormattedInlines(textBlock.Inlines, trimmed[2..].Trim(), mutedBrush, codeBrush, accentBrush, 12, FontWeights.Normal, FontStyles.Italic);
                continue;
            }

            // Listy wypunktowane -, *, +
            if (trimmed.StartsWith("- ") || trimmed.StartsWith("* ") || trimmed.StartsWith("+ "))
            {
                int indent = line.TakeWhile(c => c == ' ').Count() / 2;
                string prefix = new string(' ', indent * 2) + "• ";
                textBlock.Inlines.Add(new Run(prefix) { Foreground = accentBrush, FontWeight = FontWeights.Bold });
                AddFormattedInlines(textBlock.Inlines, trimmed[2..].Trim(), bodyBrush, codeBrush, accentBrush, 12, FontWeights.Normal);
                continue;
            }

            // Zwykły akapit
            AddFormattedInlines(textBlock.Inlines, trimmed, bodyBrush, codeBrush, accentBrush, 12, FontWeights.Normal);
        }
    }

    private static void AddFormattedInlines(
        InlineCollection inlines,
        string text,
        Brush defaultBrush,
        Brush codeBrush,
        Brush accentBrush,
        double fontSize,
        FontWeight defaultWeight,
        FontStyle? defaultStyle = null)
    {
        int lastIndex = 0;
        foreach (Match match in InlineTokenRegex().Matches(text))
        {
            if (match.Index > lastIndex)
            {
                inlines.Add(CreateRun(text[lastIndex..match.Index], defaultBrush, fontSize, defaultWeight, defaultStyle));
            }

            string token = match.Value;
            if (token.StartsWith("**") && token.EndsWith("**") && token.Length > 4)
            {
                inlines.Add(CreateRun(token[2..^2], Brushes.White, fontSize, FontWeights.Bold, defaultStyle));
            }
            else if (token.StartsWith("*") && token.EndsWith("*") && token.Length > 2)
            {
                inlines.Add(CreateRun(token[1..^1], defaultBrush, fontSize, defaultWeight, FontStyles.Italic));
            }
            else if (token.StartsWith("`") && token.EndsWith("`") && token.Length > 2)
            {
                var run = CreateRun(token[1..^1], codeBrush, fontSize, FontWeights.SemiBold, defaultStyle);
                run.FontFamily = new FontFamily("Consolas, monospace");
                inlines.Add(run);
            }
            else if (token.StartsWith("["))
            {
                int closeBracket = token.IndexOf(']');
                if (closeBracket > 1)
                {
                    string label = token[1..closeBracket];
                    var run = CreateRun(label, accentBrush, fontSize, FontWeights.SemiBold, defaultStyle);
                    run.TextDecorations = TextDecorations.Underline;
                    inlines.Add(run);
                }
                else
                {
                    inlines.Add(CreateRun(token, defaultBrush, fontSize, defaultWeight, defaultStyle));
                }
            }

            lastIndex = match.Index + match.Length;
        }

        if (lastIndex < text.Length)
        {
            inlines.Add(CreateRun(text[lastIndex..], defaultBrush, fontSize, defaultWeight, defaultStyle));
        }
    }

    private static Run CreateRun(string text, Brush brush, double fontSize, FontWeight weight, FontStyle? style = null)
    {
        var run = new Run(text)
        {
            Foreground = brush,
            FontSize = fontSize,
            FontWeight = weight
        };
        if (style.HasValue)
            run.FontStyle = style.Value;
        return run;
    }
}

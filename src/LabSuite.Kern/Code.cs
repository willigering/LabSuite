namespace LabSuite;

public sealed class CodeTeil
{
    public string Text { get; init; }
    public string Art { get; init; } = "text";
}

public sealed class CodeZeile
{
    public IReadOnlyList<CodeTeil> Teile { get; init; } = Array.Empty<CodeTeil>();
}

public static class CodeBau
{
    public static CodeZeile Zeile(params CodeTeil[] teile) => new CodeZeile { Teile = teile };
    public static CodeTeil Text(string text) => new CodeTeil { Text = text, Art = "text" };
    public static CodeTeil Schlussel(string text) => new CodeTeil { Text = text, Art = "kw" };
    public static CodeTeil Zeichen(string text) => new CodeTeil { Text = text, Art = "str" };
}

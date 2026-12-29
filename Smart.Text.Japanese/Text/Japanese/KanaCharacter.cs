namespace Smart.Text.Japanese;

using System.Runtime.CompilerServices;

public static class KanaCharacter
{
    // Katakana

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsKatakana(char c, bool extended = false) =>
        Char.IsBetween(c, '\u30A1', extended ? '\u30FE' : '\u30F6') || (c == '\u30FC');

    public static bool IsKatakana(ReadOnlySpan<char> source, bool extended = false) =>
        extended
            ? !source.ContainsAnyExceptInRange('\u30A1', '\u30FE')
            : !source.ContainsAnyExceptInRange('\u30A1', '\u30FC') && !source.ContainsAnyInRange('\u30F7', '\u30FB');

    // Hiragana

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsHiragana(char c, bool extended = false) =>
        Char.IsBetween(c, '\u3041', '\u3096') || (c == '\u30FC') || (extended && (Char.IsBetween(c, '\u309D', '\u309E') || (c == '\u30FB')));

    public static bool IsHiragana(ReadOnlySpan<char> source, bool extended = false) =>
        !source.ContainsAnyExceptInRange('\u3041', '\u30FC') &&
        (extended
            ? !source.ContainsAnyInRange('\u3097', '\u309C') && !source.ContainsAnyInRange('\u309F', '\u30FA')
            : !source.ContainsAnyInRange('\u3097', '\u30FB'));

    // Half-width kana

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsHalfWidthKana(char c) => Char.IsBetween(c, '\uFF61', '\uFF9F');

    public static bool ContainsHalfWidthKana(ReadOnlySpan<char> source) => source.ContainsAnyInRange('\uFF61', '\uFF9F');
}

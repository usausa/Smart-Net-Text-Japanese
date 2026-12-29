namespace Smart.Text.Japanese;

using System;
using System.Buffers;
using System.Runtime.CompilerServices;
using System.Text;

public static class KanaConverter
{
    private const int StackAllocThreshold = 2048;
    private const int MaxHankanaExpansion = 2;
    private const int MaxNfkcExpansion = 18;

    // To KanaNarrow

    private const string ToHankana =
        "ｧｱｨｲｩｳｪｴｫｵｶｶｷｷｸｸｹｹｺｺｻｻｼｼｽｽｾｾｿｿﾀﾀﾁﾁｯﾂﾂﾃﾃﾄﾄﾅﾆﾇﾈﾉﾊﾊﾊﾋﾋﾋﾌﾌﾌﾍﾍﾍﾎﾎﾎﾏﾐﾑﾒﾓｬﾔｭﾕｮﾖﾗﾘﾙﾚﾛ ﾜ  ｦﾝｳ  ";

    private const string ToHankanaType =
        "           ﾞ ﾞ ﾞ ﾞ ﾞ ﾞ ﾞ ﾞ ﾞ ﾞ ﾞ ﾞ  ﾞ ﾞ ﾞ      ﾞﾟ ﾞﾟ ﾞﾟ ﾞﾟ ﾞﾟ                      ﾞ  ";

    // To KanaWide

    private const string ToKatakana =
        "ヲァィゥェォャュョッーアイウエオカキクケコサシスセソタチツテトナニヌネノハヒフヘホマミムメモヤユヨラリルレロワン゛゜";

    private const string ToHiragana =
        "をぁぃぅぇぉゃゅょっーあいうえおかきくけこさしすせそたちつてとなにぬねのはひふへほまみむめもやゆよらりるれろわん゛゜";

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string Convert(string source, KanaOption option) => ConvertString(source, source, option);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string Convert(ReadOnlySpan<char> source, KanaOption option) => ConvertString(source, null, option);

    [SkipLocalsInit]
    private static string ConvertString(ReadOnlySpan<char> source, string? original, KanaOption option)
    {
        if (source.IsEmpty)
        {
            return string.Empty;
        }

        if (HasFlag(option, KanaOption.Nfkc))
        {
            return ConvertNfkc(source, original, option & ~KanaOption.Nfkc);
        }

        if (source.Length < StackAllocThreshold)
        {
            var buffer = (Span<char>)stackalloc char[source.Length * 2];
            var length = ConvertInternal(source, buffer, option);
            return ToResult(buffer[..length], original);
        }
        else
        {
            var buffer = ArrayPool<char>.Shared.Rent(source.Length * 2);
            var length = ConvertInternal(source, buffer, option);
            var result = ToResult(buffer.AsSpan(0, length), original);
            ArrayPool<char>.Shared.Return(buffer);
            return result;
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static int Convert(ReadOnlySpan<char> source, Span<char> buffer, KanaOption option)
    {
        if (source.IsEmpty)
        {
            return 0;
        }

        return HasFlag(option, KanaOption.Nfkc)
            ? ConvertNfkc(source, buffer, option & ~KanaOption.Nfkc)
            : ConvertInternal(source, buffer, option);
    }

    public static int GetMaxLength(int length, KanaOption option)
    {
        if (HasFlag(option, KanaOption.Nfkc))
        {
            return checked(length * MaxNfkcExpansion);
        }

        return (option & (KanaOption.KatakanaToHankana | KanaOption.HiraganaToHankana)) != 0 ? checked(length * MaxHankanaExpansion) : length;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool HasFlag(KanaOption option, KanaOption value) => (option & value) == value;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static string ToResult(ReadOnlySpan<char> converted, string? original) =>
        (original is not null) && converted.SequenceEqual(original) ? original : new string(converted);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool IsUntouched(char c, bool isAsciiUntouched, bool isKanaUntouched)
    {
        if (c >= 0xA000)
        {
            return c < 0xFF00;
        }

        if (c < 0x0080)
        {
            return isAsciiUntouched;
        }

        return (c >= 0x4E00) || (isKanaUntouched && (c >= 0x3041) && (c <= 0x30FF));
    }

    private static int ConvertInternal(ReadOnlySpan<char> source, Span<char> buffer, KanaOption option)
    {
        var isSpaceToNarrow = HasFlag(option, KanaOption.SpaceToNarrow);
        var isSpaceToWide = HasFlag(option, KanaOption.SpaceToWide);
        var isNumericToNarrow = HasFlag(option, KanaOption.NumericToNarrow);
        var isNumericToWide = HasFlag(option, KanaOption.NumericToWide);
        var isRomanToNarrow = HasFlag(option, KanaOption.RomanToNarrow);
        var isRomanToWide = HasFlag(option, KanaOption.RomanToWide);
        var isAsciiToNarrow = HasFlag(option, KanaOption.AsciiToNarrow);
        var isAsciiToWide = HasFlag(option, KanaOption.AsciiToWide);
        var isKatakanaToHiragana = HasFlag(option, KanaOption.KatakanaToHiragana);
        var isHiraganaToKatakana = HasFlag(option, KanaOption.HiraganaToKatakana);
        var isKatakanaToHankana = HasFlag(option, KanaOption.KatakanaToHankana);
        var isHankanaToKatakana = HasFlag(option, KanaOption.HankanaToKatakana);
        var isHiraganaToHankana = HasFlag(option, KanaOption.HiraganaToHankana);
        var isHankanaToHiragana = HasFlag(option, KanaOption.HankanaToHiragana);
        var isAsciiUntouched = !isSpaceToWide && !isNumericToWide && !isRomanToWide && !isAsciiToWide;
        var isKanaUntouched = !isKatakanaToHiragana && !isHiraganaToKatakana && !isKatakanaToHankana && !isHiraganaToHankana;

        var pos = 0;
        for (var i = 0; i < source.Length; i++)
        {
            var c = source[i];

            if (IsUntouched(c, isAsciiUntouched, isKanaUntouched))
            {
                buffer[pos++] = c;
                continue;
            }

            // Space
            if (isSpaceToNarrow && (c == '　'))
            {
                buffer[pos++] = ' ';
                continue;
            }

            if (isSpaceToWide && (c == ' '))
            {
                buffer[pos++] = '　';
                continue;
            }

            // Numeric
            if (isNumericToNarrow && NumericToNarrow(c, buffer, ref pos))
            {
                continue;
            }

            if (isNumericToWide && NumericToWide(c, buffer, ref pos))
            {
                continue;
            }

            // Roman
            if (isRomanToNarrow && RomanToNarrow(c, buffer, ref pos))
            {
                continue;
            }

            if (isRomanToWide && RomanToWide(c, buffer, ref pos))
            {
                continue;
            }

            // Ascii
            if (isAsciiToNarrow && AsciiToNarrow(c, buffer, ref pos))
            {
                continue;
            }

            if (isAsciiToWide && AsciiToWide(c, buffer, ref pos))
            {
                continue;
            }

            // Katakana/Hiragana
            if (isKatakanaToHiragana && KatakanaToHiragana(c, buffer, ref pos))
            {
                continue;
            }

            if (isHiraganaToKatakana && HiraganaToKatakana(c, buffer, ref pos))
            {
                continue;
            }

            // Hankana/Katakana
            if (isKatakanaToHankana && KatakanaToHankana(c, buffer, ref pos))
            {
                continue;
            }

            if (isHankanaToKatakana)
            {
                var next = i < source.Length - 1 ? source[i + 1] : (char)0;
                if (HankanaToKatakana(c, next, ref i, buffer, ref pos))
                {
                    continue;
                }
            }

            // Hankana/Hiragana
            if (isHiraganaToHankana && HiraganaToHankana(c, buffer, ref pos))
            {
                continue;
            }

            if (isHankanaToHiragana)
            {
                var next = i < source.Length - 1 ? source[i + 1] : (char)0;
                if (HankanaToHiragana(c, next, ref i, buffer, ref pos))
                {
                    continue;
                }
            }

            buffer[pos++] = c;
        }

        return pos;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string ConvertToNarrow(string source) => ConvertToNarrowString(source, source);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string ConvertToNarrow(ReadOnlySpan<char> source) => ConvertToNarrowString(source, null);

    [SkipLocalsInit]
    private static string ConvertToNarrowString(ReadOnlySpan<char> source, string? original)
    {
        if (source.IsEmpty)
        {
            return string.Empty;
        }

        if (source.Length < StackAllocThreshold)
        {
            var buffer = (Span<char>)stackalloc char[source.Length * 2];
            var length = ConvertToNarrowInternal(source, buffer);
            return ToResult(buffer[..length], original);
        }
        else
        {
            var buffer = ArrayPool<char>.Shared.Rent(source.Length * 2);
            var length = ConvertToNarrowInternal(source, buffer);
            var result = ToResult(buffer.AsSpan(0, length), original);
            ArrayPool<char>.Shared.Return(buffer);
            return result;
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static int ConvertToNarrow(ReadOnlySpan<char> source, Span<char> buffer)
    {
        if (source.IsEmpty)
        {
            return 0;
        }

        return ConvertToNarrowInternal(source, buffer);
    }

    private static int ConvertToNarrowInternal(ReadOnlySpan<char> source, Span<char> buffer)
    {
        var pos = 0;
        foreach (var c in source)
        {
            if (IsUntouched(c, true, false))
            {
                buffer[pos++] = c;
                continue;
            }

            // Space
            if (c == '　')
            {
                buffer[pos++] = ' ';
                continue;
            }

            // Numeric
            if (NumericToNarrow(c, buffer, ref pos))
            {
                continue;
            }

            // Roman
            if (RomanToNarrow(c, buffer, ref pos))
            {
                continue;
            }

            // Ascii
            if (AsciiToNarrow(c, buffer, ref pos))
            {
                continue;
            }

            // Hankana/Katakana
            if (KatakanaToHankana(c, buffer, ref pos))
            {
                continue;
            }

            buffer[pos++] = c;
        }

        return pos;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string ConvertToWide(string source) => ConvertToWideString(source, source);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string ConvertToWide(ReadOnlySpan<char> source) => ConvertToWideString(source, null);

    [SkipLocalsInit]
    private static string ConvertToWideString(ReadOnlySpan<char> source, string? original)
    {
        if (source.IsEmpty)
        {
            return string.Empty;
        }

        if (source.Length < StackAllocThreshold)
        {
            var buffer = (Span<char>)stackalloc char[source.Length * 2];
            var length = ConvertToWideInternal(source, buffer);
            return ToResult(buffer[..length], original);
        }
        else
        {
            var buffer = ArrayPool<char>.Shared.Rent(source.Length * 2);
            var length = ConvertToWideInternal(source, buffer);
            var result = ToResult(buffer.AsSpan(0, length), original);
            ArrayPool<char>.Shared.Return(buffer);
            return result;
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static int ConvertToWide(ReadOnlySpan<char> source, Span<char> buffer)
    {
        if (source.IsEmpty)
        {
            return 0;
        }

        return ConvertToWideInternal(source, buffer);
    }

    private static int ConvertToWideInternal(ReadOnlySpan<char> source, Span<char> buffer)
    {
        var pos = 0;
        for (var i = 0; i < source.Length; i++)
        {
            var c = source[i];

            if (IsUntouched(c, false, true))
            {
                buffer[pos++] = c;
                continue;
            }

            // Space
            if (c == ' ')
            {
                buffer[pos++] = '　';
                continue;
            }

            // Numeric
            if (NumericToWide(c, buffer, ref pos))
            {
                continue;
            }

            // Roman
            if (RomanToWide(c, buffer, ref pos))
            {
                continue;
            }

            // Ascii
            if (AsciiToWide(c, buffer, ref pos))
            {
                continue;
            }

            // Hankana/Katakana
            var next = i < source.Length - 1 ? source[i + 1] : (char)0;
            if (HankanaToKatakana(c, next, ref i, buffer, ref pos))
            {
                continue;
            }

            buffer[pos++] = c;
        }

        return pos;
    }

    // NFKC

    [SkipLocalsInit]
    private static string ConvertNfkc(ReadOnlySpan<char> source, string? original, KanaOption option)
    {
        if (source.Length < StackAllocThreshold)
        {
            var buffer = (Span<char>)stackalloc char[source.Length * 2];
            var length = ConvertNfkcInternal(source, buffer, option);
            return length >= 0 ? ToResult(buffer[..length], original) : ConvertNormalized(source, original, option);
        }
        else
        {
            var buffer = ArrayPool<char>.Shared.Rent(source.Length * 2);
            var length = ConvertNfkcInternal(source, buffer, option);
            var result = length >= 0 ? ToResult(buffer.AsSpan(0, length), original) : ConvertNormalized(source, original, option);
            ArrayPool<char>.Shared.Return(buffer);
            return result;
        }
    }

    private static int ConvertNfkc(ReadOnlySpan<char> source, Span<char> buffer, KanaOption option)
    {
        var length = ConvertNfkcInternal(source, buffer, option);
        return length >= 0 ? length : ConvertInternal(Normalize(source), buffer, option);
    }

    private static string ConvertNormalized(ReadOnlySpan<char> source, string? original, KanaOption option)
    {
        var normalized = Normalize(source);
        var result = option == 0 ? normalized : Convert(normalized, option);
        return (original is not null) && String.Equals(result, original, StringComparison.Ordinal) ? original : result;
    }

    private static string Normalize(ReadOnlySpan<char> source) => new string(source).Normalize(NormalizationForm.FormKC);

    [SkipLocalsInit]
    private static int ConvertNfkcInternal(ReadOnlySpan<char> source, Span<char> buffer, KanaOption option)
    {
        var isSpaceToWide = HasFlag(option, KanaOption.SpaceToWide);
        var isNumericToWide = HasFlag(option, KanaOption.NumericToWide);
        var isRomanToWide = HasFlag(option, KanaOption.RomanToWide);
        var isAsciiToNarrow = HasFlag(option, KanaOption.AsciiToNarrow);
        var isAsciiToWide = HasFlag(option, KanaOption.AsciiToWide);
        var isKatakanaToHiragana = HasFlag(option, KanaOption.KatakanaToHiragana);
        var isHiraganaToKatakana = HasFlag(option, KanaOption.HiraganaToKatakana);
        var isKatakanaToHankana = HasFlag(option, KanaOption.KatakanaToHankana);
        var isHiraganaToHankana = HasFlag(option, KanaOption.HiraganaToHankana);
        var isAsciiUntouched = !isSpaceToWide && !isNumericToWide && !isRomanToWide && !isAsciiToWide;
        var isKanaUntouched = !isKatakanaToHiragana && !isHiraganaToKatakana && !isKatakanaToHankana && !isHiraganaToHankana;

        var kana = (Span<char>)stackalloc char[1];
        var pos = 0;
        for (var i = 0; i < source.Length; i++)
        {
            var c = source[i];

            // NFKC
            bool untouched;
            if (c < 0x0080)
            {
                untouched = isAsciiUntouched;
            }
            else if ((c >= 0x4E00) && (c <= 0x9FFF))
            {
                untouched = true;
            }
            else if (((c >= 0x3041) && (c <= 0x3096)) || ((c >= 0x30A1) && (c <= 0x30FA)))
            {
                untouched = isKanaUntouched;
            }
            else if ((c >= 0xFF01) && (c <= 0xFF5E))
            {
                c = (char)(c - 0xFEE0);
                untouched = isAsciiUntouched;
            }
            else if ((c >= 0xFF61) && (c <= 0xFF9D))
            {
                var next = i < source.Length - 1 ? source[i + 1] : (char)0;
                var written = 0;
                HankanaToKatakana(c, next, ref i, kana, ref written);
                c = kana[0];
                untouched = isKanaUntouched;
            }
            else if (c == 0x3000)
            {
                c = ' ';
                untouched = isAsciiUntouched;
            }
            else if (IsNfkcInert(c))
            {
                untouched = false;
            }
            else
            {
                return -1;
            }

            if (untouched)
            {
                buffer[pos++] = c;
                continue;
            }

            // Space
            if (isSpaceToWide && (c == ' '))
            {
                buffer[pos++] = '　';
                continue;
            }

            // Numeric
            if (isNumericToWide && NumericToWide(c, buffer, ref pos))
            {
                continue;
            }

            // Roman
            if (isRomanToWide && RomanToWide(c, buffer, ref pos))
            {
                continue;
            }

            // Ascii
            if (isAsciiToNarrow && AsciiToNarrow(c, buffer, ref pos))
            {
                continue;
            }

            if (isAsciiToWide && AsciiToWide(c, buffer, ref pos))
            {
                continue;
            }

            // Katakana/Hiragana
            if (isKatakanaToHiragana && KatakanaToHiragana(c, buffer, ref pos))
            {
                continue;
            }

            if (isHiraganaToKatakana && HiraganaToKatakana(c, buffer, ref pos))
            {
                continue;
            }

            // Hankana/Katakana
            if (isKatakanaToHankana && KatakanaToHankana(c, buffer, ref pos))
            {
                continue;
            }

            // Hankana/Hiragana
            if (isHiraganaToHankana && HiraganaToHankana(c, buffer, ref pos))
            {
                continue;
            }

            buffer[pos++] = c;
        }

        return pos;
    }

    private static bool IsNfkcInert(char c)
    {
        var ranges = KanaNfkcData.InertRanges;
        var low = 0;
        var high = (ranges.Length / 2) - 1;
        while (low <= high)
        {
            var middle = (low + high) >> 1;
            if (c < ranges[middle * 2])
            {
                high = middle - 1;
            }
            else if (c > ranges[(middle * 2) + 1])
            {
                low = middle + 1;
            }
            else
            {
                return true;
            }
        }

        return false;
    }

    // ASCII

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool AsciiToNarrow(char c, Span<char> buffer, ref int pos)
    {
        if (c < 0xFF01)
        {
            switch (c)
            {
                // ‘’
                case '\u2018' or '\u2019':
                    buffer[pos++] = '\'';
                    return true;
                // “”
                case '\u201C' or '\u201D':
                    buffer[pos++] = '"';
                    return true;
                // − (the same JIS character as －)
                case '\u2212':
                    buffer[pos++] = '-';
                    return true;
                // 〜 (the same JIS character as ～)
                case '\u301C':
                    buffer[pos++] = '~';
                    return true;
                default:
                    return false;
            }
        }

        // ！-／
        if (c <= 0xFF0F)
        {
            buffer[pos++] = (char)(c - 0xFEE0);
            return true;
        }

        // ：-＠
        if (c < 0xFF1A)
        {
            return false;
        }

        if (c <= 0xFF20)
        {
            buffer[pos++] = (char)(c - 0xFEE0);
            return true;
        }

        // ［-｀
        if (c < 0xFF3B)
        {
            return false;
        }

        if (c <= 0xFF40)
        {
            buffer[pos++] = (char)(c - 0xFEE0);
            return true;
        }

        // ｛-～
        if (c < 0xFF5B)
        {
            return false;
        }

        if (c <= 0xFF5E)
        {
            buffer[pos++] = (char)(c - 0xFEE0);
            return true;
        }

        // ￣
        if (c == 0xFFE3)
        {
            buffer[pos++] = '~';
            return true;
        }

        // ￥
        if (c == 0xFFE5)
        {
            buffer[pos++] = '\\';
            return true;
        }

        return false;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool AsciiToWide(char c, Span<char> buffer, ref int pos)
    {
        // !"#$%&'()*+,-./
        if (c < 0x0021)
        {
            return false;
        }

        if (c <= 0x002F)
        {
            buffer[pos++] = "！”＃＄％＆’（）＊＋，－．／"[c - 0x0021];
            return true;
        }

        // :;<=>?@
        if (c < 0x003A)
        {
            return false;
        }

        if (c <= 0x0040)
        {
            buffer[pos++] = "：；＜＝＞？＠"[c - 0x003A];
            return true;
        }

        // [\]^_`
        if (c < 0x005B)
        {
            return false;
        }

        if (c <= 0x0060)
        {
            buffer[pos++] = "［￥］＾＿｀"[c - 0x005B];
            return true;
        }

        // {|}~
        if (c < 0x007B)
        {
            return false;
        }

        if (c <= 0x007E)
        {
            buffer[pos++] = "｛｜｝～"[c - 0x007B];
            return true;
        }

        // ¥
        if (c == 0x00A5)
        {
            buffer[pos++] = '￥';
            return true;
        }

        return false;
    }

    // Numeric

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool NumericToNarrow(char c, Span<char> buffer, ref int pos)
    {
        // ０-９
        if ((c >= 0xFF10) && (c <= 0xFF19))
        {
            buffer[pos++] = (char)(c - 0xFEE0);
            return true;
        }

        return false;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool NumericToWide(char c, Span<char> buffer, ref int pos)
    {
        // 0-9
        if ((c >= 0x0030) && (c <= 0x0039))
        {
            buffer[pos++] = (char)(c + 0xFEE0);
            return true;
        }

        return false;
    }

    // Roman

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool RomanToNarrow(char c, Span<char> buffer, ref int pos)
    {
        // Ａ-Ｚ
        if (c < 0xFF21)
        {
            return false;
        }

        if (c <= 0xFF3A)
        {
            buffer[pos++] = (char)(c - 0xFEE0);
            return true;
        }

        // ａ-ｚ
        if (c < 0xFF41)
        {
            return false;
        }

        if (c <= 0xFF5A)
        {
            buffer[pos++] = (char)(c - 0xFEE0);
            return true;
        }

        return false;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool RomanToWide(char c, Span<char> buffer, ref int pos)
    {
        // A-Z
        if (c < 0x0041)
        {
            return false;
        }

        if (c <= 0x005A)
        {
            buffer[pos++] = (char)(c + 0xFEE0);
            return true;
        }

        // a-z
        if (c < 0x0061)
        {
            return false;
        }

        if (c <= 0x007A)
        {
            buffer[pos++] = (char)(c + 0xFEE0);
            return true;
        }

        return false;
    }

    // Hiragana/Katakana

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool KatakanaToHiragana(char c, Span<char> buffer, ref int pos)
    {
        // ァ-ヶ
        if (c < 0x30A1)
        {
            return false;
        }

        if (c <= 0x30F6)
        {
            buffer[pos++] = (char)(c - 0x0060);
            return true;
        }

        // 踊り字
        if ((c == 0x30FD) || (c == 0x30FE))
        {
            buffer[pos++] = (char)(c - 0x0060);
            return true;
        }

        // ヷ(0x30F7)、ヺ(0x30FA)対象外

        return false;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool HiraganaToKatakana(char c, Span<char> buffer, ref int pos)
    {
        // ぁ-ゖ
        if (c < 0x3041)
        {
            return false;
        }

        if (c <= 0x3096)
        {
            buffer[pos++] = (char)(c + 0x0060);
            return true;
        }

        // 踊り字
        if ((c == 0x309D) || (c == 0x309E))
        {
            buffer[pos++] = (char)(c + 0x0060);
            return true;
        }

        // ヷ(0x30F7)、ヺ(0x30FA)対象外

        return false;
    }

    // Hankana/Katakana

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool KatakanaToHankana(char c, Span<char> buffer, ref int pos)
    {
        // ァ-ヶ
        if ((c >= 0x30A1) && (c <= 0x30F6))
        {
            var index = c - 0x30A1;

            var c1 = ToHankana[index];
            if (c1 != ' ')
            {
                buffer[pos++] = c1;
            }
            else
            {
                buffer[pos++] = c;
            }

            var c2 = ToHankanaType[index];
            if (c2 != ' ')
            {
                buffer[pos++] = c2;
            }

            return true;
        }

        // ヷ
        if (c == 0x30F7)
        {
            buffer[pos++] = 'ﾜ';
            buffer[pos++] = 'ﾞ';
            return true;
        }

        // ヺ
        if (c == 0x30FA)
        {
            buffer[pos++] = 'ｦ';
            buffer[pos++] = 'ﾞ';
            return true;
        }

        return KanaSymbolToNarrow(c, buffer, ref pos);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool HankanaToKatakana(char c, char next, ref int index, Span<char> buffer, ref int pos)
    {
        if (next == 'ﾞ')
        {
            // ｶ-ﾄ
            if ((c >= 0xFF76) && (c <= 0xFF84))
            {
                buffer[pos++] = "ガギグゲゴザジズゼゾダヂヅデド"[c - 0xFF76];
                index++;
                return true;
            }

            // ﾊ-ﾎ
            if ((c >= 0xFF8A) && (c <= 0xFF8E))
            {
                buffer[pos++] = "バビブベボ"[c - 0xFF8A];
                index++;
                return true;
            }

            // ｳ
            if (c == 0xFF73)
            {
                buffer[pos++] = 'ヴ';
                index++;
                return true;
            }

            // ﾜ
            if (c == 0xFF9C)
            {
                buffer[pos++] = '\u30f7';
                index++;
                return true;
            }

            // ｦ
            if (c == 0xFF66)
            {
                buffer[pos++] = '\u30fa';
                index++;
                return true;
            }
        }

        if (next == 'ﾟ')
        {
            // ﾊ-ﾎ
            if ((c >= 0xFF8A) && (c <= 0xFF8E))
            {
                buffer[pos++] = "パピプペポ"[c - 0xFF8A];
                index++;
                return true;
            }
        }

        // ｦ-ﾟ
        if ((c >= 0xFF66) && (c <= 0xFF9F))
        {
            buffer[pos++] = ToKatakana[c - 0xFF66];
            return true;
        }

        return HankanaSymbolToWide(c, buffer, ref pos);
    }

    // Hankana/Hiragana

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool HiraganaToHankana(char c, Span<char> buffer, ref int pos)
    {
        // ぁ-ゖ
        if ((c >= 0x3041) && (c <= 0x3096))
        {
            var index = c - 0x3041;

            var c1 = ToHankana[index];
            if (c1 != ' ')
            {
                buffer[pos++] = c1;
            }
            else
            {
                buffer[pos++] = c;
            }

            var c2 = ToHankanaType[index];
            if (c2 != ' ')
            {
                buffer[pos++] = c2;
            }

            return true;
        }

        // ヷ(ひらがなオプションでも実行)
        if (c == 0x30F7)
        {
            buffer[pos++] = 'ﾜ';
            buffer[pos++] = 'ﾞ';
            return true;
        }

        // ヺ(ひらがなオプションでも実行)
        if (c == 0x30FA)
        {
            buffer[pos++] = 'ｦ';
            buffer[pos++] = 'ﾞ';
            return true;
        }

        return KanaSymbolToNarrow(c, buffer, ref pos);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool HankanaToHiragana(char c, char next, ref int index, Span<char> buffer, ref int pos)
    {
        if (next == 'ﾞ')
        {
            // ｶ-ﾄ
            if ((c >= 0xFF76) && (c <= 0xFF84))
            {
                buffer[pos++] = "がぎぐげござじずぜぞだぢづでど"[c - 0xFF76];
                index++;
                return true;
            }

            // ﾊ-ﾎ
            if ((c >= 0xFF8A) && (c <= 0xFF8E))
            {
                buffer[pos++] = "ばびぶべぼ"[c - 0xFF8A];
                index++;
                return true;
            }

            // ｳ
            if (c == 0xFF73)
            {
                buffer[pos++] = '\u3094';
                index++;
                return true;
            }

            // ﾜ(カタカナへ変換)
            if (c == 0xFF9C)
            {
                buffer[pos++] = '\u30f7';
                index++;
                return true;
            }

            // ｦ(カタカナへ変換)
            if (c == 0xFF66)
            {
                buffer[pos++] = '\u30fa';
                index++;
                return true;
            }
        }

        if (next == 'ﾟ')
        {
            // ﾊ-ﾎ
            if ((c >= 0xFF8A) && (c <= 0xFF8E))
            {
                buffer[pos++] = "ぱぴぷぺぽ"[c - 0xFF8A];
                index++;
                return true;
            }
        }

        // ｦ-ﾟ
        if ((c >= 0xFF66) && (c <= 0xFF9F))
        {
            buffer[pos++] = ToHiragana[c - 0xFF66];
            return true;
        }

        return HankanaSymbolToWide(c, buffer, ref pos);
    }

    // Kana common

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool KanaSymbolToNarrow(char c, Span<char> buffer, ref int pos)
    {
        if (c == 'ー')
        {
            buffer[pos++] = 'ｰ';
            return true;
        }

        if (c == '。')
        {
            buffer[pos++] = '｡';
            return true;
        }

        if (c == '「')
        {
            buffer[pos++] = '｢';
            return true;
        }

        if (c == '」')
        {
            buffer[pos++] = '｣';
            return true;
        }

        if (c == '、')
        {
            buffer[pos++] = '､';
            return true;
        }

        if (c == '・')
        {
            buffer[pos++] = '･';
            return true;
        }

        if ((c == '゛') || (c == '\u3099'))
        {
            buffer[pos++] = 'ﾞ';
            return true;
        }

        if ((c == '゜') || (c == '\u309A'))
        {
            buffer[pos++] = 'ﾟ';
            return true;
        }

        return false;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool HankanaSymbolToWide(char c, Span<char> buffer, ref int pos)
    {
        if ((c >= 0xFF61) && (c <= 0xFF65))
        {
            buffer[pos++] = "。「」、・"[c - 0xFF61];
            return true;
        }

        return false;
    }
}

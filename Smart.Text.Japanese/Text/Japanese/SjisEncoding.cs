namespace Smart.Text.Japanese;

using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Text;

public static class SjisEncoding
{
#pragma warning disable IDE0032
    private static readonly Encoding Encoding = CreateEncoding();

    public static Encoding Instance
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => Encoding;
    }
#pragma warning restore IDE0032

    private static Encoding CreateEncoding()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        return Encoding.GetEncoding("Shift_JIS");
    }

    // Shortcut

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static int GetByteCount(char[] chars) => Encoding.GetByteCount(chars);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static int GetByteCount(string s)
    {
        ArgumentNullException.ThrowIfNull(s);
        return GetByteCount(s.AsSpan());
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static int GetByteCount(char[] chars, int index, int count) => Encoding.GetByteCount(chars, index, count);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static int GetByteCount(string s, int index, int count) => Encoding.GetByteCount(s, index, count);

    // ReSharper disable once RedundantUnsafeContext
#pragma warning disable IDE0380
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static unsafe int GetByteCount(char* chars, int count) => Encoding.GetByteCount(chars, count);
#pragma warning restore IDE0380

    public static int GetByteCount(ReadOnlySpan<char> chars)
    {
        _ = Encoding;

        var count = chars.Length;
        foreach (var c in chars)
        {
            count += SjisData.GetFlags(c) >> 1;
        }

        return count;
    }

    public static byte[] GetBytes(char[] chars) => Encoding.GetBytes(chars);

    public static byte[] GetBytes(char[] chars, int index, int count) => Encoding.GetBytes(chars, index, count);

    public static int GetBytes(char[] chars, int charIndex, int charCount, byte[] bytes, int byteIndex) => Encoding.GetBytes(chars, charIndex, charCount, bytes, byteIndex);

    public static byte[] GetBytes(string s) => Encoding.GetBytes(s);

    public static byte[] GetBytes(string s, int index, int count) => Encoding.GetBytes(s, index, count);

    public static int GetBytes(string s, int charIndex, int charCount, byte[] bytes, int byteIndex) => Encoding.GetBytes(s, charIndex, charCount, bytes, byteIndex);

    // ReSharper disable once RedundantUnsafeContext
#pragma warning disable IDE0380
    public static unsafe int GetBytes(char* chars, int charCount, byte* bytes, int byteCount) => Encoding.GetBytes(chars, charCount, bytes, byteCount);
#pragma warning restore IDE0380

    public static int GetBytes(ReadOnlySpan<char> chars, Span<byte> bytes) => Encoding.GetBytes(chars, bytes);

    public static int GetCharCount(byte[] bytes) => Encoding.GetCharCount(bytes);

    public static int GetCharCount(byte[] bytes, int index, int count) => Encoding.GetCharCount(bytes, index, count);

    // ReSharper disable once RedundantUnsafeContext
#pragma warning disable IDE0380
    public static unsafe int GetCharCount(byte* bytes, int count) => Encoding.GetCharCount(bytes, count);
#pragma warning restore IDE0380

    public static int GetCharCount(ReadOnlySpan<byte> bytes) => Encoding.GetCharCount(bytes);

    public static char[] GetChars(byte[] bytes) => Encoding.GetChars(bytes);

    public static char[] GetChars(byte[] bytes, int index, int count) => Encoding.GetChars(bytes, index, count);

    public static int GetChars(byte[] bytes, int byteIndex, int byteCount, char[] chars, int charIndex) => Encoding.GetChars(bytes, byteIndex, byteCount, chars, charIndex);

    // ReSharper disable once RedundantUnsafeContext
#pragma warning disable IDE0380
    public static unsafe int GetChars(byte* bytes, int byteCount, char* chars, int charCount) => Encoding.GetChars(bytes, byteCount, chars, charCount);
#pragma warning restore IDE0380

    public static int GetChars(ReadOnlySpan<byte> bytes, Span<char> chars) => Encoding.GetChars(bytes, chars);

    // ReSharper disable once RedundantUnsafeContext
#pragma warning disable IDE0380
    public static unsafe string GetString(byte* bytes, int byteCount) => Encoding.GetString(bytes, byteCount);
#pragma warning restore IDE0380

    public static string GetString(ReadOnlySpan<byte> bytes) => Encoding.GetString(bytes);

    public static string GetString(byte[] bytes) => Encoding.GetString(bytes);

    public static string GetString(byte[] bytes, int index, int count) => Encoding.GetString(bytes, index, count);

    // Check

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsEncodable(char c) => (SjisData.GetFlags(c) & SjisData.Encodable) != 0;

    public static bool IsEncodable(ReadOnlySpan<char> chars)
    {
        foreach (var c in chars)
        {
            if (!IsEncodable(c))
            {
                return false;
            }
        }

        return true;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsFullWidth(char c) => SjisData.GetFlags(c) == (SjisData.Encodable | SjisData.DoubleByte);

    public static bool IsFullWidth(ReadOnlySpan<char> chars)
    {
        foreach (var c in chars)
        {
            if (!IsFullWidth(c))
            {
                return false;
            }
        }

        return true;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsHalfWidth(char c) => SjisData.GetFlags(c) == SjisData.Encodable;

    public static bool IsHalfWidth(ReadOnlySpan<char> chars)
    {
        foreach (var c in chars)
        {
            if (!IsHalfWidth(c))
            {
                return false;
            }
        }

        return true;
    }

    // Calc

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsSingleByte(char c) => (c <= 0x80) || ((SjisData.GetFlags(c) & SjisData.DoubleByte) == 0);

    // Fixed bytes

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static byte[] GetFixedBytes(ReadOnlySpan<char> chars, int byteCount, FixedAlignment alignment)
    {
        var bytes = new byte[byteCount];
        GetFixedBytes(chars, bytes, alignment, 0x20);
        return bytes;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static byte[] GetFixedBytes(ReadOnlySpan<char> chars, int byteCount, byte padding)
    {
        var bytes = new byte[byteCount];
        GetFixedBytes(chars, bytes, FixedAlignment.Left, padding);
        return bytes;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static byte[] GetFixedBytes(ReadOnlySpan<char> chars, int byteCount, FixedAlignment alignment, byte padding)
    {
        var bytes = new byte[byteCount];
        GetFixedBytes(chars, bytes, alignment, padding);
        return bytes;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void GetFixedBytes(ReadOnlySpan<char> chars, Span<byte> bytes, FixedAlignment alignment) =>
        GetFixedBytes(chars, bytes, alignment, 0x20);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void GetFixedBytes(ReadOnlySpan<char> chars, Span<byte> bytes, byte padding) =>
        GetFixedBytes(chars, bytes, FixedAlignment.Left, padding);

    public static void GetFixedBytes(ReadOnlySpan<char> chars, Span<byte> bytes, FixedAlignment alignment, byte padding)
    {
        if (chars.IsEmpty)
        {
            bytes.Fill(padding);
            return;
        }

        var sourceLength = CalcLimitLength(chars, bytes.Length, out var byteCount);
        var offset = CalcOffset(bytes.Length, byteCount, alignment);
        Encoding.GetBytes(chars[..sourceLength], bytes.Slice(offset, byteCount));

        bytes[..offset].Fill(padding);
        bytes[(offset + byteCount)..].Fill(padding);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static int CalcOffset(int length, int count, FixedAlignment alignment) =>
        alignment switch
        {
            FixedAlignment.Left => 0,
            FixedAlignment.Right => length - count,
            _ => (length - count) / 2
        };

    // Split

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int CalcLimitLength(ReadOnlySpan<char> chars, int limit) =>
        chars.Length <= (limit >> 1) ? chars.Length : CalcLimitLength(chars, limit, out _);

    private static int CalcLimitLength(ReadOnlySpan<char> chars, int limit, out int byteCount)
    {
        var length = 0;
        var remaining = limit;
        while (length < chars.Length)
        {
            var c = chars[length];
            var size = c <= 0x7F ? 1 : 1 + (SjisData.GetFlags(c) >> 1);
            if (size > remaining)
            {
                break;
            }

            remaining -= size;
            length++;
        }

        if ((length > 0) && (length < chars.Length) && Char.IsSurrogatePair(chars[length - 1], chars[length]))
        {
            length--;
            remaining++;
        }

        byteCount = limit - remaining;
        return length;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string GetLimitString(string str, int byteCount)
    {
        return String.IsNullOrEmpty(str) ? str : str[..CalcLimitLength(str, byteCount)];
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string GetLimitString(string str, int offset, int byteCount)
    {
        return String.IsNullOrEmpty(str) ? str : str.Substring(offset, CalcLimitLength(str.AsSpan(offset), byteCount));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ReadOnlySpan<char> GetLimitString(ReadOnlySpan<char> chars, int byteCount)
    {
        return chars.IsEmpty ? chars : chars[..CalcLimitLength(chars, byteCount)];
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static SjisSplitEnumerator SplitLimitString(ReadOnlySpan<char> chars, int byteCount) =>
        new(chars, byteCount, false);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static SjisSplitEnumerator SplitLimitString(string str, int byteCount) =>
        SplitLimitString(str, 0, byteCount);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static SjisSplitEnumerator SplitLimitString(string str, int offset, int byteCount)
    {
        if ((uint)offset > (uint)str.Length)
        {
            ThrowOffsetOutOfRange();
        }

        return SplitLimitString(str.AsSpan(offset), byteCount);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static SjisSplitEnumerator SplitLimitStringStrict(ReadOnlySpan<char> chars, int byteCount) =>
        new(chars, byteCount, true);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static SjisSplitEnumerator SplitLimitStringStrict(string str, int byteCount) =>
        SplitLimitStringStrict(str, 0, byteCount);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static SjisSplitEnumerator SplitLimitStringStrict(string str, int offset, int byteCount)
    {
        if ((uint)offset > (uint)str.Length)
        {
            ThrowOffsetOutOfRange();
        }

        return SplitLimitStringStrict(str.AsSpan(offset), byteCount);
    }

    // ReSharper disable once NotResolvedInText
    [DoesNotReturn]
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void ThrowOffsetOutOfRange() => throw new ArgumentOutOfRangeException("offset");

    [DoesNotReturn]
    [MethodImpl(MethodImplOptions.NoInlining)]
    internal static void ThrowByteCountOutOfRange(int byteCount) =>
        throw new ArgumentOutOfRangeException(nameof(byteCount), byteCount, "The next character does not fit in 'byteCount'.");
}

public ref struct SjisSplitEnumerator
{
    private readonly int byteCount;

    private readonly bool strict;

    private ReadOnlySpan<char> remaining;

    public ReadOnlySpan<char> Current { get; private set; }

    internal SjisSplitEnumerator(ReadOnlySpan<char> chars, int byteCount, bool strict)
    {
        remaining = chars;
        this.byteCount = byteCount;
        this.strict = strict;
        Current = default;
    }

    public readonly SjisSplitEnumerator GetEnumerator() => this;

    public bool MoveNext()
    {
        if (remaining.IsEmpty)
        {
            return false;
        }

        var length = SjisEncoding.CalcLimitLength(remaining, byteCount);
        if (length == 0)
        {
            if (strict)
            {
                SjisEncoding.ThrowByteCountOutOfRange(byteCount);
            }

            return false;
        }

        Current = remaining[..length];
        remaining = remaining[length..];
        return true;
    }
}

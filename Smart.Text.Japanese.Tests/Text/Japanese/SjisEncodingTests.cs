namespace Smart.Text.Japanese;

using System.Text;

public sealed class SjisEncodingTests
{
    private static readonly string[] Parts = ["A", "\u0000", "ｱ", "あ", "漢", "\uE000", "頰", "©", "¥", "\u3094", "«", "\uD83D", "\uDE00", "\uD83D\uDE00", "\uD842\uDFB7", "\uFFFF"];

    // Byte count

    [Fact]
    public void GetByteCountMatchesEncodingForEveryCharacter()
    {
        var chars = new char[1];
        for (var i = 0; i <= Char.MaxValue; i++)
        {
            chars[0] = (char)i;
            var expected = SjisEncoding.Instance.GetByteCount(chars);

            Assert.True(expected == SjisEncoding.GetByteCount(chars.AsSpan()), $"U+{i:X4}");
            Assert.True(expected == SjisEncoding.GetByteCount(new string(chars)), $"U+{i:X4}");
        }
    }

    [Fact]
    public void GetByteCountRejectsNull()
    {
        var expected = Assert.Throws<ArgumentNullException>(static () => SjisEncoding.Instance.GetByteCount((string)null!));
        var actual = Assert.Throws<ArgumentNullException>(static () => SjisEncoding.GetByteCount((string)null!));
        Assert.Equal(expected.ParamName, actual.ParamName);
    }

    // Check

    [Fact]
    public void CheckMatchesEncodingForEveryCharacter()
    {
        var strict = CreateStrictEncoding();
        var chars = new char[1];
        for (var i = 0; i <= Char.MaxValue; i++)
        {
            chars[0] = (char)i;
            var count = strict.GetByteCount(chars);

            Assert.True((count != 0) == SjisEncoding.IsEncodable(chars[0]), $"U+{i:X4}");
            Assert.True((count == 2) == SjisEncoding.IsFullWidth(chars[0]), $"U+{i:X4}");
            Assert.True((count == 1) == SjisEncoding.IsHalfWidth(chars[0]), $"U+{i:X4}");
            Assert.True((count != 0) == SjisEncoding.IsEncodable(chars), $"U+{i:X4}");
            Assert.True((count == 2) == SjisEncoding.IsFullWidth(chars), $"U+{i:X4}");
            Assert.True((count == 1) == SjisEncoding.IsHalfWidth(chars), $"U+{i:X4}");
        }
    }

    [Fact]
    public void CheckMatchesEncodingForMixedText()
    {
        var parts = Parts;
        var strict = CreateStrictEncoding();
        var size = parts.Length;
        for (var i = 0; i < size * size * size * size; i++)
        {
            var text = parts[i % size] + parts[(i / size) % size] + parts[(i / (size * size)) % size] + parts[i / (size * size * size)];
            var counts = text.Select(c => strict.GetByteCount([c])).ToArray();

            Assert.Equal(SjisEncoding.Instance.GetByteCount(text), SjisEncoding.GetByteCount(text));
            Assert.Equal(Array.TrueForAll(counts, static x => x != 0), SjisEncoding.IsEncodable(text));
            Assert.Equal(Array.TrueForAll(counts, static x => x == 2), SjisEncoding.IsFullWidth(text));
            Assert.Equal(Array.TrueForAll(counts, static x => x == 1), SjisEncoding.IsHalfWidth(text));
        }
    }

    [Theory]
    [InlineData("", 0, true, true, true)]
    [InlineData("Aｱ", 2, true, false, true)]
    [InlineData("あア漢", 6, true, true, false)]
    [InlineData("Aあ", 3, true, false, false)]
    [InlineData("頰", 1, false, false, false)]
    [InlineData("©", 1, false, false, false)]
    [InlineData("¥", 1, false, false, false)]
    [InlineData("\u3094", 2, false, false, false)]
    [InlineData("«»", 4, false, false, false)]
    [InlineData("😀", 2, false, false, false)]
    [InlineData("あ頰", 3, false, false, false)]
    [InlineData("\uE000\uE757", 4, true, true, false)]
    [InlineData("\u0000\u007F", 2, true, false, true)]
    public void CheckText(string text, int byteCount, bool encodable, bool fullWidth, bool halfWidth)
    {
        Assert.Equal(byteCount, SjisEncoding.GetByteCount(text));
        Assert.Equal(encodable, SjisEncoding.IsEncodable(text));
        Assert.Equal(fullWidth, SjisEncoding.IsFullWidth(text));
        Assert.Equal(halfWidth, SjisEncoding.IsHalfWidth(text));
    }

    [Fact]
    public void CheckUnpairedSurrogate()
    {
        foreach (var text in new[] { "\uD83D", "\uDE00\uD83D" })
        {
            Assert.Equal(text.Length, SjisEncoding.GetByteCount(text));
            Assert.False(SjisEncoding.IsEncodable(text));
            Assert.False(SjisEncoding.IsFullWidth(text));
            Assert.False(SjisEncoding.IsHalfWidth(text));
        }
    }

    [Fact]
    public void CheckSlicedSurrogatePair()
    {
        var text = "あ😀あ".AsSpan();

        Assert.Equal(3, SjisEncoding.GetByteCount(text[..2]));
        Assert.False(SjisEncoding.IsEncodable(text[..2]));
        Assert.Equal(3, SjisEncoding.GetByteCount(text[2..]));
        Assert.False(SjisEncoding.IsEncodable(text[2..]));
        Assert.True(SjisEncoding.IsFullWidth(text[3..]));
    }

    [Fact]
    public void CheckNullAsEmpty()
    {
        string? text = null;

        Assert.True(SjisEncoding.IsEncodable(text));
        Assert.True(SjisEncoding.IsFullWidth(text));
        Assert.True(SjisEncoding.IsHalfWidth(text));
    }

    private static Encoding CreateStrictEncoding()
    {
        var encoding = (Encoding)SjisEncoding.Instance.Clone();
        encoding.EncoderFallback = new EncoderReplacementFallback(string.Empty);
        return encoding;
    }

    // Calc

    [Fact]
    public void IsSingleByte()
    {
        // ASCII is single byte
        Assert.True(SjisEncoding.IsSingleByte('A'));

        // Half-width kana (U+FF61 - U+FF9F) is single byte in Shift-JIS
        Assert.True(SjisEncoding.IsSingleByte('｡'));
        Assert.True(SjisEncoding.IsSingleByte('ｱ'));
        Assert.True(SjisEncoding.IsSingleByte('ﾟ'));

        // Just outside the half-width kana range becomes a single '?'
        Assert.True(SjisEncoding.IsSingleByte('｠'));
        Assert.True(SjisEncoding.IsSingleByte('ﾠ'));

        // Full-width is not single byte
        Assert.False(SjisEncoding.IsSingleByte('あ'));

        // The predicate matches the actual Shift-JIS byte count
        Assert.Equal(1, SjisEncoding.GetByteCount("ｱ"));
        Assert.Equal(2, SjisEncoding.GetByteCount("あ"));
        Assert.Equal(2, SjisEncoding.GetByteCount("ｶﾞ"));
    }

    [Fact]
    public void IsSingleByteMatchesByteCountForEveryCharacter()
    {
        for (var i = 0; i <= Char.MaxValue; i++)
        {
            var c = (char)i;
            Assert.True((SjisEncoding.Instance.GetByteCount([c]) == 1) == SjisEncoding.IsSingleByte(c), $"U+{i:X4}");
        }
    }

    // Fixed bytes

    [Fact]
    public void FixedAlignmentLeft()
    {
        // Left align keeps the content at the head and pads on the right
        Assert.Equal(SjisEncoding.GetBytes("あ "), SjisEncoding.GetFixedBytes("あ", 3, FixedAlignment.Left));
        Assert.Equal(SjisEncoding.GetBytes("あA "), SjisEncoding.GetFixedBytes("あA", 4, FixedAlignment.Left));
        Assert.Equal(SjisEncoding.GetBytes("Aあ "), SjisEncoding.GetFixedBytes("Aあ", 4, FixedAlignment.Left));
        Assert.Equal(SjisEncoding.GetBytes("A "), SjisEncoding.GetFixedBytes("Aあ", 2, FixedAlignment.Left));   // 2-byte あ does not fit in the remaining 1 byte
    }

    [Fact]
    public void FixedAlignmentRight()
    {
        // Right align keeps the content at the tail and pads on the left
        Assert.Equal(SjisEncoding.GetBytes(" あ"), SjisEncoding.GetFixedBytes("あ", 3, FixedAlignment.Right));
        Assert.Equal(SjisEncoding.GetBytes(" あA"), SjisEncoding.GetFixedBytes("あA", 4, FixedAlignment.Right));
        Assert.Equal(SjisEncoding.GetBytes(" Aあ"), SjisEncoding.GetFixedBytes("Aあ", 4, FixedAlignment.Right));
        Assert.Equal(SjisEncoding.GetBytes("あ"), SjisEncoding.GetFixedBytes("あ", 2, FixedAlignment.Right));   // exact fit, no padding
    }

    [Fact]
    public void FixedAlignmentCenter()
    {
        // Center align pads on both sides; an odd padding byte goes to the right
        Assert.Equal(SjisEncoding.GetBytes(" あ "), SjisEncoding.GetFixedBytes("あ", 4, FixedAlignment.Center));
        Assert.Equal(SjisEncoding.GetBytes(" あ  "), SjisEncoding.GetFixedBytes("あ", 5, FixedAlignment.Center));   // odd padding => extra byte on the right
        Assert.Equal(SjisEncoding.GetBytes("  あ  "), SjisEncoding.GetFixedBytes("あ", 6, FixedAlignment.Center));
        Assert.Equal(SjisEncoding.GetBytes("あA "), SjisEncoding.GetFixedBytes("あA", 4, FixedAlignment.Center));
        Assert.Equal(SjisEncoding.GetBytes(" あA "), SjisEncoding.GetFixedBytes("あA", 5, FixedAlignment.Center));
        Assert.Equal(SjisEncoding.GetBytes(" あA  "), SjisEncoding.GetFixedBytes("あA", 6, FixedAlignment.Center));
        Assert.Equal(SjisEncoding.GetBytes("Aあ "), SjisEncoding.GetFixedBytes("Aあ", 4, FixedAlignment.Center));
        Assert.Equal(SjisEncoding.GetBytes(" Aあ "), SjisEncoding.GetFixedBytes("Aあ", 5, FixedAlignment.Center));
        Assert.Equal(SjisEncoding.GetBytes(" Aあ  "), SjisEncoding.GetFixedBytes("Aあ", 6, FixedAlignment.Center));
        Assert.Equal(SjisEncoding.GetBytes("A "), SjisEncoding.GetFixedBytes("Aあ", 2, FixedAlignment.Center));   // 2-byte あ does not fit in the remaining 1 byte
    }

    [Fact]
    public void Fill()
    {
        // Left align: single-byte "A" with the remaining width filled by the padding
        Assert.Equal(SjisEncoding.GetBytes("A "), SjisEncoding.GetFixedBytes("A", 2, FixedAlignment.Left));
        Assert.Equal(SjisEncoding.GetBytes("A  "), SjisEncoding.GetFixedBytes("A", 3, FixedAlignment.Left));
        Assert.Equal(SjisEncoding.GetBytes("A   "), SjisEncoding.GetFixedBytes("A", 4, FixedAlignment.Left));
        Assert.Equal(SjisEncoding.GetBytes("A    "), SjisEncoding.GetFixedBytes("A", 5, FixedAlignment.Left));
        Assert.Equal(SjisEncoding.GetBytes("A     "), SjisEncoding.GetFixedBytes("A", 6, FixedAlignment.Left));
        Assert.Equal(SjisEncoding.GetBytes("A      "), SjisEncoding.GetFixedBytes("A", 7, FixedAlignment.Left));
        Assert.Equal(SjisEncoding.GetBytes("A       "), SjisEncoding.GetFixedBytes("A", 8, FixedAlignment.Left));
        Assert.Equal(SjisEncoding.GetBytes("A        "), SjisEncoding.GetFixedBytes("A", 9, FixedAlignment.Left));
        Assert.Equal(SjisEncoding.GetBytes("A         "), SjisEncoding.GetFixedBytes("A", 10, FixedAlignment.Left));
    }

    [Fact]
    public void FixedAlignmentHankana()
    {
        // Half-width kana is a single byte in Shift-JIS, so ｱ(1) leaves padding within a fixed width
        Assert.Equal(SjisEncoding.GetBytes("ｱ  "), SjisEncoding.GetFixedBytes("ｱ", 3, FixedAlignment.Left));
        Assert.Equal(SjisEncoding.GetBytes("ｱA  "), SjisEncoding.GetFixedBytes("ｱA", 4, FixedAlignment.Left));
        Assert.Equal(SjisEncoding.GetBytes("Aｱ  "), SjisEncoding.GetFixedBytes("Aｱ", 4, FixedAlignment.Left));
        Assert.Equal(SjisEncoding.GetBytes("ｱあ "), SjisEncoding.GetFixedBytes("ｱあ", 4, FixedAlignment.Left));   // ｱ(1) + あ(2) + pad 1

        // Voiced half-width kana "ｶﾞ" is two single-byte characters (1 + 1)
        Assert.Equal(SjisEncoding.GetBytes("ｶﾞ  "), SjisEncoding.GetFixedBytes("ｶﾞ", 4, FixedAlignment.Left));

        // 2-byte あ does not fit in the remaining 1 byte
        Assert.Equal(SjisEncoding.GetBytes("ｱ "), SjisEncoding.GetFixedBytes("ｱあ", 2, FixedAlignment.Left));

        // Right / center alignment with half-width kana
        Assert.Equal(SjisEncoding.GetBytes("  ｱ"), SjisEncoding.GetFixedBytes("ｱ", 3, FixedAlignment.Right));
        Assert.Equal(SjisEncoding.GetBytes(" ｱ "), SjisEncoding.GetFixedBytes("ｱ", 3, FixedAlignment.Center));
    }

    [Fact]
    public void GetFixedBytesSpan()
    {
        // Span<byte> output overload (Left align, default padding)
        var left = new byte[4];
        SjisEncoding.GetFixedBytes("ｱあ", left, FixedAlignment.Left);
        Assert.Equal(SjisEncoding.GetBytes("ｱあ "), left);

        // Span<byte> output overload with a custom padding byte (Left align)
        var padded = new byte[4];
        SjisEncoding.GetFixedBytes("A", padded, (byte)'*');
        Assert.Equal(SjisEncoding.GetBytes("A***"), padded);

        // Span<byte> output overload with alignment and a custom padding byte
        var right = new byte[3];
        SjisEncoding.GetFixedBytes("A", right, FixedAlignment.Right, (byte)'*');
        Assert.Equal(SjisEncoding.GetBytes("**A"), right);

        // byte[]-returning custom padding overloads
        Assert.Equal(SjisEncoding.GetBytes("A***"), SjisEncoding.GetFixedBytes("A", 4, (byte)'*'));
        Assert.Equal(SjisEncoding.GetBytes("**A"), SjisEncoding.GetFixedBytes("A", 3, FixedAlignment.Right, (byte)'*'));
    }

    [Fact]
    public void GetFixedBytesTruncate()
    {
        // Exact fit: the characters that do not fit are dropped
        Assert.Equal(SjisEncoding.GetBytes("ABC"), SjisEncoding.GetFixedBytes("ABCDE", 3, FixedAlignment.Left));
        Assert.Equal(SjisEncoding.GetBytes("あい"), SjisEncoding.GetFixedBytes("あいう", 4, FixedAlignment.Left));

        // 2-byte う does not fit in the remaining 1 byte
        Assert.Equal(SjisEncoding.GetBytes("あい "), SjisEncoding.GetFixedBytes("あいう", 5, FixedAlignment.Left));
    }

    [Fact]
    public void GetFixedBytesUnmappable()
    {
        // 한 is outside Shift-JIS and becomes a single '?', and the padding fills the real remainder
        Assert.Equal(SjisEncoding.GetBytes("?a    "), SjisEncoding.GetFixedBytes("한a", 6, FixedAlignment.Left));
        Assert.Equal(SjisEncoding.GetBytes("    ?a"), SjisEncoding.GetFixedBytes("한a", 6, FixedAlignment.Right));
        Assert.Equal(SjisEncoding.GetBytes("  ?a  "), SjisEncoding.GetFixedBytes("한a", 6, FixedAlignment.Center));

        // A surrogate pair becomes "??"
        Assert.Equal(SjisEncoding.GetBytes("??a     "), SjisEncoding.GetFixedBytes("𠮷a", 8, FixedAlignment.Left));
    }

    [Fact]
    public void GetFixedBytesCountsUnencodableCharacters()
    {
        Assert.Equal(SjisEncoding.GetBytes("髙島屋?A"), SjisEncoding.GetFixedBytes("髙島屋頰A", 8, FixedAlignment.Left));
        Assert.Equal(SjisEncoding.GetBytes("?A"), SjisEncoding.GetFixedBytes("頰AB", 2, FixedAlignment.Right));
    }

    // Split

    [Fact]
    public void LimitMatchesEncodingForMixedText()
    {
        var size = Parts.Length;
        for (var i = 0; i < size * size * size; i++)
        {
            var text = Parts[i % size] + Parts[(i / size) % size] + Parts[i / (size * size)];
            for (var limit = 0; limit <= 7; limit++)
            {
                var length = text.Length;
                while ((SjisEncoding.Instance.GetByteCount(text[..length]) > limit) || IsInsidePair(text, length))
                {
                    length--;
                }

                Assert.Equal(text[..length], SjisEncoding.GetLimitString(text, limit));

                var bytes = SjisEncoding.Instance.GetBytes(text[..length]);
                var padding = limit - bytes.Length;
                Assert.Equal([.. bytes, .. Spaces(padding)], SjisEncoding.GetFixedBytes(text, limit, FixedAlignment.Left));
                Assert.Equal([.. Spaces(padding), .. bytes], SjisEncoding.GetFixedBytes(text, limit, FixedAlignment.Right));
                Assert.Equal([.. Spaces(padding / 2), .. bytes, .. Spaces(padding - (padding / 2))], SjisEncoding.GetFixedBytes(text, limit, FixedAlignment.Center));
            }
        }
    }

    private static bool IsInsidePair(string text, int length) =>
        (length > 0) && (length < text.Length) && Char.IsSurrogatePair(text, length - 1);

    private static IEnumerable<byte> Spaces(int count) => Enumerable.Repeat((byte)' ', count);

    [Fact]
    public void GetLimitString()
    {
        // "あAあAあA" (each あ is 2 bytes, each A is 1 byte)
        Assert.Equal(string.Empty, SjisEncoding.GetLimitString("あAあAあA", 0, 1));   // 2-byte あ does not fit in 1 byte
        Assert.Equal("あ", SjisEncoding.GetLimitString("あAあAあA", 0, 2));
        Assert.Equal("あA", SjisEncoding.GetLimitString("あAあAあA", 0, 3));
        Assert.Equal("あA", SjisEncoding.GetLimitString("あAあAあA", 0, 4));           // the next あ needs 2 bytes, only 1 is left
        Assert.Equal("あAあ", SjisEncoding.GetLimitString("あAあAあA", 0, 5));
        Assert.Equal("あAあA", SjisEncoding.GetLimitString("あAあAあA", 0, 6));
    }

    [Fact]
    public void GetLimitStringKeepsSurrogatePairs()
    {
        Assert.Equal("a", SjisEncoding.GetLimitString("a😀b", 2));
        Assert.Equal("a😀", SjisEncoding.GetLimitString("a😀b", 3));
        Assert.Equal("a😀b", SjisEncoding.GetLimitString("a😀b", 4));
        Assert.Equal("a", SjisEncoding.GetLimitString("a\uD83D", 1));
        Assert.Equal("a\uD83D", SjisEncoding.GetLimitString("a\uD83D", 3));
    }

    [Fact]
    public void SplitLimitStringKeepsSurrogatePairs()
    {
        var parts = new List<string>();
        foreach (var part in SjisEncoding.SplitLimitString("a😀b𠮷", 3))
        {
            parts.Add(part.ToString());
        }

        Assert.Equal(["a😀", "b𠮷"], parts);
    }

    [Fact]
    public void SplitLimitStringStopsAtACharacterThatDoesNotFit()
    {
        var parts = new List<string>();
        foreach (var part in SjisEncoding.SplitLimitString("Aあい", 1))
        {
            parts.Add(part.ToString());
        }

        Assert.Equal(["A"], parts);
    }

    [Fact]
    public void SplitLimitStringStrictThrowsAtACharacterThatDoesNotFit()
    {
        var parts = new List<string>();
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
        {
            foreach (var part in SjisEncoding.SplitLimitStringStrict("Aあい", 1))
            {
                parts.Add(part.ToString());
            }
        });

        Assert.Equal("byteCount", exception.ParamName);
        Assert.Equal(["A"], parts);

        Assert.Throws<ArgumentOutOfRangeException>(static () => Join(SjisEncoding.SplitLimitStringStrict("あ".AsSpan(), 1)));
        Assert.Throws<ArgumentOutOfRangeException>(static () => Join(SjisEncoding.SplitLimitStringStrict("Aあ", 1, 1)));
        Assert.Throws<ArgumentOutOfRangeException>(static () => Join(SjisEncoding.SplitLimitStringStrict("A", 0)));

        Assert.Equal(string.Empty, Join(SjisEncoding.SplitLimitString("あ".AsSpan(), 1)));
        Assert.Equal(string.Empty, Join(SjisEncoding.SplitLimitString("Aあ", 1, 1)));

        Assert.Equal("ｱA|あ", Join(SjisEncoding.SplitLimitStringStrict("ｱAあ", 2)));
        Assert.Equal("A|あ", Join(SjisEncoding.SplitLimitStringStrict("ｱAあ", 1, 2)));
        Assert.Equal("offset", Assert.Throws<ArgumentOutOfRangeException>(static () => Join(SjisEncoding.SplitLimitStringStrict("ｱAあ", 4, 2))).ParamName);

        // Nothing is lost
        Assert.Equal("A|B|C", Join(SjisEncoding.SplitLimitStringStrict("ABC", 1)));
        Assert.Equal(string.Empty, Join(SjisEncoding.SplitLimitStringStrict(string.Empty, 0)));
    }

    [Fact]
    public void FixedBytesKeepSurrogatePairs()
    {
        Assert.Equal(SjisEncoding.GetBytes("a "), SjisEncoding.GetFixedBytes("a😀", 2, FixedAlignment.Left));
        Assert.Equal(SjisEncoding.GetBytes("a😀"), SjisEncoding.GetFixedBytes("a😀", 3, FixedAlignment.Left));
    }

    [Fact]
    public void GetLimitStringHankana()
    {
        // "ｱAあ" (1 + 1 + 2 bytes)
        Assert.Equal(string.Empty, SjisEncoding.GetLimitString("ｱAあ", 0, 0));
        Assert.Equal("ｱ", SjisEncoding.GetLimitString("ｱAあ", 0, 1));
        Assert.Equal("ｱA", SjisEncoding.GetLimitString("ｱAあ", 0, 2));
        Assert.Equal("ｱA", SjisEncoding.GetLimitString("ｱAあ", 0, 3));   // 2-byte あ does not fit in the remaining 1 byte
        Assert.Equal("ｱAあ", SjisEncoding.GetLimitString("ｱAあ", 0, 4));

        // Voiced half-width kana "ｶﾞ" is two single-byte characters
        Assert.Equal("ｶ", SjisEncoding.GetLimitString("ｶﾞ", 0, 1));
        Assert.Equal("ｶﾞ", SjisEncoding.GetLimitString("ｶﾞ", 0, 2));
    }

    [Fact]
    public void GetLimitStringByteCount()
    {
        // Mixed input "ｱAあ" (1 + 1 + 2 bytes)
        Assert.Equal(string.Empty, SjisEncoding.GetLimitString("ｱAあ", 0));
        Assert.Equal("ｱ", SjisEncoding.GetLimitString("ｱAあ", 1));
        Assert.Equal("ｱA", SjisEncoding.GetLimitString("ｱAあ", 2));
        Assert.Equal("ｱA", SjisEncoding.GetLimitString("ｱAあ", 3));    // 2-byte あ does not fit in the remaining 1 byte
        Assert.Equal("ｱAあ", SjisEncoding.GetLimitString("ｱAあ", 4));  // exact boundary
        Assert.Equal("ｱAあ", SjisEncoding.GetLimitString("ｱAあ", 5));  // over capacity

        Assert.Equal(string.Empty, SjisEncoding.GetLimitString(string.Empty, 4));
    }

    [Fact]
    public void GetLimitStringOffset()
    {
        // "ｱAあ" from offset 1 => "Aあ"
        Assert.Equal(string.Empty, SjisEncoding.GetLimitString("ｱAあ", 1, 0));
        Assert.Equal("A", SjisEncoding.GetLimitString("ｱAあ", 1, 1));
        Assert.Equal("A", SjisEncoding.GetLimitString("ｱAあ", 1, 2));    // 2-byte あ does not fit in the remaining 1 byte
        Assert.Equal("Aあ", SjisEncoding.GetLimitString("ｱAあ", 1, 3));  // exact boundary

        // "ｱAあ" from offset 2 => "あ"
        Assert.Equal(string.Empty, SjisEncoding.GetLimitString("ｱAあ", 2, 1));
        Assert.Equal("あ", SjisEncoding.GetLimitString("ｱAあ", 2, 2));
    }

    [Fact]
    public void GetLimitStringSpan()
    {
        Assert.Equal(string.Empty, SjisEncoding.GetLimitString("ｱAあ".AsSpan(), 0).ToString());
        Assert.Equal("ｱ", SjisEncoding.GetLimitString("ｱAあ".AsSpan(), 1).ToString());
        Assert.Equal("ｱA", SjisEncoding.GetLimitString("ｱAあ".AsSpan(), 2).ToString());
        Assert.Equal("ｱA", SjisEncoding.GetLimitString("ｱAあ".AsSpan(), 3).ToString());   // 2-byte あ does not fit in the remaining 1 byte
        Assert.Equal("ｱAあ", SjisEncoding.GetLimitString("ｱAあ".AsSpan(), 4).ToString()); // exact boundary
        Assert.Equal("ｱAあ", SjisEncoding.GetLimitString("ｱAあ".AsSpan(), 5).ToString());

        Assert.Equal(string.Empty, SjisEncoding.GetLimitString([], 4).ToString());
    }

    [Fact]
    public void SplitLimitString()
    {
        // Mixed input "ｱAあ" (1 + 1 + 2 bytes)
        Assert.Equal("ｱA|あ", Join(SjisEncoding.SplitLimitString("ｱAあ", 2)));
        Assert.Equal("ｱ|A", Join(SjisEncoding.SplitLimitString("ｱAあ", 1)));   // trailing 2-byte あ cannot fit in 1 byte and is dropped
        Assert.Equal("ｱAあ", Join(SjisEncoding.SplitLimitString("ｱAあ", 4)));   // whole string fits in a single segment
        Assert.Equal("ｱAあ", Join(SjisEncoding.SplitLimitString("ｱAあ", 5)));

        // Full-width + ASCII
        Assert.Equal("あA|あA|あA", Join(SjisEncoding.SplitLimitString("あAあAあA", 3)));

        // Even split
        Assert.Equal("AA|AA", Join(SjisEncoding.SplitLimitString("AAAA", 2)));

        // A single 2-byte character cannot fit into 1 byte
        Assert.Equal(string.Empty, Join(SjisEncoding.SplitLimitString("あ", 1)));

        // Empty input
        Assert.Equal(string.Empty, Join(SjisEncoding.SplitLimitString(string.Empty, 2)));
    }

    [Fact]
    public void SplitLimitStringOffset()
    {
        // ReadOnlySpan<char> overload
        Assert.Equal("ｱA|あ", Join(SjisEncoding.SplitLimitString("ｱAあ".AsSpan(), 2)));

        // string + offset overload ("ｱAあ" from offset 1 => "Aあ")
        Assert.Equal("A|あ", Join(SjisEncoding.SplitLimitString("ｱAあ", 1, 2)));

        // Offset equal to the length yields an empty split
        Assert.Equal(string.Empty, Join(SjisEncoding.SplitLimitString("ｱAあ", 3, 2)));

        // Offset past the length throws
        Assert.Throws<ArgumentOutOfRangeException>(static () =>
        {
            SjisEncoding.SplitLimitString("ｱAあ", 4, 2);
        });
    }

    private static string Join(SjisSplitEnumerator enumerator)
    {
        List<string> result = [];
        foreach (var segment in enumerator)
        {
            result.Add(segment.ToString());
        }

        return String.Join('|', result);
    }
}

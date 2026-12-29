namespace Smart.Text.Japanese;

public sealed class KanaCharacterTests
{
    [Fact]
    public void Katakana()
    {
        Assert.True(KanaCharacter.IsKatakana("ァアヴヵヶー"));
        Assert.True(KanaCharacter.IsKatakana("スミス"));
        Assert.False(KanaCharacter.IsKatakana("ジョン・スミス"));
        Assert.True(KanaCharacter.IsKatakana("ジョン・スミス", extended: true));
        Assert.False(KanaCharacter.IsKatakana("バナヽ"));
        Assert.True(KanaCharacter.IsKatakana("バナヽ", extended: true));
        Assert.False(KanaCharacter.IsKatakana("スミス すみす", extended: true));
        Assert.False(KanaCharacter.IsKatakana("ｽﾐｽ", extended: true));
    }

    [Fact]
    public void Hiragana()
    {
        Assert.True(KanaCharacter.IsHiragana("ぁあ\u3094ゕゖー"));
        Assert.True(KanaCharacter.IsHiragana("らーめん"));
        Assert.False(KanaCharacter.IsHiragana("いすゞ"));
        Assert.True(KanaCharacter.IsHiragana("いすゞ", extended: true));
        Assert.False(KanaCharacter.IsHiragana("あ・い"));
        Assert.True(KanaCharacter.IsHiragana("あ・い", extended: true));
        Assert.False(KanaCharacter.IsHiragana("すみす スミス", extended: true));
    }

    [Fact]
    public void HalfWidthKana()
    {
        Assert.True(KanaCharacter.ContainsHalfWidthKana("漢字とｱ"));
        Assert.True(KanaCharacter.ContainsHalfWidthKana("､"));
        Assert.False(KanaCharacter.ContainsHalfWidthKana("ABCあア漢　"));
    }

    [Fact]
    public void Empty()
    {
        string? text = null;

        Assert.True(KanaCharacter.IsKatakana(string.Empty));
        Assert.True(KanaCharacter.IsKatakana(text, extended: true));
        Assert.True(KanaCharacter.IsHiragana(string.Empty));
        Assert.True(KanaCharacter.IsHiragana(text, extended: true));
        Assert.False(KanaCharacter.ContainsHalfWidthKana(string.Empty));
        Assert.False(KanaCharacter.ContainsHalfWidthKana(text));
    }

    [Fact]
    public void EveryCharacter()
    {
        for (var i = 0; i <= Char.MaxValue; i++)
        {
            var c = (char)i;
            var katakana = i is (>= 0x30A1 and <= 0x30F6) or 0x30FC;
            var extendedKatakana = katakana || (i is (>= 0x30F7 and <= 0x30FA) or 0x30FB or 0x30FD or 0x30FE);
            var hiragana = i is (>= 0x3041 and <= 0x3096) or 0x30FC;
            var extendedHiragana = hiragana || (i is 0x30FB or 0x309D or 0x309E);
            var halfWidthKana = i is >= 0xFF61 and <= 0xFF9F;

            Assert.True(katakana == KanaCharacter.IsKatakana(c), $"U+{i:X4}");
            Assert.True(extendedKatakana == KanaCharacter.IsKatakana(c, extended: true), $"U+{i:X4}");
            Assert.True(hiragana == KanaCharacter.IsHiragana(c), $"U+{i:X4}");
            Assert.True(extendedHiragana == KanaCharacter.IsHiragana(c, extended: true), $"U+{i:X4}");
            Assert.True(halfWidthKana == KanaCharacter.IsHalfWidthKana(c), $"U+{i:X4}");

            var katakanaText = "アイウエオカキクケコ" + c;
            Assert.True(katakana == KanaCharacter.IsKatakana(katakanaText), $"U+{i:X4}");
            Assert.True(extendedKatakana == KanaCharacter.IsKatakana(katakanaText, extended: true), $"U+{i:X4}");

            var hiraganaText = "あいうえおかきくけこ" + c;
            Assert.True(hiragana == KanaCharacter.IsHiragana(hiraganaText), $"U+{i:X4}");
            Assert.True(extendedHiragana == KanaCharacter.IsHiragana(hiraganaText, extended: true), $"U+{i:X4}");
            Assert.True(halfWidthKana == KanaCharacter.ContainsHalfWidthKana(hiraganaText), $"U+{i:X4}");
        }
    }

    [Theory]
    [InlineData(KanaOption.HankanaToKatakana)]
    [InlineData(KanaOption.HiraganaToKatakana)]
    public void ConvertedKatakanaIsExtendedKatakana(KanaOption option)
    {
        foreach (var converted in ConvertedTexts(option))
        {
            Assert.True(KanaCharacter.IsKatakana(converted.Trim('。', '「', '」', '、', '゛', '゜'), extended: true), converted);
        }
    }

    [Theory]
    [InlineData(KanaOption.HankanaToHiragana)]
    [InlineData(KanaOption.KatakanaToHiragana)]
    public void ConvertedHiraganaIsExtendedHiragana(KanaOption option)
    {
        foreach (var converted in ConvertedTexts(option))
        {
            Assert.True(KanaCharacter.IsHiragana(converted.Trim('。', '「', '」', '、', '゛', '゜', '\u30F7', '\u30FA'), extended: true), converted);
        }
    }

    private static IEnumerable<string> ConvertedTexts(KanaOption option)
    {
        for (var i = 0; i <= Char.MaxValue; i++)
        {
            var source = ((char)i).ToString();
            var converted = KanaConverter.Convert(source, option);
            if (converted == source)
            {
                continue;
            }

            yield return converted;

            foreach (var mark in "ﾞﾟ")
            {
                yield return KanaConverter.Convert(source + mark, option).TrimEnd(mark);
            }
        }
    }
}

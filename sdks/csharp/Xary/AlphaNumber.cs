// Non-negative integers to digit strings and back. Knows nothing of trees or brackets.
#nullable enable
namespace Xary;

using System;
using System.Collections.Generic;
using System.Text;

public enum XaryError
{
    BadAlphabet,
    BadIndex,
    BadSymbol,
    BadParen,
    EmptyGroup,
    BadRun,
    Overflow,
}

public sealed class XaryException : FormatException
{
    public XaryError Error { get; }

    public XaryException(XaryError error)
        : base(error.ToString()) => Error = error;
}

public sealed class AlphaNumber
{
    private readonly List<Rune> digits = new List<Rune>();
    private readonly Dictionary<Rune, int> values = new Dictionary<Rune, int>();

    /// <summary>Initializes a new instance of the <see cref="AlphaNumber"/> class.</summary>
    /// <param name="digits">Canonical characters, in value order.</param>
    /// <param name="aliases">Each starts with a canonical character, followed by its aliases.</param>
    public AlphaNumber(string digits, params string[] aliases)
    {
        foreach (var r in digits.EnumerateRunes())
        {
            if (!values.TryAdd(r, this.digits.Count))
            {
                throw new XaryException(XaryError.BadAlphabet);
            }

            this.digits.Add(r);
        }

        if (this.digits.Count < 2)
        {
            throw new XaryException(XaryError.BadAlphabet);
        }

        foreach (var group in aliases)
        {
            var value = -1;
            foreach (var r in group.EnumerateRunes())
            {
                if (value >= 0)
                {
                    Map(r, value);
                }
                else if (!values.TryGetValue(r, out value))
                {
                    throw new XaryException(XaryError.BadAlphabet);
                }
            }
        }

        var hasLowercase = false;
        var hasUppercase = false;
        foreach (var r in this.digits)
        {
            var lower = Rune.ToLowerInvariant(r);
            var upper = Rune.ToUpperInvariant(r);
            hasLowercase |= lower == r && upper != r;
            hasUppercase |= upper == r && lower != r;
        }

        if (hasLowercase && hasUppercase)
        {
            return;
        }

        foreach (var (r, value) in new List<KeyValuePair<Rune, int>>(values))
        {
            Map(Rune.ToLowerInvariant(r), value);
            Map(Rune.ToUpperInvariant(r), value);
        }
    }

    public int Base => digits.Count;

    /// <summary>Every accepted character, aliases included.</summary>
    public IEnumerable<Rune> Characters => values.Keys;

    public bool TryGetValue(Rune c, out int value) => values.TryGetValue(c, out value);

    /// <summary>Canonical text for a number.</summary>
    public string ToText(long number)
    {
        if (number < 0)
        {
            throw new XaryException(XaryError.BadIndex);
        }

        var text = new StringBuilder();
        do
        {
            text.Insert(0, digits[(int)(number % Base)].ToString());
            number /= Base;
        }
        while (number > 0);
        return text.ToString();
    }

    /// <summary>The whole string must be digits.</summary>
    public long Parse(string text)
    {
        if (text.Length == 0)
        {
            throw new XaryException(XaryError.EmptyGroup);
        }

        long number = 0;
        foreach (var r in text.EnumerateRunes())
        {
            if (!TryGetValue(r, out var digit))
            {
                throw new XaryException(XaryError.BadSymbol);
            }

            number = Push(number, digit);
        }

        return number;
    }

    /// <summary>Adds one digit to a number, reporting overflow.</summary>
    internal long Push(long number, int digit)
    {
        if (number > (long.MaxValue - digit) / Base)
        {
            throw new XaryException(XaryError.Overflow);
        }

        return (number * Base) + digit;
    }

    private void Map(Rune r, int value)
    {
        if (!values.TryAdd(r, value) && values[r] != value)
        {
            throw new XaryException(XaryError.BadAlphabet);
        }
    }
}

// Xary: path strings for nodes of n-ary trees. .NET implementation.
#nullable enable
namespace Xary;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

/// <summary>
/// Immutable and thread-safe. Accepts any valid string, emits only canonical ones.
/// Also an IComparer giving tree order.
/// </summary>
public sealed class XaryCodec : IComparer<string>
{
    public static readonly XaryCodec Xary20 =
        new XaryCodec(new AlphaNumber("abcdefghjknpqrstuwxy"), new AlphaNumber("0123456789"));

    private readonly Rune open;
    private readonly Rune close;

    public AlphaNumber Numbers { get; }

    /// <summary>Digits of run counts; null when the variant has no counts.</summary>
    public AlphaNumber? Runs { get; }

    /// <summary>A short string can denote a very long path; reading stops here.</summary>
    public int MaxPathLength { get; init; } = 1 << 20;

    public XaryCodec(AlphaNumber numbers, AlphaNumber? runs = null, char open = '(', char close = ')')
    {
        Numbers = numbers;
        Runs = runs;
        this.open = new Rune(open);
        this.close = new Rune(close);
        if (open == close
            || numbers.TryGetValue(this.open, out _) || numbers.TryGetValue(this.close, out _)
            || (runs is not null && (runs.TryGetValue(this.open, out _) || runs.TryGetValue(this.close, out _)
                                    || runs.Characters.Any(c => numbers.TryGetValue(c, out _)))))
        {
            throw Fail(XaryError.BadAlphabet);
        }
    }

    public string Encode(params long[] path)
    {
        var result = new StringBuilder();
        var i = 0;
        while (i < path.Length)
        {
            var index = path[i];
            var run = 1;
            while (Runs is not null && i + run < path.Length && path[i + run] == index)
            {
                run++;
            }

            i += run;

            var digits = Numbers.ToText(index);
            if (index < Numbers.Base)
            {
                result.Append(digits);
            }
            else
            {
                result.Append(open.ToString()).Append(digits).Append(close.ToString());
            }

            if (run > 1)
            {
                result.Append(Runs!.ToText(run));
            }
        }

        return result.ToString();
    }

    /// <summary>The whole string must be one xary string.</summary>
    public long[] Decode(string s)
    {
        var path = Read(s, 0, out var end);
        return end == s.Length ? path : throw Fail(XaryError.BadSymbol);
    }

    /// <summary>Reads from start up to the first delimiter; end is where it stopped.</summary>
    public long[] Read(string text, int start, out int end)
    {
        var path = new List<long>();
        var i = start;
        while (i < text.Length)
        {
            Rune.DecodeFromUtf16(text.AsSpan(i), out var c, out var width);
            long index;
            if (Numbers.TryGetValue(c, out var digit))
            {
                index = digit;
                i += width;
            }
            else if (c == open)
            {
                i += width;
                index = ReadGroup(text, ref i);
            }
            else if (c == close)
            {
                throw Fail(XaryError.BadParen);
            }
            else if (Runs is not null && Runs.TryGetValue(c, out _))
            {
                throw Fail(XaryError.BadRun);
            }
            else
            {
                break;
            }

            long count = 1;
            if (Runs is not null && IsRunDigit(text, i, out _, out _))
            {
                count = 0;
                while (IsRunDigit(text, i, out var d, out var w))
                {
                    count = Runs.Push(count, d);
                    i += w;
                }

                if (count == 0)
                {
                    throw Fail(XaryError.BadRun);
                }
            }

            if (path.Count + count > MaxPathLength)
            {
                throw Fail(XaryError.Overflow);
            }

            for (long k = 0; k < count; k++)
            {
                path.Add(index);
            }
        }

        end = i;
        return path.ToArray();
    }

    private bool IsRunDigit(string text, int i, out int value, out int width)
    {
        value = 0;
        width = 0;
        if (i >= text.Length)
        {
            return false;
        }

        Rune.DecodeFromUtf16(text.AsSpan(i), out var c, out width);
        return Runs!.TryGetValue(c, out value);
    }

    private long ReadGroup(string text, ref int i)
    {
        long value = 0;
        var any = false;
        while (i < text.Length)
        {
            Rune.DecodeFromUtf16(text.AsSpan(i), out var c, out var width);
            i += width;
            if (c == close)
            {
                return any ? value : throw Fail(XaryError.EmptyGroup);
            }

            if (c == open)
            {
                throw Fail(XaryError.BadParen);
            }

            if (!Numbers.TryGetValue(c, out var digit))
            {
                throw Fail(XaryError.BadSymbol);
            }

            value = Numbers.Push(value, digit);
            any = true;
        }

        throw Fail(XaryError.BadParen);
    }

    public string Canonicalise(string s) => Encode(Decode(s));

    public bool IsCanonical(string s) => s == Canonicalise(s);

    public int Depth(string s) => Decode(s).Length;

    public string Child(string s, long index) => Encode(Decode(s).Append(index).ToArray());

    /// <summary>Returns the parent path, or null for the root path.</summary>
    /// <returns>null for the root.</returns>
    public string? Parent(string s)
    {
        var path = Decode(s);
        return path.Length == 0 ? null : Encode(path[..^1]);
    }

    /// <summary>Returns whether ancestor is an ancestor of, or equal to, node.</summary>
    public bool IsAncestorOrSelf(string ancestor, string node)
    {
        long[] a = Decode(ancestor), d = Decode(node);
        return a.Length <= d.Length && a.AsSpan().SequenceEqual(d.AsSpan(0, a.Length));
    }

    public string CommonAncestor(string a, string b)
    {
        long[] x = Decode(a), y = Decode(b);
        var n = 0;
        while (n < x.Length && n < y.Length && x[n] == y[n])
        {
            n++;
        }

        return Encode(x[..n]);
    }

    public int Compare(string? a, string? b)
    {
        if (a is null || b is null)
        {
            return string.CompareOrdinal(a, b);
        }

        return Decode(a).AsSpan().SequenceCompareTo(Decode(b));
    }

    private static XaryException Fail(XaryError error) => new XaryException(error);
}

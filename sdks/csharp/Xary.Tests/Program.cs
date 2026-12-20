// Conformance tests. Console app, no test framework needed.
namespace Xary.Tests;

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Xary;

internal static class Program
{
    public static int Main()
    {
        var x20 = XaryCodec.Xary20;
        var codecs = new Dictionary<string, XaryCodec> { ["xary20"] = x20 };
        var failures = 0;

        void Check(bool ok, string what)
        {
            if (!ok)
            {
                failures++;
                Console.WriteLine($"FAIL {what}");
            }
        }

        void Rejects(Action action, XaryError expected, string what)
        {
            try
            {
                action();
                Check(false, $"accepted {what}");
            }
            catch (XaryException e)
            {
                Check(e.Error == expected, $"{what}: {e.Error}");
            }
        }

        foreach (var line in File.ReadLines("../../conformance/test-vectors.tsv").Where(l => l.Length > 0 && l[0] != '#'))
        {
            var f = line.Split('\t');
            if (f[0] == "@define")
            {
                codecs[f[1]] = new XaryCodec(new AlphaNumber(f[2]), f[3] == "-" ? null : new AlphaNumber(f[3]));
                continue;
            }

            f = f.Select(v => v == "-" ? "" : v).ToArray();
            var codec = codecs[f[0]];
            if (f[2] == "!")
            {
                try
                {
                    codec.Decode(f[1]);
                    Check(false, line);
                }
                catch (XaryException)
                {
                }

                continue;
            }

            var path = f[3].Split(',', StringSplitOptions.RemoveEmptyEntries).Select(long.Parse).ToArray();
            Check(codec.Decode(f[1]).SequenceEqual(path) && codec.Encode(path) == f[2], line);
        }

        var dec = codecs["dec"];
        var read = x20.Read("ab/c(ba)", 0, out var end);
        Check(read.SequenceEqual(new long[] { 0, 1 }) && end == 2, "read to delimiter");
        Check(x20.Read("ab/c(ba)", end + 1, out _).SequenceEqual(new long[] { 2, 20 }), "read second");
        Rejects(() => x20.Read("ab/3", 3, out _), XaryError.BadRun, "orphan count");
        Rejects(() => x20.Decode("a99999999999"), XaryError.Overflow, "length limit");
        Rejects(() => x20.Decode("a9223372036854775808"), XaryError.Overflow, "count overflow");

        var square = new XaryCodec(new AlphaNumber("01"), null, '[', ']');
        Check(square.Encode(1, 2) == "1[10]", "custom brackets");
        Check(new AlphaNumber("0123456789abcdef").Parse("FF") == 255, "alphanumber parse");
        Check(new AlphaNumber("0123456789abcdef").ToText(255) == "ff", "alphanumber text");

        Rejects(() => dec.Encode(-1), XaryError.BadIndex, "-1");
        Rejects(() => new AlphaNumber("0"), XaryError.BadAlphabet, "one digit");
        Rejects(() => new AlphaNumber("00"), XaryError.BadAlphabet, "duplicate");
        Rejects(() => new AlphaNumber("01", "01"), XaryError.BadAlphabet, "alias clash");
        Rejects(() => new XaryCodec(new AlphaNumber("0(")), XaryError.BadAlphabet, "bracket in digits");
        Rejects(() => new XaryCodec(new AlphaNumber("01"), new AlphaNumber("1x")), XaryError.BadAlphabet, "alphabets overlap");

        string[] ordered = { "", "0", "05", "2", "9", "(10)", "(99)", "(100)" };
        var shuffled = ordered.Reverse().ToList();
        shuffled.Sort(dec);
        Check(shuffled.SequenceEqual(ordered), "tree order");

        Check(x20.IsAncestorOrSelf("a2", "a3"), "ancestor across a run");
        Check(!x20.IsAncestorOrSelf("a3", "a2"), "not an ancestor");
        Check(dec.Parent("12(34)") == "12" && dec.Parent("") is null, "parent");
        Check(x20.Child("a", 0) == "a2" && x20.Child("a2", 1) == "a2b", "child merges runs");
        Check(x20.Depth("a4b") == 5, "depth");
        Check(x20.CommonAncestor("a3b", "a2c") == "a2", "common ancestor");

        Console.WriteLine(failures == 0 ? "All passed" : $"{failures} failed");
        return failures == 0 ? 0 : 1;
    }
}

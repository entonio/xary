package xary;

import java.nio.file.Files;
import java.nio.file.Paths;
import java.util.Arrays;
import java.util.HashMap;
import java.util.List;
import java.util.Map;
import xary.XaryException.Reason;

public final class XaryTests {
    private static void check(boolean ok, String what) {
        if (!ok) throw new AssertionError(what);
    }

    private static void rejects(Runnable action, Reason expected, String what) {
        try {
            action.run();
        } catch (XaryException e) {
            check(e.reason() == expected, what + ": " + e.reason());
            return;
        }
        throw new AssertionError("accepted " + what);
    }

    public static void main(String[] args) throws Exception {
        XaryCodec x20 = XaryCodec.XARY20;
        Map<String, XaryCodec> codecs = new HashMap<>();
        codecs.put("xary20", x20);
        for (String line : Files.readAllLines(Paths.get("../../conformance/test-vectors.tsv"))) {
            if (line.isEmpty() || line.startsWith("#")) continue;
            String[] f = line.split("\t", -1);
            if (f[0].equals("@define")) {
                codecs.put(f[1], new XaryCodec(new AlphaNumber(f[2]),
                        f[3].equals("-") ? null : new AlphaNumber(f[3])));
                continue;
            }
            for (int i = 1; i < f.length; i++) if (f[i].equals("-")) f[i] = "";
            XaryCodec codec = codecs.get(f[0]);
            if (f[2].equals("!")) {
                try {
                    codec.decode(f[1]);
                    throw new AssertionError("accepted " + line);
                } catch (XaryException expected) {
                    continue;
                }
            }
            long[] path = f[3].isEmpty() ? new long[0]
                    : Arrays.stream(f[3].split(",")).mapToLong(Long::parseLong).toArray();
            check(Arrays.equals(codec.decode(f[1]), path) && codec.encode(path).equals(f[2]), line);
        }
        XaryCodec dec = codecs.get("dec");
        XaryCodec.Read read = x20.read("ab/c(ba)", 0);
        check(Arrays.equals(read.path(), new long[] {0, 1}) && read.end() == 2, "read to delimiter");
        XaryCodec.Read sameRead = new XaryCodec.Read(read.path(), read.end());
        check(read.equals(sameRead) && read.hashCode() == sameRead.hashCode(), "read equality");
        check(!read.equals(new XaryCodec.Read(read.path().clone(), read.end())), "read array identity");
        check(Arrays.equals(x20.read("ab/c(ba)", 3).path(), new long[] {2, 20}), "read second");
        rejects(() -> x20.read("ab/3", 3), Reason.BAD_RUN, "orphan count");
        rejects(() -> x20.decode("a99999999999"), Reason.OVERFLOW, "length limit");
        rejects(() -> x20.decode("a9223372036854775808"), Reason.OVERFLOW, "count overflow");
        check(new XaryCodec(new AlphaNumber("01"), null, '[', ']', 100).encode(1, 2).equals("1[10]"), "brackets");
        check(new AlphaNumber("0123456789abcdef").parse("FF") == 255, "alphanumber parse");
        rejects(() -> new AlphaNumber("0"), Reason.BAD_ALPHABET, "one digit");
        rejects(() -> new AlphaNumber("01", "01"), Reason.BAD_ALPHABET, "alias clash");
        rejects(() -> new XaryCodec(new AlphaNumber("01"), new AlphaNumber("1x")), Reason.BAD_ALPHABET, "overlap");
        check(dec.compare("(99)", "(100)") < 0, "order");
        check(x20.isAncestorOrSelf("a2", "a3") && !x20.isAncestorOrSelf("a3", "a2"), "ancestor across a run");
        check(dec.parent("12(34)").equals("12"), "parent");
        check(x20.child("a", 0).equals("a2") && x20.child("a2", 1).equals("a2b"), "child merges runs");
        check(x20.depth("a4b") == 5, "depth");
        check(x20.commonAncestor("a3b", "a2c").equals("a2"), "common ancestor");
        System.out.println("All passed");
    }
}

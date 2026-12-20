package xary;

import java.util.ArrayList;
import java.util.Arrays;
import java.util.Comparator;
import java.util.List;
import xary.XaryException.Reason;

/** Accepts any valid string, emits only canonical ones. Compares in tree order. */
public final class XaryCodec implements Comparator<String> {
    public static final XaryCodec XARY20 =
            new XaryCodec(new AlphaNumber("abcdefghjknpqrstuwxy"), new AlphaNumber("0123456789"));

    public static final class Read {
        private final long[] path;
        private final int end;

        public Read(long[] path, int end) {
            this.path = path;
            this.end = end;
        }

        public long[] path() {
            return path;
        }

        public int end() {
            return end;
        }

        @Override
        public boolean equals(Object other) {
            if (this == other) return true;
            if (!(other instanceof Read)) return false;
            Read read = (Read) other;
            return path == read.path && end == read.end;
        }

        @Override
        public int hashCode() {
            return 31 * System.identityHashCode(path) + end;
        }

        @Override
        public String toString() {
            return "Read[path=" + path + ", end=" + end + "]";
        }
    }

    private final AlphaNumber numbers;
    private final AlphaNumber runs;
    private final int open;
    private final int close;
    private final int maxPathLength;

    public XaryCodec(AlphaNumber numbers) {
        this(numbers, null);
    }

    /** runs may be null: the variant then has no counts. */
    public XaryCodec(AlphaNumber numbers, AlphaNumber runs) {
        this(numbers, runs, '(', ')', 1 << 20);
    }

    public XaryCodec(AlphaNumber numbers, AlphaNumber runs, int open, int close, int maxPathLength) {
        boolean clash = open == close || numbers.value(open) >= 0 || numbers.value(close) >= 0;
        if (runs != null) {
            clash |= runs.value(open) >= 0 || runs.value(close) >= 0;
            clash |= runs.characters().stream().anyMatch(c -> numbers.value(c) >= 0);
        }
        if (clash) throw new XaryException(Reason.BAD_ALPHABET);
        this.numbers = numbers;
        this.runs = runs;
        this.open = open;
        this.close = close;
        this.maxPathLength = maxPathLength;
    }

    /** A short string can denote a very long path; reading stops at this length. */
    public XaryCodec withMaxPathLength(int max) {
        return new XaryCodec(numbers, runs, open, close, max);
    }

    public String encode(long... path) {
        StringBuilder result = new StringBuilder();
        int i = 0;
        while (i < path.length) {
            long index = path[i];
            int run = 1;
            while (runs != null && i + run < path.length && path[i + run] == index) run++;
            i += run;

            String digits = numbers.toText(index);
            if (index < numbers.base()) result.append(digits);
            else result.appendCodePoint(open).append(digits).appendCodePoint(close);
            if (run > 1) result.append(runs.toText(run));
        }
        return result.toString();
    }

    /** The whole string must be one xary string. */
    public long[] decode(String s) {
        Read read = read(s, 0);
        if (read.end() != s.length()) throw new XaryException(Reason.BAD_SYMBOL);
        return read.path();
    }

    /** Reads from start up to the first delimiter. */
    public Read read(String text, int start) {
        List<Long> path = new ArrayList<>();
        int i = start;
        while (i < text.length()) {
            int c = text.codePointAt(i);
            long index;
            if (numbers.value(c) >= 0) {
                index = numbers.value(c);
                i += Character.charCount(c);
            } else if (c == open) {
                i += Character.charCount(c);
                long value = 0;
                boolean any = false;
                while (true) {
                    if (i >= text.length()) throw new XaryException(Reason.BAD_PAREN);
                    int d = text.codePointAt(i);
                    i += Character.charCount(d);
                    if (d == close) break;
                    if (d == open) throw new XaryException(Reason.BAD_PAREN);
                    value = numbers.push(value, numbers.value(d));
                    any = true;
                }
                if (!any) throw new XaryException(Reason.EMPTY_GROUP);
                index = value;
            } else if (c == close) {
                throw new XaryException(Reason.BAD_PAREN);
            } else if (runs != null && runs.value(c) >= 0) {
                throw new XaryException(Reason.BAD_RUN);
            } else {
                break;
            }

            long count = 1;
            if (runs != null && i < text.length() && runs.value(text.codePointAt(i)) >= 0) {
                count = 0;
                while (i < text.length() && runs.value(text.codePointAt(i)) >= 0) {
                    int d = text.codePointAt(i);
                    count = runs.push(count, runs.value(d));
                    i += Character.charCount(d);
                }
                if (count == 0) throw new XaryException(Reason.BAD_RUN);
            }
            if (path.size() + count > maxPathLength) throw new XaryException(Reason.OVERFLOW);
            for (long k = 0; k < count; k++) path.add(index);
        }
        return new Read(path.stream().mapToLong(Long::longValue).toArray(), i);
    }

    public String canonicalise(String s) {
        return encode(decode(s));
    }

    public int depth(String s) {
        return decode(s).length;
    }

    public String child(String s, long index) {
        long[] path = decode(s);
        long[] longer = Arrays.copyOf(path, path.length + 1);
        longer[path.length] = index;
        return encode(longer);
    }

    /** Null for the root. */
    public String parent(String s) {
        long[] path = decode(s);
        return path.length == 0 ? null : encode(Arrays.copyOf(path, path.length - 1));
    }

    public boolean isAncestorOrSelf(String ancestor, String node) {
        long[] a = decode(ancestor);
        long[] d = decode(node);
        return a.length <= d.length && Arrays.equals(a, Arrays.copyOf(d, a.length));
    }

    public String commonAncestor(String a, String b) {
        long[] x = decode(a);
        long[] y = decode(b);
        int n = 0;
        while (n < x.length && n < y.length && x[n] == y[n]) n++;
        return encode(Arrays.copyOf(x, n));
    }

    @Override
    public int compare(String a, String b) {
        long[] left = decode(a);
        long[] right = decode(b);
        int commonLength = Math.min(left.length, right.length);
        for (int i = 0; i < commonLength; i++) {
            int comparison = Long.compare(left[i], right[i]);
            if (comparison != 0) return comparison;
        }
        return Integer.compare(left.length, right.length);
    }
}

package xary;

import java.util.HashMap;
import java.util.Map;
import java.util.Set;
import xary.XaryException.Reason;

/** Non-negative integers to digit strings and back. Knows nothing of trees or brackets. */
public final class AlphaNumber {
    private final int[] digits;
    private final Map<Integer, Integer> values = new HashMap<>();

    /** Each alias string starts with a canonical character, followed by its aliases. */
    public AlphaNumber(String digits, String... aliases) {
        this.digits = digits.codePoints().toArray();
        if (this.digits.length < 2) throw new XaryException(Reason.BAD_ALPHABET);
        for (int i = 0; i < this.digits.length; i++) {
            if (values.put(this.digits[i], i) != null) throw new XaryException(Reason.BAD_ALPHABET);
        }
        for (String group : aliases) {
            Integer value = values.get(group.codePointAt(0));
            if (value == null) throw new XaryException(Reason.BAD_ALPHABET);
            group.codePoints().forEach(c -> map(c, value));
        }
        boolean hasLowercase = false;
        boolean hasUppercase = false;
        for (int c : this.digits) {
            int lower = Character.toLowerCase(c);
            int upper = Character.toUpperCase(c);
            hasLowercase |= lower == c && upper != c;
            hasUppercase |= upper == c && lower != c;
        }
        if (!(hasLowercase && hasUppercase)) {
            new HashMap<>(values).forEach((c, value) -> {
                map(Character.toLowerCase((int) c), value);
                map(Character.toUpperCase((int) c), value);
            });
        }
    }

    private void map(int c, int value) {
        Integer old = values.putIfAbsent(c, value);
        if (old != null && old != value) throw new XaryException(Reason.BAD_ALPHABET);
    }

    /** Every accepted code point, aliases included. */
    public Set<Integer> characters() {
        return values.keySet();
    }

    public int base() {
        return digits.length;
    }

    /** The digit value of a code point, or -1. */
    public int value(int codePoint) {
        return values.getOrDefault(codePoint, -1);
    }

    public String toText(long number) {
        if (number < 0) throw new XaryException(Reason.BAD_INDEX);
        StringBuilder text = new StringBuilder();
        do {
            text.insert(0, Character.toChars(digits[(int) (number % base())]));
            number /= base();
        } while (number > 0);
        return text.toString();
    }

    public long parse(String text) {
        if (text.isEmpty()) throw new XaryException(Reason.EMPTY_GROUP);
        long number = 0;
        for (int c : text.codePoints().toArray()) number = push(number, value(c));
        return number;
    }

    long push(long number, int digit) {
        if (digit < 0) throw new XaryException(Reason.BAD_SYMBOL);
        if (number > (Long.MAX_VALUE - digit) / base()) throw new XaryException(Reason.OVERFLOW);
        return number * base() + digit;
    }
}

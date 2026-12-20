package xary;

public final class XaryException extends IllegalArgumentException {
    public enum Reason { BAD_ALPHABET, BAD_INDEX, BAD_SYMBOL, BAD_PAREN, EMPTY_GROUP, BAD_RUN, OVERFLOW }

    private final Reason reason;

    XaryException(Reason reason) {
        super(reason.name());
        this.reason = reason;
    }

    public Reason reason() {
        return reason;
    }
}

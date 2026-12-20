export class XaryError extends Error {
  constructor(reason) {
    super(reason);
    this.name = 'XaryError';
    this.reason = reason;
  }
}

const fail = (reason) => { throw new XaryError(reason); };

/** Non-negative integers to digit strings and back. Knows nothing of trees or brackets. */
export class AlphaNumber {
  #digits;
  #values = new Map();

  constructor(digits, { aliases = [] } = {}) {
    this.#digits = [...digits];
    if (this.#digits.length < 2 || new Set(this.#digits).size !== this.#digits.length) fail('BadAlphabet');
    const map = (c, value) => {
      if (this.#values.has(c) && this.#values.get(c) !== value) fail('BadAlphabet');
      this.#values.set(c, value);
    };
    this.#digits.forEach((c, i) => this.#values.set(c, i));
    for (const group of aliases) {
      const chars = [...group];
      const value = this.#values.get(chars[0]);
      if (value === undefined) fail('BadAlphabet');
      chars.forEach((c) => map(c, value));
    }
    let hasLowercase = false;
    let hasUppercase = false;
    for (const c of this.#digits) {
      const lower = c.toLowerCase();
      const upper = c.toUpperCase();
      hasLowercase = hasLowercase || (lower === c && upper !== c);
      hasUppercase = hasUppercase || (upper === c && lower !== c);
    }
    if (hasLowercase && hasUppercase) return;

    for (const [c, value] of [...this.#values]) {
      for (const other of [c.toLowerCase(), c.toUpperCase()]) {
        if ([...other].length === 1) map(other, value);
      }
    }
  }

  get base() { return this.#digits.length; }

  /** Every accepted character, aliases included. */
  get characters() { return [...this.#values.keys()]; }

  value(c) { return this.#values.get(c); }

  toText(number) {
    if (!Number.isSafeInteger(number) || number < 0) fail('BadIndex');
    let text = '';
    do {
      text = this.#digits[number % this.base] + text;
      number = Math.floor(number / this.base);
    } while (number > 0);
    return text;
  }

  push(number, c) {
    const digit = this.value(c);
    if (digit === undefined) fail('BadSymbol');
    if (number > Math.floor((Number.MAX_SAFE_INTEGER - digit) / this.base)) fail('Overflow');
    return number * this.base + digit;
  }

  parse(text) {
    if (text === '') fail('EmptyGroup');
    return [...text].reduce((n, c) => this.push(n, c), 0);
  }
}

const charAt = (text, i) => String.fromCodePoint(text.codePointAt(i));

/** Accepts any valid string, emits only canonical ones. */
export class Xary {
  #open;
  #close;

  /** options.runs: an AlphaNumber for counts, or null for none. */
  constructor(numbers, { runs = null, open = '(', close = ')', maxPathLength = 1 << 20 } = {}) {
    const clash = open === close || numbers.value(open) !== undefined || numbers.value(close) !== undefined
      || (runs && (runs.value(open) !== undefined || runs.value(close) !== undefined
        || runs.characters.some((c) => numbers.value(c) !== undefined)));
    if (clash) fail('BadAlphabet');
    this.numbers = numbers;
    this.runs = runs;
    this.maxPathLength = maxPathLength;
    this.#open = open;
    this.#close = close;
  }

  encode(path) {
    let out = '';
    for (let i = 0; i < path.length;) {
      const index = path[i];
      let run = 1;
      while (this.runs && i + run < path.length && path[i + run] === index) run++;
      i += run;
      const digits = this.numbers.toText(index);
      out += index < this.numbers.base ? digits : this.#open + digits + this.#close;
      if (run > 1) out += this.runs.toText(run);
    }
    return out;
  }

  /** Reads from start up to the first delimiter. */
  read(text, start = 0) {
    const path = [];
    const isRun = (i) => this.runs !== null && i < text.length
      && this.runs.value(charAt(text, i)) !== undefined;
    let i = start;
    while (i < text.length) {
      const c = charAt(text, i);
      let index;
      if (this.numbers.value(c) !== undefined) {
        index = this.numbers.value(c);
        i += c.length;
      } else if (c === this.#open) {
        i += c.length;
        index = 0;
        let any = false;
        for (;;) {
          if (i >= text.length) fail('BadParen');
          const d = charAt(text, i);
          i += d.length;
          if (d === this.#close) break;
          if (d === this.#open) fail('BadParen');
          index = this.numbers.push(index, d);
          any = true;
        }
        if (!any) fail('EmptyGroup');
      } else if (c === this.#close) {
        fail('BadParen');
      } else if (isRun(i)) {
        fail('BadRun');
      } else {
        break;
      }

      let count = 1;
      if (isRun(i)) {
        count = 0;
        while (isRun(i)) {
          const d = charAt(text, i);
          count = this.runs.push(count, d);
          i += d.length;
        }
        if (count === 0) fail('BadRun');
      }
      if (path.length + count > this.maxPathLength) fail('Overflow');
      for (let k = 0; k < count; k++) path.push(index);
    }
    return { path, end: i };
  }

  /** The whole string must be one xary string. */
  decode(s) {
    const { path, end } = this.read(s);
    if (end !== s.length) fail('BadSymbol');
    return path;
  }

  canonicalise(s) { return this.encode(this.decode(s)); }

  depth(s) { return this.decode(s).length; }

  child(s, index) { return this.encode([...this.decode(s), index]); }

  parent(s) {
    const path = this.decode(s);
    return path.length === 0 ? null : this.encode(path.slice(0, -1));
  }

  isAncestorOrSelf(ancestor, node) {
    const a = this.decode(ancestor);
    const d = this.decode(node);
    return a.length <= d.length && a.every((v, i) => v === d[i]);
  }

  commonAncestor(a, b) {
    const x = this.decode(a);
    const y = this.decode(b);
    let n = 0;
    while (n < x.length && n < y.length && x[n] === y[n]) n++;
    return this.encode(x.slice(0, n));
  }

  /** Tree order. Bound, so it can be passed straight to sort(). */
  compare = (a, b) => {
    const x = this.decode(a);
    const y = this.decode(b);
    for (let i = 0; i < x.length && i < y.length; i++) {
      if (x[i] !== y[i]) return x[i] < y[i] ? -1 : 1;
    }
    return Math.sign(x.length - y.length);
  };
}

export const xary20 = new Xary(
  new AlphaNumber('abcdefghjknpqrstuwxy'),
  { runs: new AlphaNumber('0123456789') },
);

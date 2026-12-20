# Xary Format Specification

Version 1.0 (draft) · 20 December 2026

Xary is a text format that identifies one node of an ordered tree by the child indices on the way from the root. The abstract format is defined in sections 1 to 7, and section 8 defines its one named variant, xary20. Capitalised MUST, MUST NOT, SHOULD and MAY carry their BCP 14 meanings (RFC 2119, RFC 8174).

## 1. Model

A **path** is a finite sequence of **indices**. Each index is a non-negative integer, where 0 is the first child. The empty path is the root.

## 2. Alphabets and brackets

A variant defines:

- A **digit alphabet**: an ordered sequence of at least 2 distinct characters. A character's position, counted from 0, is its value, and the base B is the number of characters.
- Optionally, a **run alphabet**: the same, but sharing no character with the digit alphabet. Without one, strings contain no counts.
- A **bracket pair**: an opening character and a different closing character, in neither alphabet.

### Letter case

Apply this rule independently to the digit alphabet and, when present, the run alphabet. An alphabet containing at least one lowercase letter and at least one uppercase letter is mixed-case and case-sensitive: readers accept only its listed characters. Otherwise, readers also accept the single-code-point uppercase and lowercase forms of its cased characters. Writers always emit the characters listed in the alphabet.

## 3. Syntax

In ABNF (RFC 5234):

```
xary-string = *token
token       = ( xdigit / group ) [ count ]
group       = open 1*xdigit close
count       = 1*rdigit
xdigit      = <any character of the digit alphabet>
rdigit      = <any character of the run alphabet>
open        = <the opening bracket>
close       = <the closing bracket>
```

A count belongs to the token before it and cannot appear inside a group or on its own.

## 4. Meaning

A token denotes one index. A bare digit denotes its value. A group denotes a base-B number, most significant digit first.

A count is a number in the run alphabet, most significant digit first, and the token is repeated that many times. A count of 0 is an error. The tokens in order give the path.

Leading zero digits, in groups and in counts, do not change the value.

## 5. Delimiting

The format defines no delimiter. A string ends at the end of input or at the first character, outside a group, that is in neither alphabet and is not a bracket. Any such character can therefore separate strings, as `/` does naturally in a URL.

## 6. Canonical form

A string is canonical when:

- it uses only canonical characters (section 8 says which),
- every index below B is a bare digit, and no group begins with the zero digit,
- every maximal run of equal indices is one token, with a count if and only if the run has at least 2 indices, and
- no count has leading zeros.

Each path has exactly one canonical string per variant. Other strings are valid and denote the same path: `aa` is `a2`, `a1` is `a`, and `a2a` is `a3`. Writers SHOULD produce canonical strings. Without a run alphabet, runs are written out in full.

## 7. Length

A short string can denote a very long path, as in `a999999999`. Readers MAY limit the length of the path they will expand.

## 8. Variant xary20

| Part | Value |
| --- | --- |
| Digit alphabet | `abcdefghjknpqrstuwxy` |
| Run alphabet | `0123456789` |
| Brackets | `()` |

Writers use the listed lower-case digit alphabet. Readers also accept upper-case input under the rule in section 2.

A named variant MUST NOT change. A string does not identify its variant, so it has to be known from context.

Examples (the full list is [`test-vectors.tsv`](../conformance/test-vectors.tsv)):

| String | Path |
| --- | --- |
| `aby(ba)` | [0,1,19,20] |
| `a4` | [0,0,0,0] |
| `(ba)3` | [20,20,20] |
| `ab2ab` | [0,1,1,0,1] |
| `ab/c(ba)` | two strings: [0,1] and [2,20] |

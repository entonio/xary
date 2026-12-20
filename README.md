# xary

Path strings for nodes of n-ary trees.

Xary is a text format that names one node of an ordered tree by the child indices on the way down from the root. It is compact and has no separators.

The xary specification only defines the syntax and the mechanics of the string, leaving out the choice of alphabet.

The examples below use xary20, which is optimised for readability and data exchange, using 20 alphabetic characters for node indices, round brackets, and regular digits for run lengths.

| xary20 | Path |
| --- | --- |
| `a` | 0 |
| `a2` | 0, 0 |
| `a4` | 0, 0, 0, 0 |
| `hn2ek` | 7, 10, 10, 4, 9 |
| `sky(dh)` | 14, 9, 19, 67 |
| `ta3` | 15, 0, 0, 0 |
| `(ur)3` | 333, 333, 333 |

The sections below explain the mechanics of xary, then the formal specification of xary20. Other xary variants can be specified by describing different choices.

## Mechanics

A path is a finite sequence of non-negative child indices. A variant supplies the symbols used to write those indices:

| Format mechanics | Variant choices |
| --- | --- |
| One token represents one child index. | The ordered digit alphabet: at least two distinct characters, with each character's position as its value starting from zero; the alphabet's size is the base. |
| Indices too large for one digit are written as a base-number inside a bracket pair. | A pair of different brackets, neither character in either alphabet. |
| An optional count after a token repeats that index. | An optional run alphabet of at least two distinct characters, disjoint from the digit alphabet, used to write counts. |

## Token syntax

Each token has an index and may have a count:

- **Index:** one digit character when its value is below the digit alphabet's base; otherwise, a base-number written with that alphabet inside the variant's brackets.
- **Count:** one or more characters from the run alphabet immediately after the index, interpreted as a positional number in that alphabet. The count must be positive and repeats the index that many times. Without a run alphabet, repeated indices are written as separate tokens.

Strings are sequences of tokens with no required separator. Outside a group, the first character that belongs to neither alphabet and is not a bracket ends the string, so a slash can naturally separate xary strings in a URL or path. The variant must be known from context; a string does not identify which variant to use.

Writers should use canonical strings: a single digit for indices below the base, and a bracketed number without leading zeroes for larger indices. If a run alphabet exists, adjacent repetitions are written as one token with a count only for runs of two or more; counts have no leading zeroes. Without a run alphabet, repetitions are written out. Readers accept leading zeroes in groups and counts, but canonical strings omit them. A count of one is also valid, but canonical writing omits it. Every path has exactly one canonical string per variant.

See the [format specification](https://github.com/entonio/xary/blob/main/doc/xary-format.md) for the complete rules and the [shared test vectors](https://github.com/entonio/xary/blob/main/conformance/test-vectors.tsv) for examples.

## Letter case

Each digit or run alphabet determines case handling independently. If an alphabet contains both uppercase and lowercase letters, readers accept only the listed characters. Otherwise, readers also accept the single-code-point uppercase and lowercase forms of its cased characters. Writers emit exactly the characters listed.

## xary20

xary20 fills in the variant choices as follows:

| Part | Value |
| --- | --- |
| Child-index alphabet | `abcdefghjknpqrstuwxy` (values 0–19) |
| Count alphabet | `0123456789` |
| Brackets for larger indices | `(` and `)` |
| Letter case | Lowercase output; uppercase input is accepted |

The xary20 alphabet leaves out `i`, `l`, and `o`, which can look like `1` or `0`; `z`, which can look like `2`; and `m` and `v`, which are easy to misread. Other variants can choose different alphabets, brackets, and an optional run alphabet.

## Reference libraries

Each library implements xary20 and lets you define custom variants. They all support encoding and decoding paths, reading one string from surrounding text, canonicalising, checking depth, navigating parents and children, testing ancestry, finding a common ancestor, and comparing paths in tree order. The shared [test vectors](https://github.com/entonio/xary/blob/main/conformance/test-vectors.tsv) keep their format behaviour aligned.

| Language | Default codec |
| --- | --- |
| .NET | `XaryCodec.Xary20` |
| Java | `XaryCodec.XARY20` |
| JavaScript | `xary20` |

For example, the JavaScript library can define a binary variant:

```js
import { Xary, AlphaNumber } from 'xary';

const binary = new Xary(new AlphaNumber('01'));
binary.encode([5, 1, 3]);        // "(101)1(11)"
```

## Development and publishing

Run tests from each SDK folder:

| Folder | Test command | Publish command |
| --- | --- | --- |
| `sdks/csharp/` | `./test.sh` | `./publish.sh` (NuGet) |
| `sdks/java/` | `./test.sh` | `./publish.sh` (Maven Central) |
| `sdks/javascript/` | `npm test` | `./publish.sh` (npm) |

Publishing requires the relevant account and credentials. In particular, NuGet publishing uses `NUGET_API_KEY`; Maven Central needs a verified namespace, a GPG key, a Portal token configured as `central` in `~/.m2/settings.xml`, and the author name and email in `pom.xml`; npm requires an account with two-factor authentication enabled. The version is maintained in `sdks/csharp/Xary/Xary.csproj`, `sdks/java/pom.xml`, and `sdks/javascript/package.json`.

The [visual companion](https://github.com/entonio/xary/blob/main/docs/index.html) presents this overview with styling and a syntax diagram. Keep their format descriptions aligned when updating either. To publish the page with GitHub Pages, configure Pages to deploy from branch `main` and folder `/docs`.

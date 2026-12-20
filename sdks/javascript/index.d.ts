export type XaryReason = 'BadAlphabet' | 'BadIndex' | 'BadSymbol' | 'BadParen' | 'EmptyGroup' | 'BadRun' | 'Overflow';

export class XaryError extends Error {
  constructor(reason: XaryReason);
  readonly reason: XaryReason;
}

export class AlphaNumber {
  constructor(digits: string, options?: { aliases?: string[] });
  readonly base: number;
  readonly characters: string[];
  value(c: string): number | undefined;
  toText(number: number): string;
  push(number: number, c: string): number;
  parse(text: string): number;
}

export class Xary {
  constructor(
    numbers: AlphaNumber,
    options?: { runs?: AlphaNumber | null; open?: string; close?: string; maxPathLength?: number },
  );
  readonly numbers: AlphaNumber;
  readonly runs: AlphaNumber | null;
  encode(path: number[]): string;
  read(text: string, start?: number): { path: number[]; end: number };
  decode(s: string): number[];
  canonicalise(s: string): string;
  depth(s: string): number;
  child(s: string, index: number): string;
  parent(s: string): string | null;
  isAncestorOrSelf(ancestor: string, node: string): boolean;
  commonAncestor(a: string, b: string): string;
  compare: (a: string, b: string) => number;
}

export const xary20: Xary;

import { inject, LOCALE_ID } from '@angular/core';
import type { SubhuTextFormat } from './rules';

/** Reads the separators of a locale from the browser. */
export function textFormatOf(locale: string): SubhuTextFormat {
  // Latin digits, because those are what the editors read.
  const parts = new Intl.NumberFormat(locale, {
    minimumFractionDigits: 1,
    useGrouping: 'always',
    numberingSystem: 'latn',
  }).formatToParts(-1234567890.5);
  const find = (type: string, fallback: string) => parts.find((part) => part.type === type)?.value ?? fallback;
  const groups = parts.filter((part) => part.type === 'integer').map((part) => part.value.length);
  return {
    decimal: find('decimal', '.'),
    group: find('group', ','),
    groupSizes: groups.length > 2 ? [groups.at(-1)!, groups.at(-2)!] : [groups.length > 1 ? groups.at(-1)! : 0],
    // Some locales put a direction mark before the sign.
    negative: find('minusSign', '-'),
    date: '/',
    time: ':',
  };
}

export const injectTextFormat = () => textFormatOf(inject(LOCALE_ID));

/** Writes a number with a point and without an exponent. */
export function numberToText(value: number): string {
  return value.toLocaleString('en-US', { useGrouping: false, maximumFractionDigits: 20 });
}

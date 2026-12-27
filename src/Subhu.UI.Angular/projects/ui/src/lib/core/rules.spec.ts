import cases from '../../../../../../../eng/rule-cases.json';
import { textFormatOf } from './number-format';
import {
  applyMask,
  compareNumbers,
  formatNumber,
  isMatch,
  parseMask,
  parseNumber,
  stepNumber,
  SubhuFilterMode,
  SubhuNumberRules,
  SubhuTextFormat,
} from './rules';
import { subhuDark, subhuLight, subhuThemeStyles } from './theme';

// The same cases run against the C# code and the script of the ASP.NET Core package.
const formats: Record<string, SubhuTextFormat> = cases.formats;

describe('rules', () => {
  for (const item of cases.parse as (SubhuNumberRules & {
    culture: string;
    text: string;
    value?: string | null;
    error?: string;
  })[]) {
    it(`parse '${item.text}' in ${item.culture}`, () => {
      expect(parseNumber(item.text, item, formats[item.culture])).toEqual({
        value: item.value ?? null,
        error: item.error ?? null,
      });
    });
  }

  for (const item of cases.format as (SubhuNumberRules & {
    culture: string;
    text: string;
    value: string | null;
  })[]) {
    it(`format ${item.value} in ${item.culture}`, () =>
      expect(formatNumber(item.value, item, formats[item.culture])).toBe(item.text));
  }

  for (const item of cases.step as (SubhuNumberRules & {
    value: string | null;
    up: boolean;
    result: string;
  })[]) {
    it(`step ${item.up ? 'up' : 'down'} from ${item.value}`, () =>
      expect(compareNumbers(stepNumber(item.value, item.up, item), item.result)).toBe(0));
  }

  for (const item of cases.mask) {
    it(`mask ${item.mask} with '${item.text}'`, () =>
      expect(applyMask(parseMask(item.mask, formats['en-US']), item.text)).toEqual({
        text: item.result,
        isComplete: item.complete,
      }));
  }

  for (const item of cases.filter) {
    it(`filter '${item.item}' by '${item.query}'`, () =>
      expect(isMatch(item.item, item.query, item.mode.toLowerCase() as SubhuFilterMode)).toBe(item.match));
  }

  for (const [locale, format] of Object.entries(formats)) {
    it(`reads the separators of ${locale}`, () => {
      const { decimal, group, groupSizes, negative } = textFormatOf(locale);
      expect({ decimal, group, negative }).toEqual({
        decimal: format.decimal,
        group: format.group,
        negative: format.negative,
      });
      expect(formatNumber('1234567890', { places: 0, grouped: true }, { ...format, groupSizes })).toBe(
        formatNumber('1234567890', { places: 0, grouped: true }, format),
      );
    });
  }
});

describe('theme', () => {
  const css = (styles: Record<string, string>) =>
    Object.entries(styles)
      .map(([name, value]) => `${name}:${value};`)
      .join('');

  it('has the colors and sizes of the other suites', () => {
    expect(css(subhuThemeStyles(subhuLight, 'comfortable'))).toBe(cases.theme.light + cases.theme.comfortable);
    expect(css(subhuThemeStyles(subhuDark, 'compact'))).toBe(cases.theme.dark + cases.theme.compact);
  });
});

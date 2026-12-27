// The input rules of the editors, without any use of the page. eng/rule-cases.json holds cases that these functions, the
// C# code in Subhu.UI.Core and the Angular package must all pass.

/** The separators that are used when the page has no settings of the server. */
export const invariantFormat = { decimal: '.', group: ',', groupSizes: [3], negative: '-', date: '/', time: ':' };

const isBlank = character => /\s/u.test(character);

/** Reads a number written with a point into its digits, so that no precision is lost. */
function toUnits(text, scale) {
  const [, sign, whole, fraction = ''] = /^(-?)(\d+)(?:\.(\d*))?$/.exec(text);
  const units = BigInt(whole + fraction.slice(0, scale).padEnd(scale, '0'));
  return sign ? -units : units;
}

function toText(units, scale) {
  const digits = (units < 0n ? -units : units).toString().padStart(scale + 1, '0');
  const whole = digits.slice(0, digits.length - scale);
  const sign = units < 0n ? '-' : '';
  return scale > 0 ? `${sign}${whole}.${digits.slice(-scale)}` : sign + whole;
}

const fractionLength = text => (text?.split('.')[1] ?? '').length;

/** Rounds to a number of decimals. Halves round away from zero. */
export function roundNumber(text, places) {
  const scale = Math.max(places, fractionLength(text));
  const units = toUnits(text, scale);
  const step = 10n ** BigInt(scale - places);
  const size = units < 0n ? -units : units;
  const rounded = (size + step / 2n) / step;
  return toText(units < 0n ? -rounded : rounded, places);
}

export function compareNumbers(first, second) {
  const scale = Math.max(fractionLength(first), fractionLength(second));
  const difference = toUnits(first, scale) - toUnits(second, scale);
  return difference < 0n ? -1 : difference > 0n ? 1 : 0;
}

/**
 * Reads typed text. Returns { value, error }: the value is text with a point, or null for empty text. The error is
 * 'number' or 'range'. A value outside the range is never changed silently.
 */
export function parseNumber(typed, rules, format = invariantFormat) {
  let text = typed.trim();
  if (!text) {
    return { value: null, error: null };
  }

  const signs = [format.negative, '-', '+'];
  const leading = signs.find(sign => text.startsWith(sign));
  const trailing = leading ? undefined : signs.find(sign => text.endsWith(sign));
  const sign = leading ?? trailing;
  if (sign) {
    text = (leading ? text.slice(sign.length) : text.slice(0, -sign.length)).trim();
  }

  const parts = text.split(format.decimal);
  let whole = parts[0].split(format.group).join('');
  if (isBlank(format.group)) {
    // French and other cultures group with a special space that no keyboard has.
    whole = whole.replace(/\s/gu, '');
  }

  const fraction = parts[1] ?? '';
  if (parts.length > 2 || !/^\d*$/.test(whole) || !/^\d*$/.test(fraction) || !(whole + fraction)) {
    return { value: null, error: 'number' };
  }

  const number = `${sign && sign !== '+' ? '-' : ''}${whole || '0'}${fraction ? '.' + fraction : ''}`;
  const value = roundNumber(number, rules.places);
  const isLow = rules.minimum != null && compareNumbers(value, rules.minimum) < 0;
  const isHigh = rules.maximum != null && compareNumbers(value, rules.maximum) > 0;
  return isLow || isHigh ? { value: null, error: 'range' } : { value, error: null };
}

/** Writes a number for display, or for posting when isGrouped is false. */
export function formatNumber(value, rules, format = invariantFormat, isGrouped = rules.grouped) {
  if (value == null) {
    return '';
  }

  const rounded = roundNumber(value, rules.places);
  const isNegative = rounded.startsWith('-') && /[1-9]/.test(rounded);
  let [whole, fraction] = rounded.replace('-', '').split('.');
  if (isGrouped) {
    const groups = [];
    for (let index = 0; whole; index++) {
      // The last size repeats. A size of zero ends the grouping.
      const size = format.groupSizes[Math.min(index, format.groupSizes.length - 1)] || whole.length;
      groups.unshift(whole.slice(-size));
      whole = whole.slice(0, -size);
    }

    whole = groups.join(format.group);
  }

  return (isNegative ? format.negative : '') + whole + (fraction ? format.decimal + fraction : '');
}

/** Returns the value one step up or down, kept inside the range. An empty editor steps from zero. */
export function stepNumber(value, up, rules) {
  const { minimum, maximum } = rules;
  let current = value ?? '0';
  if (minimum != null && compareNumbers(current, minimum) < 0) {
    current = minimum;
  }

  if (maximum != null && compareNumbers(current, maximum) > 0) {
    current = maximum;
  }

  const scale = Math.max(fractionLength(current), fractionLength(rules.increment));
  const change = toUnits(rules.increment, scale);
  const next = toText(toUnits(current, scale) + (up ? change : -change), scale);
  if (up && maximum != null && compareNumbers(next, maximum) > 0) {
    return maximum;
  }

  if (!up && minimum != null && compareNumbers(next, minimum) < 0) {
    return minimum;
  }

  return roundNumber(next, rules.places);
}

const letter = /^\p{L}$/u;
const maskPositions = {
  '0': { required: true, accepts: c => /^\p{Nd}$/u.test(c) },
  '9': { required: false, accepts: c => /^\p{Nd}$/u.test(c) },
  '#': { required: false, accepts: c => /^[\p{Nd}+-]$/u.test(c) },
  'L': { required: true, accepts: c => letter.test(c) },
  '?': { required: false, accepts: c => letter.test(c) },
  '&': { required: true, accepts: c => /^\P{C}$/u.test(c) },
  'C': { required: false, accepts: c => /^\P{C}$/u.test(c) },
  'A': { required: true, accepts: c => /^[\p{L}\p{Nd}]$/u.test(c) },
  'a': { required: false, accepts: c => /^[\p{L}\p{Nd}]$/u.test(c) },
};

/** Reads a mask in the language of the .NET class MaskedTextProvider. */
export function parseMask(mask, format = invariantFormat) {
  const literals = { '.': format.decimal, ',': format.group, ':': format.time, '/': format.date };
  const positions = [];
  let change = text => text;
  for (let index = 0; index < mask.length; index++) {
    const character = mask[index];
    if (character === '\\' && index + 1 < mask.length) {
      positions.push({ literal: mask[++index] });
    } else if (character === '>') {
      change = text => text.toUpperCase();
    } else if (character === '<') {
      change = text => text.toLowerCase();
    } else if (character === '|') {
      change = text => text;
    } else if (maskPositions[character]) {
      positions.push({ ...maskPositions[character], change });
    } else {
      positions.push({ literal: literals[character] ?? character });
    }
  }

  return positions;
}

/** Places typed characters into a mask and drops those that do not fit. Returns { text, isComplete }. */
export function applyMask(positions, typed) {
  let text = '';
  let pending = '';
  let index = 0;
  for (const character of typed) {
    // A typed literal is already part of the mask.
    if (positions[index]?.literal === character) {
      pending += character;
      index++;
      continue;
    }

    let next = index;
    let literals = '';
    while (next < positions.length && positions[next].literal !== undefined) {
      literals += positions[next++].literal;
    }

    if (positions[next]?.accepts(character)) {
      text += pending + literals + positions[next].change(character);
      pending = '';
      index = next + 1;
    }
  }

  return { text, isComplete: !positions.slice(index).some(position => position.required) };
}

/** Compares without case and accents. Only marks of Latin, Greek and Cyrillic text are dropped: in other scripts they are vowels. */
export function isMatch(item, query, mode = 'contains') {
  const fold = text => text.normalize('NFD').replace(/[\u0300-\u036f]/g, '').toLocaleLowerCase();
  return mode === 'startswith' ? fold(item).startsWith(fold(query)) : fold(item).includes(fold(query));
}

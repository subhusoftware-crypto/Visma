import { EnvironmentProviders, InjectionToken, makeEnvironmentProviders } from '@angular/core';

/** The texts that the components show or announce. */
export interface SubhuTexts {
  close: string;
  required: string;
  noMatches: string;
  moreMatches: string;
  showList: string;
  moreActions: string;
  increase: string;
  decrease: string;
  invalidNumber: string;
  invalidDate: string;
  invalidTime: string;
  invalidInput: string;
  incompleteInput: string;
  /** `{0}` is the smallest and `{1}` the largest value. */
  outOfRange: string;
  info: string;
  success: string;
  warning: string;
  error: string;
  notifications: string;
  busy: string;
  /** The message of the validator `required` when the application gives none. */
  valueRequired: string;
  invalidEmail: string;
  /** `{0}` is the number of characters. */
  tooShort: string;
  /** `{0}` is the number of characters. */
  tooLong: string;
  /** `{0}` is the smallest value. */
  tooSmall: string;
  /** `{0}` is the largest value. */
  tooLarge: string;
}

const english: SubhuTexts = {
  close: 'Close',
  required: 'Required',
  noMatches: 'No matches',
  moreMatches: 'Keep typing to see more matches',
  showList: 'Show list',
  moreActions: 'More actions',
  increase: 'Increase',
  decrease: 'Decrease',
  invalidNumber: 'Enter a number.',
  invalidDate: 'Enter a valid date.',
  invalidTime: 'Enter a valid time.',
  invalidInput: 'Enter a valid value.',
  incompleteInput: 'Complete this field.',
  outOfRange: 'Enter a value from {0} to {1}.',
  info: 'Information',
  success: 'Success',
  warning: 'Warning',
  error: 'Error',
  notifications: 'Notifications',
  busy: 'Working',
  valueRequired: 'Fill in this field.',
  invalidEmail: 'Enter an email address.',
  tooShort: 'Enter at least {0} characters.',
  tooLong: 'Enter at most {0} characters.',
  tooSmall: 'Enter {0} or more.',
  tooLarge: 'Enter {0} or less.',
};

/** The texts in use. The default is English. */
export const SUBHU_TEXTS = new InjectionToken<SubhuTexts>('SUBHU_TEXTS', {
  providedIn: 'root',
  factory: () => english,
});

/** Replaces some or all texts, for example with a translation. */
export function provideSubhuTexts(texts: Partial<SubhuTexts>): EnvironmentProviders {
  return makeEnvironmentProviders([{ provide: SUBHU_TEXTS, useValue: { ...english, ...texts } }]);
}

export function fillText(text: string, ...values: unknown[]): string {
  return text.replace(/\{(\d)\}/g, (_, index) => String(values[Number(index)]));
}

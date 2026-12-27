import {
  booleanAttribute,
  ChangeDetectionStrategy,
  Component,
  computed,
  input,
  model,
  numberAttribute,
} from '@angular/core';
import { transformedValue } from '@angular/forms/signals';
import { injectTextFormat, numberToText } from '../core/number-format';
import { formatNumber, parseNumber, stepNumber, SubhuNumberRules } from '../core/rules';
import { fillText } from '../core/text';
import { SubhuEditor, SubhuParsedEditor } from './editor';
import { SubhuField } from './field';

/**
 * An editor for numbers in the locale of the application (`LOCALE_ID`). The value changes when the user leaves the editor. A
 * JavaScript number is exact to about 15 digits, so keep larger amounts as text on the server.
 */
@Component({
  selector: 'subhu-numeric-box',
  imports: [SubhuField],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { style: 'display: block' },
  template: `
    <subhu-field [editor]="this">
      <span class="vui-group">
        <input
          #box
          class="vui-input vui-number"
          type="text"
          role="spinbutton"
          inputmode="decimal"
          autocomplete="off"
          [id]="inputId()"
          [attr.name]="name() || null"
          [value]="text()"
          [disabled]="isDisabled()"
          [readOnly]="readonly()"
          [attr.placeholder]="placeholder()"
          [attr.aria-valuenow]="value()"
          [attr.aria-valuemin]="min()"
          [attr.aria-valuemax]="max()"
          [attr.aria-label]="label() ? null : ariaLabel()"
          [attr.aria-required]="ariaRequired()"
          [attr.aria-invalid]="ariaInvalid()"
          [attr.aria-describedby]="descriptionId()"
          (change)="commit()"
          (blur)="leave()"
          (keydown.arrowUp)="$event.preventDefault(); step(true)"
          (keydown.arrowDown)="$event.preventDefault(); step(false)"
        />
        <!-- The keyboard uses the Up and Down keys, so the buttons stay out of the tab order. -->
        <span class="vui-spin">
          <button
            type="button"
            tabindex="-1"
            [disabled]="isLocked()"
            [attr.aria-label]="texts.increase"
            (mousedown)="$event.preventDefault()"
            (click)="step(true)"
          >
            <span class="vui-chevron vui-up" aria-hidden="true"></span>
          </button>
          <button
            type="button"
            tabindex="-1"
            [disabled]="isLocked()"
            [attr.aria-label]="texts.decrease"
            (mousedown)="$event.preventDefault()"
            (click)="step(false)"
          >
            <span class="vui-chevron" aria-hidden="true"></span>
          </button>
        </span>
      </span>
    </subhu-field>
  `,
})
export class SubhuNumericBox extends SubhuParsedEditor<number | null> {
  readonly value = model<number | null>(null);
  protected readonly emptyValue = null;
  /** The smallest accepted value. */
  readonly min = input<number>();
  /** The largest accepted value. */
  readonly max = input<number>();
  /** The amount added or removed by the buttons and by the Up and Down keys. */
  readonly increment = input(1, { transform: numberAttribute });
  /** The number of decimals kept and shown. */
  readonly decimalPlaces = input(0, { transform: numberAttribute });
  /** Whether the formatted value contains group separators. */
  readonly thousandsSeparator = input(false, { transform: booleanAttribute });
  /** The hint shown while the editor is empty. It does not replace a label. */
  readonly placeholder = input<string>();

  private readonly textFormat = injectTextFormat();
  private readonly rules = computed<SubhuNumberRules>(() => ({
    minimum: toText(this.min()),
    maximum: toText(this.max()),
    increment: numberToText(this.increment()),
    places: this.decimalPlaces(),
    grouped: this.thousandsSeparator(),
  }));
  protected readonly text = transformedValue<number | null, string>(this.value, {
    parse: (typed) => {
      const { value, error } = parseNumber(typed, this.rules(), this.textFormat);
      return error
        ? { error: { kind: error, message: this.explain(error) } }
        : { value: value === null ? null : Number(value) };
    },
    format: (value) => this.format(value),
  });
  protected override readonly inputErrors = this.text.parseErrors;

  protected format(value: number | null): string {
    return formatNumber(toText(value), this.rules(), this.textFormat);
  }

  protected step(up: boolean): void {
    if (this.isLocked()) {
      return;
    }

    const rules = this.rules();
    // Text that was typed and not committed yet counts, also when it is outside the range.
    const { value } = parseNumber(
      this.box().nativeElement.value,
      { ...rules, minimum: null, maximum: null },
      this.textFormat,
    );
    this.commit(formatNumber(stepNumber(value, up, rules), rules, this.textFormat));
  }

  private explain(error: 'number' | 'range'): string {
    const show = (limit: number | undefined) =>
      limit === undefined
        ? '…'
        : formatNumber(
            numberToText(limit),
            {
              ...this.rules(),
              places: Math.max(this.decimalPlaces(), numberToText(limit).split('.')[1]?.length ?? 0),
            },
            this.textFormat,
          );
    return error === 'range'
      ? fillText(this.texts.outOfRange, show(this.min()), show(this.max()))
      : this.texts.invalidNumber;
  }
}

const toText = (value: number | null | undefined) =>
  value === null || value === undefined || Number.isNaN(value) ? null : numberToText(value);

const dateTemplate = `
  <subhu-field [editor]="this">
    <input #box class="vui-input" [type]="inputType" [id]="inputId()" [attr.name]="name() || null" [value]="text()" [disabled]="isDisabled()"
      [readOnly]="readonly()" [attr.min]="min()" [attr.max]="max()"
      [attr.aria-label]="label() ? null : ariaLabel()" [attr.aria-required]="ariaRequired()" [attr.aria-invalid]="ariaInvalid()"
      [attr.aria-describedby]="descriptionId()" (change)="commit()" (blur)="checkText(); leave()" />
  </subhu-field>
`;

/** An editor for a date. The value is text in the form `yyyy-MM-dd`, so it has no time zone. The browser draws the calendar. */
@Component({
  selector: 'subhu-date-picker',
  imports: [SubhuField],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { style: 'display: block' },
  template: dateTemplate,
})
export class SubhuDatePicker extends SubhuParsedEditor<string | null> {
  readonly value = model<string | null>(null);
  protected readonly emptyValue = null;
  protected readonly inputType: 'date' | 'time' = 'date';
  /** The earliest accepted value, in the form of the value. */
  readonly min = input<string>();
  /** The latest accepted value, in the form of the value. */
  readonly max = input<string>();

  protected readonly text = transformedValue<string | null, string>(this.value, {
    parse: (typed) => {
      if (this.box().nativeElement.validity.badInput) {
        return { error: { kind: 'incomplete', message: this.invalidText } };
      }

      const [min, max] = [this.min(), this.max()];
      if (typed && ((min && typed < min) || (max && typed > max))) {
        return {
          error: {
            kind: 'range',
            message: fillText(this.texts.outOfRange, this.show(min), this.show(max)),
          },
        };
      }

      return { value: typed || null };
    },
    format: (value) => this.format(value),
  });
  protected override readonly inputErrors = this.text.parseErrors;

  protected get invalidText(): string {
    return this.texts.invalidDate;
  }

  protected show(limit: string | undefined): string {
    return limit ? new Date(limit + 'T00:00').toLocaleDateString(document.documentElement.lang || undefined) : '…';
  }

  protected format(value: string | null): string {
    return value ?? '';
  }

  /** A browser raises no `change` event for an incomplete date, because its value is still empty. */
  protected checkText(): void {
    if (this.box().nativeElement.validity.badInput) {
      this.commit();
    }
  }
}

/** An editor for a time of day. The value is text in the form `HH:mm`. */
@Component({
  selector: 'subhu-time-picker',
  imports: [SubhuField],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { style: 'display: block' },
  template: dateTemplate,
})
export class SubhuTimePicker extends SubhuDatePicker {
  protected override readonly inputType = 'time';

  protected override get invalidText(): string {
    return this.texts.invalidTime;
  }

  protected override show(limit: string | undefined): string {
    return limit ?? '…';
  }
}

const checkTemplate = `
  <subhu-field [editor]="this" [inlineLabel]="true">
    <label class="vui-check">
      <input #box type="checkbox" [class]="cssClass" [attr.role]="role" [id]="inputId()" [attr.name]="name() || null" [checked]="value()"
        [disabled]="isLocked()" [attr.aria-label]="label() ? null : ariaLabel()" [attr.aria-required]="ariaRequired()"
        [attr.aria-invalid]="ariaInvalid()" [attr.aria-describedby]="descriptionId()" (change)="change(box.checked)" (blur)="leave()" />
      <span>{{ label() }}@if (required()) {<span class="vui-required" aria-hidden="true">*</span>}</span>
    </label>
  </subhu-field>
`;

/** A check box. */
@Component({
  selector: 'subhu-check-box',
  imports: [SubhuField],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { style: 'display: block' },
  template: checkTemplate,
})
export class SubhuCheckBox extends SubhuEditor<boolean> {
  readonly value = model(false);
  protected readonly emptyValue = false;
  protected readonly cssClass: string = 'vui-checkbox';
  protected readonly role: string | null = null;
}

/** A switch for something that takes effect at once. */
@Component({
  selector: 'subhu-toggle-switch',
  imports: [SubhuField],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { style: 'display: block' },
  template: checkTemplate,
})
export class SubhuToggleSwitch extends SubhuCheckBox {
  protected override readonly cssClass = 'vui-switch';
  protected override readonly role = 'switch';
}

import { ChangeDetectionStrategy, Component, computed, input, model, numberAttribute } from '@angular/core';
import { transformedValue } from '@angular/forms/signals';
import { injectTextFormat } from '../core/number-format';
import { applyMask, parseMask } from '../core/rules';
import { SubhuEditor, SubhuParsedEditor } from './editor';
import { SubhuField } from './field';

/** A single-line text editor. The value changes on every key press. */
@Component({
  selector: 'subhu-text-box',
  imports: [SubhuField],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { style: 'display: block' },
  template: `
    <subhu-field [editor]="this">
      <input
        #box
        class="vui-input"
        [type]="type()"
        [id]="inputId()"
        [attr.name]="name() || null"
        [value]="value()"
        [disabled]="isDisabled()"
        [readOnly]="readonly()"
        [attr.placeholder]="placeholder()"
        [attr.maxlength]="maxLength()"
        [attr.autocomplete]="autocomplete()"
        [attr.aria-label]="label() ? null : ariaLabel()"
        [attr.aria-required]="ariaRequired()"
        [attr.aria-invalid]="ariaInvalid()"
        [attr.aria-describedby]="descriptionId()"
        (input)="change(box.value)"
        (blur)="leave()"
      />
    </subhu-field>
  `,
})
export class SubhuTextBox extends SubhuEditor<string> {
  readonly value = model('');
  protected readonly emptyValue = '';
  /** The HTML input type, for example `text`, `email`, `tel` or `password`. */
  readonly type = input('text');
  /** The hint shown while the editor is empty. It does not replace a label. */
  readonly placeholder = input<string>();
  /** The largest number of characters the user can type. */
  readonly maxLength = input<number>();
  /** What the browser may fill in, for example `email` or `current-password`. */
  readonly autocomplete = input<string>();
}

/** A text editor with several lines. */
@Component({
  selector: 'subhu-text-area',
  imports: [SubhuField],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { style: 'display: block' },
  template: `
    <subhu-field [editor]="this">
      <textarea
        #box
        class="vui-input vui-textarea"
        [rows]="rows()"
        [id]="inputId()"
        [attr.name]="name() || null"
        [value]="value()"
        [disabled]="isDisabled()"
        [readOnly]="readonly()"
        [attr.placeholder]="placeholder()"
        [attr.maxlength]="maxLength()"
        [attr.aria-label]="label() ? null : ariaLabel()"
        [attr.aria-required]="ariaRequired()"
        [attr.aria-invalid]="ariaInvalid()"
        [attr.aria-describedby]="descriptionId()"
        (input)="change(box.value)"
        (blur)="leave()"
      ></textarea>
    </subhu-field>
  `,
})
export class SubhuTextArea extends SubhuEditor<string> {
  readonly value = model('');
  protected readonly emptyValue = '';
  /** The number of visible lines. */
  readonly rows = input(4, { transform: numberAttribute });
  /** The hint shown while the editor is empty. It does not replace a label. */
  readonly placeholder = input<string>();
  /** The largest number of characters the user can type. */
  readonly maxLength = input<number>();
}

/** A text editor that accepts only characters that fit a pattern. The value changes when the user leaves it. */
@Component({
  selector: 'subhu-masked-text-box',
  imports: [SubhuField],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { style: 'display: block' },
  template: `
    <subhu-field [editor]="this">
      <input
        #box
        class="vui-input"
        type="text"
        autocomplete="off"
        [id]="inputId()"
        [attr.name]="name() || null"
        [value]="text()"
        [disabled]="isDisabled()"
        [readOnly]="readonly()"
        [attr.placeholder]="placeholder() ?? hint()"
        [attr.aria-label]="label() ? null : ariaLabel()"
        [attr.aria-required]="ariaRequired()"
        [attr.aria-invalid]="ariaInvalid()"
        [attr.aria-describedby]="descriptionId()"
        (input)="fit()"
        (change)="commit()"
        (blur)="leave()"
      />
    </subhu-field>
  `,
})
export class SubhuMaskedTextBox extends SubhuParsedEditor<string> {
  readonly value = model('');
  protected readonly emptyValue = '';
  /**
   * The input pattern, for example `(000) 000-0000`: `0` is a digit, `L` a letter, `A` a letter or digit; `9`, `?` and `a` are
   * the same but optional. The value includes the fixed characters.
   */
  readonly mask = input.required<string>();
  /** The hint shown while the editor is empty. The default shows the pattern with `_` for each position. */
  readonly placeholder = input<string>();

  private readonly textFormat = injectTextFormat();
  private readonly positions = computed(() => parseMask(this.mask(), this.textFormat));
  protected readonly hint = computed(() =>
    this.positions()
      .map((position) => position.literal ?? '_')
      .join(''),
  );
  protected readonly text = transformedValue<string, string>(this.value, {
    parse: (typed) => {
      const { text, isComplete } = applyMask(this.positions(), typed);
      return text && !isComplete
        ? { error: { kind: 'incomplete', message: this.texts.incompleteInput } }
        : { value: text };
    },
    format: (value) => this.format(value),
  });
  protected override readonly inputErrors = this.text.parseErrors;

  protected format(value: string): string {
    return value;
  }

  /** Drops characters that do not fit and adds the fixed ones while the user types. */
  protected fit(): void {
    const box = this.box().nativeElement;
    // The distance from the end stays the same when characters are added in front of the caret.
    const fromEnd = box.value.length - (box.selectionStart ?? box.value.length);
    const { text } = applyMask(this.positions(), box.value);
    if (text !== box.value) {
      box.value = text;
      const caret = Math.max(0, text.length - fromEnd);
      box.setSelectionRange(caret, caret);
    }
  }
}

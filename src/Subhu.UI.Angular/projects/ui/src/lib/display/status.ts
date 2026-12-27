import {
  booleanAttribute,
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  input,
  numberAttribute,
} from '@angular/core';
import { SUBHU_TEXTS } from '../core/text';
import type { SubhuSeverity } from '../core/theme';

/** The symbol of a severity. The shape differs per severity so that color is not the only cue. */
@Component({
  selector: 'subhu-severity-icon',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { style: 'display: contents' },
  template: `
    <svg
      [attr.class]="'vui-icon vui-icon-' + severity()"
      viewBox="0 0 16 16"
      role="img"
      [attr.aria-label]="texts[severity()]"
    >
      @if (severity() === 'warning') {
        <path class="vui-icon-fill" d="M8 1 15.5 15H.5z" />
      } @else {
        <circle class="vui-icon-fill" cx="8" cy="8" r="7.5" />
      }
      <path class="vui-icon-mark" [attr.d]="mark()" />
    </svg>
  `,
})
export class SubhuSeverityIcon {
  readonly severity = input.required<SubhuSeverity>();
  protected readonly texts = inject(SUBHU_TEXTS);
  protected readonly mark = computed(
    () =>
      ({
        info: 'M8 7.4V12M8 4.3v.2',
        success: 'm4.8 8.3 2.2 2.2 4.2-4.6',
        warning: 'M8 6v4M8 12.4v.2',
        error: 'M8 4v4.6M8 11.6v.2',
      })[this.severity()],
  );
}

/** A message with the symbol of its severity. Nothing is shown while the text is empty. */
@Component({
  selector: 'subhu-validation-message',
  imports: [SubhuSeverityIcon],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { style: 'display: block' },
  template: `
    @if (text()) {
      <div [class]="'vui-message vui-severity-' + severity()">
        <subhu-severity-icon [severity]="severity()" />
        <span>{{ text() }}</span>
      </div>
    }
  `,
})
export class SubhuValidationMessage {
  /** The message. */
  readonly text = input<string>();
  /** The severity of the message. */
  readonly severity = input<SubhuSeverity>('error');
}

/** A short status or count. */
@Component({
  selector: 'subhu-badge',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { '[class]': "'vui-badge vui-severity-' + severity()" },
  template: '<ng-content />',
})
export class SubhuBadge {
  /** The severity, which sets the color. */
  readonly severity = input<SubhuSeverity>('info');
}

/** A caption for an editor that has no `label` of its own. */
@Component({
  selector: 'label[subhuLabel]',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'vui-label' },
  template: `<ng-content />
    @if (required()) {
      <span class="vui-required" role="img" [attr.aria-label]="texts.required">*</span>
    }`,
})
export class SubhuLabel {
  /** Whether the label marks a required field. */
  readonly required = input(false, { transform: booleanAttribute });
  protected readonly texts = inject(SUBHU_TEXTS);
}

/** Shows how much of a task is done. */
@Component({
  selector: 'subhu-progress-bar',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    class: 'vui-progress',
    style: 'display: block',
    role: 'progressbar',
    'aria-valuemin': '0',
    '[class.vui-indeterminate]': 'indeterminate()',
    '[attr.aria-label]': 'label()',
    '[attr.aria-valuemax]': 'max()',
    '[attr.aria-valuenow]': 'indeterminate() ? null : shown()',
  },
  template: '<div [style.width.%]="indeterminate() ? null : (shown() / max()) * 100"></div>',
})
export class SubhuProgressBar {
  /** The completed amount, from 0 to `max`. */
  readonly value = input(0, { transform: numberAttribute });
  /** The amount that means complete. It must be more than zero. */
  readonly max = input(100, { transform: numberAttribute });
  /** Whether the amount of work is unknown. */
  readonly indeterminate = input(false, { transform: booleanAttribute });
  /** What the progress is about, for screen readers. */
  readonly label = input.required<string>();
  protected readonly shown = computed(() => Math.min(Math.max(this.value(), 0), this.max()));
}

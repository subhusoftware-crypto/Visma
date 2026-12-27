import { ChangeDetectionStrategy, Component, input, signal } from '@angular/core';
import { nextId } from '../editors/editor';

/**
 * Describes a control when the pointer or the focus is on it. Give the control the ID of the text:
 * `<subhu-tool-tip #tip text="..."><button [attr.aria-describedby]="tip.textId()">`.
 */
@Component({
  selector: 'subhu-tool-tip',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    class: 'vui-tooltip-host',
    '(keydown.escape)': 'dismissed.set(true)',
    '(mouseenter)': 'dismissed.set(false)',
    '(focusin)': 'dismissed.set(false)',
  },
  template:
    '<ng-content /><span [id]="textId()" role="tooltip" class="vui-tooltip" [hidden]="dismissed()">{{ text() }}</span>',
})
export class SubhuToolTip {
  /** The text to show. */
  readonly text = input.required<string>();
  /** The `id` of the text. A unique value is generated when it is not set. */
  readonly textId = input<string>(nextId());
  protected readonly dismissed = signal(false);
}

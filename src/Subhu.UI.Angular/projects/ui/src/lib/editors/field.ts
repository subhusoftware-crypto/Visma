import { ChangeDetectionStrategy, Component, inject, input } from '@angular/core';
import { SUBHU_TEXTS } from '../core/text';
import { SubhuLabel, SubhuValidationMessage } from '../display/status';
import type { SubhuEditor } from './editor';

/** The label, help text and errors around an editor. */
@Component({
  selector: 'subhu-field',
  imports: [SubhuLabel, SubhuValidationMessage],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'vui-field', '[class.vui-invalid]': 'editor().messages().length > 0' },
  template: `
    @if (editor().label() && !inlineLabel()) {
      <label
        subhuLabel
        [id]="editor().inputId() + '-label'"
        [attr.for]="editor().inputId()"
        [required]="editor().required()"
        >{{ editor().label() }}</label
      >
    }
    <ng-content />
    <div [id]="editor().descriptionId()" class="vui-description">
      <div class="vui-errors" aria-live="polite">
        @for (message of editor().messages(); track message) {
          <subhu-validation-message [text]="message" />
        }
      </div>
      @if (editor().helpText()) {
        <div class="vui-help">{{ editor().helpText() }}</div>
      }
    </div>
  `,
})
export class SubhuField {
  readonly editor = input.required<SubhuEditor<any>>();
  /** Whether the caption is a part of the editor, as in a check box. */
  readonly inlineLabel = input(false);
  protected readonly texts = inject(SUBHU_TEXTS);
}

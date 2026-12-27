import { ChangeDetectionStrategy, Component, effect, ElementRef, inject, input, model, viewChild } from '@angular/core';
import { SUBHU_TEXTS } from '../core/text';
import type { SubhuSeverity } from '../core/theme';
import { SubhuSeverityIcon } from '../display/status';
import { nextId } from '../editors/editor';

/**
 * A modal dialog. Put the buttons in an element with the attribute `subhuDialogFooter`, and give the safe choice the attribute
 * `autofocus` when an action cannot be undone.
 */
@Component({
  selector: 'subhu-dialog',
  imports: [SubhuSeverityIcon],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <!-- The native element keeps focus inside, makes the page behind it inert and returns focus when it closes. -->
    <dialog
      #dialog
      class="vui-dialog"
      [attr.aria-labelledby]="titleId"
      (cancel)="onCancel($event)"
      (close)="onClose($event)"
    >
      <header>
        @if (severity(); as severity) {
          <subhu-severity-icon [severity]="severity" />
        }
        <h2 [id]="titleId">{{ heading() }}</h2>
        <button type="button" class="vui-close" [attr.aria-label]="texts.close" (click)="open.set(false)">
          <span aria-hidden="true">×</span>
        </button>
      </header>
      <div class="vui-dialog-body"><ng-content /></div>
      <footer><ng-content select="[subhuDialogFooter]" /></footer>
    </dialog>
  `,
  styles: 'footer:not(:has(*)) { display: none; }',
})
export class SubhuDialog {
  /** Whether the dialog is open. */
  readonly open = model(false);
  /** The title. */
  readonly heading = input.required<string>();
  /** An optional severity symbol before the title. */
  readonly severity = input<SubhuSeverity>();

  protected readonly texts = inject(SUBHU_TEXTS);
  protected readonly titleId = nextId();
  private readonly dialog = viewChild.required<ElementRef<HTMLDialogElement>>('dialog');

  constructor() {
    effect(() => {
      const dialog = this.dialog().nativeElement;
      if (this.open() && !dialog.open) {
        dialog.showModal();
      } else if (!this.open() && dialog.open) {
        dialog.close();
      }
    });
  }

  protected onCancel(event: Event): void {
    // A file input inside the dialog raises the same event.
    if (event.target === this.dialog().nativeElement) {
      event.preventDefault();
      this.open.set(false);
    }
  }

  protected onClose(event: Event): void {
    // The browser reports a closed dialog later, when it can be open again.
    const dialog = this.dialog().nativeElement;
    if (event.target === dialog && !dialog.open) {
      this.open.set(false);
    }
  }
}

import { ChangeDetectionStrategy, Component, computed, effect, ElementRef, inject, input, output } from '@angular/core';
import { SUBHU_TEXTS } from '../core/text';

/** The list below a combo box or autocomplete editor. The focus stays in the input; `aria-activedescendant` names the row. */
@Component({
  selector: 'subhu-option-popup',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'vui-popup', '(mousedown)': '$event.preventDefault()' },
  template: `
    <ul [id]="listId()" class="vui-options" role="listbox" [attr.aria-label]="label()">
      @for (text of rows(); track $index) {
        <li
          [id]="listId() + '-' + $index"
          role="option"
          [class.vui-active]="$index === active()"
          [attr.aria-selected]="$index === selected()"
          (click)="pick.emit($index)"
          >{{ text }}</li
        >
      }
    </ul>
    @if (note()) {
      <div class="vui-popup-note" role="status">{{ note() }}</div>
    }
  `,
})
export class SubhuOptionPopup {
  readonly listId = input.required<string>();
  readonly label = input<string>();
  readonly rows = input.required<readonly string[]>();
  readonly active = input(-1);
  readonly selected = input(-1);
  readonly hasMore = input(false);
  readonly pick = output<number>();
  private readonly texts = inject(SUBHU_TEXTS);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
  protected readonly note = computed(() =>
    this.rows().length === 0 ? this.texts.noMatches : this.hasMore() ? this.texts.moreMatches : null,
  );

  constructor() {
    showActiveRow(this.host, () => `${this.listId()}-${this.active()}`);
  }
}

/** Scrolls the active row into the view of its list. Unlike `scrollIntoView`, this never scrolls the page. */
export function showActiveRow(host: HTMLElement, rowId: () => string): void {
  effect(() => {
    const id = rowId();
    queueMicrotask(() => {
      const row = [...host.querySelectorAll('li')].find((item) => item.id === id);
      const list = row?.parentElement;
      if (row && list) {
        const box = row.getBoundingClientRect();
        const view = list.getBoundingClientRect();
        list.scrollTop += Math.min(0, box.top - view.top) + Math.max(0, box.bottom - view.bottom);
      }
    });
  });
}

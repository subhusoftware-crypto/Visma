import {
  booleanAttribute,
  ChangeDetectionStrategy,
  Component,
  computed,
  DestroyRef,
  ElementRef,
  inject,
  input,
  output,
  signal,
  viewChild,
} from '@angular/core';
import { SUBHU_TEXTS } from '../core/text';
import type { SubhuButtonKind } from '../core/theme';
import { nextId } from '../editors/editor';

/** The look of a button, for a native button element. Set its `type` as usual. */
@Component({
  selector: 'button[subhuButton]',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    '[class]': "'vui-button vui-button-' + kind()",
    '[attr.aria-busy]': "busy() ? 'true' : null",
  },
  template: `
    @if (busy()) {
      <span class="vui-spinner" role="img" [attr.aria-label]="texts.busy"></span>
    }
    <ng-content />
  `,
})
export class SubhuButton {
  /** The visual weight of the button. */
  readonly kind = input<SubhuButtonKind>('secondary');
  /** Whether the action is running. The button then ignores clicks but keeps focus. */
  readonly busy = input(false, { transform: booleanAttribute });
  protected readonly texts = inject(SUBHU_TEXTS);

  constructor() {
    const host = inject<ElementRef<HTMLButtonElement>>(ElementRef).nativeElement;
    const block = (event: Event) => {
      if (this.busy()) {
        event.preventDefault();
        event.stopImmediatePropagation();
      }
    };
    // A capturing listener runs before the (click) of the application.
    host.addEventListener('click', block, { capture: true });
    inject(DestroyRef).onDestroy(() => host.removeEventListener('click', block, { capture: true }));
  }
}

/** An entry in the menu of a split button. */
export interface SubhuMenuAction {
  text: string;
  /** The work to do when the user picks the entry. */
  run: () => void;
  disabled?: boolean;
}

/** A button with a menu of related actions. */
@Component({
  selector: 'subhu-split-button',
  imports: [SubhuButton],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'vui-split' },
  template: `
    <button subhuButton type="button" [kind]="kind()" [disabled]="disabled()" (click)="pressed.emit($event)">
      <ng-content />
    </button>
    <button
      #toggle
      type="button"
      [id]="menuId + '-toggle'"
      [class]="'vui-button vui-split-toggle vui-button-' + kind()"
      [disabled]="disabled()"
      [attr.aria-label]="texts.moreActions"
      aria-haspopup="menu"
      [attr.aria-expanded]="isOpen()"
      [attr.aria-controls]="isOpen() ? menuId : null"
      (mousedown)="$event.preventDefault()"
      (click)="isOpen() ? close(true) : open()"
    >
      <span class="vui-chevron" aria-hidden="true"></span>
    </button>
    <ul
      #menu
      [id]="menuId"
      class="vui-popup vui-options vui-menu"
      role="menu"
      tabindex="-1"
      [hidden]="!isOpen()"
      [attr.aria-labelledby]="menuId + '-toggle'"
      [attr.aria-activedescendant]="active() >= 0 ? menuId + '-' + active() : null"
      (mousedown)="$event.preventDefault()"
      (blur)="close(false)"
      (keydown)="onKey($event)"
    >
      @for (action of actions(); track $index) {
        <li
          [id]="menuId + '-' + $index"
          role="menuitem"
          [class.vui-active]="$index === active()"
          [attr.aria-disabled]="action.disabled ? 'true' : null"
          (click)="pick($index)"
          >{{ action.text }}</li
        >
      }
    </ul>
  `,
})
export class SubhuSplitButton {
  /** The visual weight of the button. */
  readonly kind = input<SubhuButtonKind>('secondary');
  /** Whether the button and its menu are unavailable. */
  readonly disabled = input(false, { transform: booleanAttribute });
  /** The entries of the menu. */
  readonly actions = input.required<readonly SubhuMenuAction[]>();
  /** Raised when the user activates the main part of the button. */
  readonly pressed = output<MouseEvent>();

  protected readonly texts = inject(SUBHU_TEXTS);
  protected readonly menuId = nextId();
  protected readonly isOpen = signal(false);
  protected readonly active = signal(-1);
  private readonly toggle = viewChild.required<ElementRef<HTMLButtonElement>>('toggle');
  private readonly menu = viewChild.required<ElementRef<HTMLUListElement>>('menu');
  private readonly count = computed(() => this.actions().length);

  protected open(): void {
    this.isOpen.set(true);
    this.active.set(this.next(-1, 1));
    // A hidden element cannot get the focus, and the binding is updated later.
    this.menu().nativeElement.hidden = false;
    this.menu().nativeElement.focus();
  }

  protected close(focusToggle: boolean): void {
    this.isOpen.set(false);
    this.active.set(-1);
    if (focusToggle) {
      this.toggle().nativeElement.focus();
    }
  }

  protected pick(index: number): void {
    const action = this.actions()[index];
    if (action && !action.disabled) {
      this.close(true);
      action.run();
    }
  }

  protected onKey(event: KeyboardEvent): void {
    const work = {
      ArrowDown: () => this.active.set(this.next(this.active(), 1)),
      ArrowUp: () => this.active.set(this.next(this.active(), -1)),
      Home: () => this.active.set(this.next(-1, 1)),
      End: () => this.active.set(this.next(this.count(), -1)),
      Enter: () => this.pick(this.active()),
      ' ': () => this.pick(this.active()),
      Escape: () => this.close(true),
    }[event.key];
    if (work) {
      event.preventDefault();
      work();
    }
  }

  private next(from: number, step: number): number {
    for (let index = from + step; index >= 0 && index < this.count(); index += step) {
      if (!this.actions()[index].disabled) {
        return index;
      }
    }

    return from >= 0 && from < this.count() ? from : -1;
  }
}

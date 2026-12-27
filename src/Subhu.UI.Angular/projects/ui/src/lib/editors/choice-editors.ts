import {
  ChangeDetectionStrategy,
  Component,
  computed,
  DestroyRef,
  Directive,
  inject,
  input,
  model,
  numberAttribute,
  output,
  signal,
} from '@angular/core';
import { isMatch, SubhuFilterMode } from '../core/rules';
import { nextId, SubhuEditor } from './editor';
import { SubhuField } from './field';
import { showActiveRow, SubhuOptionPopup } from './option-popup';

/** An option of a radio group. */
export interface SubhuOption<T> {
  value: T;
  text: string;
  disabled?: boolean;
}

/** The base of editors that choose from items. */
@Directive()
export abstract class SubhuItemEditor<TItem, TValue> extends SubhuEditor<TValue | null> {
  readonly value = model<TValue | null>(null);
  protected readonly emptyValue = null;
  /** The items to choose from. */
  readonly items = input.required<readonly TItem[]>();
  /** Returns the text of an item. The default is the item itself as text. */
  readonly itemText = input<(item: TItem) => string>((item) => String(item));
  /** Returns the value of an item. The default is the item itself. */
  readonly itemValue = input<(item: TItem) => TValue>((item) => item as unknown as TValue);

  protected isSelected(item: TItem): boolean {
    return Object.is(this.itemValue()(item), this.value());
  }
}

/** A list that opens below the editor. The user can type to find an item. */
@Component({
  selector: 'subhu-combo-box',
  imports: [SubhuField, SubhuOptionPopup],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { style: 'display: block' },
  template: `
    <subhu-field [editor]="this">
      <span class="vui-group">
        <input
          #box
          class="vui-input"
          type="text"
          role="combobox"
          autocomplete="off"
          aria-autocomplete="list"
          [id]="inputId()"
          [value]="query() ?? selectedText()"
          [disabled]="isDisabled()"
          [readOnly]="readonly()"
          [attr.placeholder]="placeholder()"
          [attr.aria-expanded]="isOpen()"
          [attr.aria-controls]="isOpen() ? listId : null"
          [attr.aria-activedescendant]="isOpen() && active() >= 0 ? listId + '-' + active() : null"
          [attr.aria-label]="label() ? null : ariaLabel()"
          [attr.aria-required]="ariaRequired()"
          [attr.aria-invalid]="ariaInvalid()"
          [attr.aria-describedby]="descriptionId()"
          (input)="search(box.value)"
          (click)="open()"
          (keydown)="onKey($event)"
          (blur)="commit()"
        />
        <button
          type="button"
          class="vui-group-button"
          tabindex="-1"
          [disabled]="isLocked()"
          [attr.aria-label]="texts.showList"
          (mousedown)="$event.preventDefault()"
          (click)="toggle(box)"
        >
          <span class="vui-chevron" aria-hidden="true"></span>
        </button>
        @if (isOpen()) {
          <subhu-option-popup
            [listId]="listId"
            [label]="label()"
            [rows]="rows()"
            [active]="active()"
            [selected]="selected()"
            [hasMore]="hasMore()"
            (pick)="pick($event)"
          />
        }
      </span>
    </subhu-field>
  `,
})
export class SubhuComboBox<TItem, TValue = TItem> extends SubhuItemEditor<TItem, TValue> {
  /** The hint shown while nothing is selected. It does not replace a label. */
  readonly placeholder = input<string>();
  /** How items are compared with the typed text. */
  readonly filterMode = input<SubhuFilterMode>('contains');
  /** The largest number of rows shown at once. The user types to reach the other items. */
  readonly maximumRows = input(100, { transform: numberAttribute });

  protected readonly listId = nextId();
  protected readonly isOpen = signal(false);
  protected readonly active = signal(-1);
  /** The typed text, or null while the editor shows the selected item. */
  protected readonly query = signal<string | null>(null);
  private readonly found = computed(() =>
    this.items().filter((item) => isMatch(this.itemText()(item), this.query() ?? '', this.filterMode())),
  );
  private readonly matches = computed(() => this.found().slice(0, this.maximumRows()));
  protected readonly rows = computed(() => this.matches().map(this.itemText()));
  protected readonly hasMore = computed(() => this.found().length > this.maximumRows());
  protected readonly selected = computed(() => this.matches().findIndex((item) => this.isSelected(item)));
  protected readonly selectedText = computed(() => {
    const item = this.items().find((candidate) => this.isSelected(candidate));
    return item === undefined ? '' : this.itemText()(item);
  });

  protected open(): void {
    if (!this.isOpen() && !this.isLocked()) {
      this.isOpen.set(true);
      this.active.set(this.selected());
    }
  }

  protected toggle(box: HTMLInputElement): void {
    if (this.isOpen()) {
      this.close();
    } else {
      box.focus();
      this.open();
    }
  }

  protected search(text: string): void {
    this.query.set(text);
    this.isOpen.set(true);
    this.active.set(text && this.matches().length > 0 ? 0 : -1);
  }

  protected pick(index: number): void {
    this.change(this.itemValue()(this.matches()[index]));
    this.query.set(null);
    this.close();
  }

  protected onKey(event: KeyboardEvent): void {
    if (event.key === 'ArrowDown' || event.key === 'ArrowUp') {
      event.preventDefault();
      if (this.isOpen()) {
        const last = this.matches().length - 1;
        this.active.update((index) =>
          Math.min(Math.max(index + (event.key === 'ArrowDown' ? 1 : -1), Math.min(0, last)), last),
        );
      } else {
        this.open();
      }
    } else if (event.key === 'Enter' && this.isOpen() && this.active() >= 0) {
      // Without an active row, Enter submits the form as usual.
      event.preventDefault();
      this.pick(this.active());
    } else if (event.key === 'Escape' && (this.isOpen() || this.query() !== null)) {
      // Without this, Escape would also close a dialog around the editor.
      event.preventDefault();
      this.query.set(null);
      this.close();
    }
  }

  /** An exact match is accepted and empty text clears the value. Any other text goes back to the selected item. */
  protected commit(): void {
    const text = this.query()?.trim().toLocaleLowerCase();
    if (text !== undefined) {
      const match = this.items().find((item) => this.itemText()(item).trim().toLocaleLowerCase() === text);
      if (match !== undefined) {
        this.change(this.itemValue()(match));
      } else if (!text) {
        this.change(null);
      }

      this.query.set(null);
    }

    this.close();
    this.leave();
  }

  private close(): void {
    this.isOpen.set(false);
    this.active.set(-1);
  }
}

/** A text editor that suggests texts. The user can also type another text. */
@Component({
  selector: 'subhu-auto-complete',
  imports: [SubhuField, SubhuOptionPopup],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { style: 'display: block' },
  template: `
    <subhu-field [editor]="this">
      <span class="vui-group">
        <input
          #box
          class="vui-input"
          type="text"
          role="combobox"
          autocomplete="off"
          aria-autocomplete="list"
          [id]="inputId()"
          [attr.name]="name() || null"
          [value]="value()"
          [disabled]="isDisabled()"
          [readOnly]="readonly()"
          [attr.placeholder]="placeholder()"
          [attr.maxlength]="maxLength()"
          [attr.aria-expanded]="isOpen()"
          [attr.aria-controls]="isOpen() ? listId : null"
          [attr.aria-activedescendant]="isOpen() && active() >= 0 ? listId + '-' + active() : null"
          [attr.aria-label]="label() ? null : ariaLabel()"
          [attr.aria-required]="ariaRequired()"
          [attr.aria-invalid]="ariaInvalid()"
          [attr.aria-describedby]="descriptionId()"
          (input)="change(box.value); find()"
          (keydown)="onKey($event)"
          (blur)="close(); leave()"
        />
        @if (isOpen()) {
          <subhu-option-popup
            [listId]="listId"
            [label]="label()"
            [rows]="matches()"
            [active]="active()"
            (pick)="pick($event)"
          />
        }
      </span>
    </subhu-field>
  `,
})
export class SubhuAutoComplete extends SubhuEditor<string> {
  readonly value = model('');
  protected readonly emptyValue = '';
  /** The texts to suggest. Not used when `search` is set. */
  readonly suggestions = input<readonly string[]>([]);
  /** Finds suggestions for the typed text, for example on a server. A new key press aborts the previous search. */
  readonly search = input<(text: string, signal: AbortSignal) => Promise<readonly string[]>>();
  /** The time in milliseconds without typing before `search` runs. */
  readonly searchDelay = input(250, { transform: numberAttribute });
  /** How `suggestions` are compared with the typed text. */
  readonly filterMode = input<SubhuFilterMode>('contains');
  /** The number of characters to type before suggestions appear. */
  readonly minimumLength = input(1, { transform: numberAttribute });
  /** The largest number of suggestions shown. */
  readonly maximumSuggestions = input(50, { transform: numberAttribute });
  /** The hint shown while the editor is empty. It does not replace a label. */
  readonly placeholder = input<string>();
  /** The largest number of characters the user can type. */
  readonly maxLength = input<number>();
  /** Raised when the user picks a suggestion. */
  readonly accepted = output<string>();
  /** Raised when `search` fails. The editor stays usable without suggestions. */
  readonly searchFailed = output<unknown>();

  protected readonly listId = nextId();
  protected readonly matches = signal<readonly string[]>([]);
  protected readonly isOpen = signal(false);
  protected readonly active = signal(-1);
  private running?: AbortController;

  constructor() {
    super();
    inject(DestroyRef).onDestroy(() => this.running?.abort());
  }

  protected async find(): Promise<void> {
    this.running?.abort();
    const text = this.value();
    const search = this.search();
    if (text.length < this.minimumLength() || this.isLocked()) {
      this.close();
      return;
    }

    if (!search) {
      this.show(this.suggestions().filter((item) => isMatch(item, text, this.filterMode())));
      return;
    }

    const current = (this.running = new AbortController());
    await new Promise((resolve) => setTimeout(resolve, this.searchDelay()));
    if (current.signal.aborted) {
      return;
    }

    try {
      const found = await search(text, current.signal);
      // A search that ignores its signal can still finish after a newer one started.
      if (!current.signal.aborted) {
        this.show(found);
      }
    } catch (error) {
      if (!current.signal.aborted) {
        this.close();
        this.searchFailed.emit(error);
      }
    }
  }

  protected pick(index: number): void {
    const text = this.matches()[index];
    this.change(text);
    this.close();
    this.accepted.emit(text);
  }

  protected close(): void {
    this.running?.abort();
    this.isOpen.set(false);
    this.active.set(-1);
  }

  protected onKey(event: KeyboardEvent): void {
    if (event.key === 'ArrowDown' || event.key === 'ArrowUp') {
      event.preventDefault();
      if (this.isOpen()) {
        this.active.update((index) =>
          Math.min(Math.max(index + (event.key === 'ArrowDown' ? 1 : -1), 0), this.matches().length - 1),
        );
      } else if (event.key === 'ArrowDown') {
        void this.find();
      }
    } else if (event.key === 'Enter' && this.isOpen() && this.active() >= 0) {
      event.preventDefault();
      this.pick(this.active());
    } else if (event.key === 'Escape' && this.isOpen()) {
      event.preventDefault();
      this.close();
    }
  }

  private show(found: readonly string[]): void {
    this.matches.set(found.slice(0, this.maximumSuggestions()));
    this.active.set(-1);
    this.isOpen.set(this.matches().length > 0);
  }
}

/** A list that is always open. All rows are rendered, so use a combo box for long lists. */
@Component({
  selector: 'subhu-list-box',
  imports: [SubhuField],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { style: 'display: block' },
  template: `
    <subhu-field [editor]="this">
      <ul
        class="vui-options vui-listbox"
        role="listbox"
        [id]="inputId()"
        [style.--vui-rows]="rows()"
        [attr.tabindex]="isDisabled() ? null : 0"
        [attr.aria-labelledby]="label() ? inputId() + '-label' : null"
        [attr.aria-label]="label() ? null : ariaLabel()"
        [attr.aria-disabled]="isDisabled() ? 'true' : null"
        [attr.aria-readonly]="readonly() ? 'true' : null"
        [attr.aria-activedescendant]="active() >= 0 ? inputId() + '-' + active() : null"
        [attr.aria-required]="ariaRequired()"
        [attr.aria-invalid]="ariaInvalid()"
        [attr.aria-describedby]="descriptionId()"
        (keydown)="onKey($event)"
        (blur)="leave()"
      >
        @for (item of items(); track $index) {
          <li
            [id]="inputId() + '-' + $index"
            role="option"
            [attr.aria-selected]="$index === active()"
            (click)="select($index)"
            >{{ itemText()(item) }}</li
          >
        }
      </ul>
    </subhu-field>
  `,
})
export class SubhuListBox<TItem, TValue = TItem> extends SubhuItemEditor<TItem, TValue> {
  /** The number of visible rows. */
  readonly rows = input(6, { transform: numberAttribute });
  protected readonly active = computed(() => this.items().findIndex((item) => this.isSelected(item)));

  constructor() {
    super();
    showActiveRow(this.host, () => `${this.inputId()}-${this.active()}`);
  }

  protected select(index: number): void {
    if (!this.isLocked() && index >= 0 && index < this.items().length) {
      this.change(this.itemValue()(this.items()[index]));
    }
  }

  protected onKey(event: KeyboardEvent): void {
    const target = {
      ArrowDown: this.active() + 1,
      ArrowUp: Math.max(this.active() - 1, 0),
      Home: 0,
      End: this.items().length - 1,
    }[event.key];
    if (target !== undefined) {
      event.preventDefault();
      this.select(target);
    }
  }
}

/** A group of radio buttons. */
@Component({
  selector: 'subhu-radio-group',
  imports: [SubhuField],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { style: 'display: block' },
  template: `
    <subhu-field [editor]="this" [inlineLabel]="true">
      <fieldset
        class="vui-radio-group"
        role="radiogroup"
        [id]="inputId()"
        [disabled]="isLocked()"
        [attr.aria-label]="label() ? null : ariaLabel()"
        [attr.aria-required]="ariaRequired()"
        [attr.aria-invalid]="ariaInvalid()"
        [attr.aria-describedby]="descriptionId()"
        (focusout)="leave()"
      >
        @if (label()) {
          <legend class="vui-label"
            >{{ label() }}
            @if (required()) {
              <span class="vui-required" aria-hidden="true">*</span>
            }
          </legend>
        }
        @for (option of options(); track $index) {
          <label class="vui-check">
            <input
              type="radio"
              class="vui-radio"
              [name]="inputId() + '-options'"
              [value]="$index"
              [checked]="isChosen(option)"
              [disabled]="option.disabled ?? false"
              (change)="change(option.value)"
            />
            <span>{{ option.text }}</span>
          </label>
        }
      </fieldset>
    </subhu-field>
  `,
})
export class SubhuRadioGroup<T> extends SubhuEditor<T | null> {
  readonly value = model<T | null>(null);
  protected readonly emptyValue = null;
  /** The options to choose from. */
  readonly options = input.required<readonly SubhuOption<T>[]>();

  protected isChosen(option: SubhuOption<T>): boolean {
    return Object.is(option.value, this.value());
  }
}

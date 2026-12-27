import {
  AfterContentInit,
  booleanAttribute,
  computed,
  DestroyRef,
  Directive,
  ElementRef,
  inject,
  input,
  ModelSignal,
  output,
  signal,
  Signal,
  untracked,
  viewChild,
} from '@angular/core';
import { ControlValueAccessor, NgControl, ValidationErrors, ValidatorFn } from '@angular/forms';
import type { TransformedValueSignal } from '@angular/forms/signals';
import type { Subscription } from 'rxjs';
import { fillText, SUBHU_TEXTS } from '../core/text';

/** An error of Signal Forms or of a component. */
export interface SubhuError {
  readonly kind: string;
  readonly message?: string;
}

let lastId = 0;

/** Returns an ID that is unique on the page. */
export const nextId = () => `vui-ng-${++lastId}`;

/**
 * The base of all Subhu editors. It adds a label, help text and error messages. An editor works alone with `[(value)]`, with
 * Signal Forms (`[formField]`), with Reactive Forms (`[formControl]`, `formControlName`) and with `[(ngModel)]`.
 */
@Directive()
export abstract class SubhuEditor<T> implements ControlValueAccessor, AfterContentInit {
  /** The value. */
  abstract readonly value: ModelSignal<T>;

  /** The caption. Without it, set `ariaLabel`. */
  readonly label = input<string>();
  /** The name for screen readers when there is no caption. */
  readonly ariaLabel = input<string>();
  /** A short explanation shown below the editor. */
  readonly helpText = input<string>();
  /** An error set by the application. The errors of a form are shown as well. */
  readonly errorText = input<string>();
  /** The `id` of the input element. A unique value is generated when it is not set. */
  readonly inputId = input<string>(nextId());
  /** The name of the input element. */
  readonly name = input<string>('');
  /** Whether the editor is unavailable. */
  readonly disabled = input(false, { transform: booleanAttribute });
  /** Whether the user can read and copy, but not change, the value. */
  readonly readonly = input(false, { transform: booleanAttribute });
  /** Whether the caption marks the field as required. This does not validate the value. */
  readonly required = input(false, { transform: booleanAttribute });
  /** The errors of the field. Signal Forms sets this. */
  readonly errors = input<readonly SubhuError[]>([]);
  /** Whether the user has left the editor. Signal Forms sets this. Errors of a form are shown from then on. */
  readonly touched = input(false);
  /** Raised when the user leaves the editor. */
  readonly touch = output<void>();

  protected readonly texts = inject(SUBHU_TEXTS);
  protected readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
  private readonly control = inject(NgControl, { self: true, optional: true });
  private readonly disabledByForm = signal(false);
  private readonly formErrors = signal<readonly SubhuError[]>([]);
  private subscription?: Subscription;
  private validatedControl: NgControl['control'] = null;
  private isReady = false;
  private notifyChange: (value: T) => void = () => {};
  private notifyTouched: () => void = () => {};

  /** The errors in the typed text. */
  protected readonly inputErrors: Signal<readonly SubhuError[]> = signal([]);

  readonly isDisabled = computed(() => this.disabled() || this.disabledByForm());
  readonly isLocked = computed(() => this.isDisabled() || this.readonly());

  /** The messages below the editor. */
  readonly messages = computed(() => {
    const typed = this.inputErrors();
    // The form also reports the errors in the typed text.
    const fromForm = [...this.formErrors(), ...(this.touched() ? this.errors() : [])].filter((error) =>
      typed.every((item) => item.kind !== error.kind),
    );
    const own = this.errorText();
    return [...(own ? [own] : []), ...[...typed, ...fromForm].map((error) => this.describe(error))];
  });
  readonly descriptionId = computed(() => this.inputId() + '-description');
  readonly ariaInvalid = computed(() => (this.messages().length > 0 ? 'true' : null));
  readonly ariaRequired = computed(() => (this.required() ? 'true' : null));

  constructor() {
    // Signal Forms also provides an NgControl for older components, but it sets the inputs of this class by itself.
    if (this.control instanceof NgControl) {
      this.control.valueAccessor = this;
    }

    inject(DestroyRef).onDestroy(() => this.disconnect());
  }

  /** Moves the focus into the editor. Signal Forms calls this in `focusBoundControl`. */
  focus(options?: FocusOptions): void {
    const chosen = this.host.querySelector<HTMLElement>('input[type=radio]:checked');
    (chosen ?? this.host.querySelector<HTMLElement>('input:not(:disabled), textarea, [role=listbox]'))?.focus(options);
  }

  /** The value when the form has none. */
  protected abstract readonly emptyValue: T;

  /** Sets a value that the user chose. */
  protected change(value: T): void {
    const before = untracked(this.value);
    this.value.set(value);
    this.report(before);
  }

  /** Tells the form about a value that the user changed. */
  protected report(before: T): void {
    const value = untracked(this.value);
    if (!Object.is(before, value)) {
      this.notifyChange(value);
    }

    this.checkInput();
  }

  /** Tells the form that the errors in the typed text may have changed. */
  private checkInput(): void {
    const control = this.validatedControl;
    if (control && !!control.errors?.['subhuInput'] !== untracked(this.inputErrors).length > 0) {
      control.updateValueAndValidity();
    }
  }

  protected leave(): void {
    this.notifyTouched();
    this.touch.emit();
  }

  writeValue(value: T | null | undefined): void {
    this.value.set(value ?? this.emptyValue);
  }

  registerOnChange(notify: (value: T) => void): void {
    this.notifyChange = notify;
    if (this.isReady) {
      // The form directive got another control. It keeps the new one after this call.
      queueMicrotask(() => this.connect());
    }
  }

  registerOnTouched(notify: () => void): void {
    this.notifyTouched = notify;
  }

  setDisabledState(isDisabled: boolean): void {
    this.disabledByForm.set(isDisabled);
  }

  ngAfterContentInit(): void {
    this.isReady = true;
    this.connect();
  }

  /** Follows the errors of a control of Reactive Forms or ngModel. */
  private connect(): void {
    this.disconnect();
    const control = this.control instanceof NgControl ? this.control.control : null;
    if (!control) {
      return;
    }

    this.validatedControl = control;
    control.addValidators(this.validateInput);
    const read = () => this.formErrors.set(control.touched && control.errors ? toErrors(control.errors) : []);
    this.subscription = control.events.subscribe(read);
    read();
  }

  private disconnect(): void {
    this.subscription?.unsubscribe();
    this.validatedControl?.removeValidators(this.validateInput);
    this.validatedControl = null;
  }

  // The message is not here, because the editor shows it already.
  private readonly validateInput: ValidatorFn = (): ValidationErrors | null =>
    untracked(this.inputErrors).length > 0 ? { subhuInput: true } : null;

  private describe(error: SubhuError): string {
    if (error.message) {
      return error.message;
    }

    const details = error as unknown as Record<string, unknown>;
    switch (error.kind) {
      case 'required':
        return this.texts.valueRequired;
      case 'email':
        return this.texts.invalidEmail;
      case 'min':
        return fillText(this.texts.tooSmall, details['min']);
      case 'max':
        return fillText(this.texts.tooLarge, details['max']);
      case 'minLength':
        return fillText(this.texts.tooShort, details['minLength']);
      case 'maxLength':
        return fillText(this.texts.tooLong, details['maxLength']);
      default:
        return this.texts.invalidInput;
    }
  }
}

/** The base of editors whose text is not the value itself. They read the text when the user leaves the editor. */
@Directive()
export abstract class SubhuParsedEditor<T> extends SubhuEditor<T> {
  protected readonly box = viewChild.required<ElementRef<HTMLInputElement>>('box');

  /** The shown text. Its errors reach Signal Forms without further code. */
  protected abstract readonly text: TransformedValueSignal<string>;

  /**
   * Reads the text into the value. Valid text is then shown in its usual format. Other text stays, so that the user can correct
   * it, and the value does not change.
   */
  protected commit(typed = this.box().nativeElement.value): void {
    const before = untracked(this.value);
    this.text.set(typed);
    if (untracked(this.text.parseErrors).length === 0) {
      this.showValue();
    }

    this.report(before);
  }

  override writeValue(value: T | null | undefined): void {
    if (untracked(this.text.parseErrors).length > 0) {
      // The value can be the same as before, and then nothing else would remove the wrong text.
      this.box().nativeElement.value = '';
      this.text.set('');
    }

    super.writeValue(value);
  }

  protected abstract format(value: T): string;

  private showValue(): void {
    const text = this.format(untracked(this.value));
    this.text.set(text);
    // The binding does nothing when the text is the same as the one before the user typed.
    this.box().nativeElement.value = text;
  }
}

/** Turns the errors of Reactive Forms into the form that Signal Forms uses. */
function toErrors(errors: ValidationErrors): SubhuError[] {
  return Object.entries(errors)
    .filter(([key]) => key !== 'subhuInput')
    .map(([key, value]) => {
      if (typeof value === 'string') {
        return { kind: key, message: value };
      }

      // The names differ only in minlength and maxlength.
      const kind = key === 'minlength' ? 'minLength' : key === 'maxlength' ? 'maxLength' : key;
      return {
        [kind]: value?.requiredLength,
        ...(typeof value === 'object' ? value : {}),
        kind,
      };
    });
}

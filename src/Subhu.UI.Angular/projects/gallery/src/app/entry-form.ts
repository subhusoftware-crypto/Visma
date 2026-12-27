import { JsonPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, ElementRef, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import {
  SubhuAutoComplete,
  SubhuBadge,
  SubhuButton,
  SubhuCheckBox,
  SubhuComboBox,
  SubhuDatePicker,
  SubhuDialog,
  SubhuListBox,
  SubhuMaskedTextBox,
  SubhuMenuAction,
  SubhuNumericBox,
  SubhuProgressBar,
  SubhuRadioGroup,
  SubhuSplitButton,
  SubhuTextArea,
  SubhuTextBox,
  SubhuTimePicker,
  SubhuToasts,
  SubhuToolTip,
} from '@subhu/ui-angular';
import { cities, payments, Unit, units } from './sample-data';

/** Every component of the suite in a form of Reactive Forms. */
@Component({
  selector: 'app-entry-form',
  imports: [
    JsonPipe,
    ReactiveFormsModule,
    SubhuAutoComplete,
    SubhuBadge,
    SubhuButton,
    SubhuCheckBox,
    SubhuComboBox,
    SubhuDatePicker,
    SubhuDialog,
    SubhuListBox,
    SubhuMaskedTextBox,
    SubhuNumericBox,
    SubhuProgressBar,
    SubhuRadioGroup,
    SubhuSplitButton,
    SubhuTextArea,
    SubhuTextBox,
    SubhuTimePicker,
    SubhuToolTip,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './entry-form.html',
})
export class EntryForm {
  private readonly toasts = inject(SubhuToasts);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  protected readonly cities = cities;
  protected readonly units = units;
  protected readonly payments = payments;
  protected readonly unitName = (unit: Unit) => unit.name;
  protected readonly unitId = (unit: Unit) => unit.id;
  protected readonly confirming = signal(false);
  protected readonly exports: SubhuMenuAction[] = [
    { text: 'Export to PDF', run: () => this.export('PDF') },
    { text: 'Export to Word', run: () => this.export('Word'), disabled: true },
    { text: 'Export to CSV', run: () => this.export('CSV') },
  ];

  protected readonly form = new FormGroup({
    name: new FormControl('', { nonNullable: true, validators: Validators.required }),
    notes: new FormControl('', { nonNullable: true }),
    phone: new FormControl('', { nonNullable: true }),
    amount: new FormControl<number | null>(1234.5),
    date: new FormControl<string | null>('2026-01-15'),
    time: new FormControl<string | null>('09:30'),
    unitId: new FormControl<number | null>(2),
    city: new FormControl('', { nonNullable: true }),
    branch: new FormControl<string | null>('Kathmandu'),
    taxable: new FormControl(true, { nonNullable: true }),
    payment: new FormControl<string | null>('cash'),
  });
  protected readonly entry = toSignal(this.form.valueChanges, { initialValue: this.form.value });

  protected save(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      // The attribute is set when the messages are rendered.
      setTimeout(() => this.host.querySelector<HTMLElement>('[aria-invalid=true]')?.focus());
      return;
    }

    this.toasts.show('The entry was saved.', 'success');
  }

  protected delete(): void {
    this.confirming.set(false);
    this.toasts.show('The entry could not be deleted.', 'error');
  }

  protected export(format?: string): void {
    this.toasts.show(format ? `The ${format} export started.` : 'The export started.');
  }
}

import { JsonPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { email, form, FormField, FormRoot, maxLength, required } from '@angular/forms/signals';
import {
  SubhuButton,
  SubhuCheckBox,
  SubhuComboBox,
  SubhuDatePicker,
  SubhuNumericBox,
  SubhuTextBox,
  SubhuToasts,
} from '@subhu/ui-angular';
import { cities } from './sample-data';

/** Editors in a form of Signal Forms. */
@Component({
  selector: 'app-contact-form',
  imports: [
    FormField,
    FormRoot,
    JsonPipe,
    SubhuButton,
    SubhuCheckBox,
    SubhuComboBox,
    SubhuDatePicker,
    SubhuNumericBox,
    SubhuTextBox,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <form [formRoot]="contact">
      <div class="columns">
        <section>
          <subhu-text-box [formField]="contact.email" inputId="email" label="Email" type="email" autocomplete="email" />
          <subhu-numeric-box [formField]="contact.quantity" inputId="quantity" label="Quantity" [increment]="5" />
        </section>
        <section>
          <subhu-combo-box [formField]="contact.city" inputId="contact-city" label="City" [items]="cities" />
          <subhu-date-picker [formField]="contact.date" inputId="contact-date" label="Date" />
        </section>
      </div>
      <subhu-check-box [formField]="contact.copy" inputId="copy" label="Send a copy" />
      <div class="row">
        <button subhuButton type="submit" id="send" kind="primary">Send</button>
      </div>
    </form>
    <output id="contact-state">{{ model() | json }}</output>
  `,
})
export class ContactForm {
  private readonly toasts = inject(SubhuToasts);
  protected readonly cities = cities;
  protected readonly model = signal({
    email: '',
    quantity: 10 as number | null,
    city: null as string | null,
    date: null as string | null,
    copy: false,
  });
  protected readonly contact = form(
    this.model,
    (path) => {
      required(path.email);
      email(path.email);
      maxLength(path.email, 80);
      required(path.quantity);
      required(path.city, { message: 'Choose a city.' });
    },
    {
      submission: {
        action: async () => this.toasts.show('The message was sent.', 'success'),
        onInvalid: (field) => field().errorSummary()[0]?.fieldTree().focusBoundControl(),
      },
    },
  );
}

import { Component, signal } from '@angular/core';
import { FormControl, FormsModule, ReactiveFormsModule, Validators } from '@angular/forms';
import { disabled, email, form, FormField, required } from '@angular/forms/signals';
import { provideSubhuTexts } from '../core/text';
import { TestBed } from '@angular/core/testing';
import { render } from '../testing';
import { SubhuAutoComplete, SubhuComboBox, SubhuListBox, SubhuRadioGroup } from './choice-editors';
import { SubhuMaskedTextBox, SubhuTextArea, SubhuTextBox } from './text-editors';
import { SubhuCheckBox, SubhuDatePicker, SubhuNumericBox, SubhuTimePicker, SubhuToggleSwitch } from './value-editors';

describe('editors without a form', () => {
  @Component({
    imports: [
      SubhuTextBox,
      SubhuTextArea,
      SubhuMaskedTextBox,
      SubhuNumericBox,
      SubhuDatePicker,
      SubhuTimePicker,
      SubhuCheckBox,
      SubhuToggleSwitch,
      SubhuRadioGroup,
    ],
    template: `
      <subhu-text-box
        [(value)]="name"
        inputId="name"
        label="Name"
        helpText="As on the invoice"
        [errorText]="error()"
        required
      />
      <subhu-text-area [(value)]="notes" inputId="notes" ariaLabel="Notes" />
      <subhu-masked-text-box [(value)]="phone" inputId="phone" label="Phone" mask="(000) 000-0000" />
      <subhu-numeric-box
        [(value)]="amount"
        inputId="amount"
        label="Amount"
        [min]="0"
        [max]="5000"
        decimalPlaces="2"
        increment="0.5"
        thousandsSeparator
        [readonly]="locked()"
      />
      <subhu-date-picker [(value)]="date" inputId="date" label="Date" min="2026-01-01" />
      <subhu-time-picker [(value)]="time" inputId="time" label="Time" />
      <subhu-check-box [(value)]="checked" inputId="check" label="Check" />
      <subhu-toggle-switch [(value)]="on" inputId="switch" label="Switch" />
      <subhu-radio-group
        [(value)]="choice"
        inputId="choice"
        label="Choice"
        [options]="[
          { value: 1, text: 'One' },
          { value: 2, text: 'Two' },
          { value: 3, text: 'Three', disabled: true },
        ]"
      />
    `,
  })
  class Host {
    readonly name = signal('Asha');
    readonly notes = signal('');
    readonly phone = signal('');
    readonly amount = signal<number | null>(1234.5);
    readonly date = signal<string | null>('2026-01-15');
    readonly time = signal<string | null>('09:30');
    readonly checked = signal(false);
    readonly on = signal(true);
    readonly choice = signal<number | null>(1);
    readonly error = signal<string | undefined>(undefined);
    readonly locked = signal(false);
  }

  it('connects the caption, help and errors with the input', async () => {
    const page = await render(Host);
    const input = page.input('#name');
    expect(input.labels![0].textContent).toContain('Name');
    expect(input.getAttribute('aria-required')).toBe('true');
    expect(input.getAttribute('aria-invalid')).toBeNull();
    page.host.error.set('This name is taken.');
    await page.settle();
    expect(input.getAttribute('aria-invalid')).toBe('true');
    const description = page.get('#' + input.getAttribute('aria-describedby')).textContent;
    expect(description).toContain('This name is taken.');
    expect(description).toContain('As on the invoice');
    expect(page.get('#notes').getAttribute('aria-label')).toBe('Notes');
  });

  it('writes and reads text', async () => {
    const page = await render(Host);
    expect(page.input('#name').value).toBe('Asha');
    await page.type('#name', 'Bina');
    expect(page.host.name()).toBe('Bina');
    page.host.name.set('Chandra');
    await page.settle();
    expect(page.input('#name').value).toBe('Chandra');
  });

  it('formats a number and rounds typed text', async () => {
    const page = await render(Host);
    expect(page.input('#amount').value).toBe('1,234.50');
    await page.enter('#amount', '2000.005');
    expect(page.host.amount()).toBe(2000.01);
    expect(page.input('#amount').value).toBe('2,000.01');
    await page.enter('#amount', '2000.0051');
    expect(page.input('#amount').value).toBe('2,000.01');
    await page.enter('#amount', '');
    expect(page.host.amount()).toBeNull();
  });

  it('keeps wrong text and the last value', async () => {
    const page = await render(Host);
    await page.enter('#amount', 'abc');
    expect(page.host.amount()).toBe(1234.5);
    expect(page.input('#amount').value).toBe('abc');
    expect(page.texts('.vui-message')).toEqual(['Enter a number.']);
    await page.enter('#amount', '6000');
    expect(page.host.amount()).toBe(1234.5);
    expect(page.texts('.vui-message')).toEqual(['Enter a value from 0.00 to 5,000.00.']);
    page.host.amount.set(7);
    await page.settle();
    expect(page.input('#amount').value).toBe('7.00');
    expect(page.texts('.vui-message')).toEqual([]);
  });

  it('steps with keys and buttons', async () => {
    const page = await render(Host);
    await page.key('#amount', 'ArrowUp', 'ArrowUp', 'ArrowDown');
    expect(page.host.amount()).toBe(1235);
    page.input('#amount').value = '10';
    await page.key('#amount', 'ArrowUp');
    expect(page.host.amount()).toBe(10.5);
    await page.click('.vui-spin button');
    expect(page.host.amount()).toBe(11);
    page.host.locked.set(true);
    await page.settle();
    await page.key('#amount', 'ArrowUp');
    expect(page.host.amount()).toBe(11);
  });

  it('fits typed text into a mask', async () => {
    const page = await render(Host);
    await page.type('#phone', '555123');
    expect(page.input('#phone').value).toBe('(555) 123');
    expect(page.host.phone()).toBe('');
    await page.enter('#phone', '555123');
    expect(page.texts('.vui-message')).toEqual(['Complete this field.']);
    await page.enter('#phone', '5551234567');
    expect(page.host.phone()).toBe('(555) 123-4567');
    expect(page.texts('.vui-message')).toEqual([]);
  });

  it('checks the range of a date', async () => {
    const page = await render(Host);
    await page.enter('#date', '2025-12-31');
    expect(page.host.date()).toBe('2026-01-15');
    expect(page.texts('.vui-message')).toHaveLength(1);
    await page.enter('#date', '2026-02-01');
    expect(page.host.date()).toBe('2026-02-01');
    await page.enter('#date', '');
    expect(page.host.date()).toBeNull();
    await page.enter('#time', '17:45');
    expect(page.host.time()).toBe('17:45');
  });

  it('checks boxes, switches and radio buttons', async () => {
    const page = await render(Host);
    await page.click('#check');
    await page.click('#switch');
    expect([page.host.checked(), page.host.on()]).toEqual([true, false]);
    expect(page.get('#switch').getAttribute('role')).toBe('switch');
    await page.click('#choice label:nth-of-type(2) input');
    expect(page.host.choice()).toBe(2);
    page.host.choice.set(1);
    await page.settle();
    expect(page.all('#choice input').map((input) => (input as HTMLInputElement).checked)).toEqual([true, false, false]);
  });

  it('uses the texts of the application', async () => {
    TestBed.configureTestingModule({
      providers: [provideSubhuTexts({ invalidNumber: 'Geben Sie eine Zahl ein.' })],
    });
    const page = await render(Host);
    await page.enter('#amount', 'x');
    expect(page.texts('.vui-message')).toEqual(['Geben Sie eine Zahl ein.']);
  });
});

describe('editors that choose', () => {
  @Component({
    imports: [SubhuComboBox, SubhuListBox, SubhuAutoComplete],
    template: `
      <subhu-combo-box
        [(value)]="unit"
        inputId="unit"
        label="Unit"
        [items]="units"
        [itemText]="text"
        [itemValue]="id"
        [maximumRows]="3"
      />
      <subhu-list-box [(value)]="city" inputId="list" label="City" [items]="cities" />
      <subhu-auto-complete [(value)]="typed" inputId="local" label="Local" [suggestions]="cities" />
      <subhu-auto-complete
        inputId="remote"
        label="Remote"
        [search]="search"
        [searchDelay]="0"
        (searchFailed)="failures.push($event)"
      />
    `,
  })
  class Host {
    readonly units = ['Piece', 'Box', 'Kilogram', 'Metre'].map((name, index) => ({
      id: index + 1,
      name,
    }));
    readonly cities = ['Bergen', 'Birgunj', 'Kathmandu'];
    readonly unit = signal<number | null>(2);
    readonly city = signal<string | null>('Birgunj');
    readonly typed = signal('');
    readonly failures: unknown[] = [];
    readonly requests: {
      text: string;
      signal: AbortSignal;
      answer: (found: string[]) => void;
      fail: (error: Error) => void;
    }[] = [];
    readonly text = (unit: { name: string }) => unit.name;
    readonly id = (unit: { id: number }) => unit.id;
    readonly search = (text: string, signal: AbortSignal) =>
      new Promise<string[]>((answer, fail) => this.requests.push({ text, signal, answer, fail }));
  }

  const tick = () => new Promise((resolve) => setTimeout(resolve, 5));

  it('opens, filters and picks with the keyboard', async () => {
    const page = await render(Host);
    const input = page.input('#unit');
    expect(input.value).toBe('Box');
    await page.key('#unit', 'ArrowDown');
    expect(input.getAttribute('aria-expanded')).toBe('true');
    expect(page.texts('[role=option]').slice(0, 3)).toEqual(['Piece', 'Box', 'Kilogram']);
    expect(page.texts('.vui-popup-note')).toEqual(['Keep typing to see more matches']);
    expect(page.get('#' + input.getAttribute('aria-activedescendant')).textContent).toBe('Box');
    await page.type('#unit', 'met');
    expect((await page.key('#unit', 'Enter')).defaultPrevented).toBe(true);
    expect(page.host.unit()).toBe(4);
    expect(input.value).toBe('Metre');
    expect(input.getAttribute('aria-expanded')).toBe('false');
    // With the list closed, Enter submits the form.
    expect((await page.key('#unit', 'Enter')).defaultPrevented).toBe(false);
  });

  it('accepts exact text, clears empty text and drops other text', async () => {
    const page = await render(Host);
    await page.enter('#unit', ' kilogram ');
    expect(page.host.unit()).toBe(3);
    await page.enter('#unit', 'xyz');
    expect(page.host.unit()).toBe(3);
    expect(page.input('#unit').value).toBe('Kilogram');
    await page.type('#unit', 'pie');
    await page.key('#unit', 'Escape');
    expect(page.input('#unit').value).toBe('Kilogram');
    await page.enter('#unit', '');
    expect(page.host.unit()).toBeNull();
  });

  it('moves through a list box', async () => {
    const page = await render(Host);
    await page.key('#list', 'ArrowDown', 'ArrowDown');
    expect(page.host.city()).toBe('Kathmandu');
    await page.key('#list', 'Home');
    expect(page.host.city()).toBe('Bergen');
    expect(page.all('#list [aria-selected=true]').map((row) => row.id)).toEqual([
      page.get('#list').getAttribute('aria-activedescendant'),
    ]);
  });

  it('suggests texts and accepts other text', async () => {
    const page = await render(Host);
    await page.type('#local', 'ber');
    expect(page.texts('[role=option]').slice(-1)).toEqual(['Bergen']);
    await page.key('#local', 'ArrowDown', 'Enter');
    expect(page.host.typed()).toBe('Bergen');
    await page.enter('#local', 'Oslo');
    expect(page.host.typed()).toBe('Oslo');
  });

  it('shows only the answer to the last search', async () => {
    const page = await render(Host);
    await page.type('#remote', 'a');
    await tick();
    await page.type('#remote', 'ab');
    await tick();
    const [first, second] = page.host.requests;
    expect([first.text, first.signal.aborted, second.text]).toEqual(['a', true, 'ab']);
    second.answer(['Abu']);
    first.answer(['Old']);
    await tick();
    await page.settle();
    expect(page.texts('[role=option]').slice(-1)).toEqual(['Abu']);
    await page.type('#remote', 'abc');
    await tick();
    page.host.requests[2].fail(new Error('offline'));
    await tick();
    expect(page.host.failures).toHaveLength(1);
  });
});

describe('editors in forms', () => {
  @Component({
    imports: [ReactiveFormsModule, SubhuTextBox, SubhuNumericBox],
    template: `
      <subhu-text-box [formControl]="name()" inputId="name" label="Name" />
      <subhu-numeric-box [formControl]="amount" inputId="amount" label="Amount" />
    `,
  })
  class ReactiveHost {
    readonly name = signal(
      new FormControl('', {
        nonNullable: true,
        validators: [Validators.required, Validators.minLength(3)],
      }),
    );
    readonly amount = new FormControl<number | null>(5, Validators.max(100));
  }

  it('shows the errors of Reactive Forms after the user left', async () => {
    const page = await render(ReactiveHost);
    expect(page.texts('.vui-message')).toEqual([]);
    await page.enter('#name', '');
    expect(page.host.name().touched).toBe(true);
    expect(page.texts('.vui-message')).toEqual(['Fill in this field.']);
    await page.enter('#name', 'ab');
    expect(page.texts('.vui-message')).toEqual(['Enter at least 3 characters.']);
    await page.enter('#name', 'abc');
    expect(page.host.name().value).toBe('abc');
    expect(page.texts('.vui-message')).toEqual([]);
    page.host.name().disable();
    await page.settle();
    expect(page.input('#name').disabled).toBe(true);
  });

  it('makes the control invalid while the typed text is wrong', async () => {
    const page = await render(ReactiveHost);
    const { amount } = page.host;
    await page.enter('#amount', 'abc');
    expect([amount.value, amount.valid]).toEqual([5, false]);
    expect(page.texts('.vui-message')).toEqual(['Enter a number.']);
    await page.enter('#amount', '5');
    expect(amount.valid).toBe(true);
    expect(page.texts('.vui-message')).toEqual([]);
    await page.enter('#amount', '101');
    expect(page.texts('.vui-message')).toEqual(['Enter 100 or less.']);
    await page.enter('#amount', 'abc');
    amount.reset(5);
    await page.settle();
    expect(page.input('#amount').value).toBe('5');
    expect(page.texts('.vui-message')).toEqual([]);
    expect(amount.valid).toBe(true);
  });

  it('removes wrong text when the form sets the same value', async () => {
    const page = await render(ReactiveHost);
    await page.enter('#amount', 'abc');
    page.host.amount.setValue(5);
    await page.settle();
    expect(page.input('#amount').value).toBe('5');
    expect(page.host.amount.valid).toBe(true);
  });

  it('follows another control', async () => {
    const page = await render(ReactiveHost);
    const first = page.host.name();
    page.host.name.set(new FormControl('other', { nonNullable: true, validators: Validators.required }));
    await page.settle();
    expect(page.input('#name').value).toBe('other');
    await page.enter('#name', '');
    expect(page.texts('.vui-message')).toEqual(['Fill in this field.']);
    expect(first.value).toBe('');
    expect(first.touched).toBe(false);
  });

  it('works with ngModel', async () => {
    @Component({
      imports: [FormsModule, SubhuTextBox],
      template: `<subhu-text-box [(ngModel)]="name" name="name" inputId="name" label="Name" required />`,
    })
    class Host {
      readonly name = signal('Asha');
    }

    const page = await render(Host);
    expect(page.input('#name').value).toBe('Asha');
    await page.enter('#name', '');
    expect(page.host.name()).toBe('');
    expect(page.texts('.vui-message')).toEqual(['Fill in this field.']);
  });

  it('works with Signal Forms', async () => {
    @Component({
      imports: [FormField, SubhuTextBox, SubhuNumericBox, SubhuCheckBox],
      template: `
        <subhu-text-box [formField]="fields.email" inputId="email" label="Email" />
        <subhu-numeric-box [formField]="fields.quantity" inputId="quantity" label="Quantity" />
        <subhu-check-box [formField]="fields.copy" inputId="copy" label="Copy" />
      `,
    })
    class Host {
      readonly model = signal({ email: '', quantity: 1 as number | null, copy: false });
      readonly fields = form(this.model, (path) => {
        required(path.email);
        email(path.email);
        disabled(path.copy, ({ valueOf }) => valueOf(path.quantity) === 0);
      });
    }

    const page = await render(Host);
    expect(page.input('#email').getAttribute('aria-required')).toBe('true');
    expect(page.texts('.vui-message')).toEqual([]);
    page.host.fields.email().focusBoundControl();
    expect(document.activeElement).toBe(page.input('#email'));
    await page.enter('#email', '');
    expect(page.texts('.vui-message')).toEqual(['Fill in this field.']);
    await page.enter('#email', 'asha');
    expect(page.texts('.vui-message')).toEqual(['Enter an email address.']);
    await page.enter('#email', 'asha@example.com');
    expect(page.texts('.vui-message')).toEqual([]);

    await page.enter('#quantity', 'abc');
    expect(page.texts('.vui-message')).toEqual(['Enter a number.']);
    expect(page.host.fields().valid()).toBe(false);
    await page.enter('#quantity', '0');
    expect(page.host.fields().valid()).toBe(true);
    expect(page.host.model()).toEqual({ email: 'asha@example.com', quantity: 0, copy: false });
    expect(page.input('#copy').disabled).toBe(true);
  });
});

import { applyMask, formatNumber, invariantFormat, isMatch, parseMask, parseNumber, roundNumber, stepNumber } from './subhu-rules.js';

const englishTexts = {
  NoMatches: 'No matches',
  MoreMatches: 'Keep typing to see more matches',
  ShowList: 'Show list',
  InvalidNumber: 'Enter a number.',
  IncompleteInput: 'Complete this field.',
  InvalidDate: 'Enter a valid date.',
  InvalidTime: 'Enter a valid time.',
  OutOfRange: 'Enter a value from {0} to {1}.',
  Close: 'Close',
  Info: 'Information',
  Success: 'Success',
  Warning: 'Warning',
  Error: 'Error',
};

const settings = JSON.parse(document.getElementById('vui-settings')?.textContent ?? '{}');
const texts = { ...englishTexts, ...settings.texts };
const format = { ...invariantFormat, ...settings.format };
const ready = new WeakSet();
const inputErrors = new WeakMap();
const toastTime = 6000;
let lastId = 0;

function element(name, attributes = {}, ...children) {
  const created = document.createElement(name);
  for (const [key, value] of Object.entries(attributes)) {
    if (value !== null && value !== undefined) {
      created.setAttribute(key, value);
    }
  }

  created.append(...children);
  return created;
}

const raise = (target, name) => target.dispatchEvent(new Event(name, { bubbles: true }));

/* Messages */

const shapes = {
  warning: ['M8 1 15.5 15H.5z', 'M8 6v4M8 12.4v.2'],
  success: [null, 'm4.8 8.3 2.2 2.2 4.2-4.6'],
  error: [null, 'M8 4v4.6M8 11.6v.2'],
  info: [null, 'M8 7.4V12M8 4.3v.2'],
};

function severityIcon(severity) {
  const space = 'http://www.w3.org/2000/svg';
  const make = (name, attributes) => {
    const created = document.createElementNS(space, name);
    Object.entries(attributes).forEach(([key, value]) => created.setAttribute(key, value));
    return created;
  };
  const [triangle, mark] = shapes[severity];
  const name = texts[severity[0].toUpperCase() + severity.slice(1)];
  const icon = make('svg', { class: `vui-icon vui-icon-${severity}`, viewBox: '0 0 16 16', role: 'img', 'aria-label': name });
  icon.append(
    triangle ? make('path', { class: 'vui-icon-fill', d: triangle }) : make('circle', { class: 'vui-icon-fill', cx: 8, cy: 8, r: 7.5 }),
    make('path', { class: 'vui-icon-mark', d: mark }));
  return icon;
}

function closeButton() {
  const cross = element('span', { 'aria-hidden': 'true' }, '×');
  return element('button', { type: 'button', class: 'vui-close', 'data-vui-close': '', 'aria-label': texts.Close }, cross);
}

/* Validation: the rules that ASP.NET Core writes into data-val attributes. The server always checks again. */

const isEmpty = value => value.trim() === '';
const rules = {
  // MVC marks every bool as required, and its hidden field posts false, so an unchecked box is valid on the server as well.
  required: (value, _, input) => input.type === 'checkbox' || !isEmpty(value),
  length: (value, get) => value.length >= Number(get('min') ?? 0) && value.length <= Number(get('max') ?? Infinity),
  minlength: (value, get) => value.length >= Number(get('min')),
  maxlength: (value, get) => value.length <= Number(get('max')),
  regex: (value, get) => new RegExp(`^(?:${get('pattern')})$`).test(value),
  email: value => /^[^@\s]+@[^@\s]+$/.test(value),
  url: value => /^(https?|ftp):\/\//i.test(value),
  phone: value => /^[\d\s()+.x-]+$/i.test(value) && /\d/.test(value),
  number: value => !parseNumber(value, { places: 28 }, format).error,
  range: (value, get, input) => {
    const isDate = input.type === 'date';
    const number = isDate ? Date.parse(value) : Number(parseNumber(value, { places: 28 }, format).value);
    const limit = name => (isDate ? Date.parse(get(name)) : Number(get(name)));
    const isTooLow = limit('min') > number;
    const isTooHigh = limit('max') < number;
    return !isTooLow && !isTooHigh;
  },
  equalto: (value, get, input) => {
    const other = get('other').replace(/^\*\./, input.name.slice(0, input.name.lastIndexOf('.') + 1));
    return value === input.form?.elements.namedItem(other)?.value;
  },
};

function findErrors(input) {
  const typed = inputErrors.get(input);
  if (typed) {
    return [typed];
  }

  if (input.validity.badInput) {
    return [input.type === 'time' ? texts.InvalidTime : texts.InvalidDate];
  }

  if (input.type === 'date' && (input.validity.rangeUnderflow || input.validity.rangeOverflow)) {
    const show = date => (date ? new Date(`${date}T00:00`).toLocaleDateString(document.documentElement.lang || undefined) : '…');
    return [texts.OutOfRange.replace('{0}', show(input.min)).replace('{1}', show(input.max))];
  }

  if (input.dataset.val !== 'true') {
    return [];
  }

  return Object.entries(rules)
    .filter(([name, isValid]) => {
      const key = `data-val-${name}`;
      return input.hasAttribute(key)
        && (name === 'required' || name === 'equalto' || !isEmpty(input.value))
        && !isValid(input.value, part => input.getAttribute(`${key}-${part}`), input);
    })
    .map(([name]) => input.getAttribute(`data-val-${name}`));
}

/** The element that the user sees and focuses. A combo box hides its select element. */
const visibleInput = input => input.vuiInput ?? input;

/** Shows the errors of an editor and returns whether it is valid. */
function validateInput(input) {
  const field = input.closest('.vui-field');
  const messages = field?.querySelector('.vui-errors');
  if (!messages || input.disabled || input.readOnly) {
    return true;
  }

  const errors = findErrors(input);
  field.classList.toggle('vui-invalid', errors.length > 0);
  if (errors.length > 0) {
    visibleInput(input).setAttribute('aria-invalid', 'true');
  } else {
    visibleInput(input).removeAttribute('aria-invalid');
  }

  // A live region announces every change, so the same messages are not written again.
  if ([...messages.children].map(item => item.textContent).join('\n') !== errors.join('\n')) {
    messages.replaceChildren(...errors.map(text =>
      element('div', { class: 'vui-message vui-severity-error' }, severityIcon('error'), element('span', {}, text))));
  }

  return errors.length === 0;
}

const editorsOf = form => [...form.elements].filter(item => item.type !== 'hidden' && item.name && item.closest('.vui-field'));

function onSubmit(event) {
  const form = event.target;
  if (event.submitter?.formNoValidate || form.dataset.vuiValidate === 'false') {
    return;
  }

  const invalid = editorsOf(form).filter(input => !validateInput(input));
  if (invalid.length > 0) {
    event.preventDefault();
    visibleInput(invalid[0]).focus();
  }
}

/* Lists below an input. The focus stays in the input; aria-activedescendant names the row. */

class OptionPopup {
  #active = -1;
  #note = element('div', { class: 'vui-popup-note', role: 'status', hidden: '' });

  constructor(input, onPick) {
    this.input = input;
    this.onPick = onPick;
    this.list = element('ul', { id: `vui-list-${++lastId}`, class: 'vui-options', role: 'listbox' });
    this.box = element('div', { class: 'vui-popup', hidden: '' }, this.list, this.#note);
    this.box.addEventListener('mousedown', event => event.preventDefault());
    this.list.addEventListener('click', event => {
      const row = event.target.closest('li');
      if (row) {
        onPick([...this.list.children].indexOf(row));
      }
    });
    const label = input.closest('.vui-field')?.querySelector('.vui-label')?.id;
    if (label) {
      this.list.setAttribute('aria-labelledby', label);
    }

    input.setAttribute('role', 'combobox');
    input.setAttribute('aria-autocomplete', 'list');
    input.setAttribute('aria-expanded', 'false');
    input.after(this.box);
  }

  get isOpen() {
    return !this.box.hidden;
  }

  get active() {
    return this.#active;
  }

  open(rows, { selected = -1, active = selected, note = '' } = {}) {
    this.list.replaceChildren(...rows.map((text, index) =>
      element('li', { id: `${this.list.id}-${index}`, role: 'option', 'aria-selected': String(index === selected) }, text)));
    this.#note.textContent = note;
    this.#note.hidden = !note;
    this.box.hidden = false;
    this.input.setAttribute('aria-expanded', 'true');
    this.input.setAttribute('aria-controls', this.list.id);
    this.activate(active);
  }

  close() {
    this.box.hidden = true;
    this.#active = -1;
    this.input.setAttribute('aria-expanded', 'false');
    this.input.removeAttribute('aria-controls');
    this.input.removeAttribute('aria-activedescendant');
  }

  move(step) {
    const last = this.list.children.length - 1;
    if (last >= 0) {
      this.activate(Math.min(Math.max(this.#active + step, 0), last));
    }
  }

  activate(index) {
    this.list.children[this.#active]?.classList.remove('vui-active');
    this.#active = index;
    const row = this.list.children[index];
    if (row) {
      row.classList.add('vui-active');
      this.input.setAttribute('aria-activedescendant', row.id);
      showRow(row);
    } else {
      this.input.removeAttribute('aria-activedescendant');
    }
  }
}

/** Unlike scrollIntoView, this scrolls only the list and never the page around it. */
function showRow(row) {
  const box = row.getBoundingClientRect();
  const view = row.parentElement.getBoundingClientRect();
  row.parentElement.scrollTop += Math.min(0, box.top - view.top) + Math.max(0, box.bottom - view.bottom);
}

/* The select element stays in the form with the value. An input with a list takes its place on the screen. */
function enhanceComboBox(select) {
  const isLocked = 'vuiReadonly' in select.dataset;
  const maximumRows = Number(select.dataset.vuiMaximumRows);
  const input = element('input', {
    class: select.className,
    autocomplete: 'off',
    placeholder: select.dataset.vuiCombobox || null,
    'aria-required': select.getAttribute('aria-required'),
    'aria-invalid': select.getAttribute('aria-invalid'),
    'aria-describedby': select.getAttribute('aria-describedby'),
    'aria-label': select.getAttribute('aria-label'),
  });
  input.disabled = select.disabled && !isLocked;
  input.readOnly = isLocked;
  input.autofocus = select.autofocus;
  // The label names the editor by this ID.
  input.id = select.id;
  select.id += '-value';
  select.hidden = true;
  select.vuiInput = input;
  select.before(input);

  let matches = [];
  let isTyped = false;
  const options = () => [...select.options].filter(option => option.value !== '' && !option.disabled);
  const showSelected = () => {
    isTyped = false;
    input.value = select.value === '' ? '' : select.selectedOptions[0].text;
  };
  const choose = value => {
    const isChanged = select.value !== value;
    select.value = value;
    if (select.selectedIndex < 0) {
      select.value = '';
    }

    showSelected();
    if (isChanged) {
      raise(select, 'input');
      raise(select, 'change');
    }
  };
  const popup = new OptionPopup(input, index => {
    choose(matches[index].value);
    popup.close();
  });
  const open = query => {
    if (input.disabled || input.readOnly) {
      return;
    }

    const found = options().filter(option => isMatch(option.text, query, select.dataset.vuiFilter));
    matches = found.slice(0, maximumRows);
    popup.open(matches.map(option => option.text), {
      selected: matches.findIndex(option => option.selected),
      active: query ? Math.min(0, matches.length - 1) : undefined,
      note: matches.length === 0 ? texts.NoMatches : found.length > maximumRows ? texts.MoreMatches : '',
    });
  };
  const toggle = element(
    'button',
    { type: 'button', class: 'vui-group-button', tabindex: '-1', 'aria-label': texts.ShowList },
    element('span', { class: 'vui-chevron', 'aria-hidden': 'true' }));
  toggle.disabled = input.disabled || input.readOnly;
  toggle.addEventListener('mousedown', event => event.preventDefault());
  toggle.addEventListener('click', () => {
    if (popup.isOpen) {
      popup.close();
    } else {
      input.focus();
      open('');
    }
  });
  input.after(toggle);

  input.addEventListener('input', event => {
    // The form must see the change of the select element, not of its search text.
    event.stopPropagation();
    isTyped = true;
    open(input.value);
  });
  input.addEventListener('change', event => event.stopPropagation());
  input.addEventListener('click', () => popup.isOpen || open(''));
  input.addEventListener('keydown', event => {
    if (event.key === 'ArrowDown' || event.key === 'ArrowUp') {
      event.preventDefault();
      if (popup.isOpen) {
        popup.move(event.key === 'ArrowDown' ? 1 : -1);
      } else {
        open('');
      }
    } else if (event.key === 'Enter' && popup.isOpen && popup.active >= 0) {
      event.preventDefault();
      popup.onPick(popup.active);
    } else if (event.key === 'Escape' && (popup.isOpen || isTyped)) {
      // Without this, Escape would also close a dialog around the editor.
      event.preventDefault();
      showSelected();
      popup.close();
    }
  });
  input.addEventListener('blur', () => {
    // An exact match is accepted and empty text clears the value. Any other text goes back to the selected item.
    if (isTyped) {
      const text = input.value.trim().toLocaleLowerCase();
      const match = options().find(option => option.text.trim().toLocaleLowerCase() === text);
      choose(match ? match.value : text ? select.value : '');
    }

    popup.close();
  });
  // Code of the application and a reset of the form change the select element.
  select.addEventListener('change', showSelected);
  select.form?.addEventListener('reset', () => setTimeout(showSelected));
  showSelected();
}

function enhanceAutoComplete(input) {
  const { vuiAutocomplete: source, vuiFilter: mode } = input.dataset;
  const minimumLength = Number(input.dataset.vuiMinimumLength);
  const maximumRows = Number(input.dataset.vuiMaximumRows);
  const suggestions = [...(input.list?.options ?? [])].map(option => option.value);
  // The browser would show its own list as well.
  input.removeAttribute('list');

  let matches = [];
  let search = null;
  const popup = new OptionPopup(input, index => {
    input.value = matches[index];
    close();
    raise(input, 'change');
  });
  const close = () => {
    search?.abort();
    popup.close();
  };
  const show = found => {
    matches = found.slice(0, maximumRows);
    if (matches.length > 0) {
      popup.open(matches);
    } else {
      popup.close();
    }
  };
  const find = async () => {
    search?.abort();
    const text = input.value;
    if (text.length < minimumLength || input.disabled || input.readOnly) {
      popup.close();
      return;
    }

    if (!source) {
      show(suggestions.filter(item => isMatch(item, text, mode)));
      return;
    }

    const current = (search = new AbortController());
    await new Promise(resolve => setTimeout(resolve, 250));
    if (current.signal.aborted) {
      return;
    }

    try {
      const url = new URL(source, document.baseURI);
      url.searchParams.set('q', text);
      const response = await fetch(url, { signal: current.signal, headers: { Accept: 'application/json' } });
      if (!response.ok) {
        throw new Error(`${url.pathname} answered ${response.status}.`);
      }

      const found = await response.json();
      if (!current.signal.aborted) {
        show(found);
      }
    } catch (error) {
      if (!current.signal.aborted) {
        // The editor stays usable without suggestions, so the user sees no message.
        console.error('The suggestions could not be loaded.', error);
        popup.close();
      }
    }
  };

  input.addEventListener('input', find);
  input.addEventListener('blur', close);
  input.addEventListener('keydown', event => {
    if (event.key === 'ArrowDown' || event.key === 'ArrowUp') {
      event.preventDefault();
      if (popup.isOpen) {
        popup.move(event.key === 'ArrowDown' ? 1 : -1);
      } else if (event.key === 'ArrowDown') {
        find();
      }
    } else if (event.key === 'Enter' && popup.isOpen && popup.active >= 0) {
      event.preventDefault();
      popup.onPick(popup.active);
    } else if (event.key === 'Escape' && popup.isOpen) {
      event.preventDefault();
      close();
    }
  });
}

/* Numbers and masks */

function enhanceNumber(input) {
  const numberRules = {
    minimum: input.getAttribute('aria-valuemin'),
    maximum: input.getAttribute('aria-valuemax'),
    increment: input.dataset.vuiIncrement,
    places: Number(input.dataset.vuiDecimals),
    grouped: 'vuiGrouped' in input.dataset,
  };
  const show = value => {
    input.value = formatNumber(value, numberRules, format);
    if (value === null) {
      input.removeAttribute('aria-valuenow');
    } else {
      input.setAttribute('aria-valuenow', value);
    }
  };
  const limit = value => (value === null ? '…' : formatNumber(value, { ...numberRules, places: Math.max(numberRules.places, value.split('.')[1]?.length ?? 0) }, format));
  // Returns whether the text is valid. Text that is not valid stays, so that the user can correct it.
  const read = () => {
    const { value, error } = parseNumber(input.value, numberRules, format);
    if (error) {
      inputErrors.set(input, error === 'range'
        ? texts.OutOfRange.replace('{0}', limit(numberRules.minimum)).replace('{1}', limit(numberRules.maximum))
        : texts.InvalidNumber);
    } else {
      inputErrors.delete(input);
      show(value);
    }

    return !error;
  };
  const step = up => {
    if (input.disabled || input.readOnly) {
      return;
    }

    const { value } = parseNumber(input.value, { ...numberRules, minimum: null, maximum: null }, format);
    show(roundNumber(stepNumber(value, up, numberRules), numberRules.places));
    raise(input, 'input');
    raise(input, 'change');
  };

  // This runs before the listener of the document that validates the editor.
  input.addEventListener('change', read);
  input.addEventListener('keydown', event => {
    if (event.key === 'ArrowUp' || event.key === 'ArrowDown') {
      event.preventDefault();
      step(event.key === 'ArrowUp');
    }
  });
  const spin = input.parentElement.querySelector('.vui-spin');
  spin.hidden = false;
  spin.addEventListener('mousedown', event => event.preventDefault());
  [...spin.children].forEach((button, index) => button.addEventListener('click', () => step(index === 0)));
  // Model binding of whole numbers does not accept group separators.
  input.form?.addEventListener('formdata', event => {
    const { value, error } = parseNumber(input.value, numberRules, format);
    if (!error && input.name && event.formData.has(input.name) && value !== null) {
      event.formData.set(input.name, formatNumber(value, numberRules, format, false));
    }
  });
  input.form?.addEventListener('reset', () => setTimeout(read));
  if (input.getAttribute('aria-invalid') !== 'true') {
    read();
    inputErrors.delete(input);
  }
}

function enhanceMask(input) {
  const positions = parseMask(input.dataset.vuiMask, format);
  const check = () => {
    const { text, isComplete } = applyMask(positions, input.value);
    if (text && !isComplete) {
      inputErrors.set(input, texts.IncompleteInput);
    } else {
      inputErrors.delete(input);
    }

    return text;
  };

  input.addEventListener('input', () => {
    // The distance from the end stays the same when characters are added in front of the caret.
    const fromEnd = input.value.length - (input.selectionStart ?? input.value.length);
    const text = applyMask(positions, input.value).text;
    if (text !== input.value) {
      input.value = text;
      const caret = Math.max(0, text.length - fromEnd);
      input.setSelectionRange(caret, caret);
    }
  });
  input.addEventListener('change', () => { input.value = check(); });
}

/* Menus, dialogs and toasts */

function enhanceSplitButton(host) {
  const toggle = host.querySelector('.vui-split-toggle');
  const menu = host.querySelector('.vui-menu');
  const items = [...menu.children];
  let active = -1;
  const activate = index => {
    items[active]?.classList.remove('vui-active');
    active = index;
    items[active]?.classList.add('vui-active');
    if (items[active]) {
      menu.setAttribute('aria-activedescendant', items[active].id);
    } else {
      menu.removeAttribute('aria-activedescendant');
    }
  };
  const next = (from, step) => {
    for (let index = from + step; index >= 0 && index < items.length; index += step) {
      if (items[index].getAttribute('aria-disabled') !== 'true') {
        return index;
      }
    }

    return items[from] ? from : -1;
  };
  const close = () => {
    menu.hidden = true;
    toggle.setAttribute('aria-expanded', 'false');
    activate(-1);
  };
  const pick = item => {
    if (!item || item.getAttribute('aria-disabled') === 'true') {
      return;
    }

    close();
    toggle.focus();
    if (item.dataset.vuiHref) {
      location.assign(item.dataset.vuiHref);
    } else {
      host.dispatchEvent(new CustomEvent('vui:select', { bubbles: true, detail: { value: item.dataset.vuiValue ?? item.textContent.trim() } }));
    }
  };

  toggle.addEventListener('mousedown', event => event.preventDefault());
  toggle.addEventListener('click', () => {
    if (menu.hidden) {
      menu.hidden = false;
      toggle.setAttribute('aria-expanded', 'true');
      activate(next(-1, 1));
      menu.focus();
    } else {
      close();
      toggle.focus();
    }
  });
  menu.addEventListener('mousedown', event => event.preventDefault());
  menu.addEventListener('click', event => pick(event.target.closest('li')));
  menu.addEventListener('blur', close);
  menu.addEventListener('keydown', event => {
    const actions = {
      ArrowDown: () => activate(next(active, 1)),
      ArrowUp: () => activate(next(active, -1)),
      Home: () => activate(next(-1, 1)),
      End: () => activate(next(items.length, -1)),
      Enter: () => pick(items[active]),
      ' ': () => pick(items[active]),
      Escape: () => { close(); toggle.focus(); },
    };
    if (actions[event.key]) {
      event.preventDefault();
      actions[event.key]();
    }
  });
}

function enhanceToolTip(host) {
  const tip = host.querySelector(':scope > .vui-tooltip');
  host.addEventListener('keydown', event => {
    if (event.key === 'Escape') {
      tip.hidden = true;
    }
  });
  const restore = () => { tip.hidden = false; };
  host.addEventListener('mouseenter', restore);
  host.addEventListener('focusin', restore);
}

/** Opens a dialog of the page. */
export function openDialog(id) {
  const dialog = document.getElementById(id);
  if (!(dialog instanceof HTMLDialogElement)) {
    throw new Error(`The page has no dialog with the ID '${id}'.`);
  }

  if (!dialog.open) {
    dialog.showModal();
  }
}

/** Closes a dialog of the page. */
export function closeDialog(id) {
  document.getElementById(id)?.close();
}

/**
 * Shows a short message in the toast host of the page.
 * @param {string} message The message.
 * @param {'info' | 'success' | 'warning' | 'error'} severity The meaning. An error stays until the user closes it.
 * @param {number} [duration] The time in milliseconds. Zero keeps the message open.
 */
export function toast(message, severity = 'info', duration = severity === 'error' ? 0 : toastTime) {
  const regions = document.querySelector('.vui-toasts')?.children;
  if (!regions) {
    throw new Error('Add <subhu-toast-host /> to the layout.');
  }

  const box = element('div', { class: `vui-toast vui-severity-${severity}` }, severityIcon(severity), element('span', {}, message), closeButton());
  regions[severity === 'error' ? 0 : 1].append(box);
  if (duration > 0) {
    setTimeout(() => box.remove(), duration);
  }
}

/** Makes the editors inside an element work. The page is done by itself; call this for content that is added later. */
export function enhance(root = document) {
  const each = (selector, work) => {
    const found = [...root.querySelectorAll(selector)];
    if (root instanceof Element && root.matches(selector)) {
      found.unshift(root);
    }

    for (const item of found) {
      if (!ready.has(item)) {
        ready.add(item);
        work(item);
      }
    }
  };

  each('select[data-vui-combobox]', enhanceComboBox);
  each('input[data-vui-autocomplete]', enhanceAutoComplete);
  each('input[data-vui-number]', enhanceNumber);
  each('input[data-vui-mask]', enhanceMask);
  each('[data-vui-split]', enhanceSplitButton);
  each('.vui-tooltip-host', enhanceToolTip);
  each('dialog[data-vui-start-open]', dialog => dialog.showModal());
  each('.vui-toasts .vui-toast:not(.vui-severity-error)', box => setTimeout(() => box.remove(), toastTime));
  // The messages of this script replace the bubbles of the browser.
  each('form:has(.vui-field)', form => { form.noValidate = true; });
}

document.addEventListener('submit', onSubmit);
document.addEventListener('change', event => {
  if (event.target.closest?.('.vui-field')) {
    validateInput(event.target);
  }
});
// Runs first, so that a busy button does nothing.
document.addEventListener('click', event => {
  if (event.target.closest?.('.vui-button[aria-busy="true"]')) {
    event.preventDefault();
    event.stopImmediatePropagation();
  }
}, { capture: true });
document.addEventListener('click', event => {
  const opener = event.target.closest?.('[data-vui-open]');
  if (opener) {
    openDialog(opener.dataset.vuiOpen);
  }

  const closer = event.target.closest?.('[data-vui-close]');
  if (closer) {
    (closer.closest('.vui-toast') ?? { remove: () => closer.closest('dialog')?.close() }).remove();
  }
});

enhance();

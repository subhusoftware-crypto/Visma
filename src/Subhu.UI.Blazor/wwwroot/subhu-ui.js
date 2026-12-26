const guarded = new WeakSet();
const caretFromEnd = new WeakMap();

// Blazor decides whether to prevent a default action before it knows the key, so this is done in the browser.
export function guardKeys(element) {
  if (!element || guarded.has(element)) {
    return;
  }

  guarded.add(element);
  element.addEventListener('keydown', event => {
    const role = element.getAttribute('role');
    const isList = role === 'listbox' || role === 'menu';
    const isArrow = event.key === 'ArrowUp' || event.key === 'ArrowDown';
    const isListKey = isList && ['Home', 'End', ' ', 'Enter'].includes(event.key);
    // Enter picks the active row of an open list. Without a row it submits the form as usual.
    const isPick = role === 'combobox' && event.key === 'Enter'
      && element.getAttribute('aria-expanded') === 'true' && element.hasAttribute('aria-activedescendant');

    if (isArrow || isListKey || isPick) {
      event.preventDefault();
    }
  });
}

// Typed text reaches the component when the editor loses focus. Stepping keeps the focus, so the text is sent first.
// These listeners run before Blazor's own, which are on the document.
export function commitBeforeStep(input) {
  let isTyped = false;
  const commit = () => {
    if (isTyped) {
      isTyped = false;
      input.dispatchEvent(new Event('change', { bubbles: true }));
    }
  };

  input?.addEventListener('input', () => { isTyped = true; });
  input?.addEventListener('change', () => { isTyped = false; });
  input?.addEventListener('keydown', event => {
    if (event.key === 'ArrowUp' || event.key === 'ArrowDown') {
      commit();
    }
  });
  input?.parentElement.addEventListener('click', event => {
    if (event.target !== input) {
      commit();
    }
  });
}

// Formatting replaces the text of the input, which moves the caret to the end. The distance from the end stays the
// same when characters are added in front of the caret.
export function trackCaret(element) {
  element?.addEventListener('input', () => {
    caretFromEnd.set(element, element.value.length - (element.selectionStart ?? element.value.length));
  }, { capture: true });
}

export function restoreCaret(element) {
  if (element && document.activeElement === element && caretFromEnd.has(element)) {
    const position = Math.max(0, element.value.length - caretFromEnd.get(element));
    element.setSelectionRange(position, position);
  }
}

// Unlike scrollIntoView, this scrolls only the list and never the page around it.
export function showRow(id) {
  const row = document.getElementById(id);
  const list = row?.parentElement;
  if (list) {
    const box = row.getBoundingClientRect();
    const view = list.getBoundingClientRect();
    list.scrollTop += Math.min(0, box.top - view.top) + Math.max(0, box.bottom - view.bottom);
  }
}

export function openDialog(dialog) {
  if (!dialog || dialog.open) {
    return;
  }

  if (!guarded.has(dialog)) {
    guarded.add(dialog);
    // Escape uses the close button. The browser reports a closed dialog later, and a user who opened the dialog again
    // before that would see nothing. A file input inside the dialog raises the same event, so the target is checked.
    dialog.addEventListener('cancel', event => {
      if (event.target === dialog) {
        event.preventDefault();
        dialog.querySelector('.vui-close')?.click();
      }
    });
  }

  dialog.showModal();
}

export function closeDialog(dialog) {
  if (dialog?.open) {
    dialog.close();
  }
}

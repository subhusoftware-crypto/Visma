import { Component, inject, signal } from '@angular/core';
import { subhuDark } from './core/theme';
import { SubhuButton, SubhuSplitButton } from './display/buttons';
import { SubhuProgressBar } from './display/status';
import { SubhuTheme } from './display/theme';
import { SubhuToolTip } from './display/tool-tip';
import { SubhuDialog } from './overlays/dialog';
import { SubhuToastHost, SubhuToasts } from './overlays/toasts';
import { render } from './testing';

@Component({
  imports: [SubhuButton, SubhuSplitButton, SubhuProgressBar, SubhuTheme, SubhuToolTip, SubhuDialog, SubhuToastHost],
  template: `
    <subhu-theme [palette]="dark" density="compact">
      <button subhuButton id="save" kind="primary" [busy]="busy()" (click)="log.push('save')"> Save </button>
      <subhu-split-button [actions]="actions" (pressed)="log.push('main')">Export</subhu-split-button>
      <subhu-progress-bar [value]="150" label="Import" />
      <subhu-tool-tip #tip text="Saves the entry."
        ><button id="tip" [attr.aria-describedby]="tip.textId()">?</button></subhu-tool-tip
      >
      <subhu-dialog [(open)]="open" heading="Delete entry"><p>Really?</p></subhu-dialog>
      <subhu-toast-host />
    </subhu-theme>
  `,
})
class Host {
  readonly dark = subhuDark;
  readonly busy = signal(false);
  readonly open = signal(false);
  readonly log: string[] = [];
  readonly toasts = inject(SubhuToasts);
  readonly actions = [
    { text: 'PDF', run: () => this.log.push('pdf') },
    { text: 'Word', run: () => this.log.push('word'), disabled: true },
    { text: 'CSV', run: () => this.log.push('csv') },
  ];
}

// jsdom does not have this method. The gallery shows the real dialog.
HTMLDialogElement.prototype.showModal ??= function (this: HTMLDialogElement) {
  this.open = true;
};
HTMLDialogElement.prototype.close ??= function (this: HTMLDialogElement) {
  this.open = false;
};

describe('components', () => {
  it('ignores clicks on a busy button', async () => {
    const page = await render(Host);
    await page.click('#save');
    page.host.busy.set(true);
    await page.settle();
    await page.click('#save');
    expect(page.host.log).toEqual(['save']);
    expect(page.get('#save').getAttribute('aria-busy')).toBe('true');
  });

  it('works through a menu and skips disabled entries', async () => {
    const page = await render(Host);
    const menu = page.get('[role=menu]');
    expect(menu.hidden).toBe(true);
    await page.click('.vui-split-toggle');
    expect(menu.hidden).toBe(false);
    expect(document.activeElement).toBe(menu);
    await page.key('[role=menu]', 'ArrowDown', 'Enter');
    expect(page.host.log).toEqual(['csv']);
    expect(menu.hidden).toBe(true);
    expect(document.activeElement).toBe(page.get('.vui-split-toggle'));
    await page.click('.vui-split-toggle');
    await page.click('[role=menuitem][aria-disabled=true]');
    expect(page.host.log).toEqual(['csv']);
    await page.key('[role=menu]', 'Escape');
    expect(menu.hidden).toBe(true);
  });

  it('applies the theme, limits progress and describes a control', async () => {
    const page = await render(Host);
    const theme = page.get('.vui-theme');
    expect(theme.style.getPropertyValue('--vui-accent')).toBe('#5CC4D4');
    expect(theme.style.getPropertyValue('--vui-control-height')).toBe('26px');
    expect(page.get('[role=progressbar]').getAttribute('aria-valuenow')).toBe('100');
    expect(page.get('#' + page.get('#tip').getAttribute('aria-describedby')).textContent).toBe('Saves the entry.');
  });

  it('opens and closes a dialog', async () => {
    const page = await render(Host);
    const dialog = page.get<HTMLDialogElement>('dialog');
    page.host.open.set(true);
    await page.settle();
    expect(dialog.open).toBe(true);
    expect(page.get('#' + dialog.getAttribute('aria-labelledby')).textContent).toBe('Delete entry');
    await page.click('.vui-close');
    expect([dialog.open, page.host.open()]).toEqual([false, false]);
  });

  it('shows toasts in the region for their severity', async () => {
    const page = await render(Host);
    page.host.toasts.show('Saved.', 'success', 0);
    page.host.toasts.show('Failed.', 'error');
    await page.settle();
    expect(page.texts('[aria-live=polite] .vui-toast > span')).toEqual(['Saved.']);
    expect(page.texts('[aria-live=assertive] .vui-toast > span')).toEqual(['Failed.']);
    await page.click('[aria-live=assertive] .vui-close');
    expect(page.all('.vui-toast')).toHaveLength(1);
  });
});

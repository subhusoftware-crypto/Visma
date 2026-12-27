import { ChangeDetectionStrategy, Component, signal } from '@angular/core';
import { subhuDark, subhuLight, SubhuTheme, SubhuToastHost, SubhuToggleSwitch } from '@subhu/ui-angular';
import { EntryForm } from './entry-form';
import { ContactForm } from './contact-form';

@Component({
  selector: 'app-root',
  imports: [ContactForm, EntryForm, SubhuTheme, SubhuToastHost, SubhuToggleSwitch],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <subhu-theme [palette]="dark() ? darkPalette : lightPalette" [density]="compact() ? 'compact' : 'comfortable'">
      <main [attr.dir]="rtl ? 'rtl' : null">
        <h1>Subhu UI for Angular</h1>
        <div class="row">
          <subhu-toggle-switch [(value)]="dark" inputId="dark" label="Dark palette" />
          <subhu-toggle-switch [(value)]="compact" inputId="compact" label="Compact" />
        </div>
        <h2>Reactive form</h2>
        <app-entry-form />
        <h2>Signal form</h2>
        <app-contact-form />
      </main>
      <subhu-toast-host />
    </subhu-theme>
  `,
})
export class App {
  protected readonly lightPalette = subhuLight;
  protected readonly darkPalette = subhuDark;
  protected readonly dark = signal(false);
  protected readonly compact = signal(false);
  protected readonly rtl = new URLSearchParams(location.search).has('rtl');
}

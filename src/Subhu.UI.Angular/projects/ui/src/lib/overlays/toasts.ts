import { ChangeDetectionStrategy, Component, computed, inject, Injectable, signal } from '@angular/core';
import { SUBHU_TEXTS } from '../core/text';
import type { SubhuSeverity } from '../core/theme';
import { SubhuSeverityIcon } from '../display/status';

interface Toast {
  id: number;
  text: string;
  severity: SubhuSeverity;
}

/** Shows short messages that do not take focus or stop work. They appear in the `subhu-toast-host` of the application. */
@Injectable({ providedIn: 'root' })
export class SubhuToasts {
  private lastId = 0;
  private readonly list = signal<readonly Toast[]>([]);
  readonly open = this.list.asReadonly();

  /**
   * Shows a toast.
   * @param text The message.
   * @param severity The meaning of the message.
   * @param duration The time in milliseconds. Zero keeps the toast open. By default errors stay until the user closes them and
   * other messages stay for six seconds.
   */
  show(text: string, severity: SubhuSeverity = 'info', duration = severity === 'error' ? 0 : 6000): void {
    const id = ++this.lastId;
    this.list.update((toasts) => [...toasts, { id, text, severity }]);
    if (duration > 0) {
      setTimeout(() => this.close(id), duration);
    }
  }

  close(id: number): void {
    this.list.update((toasts) => toasts.filter((toast) => toast.id !== id));
  }
}

/** The place where toasts appear. Put one in the root component. */
@Component({
  selector: 'subhu-toast-host',
  imports: [SubhuSeverityIcon],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'vui-toasts', role: 'region', '[attr.aria-label]': 'texts.notifications' },
  template: `
    <!-- Two live regions that always exist: screen readers miss messages in a region that is added together with them. -->
    @for (region of regions; track region.live) {
      <div [attr.aria-live]="region.live">
        @for (toast of region.toasts(); track toast.id) {
          <div [class]="'vui-toast vui-severity-' + toast.severity">
            <subhu-severity-icon [severity]="toast.severity" />
            <span>{{ toast.text }}</span>
            <button type="button" class="vui-close" [attr.aria-label]="texts.close" (click)="service.close(toast.id)">
              <span aria-hidden="true">×</span>
            </button>
          </div>
        }
      </div>
    }
  `,
})
export class SubhuToastHost {
  protected readonly service = inject(SubhuToasts);
  protected readonly texts = inject(SUBHU_TEXTS);
  protected readonly regions = [
    {
      live: 'assertive',
      toasts: computed(() => this.service.open().filter((toast) => toast.severity === 'error')),
    },
    {
      live: 'polite',
      toasts: computed(() => this.service.open().filter((toast) => toast.severity !== 'error')),
    },
  ];
}

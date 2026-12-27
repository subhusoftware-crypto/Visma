import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { SubhuDensity, subhuLight, SubhuPalette, subhuThemeStyles } from '../core/theme';

/** Applies a palette and density to the content inside it. Themes can be nested. */
@Component({
  selector: 'subhu-theme',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'vui-theme', '[style.display]': "'block'", '[style]': 'styles()' },
  template: '<ng-content />',
})
export class SubhuTheme {
  /** The colors to use. */
  readonly palette = input<SubhuPalette>(subhuLight);
  /** The size of controls. */
  readonly density = input<SubhuDensity>('comfortable');
  protected readonly styles = computed(() => subhuThemeStyles(this.palette(), this.density()));
}

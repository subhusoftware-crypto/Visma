import { registerLocaleData } from '@angular/common';
import de from '@angular/common/locales/de';
import enIN from '@angular/common/locales/en-IN';
import { ApplicationConfig, LOCALE_ID, provideBrowserGlobalErrorListeners } from '@angular/core';

registerLocaleData(enIN);
registerLocaleData(de);

// Open the gallery with ?culture=en-IN or ?culture=de to see other number formats.
const culture = new URLSearchParams(location.search).get('culture');

export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    {
      provide: LOCALE_ID,
      useValue: culture === 'en-IN' || culture === 'de' ? culture : 'en-US',
    },
  ],
};

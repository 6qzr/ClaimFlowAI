import { ApplicationConfig, provideBrowserGlobalErrorListeners } from '@angular/core';
import { provideHttpClient } from '@angular/common/http';
import { provideRouter } from '@angular/router';
import { routes } from './app.routes';
import { provideChatStep } from './features/chat/chat-step';
import { WelcomeStep } from './features/chat/welcome.step';

export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideRouter(routes),
    // HttpClient for every feature's service; the API address is in src/environments.
    provideHttpClient(),
    // Customer chat steps. Each area registers its own steps here (see features/chat/chat-step.ts).
    provideChatStep(() => new WelcomeStep())
  ]
};

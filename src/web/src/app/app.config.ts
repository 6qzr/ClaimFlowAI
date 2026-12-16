import { ApplicationConfig, provideBrowserGlobalErrorListeners } from '@angular/core';
import { provideRouter } from '@angular/router';
import { routes } from './app.routes';
import { provideChatStep } from './core/chat/chat-step';
import { welcomeStep } from './core/chat/welcome.step';
import { provideHttpClient } from '@angular/common/http';

export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideRouter(routes),
    provideHttpClient(),
    // Chat steps (design D8). T1, T2 and T3 add their own provideChatStep(...) lines here.
    provideChatStep(welcomeStep),
  ],
};
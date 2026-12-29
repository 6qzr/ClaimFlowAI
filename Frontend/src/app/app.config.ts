import { ApplicationConfig, inject, provideAppInitializer, provideBrowserGlobalErrorListeners } from '@angular/core';
import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { provideRouter } from '@angular/router';
import { routes } from './app.routes';
import { authInterceptor } from './core/auth.interceptor';
import { CustomerSession } from './core/customer-session';
import { provideChatStep } from './features/chat/chat-step';
import { WelcomeStep } from './features/chat/welcome.step';
import { IncidentStep } from './features/incident/incident.step';
import { ResumeStep } from './features/incident/resume.step';
import { ComponentsStep } from './features/incident/components.step';
import { DocumentsStep } from './features/documents/documents.step';
import { PoliciesStep } from './features/identity/policies.step';
import { SignInStep } from './features/identity/sign-in.step';
import { CustomerClaimsStep } from './features/customer-claims/customer-claims.step';

export const appConfig: ApplicationConfig = {
  providers: [
    provideChatStep(() => new CustomerClaimsStep()),
    provideBrowserGlobalErrorListeners(),
    provideRouter(routes),
    // HttpClient for every feature's service; the API address is in src/environments.
    // The interceptor sends the signed-in customer's token with each API call.
    provideHttpClient(withInterceptors([authInterceptor])),
    // Development only: start signed in with ?token=... (see core/customer-session.ts).
    provideAppInitializer(() => inject(CustomerSession).useTokenFromUrlInDevelopment()),
    // Customer chat steps. Each area registers its own steps here (see features/chat/chat-step.ts).
    provideChatStep(() => new WelcomeStep()),
    provideChatStep(() => new IncidentStep()),
    provideChatStep(() => new ResumeStep()),
    provideChatStep(() => new ComponentsStep()),
    provideChatStep(() => new DocumentsStep()),
    provideChatStep(() => new SignInStep()),
    provideChatStep(() => new PoliciesStep())
  ]
};

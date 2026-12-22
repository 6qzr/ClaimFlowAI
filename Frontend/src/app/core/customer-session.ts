import { Injectable, computed, isDevMode, signal } from '@angular/core';

// The signed-in customer's session token (from T1's sign-in). The auth interceptor sends it
// with every API call, so the API knows who is calling. It lives in memory only: a reload
// signs the customer out, like the API's 30-minute idle session.
@Injectable({ providedIn: 'root' })
export class CustomerSession {
  readonly token = signal<string | null>(null);
  readonly isSignedIn = computed(() => this.token() !== null);

  // Called by T1's sign-in step after the code is confirmed.
  signIn(token: string): void {
    this.token.set(token);
  }

  signOut(): void {
    this.token.set(null);
  }

  // Development only, until T1's sign-in step is in the chat: open
  // http://localhost:4200/?token=<token from the .http sign-in> to start signed in.
  useTokenFromUrlInDevelopment(url: string = window.location.href): void {
    const token = new URL(url).searchParams.get('token');
    if (isDevMode() && token) {
      this.signIn(token);
    }
  }
}

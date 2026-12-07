import { Routes } from '@angular/router';

/** Customers land on the chat at '/' (design D8). */
export const routes: Routes = [
  { path: '', loadComponent: () => import('./customer/chat-page').then((m) => m.ChatPage) },
  { path: '**', redirectTo: '' },
];

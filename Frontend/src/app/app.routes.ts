import { ClaimDetails } from './features/personnel/claim-details/claim-details';
import { Routes } from '@angular/router';
import { Supervisor } from './features/personnel/supervisor/supervisor';
import { Department } from './features/personnel/department/department';
import { AdminPage } from './features/admin/admin-page';
import { DashboardPage } from './features/admin/dashboard-page';

export const routes: Routes = [
  {
  path: 'personnel/claims/:reference',
  component: ClaimDetails
  },
  {
    // The customer's landing page is the chat (trainer requirement, 7 Dec).
    path: '',
    loadComponent: () => import('./features/chat/chat-page').then((m) => m.ChatPage)
  },
  {
    path: 'personnel/supervisor',
    component: Supervisor
  },
  {
    path: 'personnel/department',
    component: Department
  },
  {
    path: 'admin',
    component: AdminPage
  },
  {
    path: 'admin/dashboard',
    component: DashboardPage
  }
]
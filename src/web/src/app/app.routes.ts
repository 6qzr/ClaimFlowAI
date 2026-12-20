import { Routes } from '@angular/router';
import { staffRole } from './staff/staff-session';

const dashboard = () => import('./staff/dashboard-placeholder').then((m) => m.DashboardPlaceholder);

/**
 * Customers land on the chat at '/'. Staff use '/staff/login', then their role's dashboard.
 * Each owner replaces their placeholder with their own lazy-loaded component.
 */
export const routes: Routes = [
  { path: '', loadComponent: () => import('./customer/chat-page').then((m) => m.ChatPage) },
  { path: 'staff/login', loadComponent: () => import('./staff/staff-login').then((m) => m.StaffLogin) },
  { path: 'staff/supervisor', canMatch: [staffRole('supervisor')], loadComponent: dashboard, data: { title: 'Supervisor queue', owner: 'T4' } },
  { path: 'staff/department', canMatch: [staffRole('department-officer')], loadComponent: dashboard, data: { title: 'Department worklist', owner: 'T4' } },
  {
  path: 'staff/admin',
  canMatch: [staffRole('administrator')],
  loadComponent: () => import('./staff/admin/admin-page').then((m) => m.AdminPage),
},
{
  path: 'staff/management',
  canMatch: [staffRole('management-viewer')],
  loadComponent: () => import('./staff/admin/dashboard-page').then((m) => m.DashboardPage),
},
  { path: 'staff', pathMatch: 'full', redirectTo: 'staff/login' },
  { path: '**', redirectTo: '' },
];

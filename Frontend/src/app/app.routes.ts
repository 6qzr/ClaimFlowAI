
import { Routes } from '@angular/router';
import { Supervisor } from './features/personnel/supervisor/supervisor';
import { Department } from './features/personnel/department/department';
import { AdminPage } from './features/admin/admin-page';
import { DashboardPage } from './features/admin/dashboard-page';

export const routes: Routes = [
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
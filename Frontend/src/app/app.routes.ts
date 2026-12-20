
import { Routes } from '@angular/router';
import { Supervisor } from './features/personnel/supervisor/supervisor';
import { Department } from './features/personnel/department/department';

export const routes: Routes = [
  {
    path: 'personnel/supervisor',
    component: Supervisor
  },
  {
    path: 'personnel/department',
    component: Department
  }
]
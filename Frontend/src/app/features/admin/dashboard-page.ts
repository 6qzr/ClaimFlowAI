import { Component, inject, signal } from '@angular/core';
import { KeyValuePipe } from '@angular/common';
import { HttpClient, HttpParams } from '@angular/common/http';
import { environment } from '../../../environments/environment';

interface Metrics {
  openClaims: number;
  byCategory: Record<string, number>;
  byDepartment: Record<string, number>;
  byAge: Record<string, number>;
  byDay: Record<string, number>;
  bySupervisor: { id: string; name: string; openClaims: number }[];
}

@Component({
  selector: 'app-dashboard-page',
  imports: [KeyValuePipe],
  template: `
    <h1>Management reports</h1>

    <label>From <input #from type="date" /></label>
    <label>To <input #to type="date" /></label>
    <label>
      Department
      <select #department>
        <option value="">All</option>
        @for (d of departments(); track d.code) {
          <option [value]="d.code">{{ d.name }}</option>
        }
      </select>
    </label>
    <label>
      Category
      <select #category>
        <option value="">All</option>
        @for (c of categories(); track c.code) {
          <option [value]="c.code">{{ c.name }}</option>
        }
      </select>
    </label>
    <button (click)="load(from.value, to.value, department.value, category.value)">Show</button>

    <p>{{ error() }}</p>

    @if (metrics(); as m) {
      <p>Open claims: {{ m.openClaims }}</p>

      <h2>By category</h2>
      @for (row of m.byCategory | keyvalue; track row.key) {
        <p>{{ row.key }}: {{ row.value }}</p>
      }

      <h2>By department</h2>
      @for (row of m.byDepartment | keyvalue; track row.key) {
        <p>{{ row.key }}: {{ row.value }}</p>
      }

      <h2>By age</h2>
      @for (row of m.byAge | keyvalue: keepOrder; track row.key) {
        <p>{{ row.key }}: {{ row.value }}</p>
      }

      <h2>Submitted per day</h2>
      @for (row of m.byDay | keyvalue; track row.key) {
        <p>{{ row.key }}: {{ row.value }}</p>
      }

      <h2>Open work per supervisor</h2>
      @for (row of m.bySupervisor; track row.id) {
        <p>{{ row.name }}: {{ row.openClaims }}</p>
      } @empty {
        <p>No claims assigned.</p>
      }
    }
  `,
})
export class DashboardPage {
  private http = inject(HttpClient);
  private api = environment.apiBaseUrl + '/api/admin';

  departments = signal<{ code: string; name: string }[]>([]);
  categories = signal<{ code: string; name: string }[]>([]);
  metrics = signal<Metrics | null>(null);
  error = signal('');
  keepOrder = () => 0;

  constructor() {
    this.http.get<{ code: string; name: string }[]>(this.api + '/departments')
      .subscribe((data) => this.departments.set(data));
    this.http.get<{ code: string; name: string }[]>(this.api + '/categories')
      .subscribe((data) => this.categories.set(data));
    this.load('', '', '', '');
  }

  load(from: string, to: string, department: string, category: string) {
    let params = new HttpParams();
    if (from) params = params.set('from', from);
    if (to) params = params.set('to', to);
    if (department) params = params.set('department', department);
    if (category) params = params.set('category', category);

    this.error.set('');
    this.http.get<Metrics>(this.api + '/metrics', { params }).subscribe({
      next: (data) => this.metrics.set(data),
      error: () => {
        this.metrics.set(null);
        this.error.set('Could not load the numbers. Check the dates.');
      },
    });
  }
}

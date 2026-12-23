import { Component, inject, OnInit, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { PersonnelApi, PersonnelQueueItem } from '../personnel-api';

@Component({
  selector: 'app-department',
  imports: [RouterLink],
  templateUrl: './department.html',
  styleUrl: './department.css'
})
export class Department implements OnInit {

  private api = inject(PersonnelApi);

  components = signal<PersonnelQueueItem[]>([]);
  loading = signal(true);
  error = signal('');

  ngOnInit(): void {

    // Get assignments for the department
    this.api.getQueue('department').subscribe({
      next: (data) => {
        this.components.set(data);
        this.loading.set(false);
      },
      error: () => {
        this.error.set('Unable to load components.');
        this.loading.set(false);
      }
    });
  }
}